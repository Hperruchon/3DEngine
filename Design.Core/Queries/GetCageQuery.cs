using Design.Contracts;

namespace Design.Core.Queries;

/// <summary>Section 8 of forme-libre: the cage of a free form, with the permanent numbers that MoveCagePoints and SetCageCrease take.</summary>
public sealed record GetCageQuery : Query
{
    public override string Name => "GetCage";
    public override int SchemaVersion => 1;

    public required Guid FeatureId { get; init; }
}

/// <summary>A point of the cage, in mm, before the placement of the body.</summary>
public sealed record CagePoint(int Number, double X, double Y, double Z);

/// <summary>An edge of the cage: its two points, and its crease from 0 to 4 or 255 for sharp.</summary>
public sealed record CageEdge(int From, int To, int Crease);

/// <summary>The cage. <c>Error</c> is the largest known distance between the drawn mesh and the exact skin, in mm.</summary>
public sealed record CageInfo(IReadOnlyList<CagePoint> Points, IReadOnlyList<IReadOnlyList<int>> Faces, IReadOnlyList<CageEdge> Edges, int Level, double Error);
