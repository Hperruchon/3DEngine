using Design.Mechanics;
using Design.Mechanics.Solid;
using Design.Tests.Mechanics.Solids;

// The long cases of the stress at one place (row S8.6, ADR-0835). Each stress must be inside the tolerance of its case, and its own error must hold the number of the case.
internal static class StressCases
{
    private static readonly Vector3D None = new(0, 0, 0);
    private static readonly Vector3D[] Axes = [new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)];

    // SOL-30: each point of the two faces of the ball.
    public static string? Ball(string text)
    {
        double[] lines = [0, 7, 15, 23, 31];
        static bool IsInside(Vector3D place, Vector3D outward) => place.Unit().Dot(outward) < -0.9;
        var ball = new Part(new Grid(lines, lines, lines, Shapes.EighthOfBall(20, 30, 32)), 2000, 0.3, Flat, (place, outward) => IsInside(place, outward) ? outward * -1 : None);
        var (hoopInside, tolerance) = BoxGrids.Case(text, "hoop stress on the inside face");
        // The formula of the case at each radius, and its radial part.
        static (double Radial, double Hoop) Exact(double radius) => (8000 / 19000.0 * (1 - 27000 / (radius * radius * radius)), 8000 / 19000.0 * (1 + 27000 / (2 * radius * radius * radius)));
        if (Math.Abs(Exact(20).Hoop - hoopInside) > 1e-9)
            return "the formula is not the one of the case";
        foreach (var point in ball.Finest.Surface((place, outward) => Math.Abs(place.Unit().Dot(outward)) > 0.9))
        {
            if (ball.Stress.At(point, out var fault) is not { } found)
                return $"{point.PlaceMm}: {fault}";
            var (way, (radial, hoop)) = (point.PlaceMm.Unit(), Exact(point.PlaceMm.Length()));
            SymmetricMatrix exact = new(hoop + (radial - hoop) * way.X * way.X, hoop + (radial - hoop) * way.Y * way.Y, hoop + (radial - hoop) * way.Z * way.Z,
                (radial - hoop) * way.X * way.Y, (radial - hoop) * way.X * way.Z, (radial - hoop) * way.Y * way.Z);
            var off = found.StressMPa + exact * -1;
            var size = Math.Sqrt(off.XX * off.XX + off.YY * off.YY + off.ZZ * off.ZZ + 2 * (off.XY * off.XY + off.XZ * off.XZ + off.YZ * off.YZ));
            // On the inside face a direction along the face reads the hoop stress.
            var along = way.Cross(Math.Abs(way.X) < 0.7 ? Axes[0] : Axes[1]).Unit();
            if (!(size <= found.ErrorMPa) || IsInside(point.PlaceMm, point.Outward) && !(Math.Abs((off * along).Dot(along)) <= tolerance))
                return FormattableString.Invariant($"{point.PlaceMm}: {size} MPa off, with an error of {found.ErrorMPa} MPa");
        }
        return Whole(ball);
    }

    // SOL-37.
    public static string? Shaft(string text)
    {
        var circle = Enumerable.Range(0, 64).Select(side => (100 * Math.Cos(side * Math.PI / 32), 100 * Math.Sin(side * Math.PI / 32)));
        double[] sides = [-103, -40, 30, 104];
        var twist = 5e7 / (Math.PI * 1e8 / 2);
        var shaft = new Part(new([0, 125, 250, 375, 500], sides, sides, Shapes.Pulled([circle], 500, None, Axes[1], Axes[2])), 208000, 0.3, grid => Bed(grid, -Axes[0], Axes),
            (place, outward) => outward.X > 0.999 ? Around(place) * twist : None);
        var end = shaft.Finest.Surface((_, outward) => outward.X > 0.999);
        var turn = end.Sum(point => point.AreaMm2 * shaft.MovementMm(point).Dot(Around(point.PlaceMm))) / end.Sum(point => point.AreaMm2 * Around(point.PlaceMm).Dot(Around(point.PlaceMm)));
        if (Off(text, "turn of the end", turn, 0) is { } off)
            return off;
        foreach (var point in shaft.Finest.Surface((place, outward) => Math.Abs(outward.X) < 0.5 && place.X is > 150 and < 350 && Around(place).Length() > 99.9))
            if (shaft.Stress.At(point, out var fault) is not { } found)
                return $"{point.PlaceMm}: {fault}";
            else if (Off(text, "shear stress at the outside", (found.StressMPa * Axes[0]).Dot(Around(point.PlaceMm).Unit()), found.ErrorMPa) is { } wrong)
                return wrong;
        return null;

        static Vector3D Around(Vector3D place) => Axes[0].Cross(place with { X = 0 });
    }

    // SOL-32: one eighth of the strip of 10 mm, and of a strip of 0.5 mm in place of the flat one.
    public static string? Strip(string text)
    {
        var hole = Quarter(10, 10, 48).Reverse().ToList();
        foreach (var (half, places) in new (double, (string, double)[])[] { (5, [("peak, thick strip, middle", 0), ("peak, thick strip, face", 5)]), (0.25, [("peak, flat strip", 0), ("peak of the published fit", 0)]) })
        {
            var solid = Shapes.Pulled([[.. hole, (100, 0), (100, 25), (0, 25)]], half, None, Axes[0], Axes[1]);
            var strip = new Part(new([0, 4, 8, 12, 20, 45, 100], [0, 4, 8, 12, 17, 25], [0, half], solid), 2000, 0.3, Flat, (_, outward) => outward.X > 0.999 ? Axes[0] * 20 : None);
            foreach (var (answer, z) in places)
                if (strip.Reads(text, answer, new(0, 10, z), stress => stress.XX) is { } off)
                    return off;
            if (Whole(strip) is { } fault)
                return fault;
        }
        return null;
    }

    // SOL-38. LE1: a plate of 100 mm with a pull of 10 MPa on its outer side. LE10: 600 mm with a push of 1 MPa on its upper face, and its outer side is held.
    public static string? Ellipse(string text)
    {
        double[] lines = [0, 500, 1000, 1500, 2000, 2600, 3300];
        Part Plate(double height, double[] levels, Func<Grid, IEnumerable<Spring>> held, Func<Vector3D, Vector3D, Vector3D> pushMPa)
            => new(new(lines, lines, levels, Shapes.Pulled([[.. Quarter(3250, 2750, 40), .. Quarter(2000, 1000, 40).Reverse()]], height, None, Axes[0], Axes[1])), 210000, 0.3, held, pushMPa);
        static bool IsOuter(Vector3D place, Vector3D outward) => Math.Abs(outward.Z) < 0.5 && place.X > 1e-3 && place.Y > 1e-3 && place.X * place.X / (3250.0 * 3250) + place.Y * place.Y / (2750.0 * 2750) > 0.8;

        return Plate(100, [0, 100], Flat, (place, outward) => IsOuter(place, outward) ? outward * 10 : None).Reads(text, "LE1, stress at D", new(2000, 0, 50), stress => stress.YY)
            ?? Plate(600, [0, 300, 600], grid => Held(grid), (_, outward) => outward.Z > 0.999 ? Axes[2] * -1 : None).Reads(text, "LE10, stress at D on the upper face", new(2000, 0, 600), stress => stress.YY);

        // Upward, the outer side is held on its middle line only.
        IEnumerable<Spring> Held(Grid grid)
        {
            var outer = grid.Surface(IsOuter);
            var line = outer.Where(point => Math.Abs(grid.PlaceMm(grid.NodesOf(point.Brick)[^1]).Z - 300) < 1e-9).Select(point => point with { PlaceMm = point.PlaceMm with { Z = 300 } });
            return [.. Flat(grid).Where(spring => spring.Direction.Z == 0), .. outer.SelectMany(point => Springs(point, [Axes[0], Axes[1]])), .. line.SelectMany(point => Springs(point, [Axes[2]]))];
        }
    }

    // SOL-27: half of the lid with its tongue. The largest strain on the two edges of the hole, over the strain of a beam with the same movement of its end.
    public static string? Tongue(string text)
    {
        var start = Math.Asin(0.25);
        var hole = Enumerable.Range(0, 49).Select(side => start + (2 * Math.PI - 2 * start) * (48 - side) / 48).Select(angle => (71.2 + 2 * Math.Cos(angle), 12.5 + 2 * Math.Sin(angle)));
        var lid = Shapes.Pulled([[(0, 0), (104.8, 0), (104.8, 12), .. hole, (104.8, 13), (104.8, 31.435), (0, 31.435)]], 2.4, None, Axes[0], Axes[1]);
        double[] x = [0, 30, 55, 65, 68.2, 69.2, 70.2, 71.2, 72.2, 73.4, 76, 83, 92, 104.8], y = [0, 6, 9.6, 10.4, 11.2, 12, 13, 13.8, 14.6, 17, 23, 29.835, 31.435];
        static bool IsEnd(Vector3D place, Vector3D outward) => outward.X > 0.999 && place.X > 104 && place.Y < 12;
        foreach (var (answer, isHeld) in new (string, Func<Vector3D, bool>)[] { ("peak factor, free lid", place => place.Y > 29.835), ("peak factor, held 1 mm behind the root", place => place.X < 68.2) })
        {
            // Half of 1 N on half of the end.
            var part = new Part(new(x, y, [0, 2.4], lid), 2000, 0.35, grid => [.. Flat(grid).Where(spring => spring.Direction.Y == 1), .. Bed(grid, -Axes[2], Axes, isHeld)],
                (place, outward) => IsEnd(place, outward) ? Axes[2] * (0.5 / (12 * 2.4)) : None);
            var end = part.Finest.Surface(IsEnd);
            var movement = end.Sum(point => point.AreaMm2 * part.MovementMm(point).Z) / end.Sum(point => point.AreaMm2);
            var beam = 1.5 * 2.4 * movement / (35.6 * 35.6);
            // A place with no number is not a low place: the calculation gives its reason. The case reads the highest number.
            var largest = (Factor: 0.0, Error: 0.0);
            foreach (var level in new[] { 0, 2.4 })
                foreach (var point in part.Finest.Surface((place, outward) => Math.Abs(outward.Z) < 0.5 && Math.Abs((place.X - 71.2) * (place.X - 71.2) + (place.Y - 12.5) * (place.Y - 12.5) - 4) < 0.2))
                    if (part.Finest.NodesOf(point.Brick).Any(node => Math.Abs(part.Finest.PlaceMm(node).Z - level) < 1e-9))
                    {
                        if (part.Stress.At(point with { PlaceMm = point.PlaceMm with { Z = level } }, out _) is not { } found)
                            continue;
                        var pulls = found.PrincipalMPa;
                        var factor = pulls.Max(pull => Math.Abs(1.35 * pull - 0.35 * pulls.Sum())) / 2000 / beam;
                        if (factor > largest.Factor)
                            largest = (factor, 1.35 * found.ErrorMPa / 2000 / beam);
                    }
            if ((Off(text, answer, largest.Factor, largest.Error) ?? (largest.Factor < BoxGrids.Case(text, "peak factor of the law, on the safe side").Value ? null : "above the law")) is { } off)
                return off;
        }
        return null;
    }

    private static IEnumerable<(double, double)> Quarter(double alongX, double alongY, int sides)
        => Enumerable.Range(0, sides + 1).Select(side => (side == sides ? 0 : alongX * Math.Cos(side * Math.PI / 2 / sides), side == 0 ? 0 : alongY * Math.Sin(side * Math.PI / 2 / sides)));

    // Each flat side at 0 holds its own direction only.
    private static IEnumerable<Spring> Flat(Grid grid) => Axes.SelectMany(axis => Bed(grid, -axis, [axis], place => place.Dot(axis) < 1e-6));

    private static IEnumerable<Spring> Bed(Grid grid, Vector3D side, Vector3D[] directions, Func<Vector3D, bool>? isThere = null)
        => grid.Surface((place, outward) => outward.Dot(side) > 0.999999 && (isThere is null || isThere(place))).SelectMany(point => Springs(point, directions));

    private static IEnumerable<Spring> Springs(SurfacePoint point, Vector3D[] directions) => directions.Select(direction => new Spring(point, direction, 1e8 * point.AreaMm2));

    // No place of the part is without a number, and the highest one is not under a place that the case names.
    private static string? Whole(Part part) => part.Stress.HighestOfPart().NotKnown is { Count: > 0 } notKnown ? "not known: " + string.Join(", ", notKnown) : null;

    private static string? Off(string text, string answer, double found, double error) => BoxGrids.Case(text, answer) is var (value, tolerance) && Math.Abs(found - value) <= tolerance && (error == 0 || Math.Abs(found - value) <= error)
        ? null : FormattableString.Invariant($"{answer}: {found} with an error of {error}, and not {value}");

    // A part that is solved on three grids.
    private sealed class Part
    {
        private readonly double[] finest;

        public Grid Finest { get; }

        public StressStudy Stress { get; }

        public Part(Grid first, double stiffness, double contraction, Func<Grid, IEnumerable<Spring>> held, Func<Vector3D, Vector3D, Vector3D> pushMPa)
        {
            Grid[] grids = [first, first.Halved(), first.Halved().Halved()];
            var movements = grids.Select(grid =>
            {
                var loads = new double[3 * grid.NodeCount];
                foreach (var point in grid.Surface((_, _) => true))
                    foreach (var (node, part) in grid.NodesOf(point.Brick).Zip(grid.Parts(point)))
                        for (var axis = 0; axis < 3; axis++)
                            loads[3 * node + axis] += part * point.AreaMm2 * pushMPa(point.PlaceMm, point.Outward).Dot(Axes[axis]);
                var solid = HeldSolid.Of(grid, [.. held(grid)], stiffness, contraction, Environment.ProcessorCount, out var fault);
                return solid?.Move(loads, out fault)?.MovementsMm ?? throw new InvalidOperationException($"no movement: {fault}");
            }).ToArray();
            (Finest, finest) = (grids[2], movements[2]);
            // Nobody knows the push on a side that a spring holds.
            var springs = held(Finest).Select(spring => (spring.Point.Brick, spring.Point.PlaceMm)).ToHashSet();
            Stress = new(grids, movements, stiffness, contraction, point => springs.Contains((point.Brick, point.PlaceMm)) ? null : pushMPa(point.PlaceMm, point.Outward));
        }

        public Vector3D MovementMm(SurfacePoint point)
            => Finest.NodesOf(point.Brick).Zip(Finest.Parts(point)).Aggregate(None, (sum, one) => sum + new Vector3D(finest[3 * one.First], finest[3 * one.First + 1], finest[3 * one.First + 2]) * one.Second);

        public string? Reads(string text, string answer, Vector3D place, Func<SymmetricMatrix, double> read)
            => Stress.At(Finest.Surface((_, _) => true).MinBy(point => (point.PlaceMm - place).Length()), out var fault) is { } found ? Off(text, answer, read(found.StressMPa), found.ErrorMPa) : $"{answer}: {fault}";
    }
}
