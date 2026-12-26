using System.Diagnostics;
using Design.Mechanics;
using Design.Mechanics.Solid;
using Design.Tests.Mechanics.Ground;
using Design.Tests.Mechanics.Solids;
using Design.Values;

// ADR-0402 item 9 (row S7.0, TASK-0808): runs the long cases of our own calculation on the PC, before the merge of their row and at each
// stop. One line for each case gives "pass" or "FAIL" with the reason, the time, the largest memory of the program and the commit. The exit
// code is 0 when each case passes, 1 when a case fails, and 2 for an unknown name.
//
//   dotnet run -c Release --project eng/long-cases -- [<case> ...]
//
// Each case gives null, or the reason of its failure. A row adds its cases here.
Dictionary<string, Func<string?>> cases = new(StringComparer.Ordinal)
{
    ["GND-01"] = SlopeHolds,
    ["GND-09"] = StacksStand,
    ["GND-10"] = CylinderTips,
    ["GND-19"] = PressLaw,
    ["GND-20"] = WholeShocks,
    ["GND-22"] = BlocksStopAtTheWall,
    ["GND-23"] = CubesAreThrown,
    ["GND-26"] = PointFeetWalk,
    ["GND-27"] = RobotWalks,
    ["GND-28"] = TwoJointsWalk,
    ["GND-29"] = LowFrictions,
    ["GND-30"] = LegsPushEachOther,
    ["GND-33"] = WeakMotors,
    ["GND-34"] = RobotStands,
    ["GND-37"] = () => CubeSlides(0, 1) ?? CubeSlides(30, 1),
    ["GND-39"] = () => CubeSlides(0, 5),
    ["GND-41"] = CubesEndTheirThrow,
    ["GND-42"] = CylinderStands,
    ["GND-48"] = SameBytes,
    ["GND-51"] = CompleteMachine,
    ["SOL-27"] = () => StressCases.Tongue(Text("SOL-27.json")),
    ["SOL-29"] = BarBends,
    ["SOL-30"] = () => StressCases.Ball(Text("SOL-30.json")),
    ["SOL-32"] = () => StressCases.Strip(Text("SOL-32.json")),
    ["SOL-36"] = BoxMoves,
    ["SOL-37"] = () => StressCases.Shaft(Text("SOL-37.json")),
    ["SOL-38"] = () => StressCases.Ellipse(Text("SOL-38.json")),
    ["SOL-39"] = SameBits,
    ["SOL-58"] = MemoryAndStop,
};

var unknown = args.Where(name => !cases.ContainsKey(name)).ToArray();
if (unknown.Length > 0)
{
    Console.Error.WriteLine($"Unknown: {string.Join(", ", unknown)}. The cases are: {string.Join(", ", cases.Keys)}.");
    return 2;
}

var commit = Git("rev-parse", "--short", "HEAD") + (Git("status", "--porcelain").Length > 0 ? " with changes" : "");
var failed = 0;
foreach (var name in args.Length > 0 ? args : [.. cases.Keys])
{
    var watch = Stopwatch.StartNew();
    string? fault;
    try
    {
        fault = cases[name]();
    }
    catch (Exception ex)
    {
        fault = $"{ex.GetType().Name}: {ex.Message}";
    }

    failed += fault is null ? 0 : 1;
    Console.WriteLine(FormattableString.Invariant(
        $"{(fault is null ? "pass" : "FAIL")}  {name}  {watch.Elapsed.TotalSeconds:F1} s  {Process.GetCurrentProcess().PeakWorkingSet64 / 1048576} MB  {commit}  {fault}").TrimEnd());
}

return failed > 0 ? 1 : 0;

// The case GND-19 (row S7.1): the pushes of 30,000 random shocks. The case permits ten with no solution. The three
// weights of the solver leave none, so one is a step back. Each solved one follows the law and gives no energy.
static string? PressLaw()
{
    var shocks = new RandomShocks();
    var open = new List<int>();
    for (var i = 1; i <= 30000; i++)
    {
        var shock = shocks.Next();
        if (shock.Fault(out var isSolved) is { } fault)
            return $"shock {i}: {fault}";
        if (!isSolved)
            open.Add(i);
    }
    return shocks.State != 107873666 ? $"the row of random numbers ends at {shocks.State}"
        : open.Count > 0 ? $"{open.Count} shocks have no solution: {string.Join(", ", open)}" : null;
}

