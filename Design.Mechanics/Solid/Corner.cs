namespace Design.Mechanics.Solid;

// The stress at one place of the material, and how far it can be from the stress with no grid error (ADR-0835). ErrorMPa holds for the size of the whole difference: the square
// root of the sum of the nine squares. It is an estimate from three grids, not a proof.
public readonly record struct PointStress(Vector3D PlaceMm, SymmetricMatrix StressMPa, double ErrorMPa)
{
    // The stress of von Mises changes at most by this factor times the size of a difference: the square root of 1.5.
    private const double MisesOverSize = 1.224744871391589;

    // The larger one of the stress of von Mises and of the largest pull or push along one direction. A material that yields reads the first one, a brittle one the second.
    public double SizeMPa => Math.Max(MisesMPa, PrincipalMPa.Max(Math.Abs));

    // A limit is compared with this one.
    public double AtMostMPa => SizeMPa + MisesOverSize * ErrorMPa;

    public double MisesMPa
    {
        get
        {
            var (one, two, three) = (StressMPa.XX - StressMPa.YY, StressMPa.YY - StressMPa.ZZ, StressMPa.ZZ - StressMPa.XX);
            return Math.Sqrt((one * one + two * two + three * three) / 2 + 3 * (StressMPa.XY * StressMPa.XY + StressMPa.XZ * StressMPa.XZ + StressMPa.YZ * StressMPa.YZ));
        }
    }

    // The three pulls along the directions that have no shear, in no order. A push is negative. Each turn removes one shear, and the square roots are its only functions.
    public double[] PrincipalMPa
    {
        get
        {
            double[,] m = { { StressMPa.XX, StressMPa.XY, StressMPa.XZ }, { StressMPa.XY, StressMPa.YY, StressMPa.YZ }, { StressMPa.XZ, StressMPa.YZ, StressMPa.ZZ } };
            for (var turn = 0; turn < 30; turn++)
            {
                var (i, j, k) = (turn % 3 / 2, turn % 3 == 0 ? 1 : 2, 2 - turn % 3);
                if (m[i, j] == 0)
                    continue;
                var half = (m[j, j] - m[i, i]) / (2 * m[i, j]);
                var tangent = (half < 0 ? -1 : 1) / (Math.Abs(half) + Math.Sqrt(half * half + 1));
                var cosine = 1 / Math.Sqrt(tangent * tangent + 1);
                var (first, second) = (m[k, i], m[k, j]);
                (m[i, i], m[j, j], m[i, j], m[j, i]) = (m[i, i] - tangent * m[i, j], m[j, j] + tangent * m[i, j], 0, 0);
                m[k, i] = m[i, k] = cosine * (first - tangent * second);
                m[k, j] = m[j, k] = cosine * (second + tangent * first);
            }
            return [m[0, 0], m[1, 1], m[2, 2]];
        }
    }
}

// Highest: the place where the stress can be the highest, of the places that have a number. NotKnown: each reason that takes the number away, and the place where the finest grid
// shows the most there. A place that cannot be the highest
// one is not there. While NotKnown has a line, Highest is not the highest stress of the part, and nobody says "good" from it.
// NotReadMm: nobody reads a stress up to this distance from a support, along each axis. It is two times the largest brick of the first grid there, or 0 with no support.
public sealed record HighestStress(PointStress? Highest, IReadOnlyList<(SolidFault Why, Vector3D PlaceMm)> NotKnown, double NotReadMm);

