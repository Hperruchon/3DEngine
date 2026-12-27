using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0889 (row B11.8, TASK-1756): the parts to buy of the design, counted through the instances and the patterns.
public sealed record GetShoppingListQuery : Query
{
    public override string Name => "GetShoppingList";
    public override int SchemaVersion => 1;
}

public sealed record ShoppingListInfo(IReadOnlyList<ShoppingLine> Lines);

// Kind is a kind of HardwareRecord, or Part for a bought body. Key and Name are of the data sheet. State is Listed for pieces that the design
// has, Missing for pieces that it needs and does not have, and Unknown for pieces that the design does not decide.
public sealed record ShoppingLine(string Kind, string? Key, string? Name, string? Size, double? Length, int Count, string State)
{
    public const string Part = "part";
    public const string Listed = "listed";
    public const string Missing = "missing";
    public const string Unknown = "unknown";
}
