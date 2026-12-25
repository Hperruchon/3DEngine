using Design.Contracts.Geometry;
using Design.Contracts.Schema;

namespace Design.Contracts.Handlers;

public interface ICommandHandler
{
    string CommandName { get; }
    int SchemaVersion { get; }

    // Schema declarations per ADR-0013 §1. The handler is the single source
    // of truth; /schema/commands/{name}@{version} projects these directly.
    IReadOnlyDictionary<string, FieldSchema> Parameters { get; }
    IReadOnlyDictionary<string, FieldSchema> Outputs { get; }

    // Handle receives the active backend per ADR-0012 §2. Backends are
    // caches; the bus passes whatever the current backend is on each call.
    // Replay against a fresh backend is just a call with a different
    // backend argument. Handlers that don't need geometry ignore the
    // parameter; the bus always passes a non-null backend (typically
    // NullGeometryBackend when no real one is wired).
    Task<CommandHandlerResult> Handle(
        Command command,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct);

    // Per ADR-0016: the handler builds its own command from bound parameters.
    // The host finds the handler, binds the raw values against Parameters
    // above, then calls this. No host holds the name of a command.
    // ParameterBinder has already checked each required field and each type,
    // so an implementation reads the values directly.
    Command Create(CommandInput input);
}

// Per ADR-0016. A record, not three loose arguments, so a later field adds
// no second contract change.
public sealed record CommandInput(
    IReadOnlyDictionary<string, object?> Parameters,
    Guid CommandId,
    long? ExpectedDocumentVersion);

