using Design.Api.Http.Json;
using Design.Api.Http.Schema;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Microsoft.AspNetCore.Http;

namespace Design.Api.Http.Endpoints;

// GET /schema/events
//
// Per ADR-0008 §9 and TASK-0009 §6. No event registry exists today;
// the list is hand-encoded from ADR-0005 §7 plus subsequent additions.
// When an event registry lands, this becomes registry-driven.
//
// Each entry also gives the fields that a message of its kind carries, in the form
// of the fields of /schema/commands (TASK-0055): for an event record, the fields of
// its payload, which Design.Core/HistoryKinds gives; for a message of the
// transport (heartbeat, subscription.*), its own fields beside the kind. A kind that
// no source emits yet has no field. A test compares each payload that the bus emits
// with its entry, so a new field with no entry fails (ADR-0008 §9, ADR-0005,
// validation rule 5).
internal static class SchemaEventsEndpoint
{
    private static IReadOnlyDictionary<string, FieldSchema> Fields(params (string Name, string Type)[] fields)
        => fields.ToDictionary(field => field.Name, field => new FieldSchema(field.Type, Required: true), StringComparer.Ordinal);

    private static readonly IReadOnlyDictionary<string, FieldSchema> None = Fields();

    // The fields of a body: Required false means that the value can be null, as the name
    // of a body with no name (ADR-0028 items 1 and 7).
    private static IReadOnlyDictionary<string, FieldSchema> BodyFields(params (string Name, string Type)[] fields)
    {
        var result = new Dictionary<string, FieldSchema>(Fields(fields), StringComparer.Ordinal)
        {
            ["name"] = new FieldSchema("string", Required: false),
            ["visible"] = new FieldSchema("boolean", Required: true),
        };
        return result;
    }

    // ADR-0037 item 8: body.created and body.changed give the geometry key of the body and
    // its fault, which is null when the last rebuild succeeded.
    // ADR-0227 item 5 (phase K32, TASK-0539): body.created also gives the origin of the body, an object with id and kind, or null.
    private static IReadOnlyDictionary<string, FieldSchema> BodyCreated()
        => new Dictionary<string, FieldSchema>(SolidFields(("bodyId", "guid"), ("kind", "string"))!, StringComparer.Ordinal)
        {
            ["origin"] = new FieldSchema("object", Required: false),
        };

    private static IReadOnlyDictionary<string, FieldSchema> SolidFields(params (string Name, string Type)[] fields)
    {
        var result = new Dictionary<string, FieldSchema>(BodyFields(fields), StringComparer.Ordinal)
        {
            ["geometry"] = new FieldSchema("guid", Required: true),
            ["fault"] = new FieldSchema("object", Required: false),
            // ADR-0191 item 8 (phase P11.0, TASK-0474): the seven numbers of the placement, null at the identity.
            ["placement"] = new FieldSchema("object", Required: false),
            // ADR-0197 item 2 (phase P14, TASK-0494): print, context, excluded or bought.
            ["role"] = new FieldSchema("string", Required: true),
        };
        return result;
    }

    // ADR-0033 item 9: a sketch can have no name, so the name can be null.
    private static readonly IReadOnlyDictionary<string, FieldSchema> SketchCreatedFields = new Dictionary<string, FieldSchema>(Fields(("sketchId", "guid"), ("datumId", "guid")), StringComparer.Ordinal)
    {
        ["name"] = new FieldSchema("string", Required: false),
    };

    // ADR-0045 item 8: image.created and image.changed carry the whole record of the image.
    private static readonly IReadOnlyDictionary<string, FieldSchema> ImageFields = Fields(
        ("imageId", "guid"), ("asset", "string"), ("datumId", "guid"), ("originU", "number"), ("originV", "number"),
        ("width", "integer"), ("height", "integer"), ("scale", "number"));

