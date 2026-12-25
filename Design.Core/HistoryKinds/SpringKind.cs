using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.HistoryKinds;

// The springs of the joints (ADR-0807 item 2).
internal sealed class SpringKind : RecordKind<SpringRecord>
{
    public override string Name => "spring";

    public override string Decisions => "ADR-0807 item 2";

    protected override Dictionary<string, object?> CreatedFields(SpringRecord spring) => new()
    {
        ["springId"] = spring.Id,
        ["sheetId"] = spring.SheetId,
        ["jointId"] = spring.JointId,
        ["freePlace"] = spring.FreePlace,
    };
}
