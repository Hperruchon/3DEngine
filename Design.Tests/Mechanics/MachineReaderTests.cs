using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Mechanics;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Tests.Geometry;
using Design.Values;

namespace Design.Tests.Mechanics;

// ADR-0809 (row S3.4, TASK-1629): from a project to the numbers of a machine. The robot of the owner is private: this file builds a robot of the same form with commands.
public sealed class MachineReaderTests
{
    private const double Degree = Math.PI / 180;

    // A project made by commands, with the backend that its bodies need.
    internal sealed class Project
    {
        private readonly IGeometryBackend backend;

        public IGeometryBackend Backend => backend;

        // The project of a host.
        public Project(DocumentSession session, IGeometryBackend given) => (Session, backend) = (session, given);

        public Project(IQueryHandler? calculation = null, IGeometryBackend? own = null)
        {
            backend = own ?? new InProcessMeshBackend();
            var kit = DesignHosting.CreateDefault(backend, assets: Assets);
            if (calculation is not null)
                kit.QueryRegistry.Register(calculation);
            Session = new(kit);
        }

        public DocumentSession Session { get; }

        public AssetBytes Assets { get; } = new();

        public async Task<Guid> Do(Command command, string output = "bodyId")
        {
            var result = await Session.Apply(command);
            Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
            return result.Outputs.TryGet<Guid>(output, out var id) ? id : Guid.Empty;
        }

        public Task<Guid> Sheet(string family, params string[] values)
            => Do(new AddDataSheetCommand { Sheet = MotorRecordTests.Text(family, string.Join(',', values), "\"reference\":\"ST-3215-C046\",") }, "sheetId");

        // A full box with its low corner and its sizes in mm, and its mass in g. With no mass, it also has no material.
        public async Task<Guid> Box((double X, double Y, double Z) low, (int X, int Y, int Z) size, string? mass = "10", string state = "measured")
        {
            var body = await Do(new CreateBoxCommand { SizeX = size.X, SizeY = size.Y, SizeZ = size.Z });
            if (await Do(new PlaceBodyCommand { BodyId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = low.X + size.X / 2.0, Dy = low.Y + size.Y / 2.0, Dz = low.Z + size.Z / 2.0 }) is var placed && placed != Guid.Empty)
                body = placed;
            await Do(new SetBodyMaterialCommand { BodyId = body, Filling = "full" });
            if (mass is not null)
                await Do(new SetBodyMassCommand { BodyId = body, Mass = mass, MassLow = mass, MassHigh = mass, State = state, Source = "Written for the test." });
            return body;
        }

        // The child stays at its place. The axis of a pivot goes through the centre of the face of the parent.
        public Task<Guid> Join(string kind, Guid parent, string face, Guid child)
            => Do(new AddJointCommand { Kind = kind, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = face, ChildBodyId = child, AsPlaced = true }, "jointId");

        public Task Turn(Guid joint, double radians) => Do(new SetJointValueCommand { JointId = joint, Cos = Math.Cos(radians), Sin = Math.Sin(radians) });

        public Task<Guid> Motion(IEnumerable<Guid> held, string orders = "[]")
            => Do(new AddMotionCommand { MotionName = "Walk", Orders = orders.Replace('\'', '"'), HeldBodyIds = string.Join(',', held), WeightX = 0, WeightY = 0, WeightZ = -1 }, "motionId");

        public async Task<Machine> Read(Guid motion) => (await Session.Read((view, _) =>
            MachineReader.Begin(SectionView.Live(view), backend, view.Records<MotionRecord>().Single(item => item.Id == motion), CancellationToken.None))).Machine(CancellationToken.None);

        public async Task<Machine> Hold(params Guid[] held) => await Read(await Motion(held));

        public Task<Dictionary<Guid, BodyPlacement>> Places() => Session.Read((view, _) => view.Bodies.ToDictionary(body => body.Handle.Id, Placements.Of));
    }

    // The arm of the case MOT-23: 200 mm and 99.2 g from the axis to its end, and 0.5 kg at its end.
    private sealed record Arm(Project Project, Guid Ground, Guid Beam, Guid Load, Guid Pivot, Guid Hold);

    private static async Task<Arm> Build()
    {
        var project = new Project();
        var ground = await project.Box((0, 0, 0), (40, 40, 40));
        var beam = await project.Box((20, 40, 10), (200, 20, 20), "99.2");
        var load = await project.Box((210, 40, 10), (20, 20, 20), "500");
        return new(project, ground, beam, load, await project.Join(JointRecord.Pivot, ground, "+y", beam), await project.Join(JointRecord.Fixed, beam, "+x", load));
    }

    private static string Word(Machine machine) => Verdicts.Token(machine.Best);

    private static (string Kind, string Word, Guid[] Ids) Only(Machine machine) => Assert.Single(machine.Findings) is var found ? (found.Kind, Verdicts.Token(found.Best), [.. found.Ids]) : default;

