using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Joints;
using Design.Contracts.Making;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Making;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Fits;

// ADR-0311 (row B7.5, TASK-0686): the function "lock-turn", drawn and made, and the functions of a joint that is open (R-0502).
public sealed class LockTurnTests
{
    private static (double X, double Y)[] Corners(int sides, double width, double turn = 0)
        => [.. Enumerable.Range(0, sides).Select(i => ((2 * i) + 1) * Math.PI / sides + turn).Select(at => (width / 2 / Math.Cos(Math.PI / sides) * Math.Cos(at), width / 2 / Math.Cos(Math.PI / sides) * Math.Sin(at)))];

    // A shaft in a pocket through a block. The two taps are on the sides that look along +x.
    private static async Task<(Guid Block, Guid Shaft)> Pocket(PlantedObjects objects, (double X, double Y)[] pocket, (double X, double Y)[] shaft, double low, double high, double dx = 0)
    {
        var (wide, thin) = (pocket.Max(at => at.X), shaft.Max(at => at.X) + dx);
        var block = await objects.Cut(await objects.Block(-20, 20, -20, 20, -5, 5), await objects.Moved(await objects.Profile(20, pocket), 0, 0, -10));
        var bar = await objects.Moved(await objects.Profile(20, shaft), dx, 0, -10);
        await CheckFitsTests.Fit(objects, FitRecord.LockTurn, low, high, await CheckFitsTests.Face(objects, bar, 'x', 1, thin, 0.001), await CheckFitsTests.Face(objects, block, 'x', -1, wide, 0.001));
        return (block, bar);
    }

    // The word "good" also needs that the shaft cannot turn in the widest pocket of the range. The judge turns the corners in small steps.
    [NativeManifoldTheory]
    [InlineData(6, 6.419, 6, 6.321, 0.04, 0.156, 0, "good", null)]
    [InlineData(4, 10.1, 4, 10, 0.05, 0.2, 0.02, "good", null)]
    [InlineData(12, 10.2, 12, 10, 0.1, 0.3, 0, "good", null)]
    [InlineData(12, 10.2, 12, 10, 0.1, 0.4, 0, "not-verified", FitReason.TurnNotCalculated)]
    [InlineData(6, 6.74, 6, 6.321, 0.04, 0.156, 0, "refused", FitReason.TooWide)]
    [InlineData(6, 6.35, 6, 6.321, 0.04, 0.156, 0, "refused", FitReason.TooTight)]
    [InlineData(12, 10.2, 4, 10, 0.1, 0.3, 0, "not-verified", FitReason.TurnNotCalculated)]
    public async Task A_Shaft_With_Flat_Sides_Is_Stopped_By_Its_Pocket(int of, double pocket, int sides, double shaft, double low, double high, double dx, string verdict, string? reason)
    {
        using var objects = new PlantedObjects();
        await Pocket(objects, Corners(of, pocket), Corners(sides, shaft), low, high, dx);

        var line = Assert.Single((await CheckFitsTests.Check(objects)).Lines, line => line.FitId is not null);

        Assert.Equal((verdict, reason), (line.Verdict, line.Reason));
        if (of == sides && verdict != "refused")
            Assert.Equal(verdict == "good", Enumerable.Range(0, 3600).Any(step => Corners(sides, shaft, step * Math.PI / 3600).Max(at => at.X) * 2 > shaft + high));
    }

    // One pair of sides out of the range is enough, and it is not the pair of the two taps.
    [NativeManifoldFact]
    public async Task Each_Pair_Of_Sides_Must_Be_In_The_Range()
    {
        using var objects = new PlantedObjects();
        await Pocket(objects, [(-5.05, -4.25), (5.05, -4.25), (5.05, 4.25), (-5.05, 4.25)], [(-5, -4), (5, -4), (5, 4), (-5, 4)], 0.05, 0.2);

        var line = Assert.Single((await CheckFitsTests.Check(objects)).Lines);

        Assert.Equal(("refused", FitReason.TooWide, 0.5, 8.5), (line.Verdict, line.Reason, Math.Round(line.TotalGap!.Value, 9), Math.Round(line.Size!.Value, 9)));
    }