public sealed record CommandHandlerResult(
    Outputs Outputs,
    IReadOnlyList<Diagnostic> Diagnostics,
    ErrorDetail? Error,
    IReadOnlyList<BodyRecord> CreatedBodies)
{
    public bool IsSuccess => Error is null;

    // ADR-0021 item 2: the live bodies that the command consumes. The commit
    // removes each one from Document.Bodies and emits body.consumed. A handler
    // consumes only a live body, and it gives each handle one time; the bus
    // refuses a list that breaks the rule. Empty by default, so a handler that
    // gives no list consumes nothing.
    public IReadOnlyList<BodyHandle> ConsumedBodies { get; init; } = Array.Empty<BodyHandle>();

    // ADR-0028 item 6: the new record of each live body that the command changes,
    // for example its name or its visibility. The commit replaces each record in
    // Document.Bodies and emits body.changed after each body.consumed. A handler
    // changes only a live body that the same command neither creates nor
    // consumes, gives each one time, and keeps its kind; the bus refuses a list
    // that breaks the rule. Empty by default.
    public IReadOnlyList<BodyRecord> ChangedBodies { get; init; } = Array.Empty<BodyRecord>();

    // ADR-0031 item 7: Undo or Redo asks the bus to reverse the last step, or to apply
    // again the last undone step. The bus computes the bodies from its history, so a
    // result with a move gives no list of bodies; the bus refuses one that does. None
    // by default: the command is a step.
    public HistoryMove History { get; init; } = HistoryMove.None;

    // ADR-0033 item 8: the record of each sketch that the command creates, and the new
    // record of each live sketch that it changes. The commit adds or replaces each one
    // and emits sketch.created or sketch.changed after the body events. A handler
    // changes only a live sketch, gives each one time, and keeps its identifier and its
    // datum; the bus refuses a list that breaks the rule. Empty by default.
    public IReadOnlyList<Sketch.SketchRecord> CreatedSketches { get; init; } = Array.Empty<Sketch.SketchRecord>();

    public IReadOnlyList<Sketch.SketchRecord> ChangedSketches { get; init; } = Array.Empty<Sketch.SketchRecord>();

    // ADR-0045 item 7: the record of each image that the command creates, and the new
    // record of each live image that it changes. The commit adds or replaces each one and
    // emits image.created or image.changed after the sketch events. A handler changes only
    // a live image, gives each one time, and keeps its identifier, its asset and its datum;
    // the bus refuses a list that breaks the rule. Empty by default.
    public IReadOnlyList<Images.ImageRecord> CreatedImages { get; init; } = Array.Empty<Images.ImageRecord>();

    public IReadOnlyList<Images.ImageRecord> ChangedImages { get; init; } = Array.Empty<Images.ImageRecord>();

    // ADR-0051 item 4: the record of each datum that the command creates, and the new record
    // of each datum in effect whose frame or fault a rebuild changes (item 6). The commit adds
    // or replaces each one and emits datum.created or datum.changed after the image events. A
    // handler changes only a datum in effect, gives each one time, and keeps its identifier and
    // its reference; the bus refuses a list that breaks the rule. Empty by default.
    public IReadOnlyList<Sketch.DatumRecord> CreatedDatums { get; init; } = Array.Empty<Sketch.DatumRecord>();

    public IReadOnlyList<Sketch.DatumRecord> ChangedDatums { get; init; } = Array.Empty<Sketch.DatumRecord>();

    // ADR-0071 item 5 (phase P8b1, TASK-0202): the record of each reference of an assembly that the command creates.
    // The commit adds each one and emits reference.created after the datum events. A record never changes, so a handler
    // gives no changed reference; the bus refuses an identifier that it created before. Empty by default.
    public IReadOnlyList<Assembly.PartReference> CreatedReferences { get; init; } = Array.Empty<Assembly.PartReference>();

    // ADR-0153 item 1 (phase P10.1, TASK-0389): the record of each sheet that the command creates, the new record of each live
    // sheet that it changes, and the identifier of each live sheet that it removes. The commit emits sheet.created,
    // sheet.changed and sheet.removed after the reference events. A handler gives each sheet one time in the three lists and
    // keeps the identifier of a changed sheet; the bus refuses a list that breaks the rule. Empty by default.
    public IReadOnlyList<Drawing.SheetRecord> CreatedSheets { get; init; } = Array.Empty<Drawing.SheetRecord>();

    public IReadOnlyList<Drawing.SheetRecord> ChangedSheets { get; init; } = Array.Empty<Drawing.SheetRecord>();

    public IReadOnlyList<Guid> RemovedSheets { get; init; } = Array.Empty<Guid>();

    // ADR-0193 item 6 (phase P11a, TASK-0479): the record of each joint that the command creates, the new record of each joint
    // that it changes, and the identifier of each joint that it removes, with the rule of the sheets. The commit emits
    // joint.created, joint.changed and joint.removed after the sheet events. Empty by default.
    public IReadOnlyList<Joints.JointRecord> CreatedJoints { get; init; } = Array.Empty<Joints.JointRecord>();

    public IReadOnlyList<Joints.JointRecord> ChangedJoints { get; init; } = Array.Empty<Joints.JointRecord>();

    public IReadOnlyList<Guid> RemovedJoints { get; init; } = Array.Empty<Guid>();

    // ADR-0226 item 5 (phase P13a, TASK-0538): the requirements, with the rule of the joints. The commit emits
    // requirement.created, requirement.changed and requirement.removed after the joint events. Empty by default.
    public IReadOnlyList<Requirements.RequirementRecord> CreatedRequirements { get; init; } = Array.Empty<Requirements.RequirementRecord>();

    public IReadOnlyList<Requirements.RequirementRecord> ChangedRequirements { get; init; } = Array.Empty<Requirements.RequirementRecord>();

    public IReadOnlyList<Guid> RemovedRequirements { get; init; } = Array.Empty<Guid>();

    // ADR-0235 item 5 (phase P18, TASK-0547): the groups of bodies, with the rule of the requirements and no change. The commit
    // emits group.created and group.removed after the requirement events. Empty by default.
    public IReadOnlyList<Groups.GroupRecord> CreatedGroups { get; init; } = Array.Empty<Groups.GroupRecord>();

    public IReadOnlyList<Guid> RemovedGroups { get; init; } = Array.Empty<Guid>();

    // ADR-0254 item 3 (row P13b, TASK-0570): the intended contacts, with the rule of the groups. The commit emits contact.created
    // and contact.removed after the group events. Empty by default.
    public IReadOnlyList<Requirements.IntendedContactRecord> CreatedContacts { get; init; } = Array.Empty<Requirements.IntendedContactRecord>();

    public IReadOnlyList<Guid> RemovedContacts { get; init; } = Array.Empty<Guid>();

    // ADR-0255 item 2 (row P19, TASK-0571): the screws, with the rule of the contacts. The commit emits screw.created and
    // screw.removed after the contact events. Empty by default.
    public IReadOnlyList<Fasteners.ScrewRecord> CreatedScrews { get; init; } = Array.Empty<Fasteners.ScrewRecord>();

    public IReadOnlyList<Guid> RemovedScrews { get; init; } = Array.Empty<Guid>();

    public static CommandHandlerResult Success(
        Outputs outputs,
        IReadOnlyList<Diagnostic>? diagnostics = null,
        IReadOnlyList<BodyRecord>? createdBodies = null,
        IReadOnlyList<BodyHandle>? consumedBodies = null,
        IReadOnlyList<BodyRecord>? changedBodies = null,
        IReadOnlyList<Sketch.SketchRecord>? createdSketches = null,
        IReadOnlyList<Sketch.SketchRecord>? changedSketches = null,
        IReadOnlyList<Images.ImageRecord>? createdImages = null,
        IReadOnlyList<Images.ImageRecord>? changedImages = null,
        IReadOnlyList<Sketch.DatumRecord>? createdDatums = null,
        IReadOnlyList<Sketch.DatumRecord>? changedDatums = null,
        IReadOnlyList<Assembly.PartReference>? createdReferences = null,
        IReadOnlyList<Drawing.SheetRecord>? createdSheets = null,
        IReadOnlyList<Drawing.SheetRecord>? changedSheets = null,
        IReadOnlyList<Guid>? removedSheets = null,
        IReadOnlyList<Joints.JointRecord>? createdJoints = null,
        IReadOnlyList<Joints.JointRecord>? changedJoints = null,
        IReadOnlyList<Guid>? removedJoints = null,
        IReadOnlyList<Requirements.RequirementRecord>? createdRequirements = null,
        IReadOnlyList<Requirements.RequirementRecord>? changedRequirements = null,
        IReadOnlyList<Guid>? removedRequirements = null,
        IReadOnlyList<Groups.GroupRecord>? createdGroups = null,
        IReadOnlyList<Guid>? removedGroups = null,
        IReadOnlyList<Requirements.IntendedContactRecord>? createdContacts = null,
        IReadOnlyList<Guid>? removedContacts = null,
        IReadOnlyList<Fasteners.ScrewRecord>? createdScrews = null,
        IReadOnlyList<Guid>? removedScrews = null)
        => new(
            outputs,
            diagnostics ?? Array.Empty<Diagnostic>(),
            null,
            createdBodies ?? Array.Empty<BodyRecord>())
        {
            ConsumedBodies = consumedBodies ?? Array.Empty<BodyHandle>(),
            ChangedBodies = changedBodies ?? Array.Empty<BodyRecord>(),
            CreatedSketches = createdSketches ?? Array.Empty<Sketch.SketchRecord>(),
            ChangedSketches = changedSketches ?? Array.Empty<Sketch.SketchRecord>(),
            CreatedImages = createdImages ?? Array.Empty<Images.ImageRecord>(),
            ChangedImages = changedImages ?? Array.Empty<Images.ImageRecord>(),
            CreatedDatums = createdDatums ?? Array.Empty<Sketch.DatumRecord>(),
            ChangedDatums = changedDatums ?? Array.Empty<Sketch.DatumRecord>(),
            CreatedReferences = createdReferences ?? Array.Empty<Assembly.PartReference>(),
            CreatedSheets = createdSheets ?? Array.Empty<Drawing.SheetRecord>(),
            ChangedSheets = changedSheets ?? Array.Empty<Drawing.SheetRecord>(),
            RemovedSheets = removedSheets ?? Array.Empty<Guid>(),
            CreatedJoints = createdJoints ?? Array.Empty<Joints.JointRecord>(),
            ChangedJoints = changedJoints ?? Array.Empty<Joints.JointRecord>(),
            RemovedJoints = removedJoints ?? Array.Empty<Guid>(),
            CreatedRequirements = createdRequirements ?? Array.Empty<Requirements.RequirementRecord>(),
            ChangedRequirements = changedRequirements ?? Array.Empty<Requirements.RequirementRecord>(),
            RemovedRequirements = removedRequirements ?? Array.Empty<Guid>(),
            CreatedGroups = createdGroups ?? Array.Empty<Groups.GroupRecord>(),
            RemovedGroups = removedGroups ?? Array.Empty<Guid>(),
            CreatedContacts = createdContacts ?? Array.Empty<Requirements.IntendedContactRecord>(),
            RemovedContacts = removedContacts ?? Array.Empty<Guid>(),
            CreatedScrews = createdScrews ?? Array.Empty<Fasteners.ScrewRecord>(),
            RemovedScrews = removedScrews ?? Array.Empty<Guid>(),
        };

    public static CommandHandlerResult Failure(
        ErrorDetail error,
        IReadOnlyList<Diagnostic>? diagnostics = null)
        => new(
            Outputs.Empty,
            diagnostics ?? Array.Empty<Diagnostic>(),
            error,
            Array.Empty<BodyRecord>());
}

// ADR-0031 item 7: the move in the history of the Document that a result asks for.
public enum HistoryMove
{
    None,
    Undo,
    Redo,
}
