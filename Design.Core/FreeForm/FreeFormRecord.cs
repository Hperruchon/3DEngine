using System.Collections.Immutable;
using Design.Contracts;
using Design.Core.ShapeSteps;
using Design.Mechanics;

namespace Design.Core.FreeForm;

/// <summary>
/// The free form of a body: the counts of its start grid, and what a person changed. The list of features makes it again
/// from the log, so no saved file holds it a second time (ADR-0879).
/// </summary>
/// <param name="X">The cells along x of a box, or the points around a cylinder.</param>
/// <param name="Offsets">The movement of each moved point from its place in the start grid, in mm. A new size keeps it.</param>
/// <param name="Creases">The crease of each edge that a person changed.</param>
internal sealed record FreeFormRecord(long X, long Y, long Z,
    ImmutableSortedDictionary<int, Vector3D> Offsets, ImmutableSortedDictionary<(int, int), int> Creases)
{
    /// <summary>The thickness of the matter that stays around each step, in mm (sheet 3.6).</summary>
    public ImmutableSortedDictionary<Guid, double> Kept { get; init; } = ImmutableSortedDictionary<Guid, double>.Empty;

    public static FreeFormRecord Start(long x, long y, long z) => new(x, y, z,
        ImmutableSortedDictionary<int, Vector3D>.Empty, ImmutableSortedDictionary<(int, int), int>.Empty);

    /// <summary>The grid that the pulls move, for the present size of the box or of the cylinder.</summary>
    public (StartGrid? Grid, ErrorDetail? Fault) Grid(Command made) => ((IFreeableStep)ShapeStepList.Of(made)!).Grid(X, Y, Z);

    /// <summary>The place of each point of the cage.</summary>
    public IReadOnlyList<Vector3D> Points(StartGrid grid) =>
        [.. grid.Points.Select((point, index) => Offsets.TryGetValue(index, out var moved) ? point + moved : point)];

    /// <summary>The crease of each edge that is not smooth.</summary>
    public IReadOnlyDictionary<(int, int), int> AllCreases(StartGrid grid)
    {
        var all = new Dictionary<(int, int), int>(grid.Creases);
        foreach (var (edge, crease) in Creases)
            all[edge] = crease;
        return all;
    }

    /// <summary>
    /// The form after a movement of points. <paramref name="mirror"/> names the axes across the middle planes: "", "x", "y"
    /// or "xy". Each point takes the mean of the movements that reach it: thus a point on the plane stays on the plane, and
    /// two selected points that are images of each other do not add their movements (sheet forme-libre, section 3.3).
    /// </summary>
    public FreeFormRecord Moved(StartGrid grid, IEnumerable<int> points, Vector3D movement, string mirror)
    {
        var sums = new SortedDictionary<int, (Vector3D Sum, int Count)>();
        var selected = points.ToHashSet();
        string[] images = mirror switch { "" => [""], "x" => ["", "x"], "y" => ["", "y"], _ => ["", "x", "y", "xy"] };
        foreach (var image in images)
        {
            var (x, y) = (image.Contains('x'), image.Contains('y'));
            var turned = new Vector3D(x ? -movement.X : movement.X, y ? -movement.Y : movement.Y, movement.Z);
            foreach (var point in selected)
            {
                var other = x ? grid.Across('x', point) : point;
                other = y ? grid.Across('y', other) : other;
                sums.TryGetValue(other, out var sum);
                sums[other] = (sum.Sum + turned, sum.Count + 1);
            }
        }
        var offsets = Offsets.ToBuilder();
        foreach (var (point, (sum, count)) in sums)
            offsets[point] = (offsets.TryGetValue(point, out var before) ? before : default) + sum * (1.0 / count);
        return this with { Offsets = offsets.ToImmutable() };
    }

    /// <summary>The skin of the form for the present size, or the reason why the cage gives no good skin.</summary>
    public (FreeSkin? Skin, ErrorDetail? Fault) Skin(Command made, CancellationToken ct = default)
    {
        var (grid, counts) = Grid(made);
        if (grid is null)
            return (null, counts);
        var (points, creases) = (Points(grid), AllCreases(grid));
        if (FreeForm.Cage.Fault(points, grid.Faces, creases) is { } fault)
            return (null, new(DiagnosticCodes.CageInvalid, fault));
        var skin = FreeSkin.ByRuleR1(new Cage(points, grid.Faces, creases));
        return SkinCheck.Fault(skin, ct) is { } bad ? (null, bad) : (skin, null);
    }
}
