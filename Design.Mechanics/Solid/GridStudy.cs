namespace Design.Mechanics.Solid;

// How far is the movement of the finest of three grids from the movement with no grid error (docs/design/sheets/resistance.md, section B6, and ADR-0404)?
// ErrorMm holds for each place of the material and for each direction: the movement with no grid error is at most this far from the one of Finest. It is an estimate from the
// steps of the grids, not a proof. Grid: the finest one.
// Stress: the stress at each place, from the same three grids. Buckling: how far the loads can grow, from the same grids too.
public sealed record GridStudy(Grid Grid, SolidAnswer Finest, double ErrorMm, StressStudy Stress, BucklingStudy Buckling)
{
    // The largest movement on each of the three grids, and its place on the finest one.
    public IReadOnlyList<double> LargestMm { get; init; } = [];
    public Vector3D PlaceMm { get; init; }

    // The smallest ratio of two steps that has an error, the square root of 2: order 0.5. The end of a held face at an inside corner goes down to about 0.55. Section B6
    // caps the ratio at order 1.09, which is right for a free inside corner only. Thus the error here takes the slowest order that the study accepts.
    private const double SmallestRatio = 1.4142;

    // No smooth part is faster than this, for the work of the loads and bricks of the second order: 2 to the power 4. A faster step is an accident.
    private const double LargestRatio = 16;

    // The factor of safety of section B6, over the smallest ratio less 1.
    private const double ErrorOverStep = 1.25 / (SmallestRatio - 1);

    // An error above this part of the largest movement comes from grids that do not see the part yet (choice).
    private const double LargestError = 1.0 / 3;

    // HeldSolid lets the rounding go up to this part of the largest movement. A step below it is no step.
    private const double Rounding = 1e-6;

    // A place that is the same on two grids has the same area on each face of the coarse one, up to the rounding. A pressure changes from point to point, so its total can differ more.
    private const double SamePlace = 1e-9;
    private const double SameLoad = 1e-6;

    // A wall must be as thick as this many bricks of the finest grid, along its thickness (choice, ADR-0406).
    private const double BricksInAWall = 1;

    // What one brick of the box around the part needs in the memory, with material or not, and what one with material needs before the solver starts (measured, ADR-0406).
    private const long BytesOfBrick = 1500;

    // The solver needs at least this many times the memory when the bricks of the second grid are cut in two again (choice). 63 parts had 3.9 times or more there, and 17 times over two cuts.
    private const double LeastGrowth = 3;

    // The memory that one calculation may take, on a PC and on a phone (section B7).
    public const long MostBytesOnPc = 2_000_000_000;
    public const long MostBytesOnPhone = 512_000_000;

    // What one spring of a support, one brick of a cut part with those of its coarser grids, and one node need in the memory beside the solver (measured, TASK-1673).
    private const double BytesOfSpring = 2000;
    private const double BytesOfCopy = 1300;
    private const double BytesOfNode = 20;

    // The memory that nobody uses and that the runtime has not taken back yet (measured: 0 to 45 MB, at each size). It counts against the limit.
    private const double BytesOfWaste = 45_000_000;

    // The most memory in use at one time for the answer to a question: the solver, the springs of its supports and its grid.
    public static double BytesOf(SolidQuestion question, int threads) => Front.BytesOf(question.Grid, threads)
        + BytesOfSpring * question.Supports.Sum(support => (support.Kind == SupportKind.Fixed ? 3.0 : 1.0) * support.Points.Count)
        + BytesOfNode * question.Grid.NodeCount + (question.Grid.IsCut ? BytesOfCopy * question.Grid.CopyCount : 0);