// The case GND-20 (row S7.9): the whole law of the same 30,000 shocks, with their bounces, against a second way.
static string? WholeShocks()
{
    var shocks = new RandomShocks();
    var open = new List<int>();
    for (var i = 1; i <= 30000; i++)
    {
        if (shocks.Next().ShockFault(out var isSolved, out _) is { } fault)
            return $"shock {i}: {fault}";
        if (!isSolved)
            open.Add(i);
    }
    return shocks.State != 107873666 ? $"the row of random numbers ends at {shocks.State}"
        : open.Count > 0 ? $"{open.Count} shocks have no solution: {string.Join(", ", open)}" : null;
}

// The case GND-01 (row S7.2): a block on a slope of 10 degrees does not creep in 10 s.
static string? SlopeHolds()
{
    var motion = GroundScenes.BlockOnSlope(10, 0, 0.3);
    var start = motion.Start([[]]);
    return Above(1000 * (GroundScenes.Place(GroundScenes.Run(motion, start, 10, 10000)) - GroundScenes.Place(start)).Length(), 0.001, "mm");
}

// The case GND-09 (row S7.2): the largest move of each stack in 1 s.
static string? StacksStand()
{
    (double Degrees, double[] Masses)[] stacks = [(0, [.. Enumerable.Repeat(0.1, 10)]), (0, [0.1, 10]), (0, [0.01, 0.01, 0.01, 10]), (10, [0.1, 10])];
    return stacks.Select(stack => Above(GroundScenes.StackMove(1000, 1, stack.Degrees, stack.Masses), 0.001, "mm")).FirstOrDefault(fault => fault is not null);
}

// The case GND-34 (row S7.2): the robot with its motors off stands for 10 s on a friction of 0.3 N.m, and falls on 0.05 N.m, at each step of a settled run.
// The walks of the test robot (row S7.14), 4 s in steps of 1 ms. The names are those of the answers of the cases.
static Walk Walks(WalkRobot robot, double duration = 4, int perSecond = 1000) => robot.Go(duration, (int)Math.Round(duration * perSecond));

static string? Near(string name, double value, double wanted, double tolerance) =>
    Math.Abs(value - wanted) <= tolerance ? null : FormattableString.Invariant($"{name}: {value}, and not {wanted}");

static string? Says(string name, Walk walk, Verdict word, double gap = 0, double tilt = 0) =>
    walk.Word(320, gap, tilt) is var own && own == word ? null : $"{name}: the word is {own}, and not {word}";

static string? PointFeetWalk()
{
    var robot = new WalkRobot { HasPointFeet = true };
    double[] Slips(double part) => Walks(robot with { Friction = 0.0767765657 * part }, 0.5).Slips[..3];
    return Near("distance", Walks(robot).Distance, 320, 0.05) ?? Near("first slip", Walks(robot with { Friction = 0.1 }).Needed, 0.0978593272171, 0.000979)
        ?? (Slips(0.99).Min() > 0.5 && Slips(1.01).Max() < 0.5 ? null : "a foot does not slip by 0.5 mm at this friction");
}

static string? RobotWalks()
{
    var walk = Walks(new());
    return Near("distance", walk.Distance, 320.72, 0.5) ?? Near("effort", walk.Effort, 0.609, 0.03) ?? Near("tilt", walk.Tilt, 0, 0.001) ?? Says("GND-27", walk, Verdict.Depends)
        ?? walk.Slips.Select((slip, foot) => Near($"slip of foot {foot}", slip, new[] { 1.296, 2.625, 1.377 }[foot % 3], 0.3)).FirstOrDefault(fault => fault is not null);
}

static string? TwoJointsWalk()
{
    var walk = Walks(new() { IsKneeFixed = true });
    return Near("distance", walk.Distance, 317.59, 0.5) ?? Near("shortest slip", walk.Slips.Min(), 16.85, 1.5) ?? Near("longest slip", walk.Slips.Max(), 40.12, 3)
        ?? Near("move to the side", walk.Side, 1.92, 0.3) ?? Says("GND-28", walk, Verdict.Depends);
}

