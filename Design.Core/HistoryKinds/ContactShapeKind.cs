using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.HistoryKinds;

// The contact shape of a body (ADR-0810 item 2).
internal sealed class ContactShapeKind : RecordKind<ContactShapeRecord>
{
    public override string Name => "contact-shape";

    public override string IdField => "bodyId";

    public override bool OneForEachThing => true;

    public override string Decisions => "ADR-0810 item 2";

    protected override Dictionary<string, object?> CreatedFields(ContactShapeRecord shape) => new()
    {
        [IdField] = shape.BodyId,
        ["kind"] = shape.Kind,
        ["centre"] = shape.Centre,
        ["axis"] = shape.Axis,
        ["radius"] = shape.Radius,
        ["width"] = shape.Width,
        ["surface"] = shape.Surface,
        ["geometry"] = shape.Geometry,
    };
}
