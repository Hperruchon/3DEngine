namespace Design.Mechanics.Solid;

// The lines of the first of the three grids of a closed solid (docs/design/sheets/resistance.md, sections B3 and B6). A line goes through each flat face that is parallel to
// the lines, and through each place where the surface turns back. Other lines fill the space between them.
internal static class FirstGrid
{
    // The bricks that the material of the part would fill, and the fewest bricks along the longest direction (choice). ADR-0404: one or two long bricks see no movement at all.
    private const double Bricks = 12;
    private const double FewestAlong = 4;

    // Two flat faces nearer than this part of the wanted brick have one line: a flatter brick than that costs digits (choice).
    private const double Flattest = 0.01;

    // A place where a round face turns back needs no line of its own beside another line. This is the part of the wanted brick.
    private const double Beside = 0.25;

    public static double[][] Of(ClosedSolid solid, CancellationToken stop)
    {
        var size = solid.Most - solid.Least;
        var wanted = Math.Max(size.X, Math.Max(size.Y, size.Z)) / FewestAlong;
        // The side of a cube with this part of the volume, in steps that only go down to it. A power would not give the same bits on each machine.
        var volume = solid.VolumeMm3 / Bricks;
        for (var next = wanted; ; wanted = next)
        {
            next = (2 * wanted + volume / (wanted * wanted)) / 3;
            if (!(next < wanted))
                break;
        }
        return [Along(corner => corner.X), Along(corner => corner.Y), Along(corner => corner.Z)];

        double[] Along(Func<Vector3D, double> place)
        {
            var near = ClosedSolid.Near * Math.Max(Math.Abs(place(solid.Least)), Math.Abs(place(solid.Most)));
            var fixedOnes = new List<double> { place(solid.Least), place(solid.Most) };
            Take(FlatPlaces(solid, place, near), Flattest);
            Take(TurnedPlaces(solid, place, near, stop), Beside);
            fixedOnes.Sort();
            return [.. fixedOnes.Zip(fixedOnes.Skip(1)).SelectMany(pair => Enumerable.Range(0, Count(pair)).Select(part => pair.First + (pair.Second - pair.First) * part / Count(pair))), fixedOnes[^1]];

            void Take(IEnumerable<double> places, double apart)
            {
                foreach (var one in places.Order())
                {
                    stop.ThrowIfCancellationRequested();
                    if (fixedOnes.TrueForAll(other => Math.Abs(one - other) >= apart * wanted))
                        fixedOnes.Add(one);
                }
            }

            // Each brick is at most as long as the wanted one.
            int Count((double First, double Second) pair) => checked((int)Math.Ceiling((pair.Second - pair.First) / wanted * (1 - 1e-9)));
        }
    }

    // Where the triangles that the lines never cross are.
    private static IEnumerable<double> FlatPlaces(ClosedSolid solid, Func<Vector3D, double> place, double near)
        => solid.Triangles.Where(corners => corners.Max(place) - corners.Min(place) <= near).Select(corners => place(corners[0]));

    // Where the surface turns back: corners at one place, tied by edges, with each corner around them on one side.
    private static IEnumerable<double> TurnedPlaces(ClosedSolid solid, Func<Vector3D, double> place, double near, CancellationToken stop)
    {
        var beside = solid.Triangles.SelectMany(corners => corners.SelectMany(one => corners.Where(other => other != one).Select(other => (one, other)))).ToLookup(edge => edge.one, edge => edge.other);
        var seen = new HashSet<Vector3D>();
        foreach (var first in beside.Select(corner => corner.Key))
        {
            if (!seen.Add(first))
                continue;
            var (group, isAbove, isBelow) = (new List<Vector3D> { first }, false, false);
            for (var next = 0; next < group.Count; next++)
            {
                stop.ThrowIfCancellationRequested();
                foreach (var other in beside[group[next]])
                {
                    (isAbove, isBelow) = (isAbove || place(other) > place(first) + near, isBelow || place(other) < place(first) - near);
                    if (Math.Abs(place(other) - place(first)) <= near && seen.Add(other))
                        group.Add(other);
                }
            }
            if (!(isAbove && isBelow))
                yield return place(first);
        }
    }
}
