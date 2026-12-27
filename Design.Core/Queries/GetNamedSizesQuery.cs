using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0878 (row B17.4, TASK-1739): the named sizes of the Document and the fields that have a formula.
public sealed record GetNamedSizesQuery : Query
{
    public override string Name => "GetNamedSizes";
    public override int SchemaVersion => 1;
}

// One size. The formula has the names of the other sizes. Value is null when the formula has no value now, and Code says why. Users
// names each size and each field that uses it.
public sealed record NamedSizeEntry(Guid Id, string Name, string Kind, string Formula, double? Value, string? Code, IReadOnlyList<string> Users);

// One field with a formula. Present is the number of the step. Follows is true only when the formula gives this number, bit for bit.
public sealed record SizeLinkEntry(Guid Id, Guid TargetId, string Field, string Formula, double? Value, string? Code, double? Present, bool Follows);

public sealed record NamedSizesInfo(IReadOnlyList<NamedSizeEntry> Sizes, IReadOnlyList<SizeLinkEntry> Links);