    [Fact]
    public async Task An_Arm_Gives_Its_Masses_Its_Places_And_The_Torque_Of_Its_Weight()
    {
        var arm = await Build();
        var machine = await arm.Project.Hold(arm.Ground);
        Assert.Empty(machine.Findings);
        Assert.Equal("good", Word(machine));
        Assert.Equal([null, arm.Ground, arm.Beam, arm.Load], machine.Parts.Select(part => part.BodyId));
        Assert.Equal([false, false, true, true], machine.Parts.Select(part => part.Moves));

        // By hand: the centre of the beam is at (120, 50, 20) mm, and its inertia about it is m (a2 + b2) / 12.
        var beam = machine.Parts[2].Value!.Value;
        Assert.Equal(0.0992, beam.Mass, 1e-12);
        Assert.Equal(0, (beam.Centre - new Vector3D(0.120, 0.050, 0.020)).Length(), 1e-12);
        Assert.Equal(0.0992 * (0.02 * 0.02 + 0.02 * 0.02) / 12, beam.Inertia.XX, 1e-12);
        Assert.Equal(0.0992 * (0.2 * 0.2 + 0.02 * 0.02) / 12, beam.Inertia.YY, 1e-12);

        // By hand: 9.81 (0.0992 x 0.1 + 0.5 x 0.2) = 1.0783 N.m about the axis.
        var linked = machine.Linked(part => part.Value)!;
        var forces = linked.Forces([.. machine.Joints.Select(joint => new JointMotion(joint.Now, 0, 0))], []);
        Assert.Equal(1.0783152, Math.Abs(forces[1].Effort), 1e-9);
    }

    // A pivot, a slider, a second pivot and a fixed joint, from the ground to the end.
    private sealed record Chain(Project Project, Guid Ground, Guid Last, Guid Pivot, Guid Slider, Guid Second);

    private static async Task<Chain> BuildChain()
    {
        var project = new Project();
        var ground = await project.Box((0, 0, 0), (40, 40, 40));
        var beam = await project.Box((20, 40, 10), (200, 20, 20));
        var slide = await project.Box((190, 60, 30), (20, 20, 20));
        var tip = await project.Box((210, 60, 30), (20, 20, 90));
        var last = await project.Box((205, 80, 100), (30, 30, 30));
        var pivot = await project.Join(JointRecord.Pivot, ground, "+y", beam);
        var slider = await project.Join(JointRecord.Slider, beam, "+z", slide);
        var second = await project.Join(JointRecord.Pivot, slide, "+x", tip);
        await project.Join(JointRecord.Fixed, tip, "+y", last);
        return new(project, ground, last, pivot, slider, second);
    }

    // The second way: the project places its bodies with its own exact tree, and the calculation gives the same places from the joints. A held body at the end reads the
    // same joints in the other direction.
    [Fact]
    public async Task The_Joints_Move_The_Parts_As_The_Project_Does()
    {
        var (project, ground, last, pivot, slider, second) = await BuildChain();
        await project.Turn(pivot, 25 * Degree);
        await project.Turn(second, -50 * Degree);
        var home = await project.Places();
        var (fromGround, fromTip) = (await project.Hold(ground), await project.Hold(last));

        await project.Turn(pivot, -40 * Degree);
        await project.Do(new SetJointValueCommand { JointId = slider, Distance = 35 });
        await project.Turn(second, 100 * Degree);
        var now = await project.Places();
        var values = new Dictionary<Guid, double> { [pivot] = -40 * Degree, [slider] = 0.035, [second] = 100 * Degree };
        foreach (var (machine, held) in new[] { (fromGround, ground), (fromTip, last) })
        {
            Assert.All(machine.Linked(part => part.Value)!.Bodies([.. machine.Joints.Select(joint => new JointMotion(joint.Now, 0, 0))]), body => Assert.Equal(0, body.Position.Length(), 1e-12));
            var bodies = machine.Linked(part => part.Value)!.Bodies([.. machine.Joints.Select(joint => new JointMotion(joint.JointId is { } id && values.TryGetValue(id, out var value) ? value : 0, 0, 0))]);
            BodyPlacement Moved(Guid body) => Placements.Compose(now[body], Placements.Inverse(home[body]));
            var back = Placements.Inverse(Moved(held));
            Assert.Equal(6, machine.Parts.Count);
            foreach (var (part, motion) in machine.Parts.Zip(bodies).Skip(1))
            {
                var expected = Placements.Compose(back, Moved(part.BodyId!.Value));
                Assert.Equal(0, (motion.Position - new Vector3D(expected.Dx, expected.Dy, expected.Dz) * 1e-3).Length(), 1e-9);
                var side = expected.Qw * motion.Turn.W + expected.Qx * motion.Turn.X + expected.Qy * motion.Turn.Y + expected.Qz * motion.Turn.Z;
                Assert.Equal(1, Math.Abs(side) / Math.Sqrt(expected.Qw * expected.Qw + expected.Qx * expected.Qx + expected.Qy * expected.Qy + expected.Qz * expected.Qz), 1e-9);
            }
        }

        // A second reading gives the values that the test gave.
        Assert.All((await project.Hold(ground)).Joints.Where(joint => joint.JointId is { } id && values.ContainsKey(id)), joint => Assert.Equal(values[joint.JointId!.Value], joint.Now, 1e-12));
    }