static string? LowFrictions()
{
    foreach (var (friction, distance, slip, tolerance) in new[] { (0.09, 320.91, 3.2, 0.4), (0.07, 319.82, 7.63, 0.8), (0.06, 317.68, double.NaN, 0), (0.05, 315.15, 23.99, 2) })
    {
        var walk = Walks(new() { Friction = friction });
        if ((Near($"distance at {friction}", walk.Distance, distance, 0.5) ?? (double.IsNaN(slip) ? null : Near($"slip at {friction}", walk.Slips.Max(), slip, tolerance)) ?? Says("GND-29", walk, Verdict.Depends)) is { } fault)
            return fault;
    }
    return null;
}

static string? LegsPushEachOther()
{
    var (low, high) = (Walks(new() { IsKneeFixed = true, Friction = 0.1 }).Effort, Walks(new() { IsKneeFixed = true, Friction = 1 }).Effort);
    return Near("effort at 0.1", low, 0.3175, 0.016) ?? Near("effort at 1.0", high, 0.8836, 0.044) ?? Near("the second for the first", high / low, 2.78, 0.2);
}

static string? WeakMotors()
{
    var walk = Walks(new() { Stall = 0.15 });
    return Near("command", 100 * walk.Command, 100, 0.0001) ?? Near("tilt", walk.Tilt, 2.9, 0.15) ?? Near("lag", walk.Lag, 14.67, 0.5) ?? Says("GND-33", walk, Verdict.Depends, 1000, 180);
}

// GND-51, level 6: one good machine and six faults. The person accepted a gap of 3 mm and a tilt of 0.02 degrees.
static string? CompleteMachine()
{
    var good = new WalkRobot { Stall = 1, Belly = 0.076 };
    foreach (var (name, robot, word, distance, tolerance, touches) in new (string, WalkRobot, Verdict, double, double, double)[]
    {
        ("the good machine", good, Verdict.Good, 320.72, 0.2, 0),
        ("a short leg", good with { Shorter = 0.002 }, Verdict.Depends, 314.4, 1, 0),
        ("the mass forward", good with { Forward = 0.08 }, Verdict.Refused, 0, 0, 0.4005),
        ("a floor that slips", good with { Friction = 0.05 }, Verdict.Depends, 315.15, 0.5, 0),
        ("weak motors", good with { Stall = 0.5 }, Verdict.Depends, 320.72, 3, 0),
        ("groups left and right", good with { Hips = [(-0.1, 1), (0, 1), (0.1, 1), (-0.1, -1), (0, -1), (0.1, -1)] }, Verdict.Refused, 0, 0, 0.0763),
        ("a low belly", good with { Belly = 0.081 }, Verdict.Refused, 0, 0, 0),
    })
    {
        var walk = Walks(robot);
        if ((Says(name, walk, word, 3, 0.02) ?? (word == Verdict.Refused ? Near(name + ", touches", walk.Time, touches, 0.003) : Near(name + ", distance", walk.Distance, distance, tolerance))
            ?? (name == "a short leg" ? Near("tilt", walk.Tilt, 0.507, 0.03) : name == "weak motors" ? Near("command", walk.Command, 1, 1e-6) : null)) is { } fault)
            return fault;
    }
    return null;
}

static string? RobotStands()
{
    var (move, touches) = GroundScenes.Release(0.3, 10, 10000);
    if (touches is not null || Above(move, 0.001, "mm") is not null)
        return FormattableString.Invariant($"the trunk moves by {move} mm, and it touches the floor at {touches} s");
    foreach (var perSecond in new[] { 1000, 2000, 4000, 8000 })
        if (!(Math.Abs((GroundScenes.Release(0.05, 0.25, perSecond / 4).Touches ?? double.NaN) - 0.198) <= 0.01))
            return $"with {perSecond} steps in 1 s, the trunk does not touch the floor at 0.198 s";
    return null;
}

// The cases GND-37 and GND-39 (row S7.7): a cube slides over the hole of a plate.
static string? CubeSlides(double turned, int holes)
{
    var (down, across, shocks) = SolidScenes.Slide(turned, holes);
    return Math.Abs(down - 113.340767271) <= 0.001 && Math.Abs(across) <= 0.001 && shocks == 0 ? null
        : FormattableString.Invariant($"turned by {turned} degrees: {down} mm down the slope, {across} mm across it, {shocks} shocks");
}