// Reads the stress of one part on three grids, the coarsest first (docs/design/sheets/resistance.md, section B6, and ADR-0835).
// pushMPa: the force on each mm2 of a surface point of the finest grid, or null where nobody knows it, as on a support. nearSupport: the reason of a brick of the first grid. layers: as in SolidQuestion.
public sealed class StressStudy(IReadOnlyList<Grid> grids, IReadOnlyList<double[]> movementsMm, double stiffnessMPa, double sideContraction,
    Func<SurfacePoint, Vector3D?> pushMPa, Func<int, SolidFault?>? nearSupport = null, LayeredMaterial? layers = null)
{
    // The error of the movement takes the ratio 1.4142 (ADR-0404). The stress of a place comes closer in a ratio of about 4, and it has no number under 1.4142. The error takes at
    // most this ratio: with it, the true error was at most 0.36 of the error, at about 33000 places of four balls and two shafts (ADR-0835).
    private const double SmallestRatio = 1.4142;
    private const double LargestRatio = 2.5;
    private const double Safety = 1.25;

    // The flat pieces of a round side lose a push of s, their slope, and raise the stress by up to 2 s. A narrow groove raises it by up to 5.2 s, and its two sides turn by 2 s (ADR-0835).
    private const double RiseOverPush = 2;
    private const double RiseOverTurn = 3;

    // Section B6: a stress that still grows by more than 20 % at the last step is a sharp corner, or a form that the bricks do not see
    // well. PlaceFault knows which one, thus this reason never asks to round a place that is round already.
    private const double GrowthOfACorner = 1.2;

    // A step under this part of the highest stress says nothing about a corner and needs no order: the flat pieces of a round hole make such steps (choice).
    private const double SmallStep = 0.05;

    // An error above this part of the highest stress comes from grids that do not see the place yet (choice, as in GridStudy).
    private const double LargestError = 1.0 / 3;

    // Two faces that see each other through the air belong to a round form with a radius of at least their distance over the size of the difference of their directions. The flat
    // pieces of a round side add a turn of up to 8 degrees. A radius under this number of bricks is a form that the three grids do not see, also when it is shallow: they agree on a
    // stress without it. A turn above about 41 degrees is a sharp corner. When a third face has a direction between the two, by Between, the place is round (choices, ADR-0835).
    private const double SmallestRadiusOfBrick = 1.75;
    private const double TurnOfAFlatPiece = 0.14;
    private const double SameDirection = 0.75;
    private const double Between = 0.1;
    private const double InFront = 1e-6;

    private readonly StressField[] fields = [.. grids.Zip(movementsMm, (grid, movements) => new StressField(grid, movements, stiffnessMPa, sideContraction, layers?.Stiffness()))];

    // The faces of the finest grid by brick: the points of the material in one brick with one direction out of it.
    private readonly Lazy<ILookup<int, Face>> faces = new(() => grids[2].Surface((_, _) => true).GroupBy(point => (point.Brick, point.Outward))
        .ToLookup(face => face.Key.Brick, face => new Face([.. face])));
    private double? scale;

    private sealed class Face
    {
        private readonly Vector3D middleMm;
        private readonly double radiusMm;
        private readonly double lowestMm;
        private readonly double highestMm;

        public Face(SurfacePoint[] points)
        {
            Points = points;
            middleMm = points.Aggregate(new Vector3D(0, 0, 0), (sum, point) => sum + point.PlaceMm) * (1.0 / points.Length);
            radiusMm = points.Max(point => (point.PlaceMm - middleMm).Length());
            lowestMm = points.Min(point => point.PlaceMm.Dot(Outward));
            highestMm = points.Max(point => point.PlaceMm.Dot(Outward));
        }

        public SurfacePoint[] Points { get; }
        public Vector3D Outward => Points[0].Outward;

        // The three first comparisons are cheap and take most faces away.
        public bool Sees(SurfacePoint from, double reachMm, double inFrontMm)
        {
            if (reachMm <= 0 || lowestMm - from.PlaceMm.Dot(Outward) >= -inFrontMm)
                return false;
            var middle = middleMm - from.PlaceMm;
            return middle.Length() <= reachMm + radiusMm && middle.Dot(from.Outward) + radiusMm > inFrontMm && Points.Any(there => there.PlaceMm - from.PlaceMm is var way
                && way.Length() <= reachMm && way.Dot(from.Outward) > inFrontMm && way.Dot(Outward) < -inFrontMm);
        }

        // The lip of a groove: a face with nearly the same direction, and the place is under it. The wall of a round hole has none.
        public bool IsLipOf(SurfacePoint from, double reachMm, double inFrontMm) =>
            highestMm - from.PlaceMm.Dot(Outward) > inFrontMm && Outward.Dot(from.Outward) >= SameDirection && (middleMm - from.PlaceMm).Length() <= reachMm + radiusMm
            && Points.Any(there => there.PlaceMm - from.PlaceMm is var way && way.Length() <= reachMm && way.Dot(Outward) > inFrontMm);
    }

    private readonly record struct Reading(SymmetricMatrix First, SymmetricMatrix Second, SymmetricMatrix Third, double RestMPa)
    {
        public double SizeMPa => new PointStress(default, Third, 0).SizeMPa;
        public double FirstGridStep => Size(Second, First);
        public double LastStep => Size(Third, Second);

        // The error with the slowest order that the grids can have, thus it needs no order.
        public double SlowestErrorMPa => Safety / (SmallestRatio - 1) * Math.Max(FirstGridStep, LastStep) + RestMPa;
    }

    // The stress at a point of the surface of the finest grid, or null with its reason.
    public PointStress? At(SurfacePoint point, out SolidFault? fault)
    {
        fault = PlaceFault(point);
        return fault is null && Read(point) is var reading ? Judge(point, reading, scale ??= Highest(default).Scale, out fault) : null;
    }

    // The stress at the point of the grid nearest to a place on the surface of its brick: the push is known at the points of the grid only.
    internal PointStress? Near(int brick, Vector3D placeMm, Vector3D outward, out SolidFault? fault) => At(faces.Value[brick].Where(face => face.Outward.Dot(outward) >= SameDirection)
        .SelectMany(face => face.Points).DefaultIfEmpty(new(brick, placeMm, outward, 0)).MinBy(point => (point.PlaceMm - placeMm).Length()), out fault);

    // Looks at the point of each face in each brick where the finest grid shows the most, and at the middle of each brick, thus also under a push on a small place.
    public HighestStress HighestOfPart(CancellationToken stop = default)
    {
        (var answer, scale) = Highest(stop);
        return answer;
    }

    private (HighestStress Answer, double Scale) Highest(CancellationToken stop)
    {
        var grid = grids[2];
        var middles = Enumerable.Range(0, grid.CopyCount).Where(grid.IsFull).Select(copy => new[] { new SurfacePoint(copy, grid.MiddleMm(copy), default, 0) }).Where(point => grid.IsIn(point[0].Brick, point[0].PlaceMm));
        var read = faces.Value.SelectMany(brick => brick.Select(face => face.Points)).Concat(middles).Select(points =>
        {
            stop.ThrowIfCancellationRequested();
            var most = points.MaxBy(point => new PointStress(default, fields[2].Smooth(point.Brick, point.PlaceMm), 0).SizeMPa);
            return (Point: most, Fault: points.Select(PlaceFault).FirstOrDefault(fault => fault is not null), Reading: Read(most));
        }).ToList();
        var largest = read.Where(one => one.Fault is null).Select(one => one.Reading.SizeMPa).DefaultIfEmpty(0).Max();

        PointStress? highest = null;
        var noNumber = new List<(SolidFault Why, SurfacePoint Point, Reading Reading, bool IsOfTheGrids)>();
        foreach (var (point, placeFault, reading) in read)
        {
            var fault = placeFault;
            if (fault is null && Judge(point, reading, largest, out fault) is { } stress)
                highest = highest is null || stress.AtMostMPa > highest.Value.AtMostMPa ? stress : highest;
            else
                noNumber.Add((fault!.Value, point, reading, placeFault is null));
        }
        // A place where only the grids do not agree takes nothing away when its largest error leaves it under the highest stress. A value that is not a number is not under it.
        var notKnown = noNumber.Where(one => !(one.IsOfTheGrids && new PointStress(default, one.Reading.Third, one.Reading.SlowestErrorMPa).AtMostMPa <= highest?.AtMostMPa))
            .GroupBy(one => one.Why).OrderBy(same => same.Key).Select(same => (same.Key, same.MaxBy(one => one.Reading.SizeMPa).Point.PlaceMm));
        var notRead = nearSupport is null ? 0 : 2 * Enumerable.Range(0, grids[0].CopyCount).Where(copy => grids[0].IsFull(copy) && nearSupport(copy) is not null)
            .Select(copy => grids[0].SizeMm(copy)).Select(size => Math.Max(size.X, Math.Max(size.Y, size.Z))).DefaultIfEmpty(0).Max();
        return (new(highest, [.. notKnown], notRead), largest);
    }

    private Reading Read(SurfacePoint point)
    {
        var second = grids[2].CopyBefore(point.Brick, grids[1]);
        int[] copies = [second < 0 ? -1 : grids[1].CopyBefore(second, grids[0]), second, point.Brick];
        if (copies.Min() < 0)
            return new(default, default, default, double.NaN);
        var stresses = fields.Zip(copies, (field, copy) => field.Smooth(copy, point.PlaceMm)).ToArray();
        // Two looks at the finest grid alone: the stress of the brick itself, and the push on the surface that the stress must hold.
        var rest = Size(fields[2].Raw(point.Brick, point.PlaceMm), stresses[2]);
        if (pushMPa(point) is { } push)
            rest += RiseOverPush * (stresses[2] * point.Outward - push).Length();
        rest += RiseOverTurn * TurnOfAGroove(point) * new PointStress(default, stresses[2], 0).SizeMPa;
        return new(stresses[0], stresses[1], stresses[2], rest);
    }

    private static PointStress? Judge(SurfacePoint point, Reading reading, double largestMPa, out SolidFault? fault)
    {
        var (firstStep, lastStep) = (reading.FirstGridStep, reading.LastStep);
        var ratio = firstStep / lastStep;
        var isSmall = Math.Max(firstStep, lastStep) <= SmallStep * largestMPa;
        var grows = reading.SizeMPa > GrowthOfACorner * new PointStress(default, reading.Second, 0).SizeMPa;
        var error = isSmall ? reading.SlowestErrorMPa
            : Safety / (Math.Clamp(ratio, SmallestRatio, LargestRatio) - 1) * Math.Max(lastStep, firstStep / LargestRatio) + reading.RestMPa;
        // Each comparison is false for a value that is not a number.
        fault = isSmall || lastStep == 0 || ratio >= SmallestRatio && !(grows && lastStep > SmallStep * largestMPa) ? null : grows ? SolidFault.StressNotAccurate : SolidFault.NotOrderly;
        fault ??= error <= LargestError * largestMPa ? null : SolidFault.StressNotAccurate;
        return fault is null ? new(point.PlaceMm, reading.Third, error) : null;
    }

    // The reasons that need no stress. The three grids can agree on a wrong stress when none of them sees the form: a hole much smaller than a brick changes no movement.
    private SolidFault? PlaceFault(SurfacePoint point)
    {
        var grid = grids[2];
        var second = grid.CopyBefore(point.Brick, grids[1]);
        if (second >= 0 && grids[1].CopyBefore(second, grids[0]) is >= 0 and var first && nearSupport?.Invoke(first) is { } fault)
            return fault;
        var (brick, near) = Around(point);
        var seen = near.Where(other =>
            other.Sees(point, brick * Math.Min(1, SmallestRadiusOfBrick * ((other.Outward - point.Outward).Length() - TurnOfAFlatPiece)), InFront * brick)).Select(other => other.Outward).ToList();
        // A face with a direction between the two makes the place round: the bricks are too large for it, and nobody has to round it.
        return seen.Select(other => (SolidFault?)(other.Dot(point.Outward) >= SameDirection || seen.Any(between =>
            Math.Min(between.Dot(point.Outward), between.Dot(other)) > other.Dot(point.Outward) + Between) ? SolidFault.StressNotAccurate : SolidFault.SharpCorner)).Min();
    }

    // The largest difference of two directions in a groove at the place, or 0 where there is no groove. PlaceFault takes a turn of 8 degrees for a flat piece of a round side.
    // A lip nearer than one brick shows that it is not one, and that the grids do not see the form.
    private double TurnOfAGroove(SurfacePoint point)
    {
        var (brick, near) = Around(point);
        Vector3D[] sides = [point.Outward, .. near.Where(other => other.Sees(point, brick * Math.Min(1, SmallestRadiusOfBrick * (other.Outward - point.Outward).Length()), InFront * brick)).Select(other => other.Outward)];
        return sides.Length > 1 && near.Any(other => other.IsLipOf(point, brick, InFront * brick)) ? sides.Max(one => sides.Max(other => (one - other).Length())) : 0;
    }

    private (double BrickMm, IEnumerable<Face> Near) Around(SurfacePoint point)
    {
        var size = grids[2].SizeMm(point.Brick);
        return (Math.Max(size.X, Math.Max(size.Y, size.Z)), grids[2].NodesOf(point.Brick).SelectMany(grids[2].CopiesWith).Distinct().SelectMany(copy => faces.Value[copy]));
    }

    private static double Size(SymmetricMatrix one, SymmetricMatrix other)
    {
        var d = one + other * -1;
        return Math.Sqrt(d.XX * d.XX + d.YY * d.YY + d.ZZ * d.ZZ + 2 * (d.XY * d.XY + d.XZ * d.XZ + d.YZ * d.YZ));
    }
}