    // The bit handle. The drawn bit has the middle of its two sizes, and its sheet has the two ends.
    [NativeManifoldFact]
    public async Task A_Bought_Bit_In_A_Printed_Pocket()
    {
        var bit = MakingCase.Read("M7-22");
        foreach (var (name, word, best, worst, pocket) in new[]
        {
            ("pocket with IT10", "pocket with IT10: answer", 10, 10, 6.419), ("pocket with IT11", "pocket with IT11: answer", 11, 11, 6.419),
            ("pocket with IT14", "pocket with the printing sheet: answer", 9, 14, 6.419), ("pocket with IT7", "pocket with IT7: answer", 7, 7, 6.419), ("", "pocket 6.74: answer", 7, 7, 6.74),
        })
        {
            using var objects = new PlantedObjects();
            var (block, bar) = await Pocket(objects, Corners(6, pocket), Corners(6, 6.321), 0.04, 0.156);
            await CheckMakingTests.Material(objects, block, bar);
            await CheckMakingTests.Way(objects, bar, await CheckMakingTests.Own(objects, CheckMakingTests.Value("outsideLow", "-0.029"), CheckMakingTests.Value("outsideHigh", "0.029")));
            await CheckMakingTests.Way(objects, block, await CheckMakingTests.Own(objects, CheckMakingTests.Grades(best, worst, best, worst)));

            var line = Assert.Single((await objects.Asked<MakingCheckInfo>(new CheckMakingQuery())).Lines);

            bit.Is(word, line.Verdict);
            if (name.Length == 0)
                continue;
            bit.Is($"{name}, low", line.Worst!.Low);
            bit.Is($"{name}, high", line.Worst.High);
            bit.Is("permitted error of the pocket", line.Sizes.Single(size => size.BodyId == block).PermittedError!.Value);
        }
    }

    // The review: each gap is in the range, but the smallest made shaft turns in the largest made pocket. A better maker holds it.
    [NativeManifoldTheory]
    [InlineData(6, 11, 10, 0.5, 1.5, 0.05, 0.45, "not-verified", FitReason.TurnNotCalculated)]
    [InlineData(12, 10.225, 10, 0.1, 0.35, 0.005, 0.12, "not-verified", FitReason.TurnNotCalculated)]
    [InlineData(12, 10.225, 10, 0.1, 0.35, 0.005, 0.02, "good", null)]
    public async Task The_Smallest_Made_Shaft_Is_Also_Held(int sides, double pocket, double shaft, double low, double high, double pocketError, double shaftError, string verdict, string? reason)
    {
        using var objects = new PlantedObjects();
        var (block, bar) = await Pocket(objects, Corners(sides, pocket), Corners(sides, shaft), low, high);
        await CheckMakingTests.Material(objects, block, bar);
        foreach (var (body, way, error) in new[] { (block, "inside", pocketError), (bar, "outside", shaftError) })
            await CheckMakingTests.Way(objects, body, await CheckMakingTests.Own(objects, CheckMakingTests.Value(way + "Low", FormattableString.Invariant($"{-error}")), CheckMakingTests.Value(way + "High", FormattableString.Invariant($"{error}"))));

        var line = Assert.Single((await objects.Asked<MakingCheckInfo>(new CheckMakingQuery())).Lines);

        Assert.Equal((verdict, reason), (line.Verdict, line.Reason));
    }

    // The review: one pair of sides is too wide and the other one is an overlap. The overlap gives the word, so an open joint does not hide it.
    [NativeManifoldFact]
    public async Task An_Overlap_Of_One_Pair_Comes_First()
    {
        using var objects = new PlantedObjects();
        await Pocket(objects, [(-5.25, -4.05), (5.25, -4.05), (5.25, 4.05), (-5.25, 4.05)], [(-5, -4.1), (5, -4.1), (5, 4.1), (-5, 4.1)], 0.05, 0.2);

        Assert.Equal(("refused", FitReason.Overlap), (await CheckFitsTests.Check(objects)).Lines.Where(line => line.FitId is not null).Select(line => (line.Verdict, line.Reason)).Single());
    }

