using Design.Contracts;
using Design.Contracts.Fasteners;

namespace Design.Core.Queries;

// ADR-0881 item 6 (row B11.6, TASK-1743). Each fixing with its pieces and its holes.
public sealed record GetFasteningsQuery : Query
{
    public override string Name => "GetFastenings";
    public override int SchemaVersion => 1;
}

// Fault says why the fixing does not fit now, in English, or null. NotJudged holds the words of what nobody checked, so a null Fault is not "good".
public sealed record FasteningEntry(FasteningRecord Fastening, string? Fault, IReadOnlyList<string> NotJudged);

public sealed record FasteningsInfo(IReadOnlyList<FasteningEntry> Fastenings);
