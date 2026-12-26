using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Preview;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Assembly;
using Design.Tests.Geometry;

namespace Design.Tests.Commands;

// ADR-0246 (phase P25, TASK-0559): RemoveBody and GetBodyDependants. A removal is a consumer with no output, an Undo gives the
// body back, each kind of dependant is named and becomes unresolved, a datum and a reference of a sketch keep their place with
// a fault, a later rebuild stops at the removed body, a saved file keeps the removal, and the acceptance of row P25: a proposal
// removes the back panel of the shelf, and its preview names the joints and the dimension that become unresolved.
public sealed class RemoveBodyTests
{
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static async Task<Guid> Made(DocumentSession session, Command command, string output)
        => (await Applied(session, command)).Outputs.TryGet<Guid>(output, out var id) ? id : throw new InvalidOperationException($"No output {output}.");

    private static DocumentSession NewSession(IGeometryBackend backend) => new(DesignHosting.CreateDefault(backend));

    private static async Task<IReadOnlyList<DependantEntry>> DependantsOf(DocumentSession session, Guid? body)
    {
        var result = await session.Query<BodyDependantsInfo>(new GetBodyDependantsQuery { BodyId = body });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!.Dependants;
    }

    private static Task<bool> Live(DocumentSession session, Guid body)
        => session.Read((document, _) => document.Bodies.Any(record => record.Handle.Id == body));

    // A box of the size at the place, with the identifier of its feature and of its body.
    private static async Task<(Guid Feature, Guid Body)> Box(DocumentSession session, double x, double y, double z, double sizeX = 10, double sizeY = 10, double sizeZ = 10)
    {
        var feature = await Made(session, new CreateBoxCommand { SizeX = sizeX, SizeY = sizeY, SizeZ = sizeZ }, "bodyId");
        return (feature, await Made(session, new TranslateCommand { BodyId = feature, Dx = x, Dy = y, Dz = z }, "bodyId"));
    }