// The case GND-22 (row S7.8): 1,000 fast blocks and a thin wall.
static string? BlocksStopAtTheWall()
{
    var next = SolidScenes.Row(271828);
    for (var i = 0; i < 1000; i++)
    {
        var (touches, depth, stops) = SolidScenes.Wall(next());
        if (!stops || touches is not (>= 0.00225 and <= 0.00326) || !(1000 * depth <= 0.0001))
            return FormattableString.Invariant($"start {i}: it touches at {touches} s, {1000 * depth} mm deep, and it {(stops ? "stops" : "does not stop")}");
    }
    return null;
}

// The case GND-23 (row S7.10): 300 thrown cubes come to rest on each of their six sides.
static string? CubesAreThrown()
{
    var thrown = SolidScenes.Throws(300, false);
    var ends = ParallelRuns.Of(thrown.Length, Environment.ProcessorCount, number => SolidScenes.Fall(thrown[number]));
    var (moves, gain) = (ends.Count(end => end.Side < 0), ends.Max(end => end.Gain));
    var counts = Enumerable.Range(0, 6).Select(side => ends.Count(end => end.Side == side)).ToArray();
    var square = counts.Sum(count => (count - 50.0) * (count - 50) / 50);
    Console.WriteLine(FormattableString.Invariant($"      sides {string.Join(" ", counts)}, chi-square {square}, largest gain {gain} J"));
    return moves == 0 && square <= 15.0862724527 && gain <= 1e-6 ? null : FormattableString.Invariant($"{moves} cubes are not at rest on a side");
}

// The case GND-48 (row S7.10): 40 throws in slices, and 60 throws with 1 and 8 workers.
static string? SameBytes()
{
    var thrown = SolidScenes.Throws(60, false);
    for (var i = 0; i < 40; i++)
    {
        var whole = SolidScenes.InSlices(thrown[i], 1000, 1);
        foreach (var slices in new[] { 4, 40 })
            if (!whole.AsSpan().SequenceEqual(SolidScenes.InSlices(thrown[i], 1000, slices)))
                return $"throw {i}: {slices} slices give other bytes";
    }
    byte[][] Ends(int workers) => ParallelRuns.Of(thrown.Length, workers, number => SolidScenes.Bytes(SolidScenes.Fall(thrown[number]).End));
    var (one, eight) = (Ends(1), Ends(8));
    return Enumerable.Range(0, thrown.Length).Where(i => !one[i].AsSpan().SequenceEqual(eight[i])).Select(i => $"throw {i}: 8 workers give other bytes").FirstOrDefault();
}

// The case GND-41 (row S7.8): 150 cubes that a person throws on a plate with a hole.
static string? CubesEndTheirThrow()
{
    var thrown = SolidScenes.Throws(150);
    for (var i = 0; i < thrown.Length; i++)
    {
        var (ends, gain, correction) = SolidScenes.Throw(thrown[i], 0.001);
        if (!ends || !(gain <= 1e-5) || !(correction <= 1e-5))
            return FormattableString.Invariant($"throw {i}: {(ends ? "it ends" : "it does not end")}, a gain of {gain} J, a correction of {1000 * correction} mm");
    }
    return null;
}

// The case GND-10 (row S7.3): the slope where a cylinder on its flat end tips, in 64 directions that are not the directions of its spots.
static string? CylinderTips()
{
    const double limit = 14.0362434679;
    for (var i = 0; i < 64; i++)
    {
        var direction = i * 360 / 64.0 + i * 0.07;
        var stands = GroundScenes.Tips(direction);
        if (!(stands >= limit - 0.2 && stands <= limit + 0.01 && GroundScenes.Lean(limit + 0.01, direction, 0.2, 20) > GroundScenes.StillStands))
            return FormattableString.Invariant($"in the direction {direction} it stands up to {stands} degrees");
    }
    return null;
}

// The case GND-42 (row S7.3): the same cylinder does not move in 10 s, on a flat floor and on each slope below its limit.
static string? CylinderStands() => new[] { 0, 5, 10, 13.8 }.Select(slope => Above(GroundScenes.Lean(slope, 50, 10, 10000), 0.001, "mm")).FirstOrDefault(fault => fault is not null);