    // Chooses the grids of a closed solid. The first grid has few bricks. When the material is thinner than the bricks, or when three grids do not come closer to one value, each
    // brick is cut in two again, up to the memory that the caller gives. ask: the question on a grid of the part. tell: how many of the three grids of this try have an answer.
    // stop ends the calculation with an exception.
    public static GridStudy? Of(ClosedSolid solid, Func<Grid, SolidQuestion> ask, long mostBytes, int threads, out SolidFault? fault, CancellationToken stop = default, Action<int>? tell = null)
    {
        var first = FirstGrid.Of(solid, stop);
        var finest = Grid.Halved(Grid.Halved(first));
        List<ThinMaterial.Wall>? walls = null;
        var questions = new List<SolidQuestion>();
        var answers = new List<SolidAnswer>();
        SolidFault? before = null;
        for (; ; (first, finest) = (Grid.Halved(first), Grid.Halved(finest)))
        {
            // The reason that a finer grid could remove is the reason that stays.
            fault = before ?? SolidFault.TooLarge;
            if (finest.Aggregate((double)BytesOfBrick, (bytes, along) => bytes * along.Length) > mostBytes)
                return null;
            // This look takes long for a part of many triangles, so the memory has its word first. The bricks only get smaller, so one look is enough.
            walls ??= ThinMaterial.Of(solid, BricksInAWall * Math.Sqrt(finest.Sum(along => along.Zip(along.Skip(1)).Max(pair => (pair.Second - pair.First) * (pair.Second - pair.First)))), stop);
            if (walls.Exists(wall => wall.Mm < BricksInAWall * BrickAlong(finest, wall) * (1 - 1e-9)))
            {
                before = SolidFault.TooThinForTheGrid;
                continue;
            }

            // Two of the three grids of the try before are here again.
            if (questions.Count == 3)
            {
                questions.RemoveAt(0);
                answers.RemoveAt(0);
            }
            while (questions.Count < 3)
            {
                // A coarse grid says if the third one is too large before the time for the finer ones.
                if (questions.Count > 0 && BytesOf(questions[^1], threads) * (questions.Count == 1 ? LeastGrowth * LeastGrowth : LeastGrowth) + BytesOfWaste > mostBytes)
                    return null;
                questions.Add(ask(questions.Count == 0 ? new Grid(first[0], first[1], first[2], solid, stop: stop) : questions[^1].Grid.Halved()));
            }
            if (BytesOf(questions[^1], threads) + BytesOfWaste > mostBytes)
                return null;
            var study = Of(questions, answers, threads, out fault, tell);
            if (fault is not (SolidFault.NotOrderly or SolidFault.TooThinForTheGrid or SolidFault.TooNearALine or SolidFault.TooRough or SolidFault.TooManyFaces))
                return study;
            before = fault;
            if (answers.Count < 3)
            {
                questions.Clear();
                answers.Clear();
            }
        }
    }

    // The largest movement of one part for each of many questions about it, all on one grid with few bricks. It has no error, thus it only says which question gets a study: it needs about one
    // hundredth of the time. When one question has no answer, none has one. tell: how many questions have an answer.
    public static double[]? Compare(ClosedSolid solid, IReadOnlyList<Func<Grid, SolidQuestion>> asks, long mostBytes, int threads, out SolidFault? fault, CancellationToken stop, Action<int> tell)
    {
        fault = null;
        for (var lines = FirstGrid.Of(solid, stop); ; lines = Grid.Halved(lines))
        {
            if (lines.Aggregate((double)BytesOfBrick, (bytes, along) => bytes * along.Length) > mostBytes)
            {
                fault ??= SolidFault.TooLarge;
                return null;
            }
            var grid = new Grid(lines[0], lines[1], lines[2], solid, stop: stop);
            fault = grid.Fault;
            if (fault is SolidFault.TooThinForTheGrid or SolidFault.TooNearALine or SolidFault.TooRough or SolidFault.TooManyFaces)
                continue;
            var largest = new double[asks.Count];
            for (var at = 0; at < asks.Count; at++)
            {
                stop.ThrowIfCancellationRequested();
                var question = asks[at](grid);
                if (BytesOf(question, threads) + BytesOfWaste > mostBytes)
                    fault = SolidFault.TooLarge;
                else if (question.Answer(threads, out fault) is { } answer)
                {
                    largest[at] = Largest(grid, answer.MovementsMm).Mm;
                    fault = largest[at] > 0 && LetsGo(question, answer) ? SolidFault.LetsGoInPart : null;
                }
                if (fault is not null)
                    return null;
                tell(at + 1);
            }
            return largest;
        }
    }

    // How long the brick around the middle of a wall is, along the thickness of the wall.
    private static double BrickAlong(double[][] lines, ThinMaterial.Wall wall)
    {
        double[] place = [wall.Middle.X, wall.Middle.Y, wall.Middle.Z], along = [wall.Along.X, wall.Along.Y, wall.Along.Z];
        return Enumerable.Range(0, 3).Where(direction => along[direction] != 0).Min(direction =>
        {
            var to = Math.Clamp(Array.FindIndex(lines[direction], line => line > place[direction]), 1, lines[direction].Length - 1);
            return (lines[direction][to] - lines[direction][to - 1]) / Math.Abs(along[direction]);
        });
    }

    // The three questions are one part on three grids, the coarsest first. Each grid cuts each brick of the one before in two, in each direction.
    public static GridStudy? Of(IReadOnlyList<SolidQuestion> questions, int threads, out SolidFault? fault) => Of(questions, [], threads, out fault, null);