    // ADR-0153 item 1 (phase P10.1, TASK-0389): sheet.created and sheet.changed carry the whole record of the sheet. ADR-0179
    // item 3 (phase R30i, TASK-0428): the title block is an object, or null for a sheet with no SetSheetTitle.
    private static readonly IReadOnlyDictionary<string, FieldSchema> SheetFields = new Dictionary<string, FieldSchema>(Fields(
        ("sheetId", "guid"), ("name", "string"), ("paper", "string"), ("landscape", "boolean"), ("thirdAngle", "boolean"),
        ("views", "array"), ("dimensions", "array")), StringComparer.Ordinal)
    {
        ["titleBlock"] = new FieldSchema("object", Required: false),
    };

    // ADR-0193 item 6 (phase P11a, TASK-0479): joint.created and joint.changed carry the whole record of the joint. A joint with
    // no limits has null limits.
    private static readonly IReadOnlyDictionary<string, FieldSchema> JointFields = new Dictionary<string, FieldSchema>(Fields(
        ("jointId", "guid"), ("kind", "string"), ("parentBodyId", "guid"), ("parent", "object"), ("childBodyId", "guid"),
        ("child", "object"), ("value", "object"), ("state", "string"), ("alignment", "string"), ("asPlaced", "boolean")), StringComparer.Ordinal) // ADR-0194 item 1, TASK-0489; ADR-0231 item 1, TASK-0543; ADR-0232 item 1, TASK-0544
    {
        ["limits"] = new FieldSchema("object", Required: false),
    };

    // ADR-0226 item 5 (phase P13a, TASK-0538): requirement.created and requirement.changed carry the whole record. A
    // requirement with no number has a null value, and a requirement that is not "verified" has a null verification.
    // ADR-0254 item 1 (row P13b, TASK-0570): the record also carries its kind. ADR-0307 item 1: also its measure and its source, or null.
    private static readonly IReadOnlyDictionary<string, FieldSchema> RequirementFields = new Dictionary<string, FieldSchema>(Fields(
        ("requirementId", "guid"), ("text", "string"), ("unit", "string"), ("references", "array"), ("status", "string"), ("kind", "string")),
        StringComparer.Ordinal)
    {
        ["value"] = new FieldSchema("number", Required: false),
        ["verification"] = new FieldSchema("object", Required: false),
        ["measure"] = new FieldSchema("string", Required: false),
        ["source"] = new FieldSchema("string", Required: false),
    };

    // ADR-0298 item 1 (row B1.1, TASK-0659): the whole record of the function of a gap. The opposite faces and the typed limits can be null.
    private static readonly IReadOnlyDictionary<string, FieldSchema> FitFields = new Dictionary<string, FieldSchema>(Fields(
        ("fitId", "guid"), ("function", "string"), ("faceA", "object"), ("faceB", "object")), StringComparer.Ordinal)
    {
        ["oppositeA"] = new FieldSchema("object", Required: false),
        ["oppositeB"] = new FieldSchema("object", Required: false),
        ["minimum"] = new FieldSchema("number", Required: false),
        ["maximum"] = new FieldSchema("number", Required: false),
        ["source"] = new FieldSchema("string", Required: false),
    };

    // ADR-0604 item 2 (row B2.1, TASK-1205): the record of a data sheet without its text, which GetDataSheets gives.
    private static readonly IReadOnlyDictionary<string, FieldSchema> DataSheetFields = Fields(
        ("sheetId", "guid"), ("family", "string"), ("key", "string"), ("version", "integer"), ("name", "string"), ("hash", "string"), ("changes", "array"));

    // ADR-0807 items 1 to 3 (row S3.2, TASK-1626): the records of a motor, a spring and a transmission. A driven pivot has a ratio, and a driven slider
    // has a lead.
    private static readonly IReadOnlyDictionary<string, FieldSchema> MotorFields = new Dictionary<string, FieldSchema>(Fields(
        ("motorId", "guid"), ("jointId", "guid"), ("sheetId", "guid"), ("reverse", "boolean")), StringComparer.Ordinal)
    {
        ["componentId"] = new FieldSchema("guid", Required: false), // ADR-0812 item 3, TASK-1634
    };

