using Design.Mechanics;

namespace Design.Core.FreeForm;

/// <summary>The cage of a free shape: its points, its closed faces and the creases of its edges (sheet forme-libre, section 3.1).</summary>
/// <remarks>A point keeps its index for life. A point that no face uses is a removed point.</remarks>
public sealed class Cage
{
    public const int Sharp = 255;
    public const int MostCorners = 12_500;

    // The numbers of the calculation stay finite.
    private const double Farthest = 1e9;

    /// <param name="creases">The value of an edge, by its two points with the smaller index first. An edge that is not here has 0.</param>
    public Cage(IReadOnlyList<Vector3D> points, IReadOnlyList<IReadOnlyList<int>> faces, IReadOnlyDictionary<(int, int), int> creases)
    {
        if (Fault(points, faces, creases) is { } fault)
            throw new ArgumentException(fault);
        var starts = new int[faces.Count + 1];
        for (var face = 0; face < faces.Count; face++)
            starts[face + 1] = starts[face] + faces[face].Count;
        var cornerCreases = faces.SelectMany(face => face.Select((point, i) => creases.GetValueOrDefault(Key(point, face[(i + 1) % face.Count])))).ToArray();
        Net = new CageNet([.. points], starts, [.. faces.SelectMany(face => face)], cornerCreases);
    }

    internal CageNet Net { get; }

    /// <summary>Why these points, faces and creases are not a cage. Null when they are one.</summary>
    public static string? Fault(IReadOnlyList<Vector3D> points, IReadOnlyList<IReadOnlyList<int>> faces, IReadOnlyDictionary<(int, int), int> creases)
    {
        if (points.Any(point => !(Math.Abs(point.X) <= Farthest && Math.Abs(point.Y) <= Farthest && Math.Abs(point.Z) <= Farthest)))
            return $"A point is not a number, or it is more than {Farthest} mm from the origin.";
        if (faces.Count == 0 || faces.Sum(face => (long)face.Count) > MostCorners)
            return $"The cage has no face, or more than {MostCorners} face corners.";
        // At each point, the step around it: from the point before it on a face to the point after it.
        var around = new Dictionary<int, Dictionary<int, int>>();
        foreach (var face in faces)
        {
            if (face.Count is < 3 or > 64 || face.Distinct().Count() != face.Count || face.Any(point => point < 0 || point >= points.Count))
                return "A face does not have 3 to 64 different points of the cage.";
            for (var i = 0; i < face.Count; i++)
            {
                if (!around.TryGetValue(face[i], out var steps))
                    around[face[i]] = steps = [];
                if (!steps.TryAdd(face[(i + face.Count - 1) % face.Count], face[(i + 1) % face.Count]))
                    return "An edge has two faces that turn the same way.";
            }
        }
        foreach (var (point, steps) in around)
        {
            var (first, count) = (steps.First().Key, 0);
            var next = first;
            do
            {
                if (!steps.TryGetValue(next, out next))
                    return $"The cage is open at the point {point}.";
                count++;
            }
            while (next != first && count < steps.Count);
            if (next != first || count != steps.Count || count < 3)
                return $"The faces at the point {point} are not one turn of three faces or more.";
        }
        foreach (var ((a, b), crease) in creases)
            if (a >= b || !around.TryGetValue(a, out var steps) || !steps.ContainsKey(b) || crease is not (>= 0 and <= 4 or Sharp))
                return $"The crease {crease} of {a}:{b} is not 0 to 4 or {Sharp}, or it is on no edge.";
        return null;
    }

    private static (int, int) Key(int a, int b) => a < b ? (a, b) : (b, a);
}