    // answers: those that are known, for the first questions. It gets the others.
    private static GridStudy? Of(IReadOnlyList<SolidQuestion> questions, List<SolidAnswer> answers, int threads, out SolidFault? fault, Action<int>? tell)
    {
        if (questions.Count != 3)
            throw new ArgumentException("A study has three grids.", nameof(questions));
        foreach (var question in questions.Skip(answers.Count).ToList())
        {
            fault = answers.Count > 0 && !IsFiner(questions[answers.Count - 1], question) ? SolidFault.GridsDoNotMatch : null;
            if (fault is not null || question.Answer(threads, out fault) is not { } answer)
                return null;
            answers.Add(answer);
            tell?.Invoke(answers.Count);
        }

        var (first, second, third) = (answers[0].MovementsMm, answers[1].MovementsMm, answers[2].MovementsMm);
        var grid = questions[2].Grid;
        double[] all = [.. questions.Zip(answers, (question, answer) => Largest(question.Grid, answer.MovementsMm).Mm)];
        var largest = all[2];
        if (largest > 0 && questions.Zip(answers).Any(one => LetsGo(one.First, one.Second)))
        {
            fault = SolidFault.LetsGoInPart;
            return null;
        }
        double[] works = [.. questions.Zip(answers, (question, answer) => WorkNmm(question, answer.MovementsMm))];
        var error = ErrorOf(largest, LargestStep(questions[0].Grid, first, questions[1].Grid, second), LargestStep(questions[1].Grid, second, questions[2].Grid, third), works);
        fault = error is null ? SolidFault.NotOrderly : null;
        return error is null ? null : new(grid, answers[2], error.Value, StressOf(questions, answers), new([.. questions], [.. answers])) { LargestMm = all, PlaceMm = Largest(grid, third).PlaceMm };
    }

    // The push on a point is the share of each load there over its area. A point with no load has no push.
    private static StressStudy StressOf(IReadOnlyList<SolidQuestion> questions, List<SolidAnswer> answers)
    {
        var finest = questions[2];
        var pushes = finest.Loads.SelectMany(load => load.Points.Zip(load.SharesN())).ToLookup(one => (one.First.Brick, one.First.PlaceMm, one.First.Outward), one => one.Second * (1 / one.First.AreaMm2));
        return new([.. questions.Select(question => question.Grid)], [.. answers.Select(answer => answer.MovementsMm)], finest.StiffnessMPa, finest.SideContraction,
            point => pushes[(point.Brick, point.PlaceMm, point.Outward)].Aggregate(new Vector3D(0, 0, 0), (sum, push) => sum + push), questions[0].StressFault, finest.Layers);
    }

    private static (double Mm, Vector3D PlaceMm) Largest(Grid grid, double[] movements) => Enumerable.Range(0, grid.CopyCount).Where(grid.IsFull)
        .SelectMany(copy => grid.CornersOf(copy).Select(place => (grid.MovementAt(movements, copy, place).Length(), place))).MaxBy(one => one.Item1);

    // The most that a line of the material turns, as the sine of its angle or more. The calculation is for small turns only.
    public double LargestTurn() => Enumerable.Range(0, Grid.CopyCount).Where(Grid.IsFull).Max(copy =>
    {
        var size = Grid.SizeMm(copy);
        // Two corners of a cut brick can be almost one place, and their distance then says nothing.
        var near = Math.Min(size.X, Math.Min(size.Y, size.Z)) / 4;
        var corners = Grid.CornersOf(copy).Select(place => (Place: place, Movement: Grid.MovementAt(Finest.MovementsMm, copy, place))).ToList();
        return corners.SelectMany((one, at) => corners.Skip(at + 1).Where(other => (other.Place - one.Place).Length() >= near)
            .Select(other => (other.Movement - one.Movement).Length() / (other.Place - one.Place).Length())).DefaultIfEmpty(0).Max();
    });

    // The place that pushes changes with the bricks, and the steps of three grids say nothing about where it ends on the next one (ADR-0404).
    private static bool LetsGo(SolidQuestion question, SolidAnswer answer)
        => question.Supports.Zip(answer.SupportsN).Any(one => one.First.Kind != SupportKind.Fixed && one.Second.Any(force => !(force.Length() > 0)));

    // One point can have a last step that is small by accident, so the steps are the largest ones of the whole part. The work of the loads has one more
    // look at the same steps: it sees the part where it is pushed. Each comparison is false for a value that is not a number.
    public static double? ErrorOf(double largest, double firstStep, double lastStep, double[] works)
    {
        var (firstWork, lastWork) = (works[1] - works[0], works[2] - works[1]);
        var lastWorkStep = works[2] == 0 ? 0 : largest * Math.Abs(lastWork / works[2]);
        var smallest = Rounding * largest;
        if (firstStep <= smallest && lastStep <= smallest && lastWorkStep <= smallest)
            return ErrorOverStep * smallest;
        var (ratio, workRatio) = (firstStep / Math.Max(lastStep, smallest), firstWork / lastWork);
        if (!(ratio >= SmallestRatio && ratio <= LargestRatio && workRatio >= SmallestRatio && workRatio <= LargestRatio))
            return null;
        var error = ErrorOverStep * Math.Max(Math.Max(lastStep, lastWorkStep), firstStep / Math.Min(ratio, workRatio));
        return error <= LargestError * largest ? error : null;
    }