    // ADR-0812 item 1 (row S5.5, TASK-1634): the record of an electric part.
    private static readonly IReadOnlyDictionary<string, FieldSchema> ComponentFields = new Dictionary<string, FieldSchema>(Fields(
        ("componentId", "guid"), ("name", "string"), ("sheetId", "guid"), ("settings", "array")), StringComparer.Ordinal)
    {
        ["bodyId"] = new FieldSchema("guid", Required: false),
    };

    // ADR-0814 item 1 (row B5.6, TASK-1639): the record of a question about the strength.
    private static readonly IReadOnlyDictionary<string, FieldSchema> StrengthCheckFields = new Dictionary<string, FieldSchema>(Fields(
        ("strengthCheckId", "guid"), ("name", "string"), ("kind", "string"), ("bodyId", "guid")), StringComparer.Ordinal)
    {
        ["otherBodyId"] = new FieldSchema("guid", Required: false),
        ["contentsMass"] = new FieldSchema("string", Required: false),
        ["heldFaces"] = new FieldSchema("string", Required: false), // ADR-0837 item 1, TASK-1674
        ["forces"] = new FieldSchema("string", Required: false),
        ["motionId"] = new FieldSchema("guid", Required: false),
    };

    // ADR-0317 item 1 (row B7.13, TASK-0695): the record of a saved view has the fields of its command.
    private static readonly IReadOnlyDictionary<string, FieldSchema> SavedViewFields =
        new Dictionary<string, FieldSchema>(new AddSavedViewCommandHandler().Parameters, StringComparer.Ordinal)
        {
            ["savedViewId"] = new FieldSchema("guid", Required: true),
            ["lens"] = new FieldSchema("number", Required: false),
            ["height"] = new FieldSchema("number", Required: false),
        };

    // ADR-0813 items 1 to 3 (row S5.6, TASK-1635): the records of a connection, of a look at the pins of a plug, and of the electric conditions.
    private static readonly IReadOnlyDictionary<string, FieldSchema> ConnectionFields = new Dictionary<string, FieldSchema>(Fields(
        ("connectionId", "guid"), ("componentA", "guid"), ("pinA", "string"), ("componentB", "guid"), ("pinB", "string"), ("carrier", "string")), StringComparer.Ordinal)
    {
        ["name"] = new FieldSchema("string", Required: false),
        ["wireSheetId"] = new FieldSchema("guid", Required: false),
        ["cableId"] = new FieldSchema("guid", Required: false),
        ["lengthMillimetres"] = new FieldSchema("string", Required: false),
        ["color"] = new FieldSchema("string", Required: false),
    };

    private static readonly IReadOnlyDictionary<string, FieldSchema> WirePathFields = new Dictionary<string, FieldSchema>(Fields(
        ("wirePathId", "guid"), ("connectionIds", "array"), ("points", "array")), StringComparer.Ordinal)
    {
        ["bendRadius"] = new FieldSchema("string", Required: false),
        ["slack"] = new FieldSchema("string", Required: false),
    };

    private static readonly IReadOnlyDictionary<string, FieldSchema> PinOrderFields = new Dictionary<string, FieldSchema>(Fields(
        ("pinOrderId", "guid"), ("ownerId", "guid"), ("sheetId", "guid"), ("method", "string"), ("date", "string")), StringComparer.Ordinal)
    {
        ["connectorId"] = new FieldSchema("string", Required: false),
        ["note"] = new FieldSchema("string", Required: false),
    };

    private static readonly IReadOnlyDictionary<string, FieldSchema> ElectricConditionsFields = new Dictionary<string, FieldSchema>(Fields(
        ("conditionsId", "guid"), ("ambientCelsius", "string")), StringComparer.Ordinal)
    {
        ["wantedMinutes"] = new FieldSchema("string", Required: false),
    };