// The case SOL-29 (row S8.5): the calculation chooses the grids of the bent bar in each turn of the case, with the memory of the PC. The error must hold the movement with no
// grid error, and it must not be more than 1 % of it.
static string? BarBends()
{
    var (truth, tolerance) = BoxGrids.Case(Text("SOL-29.json"), "end movement with no grid error");
    var none = new Vector3D(0, 0, 0);
    (Vector3D Along, Vector3D Side)[] turns = [.. new[] { (1, 0), (0.984807753, 0.173648178), (0.866025404, 0.5), (0.707106781, 0.707106781) }
        .Select(turn => (new Vector3D(turn.Item1, 0, turn.Item2), new Vector3D(0, 1, 0))), (new Vector3D(13, 34, -14) * (1 / 39.0), new Vector3D(-26, 19, 22) * (1 / 39.0))];
    foreach (var (along, side) in turns)
    {
        var up = along.Cross(side);
        var bar = Shapes.Box((side + up) * -5, along, side, 100, 10, 10);
        if (GridStudy.Of(bar, grid => new(grid, 2000, 0.3, [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.Dot(along) < -0.99))], [new SpreadLoad(End(grid), up * 10, none, along * 100)]),
            2_000_000_000, Environment.ProcessorCount, out var fault) is not { } study)
            return $"the direction {along}: {fault}";
        var found = End(study.Grid).Sum(point => point.AreaMm2 / 100 * study.Grid.NodesOf(point.Brick).Zip(study.Grid.Parts(point)).Sum(one => one.Second * At(study.Finest.MovementsMm, one.First).Dot(up)));
        if (!(Math.Abs(found - truth) <= study.ErrorMm + tolerance && study.ErrorMm <= 0.01 * truth))
            return FormattableString.Invariant($"the direction {along}: {found} mm with an error of {study.ErrorMm} mm, and not {truth} mm");

        static Vector3D At(double[] movements, int node) => new(movements[3 * node], movements[3 * node + 1], movements[3 * node + 2]);
        IReadOnlyList<SurfacePoint> End(Grid grid) => grid.Surface((_, outward) => outward.Dot(along) > 0.99);
    }
    return null;
}

// The case SOL-36 (row S8.3): each grid of box 1 against the movement of the case, and the error of three grids that are cut in two. The error must hold the movement
// with no grid error, and it must not be more than a fifth of it.
static string? BoxMoves()
{
    var text = Text("SOL-36.json");
    var questions = BoxGrids.Three(40);
    (string Name, SolidQuestion Question)[] grids = [("grid 10", BoxGrids.Question(BoxGrids.Grid(10))), ("grid 5", BoxGrids.Question(BoxGrids.Grid(5))),
        ("grid 2.5", BoxGrids.Question(BoxGrids.Grid(2.5))), ("first grid of the error bar", questions[0]), ("second grid of the error bar", questions[1])];
    foreach (var (name, question) in grids)
        if (question.Answer(Environment.ProcessorCount, out var fault) is not { } answer)
            return $"{name}: {fault}";
        else if (Off(name, BoxGrids.Reading(question.Grid, answer)) is { } off)
            return off;

    if (GridStudy.Of(questions, Environment.ProcessorCount, out var reason) is not { } study)
        return $"the study: {reason}";
    var finest = BoxGrids.Reading(questions[2].Grid, study.Finest);
    var (truth, tolerance) = BoxGrids.Case(text, "movement with no grid error");
    var atLeast = BoxGrids.Case(text, "upper end of the error bar that the app gives").Value;
    return Off("third grid of the error bar", finest) ?? (finest + study.ErrorMm >= Math.Max(atLeast, truth + tolerance) && study.ErrorMm <= 0.2 * truth ? null
        : FormattableString.Invariant($"the error of {finest} mm is {study.ErrorMm} mm"));

    string? Off(string name, double found) => BoxGrids.Case(text, "movement, " + name) is var (value, off) && Math.Abs(found - value) <= off ? null
        : FormattableString.Invariant($"{name}: {found} mm and not {value} mm");
}

