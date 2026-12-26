namespace Design.Mechanics.Solid;

// One small flat piece of the outside of a part: the places of its three corners, and how far each one moves. Stress: the one at its middle, or null with the reason in Fault.
public sealed record BentPiece(IReadOnlyList<Vector3D> PlacesMm, IReadOnlyList<Vector3D> MovementsMm, PointStress? Stress, SolidFault? Fault);

// The outside of a part under its load, for a drawing only (row S8.11). It says nothing that the answer of the study does not say.
public sealed record BentPart(IReadOnlyList<BentPiece> Pieces)
{
    // The longest side of a piece, as a part of the diagonal of the part, where the bricks of the grid are not larger (choice).
    private const double LongestSide = 1.0 / 40;

    // How far a place goes into the material to find its brick, as a part of a brick. The first one that finds a brick counts (choice).
    private static readonly double[] Inside = [1e-6, 1e-4, 1e-2, 0.1];

    // The words of the drawing, from "little" to "much": five parts of the highest stress that a piece has.
    public const int Bands = 5;

    public double HighestMPa { get; } = Pieces.Max(piece => piece.Stress?.SizeMPa) ?? 0;

    public int? BandOf(BentPiece piece) => piece?.Stress is { } stress ? HighestMPa > 0 ? Math.Min((int)(stress.SizeMPa / HighestMPa * Bands), Bands - 1) : 0 : null;

    // Null when a corner has no movement: a drawing with a hole would show a form that nobody calculated.
    public static BentPart? Of(ClosedSolid solid, GridStudy study, CancellationToken stop)
    {
        var grid = study.Grid;
        var brick = Enumerable.Range(0, grid.CopyCount).Where(grid.IsFull).Select(copy => grid.SizeMm(copy)).Max(size => Math.Max(size.X, Math.Max(size.Y, size.Z)));
        var longest = Math.Max(brick, (solid.Most - solid.Least).Length() * LongestSide);
        var pieces = new List<BentPiece>();
        foreach (var (triangle, face) in solid.Triangles.Zip(solid.FaceOf))
        {
            var outward = solid.Faces[face].Outward;
            foreach (var corners in Split(triangle, longest))
            {
                stop.ThrowIfCancellationRequested();
                var middle = (corners[0] + corners[1] + corners[2]) * (1.0 / 3);
                var movements = corners.Select(corner => CopyAt(corner, middle) is { } copy ? grid.MovementAt(study.Finest.MovementsMm, copy, corner) : new Vector3D(double.NaN, 0, 0)).ToArray();
                if (!movements.All(movement => double.IsFinite(movement.Length())) || CopyAt(middle, middle) is not { } its)
                    return null;
                var stress = study.Stress.Near(its, middle, outward, out var fault);
                pieces.Add(new(corners, movements, stress, fault));
            }

            int? CopyAt(Vector3D place, Vector3D middle) => Inside.SelectMany(part => grid.CopiesAt(place + (middle - place) * part - outward * (part * brick))).Select(copy => (int?)copy).FirstOrDefault();
        }

        return pieces.Count > 0 ? new(pieces) : null;
    }

    // Two pieces with one side cut it at the same place, thus the drawing has no gap.
    private static IEnumerable<Vector3D[]> Split(Vector3D[] corners, double longestMm)
    {
        var first = Enumerable.Range(0, 3).MaxBy(at => (corners[(at + 1) % 3] - corners[at]).Length());
        var (a, b, c) = (corners[first], corners[(first + 1) % 3], corners[(first + 2) % 3]);
        if ((b - a).Length() <= longestMm)
            return [corners];
        var middle = (a + b) * 0.5;
        return Split([a, middle, c], longestMm).Concat(Split([middle, b, c], longestMm));
    }
}