// The stress on one grid. A brick that is cut can have a stress that is far off at one point, so a smooth curve of the second order through the brick and those around it gives it.
internal sealed class StressField(Grid grid, double[] movementsMm, double stiffnessMPa, double sideContraction, double[]? layered)
{
    // The two places of a brick, along each direction, where the slope of its movement is the most exact: the points of Gauss.
    private static readonly double[] Best = [(1 - Math.Sqrt(1.0 / 3)) / 2, (1 + Math.Sqrt(1.0 / 3)) / 2];

    private const int Terms = 10;

    // Holds back the terms that the bricks around do not show: in a wall of one brick, the second order. The value at the middle is free.
    private const double HoldOfFirstOrder = 1e-6;
    private const double HoldOfSecondOrder = 1e-3;

    private readonly Dictionary<int, (Vector3D PlaceMm, double[] Stress)[]> samples = [];
    private readonly Dictionary<int, double[,]> curves = [];

    // The stress of the brick itself.
    public SymmetricMatrix Raw(int copy, Vector3D placeMm)
    {
        var (slopes, nodes) = (Element27.SlopesAt(grid.PartOf(copy, placeMm), grid.SizeMm(copy)), grid.NodesOf(copy));
        var s = new double[9];
        for (var number = 0; number < 9 * nodes.Length; number++)
            s[number % 9] += movementsMm[3 * nodes[number / 9] + number % 9 / 3] * slopes[3 * (number / 9) + number % 3];
        return Of(s);
    }