    [Fact]
    public async Task The_Words_Of_Case_44()
    {
        async Task<(Machine Machine, Arm Arm, Guid Added)> With((double X, double Y, double Z) low, Func<Arm, Guid, Task>? join = null)
        {
            var arm = await Build();
            var added = await arm.Project.Box(low, (20, 20, 20));
            if (join is not null)
                await join(arm, added);
            return (await arm.Project.Hold(arm.Ground), arm, added);
        }

        var cover = await With((100, 40, 30), (arm, added) => arm.Project.Join(JointRecord.Planar, arm.Beam, "+z", added));
        Assert.Equal((MachineWords.CountedAsFixed, "depends"), (Only(cover.Machine).Kind, Only(cover.Machine).Word));
        Assert.Contains(cover.Added, Only(cover.Machine).Ids);
        Assert.Contains(cover.Machine.Parts, part => part.BodyId == cover.Added && part.Value is not null && part.Moves);

        var loose = await With((100, 40, 30), async (arm, added) =>
            await arm.Project.Do(new SetJointStateCommand { JointId = await arm.Project.Join(JointRecord.Fixed, arm.Beam, "+z", added), State = JointRecord.Loose }));
        Assert.Contains(loose.Machine.Findings, found => found.Kind == MachineWords.Loose && found.Best == Verdict.NotVerified && found.Ids.Contains(loose.Added));

        var load = await With((100, 40, 30));
        Assert.Equal((MachineWords.CanTouch, "not-verified"), (Only(load.Machine).Kind, Only(load.Machine).Word));
        Assert.Equal([load.Added, load.Arm.Beam, load.Arm.Load], Only(load.Machine).Ids);

        MotionCase.Judge("MOT-44.json", [], new Dictionary<string, string>
        {
            ["cover on a planar joint: word"] = Word(cover.Machine),
            ["loose joint on the moving arm: word"] = Word(loose.Machine),
            ["load on the arm with no joint: word"] = Word(load.Machine),
        });

        var far = await With((2000, 0, 0));
        var listed = Only(far.Machine);
        Assert.Equal((MachineWords.StandsStill, "good", "good"), (listed.Kind, listed.Word, Word(far.Machine)));
        Assert.Equal([far.Added], listed.Ids);
        Assert.DoesNotContain(far.Machine.Parts, part => part.BodyId == far.Added);
    }

    // By hand: the axis goes through (20, 40, 20) mm. The far corner of the load is at (230, 60, 30) mm, so the ball has a radius of 211.19 mm.
    [Theory]
    [InlineData(231, MachineWords.CanTouch)]
    [InlineData(232, MachineWords.StandsStill)]
    public async Task A_Free_Body_Stands_Still_Only_Past_The_Reach_Of_The_Machine(double x, string kind)
    {
        var arm = await Build();
        await arm.Project.Box((x, 30, 10), (20, 20, 20));
        Assert.Equal(kind, Only(await arm.Project.Hold(arm.Ground)).Kind);
    }

    // The second way: the calculation moves the joints between their stops, and a small free body is put where a corner of the last body comes. The reader must never say that
    // this body stands still.
    // By hand: the first slider begins at x = 40 mm and the second at x = 60 mm. Each one goes 60 mm, and the far corner is at 24.49 mm from the second joint.
    // So the ball has a radius of 60 + 20 + 60 + 24.49 = 164.49 mm.
    [Theory]
    [InlineData(204, MachineWords.CanTouch)]
    [InlineData(205, MachineWords.StandsStill)]
    public async Task The_Reach_Holds_The_Travel_Of_Each_Slider(double x, string kind)
    {
        var project = new Project();
        var ground = await project.Box((0, 0, 0), (40, 40, 40));
        var first = await project.Box((40, 10, 10), (20, 20, 20));
        var second = await project.Box((60, 10, 10), (20, 20, 20));
        foreach (var (parent, child) in new[] { (ground, first), (first, second) })
        {
            var slider = await project.Join(JointRecord.Slider, parent, "+x", child);
            await project.Do(new SetJointLimitsCommand { JointId = slider, LowerDistance = 0, UpperDistance = 60 });
        }

        await project.Box((x, 10, 10), (20, 20, 20));
        Assert.Equal(kind, Only(await project.Hold(ground)).Kind);
    }

    [Fact]
    public async Task No_Place_That_A_Part_Reaches_Counts_As_Far_Away()
    {
        var (project, ground, last, _, slider, _) = await BuildChain();
        await project.Do(new SetJointLimitsCommand { JointId = slider, LowerDistance = -20, UpperDistance = 60 });
        var (start, random) = (await project.Read(await project.Motion([ground])), new Random(1629));
        var linked = start.Linked(part => part.Value)!;
        var end = start.Parts.ToList().FindIndex(part => part.BodyId == last);
        for (var sample = 0; sample < 12; sample++)
        {
            var bodies = linked.Bodies([.. start.Joints.Select(joint => new JointMotion(joint.Link.Kind switch
            {
                JointKind.Pivot => (random.NextDouble() - 0.5) * 360 * Degree,
                JointKind.Slider => sample % 2 == 0 ? joint.High : joint.Low,
                _ => 0,
            }, 0, 0))]);
            var corner = bodies[end].Position + bodies[end].Turn * new Vector3D(sample % 3 == 0 ? 0.205 : 0.235, sample % 4 == 0 ? 0.080 : 0.110, 0.130);
            var free = await project.Box((corner.X * 1000 - 1, corner.Y * 1000 - 1, corner.Z * 1000 - 1), (2, 2, 2), null);
            var found = Assert.Single((await project.Hold(ground)).Findings, found => found.Ids[0] == free);
            Assert.Equal(MachineWords.CanTouch, found.Kind);
            Assert.Contains(last, found.Ids);
        }
    }