    // R-0502: a lid that is open has no word, and a fault of the closed lid stays refused.
    [NativeManifoldTheory]
    [InlineData(0, 0, "good", null)]
    [InlineData(0, 5, "not-verified", FitReason.JointOpen)]
    [InlineData(0.5, 0, "refused", FitReason.TooWide)]
    [InlineData(0.5, 5, "not-verified", FitReason.JointOpen)]
    [InlineData(-3, 3, "not-verified", FitReason.JointOpen)]
    public async Task An_Open_Lid_Has_No_Word(double gap, double open, string verdict, string? reason)
    {
        using var objects = new PlantedObjects();
        var box = await objects.Block(0, 20, 0, 20, 0, 10);
        var lid = await objects.Block(0, 20, 0, 20, 10 + gap, 14);
        var top = await CheckFitsTests.Face(objects, box, 'z', 1, 10);
        await CheckFitsTests.Fit(objects, FitRecord.Rest, await CheckFitsTests.Face(objects, lid, 'z', -1, 10 + gap), top);
        var joint = await objects.Made(new AddJointCommand { Kind = JointRecord.Slider, ParentBodyId = box, ParentFeatureId = Guid.Parse(top.Split(':')[1]), ParentElement = top.Split(':')[2], ChildBodyId = lid, AsPlaced = true }, "jointId");
        if (open > 0)
            Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(new SetJointValueCommand { JointId = joint, Distance = open })).Status);

        var line = (await CheckFitsTests.Check(objects)).Lines.Single(line => line.FitId is not null);

        Assert.Equal((verdict, reason), (line.Verdict, line.Reason));
    }

    // R-0503: the lid enters its box by 3 mm at the start of the joints, and it is on the box when they are open by 3 mm. Each joint is
    // "parent>child:open", with b the box, l the lid and r, s two rails beside them. An excluded rail still places its bodies. The judge follows each body to its first parent.
    [NativeManifoldTheory]
    [InlineData("r>l:3", true)]
    [InlineData("r>b:0 r>l:3", true)]
    [InlineData("r>b:0 r>s:3 s>l:0", true)]
    [InlineData("r>b:-3 r>l:0", true)]
    [InlineData("r>b:0 r>l:0", false)]
    [InlineData("r>b:3 b>l:0", false)]
    [InlineData("b>l:0 l>s:3", false)]
    [InlineData("b>l:0 r>s:3", false)]
    [InlineData("r>b:0 r>l:3", true, 'r')]
    [InlineData("r>b:0 r>s:3 s>l:0", true, 's')]
    [InlineData("r>b:0 r>l:0", false, 'r')]
    public async Task An_Open_Joint_Counts_Through_Each_Chain(string joints, bool moved, char? excluded = null)
    {
        using var objects = new PlantedObjects();
        var links = joints.Split(' ').Select(text => (Parent: text[0], Child: text[2], Open: double.Parse(text[4..], System.Globalization.CultureInfo.InvariantCulture))).ToList();
        double Height(char body) => links.Where(link => link.Child == body).Select(link => link.Open + Height(link.Parent)).FirstOrDefault();
        double Top(char body) => (body == 'l' ? 14 : 10) - Height(body);
        Assert.Equal(moved, Height('l') != Height('b'));

        var bodies = new Dictionary<char, Guid>();
        foreach (var (body, x) in new[] { ('b', 0), ('l', 0), ('r', 40), ('s', 80) })
            bodies[body] = await objects.Block(x, x + 20, 0, 20, body == 'l' ? Top(body) - 4 : Top(body) - 10, Top(body));
        await CheckFitsTests.Fit(objects, FitRecord.Rest, await CheckFitsTests.Face(objects, bodies['l'], 'z', -1, Top('l') - 4), await CheckFitsTests.Face(objects, bodies['b'], 'z', 1, Top('b')));
        await CheckMakingTests.Material(objects, bodies['b'], bodies['l']);
        var own = await CheckMakingTests.Own(objects, CheckMakingTests.Grades(6, 6, 6, 6));
        var made = new List<Guid>();
        foreach (var (parent, child, _) in links)
        {
            var top = (await CheckFitsTests.Face(objects, bodies[parent], 'z', 1, Top(parent))).Split(':');
            made.Add(await objects.Made(new AddJointCommand { Kind = JointRecord.Slider, ParentBodyId = bodies[parent], ParentFeatureId = Guid.Parse(top[1]), ParentElement = top[2], ChildBodyId = bodies[child], AsPlaced = true }, "jointId"));
        }

        foreach (var (joint, link) in made.Zip(links).Where(pair => pair.Second.Open != 0))
            Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(new SetJointValueCommand { JointId = joint, Distance = link.Open })).Status);
        if (excluded is { } rail)
            Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(new SetBodyRoleCommand { BodyId = bodies[rail], Role = "excluded" })).Status);

        var line = (await CheckFitsTests.Check(objects)).Lines.Single(line => line.FitId is not null);
        Assert.Equal(moved ? ("not-verified", FitReason.JointOpen) : ("good", null), (line.Verdict, line.Reason));
        var making = Assert.Single((await objects.Asked<MakingCheckInfo>(new CheckMakingQuery { ProcessId = own })).Lines);
        Assert.True(moved ? making.Verdict != "good" : making.DrawnVerdict == "good", $"{making.Verdict} {making.Reason} {making.DrawnVerdict}");
    }

    // The judge of the loops: it follows each way between two bodies, link by link, on small random designs with tight and waiting joints.
    [Fact]
    public void An_Open_Joint_Counts_On_Each_Way_Of_A_Loop()
    {
        var random = new Random(529);
        var counted = 0;
        for (var round = 0; round < 400; round++)
        {
            var bodies = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToList();
            var at = new JointConnector(null, null, new DatumFrame(new DatumPoint(0, 0, 0), new DatumAxis(1, 0, 0), new DatumAxis(0, 1, 0), new DatumAxis(0, 0, 1)));
            var joints = Enumerable.Range(0, random.Next(1, 8)).Select(_ => (Parent: random.Next(5), Child: random.Next(1, 6))).Where(pair => pair.Parent < pair.Child)
                .Select(pair => new JointRecord(Guid.NewGuid(), JointRecord.Slider, bodies[pair.Parent], at, bodies[pair.Child], at, JointValue.None with { Distance = random.Next(4) == 0 ? 3 : 0 }, null, random.Next(3) == 0 ? JointRecord.Waiting : JointRecord.Tight)).ToList();
            List<(Guid A, Guid B, bool Open)> links = [.. joints.Select(joint => (joint.ParentBodyId, joint.ChildBodyId, joint.Value.Distance > 0)),
                .. bodies.Where(body => !joints.Any(joint => joint.ChildBodyId == body && joint.State == JointRecord.Tight)).Select(body => (Guid.Empty, body, false))];
            bool Opens(Guid from, Guid to, bool open, Guid[] seen) => from == to ? open : links.Where(link => link.A == from || link.B == from)
                .Select(link => (Next: link.A == from ? link.B : link.A, link.Open)).Any(link => !seen.Contains(link.Next) && Opens(link.Next, to, open || link.Open, [.. seen, link.Next]));

            var made = new OpenJoints(joints, bodies);
            foreach (var (a, b) in bodies.SelectMany(a => bodies.Where(b => a != b).Select(b => (a, b))))
            {
                Assert.Equal(Opens(a, b, false, [a]), made.Between(a, b));
                counted += made.Between(a, b) ? 1 : 0;
            }
        }

        Assert.InRange(counted, 1000, 11000);
    }
}