    // slopes: at 3 x i + j, how much the movement along i changes along j.
    public SymmetricMatrix Of(ReadOnlySpan<double> slopes)
    {
        var s = slopes;
        if (layered is not null)
            return new(Part(s, 0, 0), Part(s, 1, 1), Part(s, 2, 2), Part(s, 0, 1), Part(s, 0, 2), Part(s, 1, 2));
        var shear = stiffnessMPa / (2 * (1 + sideContraction));
        var all = stiffnessMPa * sideContraction / ((1 + sideContraction) * (1 - 2 * sideContraction)) * (s[0] + s[4] + s[8]);
        return new(2 * shear * s[0] + all, 2 * shear * s[4] + all, 2 * shear * s[8] + all, shear * (s[1] + s[3]), shear * (s[2] + s[6]), shear * (s[5] + s[7]));

        // The numbers of a print with its layers (LayeredMaterial).
        double Part(ReadOnlySpan<double> slopes, int one, int other)
        {
            var sum = 0.0;
            for (var number = 0; number < 9; number++)
                sum += layered[27 * one + 9 * other + number] * slopes[number];
            return sum;
        }
    }

    public SymmetricMatrix Smooth(int copy, Vector3D placeMm)
    {
        if (!curves.TryGetValue(copy, out var curve))
            curves[copy] = curve = CurveOf(copy);
        var terms = TermsAt(copy, placeMm);
        double Value(int number)
        {
            var sum = 0.0;
            for (var term = 0; term < Terms; term++)
                sum += terms[term] * curve[term, number];
            return sum;
        }
        return new(Value(0), Value(1), Value(2), Value(3), Value(4), Value(5));
    }