    [Fact]
    public async Task What_Is_Not_Known_Keeps_Its_Name()
    {
        // A body that has no mass, on the arm that moves.
        var arm = await Build();
        var bare = await arm.Project.Box((210, 40, 30), (20, 20, 20), null);
        await arm.Project.Join(JointRecord.Fixed, arm.Load, "+z", bare);
        var machine = await arm.Project.Hold(arm.Ground);
        Assert.Equal((MachineWords.NoMass, "not-verified"), (Only(machine).Kind, Only(machine).Word));
        Assert.Equal([bare], Only(machine).Ids);
        Assert.NotEmpty(machine.Findings[0].Reasons);
        Assert.Null(machine.Parts[^1].Value);
        Assert.Null(machine.Linked(part => part.Value));

        // A supposed mass gives a number and lowers the word.
        await arm.Project.Do(new SetBodyMassCommand { BodyId = bare, Mass = "10", MassLow = "10", MassHigh = "10", State = "supposed", Source = "S" });
        machine = await arm.Project.Hold(arm.Ground);
        Assert.Equal((MachineWords.MassNotSure, "depends"), (Only(machine).Kind, Only(machine).Word));
        Assert.Contains(InertiaWords.OnlySupposed, machine.Findings[0].Reasons);
        Assert.NotNull(machine.Linked(part => part.Value));

        // A mass that has only its two sides gives no typical value.
        await arm.Project.Do(new SetBodyMassCommand { BodyId = bare, MassLow = "9", MassHigh = "11", State = "measured", Source = "S" });
        machine = await arm.Project.Hold(arm.Ground);
        Assert.Equal((MachineWords.MassNotSure, "depends"), (Only(machine).Kind, Only(machine).Word));
        Assert.Equal([MachineReading.NoTypicalMass], machine.Findings[0].Reasons);
        Assert.Null(machine.Linked(part => part.Value));
        Assert.NotNull(machine.Linked(part => part.High));

        // A body that is only there for the picture has no mass, and the reader says so.
        await arm.Project.Do(new SetBodyRoleCommand { BodyId = bare, Role = BodyRecord.Context });
        machine = await arm.Project.Hold(arm.Ground);
        Assert.Equal((MachineWords.NotCounted, "depends", 0.0), (Only(machine).Kind, Only(machine).Word, machine.Parts[^1].Value!.Value.Mass));
    }

    [Fact]
    public async Task A_Joint_That_The_Tree_Does_Not_Take_Keeps_Its_Name()
    {
        // The end of the arm comes back to the ground, with a second joint.
        var arm = await Build();
        var post = await arm.Project.Box((220, 60, 0), (20, 20, 40));
        await arm.Project.Join(JointRecord.Fixed, arm.Ground, "+x", post);
        Assert.Empty((await arm.Project.Hold(arm.Ground)).Findings);
        var ring = await arm.Project.Join(JointRecord.Planar, arm.Load, "+y", post);
        var machine = await arm.Project.Hold(arm.Ground);
        Assert.Contains(machine.Findings, found => found.Kind == MachineWords.Loop && found.Best == Verdict.NotVerified && found.Ids[0] == ring);

        // Two joints between two bodies that stand still change nothing, and a waiting joint between them is only listed.
        var still = new Project();
        var (a, b, c) = (await still.Box((0, 0, 0), (40, 40, 40)), await still.Box((40, 0, 0), (40, 40, 40)), await still.Box((0, 0, 40), (40, 40, 40)));
        await still.Join(JointRecord.Fixed, a, "+x", b);
        await still.Join(JointRecord.Fixed, a, "+z", c);
        var closing = await still.Join(JointRecord.Planar, b, "+z", c);
        Assert.Empty((await still.Hold(a)).Findings);
        await still.Do(new SetJointStateCommand { JointId = closing, State = JointRecord.Waiting });
        Assert.Equal((MachineWords.Waiting, "good"), (Only(await still.Hold(a)).Kind, Only(await still.Hold(a)).Word));

        // Two held bodies of one pivot also close a loop.
        arm = await Build();
        Assert.Equal((MachineWords.Loop, "not-verified"), (Only(await arm.Project.Hold(arm.Ground, arm.Beam)).Kind, Word(await arm.Project.Hold(arm.Ground, arm.Beam))));
    }

    [Fact]
    public async Task A_Motion_With_Something_Missing_Is_Not_Verified()
    {
        var arm = await Build();
        var motion = await arm.Project.Motion([arm.Ground], $"[{{'do':'stop','axis':'joint:{arm.Pivot}'}}]");
        Assert.Empty((await arm.Project.Read(motion)).Findings);
        await arm.Project.Do(new SetJointStateCommand { JointId = arm.Pivot, State = JointRecord.Loose });
        var machine = await arm.Project.Read(motion);
        Assert.Equal([(MachineWords.Loose, Verdict.NotVerified), (MachineWords.NotInTheMachine, Verdict.NotVerified), (MachineWords.StandsStill, Verdict.Good), (MachineWords.StandsStill, Verdict.Good)],
            machine.Findings.Select(found => (found.Kind, found.Best)));

        await arm.Project.Do(new RemoveJointCommand { JointId = arm.Pivot });
        machine = await arm.Project.Read(motion);
        Assert.Contains(machine.Findings, found => found.Kind == MachineWords.Gone && found.Best == Verdict.NotVerified && found.Ids.SequenceEqual([arm.Pivot]));
        await arm.Project.Do(new RemoveBodyCommand { BodyId = arm.Ground });
        machine = await arm.Project.Read(motion);
        Assert.Equal([MachineWords.Gone, MachineWords.NothingHeld], machine.Findings.Select(found => found.Kind));
        Assert.Equal(("not-verified", null), (Word(machine), machine.Linked(part => part.Value)));

        // An arm that nobody holds is not a body that stands still.
        arm = await Build();
        var other = await arm.Project.Box((2000, 0, 0), (20, 20, 20));
        Assert.Equal((MachineWords.NotHeld, "not-verified"), (Only(await arm.Project.Hold(other)).Kind, Only(await arm.Project.Hold(other)).Word));
    }

