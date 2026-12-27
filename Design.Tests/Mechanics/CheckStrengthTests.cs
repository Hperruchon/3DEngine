using System.Globalization;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Contracts.Strength;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Kernel;
using Design.Mechanics;
using Design.Mechanics.Solid;
using Design.Values;
using Project = Design.Tests.Mechanics.MachineReaderTests.Project;

namespace Design.Tests.Mechanics;

// ADR-0837 (row S8.10, TASK-1674): the question about a whole part, on a short bar that is held at its end. The first grid has 12 bricks, the fewest.
public sealed class CheckStrengthTests : IDisposable
{
    private const double E = 2000, Length = 40, Width = 30, Height = 10;

    private readonly string folder = Directory.CreateTempSubdirectory("s8-10-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private static string Value(string key, string low, string high, string unit)
        => $"{{\"key\":\"{key}\",\"low\":\"{low}\",\"high\":\"{high}\",\"unit\":\"{unit}\",\"state\":\"chosen\",\"source\":\"Written for the test.\",\"date\":\"2026-12-26\"}}";

    private static readonly string[] Stiff =
        [Value("density", "1250", "1250", "kg/m3"), Value("stiffnessBending", "2000", "2000", "MPa"), Value("stiffnessAcross", "2000", "2000", "MPa"), Value("sideContraction", "0.01", "0.01", "1"), Value("strainMany", "0.4", "0.4", "%")];

    private static readonly string[] Strong = [Value("strengthInPlane", "30", "40", "MPa"), Value("strengthAcross", "20", "30", "MPa"), Value("strengthSlip", "10", "20", "MPa")];

    private static async Task<Guid> Bar(Project project, string[]? values = null, string? grams = null, int length = (int)Length)
    {
        var bar = await project.Box((0, 0, 0), (length, (int)Width, (int)Height), grams);
        if (values is not [])
            await project.Do(new SetBodyMaterialCommand { BodyId = bar, MaterialId = await project.Sheet("material", values ?? [.. Stiff, .. Strong]), Filling = "full" });
        return bar;
    }

    private static string Face(Guid body, string element) => $"{{\"face\":{{\"featureId\":\"{body}\",\"element\":\"{element}\"}}";

    private static string Fixed(Guid body, string element = "-x") => $"[{Face(body, element)},\"kind\":\"fixed\"}}]";

    private static string Pull(Guid body, string element, double z) => $"[{Face(body, element)},\"x\":\"0\",\"y\":\"0\",\"z\":\"{z.ToString(CultureInfo.InvariantCulture)}\"}}]";

    private static Task<Guid> Ask(Project project, Guid body, string? held, string? forces = null, Guid? motion = null)
        => project.Do(new AddStrengthCheckCommand { CheckName = "Bar", Kind = StrengthCheckRecord.Whole, BodyId = body, HeldFaces = held, Forces = forces, MotionId = motion }, "strengthCheckId");

    private static async Task<CalculationAnswer> Answer(Project project, Guid check)
    {
        var result = await project.Session.Query<CalculationAnswer>(new CheckStrengthQuery { StrengthCheckId = check });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        Assert.All(result.Result!.Lines, line => Assert.Equal(Verdict.NotVerified, line.Verdict));
        Assert.All(result.Result.SelfChecks, one => Assert.True(one.Passed, one.Name));
        return result.Result;
    }

    private static double Number(CalculationAnswer answer, string name)
        => answer.Lines.SingleOrDefault(line => line.Name == StrengthWords.Bend) is { Numbers: [_, ..] } bend ? bend.Numbers.Single(number => number.Name == name).Value : throw new InvalidOperationException(string.Join(", ", answer.Lines.Select(line => line.Reason)));

    // The second way: the formula of a bar that is held at one end, with its slip. The edge of the end moves along the bar too, since the end turns.
    private static double Formula(double atTheEnd, double spread)
    {
        double bend = E * Width * Height * Height * Height / 12, slip = 5.0 / 6 * Width * Height * E / 2;
        var down = Length * Length * Length / bend * (atTheEnd / 3 + spread / 8) + Length / slip * (atTheEnd + spread / 2);
        var along = Height / 2 * Length * Length / bend * (atTheEnd / 2 + spread / 6);
        return Math.Sqrt(down * down + along * along);
    }

    // The bar weighs 15 g with the density of its plastic.
    [Theory]
    [InlineData(0, "1", 0.015, true)]
    [InlineData(-1, "50", 0.05, false)]
    public async Task The_Bend_Is_The_One_Of_A_Bar_With_Its_Weight(double force, string? grams, double kg, bool isStrong)
    {
        var project = new Project();
        var bar = await Bar(project, isStrong ? null : Stiff, grams);
        var answer = await Answer(project, await Ask(project, bar, Fixed(bar), force == 0 ? null : Pull(bar, "+x", force)));

        var weight = kg * FreeFall.Gravity;
        var wanted = Formula(-force, weight);
        Assert.InRange(Number(answer, StrengthWords.Movement) / wanted, 0.99, 1.005);
        Assert.InRange(Number(answer, StrengthWords.MovementHigh) / wanted, 0.995, 1.02);
        Assert.Equal(weight, Number(answer, StrengthWords.Weight), 1e-9);
        Assert.Equal([StrengthWords.SupportsBalance], answer.SelfChecks.Select(one => one.Name));
        Assert.Equal(force == 0, answer.Lines.Any(line => line.Reason == StrengthWords.NoForce));
        var strength = answer.Lines.Single(line => line.Name == StrengthWords.Strength);
        Assert.Equal(isStrong ? StrengthWords.StressNotVerified : StrengthWords.StrengthMissing, strength.Reason);
        Assert.Equal(isStrong ? [30.0, 20, 10] : [], strength.Numbers.Where(number => number.Name.StartsWith("strength")).Select(number => number.Value));
        double Of(string name) => strength.Numbers.Single(number => number.Name == name).Value;
        // The second way: the formula of the stress in a bar that bends, at the place that the answer names. Beside the support no stress is read, and the answer says so.
        var arm = Length - Of(StrengthWords.PlaceX);
        var bends = (-force * arm + weight * arm * arm / (2 * Length)) * 6 / (Width * Height * Height);
        Assert.InRange(Of(StrengthWords.StressWhereKnown) / bends, 0.97, 1.03);
        Assert.InRange(bends, Of(StrengthWords.StressWhereKnown) - Of(StrengthWords.StressError), Of(StrengthWords.StressHigh));
        Assert.Contains(answer.Lines, line => line.Name == StrengthWords.Stress && line.Reason == StrengthWords.Of(SolidFault.BesideASupport) && line.Numbers.Any(number => number is { Name: StrengthWords.NotReadUpTo, Value: 20 }));
        // S8.11: the picture for the window has the same bend, and a piece beside the support has no colour. It is never in the written result.
        var picture = answer.Picture!;
        Assert.Equal(Number(answer, StrengthWords.Movement), picture.Pieces.SelectMany(piece => piece.MovementsMm).Max(moves => moves.Length()), Number(answer, StrengthWords.Movement) * 0.02);
        Assert.All(picture.Pieces, piece => Assert.Equal(piece.Stress is null, picture.BandOf(piece) is null));
        Assert.Contains(picture.Pieces, piece => piece.Fault == SolidFault.BesideASupport);
        Assert.Equal([0, BentPart.Bands - 1], new[] { picture.Pieces.Min(picture.BandOf), picture.Pieces.Max(picture.BandOf) }.Select(band => band!.Value));
    }

    // A joint that was made at the place of its bodies has no face of the load, so the question gives it. The load moves: its own mass balances the force of the joint.
    [Fact]
    public async Task A_Motion_Loads_The_Bar_That_Is_Held_And_The_Part_That_It_Holds()
    {
        var project = new Project();
        var (bar, load, joint, motion) = await Moving(project);
        var held = await Answer(project, await Ask(project, bar, Fixed(bar), motion: motion));
        var moving = await Answer(project, await Ask(project, load, null, $"[{Face(load, "+z")},\"joint\":\"{joint}\"}}]", motion));
        Assert.All([held, moving], answer => Assert.Equal(0.1 * FreeFall.Gravity, Number(answer, StrengthWords.Force), 1e-9));
        Assert.InRange(Number(held, StrengthWords.Movement) / Formula(0, 0.115 * FreeFall.Gravity), 0.99, 1.005);
        Assert.InRange(Number(moving, StrengthWords.MovementHigh), 1e-7, 1e-3);
        Assert.All([held, moving], answer => Assert.Contains(answer.Lines, line => line.Name == StrengthWords.Stress && line.Reason == StrengthWords.OneInstant));
        // Nothing holds the load, so its stress is known everywhere. A motion still gives it no name of a highest stress.
        Assert.DoesNotContain(moving.Lines, line => line.Reason == StrengthWords.Of(SolidFault.BesideASupport));
        Assert.Equal([StrengthWords.StressNotVerified, StrengthWords.StrengthMissing], new[] { held, moving }.Select(answer => answer.Lines.Single(line => line.Name == StrengthWords.Strength).Reason));
    }

    // The second way: the mass times the pull of the earth and the push of the order, 4.5 x 2 mm / (0.05 s)^2 = 3.6 m/s2 in its first and in its last third.
    [Fact]
    public async Task The_Loads_Of_A_Motion_Have_Its_Highest_Push()
    {
        var project = new Project();
        var (bar, load) = (await Bar(project), await project.Box((0, 0, -10), (40, 30, 10), "100"));
        var id = await project.Motion([bar], $"[{{'do':'moveBy','axis':'joint:{await project.Join(JointRecord.Slider, bar, "-z", load)}','by':'2','unit':'mm','in':'0.05'}}]");
        var reading = await project.Session.Read((view, _) => MachineReader.Begin(SectionView.Live(view), new InProcessMeshBackend(), view.Records<MotionRecord>().Single(), CancellationToken.None));
        Assert.Equal(id, reading.Motion.Id);
        foreach (var (part, isHeld, side) in new[] { (1, true, -1), (2, false, 1) })
        {
            var its = MotionOnPart.Of(reading.Machine(default), MotionOrders.Of(reading.Motion.Orders, reading.Joints), part, isHeld, default);
            var forces = its.Loads.Select(one => Assert.Single(one.Forces).ForceN).ToList();
            Assert.Equal(0.1 * (FreeFall.Gravity + 3.6), side * forces.MaxBy(force => force.Length()).Z, 1e-9);
            Assert.All(its.Loads, one => Assert.Equal(isHeld ? (new(0, 0, -FreeFall.Gravity), null) : (default, (Vector3D?)default(Vector3D)), (one.WeightNPerKg, one.TurnRate)));
        }
    }

    // A load of 1 kg goes slowly along a bar, from x = 5 to x = 50 mm. The bend is the largest at the end of the way, where the moment about the middle of the bar is not the largest: at the start
    // it is 25 N.mm for each N, and 20 at the end. The second way: the force of the face goes along the bar as an even one and one that grows, and the slip is the one of a beam.
    [Fact]
    public async Task A_Load_That_Goes_Along_The_Bar_Counts_At_Its_Worst_Place()
    {
        var project = new Project();
        var (bar, load) = (await Bar(project, length: 60), await project.Box((0, 0, -10), (10, 30, 10), "1000"));
        var joint = await project.Join(JointRecord.Slider, bar, "+x", load);
        var motion = await project.Motion([bar], $"[{{'do':'moveBy','axis':'joint:{joint}','by':'45','unit':'mm','in':'10'}},{{'do':'moveBy','axis':'joint:{joint}','by':'-45','unit':'mm','in':'10'}}]");
        var answer = await Answer(project, await Ask(project, bar, Fixed(bar), $"[{Face(bar, "-z")},\"joint\":\"{joint}\"}}]", motion));

        double force = FreeFall.Gravity, own = 0.0225 * FreeFall.Gravity, stiff = E * Width * Height * Height * Height / 12, slip = 5.0 / 6 * Width * Height * E / 2;
        var wanted = ((force + own) / 8 * 216000 + 0.35 * force * 20 * 3600) / stiff + (force * 50 + own * 30) / slip;
        Assert.InRange(Number(answer, StrengthWords.MovementHigh) / wanted, 0.995, 1.03);
        Assert.InRange(Number(answer, StrengthWords.Instant), 9.9, 10);
        // The way back gives the loads of the way out again, and each different load counts one time.
        Assert.InRange(Number(answer, StrengthWords.Instants), 9, 30);
        Assert.Contains(StrengthWords.NoMotor, answer.Lines.Select(line => line.Reason));
    }

    // The part is read before its first grid, and a part with many holes needs seconds there. Each edge asks for the stop.
    [Fact]
    public void A_Stop_Ends_The_Reading_Of_The_Part()
        => Assert.Throws<OperationCanceledException>(() => Brep.Rings(KernelSolid.Box(Guid.NewGuid(), 40, 30, 10), new(canceled: true)));

    public static TheoryData<string> Causes => [.. Faults.Keys];

    private static readonly Dictionary<string, Func<Project, Task<(Guid Check, string Reason, bool HasBend)>>> Faults = new()
    {
        ["no material"] = async its => await Bar(its, []) is var bar ? (await Ask(its, bar, Fixed(bar), Pull(bar, "+x", -1)), BendingWords.NoMaterial, false) : default,
        ["no held face"] = async its => await Bar(its) is var bar ? (await Ask(its, bar, null, Pull(bar, "+x", -1)), StrengthWords.NoHeldFace, false) : default,
        ["it lifts off"] = async its => await Bar(its) is var bar ? (await Ask(its, bar, Fixed(bar).Replace("fixed", "slides"), Pull(bar, "+x", -1)), StrengthWords.Of(SolidFault.CanStillMove), false) : default,
        ["it bends far"] = async its => await Bar(its) is var bar ? (await Ask(its, bar, Fixed(bar), Pull(bar, "+x", -5000)), StrengthWords.LargeBend, false) : default,
        ["a held part that moves"] = async its => await Moving(its) is var (_, load, _, motion) ? (await Ask(its, load, Fixed(load), motion: motion), StrengthWords.MovesAndIsHeld, false) : default,
        ["a part that the motion does not have"] = async its => await Moving(its) is var (_, _, _, motion) && await Bar(its) is var other
            ? (await Ask(its, other, Fixed(other), motion: motion), StrengthWords.NotInTheMotion, false) : default,
        ["a joint of another part"] = async its => await Moving(its) is var (bar, load, joint, motion) && await its.Box((0, 0, -60), (20, 10, 10)) is var third
            && await its.Join(JointRecord.Fixed, load, "-z", third) is var other
            ? (await Ask(its, bar, Fixed(bar), $"[{Face(bar, "-z")},\"joint\":\"{other}\"}}]", motion), StrengthWords.JointOfAnotherPart, false) : default,
        ["a joint that nothing holds"] = async its => await Moving(its, kind: JointRecord.Slider) is var (bar, _, _, motion) ? (await Ask(its, bar, Fixed(bar), motion: motion), StrengthWords.NoMotor, true) : default,
        ["a force on the held face"] = async its => await Bar(its) is var bar ? (await Ask(its, bar, Fixed(bar), Pull(bar, "-x", -50)), StrengthWords.ForceOnHeldFace, true) : default,
        ["a load with no mass"] = async its => await Moving(its, null) is var (bar, _, _, motion) ? (await Ask(its, bar, Fixed(bar), motion: motion), MachineWords.NoMass, false) : default,
    };

    private static async Task<(Guid Bar, Guid Load, Guid Joint, Guid Motion)> Moving(Project its, string? grams = "100", string kind = JointRecord.Fixed)
    {
        var (bar, load) = (await Bar(its), await its.Box((0, 0, -10), (40, 30, 10), grams));
        if (grams is not null)
            await its.Do(new SetBodyMaterialCommand { BodyId = load, MaterialId = await its.Sheet("material", Stiff), Filling = "full" });
        var joint = await its.Join(kind, bar, "-z", load);
        return (bar, load, joint, await its.Motion([bar]));
    }

    // Answer refuses each other word than "not verified".
    [Theory]
    [MemberData(nameof(Causes))]
    public async Task What_Nobody_Knows_Has_Its_Line(string cause)
    {
        var project = new Project();
        var (check, reason, hasBend) = await Faults[cause](project);
        var answer = await Answer(project, check);
        Assert.Contains(reason, answer.Lines.Select(line => line.Reason));
        Assert.Equal(hasBend, answer.Lines.Any(line => line.Name == StrengthWords.Bend && line.Numbers.Count > 0));
    }

    // A command refuses a list with something that it does not know, and it says what. Nothing is lost in silence.
    [Theory]
    [InlineData("[{'face':@,'kind':'glued'}]", null, false, "glued")]
    [InlineData("[{'face':@,'kind':'fixed'},{'face':@,'kind':'pin'}]", null, false, "two times")]
    [InlineData("[{'face':@,'kind':'fixed','more':'1'}]", null, false, "more")]
    [InlineData("{'face':@,'kind':'fixed'}", null, false, "list")]
    [InlineData(null, "[{'face':@,'x':'0','y':'0'}]", false, "'z'")]
    [InlineData(null, "[{'face':@,'x':'0','y':'0','z':'1e9'}]", false, "1e9")]
    [InlineData(null, "[{'face':@,'x':'0','y':'0','z':'1'}]", true, "'joint'")]
    [InlineData(null, "[{'face':@,'joint':'00000000-0000-0000-0000-000000000001'}]", false, "motionId")]
    public async Task A_List_With_Something_Unknown_Is_Refused(string? held, string? forces, bool hasMotion, string said)
    {
        var project = new Project();
        var bar = await project.Box((0, 0, 0), (40, 30, 10));
        string? With(string? list) => list?.Replace("@", $"{{'featureId':'{bar}','element':'cap'}}").Replace('\'', '"');
        var result = await project.Session.Apply(new AddStrengthCheckCommand
        {
            CheckName = "Bar", Kind = StrengthCheckRecord.Whole, BodyId = bar, HeldFaces = With(held), Forces = With(forces), MotionId = hasMotion ? await project.Motion([bar]) : null,
        });
        Assert.Equal(DiagnosticCodes.StrengthInvalid, result.Error?.Code);
        Assert.Contains(said, result.Error!.Message);
    }

    // The proof of the row: the window and an agent start one run, and it writes one file. A small memory is the phone.
    [Fact]
    public async Task The_Hand_And_An_Agent_Get_One_File_And_A_Stop_Or_A_Phone_Leaves_It()
    {
        var backend = new InProcessMeshBackend();
        var project = new Project(new DocumentSession(DesignHosting.CreateDefault(backend, app: "v0.1")), backend);
        var file = Path.Combine(folder, "bar.3de");
        DocumentFile.Create(project.Session, file);
        var bar = await Bar(project);
        var check = await Ask(project, bar, Fixed(bar), Pull(bar, "+x", -1));
        var hand = new CheckStrengthQuery { StrengthCheckId = check };
        var agent = new CheckStrengthQueryHandler().Create(new(new Dictionary<string, object?> { ["strengthCheckId"] = check }, Guid.NewGuid()));

        async Task<CalculationRun> Ended(Query query, bool isStopped = false)
        {
            var (run, refusal) = await project.Session.Runs.Start(project.Session, query);
            Assert.Null(refusal);
            while (true)
            {
                var now = (await project.Session.Runs.Get(run!.Id))!;
                if (now.State is not (RunState.Waiting or RunState.Running))
                    return now;
                if (isStopped && now.State == RunState.Running) // not later: a quick computer can end the calculation before the stop
                    project.Session.Runs.Stop(run.Id);
                await Task.Delay(1);
            }
        }

        var first = await Ended(hand);
        var kept = Assert.Single(Directory.GetFiles(file + "-results"));
        Assert.Equal((RunState.Done, true, $"strength-{check:N}.json"), (first.State, first.Saved, Path.GetFileName(kept)));
        var second = await Ended(agent);
        Assert.Single(Directory.GetFiles(file + "-results"));
        Assert.Equal(first.Result!.Inputs, second.Result!.Inputs);
        Assert.Equal(first.Result.Answer.Lines.SelectMany(line => line.Numbers), second.Result.Answer.Lines.SelectMany(line => line.Numbers));
        Assert.False((await project.Session.Runs.Kept(project.Session, agent))!.Stale);

        var old = File.ReadAllBytes(kept);
        await project.Do(new SetStrengthCheckCommand { StrengthCheckId = check, CheckName = "Bar", Kind = StrengthCheckRecord.Whole, BodyId = bar, HeldFaces = Fixed(bar), Forces = Pull(bar, "+x", -2) });
        Assert.True((await project.Session.Runs.Kept(project.Session, hand))!.Stale);
        Assert.Equal(RunState.Stopped, (await Ended(hand, isStopped: true)).State);
        Assert.Equal(old, File.ReadAllBytes(kept));
        Assert.Single(Directory.GetFiles(file + "-results"));

        Assert.True(project.Session.QueryRegistry.TryFind(hand.Name, 1, out var handler));
        ((CheckStrengthQueryHandler)handler).MostBytes = 1_000_000;
        Assert.Equal(DiagnosticCodes.StrengthMemory, (await Ended(hand)).Error?.Code);
        Assert.Equal(DiagnosticCodes.StrengthMemory, (await project.Session.Query<CalculationAnswer>(hand)).Error?.Code);
        Assert.Equal(old, File.ReadAllBytes(kept));
        project.Session.Close();
    }
}
