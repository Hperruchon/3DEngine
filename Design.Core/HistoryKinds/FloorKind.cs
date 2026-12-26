using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.HistoryKinds;

// The floor of the project (ADR-0810 item 1).
internal sealed class FloorKind : RecordKind<FloorRecord>
{
    public override string Name => "floor";

    // A project has one floor at most, so a first floor is a change of the project.
    public override bool OneForEachThing => true;

    public override string Decisions => "ADR-0810 item 1";

    protected override Dictionary<string, object?> CreatedFields(FloorRecord floor) => new()
    {
        [IdField] = FloorRecord.Only,
        ["height"] = floor.Height,
        ["normalX"] = floor.NormalX,
        ["normalY"] = floor.NormalY,
        ["normalZ"] = floor.NormalZ,
        ["surface"] = floor.Surface,
    };
}