    // The angle of a stop goes past the half turn: from 170 degrees up to 200 degrees, and not to -160.
    [Theory]
    [InlineData(170, 200, 185, 170, 185, 200)]
    [InlineData(-170, 100, 0, -170, 0, 100)]
    [InlineData(-200, 100, -190, -200, -190, 100)]
    [InlineData(0, 360, 0, 0, 0, 360)]
    [InlineData(0, 360, 10, 0, 10, 360)]
    [InlineData(-30, 45, 0, -30, 0, 45)]
    [InlineData(-30, 45, 45, -30, 45, 45)]
    [InlineData(-30, 45, -30, -30, -30, 45)]
    public async Task The_Stops_Of_A_Pivot_Are_In_One_Turn(double lower, double upper, double value, double low, double now, double high)
    {
        var arm = await Build();
        await arm.Project.Turn(arm.Pivot, value * Degree);
        await arm.Project.Do(new SetJointLimitsCommand
        {
            JointId = arm.Pivot,
            LowerCos = Math.Cos(lower * Degree), LowerSin = Math.Sin(lower * Degree), UpperCos = Math.Cos(upper * Degree), UpperSin = Math.Sin(upper * Degree),
        });
        var machine = await arm.Project.Hold(arm.Ground);
        Assert.Empty(machine.Findings);
        Assert.Equal([low * Degree, now * Degree, high * Degree], [machine.Joints[1].Low, machine.Joints[1].Now, machine.Joints[1].High], (a, b) => Math.Abs(a - b) < 1e-12);
        Assert.InRange(machine.Joints[1].Now, machine.Joints[1].Low, machine.Joints[1].High);
    }

    private static string Value(string key, string value, string unit, string? condition = null, string state = "sheet") => MotorRecordTests.Value(key, value, unit, condition, state);

    // A spring is wound by its full turns, and the record of the stops keeps none: 190 and -170 degrees are one stop.
    [Theory]
    [InlineData(-170, -90, "180", true)]
    [InlineData(-170, -90, "-150", false)]
    [InlineData(-30, 45, "-20", false)]
    // The person can mean two turns of winding, or stops of 690 and 765 degrees. The record is the same.
    [InlineData(-30, 45, "-725.5", true)]
    [InlineData(350, 370, "360", true)]
    [InlineData(0, 360, "10", false)]
    [InlineData(0, 360, "0", true)]
    public async Task A_Spring_That_Can_Be_One_Turn_Away_Is_Named(double lower, double upper, string free, bool named)
    {
        var arm = await Build();
        await arm.Project.Turn(arm.Pivot, (lower + upper) / 2 * Degree);
        await arm.Project.Do(new SetJointLimitsCommand
        {
            JointId = arm.Pivot,
            LowerCos = Math.Cos(lower * Degree), LowerSin = Math.Sin(lower * Degree), UpperCos = Math.Cos(upper * Degree), UpperSin = Math.Sin(upper * Degree),
        });
        var spring = await arm.Project.Do(new AddSpringCommand { SheetId = await arm.Project.Sheet("spring", Value("turnStiffness", "0.5", "N.m/rad"), Value("turnDamping", "0", "N.m.s/rad"), Value("largestTorque", "2", "N.m")), JointId = arm.Pivot, FreePlace = free }, "springId");
        var found = (await arm.Project.Hold(arm.Ground)).Findings;
        Assert.Equal(named ? [(MachineWords.TurnNotKnown, Verdict.NotVerified, spring)] : [], found.Select(item => (item.Kind, item.Best, item.Ids[0])));

        // With no stops, a free place near the pivot is only the most simple answer.
        await arm.Project.Do(new SetJointLimitsCommand { JointId = arm.Pivot, None = true });
        Assert.Contains((await arm.Project.Hold(arm.Ground)).Findings, item => item.Kind == MachineWords.TurnNotKnown && item.Best != Verdict.Good);
    }