    private static readonly IReadOnlyDictionary<string, FieldSchema> SpringFields = Fields(
        ("springId", "guid"), ("sheetId", "guid"), ("jointId", "guid"), ("freePlace", "string"));

    private static readonly IReadOnlyDictionary<string, FieldSchema> TransmissionFields = new Dictionary<string, FieldSchema>(Fields(
        ("transmissionId", "guid"), ("sheetId", "guid"), ("driverJointId", "guid"), ("drivenJointId", "guid")), StringComparer.Ordinal)
    {
        ["ratioTop"] = new FieldSchema("string", Required: false),
        ["ratioBottom"] = new FieldSchema("string", Required: false),
        ["lead"] = new FieldSchema("string", Required: false),
    };

    // ADR-0854 item 1 (row S6.1, TASK-1700): the conditions of the motions.
    private static readonly IReadOnlyDictionary<string, FieldSchema> MotionConditionsFields = new Dictionary<string, FieldSchema>(Fields(
        ("conditionsId", "guid"), ("gravity", "number"), ("frictionLow", "number"), ("frictionHigh", "number")), StringComparer.Ordinal)
    {
        ["acceptedDelay"] = new("number", Required: false),
    };

    // ADR-0808 item 1 (row S3.3, TASK-1627): the record of a motion.
    private static readonly IReadOnlyDictionary<string, FieldSchema> MotionFields = new Dictionary<string, FieldSchema>(Fields(
        ("motionId", "guid"), ("name", "string"), ("orders", "string"), ("heldBodyIds", "array"), ("weightX", "number"), ("weightY", "number"), ("weightZ", "number")), StringComparer.Ordinal)
    {
        ["acceptedDelay"] = new FieldSchema("number", Required: false),
        ["allowedGap"] = new FieldSchema("number", Required: false),
        ["allowedTurn"] = new FieldSchema("string", Required: false),
    };

    // ADR-0051 item 9: a datum can have no name, so the name can be null.
    private static readonly IReadOnlyDictionary<string, FieldSchema> DatumCreatedFields = new Dictionary<string, FieldSchema>(Fields(("datumId", "guid")), StringComparer.Ordinal)
    {
        ["name"] = new FieldSchema("string", Required: false),
    };

    // The payload of a command event: the name and the version of the command (ADR-0006).
    private static readonly IReadOnlyDictionary<string, FieldSchema> CommandFields = Fields(("name", "string"), ("schemaVersion", "integer"));