    // Each force of the loads and of the own mass times the movement of its point.
    private static double WorkNmm(SolidQuestion question, double[] movements) => question.OwnMassWorkNmm(movements) + question.Loads.Sum(load => load.Points.Zip(load.SharesN()).Sum(one =>
        question.Grid.MovementAt(movements, one.First.Brick, one.First.PlaceMm).Dot(one.Second)));

    // At each corner of the material in each fine brick. Where a gap goes through a brick, or where bricks touch at an edge only, one place has more than one movement, so the look
    // goes from one piece of the material to the piece around it.
    private static double LargestStep(Grid coarse, double[] before, Grid fine, double[] after)
    {
        var largest = 0.0;
        foreach (var copy in Enumerable.Range(0, fine.CopyCount).Where(fine.IsFull))
        {
            fine.Stop.ThrowIfCancellationRequested();
            if (fine.CopyBefore(copy, coarse) is >= 0 and var around)
                foreach (var place in fine.CornersOf(copy))
                    largest = Math.Max(largest, (fine.MovementAt(after, copy, place) - coarse.MovementAt(before, around, place)).Length());
        }
        return largest;
    }

    // The same part, held and pushed at the same places in the same way. A place that is not on the lines of the first grid changes with the bricks.
    private static bool IsFiner(SolidQuestion coarse, SolidQuestion fine)
    {
        if (!(fine.Grid.IsHalfOf(coarse.Grid) && fine.StiffnessMPa == coarse.StiffnessMPa && fine.SideContraction == coarse.SideContraction && fine.Layers == coarse.Layers && fine.Free == coarse.Free && fine.WeightNPerMm3 == coarse.WeightNPerMm3
            && fine.Supports.Select(support => support.Kind).SequenceEqual(coarse.Supports.Select(support => support.Kind)) && fine.Loads.Count == coarse.Loads.Count
            && fine.Supports.Zip(coarse.Supports).All(pair => IsSamePlace(pair.First.Points, pair.Second.Points, fine.Grid, coarse.Grid))
            && fine.Loads.Zip(coarse.Loads).All(pair => IsSamePlace(pair.First.Points, pair.Second.Points, fine.Grid, coarse.Grid))))
            return false;
        return fine.Loads.Zip(coarse.Loads).All(pair =>
        {
            var middle = SolidQuestion.MiddleOf(pair.Second.Points);
            var length = Math.Sqrt(pair.Second.Points.Sum(point => point.AreaMm2));
            var (one, other) = (pair.First.Total(middle, length), pair.Second.Total(middle, length));
            return (one.ForceN - other.ForceN).Length() + (one.MomentNmm - other.MomentNmm).Length() / length + Math.Abs(one.SizeN - other.SizeN) <= SameLoad * other.SizeN;
        });
    }

    // Each side of each coarse brick, and each flat face in it, has the same area of the place on the two grids. For the bricks of a cut solid the middle of this area
    // is the same too, since a place can end inside a face there. A place on whole bricks must end on their lines.
    private static bool IsSamePlace(IReadOnlyList<SurfacePoint> fine, IReadOnlyList<SurfacePoint> coarse, Grid fineGrid, Grid coarseGrid)
    {
        var areas = Areas(coarse, copy => copy);
        var others = Areas(fine, copy => fineGrid.CopyBefore(copy, coarseGrid));
        return (fineGrid.IsCut || fine.Concat(coarse).All(point => point.EndsOnLines)) && areas.Count == others.Count
            && areas.All(face => others.TryGetValue(face.Key, out var other) && Math.Abs(face.Value.AreaMm2 - other.AreaMm2) + (face.Value.Moment - other.Moment).Length() <= SamePlace * face.Value.AreaMm2);

        // Moment: each area times its place in the coarse brick, as a part of the brick.
        Dictionary<(int Copy, Vector3D), (double AreaMm2, Vector3D Moment)> Areas(IReadOnlyList<SurfacePoint> points, Func<int, int> before) => points
            .GroupBy(point => (Copy: before(point.Brick), point.Outward)).Where(face => face.Key.Copy >= 0)
            .ToDictionary(face => face.Key, face => (face.Sum(point => point.AreaMm2), face.Aggregate(new Vector3D(0, 0, 0), (sum, point) => sum + coarseGrid.PartOf(face.Key.Copy, point.PlaceMm) * point.AreaMm2)));
    }
}