    // The judge is a search in whole degrees over whole turns. It knows what the person typed. The reader knows only the cosines and the sines.
    [Fact]
    public void The_Turn_Of_A_Pivot_Agrees_With_A_Search_Over_Whole_Turns()
    {
        var random = new Random(1629);
        static JointValue At(int degrees) => new(Math.Cos(degrees * Degree), Math.Sin(degrees * Degree), 0);
        int[] turns = [0, -360, 360, -720, 720, -1080, 1080, -1440, 1440, -1800, 1800];
        var connector = new JointConnector(null, null, null!);
        var (good, named) = (0, 0);
        for (var turn = 0; turn < 20000; turn++)
        {
            // Many places are multiples of 90 degrees, where two turns are equally near.
            int Any(int from, int to) => random.Next(3) == 0 ? (int)Math.Round(random.Next(from, to + 1) / 90.0) * 90 : random.Next(from, to + 1);
            var stops = random.Next(4) > 0;
            var (lower, room, free) = (Any(-720, 720), Math.Clamp(Any(1, 360), 1, 360), Any(-900, 900));
            var value = stops ? Math.Clamp(lower + Any(0, 360), lower, lower + room) : Any(-720, 720);
            var record = new JointRecord(Guid.Empty, JointRecord.Pivot, Guid.Empty, connector, Guid.Empty, connector, At(value), stops ? new(At(lower), At(lower + room)) : null);
            var read = MachineTree.Values(record);
            var word = MachineTree.OfTurn(free * Degree, read.Now, read.Low, read.High);

            // The rounding of a full turn can make a room of 0 of it. The project cannot know better, and the reader must say so.
            if (stops && room == 360 && read.High - read.Low < 1)
            {
                Assert.True(word == Verdict.NotVerified || !JointTree.InLimits(record.Kind, record.Value, record.Limits), $"{lower} {room} {value} {free}");
                continue;
            }

            // The turn with 0 between the stops, and the one that starts at 0 when there are two. Else the low stop is above -180 and at most 180.
            var lows = turns.Select(more => lower + more).ToList();
            var holds = lows.Where(low => low <= 0 && low + room >= 0).ToList();
            var low = holds.Count > 0 ? holds.Max() : lows.Single(low => low is > -180 and <= 180);
            List<int> places = [.. turns.Select(more => value + more).Where(place => stops ? place >= low && place <= low + room : place is > -180 and <= 180)];
            int Apart(int place) => stops ? Math.Max(0, Math.Max(low - place, place - low - room)) : Math.Abs(place - places[0]);
            var isNamed = places.Count > 1 || turns.Any(more => more != 0 && Apart(free + more) <= Apart(free));
            var text = $"typed {lower}..{lower + room} stops {stops} value {value} free {free}: {read.Low / Degree} {read.Now / Degree} {read.High / Degree} {word}";
            Assert.True(places.Any(place => Math.Abs(read.Now / Degree - place) < 1e-6), text);
            Assert.True(!stops || (Math.Abs(read.Low / Degree - low) < 1e-6 && Math.Abs(read.High / Degree - low - room) < 1e-6), text);
            Assert.True(word == (isNamed ? Verdict.NotVerified : stops ? null : Verdict.Depends), text);
            (good, named) = (good + (word is null ? 1 : 0), named + (isNamed ? 1 : 0));
        }

        Assert.True(good > 1000 && named > 1000, $"{good} {named}");
    }

    // A limit of the motor or a friction that is left out can give a false "good": each one is in the numbers or has its name.
    [Fact]
    public async Task Each_Value_Of_A_Motor_Is_Read_Or_Named()
    {
        var arm = await Build();
        string[] row =
        [
            Value("stallTorque", "1.4", "N.m", "7.4 V"), Value("stallAmps", "3.3", "A", "7.4 V"), Value("freeSpeed", "600", "deg/s", "7.4 V"), Value("freeAmps", "0.2", "A", "7.4 V"),
            Value("ratedTorque", "0.45", "N.m", "7.4 V"), Value("rotorInertia", "0.02", "kg.m2"), Value("gearRatio", "345", "1"), Value("gearLimit", "10", "N.mm"), Value("play", "0.5", "deg"),
            Value("protectionPart", "0.1", "1"), Value("protectionTime", "2", "s"), Value("slideFriction", "0.05", "N.m"),
        ];
        var motor = await arm.Project.Do(new AddMotorCommand { SheetId = await arm.Project.Sheet("component", row), JointId = arm.Pivot }, "motorId");
        async Task<Machine> With(params string[] more)
        {
            await arm.Project.Do(new SetMotorCommand { MotorId = motor, SheetId = await arm.Project.Sheet("component", [.. row, .. more]), JointId = arm.Pivot });
            return await arm.Project.Hold(arm.Ground);
        }

        var full = await With(Value("holdFriction", "0.4", "N.m"));
        Assert.Empty(full.Findings);
        var point = full.Motors[0].Points[0];
        Assert.Equal(["gearLimit", "play", "protectionPart", "protectionTime"], point.Limits.Keys.Order(StringComparer.Ordinal));
        Assert.Equal((0.01, 0.1, 2.0), (point.Limits["gearLimit"].Value, point.Limits["protectionPart"].Value, point.Limits["protectionTime"].Value));
        Assert.Equal(0.5 * Degree, point.Limits["play"].Value!.Value, 1e-15);

        // The friction at another voltage is not the friction of this row.
        var other = await With(Value("holdFriction", "0.001", "N.m", "12 V"), Value("holdFriction", "0.4", "N.m", "7.4 V"));
        Assert.Equal((0.4, MachineWords.ValuesMissing, "not-verified"), (other.Motors[0].Points[0].HoldFriction!.Value, Only(other).Kind, Only(other).Word));
        Assert.Contains(MachineDrives.OtherCondition, other.Findings[0].Reasons);
        other = await With(Value("holdFriction", "0.001", "N.m", "12 V"));
        Assert.Null(other.Motors[0].Points[0].HoldFriction);
        Assert.Equal([MachineDrives.NoFriction, MachineDrives.OtherCondition], other.Findings[0].Reasons);

        // The limit at one voltage only, and the limit that somebody wrote as unknown.
        string[] twelve = [Value("holdFriction", "0.4", "N.m"), Value("stallTorque", "2", "N.m", "12 V"), Value("stallAmps", "4", "A", "12 V"), Value("freeSpeed", "900", "deg/s", "12 V"),
            Value("freeAmps", "0.3", "A", "12 V"), Value("ratedTorque", "0.6", "N.m", "12 V")];
        Assert.Empty((await With(twelve)).Findings);
        other = await With([.. twelve, Value("protectionAmps", "2", "A", "12 V")]);
        Assert.Equal((2, "not-verified", MachineDrives.OtherCondition), (other.Motors[0].Points.Count, Only(other).Word, Assert.Single(other.Findings[0].Reasons)));
        other = await With(Value("holdFriction", "0.4", "N.m"), """{"key":"protectionKept","unit":"1","state":"unknown","source":"Written for the test."}""");
        Assert.Equal(("depends", MachineDrives.UnknownValue), (Only(other).Word, Assert.Single(other.Findings[0].Reasons)));

        other = await With(Value("holdFriction", "0.4", "N.m"), Value("protectionAmps", "2", "A"), """{"key":"protectionAmps","unit":"A","condition":"7.4 V","state":"unknown","source":"Written for the test."}""");
        Assert.Equal(("depends", MachineDrives.UnknownValue), (Only(other).Word, Assert.Single(other.Findings[0].Reasons)));

        // A part of a second line of the motor, and a second stall torque with no voltage.
        foreach (var more in new[] { Value("stallTorque", "2", "N.m", "12 V"), Value("freeSpeed", "900", "deg/s", "12 V"), Value("stallTorque", "0.1", "N.m"), Value("ratedTorque", "0.1", "N.m") })
        {
            other = await With(Value("holdFriction", "0.4", "N.m"), more);
            Assert.Equal(("not-verified", MachineDrives.OtherCondition), (Only(other).Word, Assert.Single(other.Findings[0].Reasons)));
        }

        // Each key of a sheet that a motor can have, with a value: nothing is left to say.
        var keys = DataKeys.Of(DataSheetRecord.Component).ToList();
        string[] atVoltage = ["stallTorque", "stallAmps", "freeSpeed", "freeAmps", "ratedTorque"];
        await arm.Project.Do(new SetMotorCommand
        {
            MotorId = motor, JointId = arm.Pivot,
            SheetId = await arm.Project.Sheet("component", [.. keys.Select(key => Value(key, "0.5", DataKeys.Of(DataSheetRecord.Component, key)!.Unit!, atVoltage.Contains(key) ? "7.4 V" : null))]),
        });
        Assert.Empty((await arm.Project.Hold(arm.Ground)).Findings);

        // A value with no side is said.
        other = await With(MotorRecordTests.Value("holdFriction", "0.4", "N.m", sides: false));
        Assert.Equal(("depends", MechanicsWords.NoSides), (Only(other).Word, Assert.Single(other.Findings[0].Reasons)));
    }