// The case SOL-39 (row S8.9): box 1 with 1, 4 and 16 threads gives the same bits. The tests have the small cases 23, 26 and 30.
static string? SameBits()
{
    var question = BoxGrids.Question(BoxGrids.Grid(5));
    var answers = new[] { 1, 4, 16 }.Select(threads => question.Answer(threads, out _)?.MovementsMm).ToList();
    return answers.All(answer => answer is not null && answer.AsSpan().SequenceEqual(answers[0])) ? null : "the bits change with the count of threads";
}

// The sheet S58 (row S8.9): on large grids, the memory is at most 5 % off its forecast, and a stop at any moment ends the calculation in 0.5 s.
static string? MemoryAndStop()
{
    Vector3D along = new(12 / 13.0, 5 / 13.0, 0), across = new(-5 / 13.0, 12 / 13.0, 0);
    var bar = Shapes.Box(new(0, 0, 0), along, across, 100, 10, 10);
    SolidQuestion Ask(Grid grid) => new(grid, 2000, 0.3, [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.Dot(along) < -0.99))],
        [new SpreadLoad(grid.Surface((_, outward) => outward.Dot(along) > 0.99), new(0, 0, 10), new(0, 0, 0), new(0, 0, 0))]);

    Grid? first = null;
    _ = GridStudy.Of(bar, grid => Ask(first ??= grid), GridStudy.MostBytesOnPc, 1, out _);
    var worst = 0.0;
    foreach (var (name, ask) in new (string, Func<SolidQuestion>)[]
        { ("box 1 at 2.5 mm", () => BoxGrids.Question(BoxGrids.Grid(2.5))), ("a slanted bar", () => Ask(first!.Halved().Halved())) })
        foreach (var threads in new[] { 1, Environment.ProcessorCount })
        {
            var (before, most, ended) = (GC.GetTotalMemory(true), 0L, false);
            var watch = new Thread(() =>
            {
                // Each look first takes back the memory that nobody uses.
                for (; !Volatile.Read(ref ended); Thread.Sleep(20))
                    most = Math.Max(most, GC.GetTotalMemory(true) - before);
            });
            watch.Start();
            var question = ask();
            var time = Stopwatch.StartNew();
            _ = question.Answer(threads, out _);
            var seconds = time.Elapsed.TotalSeconds;
            Volatile.Write(ref ended, true);
            watch.Join();
            var forecast = GridStudy.BytesOf(question, threads);
            worst = Math.Max(worst, Math.Abs(most / forecast - 1));
            Console.WriteLine(FormattableString.Invariant($"      {name}, {threads} threads: {seconds:F1} s, {most / 1e6:F0} MB for a forecast of {forecast / 1e6:F0} MB"));
        }

    var (slowest, at) = (0.0, 0.0);
    for (var after = 0.05; ; after *= 1.3)
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(after));
        var time = Stopwatch.StartNew();
        try
        {
            _ = GridStudy.Of(bar, Ask, GridStudy.MostBytesOnPc, Environment.ProcessorCount, out _, stop.Token);
            break;
        }
        catch (OperationCanceledException)
        {
            if (time.Elapsed.TotalSeconds - after > slowest)
                (slowest, at) = (time.Elapsed.TotalSeconds - after, after);
        }
    }
    Console.WriteLine(FormattableString.Invariant($"      the slowest stop took {slowest:F2} s, after {at:F1} s"));
    return slowest > 0.5 ? $"a stop took {slowest} s" : worst > 0.05 ? "a forecast of the memory is more than 5 % off" : null;
}

static string Text(string name)
{
    using var resource = typeof(BoxGrids).Assembly.GetManifestResourceStream(name)!;
    return new StreamReader(resource).ReadToEnd();
}

static string? Above(double found, double largest, string unit) => found <= largest ? null : FormattableString.Invariant($"{found} {unit} is above {largest} {unit}");

static string Git(params string[] arguments)
{
    using var git = Process.Start(new ProcessStartInfo("git", arguments) { RedirectStandardOutput = true })!;
    var text = git.StandardOutput.ReadToEnd().Trim();
    git.WaitForExit();
    return git.ExitCode == 0 ? text : throw new InvalidOperationException("Git gives no commit. Run this program in the folder of the repository.");
}
