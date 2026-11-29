using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Queries;

// ADR-0201 (phase K13, TASK-0500): the envelope beyond a reference face. ADR-0201 names this file in enforced-by. The scene of
// CheckTravelTests: a parent box of 40 x 30 x 10 and a child box of 20 x 10 x 6, each with its centre at the origin, and a joint
// from the face "+x" of the parent to the face "-z" of the child. For a pivot the child turns about the axis x through (20, 0, 0),
// and at the turn (c, s) its highest corner is at z = 10 s + 5 c; the top face of the parent is at z = 5. For a slider at the
// distance d the child is from x = 20 + d to x = 26 + d.
public sealed class CheckEnvelopeTests
{
    private static DocumentSession NewSession() => new(EngineHosting.CreateDefault(new InProcessMeshBackend()));

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<Guid> Box(DocumentSession session, double sx, double sy, double sz, double x = 0, double y = 0, double z = 0)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = sx, SizeY = sy, SizeZ = sz }), "bodyId");
        if (x != 0 || y != 0 || z != 0)
            await Applied(session, new PlaceBodyCommand { BodyId = box, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = x, Dy = y, Dz = z });
        return box;
    }

    private static async Task<(DocumentSession Session, Guid Parent, Guid Child, Guid Joint)> Scene(AddJointCommand limits)
    {
        var session = NewSession();
        var parent = await Box(session, 40, 30, 10);
        var child = await Box(session, 20, 10, 6);
        var joint = Output(await Applied(session, limits with
        {
            ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x",
            ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z",
        }), "jointId");
        return (session, parent, child, joint);
    }

    private static AddJointCommand Pivot(double upperCos, double upperSin) => new()
    {
        Kind = JointRecord.Pivot, ParentBodyId = Guid.Empty, ParentFeatureId = Guid.Empty, ParentElement = "+x",
        ChildBodyId = Guid.Empty, ChildFeatureId = Guid.Empty, ChildElement = "-z",
        Cos = 1, Sin = 0, LowerCos = 1, LowerSin = 0, UpperCos = upperCos, UpperSin = upperSin,
    };

    private static async Task<QueryResult<EnvelopeInfo>> Envelope(DocumentSession session, Guid body, string element, Guid? joint = null)
        => await session.Query<EnvelopeInfo>(new CheckEnvelopeQuery { BodyId = body, FeatureId = body, Element = element, JointId = joint });

    private static async Task<EnvelopeInfo> Answer(DocumentSession session, Guid body, string element, Guid? joint = null)
    {
        var result = await Envelope(session, body, element, joint);
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    // Item 2: over the travel from (1, 0) to (0, 1), the highest corner of the child reaches z = sqrt(125) at the turn
    // (5, 10) / sqrt(125), inside the travel, so the extent beyond the top face of the parent is sqrt(125) - 5. With no joint the
    // child stays at its value (1, 0), whose highest corner is at z = 5, so the extent is 0.
    [Fact]
    public async Task A_Pivot_Gives_The_Largest_Extent_Inside_Its_Travel()
    {
        var (session, parent, child, joint) = await Scene(Pivot(0, 1));

        var travel = await Answer(session, parent, "+z", joint);

        Assert.InRange(travel.Extent, Math.Sqrt(125) - 5 - 1e-9, Math.Sqrt(125) - 5 + 1e-9);
        Assert.Equal(child, travel.BodyId);
        Assert.InRange(travel.Value!.Cos, (5 / Math.Sqrt(125)) - 1e-9, (5 / Math.Sqrt(125)) + 1e-9);
        Assert.InRange(travel.Value.Sin, (10 / Math.Sqrt(125)) - 1e-9, (10 / Math.Sqrt(125)) + 1e-9);
        Assert.Equal(1, travel.Normal.Z, 12);
        Assert.Equal(joint, travel.JointId);

        var still = await Answer(session, parent, "+z");
        Assert.InRange(still.Extent, 0, 1e-9);
        Assert.Null(still.Value);
    }

    // Item 2: a travel from (1, 0) to 45 degrees does not hold the turn of 63 degrees of the largest extent, so the extent is at
    // the upper limit: 15 / sqrt(2) - 5.
    [Fact]
    public async Task A_Pivot_Whose_Travel_Ends_Before_The_Largest_Turn_Gives_The_Extent_At_The_Upper_Limit()
    {
        var (session, parent, _, joint) = await Scene(Pivot(1, 1));

        var travel = await Answer(session, parent, "+z", joint);

        Assert.InRange(travel.Extent, (15 / Math.Sqrt(2)) - 5 - 1e-9, (15 / Math.Sqrt(2)) - 5 + 1e-9);
        Assert.InRange(travel.Value!.Cos, Math.Sqrt(0.5) - 1e-12, Math.Sqrt(0.5) + 1e-12);
    }

    // Item 2: a slider moves the child linearly, so its extent beyond the face "+x" of the parent is at the upper limit:
    // 26 + 20 - 20 = 26 mm, and 6 mm with no joint.
    [Fact]
    public async Task A_Slider_Gives_The_Extent_At_An_End_Of_Its_Travel()
    {
        var (session, parent, child, joint) = await Scene(new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = Guid.Empty, ParentFeatureId = Guid.Empty, ParentElement = "+x",
            ChildBodyId = Guid.Empty, ChildFeatureId = Guid.Empty, ChildElement = "-z", Distance = 0, LowerDistance = 0, UpperDistance = 20,
        });

        var travel = await Answer(session, parent, "+x", joint);
        Assert.InRange(travel.Extent, 26 - 1e-9, 26 + 1e-9);
        Assert.Equal(child, travel.BodyId);
        Assert.Equal(20, travel.Value!.Distance);
        Assert.InRange((await Answer(session, parent, "+x")).Extent, 6 - 1e-9, 6 + 1e-9);
    }

    // Items 3 and 4: the taken bodies are each live body with the role print or context; a body with the role excluded is named
    // and not taken. Below the face "-z" of the parent at z = -5, a box from z = -22 to -18 reaches 17 mm; a lower box that is
    // excluded does not count, and a context box counts.
    [Fact]
    public async Task An_Excluded_Body_Is_Named_And_Not_Taken()
    {
        var (session, parent, _, _) = await Scene(Pivot(0, 1));
        var lamp = await Box(session, 4, 4, 4, 0, 0, -20);
        var cable = await Box(session, 4, 4, 4, 0, 0, -50);
        await Applied(session, new SetBodyRoleCommand { BodyId = cable, Role = BodyRecord.Excluded });

        var envelope = await Answer(session, parent, "-z");
        Assert.InRange(envelope.Extent, 17 - 1e-9, 17 + 1e-9);
        Assert.Equal(lamp, envelope.BodyId);
        Assert.Equal([cable], envelope.Excluded);
        Assert.Equal(3, envelope.Taken);

        await Applied(session, new SetBodyRoleCommand { BodyId = lamp, Role = BodyRecord.Context });
        Assert.Equal(lamp, (await Answer(session, parent, "-z")).BodyId);
    }

    // Items 1 and 2: the reference is a plane face of a live body that does not move with the joint, and the joint is a pivot or
    // a slider with limits.
    [Fact]
    public async Task The_Query_Refuses_A_Reference_Or_A_Joint_That_It_Cannot_Take()
    {
        var (session, parent, child, joint) = await Scene(Pivot(0, 1));
        var knob = await Box(session, 2, 2, 2);
        var fixedJoint = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = child, ParentFeatureId = child, ParentElement = "+z",
            ChildBodyId = knob, ChildFeatureId = knob, ChildElement = "-z",
        }), "jointId");

        Assert.Equal(DiagnosticCodes.CheckEnvelopeInvalid, (await Envelope(session, parent, "+w")).Error!.Code);
        Assert.Equal(DiagnosticCodes.CheckEnvelopeInvalid, (await Envelope(session, child, "+z", joint)).Error!.Code);
        Assert.Equal(DiagnosticCodes.CheckEnvelopeInvalid, (await Envelope(session, parent, "+z", fixedJoint)).Error!.Code);
        Assert.Equal(DiagnosticCodes.JointNotFound, (await Envelope(session, parent, "+z", Guid.NewGuid())).Error!.Code);
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, (await Envelope(session, Guid.NewGuid(), "+z")).Error!.Code);
    }

    // Items 4 and 6 and finding E265 of the codebase review of 2026-11-29 (TASK-0502): a body with a fault under the child gets
    // E-GEOM-BODY-FAULTED, as with no joint and as CheckTravel gives it; with the role excluded it is not taken, so the query
    // answers with and with no joint. Before TASK-0502 the query with the joint asked a solid of it first and gave
    // E-GEOM-FACES-FAILED for each of the two.
    [NativeManifoldFact]
    public async Task A_Moving_Body_With_A_Fault_Gets_The_Code_Of_A_Fault_And_An_Excluded_One_Is_Not_Taken()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend));
        var parent = await Box(session, 40, 30, 10);
        var child = await Box(session, 20, 10, 6);
        var joint = Output(await Applied(session, Pivot(0, 1) with
        {
            ParentBodyId = parent, ParentFeatureId = parent, ChildBodyId = child, ChildFeatureId = child,
        }), "jointId");

        var sketch = Output(await Applied(session, new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        (double X, double Y)[] corners = [(1, 2), (11, 2), (11, 8), (1, 8)];
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = Output(await Applied(session, new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }), "pointId");
        for (var i = 0; i < points.Length; i++)
            await Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Length] });
        var body = Output(await Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = 3 }), "bodyId");
        await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = child, ParentFeatureId = child, ParentElement = "+z",
            ChildBodyId = body, ChildFeatureId = body, ChildElement = "start",
        });
        Assert.Null((await Envelope(session, parent, "+z", joint)).Error);

        await session.Apply(new MoveSketchPointCommand { CommandId = Guid.NewGuid(), SketchId = sketch, PointId = points[1], X = 5, Y = 12 });
        Assert.NotNull(await session.Read((document, _) => document.Bodies.Single(item => item.Handle.Id == body).Fault));
        Assert.Equal(DiagnosticCodes.GeomBodyFaulted, (await Envelope(session, parent, "+z", joint)).Error?.Code);
        Assert.Equal(DiagnosticCodes.GeomBodyFaulted, (await Envelope(session, parent, "+z")).Error?.Code);

        await Applied(session, new SetBodyRoleCommand { BodyId = body, Role = BodyRecord.Excluded });
        var envelope = await Answer(session, parent, "+z", joint);
        Assert.Equal([body], envelope.Excluded);
        Assert.Null((await Envelope(session, parent, "+z")).Error);
    }

    // Item 1: the side of a cylinder is curved, so it is not the reference of an envelope.
    [NativeManifoldFact]
    public async Task The_Side_Of_A_Cylinder_Is_Not_A_Reference()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend));
        var cylinder = Output(await Applied(session, new CreateCylinderCommand { Radius = 2, Height = 4 }), "bodyId");

        var error = (await Envelope(session, cylinder, "side")).Error!;
        Assert.Equal(DiagnosticCodes.CheckEnvelopeInvalid, error.Code);
        Assert.Contains("is not a plane", error.Message, StringComparison.Ordinal);
    }
}