    [Fact]
    public async Task The_Drives_Come_In_The_Units_Of_The_Calculation()
    {
        var arm = await Build();
        var project = arm.Project;
        var wheel = await project.Box((0, 0, 100), (20, 20, 20));
        var driven = await project.Join(JointRecord.Pivot, arm.Ground, "+x", wheel);
        var car = await project.Box((0, 0, 200), (20, 20, 20));
        var slider = await project.Join(JointRecord.Slider, arm.Ground, "-x", car);
        Task<Guid> Sheet(string family, params string[] values) => project.Sheet(family, values);
        string[] numbers = [Value("freeAmps", "240", "mA", "7.4 V"), Value("freeSpeed", "600", "deg/s", "7.4 V"), Value("ratedTorque", "0.45", "N.m", "7.4 V"),
            Value("stallAmps", "3.3", "A", "7.4 V"), Value("stallTorque", "1410", "N.mm", "7.4 V")];
        var bare = await Sheet("component", numbers);
        var motor = await project.Do(new AddMotorCommand { SheetId = bare, JointId = arm.Pivot }, "motorId");
        var spring = await project.Do(new AddSpringCommand { SheetId = await Sheet("spring", Value("turnStiffness", "0.5", "N.m/rad")), JointId = arm.Pivot, FreePlace = "-725.5" }, "springId");
        var gear = await Sheet("transmission", Value("eta", "0.9", "1"), Value("etaBack", "0.4", "1"), Value("turnPlay", "0.5", "deg"), Value("play", "0.2", "mm"));
        var wheels = await project.Do(new AddTransmissionCommand { SheetId = gear, DriverJointId = arm.Pivot, DrivenJointId = driven, RatioTop = "-20", RatioBottom = "60" }, "transmissionId");
        var screw = await project.Do(new AddTransmissionCommand { SheetId = gear, DriverJointId = driven, DrivenJointId = slider, Lead = "8" }, "transmissionId");

        var machine = await project.Hold(arm.Ground);
        var pivot = machine.Joints.ToList().FindIndex(joint => joint.JointId == arm.Pivot);
        var read = Assert.Single(machine.Motors);
        var point = Assert.Single(read.Points);
        Assert.Equal((motor, pivot, 7.4, 1.41, 3.3, 0.24, 0.45), (read.Id, read.Joint, point.Volts, point.StallTorque.Value, point.StallAmps!.Value, point.FreeAmps!.Value, point.RatedTorque!.Value));
        Assert.Equal(600 * Degree, point.FreeSpeed.Value!.Value, 1e-12);
        Assert.Equal(-725.5 * Degree, Assert.Single(machine.Springs).FreePlace, 1e-12);
        Assert.Equal((0.5, null), (machine.Springs[0].Stiffness!.Value, machine.Springs[0].Damping));
        Assert.Equal([wheels, screw], machine.Transmissions.Select(item => item.Id));
        Assert.Equal((-1.0 / 3, 0.9, 0.4), (machine.Transmissions[0].Ratio, machine.Transmissions[0].Forward!.Value, machine.Transmissions[0].Back!.Value));
        Assert.Equal(0.5 * Degree, machine.Transmissions[0].Play!.Value!.Value, 1e-15);
        Assert.Equal(0.008 / (2 * Math.PI), machine.Transmissions[1].Ratio, 1e-15);
        Assert.Equal(0.0002, machine.Transmissions[1].Play!.Value!.Value, 1e-15);

        // What the sheets do not give is null and has its name: never a friction of 0.
        Assert.Equal((null, null, null, null), (point.RotorInertia, point.GearRatio, point.HoldFriction, point.SlideFriction));
        var found = machine.Findings.Where(item => item.Kind == MachineWords.ValuesMissing).ToDictionary(item => item.Ids[0]);
        Assert.Superset(new HashSet<string> { MachineDrives.NoRotorInertia, MachineDrives.NoGearRatio, MachineDrives.NoFriction, MachineDrives.NoGearLimit }, found[motor].Reasons.ToHashSet());
        Assert.Equal([MachineDrives.NoDamping, MachineDrives.NoLargest], found[spring].Reasons);
        Assert.Equal((Verdict.Depends, Verdict.Depends), (found[motor].Best, found[spring].Best));

        // A value that nobody confirmed is not a value of the sheet, and a loose joint takes its drive out of the machine.
        await project.Do(new SetMotorCommand { MotorId = motor, SheetId = await Sheet("component", [.. numbers, Value("rotorInertia", "0.024", "kg.m2", null, "unconfirmed")]), JointId = arm.Pivot });
        machine = await project.Hold(arm.Ground);
        Assert.Contains(machine.Findings, item => item.Ids[0] == motor && item.Best == Verdict.NotVerified && item.Reasons.Contains(MechanicsWords.Unconfirmed));
        await project.Do(new SetJointStateCommand { JointId = driven, State = JointRecord.Loose });
        machine = await project.Hold(arm.Ground);
        Assert.Empty(machine.Transmissions);
        Assert.Equal([wheels, screw], machine.Findings.Where(item => item.Kind == MachineWords.NotInTheMachine).Select(item => item.Ids[0]));
    }

