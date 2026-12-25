using System.Globalization;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Assembly;
using Design.Tests.Geometry;
using Design.Tests.Governance;

namespace Design.Tests.Scenarios;

// ADR-0244 (phase P28, TASK-0557): the scenario harness. The fixture of the bookcase uses the native backend, as its tests did,
// and cannot skip in continuous integration (NativeManifoldFact). The SIXpack reads the robot files of the owner
// and skips where they are absent (RobotFilesFact). The tests of the harness itself move a box, so they use the native backend too.
public sealed class ScenarioHarnessTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("3de-scenario-tests-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static string Failed(IReadOnlyList<ScenarioOutcome> outcomes)
        => string.Join("\n", outcomes.Where(outcome => !outcome.Passed).Select(outcome => $"{outcome.Criterion}: {outcome.Detail}"));

    // Item 4: the bookcase gives its 19 bodies with their names, each box of the table exactly, and the same bodies after a save
    // and an open.
    [NativeManifoldFact]
    public async Task The_Bookcase_Meets_Each_Criterion()
    {
        var outcomes = await ScenarioHarness.Run(ScenarioFixtures.Bookcase, () => new ManifoldGeometryBackend(), _folder, null);

        Assert.True(outcomes.All(outcome => outcome.Passed), Failed(outcomes));
        Assert.Equal(1 + 19 + 1, outcomes.Count);
    }

    // ADR-0267 (row R28, TASK-0583): the three modules of the bookcase give their 12 panels and boxes, no fault, and the same
    // bodies after a save and an open (criterion C2).
    [NativeManifoldFact]
    public async Task The_Bookcase_Modules_Meet_Each_Criterion()
    {
        var outcomes = await ScenarioHarness.Run(ScenarioFixtures.BookcaseModules, () => new ManifoldGeometryBackend(), _folder, null);

        Assert.True(outcomes.All(outcome => outcome.Passed), Failed(outcomes));
        Assert.Equal(1 + 12 + 1 + 1, outcomes.Count);
    }

    // Item 4: the SIXpack gives its 28 bodies and 24 joints, and no fault at the zero of each joint.
    [RobotFilesFact]
    public async Task The_Sixpack_Meets_Each_Criterion()
    {
        var outcomes = await ScenarioHarness.Run(
            ScenarioFixtures.Sixpack, () => new ManifoldGeometryBackend(), _folder, Environment.GetEnvironmentVariable(ScenarioHarness.RobotFilesSetting));

        Assert.True(outcomes.All(outcome => outcome.Passed), Failed(outcomes));
        Assert.Equal(3, outcomes.Count);
    }

    // Item 4: the table of the lamp names each pair of its seven bodies once, and each intended contact touches.
    [Fact]
    public void The_Lamp_Fixture_Names_Each_Pair_Of_Its_Bodies_Once()
    {
        var names = ScenarioFixtures.LampBoxes.Keys.ToList();
        var pairs = ScenarioFixtures.LampPairs.Select(pair => string.CompareOrdinal(pair.A, pair.B) < 0 ? (pair.A, pair.B) : (pair.B, pair.A)).ToList();

        Assert.Equal(names.Count * (names.Count - 1) / 2, pairs.Distinct().Count());
        Assert.Equal(pairs.Count, pairs.Distinct().Count());
        Assert.All(pairs, pair => Assert.True(names.Contains(pair.Item1) && names.Contains(pair.Item2), $"{pair} is not a pair of the lamp."));
        Assert.All(LampSupportCase.IntendedContacts, contact => Assert.Contains(ScenarioFixtures.LampPairs,
            pair => ScenarioFixtures.LampIntended(pair.A, pair.B) && pair.Class == PairClass.Touching && (pair.A == contact.A || pair.B == contact.A)));
        Assert.Equal(LampSupportCase.IntendedContacts.Count, ScenarioFixtures.LampPairs.Count(pair => ScenarioFixtures.LampIntended(pair.A, pair.B)));
    }

    // Two boxes of 10 mm, "A" at the origin and "B" moved by dx along x: with dx = 10 they touch, with dx = 4 they overlap.
    private static Scenario Boxes(double dx, IReadOnlyList<Criterion> criteria) => new("boxes", "test", async context =>
    {
        var session = context.Session;
        var a = BookcaseCase.Output(await BookcaseCase.Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        await BookcaseCase.Applied(session, new RenameBodyCommand { BodyId = a, NewName = "A" });
        var box = BookcaseCase.Output(await BookcaseCase.Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var b = BookcaseCase.Output(await BookcaseCase.Applied(session, new TranslateCommand { BodyId = box, Dx = dx, Dy = 0, Dz = 0 }));
        await BookcaseCase.Applied(session, new RenameBodyCommand { BodyId = b, NewName = "B" });
        return new Dictionary<string, Guid> { ["A"] = a, ["B"] = b };
    }, criteria);

    private Task<IReadOnlyList<ScenarioOutcome>> Run(Scenario scenario) => ScenarioHarness.Run(scenario, () => new ManifoldGeometryBackend(), _folder, null);

    // Row B1.7: the three kept lids. The tests of the window show the words of the same three.
    [NativeManifoldTheory]
    [InlineData("lid-good")]
    [InlineData("lid-rubs")]
    [InlineData("lid-no-function")]
    public async Task Each_Kept_Lid_Gives_Its_Word(string name)
    {
        var outcomes = await Run(ScenarioFixtures.All.Single(scenario => scenario.Name == name));

        Assert.Equal(3, outcomes.Count);
        Assert.True(outcomes.All(outcome => outcome.Passed), Failed(outcomes));
    }

    // Row B1.7: a wrong word, a wrong reason, a wrong gap, a line too few and a line too many each fail.
    [NativeManifoldFact]
    public async Task The_Lines_Of_The_Gaps_Must_All_Agree()
    {
        (string?, string, string?, double?) slide = (FitRecord.SlideWide, "refused", FitReason.TooTight, 0.10), rest = (FitRecord.Rest, "good", null, 0);
        FitsAre[] wrong =
        [
            new("good", [slide, rest]),
            new("refused", [(FitRecord.SlideWide, "good", FitReason.TooTight, 0.10), rest]),
            new("refused", [(FitRecord.SlideWide, "refused", FitReason.TooWide, 0.10), rest]),
            new("refused", [(FitRecord.SlideWide, "refused", FitReason.TooTight, 0.11), rest]),
            new("refused", [(FitRecord.SlideWide, "refused", FitReason.TooTight, null), rest]),
            new("refused", [(FitRecord.SlideFine, "refused", FitReason.TooTight, 0.10), rest]),
            new("refused", [slide]),
            new("refused", [slide, rest, rest]),
        ];
        var outcomes = await Run(ScenarioFixtures.RubbingLid with { Criteria = [new FitsAre("refused", [slide, rest]), .. wrong] });

        Assert.Equal([true, .. wrong.Select(_ => false)], outcomes.Select(outcome => outcome.Passed));
        Assert.Equal("the check gives refused: slide-wide refused (too tight) 0.1 mm; rest good 0 mm", outcomes[1].Detail);
    }

    // Item 2: each kind of criterion passes on true data, and the outcomes keep the order of the criteria.
    [NativeManifoldFact]
    public async Task Each_Kind_Of_Criterion_Passes_On_True_Data()
    {
        Criterion[] criteria =
        [
            new BodiesAre(["B", "A"], DocumentNames: true),
            new BoxIs("B", new Aabb(5, -5, -5, 15, 5, 5)),
            new BoxIs("A", new Aabb(-5.4, -5, -5, 5, 5, 5.4), Tolerance: 0.5),
            new LowestAt("A", -5),
            new PairIs("A", "B", PairClass.Touching, Intended: false),
            new JointCountIs(0),
            new NoFault([], Margin: 1),
            new SaveAndOpen(),
        ];

        var outcomes = await Run(Boxes(10, criteria));

        Assert.True(outcomes.All(outcome => outcome.Passed), Failed(outcomes));
        Assert.Equal(criteria.Select(criterion => criterion.Text), outcomes.Select(outcome => outcome.Criterion));
        // A length has a point and at most three decimals in each culture.
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            Assert.Equal("the box of A is (-5.4, -5, -5) to (5, 5, 5.4), within 0.5 mm", criteria[2].Text);
            Assert.Equal("(0, 0, 0) to (3, 1, 2.123)", Criterion.Mm(new Aabb(0, 0, 0, 2.9999999999, 1, 2.1234)));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    // Item 2: each kind of criterion fails on wrong data, with a detail, and one failure does not stop the next criterion.
    [NativeManifoldFact]
    public async Task Each_Kind_Of_Criterion_Fails_On_Wrong_Data()
    {
        Criterion[] criteria =
        [
            new BodiesAre(["A"], DocumentNames: true),
            new BodiesAre(["A", "C"], DocumentNames: false),
            new BoxIs("B", new Aabb(5, -5, -5, 15, 5, 6)),
            new BoxIs("A", new Aabb(-5.6, -5, -5, 5, 5, 5), Tolerance: 0.5),
            new BoxIs("A", new Aabb(-5, -5, -5, 5, 5, 5.6), Tolerance: 0.5),
            new LowestAt("A", -4),
            new PairIs("A", "B", PairClass.Apart, Intended: false),
            new PairIs("A", "Z", PairClass.Apart, Intended: false),
            new JointCountIs(1),
        ];

        var outcomes = await Run(Boxes(10, criteria));

        Assert.Equal(criteria.Length, outcomes.Count);
        Assert.All(outcomes, outcome => Assert.False(outcome.Passed, $"{outcome.Criterion} passed: {outcome.Detail}"));
        Assert.All(outcomes, outcome => Assert.NotEmpty(outcome.Detail));
        Assert.Contains("no body named 'Z'", outcomes[7].Detail, StringComparison.Ordinal);
    }

    // A kind of criterion that the harness does not know.
    private sealed record Unknown : Criterion
    {
        public override string Text => "unknown";
    }

    // Item 2: BodiesAre fails for a body of the Document that the builder does not give, and with DocumentNames for a body whose
    // name in the Document is not its name in the scenario; a criterion of a kind that the harness does not know fails.
    [NativeManifoldFact]
    public async Task The_Bodies_Of_The_Document_And_Their_Names_Must_Agree()
    {
        Scenario Renamed(Func<IReadOnlyDictionary<string, Guid>, IReadOnlyDictionary<string, Guid>> names, IReadOnlyList<Criterion> criteria)
            => new("renamed", "test", async context => names(await Boxes(10, []).Build(context)), criteria);

        var one = await Run(Renamed(all => new Dictionary<string, Guid> { ["A"] = all["A"] }, [new BodiesAre(["A"], DocumentNames: false)]));
        var other = await Run(Renamed(
            all => new Dictionary<string, Guid> { ["A"] = all["A"], ["X"] = all["B"] },
            [new BodiesAre(["A", "X"], DocumentNames: true), new BodiesAre(["A", "X"], DocumentNames: false), new Unknown()]));

        Assert.False(Assert.Single(one).Passed);
        Assert.Contains("holds 2 bodies", one[0].Detail, StringComparison.Ordinal);
        Assert.Equal([false, true, false], other.Select(outcome => outcome.Passed));
        Assert.Contains("X has the name 'B'", other[0].Detail, StringComparison.Ordinal);
    }

    // Item 2: the count of the joints is exact: a Document with one fixed joint has one joint, not zero.
    [NativeManifoldFact]
    public async Task The_Count_Of_The_Joints_Is_Exact()
    {
        var joined = new Scenario("joined", "test", async context =>
        {
            var bodies = await Boxes(10, []).Build(context);
            await BookcaseCase.Applied(context.Session, new AddJointCommand
            {
                Kind = JointRecord.Fixed, ParentBodyId = bodies["A"], ParentFeatureId = bodies["A"], ParentElement = "+x", ChildBodyId = bodies["B"], AsPlaced = true,
            });
            return bodies;
        }, [new JointCountIs(1), new JointCountIs(0)]);

        Assert.Equal([true, false], (await Run(joined)).Select(outcome => outcome.Passed));
    }

    // Item 2: an overlap is a fault unless the criterion names the pair as intended; a pair check of an overlap that is not
    // intended fails too.
    [NativeManifoldFact]
    public async Task An_Overlap_Is_A_Fault_Unless_It_Is_Intended()
    {
        var outcomes = await Run(Boxes(4,
        [
            new NoFault([], Margin: 1),
            new NoFault([("B", "A")], Margin: 1),
            new PairIs("A", "B", PairClass.Overlapping, Intended: false),
            new PairIs("A", "B", PairClass.Overlapping, Intended: true),
        ]));

        Assert.Equal([false, true, false, true], outcomes.Select(outcome => outcome.Passed));
        Assert.Contains("A x B", outcomes[0].Detail, StringComparison.Ordinal);
    }

    // Item 1: a builder that fails gives one failed outcome with its message, and no criterion is checked.
    [NativeManifoldFact]
    public async Task A_Builder_That_Fails_Gives_One_Failed_Outcome()
    {
        var scenario = new Scenario("broken", "test", _ => throw new InvalidOperationException("no part"), [new JointCountIs(0), new SaveAndOpen()]);

        var outcome = Assert.Single(await Run(scenario));

        Assert.Equal((ScenarioHarness.BuildText, false, "no part"), (outcome.Criterion, outcome.Passed, outcome.Detail));
    }

    // Item 2: a save and an open differ when a warning, the version, a body record or a box differs.
    [Fact]
    public void A_Save_And_An_Open_Differ_In_Each_Part_Of_The_Snapshot()
    {
        var record = new Design.Contracts.BodyRecord(new Design.Contracts.BodyHandle(Guid.NewGuid()), "box", "A", true);
        var box = new Aabb(0, 0, 0, 1, 1, 1);
        ScenarioHarness.Snapshot Of(Design.Contracts.BodyRecord body, Aabb bound, long version)
            => new([body], new SortedDictionary<Guid, Aabb> { [body.Handle.Id] = bound }, version);
        var before = Of(record, box, 3);

        Assert.Empty(ScenarioHarness.Differences(before, Of(record, box, 3), 0));
        Assert.Single(ScenarioHarness.Differences(before, Of(record, box, 3), 1));
        Assert.Single(ScenarioHarness.Differences(before, Of(record, box, 4), 0));
        Assert.Single(ScenarioHarness.Differences(before, Of(record with { Name = "B" }, box, 3), 0));
        Assert.Single(ScenarioHarness.Differences(before, Of(record, box with { MaxZ = 2 }, 3), 0));
    }

    // Item 3: the report gives the use and the names of the scenarios for a wrong use, refuses a scenario of robot files with no
    // folder, and gives one line for each criterion and a last line with the count. The exit code says pass, fail or wrong use.
    [NativeManifoldFact]
    public async Task The_Report_Gives_A_Line_For_Each_Criterion_And_An_Exit_Code()
    {
        Scenario[] scenarios =
        [
            Boxes(10, [new JointCountIs(0), new LowestAt("A", -5)]),
            Boxes(10, [new JointCountIs(0), new LowestAt("A", 0)]) with { Name = "wrong" },
            ScenarioFixtures.Sixpack,
        ];
        async Task<(int Code, string Text)> Report(params string[] args)
        {
            using var output = new StringWriter();
            var code = await ScenarioReport.Run(args, output, scenarios, () => new ManifoldGeometryBackend(), null);
            return (code, output.ToString());
        }

        var none = await Report();
        Assert.Equal(2, none.Code);
        Assert.Contains("boxes (test), wrong (test), sixpack (R37)", none.Text, StringComparison.Ordinal);
        Assert.Equal(2, (await Report("absent")).Code);
        Assert.Equal(2, (await Report("boxes", "--robot", _folder)).Code);
        var robot = await Report("sixpack");
        Assert.Equal(2, robot.Code);
        Assert.Contains(ScenarioHarness.RobotFilesSetting, robot.Text, StringComparison.Ordinal);
        Assert.Equal(2, (await Report("sixpack", ScenarioReport.RobotFilesOption, Path.Combine(_folder, "absent"))).Code);

        var passed = await Report("boxes");
        Assert.Equal(0, passed.Code);
        Assert.Equal(["pass  0 joints: the Document holds 0 joints", "pass  A is not under z -5: the lowest z is -5", "boxes (test): 2 criteria, 0 failed"],
            passed.Text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        var failed = await Report("wrong");
        Assert.Equal(1, failed.Code);
        Assert.Contains("FAIL  A is not under z 0: the lowest z is -5", failed.Text, StringComparison.Ordinal);
        Assert.Contains("wrong (test): 2 criteria, 1 failed", failed.Text, StringComparison.Ordinal);
    }

    // Item 3: the program compiles the harness, the report, the fixtures and their builders from this project, so the program and
    // the tests use one harness, and it gives the report the fixtures, the native backend and the setting of the robot files.
    [Fact]
    public void The_Program_Compiles_The_Harness_Of_The_Tests()
    {
        var project = RepositoryFiles.Read("eng", "scenario-run", "ScenarioRun.csproj");
        foreach (var file in new[]
                 {
                     @"Scenarios\ScenarioHarness.cs", @"Scenarios\ScenarioReport.cs", @"Scenarios\ScenarioFixtures.cs",
                     @"Assembly\BookcaseCase.cs", @"Assembly\LampSupportCase.cs", @"Assembly\SixpackCase.cs", @"Assembly\BookcaseModuleCase.cs", @"Assembly\LidCase.cs",
                 })
            Assert.Contains($@"<Compile Include=""..\..\Design.Tests\{file}""", project, StringComparison.Ordinal);
        var program = RepositoryFiles.Read("eng", "scenario-run", "Program.cs");
        Assert.Contains("ScenarioReport.Run(args, Console.Out, ScenarioFixtures.All, () => new ManifoldGeometryBackend(),", program, StringComparison.Ordinal);
        Assert.Contains("Environment.GetEnvironmentVariable(ScenarioHarness.RobotFilesSetting)", program, StringComparison.Ordinal);
    }
}