    // ADR-0247 item 2 (phase R45, TASK-0560): a joint follows its parent through a move (ADR-0227), so after the move the other body
    // of the joint is the new parent, with the name that the move kept.
    [NativeManifoldFact]
    public async Task A_Joint_Names_The_Live_Body_At_Its_Other_End_After_A_Move_Of_It()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var back = await Made(session, new CreateBoxCommand { SizeX = 300, SizeY = 10, SizeZ = 400 }, "bodyId");
        var side = await Made(session, new CreateBoxCommand { SizeX = 10, SizeY = 200, SizeZ = 400 }, "bodyId");
        await Applied(session, new RenameBodyCommand { BodyId = back, NewName = "Fond" });
        var joint = await Made(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = back, ParentFeatureId = back, ParentElement = "-x", ChildBodyId = side, AsPlaced = true }, "jointId");
        var moved = await Made(session, new TranslateCommand { BodyId = back, Dx = 100, Dy = 0, Dz = 0 }, "bodyId");
        var live = await session.Read((document, _) => document.Bodies.Select(body => body.Handle.Id).ToList());
        Assert.Contains(moved, live);
        Assert.DoesNotContain(back, live);

        var entry = Assert.Single(await DependantsOf(session, (await session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id != moved).Handle.Id))));
        Assert.Equal((joint, (Guid?)moved, "Fond"), (entry.Id, entry.OtherBodyId, entry.OtherName));
    }

    // Items 1 and 5: the body goes, the row of its feature names the removal as its consumer, and an Undo and a Redo swap it.
    [Fact]
    public async Task A_Removal_Consumes_The_Body_And_An_Undo_Gives_It_Back()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = await Made(session, new CreateBoxCommand { SizeX = 10, SizeY = 20, SizeZ = 30 }, "bodyId");
        var remove = new RemoveBodyCommand { BodyId = box };

        var result = await Applied(session, remove);

        Assert.True(result.Outputs.TryGet<Guid>("bodyId", out var output) && output == box);
        Assert.False(await Live(session, box));
        var row = (await session.Query<FeaturesInfo>(new GetFeaturesQuery())).Result!.Features.Single(feature => feature.FeatureId == box);
        Assert.Equal((GetFeaturesQueryHandler.Consumed, remove.CommandId), (row.State, row.ConsumedBy));

        await Applied(session, new UndoCommand());
        Assert.True(await Live(session, box));
        await Applied(session, new RedoCommand());
        Assert.False(await Live(session, box));
    }

    // ADR-0259 item 1 (phase P0.223, TASK-0575): after the removal of a body, GetJoints names each joint at the body as unresolved,
    // and keeps the state of its record; an Undo makes the joint resolved again. Register entry R-0101.
    [Fact]
    public async Task GetJoints_Names_A_Joint_At_A_Removed_Body_As_Unresolved()
    {
        var session = NewSession(new InProcessMeshBackend());
        var back = await Made(session, new CreateBoxCommand { SizeX = 300, SizeY = 10, SizeZ = 400 }, "bodyId");
        var side = await Made(session, new CreateBoxCommand { SizeX = 10, SizeY = 200, SizeZ = 400 }, "bodyId");
        var shelf = await Made(session, new CreateBoxCommand { SizeX = 280, SizeY = 200, SizeZ = 10 }, "bodyId");
        var top = await Made(session, new CreateBoxCommand { SizeX = 280, SizeY = 200, SizeZ = 10 }, "bodyId");
        var held = await Made(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = back, ParentFeatureId = back, ParentElement = "-x", ChildBodyId = side, AsPlaced = true }, "jointId");
        var other = await Made(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = side, ParentFeatureId = side, ParentElement = "+z", ChildBodyId = shelf, AsPlaced = true }, "jointId");
        var child = await Made(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = top, ParentFeatureId = top, ParentElement = "-z", ChildBodyId = back, AsPlaced = true }, "jointId");
        async Task<JointsInfo> Joints() => (await session.Query<JointsInfo>(new GetJointsQuery())).Result!;
        Assert.Empty((await Joints()).Unresolved);

        await Applied(session, new RemoveBodyCommand { BodyId = back });

        var joints = await Joints();
        Assert.Equal([held, child], joints.Unresolved);
        Assert.DoesNotContain(other, joints.Unresolved);
        Assert.All(joints.Joints, joint => Assert.Equal(JointRecord.Tight, joint.State));
        await Applied(session, new UndoCommand());
        Assert.Empty((await Joints()).Unresolved);
    }

    // Items 2 and 3: a body that is not live is refused, a second removal too, and the query names no other body.
    [Fact]
    public async Task A_Body_That_Is_Not_Live_Is_Refused()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = await Made(session, new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }, "bodyId");
        await Applied(session, new RemoveBodyCommand { BodyId = box });

        foreach (var id in new[] { box, Guid.NewGuid() })
        {
            var refused = await session.Apply(new RemoveBodyCommand { BodyId = id });
            Assert.Equal((CommandStatus.Rejected, DiagnosticCodes.GeomBodyNotFound), (refused.Status, refused.Error?.Code));
        }

        // The removed body still has its dependants; an identifier that no body has gives the code.
        Assert.Empty(await DependantsOf(session, box));
        var unknown = await session.Query<BodyDependantsInfo>(new GetBodyDependantsQuery { BodyId = Guid.NewGuid() });
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, unknown.Error?.Code);
    }

    // Items 3 and 4: each kind of dependant, in the order of the kinds, and none of a body that is not on the chain. After the
    // removal the joint places nothing, the group has no live body for the member, and the datum and the reference of the sketch
    // keep their place with a fault and a warning. The query with no body gives the same list.
    [NativeManifoldFact]
    public async Task Each_Kind_Of_Dependant_Is_Named_And_Becomes_Unresolved()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var (panelFeature, panel) = await Box(session, 0, 0, 0);
        var (sideFeature, side) = await Box(session, 10, 0, 0);
        var (otherFeature, other) = await Box(session, 40, 0, 0);
        var (_, far) = await Box(session, 60, 0, 0);

        var joint = await Made(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = side, ParentFeatureId = sideFeature, ParentElement = "-x", ChildBodyId = panel, AsPlaced = true }, "jointId");
        var unrelated = await Made(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = other, ParentFeatureId = otherFeature, ParentElement = "+x", ChildBodyId = far, AsPlaced = true }, "jointId");
        var group = await Made(session, new AddGroupCommand { GroupName = "Pair", MemberIds = $"{panel},{other}", Rigid = false }, "groupId");
        var requirement = await Made(session, new AddRequirementCommand { Text = "Panel holds 5 kg", References = $"joint:{joint}", Status = "estimated" }, "requirementId");
        var datum = await Made(session, new CreateDatumCommand { FeatureId = panelFeature, Element = "+z", DatumName = "Top" }, "datumId");
        var onDatum = await Made(session, new CreateSketchCommand { DatumId = datum }, "sketchId");
        var points = new List<Guid>();
        foreach (var (x, y) in new[] { (0.0, 0.0), (4.0, 0.0) })
            points.Add(await Made(session, new AddSketchPointCommand { SketchId = onDatum, X = x, Y = y }, "pointId"));
        var line = await Made(session, new AddSketchLineCommand { SketchId = onDatum, StartPointId = points[0], EndPointId = points[1] }, "lineId");
        var constraint = await Made(session, new AddSketchConstraintCommand { SketchId = onDatum, Kind = "distance", First = points[0], Second = points[1], Value = 4 }, "constraintId");
        var traced = await Made(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var reference = await Made(session, new AddSketchReferenceCommand { SketchId = traced, FeatureId = panelFeature, Element = "+x-z" }, "referenceId");
        var sheet = await Made(session, new CreateSheetCommand { SheetName = "Panel" }, "sheetId");
        var view = await Made(session, new AddSheetViewCommand
        {
            SheetId = sheet, RightX = 1, RightY = 0, RightZ = 0, UpX = 0, UpY = 1, UpZ = 0, EyeX = 0, EyeY = 0, EyeZ = 1,
            ScaleNumerator = 1, ScaleDenominator = 1, X = 100, Y = 100,
        }, "viewId");
        var dimension = await Made(session, new PlaceSheetDimensionCommand { SheetId = sheet, ViewId = view, Source = constraint, SourceKind = "constraint", X = 120, Y = 100 }, "dimensionId");
        _ = line;

        var before = await DependantsOf(session, panel);

        Assert.Equal(
            [
                (Dependants.Joint, joint), (Dependants.Group, group), (Dependants.Requirement, requirement), (Dependants.Datum, datum),
                (Dependants.Sketch, onDatum), (Dependants.Sketch, traced), (Dependants.SheetDimension, dimension),
            ],
            before.Select(entry => (entry.Kind, entry.Id)));
        Assert.All(before, entry => Assert.Equal(panel, entry.BodyId));
        Assert.Equal(sheet, before[^1].SheetId);
        Assert.Equal(("Top", "Pair", "Panel holds 5 kg"), (before[3].Name, before[1].Name, before[2].Name));
        Assert.DoesNotContain(before, entry => entry.Id == unrelated);
        Assert.Empty(await DependantsOf(session, null));

        var removal = await Applied(session, new RemoveBodyCommand { BodyId = panel });

        Assert.Equal(
            [DiagnosticCodes.DatumReferenceFailed, DiagnosticCodes.SketchReferenceFailed],
            removal.Diagnostics.Select(diagnostic => diagnostic.Code));
        var (datumFault, referenceFault, groupBodies, joints) = await session.Read((document, _) => (
            document.Datums.Single(record => record.Id == datum).Fault,
            document.Sketches.Single(record => record.Id == traced).References.Single(entry => entry.Id == reference).Fault,
            document.Groups.Single(record => record.Id == group).Members,
            document.Joints.Count));
        Assert.Equal(DiagnosticCodes.DatumReferenceFailed, datumFault?.Code);
        Assert.Contains("is removed", datumFault!.Message, StringComparison.Ordinal);
        Assert.Equal(DiagnosticCodes.SketchReferenceFailed, referenceFault?.Code);
        Assert.Equal(2, joints);
        // A group names a member by the first body of its chain (ADR-0235 item 9), so the chain finds it.
        Assert.Equal([panelFeature, otherFeature], groupBodies);
        var groups = (await session.Query<GroupsInfo>(new GetGroupsQuery())).Result!.Groups.Single();
        Assert.Equal([null, other], groups.Bodies);
        Assert.Equal(before.Select(entry => (entry.Kind, entry.Id)), (await DependantsOf(session, null)).Select(entry => (entry.Kind, entry.Id)));
        Assert.Equal(before.Select(entry => (entry.Kind, entry.Id)), (await DependantsOf(session, panel)).Select(entry => (entry.Kind, entry.Id)));

        // Item 4: a later edit that rebuilds gives the datum and the reference the same faults, so it gives no new warning.
        var later = await Applied(session, new SetBoxSizeCommand { BoxId = sideFeature, SizeX = 10, SizeY = 10, SizeZ = 12 });
        Assert.DoesNotContain(later.Diagnostics, diagnostic => diagnostic.Code is DiagnosticCodes.DatumReferenceFailed or DiagnosticCodes.SketchReferenceFailed);
        var (datumLater, referenceLater) = await session.Read((document, _) => (
            document.Datums.Single(record => record.Id == datum).Fault,
            document.Sketches.Single(record => record.Id == traced).References.Single(entry => entry.Id == reference).Fault));
        Assert.Equal(datumFault, datumLater);
        Assert.Equal(referenceFault, referenceLater);

        // Item 4: a new datum on a face of the removed body does not resolve.
        var late = await session.Apply(new CreateDatumCommand { FeatureId = panelFeature, Element = "-z" });
        Assert.Equal(DiagnosticCodes.DatumReferenceInvalid, late.Error?.Code);

        // Item 5: an Undo of the edit and of the removal gives the records before the removal, with no fault.
        await Applied(session, new UndoCommand());
        await Applied(session, new UndoCommand());
        Assert.Null(await session.Read((document, _) => document.Datums.Single(record => record.Id == datum).Fault));
    }

    // Item 5 (R-0501, TASK-1650): an edit that only a removed body would show is refused, also when a move consumed the box first. An undo of the
    // removal permits it again.
    [NativeManifoldFact]
    public async Task An_Edit_Of_A_Removed_Body_Is_Refused()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = await Made(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }, "bodyId");
        var moved = await Made(session, new TranslateCommand { BodyId = box, Dx = 20, Dy = 0, Dz = 0 }, "bodyId");
        var pin = await Made(session, new CreateCylinderCommand { Radius = 2, Height = 10 }, "bodyId");
        await Applied(session, new RemoveBodyCommand { BodyId = pin });
        await Applied(session, new RemoveBodyCommand { BodyId = moved });
        var before = await session.Read((document, _) => document.Log.Count);

        var set = await session.Apply(new SetBoxSizeCommand { BoxId = box, SizeX = 5, SizeY = 5, SizeZ = 5 });
        var round = await session.Apply(new SetCylinderSizeCommand { CylinderId = pin, Radius = 3, Height = 10 });

        Assert.Equal((DiagnosticCodes.GeomBodyNotFound, DiagnosticCodes.GeomBodyNotFound), (set.Error?.Code, round.Error?.Code));
        Assert.Equal(before, await session.Read((document, _) => document.Log.Count));
        await Applied(session, new UndoCommand());
        Assert.Equal(CommandStatus.Applied, (await session.Apply(new SetBoxSizeCommand { BoxId = box, SizeX = 5, SizeY = 5, SizeZ = 5 })).Status);
    }

    // Item 7: a saved file keeps the removal and the faults; the open replays the log.
    [Fact]
    public async Task A_Saved_File_Opens_With_The_Body_Removed()
    {
        var folder = Directory.CreateTempSubdirectory("p25-").FullName;
        try
        {
            var path = Path.Combine(folder, "panel" + DocumentFile.Extension);
            var session = NewSession(new InProcessMeshBackend());
            DocumentFile.Create(session, path);
            var panel = await Made(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }, "bodyId");
            var datum = await Made(session, new CreateDatumCommand { FeatureId = panel, Element = "+z" }, "datumId");
            await Applied(session, new RemoveBodyCommand { BodyId = panel });
            session.Close();

            var copy = NewSession(new InProcessMeshBackend());
            await DocumentFile.Open(copy, path);
            Assert.False(await Live(copy, panel));
            Assert.Equal(DiagnosticCodes.DatumReferenceFailed, await copy.Read((document, _) => document.Datums.Single(record => record.Id == datum).Fault?.Code));
            copy.Close();
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    // Item 6 and the acceptance of row P25: a proposal removes the back panel ("Fond") of the shelf. Its preview names the joints
    // of the back panel and the dimension of a sketch on a face of it, and not the joint between the two shelves. A proposal
    // that removes the joints of the back panel with it names the dimension only.
    [NativeManifoldFact]
    public async Task The_Preview_Of_A_Removal_Of_The_Back_Panel_Names_Its_Joints_And_Its_Dimension()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var bodies = await BookcaseCase.Build(session);
        var (back, left, right, bottom, top) = (bodies["Fond"], bodies["Cote gauche"], bodies["Cote droit"], bodies["Bas"], bodies["Haut"]);
        var rows = (await session.Query<FeaturesInfo>(new GetFeaturesQuery())).Result!.Features;
        Guid FeatureOf(Guid body) => rows.Single(row => row.FeatureId == body).Inputs.Single();
        var backFeature = FeatureOf(back);

        var toLeft = await Made(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = back, ParentFeatureId = backFeature, ParentElement = "-x", ChildBodyId = left, AsPlaced = true }, "jointId");
        var toRight = await Made(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = back, ParentFeatureId = backFeature, ParentElement = "+x", ChildBodyId = right, AsPlaced = true }, "jointId");
        var shelf = await Made(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = top, ParentFeatureId = FeatureOf(top), ParentElement = "-z", ChildBodyId = bottom, AsPlaced = true }, "jointId");
        var datum = await Made(session, new CreateDatumCommand { FeatureId = backFeature, Element = "-y", DatumName = "Front of the back" }, "datumId");
        var sketch = await Made(session, new CreateSketchCommand { DatumId = datum }, "sketchId");
        var a = await Made(session, new AddSketchPointCommand { SketchId = sketch, X = 0, Y = 0 }, "pointId");
        var b = await Made(session, new AddSketchPointCommand { SketchId = sketch, X = 300, Y = 0 }, "pointId");
        var spacing = await Made(session, new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = a, Second = b, Value = 300 }, "constraintId");
        var sheet = await Made(session, new CreateSheetCommand { SheetName = "Shelf" }, "sheetId");
        var view = await Made(session, new AddSheetViewCommand
        {
            SheetId = sheet, RightX = 1, RightY = 0, RightZ = 0, UpX = 0, UpY = 0, UpZ = 1, EyeX = 0, EyeY = -1, EyeZ = 0,
            ScaleNumerator = 1, ScaleDenominator = 20, X = 150, Y = 100,
        }, "viewId");
        var dimension = await Made(session, new PlaceSheetDimensionCommand { SheetId = sheet, ViewId = view, Source = spacing, SourceKind = "constraint", X = 150, Y = 160 }, "dimensionId");
        var source = await session.Read((document, _) => ForkSource.Of(document));
        Func<IGeometryBackend> backends = () => new ManifoldGeometryBackend();

        var removal = await DocumentFork.Run(source, [new RemoveBodyCommand { BodyId = back }], backends);

        Assert.Null(removal.FailedIndex);
        Assert.Equal(back, Assert.Single(removal.Bodies.Removed).Handle.Id);
        var named = removal.Dependants.Select(entry => (entry.Kind, entry.Id)).ToList();
        Assert.Equal([(Dependants.Joint, toLeft), (Dependants.Joint, toRight)], named.Where(entry => entry.Kind == Dependants.Joint));
        // ADR-0247 item 2 (phase R45, TASK-0560): a joint names the live body at its other end.
        Assert.Equal([((Guid?)left, "Cote gauche"), (right, "Cote droit")],
            removal.Dependants.Where(entry => entry.Kind == Dependants.Joint).Select(entry => (entry.OtherBodyId, entry.OtherName)));
        Assert.All(removal.Dependants.Where(entry => entry.Kind != Dependants.Joint), entry => Assert.Null(entry.OtherBodyId));
        Assert.Contains((Dependants.SheetDimension, dimension), named);
        Assert.DoesNotContain(named, entry => entry.Id == shelf);

        var withJoints = await DocumentFork.Run(
            source,
            [new RemoveJointCommand { JointId = toLeft }, new RemoveJointCommand { JointId = toRight }, new RemoveBodyCommand { BodyId = back }],
            backends);

        Assert.DoesNotContain(withJoints.Dependants, entry => entry.Kind == Dependants.Joint);
        Assert.Contains(withJoints.Dependants, entry => entry.Id == dimension);
    }
}