    // The proof of the row: a trunk with 9 more parts on fixed joints, and six legs of three links. That is 28 bodies and 18 pivots. The numbers are those of the pages.
    [Fact]
    public async Task A_Robot_With_Six_Legs_Gives_Its_Tree_And_What_Is_Held()
    {
        var project = new Project();
        var trunk = await project.Box((-100, -60, 50), (200, 120, 60), "450");
        async Task Fixed(string face, (double, double, double) low, (int, int, int) size, string mass) => await project.Join(JointRecord.Fixed, trunk, face, await project.Box(low, size, mass));
        await Fixed("+z", (-60, -40, 110), (60, 80, 20), "100");
        await Fixed("+z", (10, -40, 110), (60, 80, 10), "30");
        await Fixed("+z", (-100, -60, 140), (200, 120, 2), "20");
        var pivots = new List<Guid>();
        foreach (var x in new[] { -100, 0, 100 })
        foreach (var side in new[] { -1, 1 })
        {
            // The servo of the hip, then the links of 20, 50 and 80 mm. The hip turns about z, and the two others about the axis along the trunk.
            var servo = await project.Box((x - 10, side * 60 - 10, 60), (20, 20, 20), "50");
            await project.Join(JointRecord.Fixed, trunk, side > 0 ? "+y" : "-y", servo);
            var links = new[] { servo, await project.Box((x - 5, side * 70 - 10, 80), (10, 20, 10), "20"), await project.Box((x + 5, side * 95 - 25, 80), (10, 50, 10), "30"), await project.Box((x + 15, side * 120 - 5, 0), (10, 10, 80), "50") };
            for (var link = 1; link < links.Length; link++)
                pivots.Add(await project.Join(JointRecord.Pivot, links[link - 1], link == 1 ? "+z" : "+x", links[link]));
        }

        var machine = await project.Hold(trunk);
        Assert.Empty(machine.Findings);
        Assert.Equal(("good", 29, 28, 18), (Word(machine), machine.Parts.Count, machine.Joints.Count, machine.Parts.Count(part => part.Moves)));
        Assert.Equal([trunk], machine.Held);
        Assert.Equal(pivots.Order(), machine.Joints.Where(joint => joint.Link.Kind == JointKind.Pivot).Select(joint => joint.JointId!.Value).Order());
        Assert.Equal(9, machine.Joints.Count(joint => joint.JointId is not null && joint.Link.Kind == JointKind.Fixed));
        Assert.Equal(1.5, machine.Parts.Sum(part => part.Value!.Value.Mass), 1e-12);

        // The hold of the trunk carries the weight of each part: 1.5 x 9.81 N.
        var forces = machine.Linked(part => part.Value)!.Forces([.. machine.Joints.Select(joint => new JointMotion(joint.Now, 0, 0))], []);
        Assert.Equal(14.715, forces[0].Reaction.Force.Length(), 1e-9);
    }
}