    private double[] TermsAt(int copy, Vector3D placeMm)
    {
        var (way, size) = (placeMm - grid.MiddleMm(copy), grid.SizeMm(copy));
        var (x, y, z) = (way.X / size.X, way.Y / size.Y, way.Z / size.Z);
        return [1, x, y, z, x * x, y * y, z * z, x * y, x * z, y * z];
    }

    // At term, number of the stress: the smallest sum of squares over the bricks around that the material of this one reaches: never the other side of a slit. A brick that
    // follows another one shows nothing of its own.
    private double[,] CurveOf(int copy)
    {
        var near = grid.NodesOf(copy).SelectMany(grid.CopiesWith).ToHashSet();
        var (reached, next) = (new HashSet<int> { copy }, new Queue<int>([copy]));
        while (next.TryDequeue(out var one))
            foreach (var other in grid.CopiesBeside(one).Where(other => near.Contains(other) && reached.Add(other)))
                next.Enqueue(other);

        // Ten equations with six right sides.
        var (rows, total) = (new double[Terms, Terms + 6], 0.0);
        foreach (var other in reached.Where(grid.HasOwnMovement))
            foreach (var (place, stress) in SamplesOf(other))
            {
                var terms = TermsAt(copy, place);
                var weight = grid.Filled(other) / (1 + terms[4] + terms[5] + terms[6]);
                total += weight;
                for (var row = 0; row < Terms; row++)
                    for (var column = 0; column < Terms + 6; column++)
                        rows[row, column] += weight * terms[row] * (column < Terms ? terms[column] : stress[column - Terms]);
            }
        for (var row = 1; row < Terms; row++)
            rows[row, row] += total * (row < 4 ? HoldOfFirstOrder : HoldOfSecondOrder);
        for (var pivot = 0; pivot < Terms; pivot++)
            for (var row = 0; row < Terms; row++)
            {
                var factor = row == pivot ? 0 : rows[row, pivot] / rows[pivot, pivot];
                for (var column = pivot; column < Terms + 6; column++)
                    rows[row, column] -= factor * rows[pivot, column];
            }
        var curve = new double[Terms, 6];
        for (var term = 0; term < Terms; term++)
            for (var number = 0; number < 6; number++)
                curve[term, number] = rows[term, Terms + number] / rows[term, term];
        return curve;
    }

    private (Vector3D PlaceMm, double[] Stress)[] SamplesOf(int copy)
    {
        if (samples.TryGetValue(copy, out var known))
            return known;
        var (from, size) = (grid.PlaceMm(grid.NodesOf(copy)[0]), grid.SizeMm(copy));
        return samples[copy] = [.. Enumerable.Range(0, 8).Select(number => from + new Vector3D(size.X * Best[number % 2], size.Y * Best[number / 2 % 2], size.Z * Best[number / 4]))
            .Where(place => grid.IsIn(copy, place)).Select(place => (place, Raw(copy, place) is var s ? new[] { s.XX, s.YY, s.ZZ, s.XY, s.XZ, s.YZ } : []))];
    }
}