    // Order matches ADR-0005 §7 first, then additions in registration order.
    public static readonly IReadOnlyList<EventKindEntry> Kinds = new EventKindEntry[]
    {
        new("command.applied", CommandFields),
        new("command.rejected", Fields(("name", "string"), ("schemaVersion", "integer"), ("errorCode", "string"))),
        new("command.progress", None),
        new("command.cancelled", CommandFields),
        new("document.loaded", None),
        new("document.replayed", None),
        new("document.saved", None),
        new("validation.report", None),
        new("heartbeat", None),
        new("subscription.resume", Fields(("fromSeq", "integer"))),
        new("subscription.reset", Fields(("documentId", "guid"), ("snapshot", "object"))),
        new("body.created", BodyCreated()), // ADR-0012 §5, ADR-0028 item 7, ADR-0037 item 8, ADR-0227 item 5
        new("body.consumed", Fields(("bodyId", "guid"))), // ADR-0021 item 6, TASK-0037
        new("body.removed", Fields(("bodyId", "guid"))), // ADR-0031 item 6, TASK-0093
        new("body.changed", SolidFields(("bodyId", "guid"))), // ADR-0028 item 7, TASK-0085, ADR-0037 item 8
        new("sketch.created", SketchCreatedFields), // ADR-0033 item 9, TASK-0100
        new("sketch.changed", Fields(("sketchId", "guid"))), // ADR-0033 item 9, TASK-0100
        new("sketch.removed", Fields(("sketchId", "guid"))), // ADR-0033 item 9, TASK-0100
        new("image.created", ImageFields), // ADR-0045 item 8, TASK-0152
        new("image.changed", ImageFields), // ADR-0045 item 8, TASK-0152
        new("image.removed", Fields(("imageId", "guid"))), // ADR-0045 item 8, TASK-0152
        new("datum.created", DatumCreatedFields), // ADR-0051 item 9, TASK-0166
        new("datum.changed", Fields(("datumId", "guid"))), // ADR-0051 item 9, TASK-0166
        new("datum.removed", Fields(("datumId", "guid"))), // ADR-0051 item 9, TASK-0166
        new("reference.created", Fields(("referenceId", "guid"), ("part", "string"), ("version", "integer"), ("x", "number"), ("y", "number"), ("z", "number"))), // ADR-0071 item 5, TASK-0202
        new("reference.removed", Fields(("referenceId", "guid"))), // ADR-0071 item 5, TASK-0202
        new("sheet.created", SheetFields), // ADR-0153 item 1, TASK-0389
        new("sheet.changed", SheetFields), // ADR-0153 item 1, TASK-0389
        new("sheet.removed", Fields(("sheetId", "guid"))), // ADR-0153 item 1, TASK-0389
        new("joint.created", JointFields), // ADR-0193 item 6, TASK-0479
        new("joint.changed", JointFields), // ADR-0193 item 6, TASK-0479
        new("joint.removed", Fields(("jointId", "guid"))), // ADR-0193 item 6, TASK-0479
        new("requirement.created", RequirementFields), // ADR-0226 item 5, TASK-0538
        new("requirement.changed", RequirementFields), // ADR-0226 item 5, TASK-0538
        new("group.created", Fields(("groupId", "guid"), ("name", "string"), ("members", "array"), ("rigid", "boolean"), ("joints", "array"))), // ADR-0235 item 5, TASK-0547
        new("group.removed", Fields(("groupId", "guid"))), // ADR-0235 item 5, TASK-0547
        new("contact.created", Fields(("contactId", "guid"), ("bodyA", "guid"), ("bodyB", "guid"), ("note", "string"))), // ADR-0254 item 3, TASK-0570
        new("contact.removed", Fields(("contactId", "guid"))), // ADR-0254 item 3, TASK-0570
        new("screw.created", Fields(("screwId", "guid"), ("size", "string"), ("length", "number"), ("head", "string"), ("bodyId", "guid"), ("hole", "object"), ("seat", "object"))), // ADR-0255 item 2, TASK-0571
        new("screw.removed", Fields(("screwId", "guid"))), // ADR-0255 item 2, TASK-0571
        new("hardware.created", Fields(("hardwareId", "guid"), ("kind", "string"), ("sheetId", "guid"), ("size", "string"), ("length", "number"), ("bodyId", "guid"), ("hole", "object"), ("seat", "object"), ("offset", "number"), ("turn", "object"), ("flip", "boolean"))), // ADR-0876 item 2, TASK-1737
        new("hardware.changed", Fields(("hardwareId", "guid"), ("kind", "string"), ("sheetId", "guid"), ("size", "string"), ("length", "number"), ("bodyId", "guid"), ("hole", "object"), ("seat", "object"), ("offset", "number"), ("turn", "object"), ("flip", "boolean"))), // ADR-0876 item 2, TASK-1737
        new("hardware.removed", Fields(("hardwareId", "guid"))), // ADR-0876 item 2, TASK-1737,
        new("fastening.created", Fields(("fasteningId", "guid"), ("hold", "string"), ("headBodyId", "guid"), ("holdBodyId", "guid"), ("hardwareIds", "array"), ("cutIds", "array"))), // ADR-0881 item 1, TASK-1743
        new("fastening.removed", Fields(("fasteningId", "guid"))), // ADR-0881 item 1, TASK-1743
        new("fit.created", FitFields), // ADR-0298 item 1, TASK-0659
        new("fit.changed", FitFields), // ADR-0298 item 1, TASK-0659
        new("fit.removed", Fields(("fitId", "guid"))), // ADR-0298 item 1, TASK-0659
        new("data-sheet.created", DataSheetFields), // ADR-0604 item 2, TASK-1205
        new("data-sheet.changed", DataSheetFields), // ADR-0604 item 2, TASK-1205
        new("data-sheet.removed", Fields(("sheetId", "guid"))), // ADR-0604 item 2, TASK-1205
        new("making.changed", new Dictionary<string, FieldSchema>(Fields(("bodyId", "guid")), StringComparer.Ordinal)
        {
            ["materialId"] = new FieldSchema("guid", Required: false),
            ["filling"] = new FieldSchema("string", Required: false),
            ["mass"] = new FieldSchema("object", Required: false),
            ["massGeometry"] = new FieldSchema("guid", Required: false),
            ["processId"] = new FieldSchema("guid", Required: false),
            ["down"] = new FieldSchema("object", Required: false),
        }), // ADR-0604 item 6, TASK-1205; ADR-0805 items 1 and 2, TASK-1622; ADR-0610 item 1, TASK-1216
        new("making.removed", Fields(("bodyId", "guid"))), // ADR-0604 item 6, TASK-1205
        new("motor.created", MotorFields), // ADR-0807 item 1, TASK-1626
        new("motor.changed", MotorFields), // ADR-0807 item 1, TASK-1626
        new("motor.removed", Fields(("motorId", "guid"))), // ADR-0807 item 1, TASK-1626
        new("spring.created", SpringFields), // ADR-0807 item 2, TASK-1626
        new("spring.changed", SpringFields), // ADR-0807 item 2, TASK-1626
        new("spring.removed", Fields(("springId", "guid"))), // ADR-0807 item 2, TASK-1626
        new("transmission.created", TransmissionFields), // ADR-0807 item 3, TASK-1626
        new("transmission.changed", TransmissionFields), // ADR-0807 item 3, TASK-1626
        new("transmission.removed", Fields(("transmissionId", "guid"))), // ADR-0807 item 3, TASK-1626
        new("motion.created", MotionFields), // ADR-0808 item 1, TASK-1627
        new("motion.changed", MotionFields), // ADR-0808 item 1, TASK-1627
        new("motion.removed", Fields(("motionId", "guid"))), // ADR-0808 item 1, TASK-1627
        new("motion-conditions.changed", MotionConditionsFields), // ADR-0854 item 1, TASK-1700
        new("motion-conditions.removed", Fields(("conditionsId", "guid"))), // ADR-0854 item 1, TASK-1700
        new("motion-trial.created", Fields(("trialId", "guid"), ("name", "string"), ("motionId", "guid"), ("resultKey", "string"))), // ADR-0854 item 3, TASK-1700
        new("motion-trial.removed", Fields(("trialId", "guid"))), // ADR-0854 item 3, TASK-1700
        new("named-size.created", Fields(("namedSizeId", "guid"), ("name", "string"), ("formula", "string"), ("kind", "string"))), // ADR-0878 item 1, TASK-1739
        new("named-size.changed", Fields(("namedSizeId", "guid"), ("name", "string"), ("formula", "string"), ("kind", "string"))), // ADR-0878 item 1, TASK-1739
        new("named-size.removed", Fields(("namedSizeId", "guid"))), // ADR-0878 item 1, TASK-1739
        new("size-link.changed", Fields(("linkId", "guid"), ("targetId", "guid"), ("field", "string"), ("formula", "string"))), // ADR-0878 item 1, TASK-1739
        new("size-link.removed", Fields(("linkId", "guid"))), // ADR-0878 item 1, TASK-1739
        new("floor.changed", Fields(("floorId", "guid"), ("height", "number"), ("normalX", "number"), ("normalY", "number"), ("normalZ", "number"), ("surface", "string"))), // ADR-0810 item 1, TASK-1632
        new("floor.removed", Fields(("floorId", "guid"))), // ADR-0810 item 1, TASK-1632
        new("contact-shape.changed", new Dictionary<string, FieldSchema>(Fields(("bodyId", "guid"), ("kind", "string")), StringComparer.Ordinal)
        {
            ["centre"] = new FieldSchema("object", Required: false),
            ["axis"] = new FieldSchema("object", Required: false),
            ["radius"] = new FieldSchema("number", Required: false),
            ["width"] = new FieldSchema("number", Required: false),
            ["surface"] = new FieldSchema("string", Required: false),
            ["geometry"] = new FieldSchema("guid", Required: false),
        }), // ADR-0810 item 2, TASK-1632
        new("contact-shape.removed", Fields(("bodyId", "guid"))),
        // ADR-0874 item 1 (row B18.1, TASK-1734): an absent field has the usual look.
        new("look.changed", new Dictionary<string, FieldSchema>(Fields(("bodyId", "guid")), StringComparer.Ordinal) { ["colour"] = new FieldSchema("string", Required: false), ["texture"] = new FieldSchema("string", Required: false) }),
        new("look.removed", Fields(("bodyId", "guid"))), // ADR-0810 item 2, TASK-1632
        new("component.created", ComponentFields), // ADR-0812 item 1, TASK-1634
        new("component.changed", ComponentFields), // ADR-0812 item 1, TASK-1634
        new("component.removed", Fields(("componentId", "guid"))), // ADR-0812 item 1, TASK-1634
        new("connection.created", ConnectionFields), // ADR-0813 item 1, TASK-1635
        new("connection.changed", ConnectionFields), // ADR-0813 item 1, TASK-1635
        new("connection.removed", Fields(("connectionId", "guid"))), // ADR-0813 item 1, TASK-1635
        new("wire-path.created", WirePathFields), // ADR-0834 item 1, TASK-1669
        new("wire-path.changed", WirePathFields), // ADR-0834 item 1, TASK-1669
        new("wire-path.removed", Fields(("wirePathId", "guid"))), // ADR-0834 item 1, TASK-1669
        new("pin-order.created", PinOrderFields), // ADR-0813 item 2, TASK-1635
        new("pin-order.changed", PinOrderFields), // ADR-0813 item 2, TASK-1635
        new("pin-order.removed", Fields(("pinOrderId", "guid"))), // ADR-0813 item 2, TASK-1635
        new("electric-conditions.created", ElectricConditionsFields), // ADR-0813 item 3, TASK-1635
        new("electric-conditions.changed", ElectricConditionsFields), // ADR-0813 item 3, TASK-1635
        new("electric-conditions.removed", Fields(("conditionsId", "guid"))), // ADR-0813 item 3, TASK-1635
        new("strength-check.created", StrengthCheckFields), // ADR-0814 item 1, TASK-1639
        new("strength-check.changed", StrengthCheckFields), // ADR-0814 item 1, TASK-1639
        new("strength-check.removed", Fields(("strengthCheckId", "guid"))), // ADR-0814 item 1, TASK-1639
        new("saved-view.created", SavedViewFields), // ADR-0317 item 1, TASK-0695
        new("saved-view.changed", SavedViewFields), // ADR-0317 item 1, TASK-0695
        new("saved-view.removed", Fields(("savedViewId", "guid"))), // ADR-0317 item 1, TASK-0695
        new("requirement.removed", Fields(("requirementId", "guid"))), // ADR-0226 item 5, TASK-0538
    };

    public static IResult Handle() => Results.Json(Kinds, ApiJson.Options);
}
