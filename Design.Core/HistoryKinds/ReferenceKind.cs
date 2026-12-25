using Design.Contracts;
using Design.Contracts.Assembly;

namespace Design.Core.HistoryKinds;

// The references of an assembly. ADR-0071 item 5: the record of a reference is small, so its event carries it.
internal sealed class ReferenceKind : RecordKind<PartReference>
{
    public override string Name => "reference";

    public override string Decisions => "ADR-0071 item 5";

    // Only an Undo removes a record of this kind.
    public override bool CommandRemoves => false;

    // A record of this kind never changes.
    public override bool CommandChanges => false;

    protected override Dictionary<string, object?> CreatedFields(PartReference reference) => new()
    {
        ["referenceId"] = reference.Id,
        ["part"] = reference.Part,
        ["version"] = reference.Version,
        ["x"] = reference.X,
        ["y"] = reference.Y,
        ["z"] = reference.Z,
    };
}
