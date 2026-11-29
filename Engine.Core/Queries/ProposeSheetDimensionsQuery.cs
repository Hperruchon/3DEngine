using Engine.Contracts;

namespace Engine.Core.Queries;

// ADR-0203 items 4 and 5 (phase R22d, TASK-0504): the places that the engine proposes for the dimensions of one view of a live
// sheet. An agent sends them as a proposal of PlaceSheetDimension commands, and the person accepts or rejects it on the
// sheet page, where each proposed value shows in amber.
public sealed record ProposeSheetDimensionsQuery : Query
{
    public override string Name => "ProposeSheetDimensions";
    public override int SchemaVersion => 1;

    public required Guid SheetId { get; init; }
    public required Guid ViewId { get; init; }
}

// The result: the sheet, the view, and one proposal for each value of the design that the view shows in its true length and
// that the sheet does not show yet, in the order of the sketches, of their constraints and of the extrudes.
public sealed record SheetDimensionProposals(Guid SheetId, Guid ViewId, IReadOnlyList<SheetDimensionProposal> Proposals);

// One proposal: the source and its kind, as PlaceSheetDimension takes them; the label and the value from the design now; the
// proposed place on the paper, in millimetres from its lower left corner; and the line of the dimension at that place.
public sealed record SheetDimensionProposal(Guid Source, string SourceKind, string Label, double Value, double X, double Y, SheetDimensionLine Line);
