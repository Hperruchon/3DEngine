using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Contracts.Strength;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Hosting;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Tests.Fits;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;
using Design.Tests.Wiring;

namespace Design.Tests.Queries;

// ADR-0401 (P0.501, TASK-0807): one rule for a body with a fault. A step keeps the fault, a check never says "pass" about such a body,
// and an export of triangles refuses it. Findings E277 to E280 of the codebase review of 2026-12-25.
public sealed class BodyWithAFaultTests : IDisposable
{
    private readonly PlantedObjects _objects = new();

    public void Dispose() => _objects.Dispose();

    // A block of 10 x 10 x 10 made from a sketch, and the corner that breaks it.
    private sealed record Part(Guid Sketch, Guid Corner, Guid Body);

    private async Task<Part> Sketched()
    {
        var sketch = await _objects.Made(new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var points = new List<Guid>();
        foreach (var (x, y) in new[] { (100.0, 0.0), (110.0, 0.0), (110.0, 10.0), (100.0, 10.0) })
            points.Add(await _objects.Made(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId"));
        for (var i = 0; i < 4; i++)
            await _objects.Made(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % 4] }, "lineId");
        return new Part(sketch, points[2], await _objects.Made(new ExtrudeCommand { SketchId = sketch, Distance = 10 }));
    }

    // The corner goes over the opposite side, so the outline crosses itself and the body keeps its last solid.
    private Task Break(Part part) => Corner(part, 95, 5);

    private Task Mend(Part part) => Corner(part, 112, 10);

    private async Task Corner(Part part, double x, double y)
        => Assert.Equal(CommandStatus.Applied, (await _objects.Session.Apply(new MoveSketchPointCommand { SketchId = part.Sketch, PointId = part.Corner, X = x, Y = y })).Status);

    private Task<BodyRecord> Body(Guid id) => _objects.Session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == id));

    // Item 1: each step that makes a body from bodies. The faulted body is the first or the second operand. A second step keeps
    // the fault. The repair of the sketch builds the last body again, and it has no fault.
    [NativeManifoldTheory]
    [InlineData("Translate")]
    [InlineData("Rotate")]
    [InlineData("Subtract", true)]
    [InlineData("Subtract", false)]
    [InlineData("Union", true)]
    [InlineData("Union", false)]
    [InlineData("Intersect", true)]
    [InlineData("Intersect", false)]
    public async Task A_Step_Keeps_The_Fault_Of_Its_Body_Until_The_Repair(string step, bool first = true)
    {
        var part = await Sketched();
        var other = step is "Translate" or "Rotate" ? default : await _objects.Block(105, 125, -5, 15, -5, 5);
        await Break(part);
        var (a, b) = first ? (part.Body, other) : (other, part.Body);

        var made = await _objects.Made(step switch
        {
            "Translate" => new TranslateCommand { BodyId = part.Body, Dx = 1, Dy = 0, Dz = 0 },
            "Rotate" => new RotateCommand { BodyId = part.Body, Qw = 1, Qx = 0, Qy = 0, Qz = 1 },
            "Subtract" => new SubtractCommand { MinuendBodyId = a, SubtrahendBodyId = b },
            "Union" => new UnionCommand { FirstBodyId = a, SecondBodyId = b },
            _ => new IntersectCommand { FirstBodyId = a, SecondBodyId = b },
        });

        var fault = (await Body(made)).Fault!;
        Assert.Equal(DiagnosticCodes.GeomOperandFaulted, fault.Code);
        Assert.Contains(part.Body.ToString(), fault.Message, StringComparison.Ordinal);
        var last = await _objects.Moved(made, 0, 0, 1);
        Assert.Equal(fault, (await Body(last)).Fault);
        await Mend(part);
        Assert.Null((await Body(last)).Fault);
    }

    // Item 1: an old project can hold a step on such a body, so no command refuses it for this fault. When the owned kernel does not build
    // the body, a command that needs its solid says so, as before.
    [NativeManifoldFact]
    public async Task A_Hole_In_A_Moved_Body_Asks_The_Owned_Kernel()
    {
        var part = await Sketched();
        await Break(part);
        var moved = await _objects.Moved(part.Body, 0, 0, 1);

        var result = await _objects.Session.Apply(new HoleCommand { BodyId = moved, FeatureId = part.Body, Element = "end", X = 105, Y = 5, Z = 11, Diameter = 2 });

        Assert.Equal(DiagnosticCodes.GeomFacesFailed, result.Error?.Code);
    }

    // Item 1, the first old project of the review: an instance loses the fault of its source when a step moves the source, and a person makes
    // the instance independent. Each step applies, and the new body still says that its triangles are old.
    [NativeManifoldFact]
    public async Task An_Instance_Of_A_Moved_Body_Becomes_Independent()
    {
        var part = await Sketched();
        var instance = await _objects.Made(new AddInstanceCommand { SourceId = part.Body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 50, Dz = 0 });
        await Break(part);
        await _objects.Moved(part.Body, 0, 0, 1);

        var own = await _objects.Made(new MakeIndependentCommand { BodyId = instance });

        Assert.Equal(DiagnosticCodes.GeomOperandFaulted, (await Body(own)).Fault?.Code);
    }

    // Item 1, the second old project of the review: the union of a part with an independent copy. ADR-0609, item 7: it builds again with no
    // fault. When the backend loses the triangles of an operand, the union has a fault, and the owned kernel still builds it. A joint, a function, a hole and a chamfer on the moved union apply. An edit that changes no outline gives
    // it no fault of its own, which would refuse the hole. The checks read its exact solid.
    [NativeManifoldFact]
    public async Task Each_Command_Takes_A_Moved_Body_That_The_Owned_Kernel_Builds()
    {
        var part = await Sketched();
        var box = await _objects.Block(105, 125, 0, 10, 0, 10);
        var inside = await _objects.Block(114, 116, 4, 6, 4, 6);
        var copy = await _objects.Made(new AddInstanceCommand { SourceId = box, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 0 });
        var union = await _objects.Joined(part.Body, await _objects.Made(new MakeIndependentCommand { BodyId = copy }), inside);
        await Mend(part);
        Assert.Null((await Body(union)).Fault);
        _objects.Lose(inside);
        await Break(part);
        await Mend(part);
        Assert.Equal(DiagnosticCodes.SketchRebuildFailed, (await Body(union)).Fault?.Code);
        var other = await _objects.Block(200, 210, 0, 10, 0, 10);

        var moved = await _objects.Moved(union, 0, 0, 1);
        var joint = await _objects.Made(new AddJointCommand
        {
            Kind = JointRecord.Slider, LowerDistance = 5, UpperDistance = 8, ParentBodyId = other, ParentFeatureId = await First(other), ParentElement = "-x", ChildBodyId = moved, ChildFeatureId = part.Body, ChildElement = "end", Distance = 5,
        }, "jointId");
        await CheckFitsTests.Fit(_objects, FitRecord.SlideWide, $"face:{part.Body}:end", await CheckFitsTests.Face(_objects, other, 'x', -1, 200));
        var face = (await _objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = moved })).Faces.Single(item => item.Reference.FeatureId == part.Body && item.Reference.Element == "end");
        await _objects.Made(new AddSketchPointCommand { SketchId = part.Sketch, X = 130, Y = 0 }, "pointId");
        var holed = await _objects.Made(new HoleCommand { BodyId = moved, FeatureId = part.Body, Element = "end", X = face.Point.X, Y = face.Point.Y, Z = face.Point.Z, Diameter = 2 });

        var cube = await First(box);
        var cut = await _objects.Made(new ChamferEdgesCommand { BodyId = holed, Edges = $"face:{cube}:+x,face:{cube}:+y", Size = 1 });
        var plate = await _objects.Block(300, 310, 0, 10, 0, 10);
        Assert.NotNull(await _objects.Asked<EnvelopeInfo>(new CheckEnvelopeQuery { BodyId = plate, FeatureId = await First(plate), Element = "+x", JointId = joint }));

        Assert.Equal(DiagnosticCodes.GeomOperandFaulted, (await Body(cut)).Fault?.Code);
        Assert.Equal(DiagnosticCodes.GeomBodyFaulted, (await _objects.Session.ReadGeometry(StlExport.Write)).Error?.Code);
    }

    // Item 2: each query whose name starts with "Check", with its answer about a Document that holds a body with a fault: the code of the
    // refusal, or the outcome. A new check has no line here, so this test fails until its author gives it one.
    // CheckElectric reads no body: it reads the data sheets and the connections.
    [NativeManifoldFact]
    public async Task No_Check_Passes_Over_A_Body_With_A_Fault()
    {
        var part = await Sketched();
        var (plate, screw) = await _objects.Screwed(25);
        await _objects.Tapped(-15, -5);
        var (parent, child) = (await _objects.Block(200, 210, 0, 10, 0, 10), await _objects.Block(220, 230, 0, 10, 0, 10));
        var joint = await _objects.Made(new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = parent, ParentFeatureId = await First(parent), ParentElement = "+x", ChildBodyId = child, ChildFeatureId = await First(child), ChildElement = "-x",
            Distance = 5, LowerDistance = 5, UpperDistance = 8,
        }, "jointId");
        var wall = await _objects.Limit(1);
        await CheckFitsTests.Fit(_objects, FitRecord.SlideWide, await CheckFitsTests.Face(_objects, part.Body, 'x', 1, 110), await CheckFitsTests.Face(_objects, parent, 'x', -1, 200));

        async Task<string> Asked<T>(Query query, Func<T, string> outcome) where T : class
        {
            var result = await _objects.Session.Query<T>(query);
            return result.Error?.Code ?? outcome(result.Result!);
        }

        const string Answer = "an answer";
        var question = await _objects.Made(new AddStrengthCheckCommand { CheckName = "Lid", Kind = "catch", BodyId = part.Body, OtherBodyId = plate }, "strengthCheckId");
        var motion = await _objects.Made(new AddMotionCommand
        {
            MotionName = "Slide", HeldBodyIds = parent.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1,
            Orders = $$"""[{"do":"moveTo","axis":"joint:{{joint}}","to":"8","unit":"mm","in":"3"}]""",
        }, "motionId");
        WiringProject wiring = new(_objects.Session);
        const string Shape = "\"shape\":[{\"form\":\"box\",\"x\":\"85\",\"y\":\"5\",\"z\":\"5\",\"sizeX\":\"10\",\"sizeY\":\"10\",\"sizeZ\":\"10\",\"state\":\"published\",\"source\":\"test\"}],";
        var plug = await wiring.Sheet(WiringProject.Text("card", "a plus, b minus, c none", connectors: "j a b c plugX=90 plugY=5 plugZ=5 plugOut=+x plugUp=+z plugLength=10 plugWidth=5 plugHeight=5", more: Shape));
        var card = await _objects.Made(new AddComponentCommand { ComponentName = "Card", SheetId = plug }, "componentId");
        await _objects.Session.Apply(new SetComponentBodyCommand { ComponentId = card, BodyId = await _objects.Block(80, 90, 0, 10, 0, 10) });
        var path = await _objects.Made(new SetWirePathCommand
        {
            ConnectionIds = $"{await wiring.Wire(card, "a", await wiring.Part("card", "a plus"), "a", await wiring.Sheet(WiringProject.Text("wire", values: "outerDiameter 1 mm")))}",
            Points = $"{part.Body}:0:0:0:false|{part.Body}:200:0:0:false",
        }, "wirePathId");
        var (still, arm) = (await _objects.Block(120, 125, 0, 5, -100, -95), await _objects.Block(130, 135, 0, 5, -100, -95));
        await _objects.Made(new AddJointCommand
        {
            Kind = JointRecord.Pivot, ParentBodyId = still, ParentMesh = "frame", ParentX1 = 120, ParentY1 = 0, ParentZ1 = 0, ParentX2 = 0, ParentY2 = 0, ParentZ2 = 1, ParentX3 = 121, ParentY3 = 0, ParentZ3 = 0, ChildBodyId = arm, AsPlaced = true,
            LowerCos = 1, LowerSin = 0, UpperCos = 0, UpperSin = 1,
        }, "jointId");
        var moving = await _objects.Made(new SetWirePathCommand
        {
            ConnectionIds = $"{await wiring.Wire(card, "b", await wiring.Part("card", "a plus"), "a", await wiring.Sheet(WiringProject.Text("wire", values: "outerDiameter 1 mm")))}",
            Points = $"{still}:115:0:0:false|{arm}:130:0:0:false",
        }, "wirePathId");
        var whole = await _objects.Made(new AddStrengthCheckCommand { CheckName = "Whole", Kind = StrengthCheckRecord.Whole, BodyId = part.Body }, "strengthCheckId");
        var checks = new Dictionary<string, (Func<Task<string>> Ask, string Expected)>
        {
            ["CheckAssemblyOrder"] = (() => Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery { BodyIds = $"{parent},{part.Body}" }, _ => Answer), DiagnosticCodes.GeomBodyFaulted),
            ["CheckBending"] = (() => Asked<BendingInfo>(new CheckBendingQuery { BodyId = part.Body, HeldFeatureId = part.Body, HeldElement = "end", X = 105, Y = 5, Z = 0, Dx = 1, Dy = 0, Dz = 0, ForceLow = 1, ForceHigh = 2 }, _ => Answer), DiagnosticCodes.GeomBodyFaulted),
            ["CheckBoxHeat"] = (() => Asked<BoxHeatInfo>(new CheckBoxHeatQuery { BodyIds = $"{part.Body}", Watts = 1 }, _ => Answer), DiagnosticCodes.GeomBodyFaulted),
            ["CheckCatch"] = (() => Asked<CatchCheckInfo>(new CheckCatchQuery { StrengthCheckId = question }, _ => Answer), DiagnosticCodes.GeomBodyFaulted),
            ["CheckEnvelope"] = (async () => { var face = await First(plate); return await Asked<EnvelopeInfo>(new CheckEnvelopeQuery { BodyId = plate, FeatureId = face, Element = "+x" }, _ => Answer); }, DiagnosticCodes.GeomBodyFaulted),
            ["CheckFits"] = (() => Asked<FitsCheckInfo>(new CheckFitsQuery(), info => info.Lines[0].Reason ?? Answer), FitReason.BodyFault),
            ["CheckInterference"] = (() => Asked<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = $"{parent},{part.Body}" }, _ => Answer), DiagnosticCodes.GeomBodyFaulted),
            ["CheckMaking"] = (() => Asked<MakingCheckInfo>(new CheckMakingQuery(), info => info.Lines[0].Verdict + info.Lines[0].DrawnReason), "not-verified" + FitReason.BodyFault),
            ["CheckMotion"] = (() => Asked<CalculationAnswer>(new CheckMotionQuery { MotionId = motion }, answer => answer.Lines.Where(line => line.Name == "contact").Select(line => $"{line.Verdict}: {line.Reason}").Single()), $"NotVerified: The body '{part.Body}'"),
            ["CheckPlugAccess"] = (() => Asked<PlugAccessInfo>(new CheckPlugAccessQuery { ComponentId = card, ConnectorId = "j" }, info => info.Way.Reason), "body-unread"),
            ["CheckPoses"] = (() => Asked<PosesInfo>(new CheckPosesQuery { Poses = $"{joint}:6", BodyIds = $"{child},{part.Body}" }, _ => Answer), DiagnosticCodes.GeomBodyFaulted),
            ["CheckScrews"] = (() => Asked<ScrewChecksInfo>(new CheckScrewsQuery(), info => info.Screws[0].Outcome + info.Screws[0].Fault), CheckScrewsQueryHandler.Undecided),
            ["CheckStance"] = (() => Asked<CalculationAnswer>(new CheckStanceQuery { BodyId = part.Body }, answer => answer.Lines.Select(line => line.Name).FirstOrDefault(name => name.StartsWith(MachineWords.ShapeFault, StringComparison.Ordinal)) ?? Answer), $"{MachineWords.ShapeFault}: {part.Body}"),
            ["CheckStrength"] = (() => Asked<CalculationAnswer>(new CheckStrengthQuery { StrengthCheckId = whole }, _ => Answer), DiagnosticCodes.GeomBodyFaulted),
            ["CheckToolAccess"] = (() => Asked<ToolAccessInfo>(new CheckToolAccessQuery { ScrewId = screw, Diameter = 4, Length = 25 }, info => info.Outcome + info.Fault), CheckScrewsQueryHandler.Undecided),
            ["CheckTravel"] = (() => Asked<TravelInfo>(new CheckTravelQuery { JointId = joint }, _ => Answer), DiagnosticCodes.GeomBodyFaulted),
            ["CheckWallsAndGaps"] = (() => Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{part.Body}", WallRequirementId = wall }, info => info.Limits[0].Outcome), DiagnosticCodes.GeomBodyFaulted),
            ["CheckWireMotion"] = (() => Asked<WireMotionInfo>(new CheckWireMotionQuery { WirePathId = moving }, info => string.Concat(info.Sections[0].Findings.Where(finding => finding.BodyIds.Contains(part.Body)).Select(finding => finding.Verdict + finding.Reason))), "not-verifiedbody-unread"),
            ["CheckWirePath"] = (() => Asked<WirePathCheckInfo>(new CheckWirePathQuery { WirePathId = path }, info => string.Concat(info.Findings.Where(finding => finding.BodyIds.Contains(part.Body)).Select(finding => finding.Verdict + finding.Reason))), "not-verifiedbody-unread"),
        };
        Assert.Equal(HandlerCatalog.QueryHandlers().Select(handler => handler.QueryName).Where(name => name.StartsWith("Check", StringComparison.Ordinal) && name != "CheckElectric").Order(), checks.Keys.Order());

        foreach (var (name, (ask, expected)) in checks)
            Assert.False((await ask()).StartsWith(expected, StringComparison.Ordinal), $"{name} says \"{expected}\" before the fault, so the test proves nothing.");
        await Break(part);
        foreach (var (name, (ask, expected)) in checks)
            Assert.StartsWith(expected, $"{await ask()}", StringComparison.Ordinal);
        Assert.Contains(part.Body.ToString(), await checks["CheckScrews"].Ask(), StringComparison.Ordinal);
        Assert.Contains(part.Body.ToString(), await checks["CheckToolAccess"].Ask(), StringComparison.Ordinal);

        // A step on this body changes nothing: the owned kernel does not build the new body, and the two checks name it.
        var moved = await _objects.Moved(part.Body, 0, 0, 1);
        Assert.StartsWith(CheckScrewsQueryHandler.Undecided, await checks["CheckScrews"].Ask(), StringComparison.Ordinal);
        Assert.Contains(moved.ToString(), await checks["CheckToolAccess"].Ask(), StringComparison.Ordinal);
    }

    // The feature that names the faces of a box that a Translate moved: the box itself.
    private async Task<Guid> First(Guid body) => (await Body(body)).Origin?.Id ?? body;

    // Item 3: each export of triangles refuses the body, also after a move. The STEP file refused it before.
    [NativeManifoldTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task No_Export_Writes_The_Solid_Of_An_Earlier_State(bool moved)
    {
        var part = await Sketched();
        var good = await _objects.Block(0, 10, 0, 10, 0, 10);
        await Break(part);
        var body = moved ? await _objects.Moved(part.Body, 1, 0, 0) : part.Body;

        var all = await _objects.Session.ReadGeometry(StlExport.Write);
        var parts = await _objects.Session.ReadGeometry(StlExport.Print);
        var step = await _objects.Session.Read((document, _) => StepExport.Write(document));

        Assert.Equal((DiagnosticCodes.GeomBodyFaulted, true), (all.Error?.Code, all.Content is null));
        Assert.Equal((DiagnosticCodes.GeomBodyFaulted, true), (parts.Single(item => item.BodyId == body).Error?.Code, parts.Single(item => item.BodyId == body).Content is null));
        Assert.NotNull(parts.Single(item => item.BodyId == good).Content);
        Assert.NotNull(step.Error);
    }

    // Item 2: an STL model has no exact solid. It leaves the screw and the tool undecided when it can be where they are, and it changes
    // nothing when its box is beside them. The largest head has a radius of 4.36, the tool of 2, and the tool goes from z = 10 to z = 35.
    [NativeManifoldTheory]
    [InlineData(-5, -5, -15, false, true)]
    [InlineData(4.36f, -5, 5, true, true)]
    [InlineData(4, -5, 5, false, true)]
    [InlineData(-5, -5, 15, true, false)]
    [InlineData(-5, -5, 25, true, false)]
    [InlineData(-5, 2, 15, true, true)]
    [InlineData(-5, -5, 35, true, true)]
    public async Task A_Mesh_Leaves_A_Screw_Undecided_Only_Where_It_Can_Be_In_Its_Way(float x, float y, float z, bool screwPasses, bool toolPasses)
    {
        var (_, screw) = await _objects.Screwed(35);
        await _objects.Tapped(-25, -15);
        var cube = await _objects.MeshCube(x, y, z, 10);

        var check = Assert.Single((await _objects.Asked<ScrewChecksInfo>(new CheckScrewsQuery())).Screws);
        var tool = await _objects.Asked<ToolAccessInfo>(new CheckToolAccessQuery { ScrewId = screw, Diameter = 4, Length = 25 });

        Assert.Equal(screwPasses ? CheckScrewsQueryHandler.Pass : CheckScrewsQueryHandler.Undecided, check.Outcome);
        Assert.Equal(toolPasses ? CheckScrewsQueryHandler.Pass : CheckScrewsQueryHandler.Undecided, tool.Outcome);
        Assert.Equal((screwPasses, toolPasses), (check.Fault is null, tool.Fault is null));
        Assert.True(screwPasses || check.Fault!.Contains(cube.ToString(), StringComparison.Ordinal));
        Assert.True(toolPasses || tool.Fault!.Contains(cube.ToString(), StringComparison.Ordinal));
    }

    // Item 2: an instance of an STL model has the box of the model at its own place. The model itself is far away.
    [NativeManifoldTheory]
    [InlineData(500, true)]
    [InlineData(-1000, false)]
    public async Task An_Instance_Of_A_Mesh_Counts_At_Its_Own_Place(double dx, bool passes)
    {
        var (_, screw) = await _objects.Screwed(8);
        var cube = await _objects.MeshCube(995, -5, 15, 10);
        await _objects.Made(new AddInstanceCommand { SourceId = cube, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = dx, Dy = 0, Dz = 0 });

        var tool = await _objects.Asked<ToolAccessInfo>(new CheckToolAccessQuery { ScrewId = screw, Diameter = 4, Length = 25 });

        Assert.Equal(passes ? CheckScrewsQueryHandler.Pass : CheckScrewsQueryHandler.Undecided, tool.Outcome);
    }

    // Item 2: a cylinder about a slanted axis, from (0, 0, 0) to (10, 0, 10), of radius 2. Its end reaches 2 / sqrt(2) = 1.4142 beyond 10 along x,
    // and 2 along y. A box that only touches it is apart.
    [Theory]
    [InlineData(11.41, 0, false)]
    [InlineData(11.42, 0, true)]
    [InlineData(5, 1.99, false)]
    [InlineData(5, 2, true)]
    public void A_Slanted_Cylinder_Has_Its_True_Box(double x, double y, bool apart)
        => Assert.Equal(apart, new UnreadBodies.Zone((0, 0, 0), (10, 0, 10), 2).IsApart(new(x, y, 0, x + 10, y + 10, 10)));

    // Item 2: a pose that moves an STL model to the axis of the screw. The model is at 90 beside the axis, and a slider carries it.
    [NativeManifoldFact]
    public async Task A_Pose_That_Brings_A_Mesh_To_The_Tool_Is_Undecided()
    {
        var (_, screw) = await _objects.Screwed(8);
        var (parent, child) = (await _objects.Block(60, 70, 0, 10, 0, 10), await _objects.Block(170, 180, 0, 10, 0, 10));
        var joint = await _objects.Made(new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = parent, ParentFeatureId = await First(parent), ParentElement = "+x", ChildBodyId = child, ChildFeatureId = await First(child), ChildElement = "-x", Distance = 100,
        }, "jointId");
        var cube = await _objects.MeshCube(90, -5, 15, 10);
        await _objects.Made(new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = child, ParentFeatureId = await First(child), ParentElement = "+x", ChildBodyId = cube, AsPlaced = true }, "jointId");
        async Task<string> Outcome(string pose) => (await _objects.Asked<ToolAccessInfo>(new CheckToolAccessQuery { ScrewId = screw, Diameter = 4, Length = 25, Pose = pose })).Outcome;

        Assert.Equal([CheckScrewsQueryHandler.Pass, CheckScrewsQueryHandler.Undecided], [await Outcome($"{joint}:100"), await Outcome($"{joint}:5")]);
    }

    // Item 2: a fault that the check sees stays "fail". With no tapped hole, the thread can be in the body that the check cannot read.
    [NativeManifoldFact]
    public async Task A_Fault_That_The_Check_Sees_Stays_A_Fail()
    {
        var part = await Sketched();
        await _objects.Screwed(25);
        async Task<string> Outcome() => Assert.Single((await _objects.Asked<ScrewChecksInfo>(new CheckScrewsQuery())).Screws).Outcome;
        Assert.Equal(CheckScrewsQueryHandler.Fail, await Outcome());

        await Break(part);
        Assert.Equal(CheckScrewsQueryHandler.Undecided, await Outcome());

        await _objects.Block(-5, 5, -5, 5, -15, -5);
        Assert.Equal(CheckScrewsQueryHandler.Fail, await Outcome());
    }
}
