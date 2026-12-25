using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;
using static Design.Tests.Rounds.EdgeCases;

namespace Design.Tests.Rounds;

// ADR-0609 (row B3.5, TASK-1214): SetChamfer, SetRound and RemoveFeature. The expected answers are Design.Tests/Rounds/Cases/edits.json. The second
// way of each other number is the body that a new project makes with no edit.
public sealed class EditTests
{
    private static JsonNode Edit(string id)
        => JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Rounds", "Cases", "edits.json"))!["cases"]!.AsArray().Single(item => (string)item!["id"]! == id)!;

    private static async Task<FeatureInfo> Row(PlantedObjects objects, Guid feature)
        => (await objects.Asked<FeaturesInfo>(new GetFeaturesQuery())).Features.Single(row => row.FeatureId == feature);

    private static async Task<ErrorDetail> Refused(PlantedObjects objects, Command command, string code, Guid? commandId = null)
    {
        var before = await objects.Session.Read((document, _) => (document.Bodies.ToList(), document.Log.Count));
        var result = await objects.Session.Apply(command with { CommandId = commandId ?? Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Rejected && result.Error?.Code == code, $"{command}: {result.Status} {result.Error?.Code} {result.Error?.Message}");
        var after = await objects.Session.Read((document, _) => (document.Bodies.ToList(), document.Log.Count));
        Assert.Equal(before.Item1, after.Item1);
        Assert.Equal(before.Count, after.Count);
        return result.Error!;
    }

    private static async Task Meets(PlantedObjects objects, Guid body, JsonNode expected)
    {
        var volume = await Volume(objects.Session, body);
        var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = body });
        Assert.False(mass.Facets);
        if ((expected["volumeInterval"] ?? expected["volumeFacetsInterval"]) is JsonArray interval)
            Assert.InRange(volume, (double)interval[0]! - Tolerance, (double)interval[1]! + Tolerance);
        else
            Assert.Equal((double)(expected["volumeFacets"] ?? expected["volume"])!, volume, Tolerance);
        Assert.Equal((double)(expected["volumeTrue"] ?? expected["volume"])!, mass.Volume, Tolerance);
    }

    // Each step of a case gives its edges by name, or the case gives them after the step (the taps, whose rule is of the window). No edge is a
    // RemoveFeature.
    [NativeManifoldTheory]
    [InlineData("RND-31")]
    [InlineData("RND-32")]
    [InlineData("RND-33")]
    [InlineData("RND-34")]
    [InlineData("RND-57")]
    [InlineData("RND-59")]
    [InlineData("RND-60")]
    public async Task The_Edit_Gives_The_Volume_Of_The_Case(string id)
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var body = box;
        double value = 0;
        var chamfer = id == "RND-33";
        var (steps, after) = (Edit(id)["steps"]!.AsArray(), Edit(id)["expected"]!["afterEachStep"]!.AsArray());
        Assert.Equal(steps.Count, after.Count);
        foreach (var (step, expected) in steps.Zip(after))
        {
            value = (double?)(step!["radius"] ?? step["size"]) ?? value;
            var list = (step["edges"] ?? expected!["edges"])?.AsArray() ?? [];
            var edges = Edges(box, list);
            if ((string?)step["action"] == "undo")
                await Applied(objects.Session, new UndoCommand());
            else if (list.Count == 0 && body != box)
                await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = body });
            else if (list.Count > 0 && body != box)
                await Applied(objects.Session, chamfer ? new SetChamferCommand { ChamferId = body, Edges = edges, Size = value } : new SetRoundCommand { RoundId = body, Edges = edges, Radius = value });
            else if (list.Count > 0)
                body = await objects.Made(chamfer ? new ChamferEdgesCommand { BodyId = box, Edges = edges, Size = value } : new RoundEdgesCommand { BodyId = box, Edges = edges, Radius = value });

            await Meets(objects, body, expected!);
            var count = (int?)(expected!["countOfSteps"] ?? Edit(id)["expected"]!["countOfSteps"]);
            if (count is { } steady && body != box)
                Assert.Equal(steady, (await objects.Asked<FeaturesInfo>(new GetFeaturesQuery())).Features.Count(row => row.Kind == "RoundEdges" && row.State != "removed"));
            if (list.Count > 0)
                Assert.Equal(edges, (await Row(objects, body)).Edges);
        }
    }

    // RND-35: the box leaves no room for the step, so the body keeps its last solid. A smaller radius, or no round, repairs the body.
    [NativeManifoldFact]
    public async Task A_Step_With_No_Room_Is_Repaired_By_A_Change_Or_A_Removal()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var (steps, after) = (Edit("RND-35")["steps"]!, Edit("RND-35")["expected"]!["afterEachStep"]!);
        var edges = Edges(box, steps[0]!["edges"]!);
        var round = await objects.Made(new RoundEdgesCommand { BodyId = box, Edges = edges, Radius = (double)steps[0]!["radius"]! });
        await Meets(objects, round, after[0]!);
        var low = new SetBoxSizeCommand { BoxId = box, SizeX = 100, SizeY = 60, SizeZ = 20 };

        await Applied(objects.Session, low);

        var row = await Row(objects, round);
        Assert.Equal(("failed", (string)after[1]!["fault"]!), (row.State, row.Fault!.Code));
        Assert.Contains("need more than the body has between them", row.Fault.Message, StringComparison.Ordinal);
        Assert.Equal((double)after[1]!["shownVolumeFacets"]!, ManifoldTessellationTests.SignedVolume(await objects.Asked<Tessellation>(new GetTessellationQuery { BodyId = round })), Tolerance);
        await Applied(objects.Session, new UndoCommand());
        await Meets(objects, round, after[2]!);

        await Applied(objects.Session, new RedoCommand());
        await Applied(objects.Session, new SetRoundCommand { RoundId = round, Edges = edges, Radius = 5 });
        Assert.Equal(("correct", 5.0), ((await Row(objects, round)).State, (await Row(objects, round)).Values!["radius"]));
        Assert.Equal(120000 - (2 * 25 * 100 * (1 - (8 * Math.Sin(Math.PI / 32)))), await Volume(objects.Session, round), 6);
        await Applied(objects.Session, new UndoCommand());
        Assert.Equal("failed", (await Row(objects, round)).State);
        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = round });
        Assert.Equal("removed", (await Row(objects, round)).State);
        Assert.Equal(120000, await Volume(objects.Session, round), 6);
    }

    // The six steps that change one body in its place, each on the box.
    private static readonly Dictionary<string, Func<Guid, Guid, Command>> Steps = new()
    {
        ["Hole"] = (box, body) => new HoleCommand { BodyId = body, FeatureId = box, Element = "+z", X = -10, Y = 0, Z = 15, Diameter = 10 },
        ["ChamferEdges"] = (box, body) => new ChamferEdgesCommand { BodyId = body, Edges = $"{Face(box, "+x")},{Face(box, "+y")}", Size = 2 },
        ["RoundEdges"] = (box, body) => new RoundEdgesCommand { BodyId = body, Edges = $"{Face(box, "-x")},{Face(box, "-y")}", Radius = 4 },
        ["RepeatShape"] = (box, body) => new RepeatShapeCommand
        {
            BodyId = body, FeatureId = box, Element = "-z", Shape = "rib", Width = 2, Height = 1, DirectionX = 1, DirectionY = 0, DirectionZ = 0, Pitch = 40, Margin = 6,
        },
        ["HollowBody"] = (box, body) => new HollowBodyCommand { BodyId = body, Thickness = 3, OpenFaces = "+z", Keep = "outside" },
        ["MirrorBody"] = (box, body) => new MirrorBodyCommand { BodyId = body, Mode = "joined", FeatureId = box, Element = "+x" },
    };

    private static async Task<(PlantedObjects Objects, Guid[] Bodies)> Chain(string steps)
    {
        var objects = new PlantedObjects();
        var bodies = new List<Guid> { await Box(objects) };
        foreach (var step in steps.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            bodies.Add(await objects.Made(Steps[step](bodies[0], bodies[^1])));
        return (objects, [.. bodies]);
    }

    // The volume of the solid, the volume with true circles and its flag, and the box: the answers of two bodies of the same form are the same.
    private static async Task<(double, double, bool, Aabb, DatumPoint)> Form(PlantedObjects objects, Guid body)
    {
        var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = body });
        return (await Volume(objects.Session, body), mass.Volume, mass.Facets, (Aabb)await objects.Asked<object>(new GetBoundingBoxQuery { BodyId = body }), mass.Centre);
    }

    // ADR-0609 item 3: the body without the step is the body of a project that never had the step, also with steps before it and after it.
    [NativeManifoldTheory]
    [InlineData("Hole", 0)]
    [InlineData("ChamferEdges", 0)]
    [InlineData("RoundEdges", 0)]
    [InlineData("RepeatShape", 0)]
    [InlineData("HollowBody", 0)]
    [InlineData("MirrorBody", 0)]
    [InlineData("Hole RoundEdges MirrorBody", 0)]
    [InlineData("Hole RoundEdges MirrorBody", 2)]
    [InlineData("Hole ChamferEdges RoundEdges", 0)]
    [InlineData("RoundEdges Hole ChamferEdges", 1)]
    [InlineData("ChamferEdges RoundEdges RepeatShape Hole", 2)]
    [InlineData("HollowBody RoundEdges ChamferEdges", 1)]
    [InlineData("HollowBody RoundEdges ChamferEdges", 0)]
    [InlineData("Hole RepeatShape", 1)]
    public async Task A_Removed_Step_Leaves_The_Body_Without_It(string steps, int place)
    {
        var (objects, bodies) = await Chain(steps);
        using var first = objects;
        var names = steps.Split(' ');
        var (other, plain) = await Chain(string.Join(' ', names.Where((_, index) => index != place)));
        using var second = other;
        var (feature, end) = (bodies[place + 1], bodies[^1]);
        var with = await Form(objects, end);

        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = feature });

        var without = await Form(other, plain[^1]);
        Assert.Equal(without, await Form(objects, end));
        Assert.NotEqual(with, without);
        var row = await Row(objects, feature);
        Assert.Equal(("removed", names[place], true, null, feature == end ? null : bodies[place + 2]), (row.State, row.Kind, row.Values is null, row.Edges, row.ConsumedBy));

        // One undo gives the step again, and one redo takes it out again.
        await Applied(objects.Session, new UndoCommand());
        Assert.Equal(with, await Form(objects, end));
        Assert.NotEqual("removed", (await Row(objects, feature)).State);
        await Applied(objects.Session, new RedoCommand());
        Assert.Equal(without, await Form(objects, end));

        // A new size of the box runs the chain without the step, and a step that is out is not there for a second command.
        var size = new SetBoxSizeCommand { BoxId = bodies[0], SizeX = 90, SizeY = 60, SizeZ = 30 };
        await Applied(objects.Session, size);
        await Applied(other.Session, size with { CommandId = Guid.NewGuid(), BoxId = plain[0] });
        Assert.Equal(await Form(other, plain[^1]), await Form(objects, end));
        await Refused(objects, new RemoveFeatureCommand { FeatureId = feature }, DiagnosticCodes.FeatureNotFound);

        // The mass properties follow a body that moves to its place after the removal.
        var place90 = new PlaceBodyCommand { BodyId = end, Qw = Math.Sqrt(0.5), Qx = 0, Qy = 0, Qz = Math.Sqrt(0.5), Dx = 12, Dy = -7, Dz = 5 };
        await Applied(objects.Session, place90);
        await Applied(other.Session, place90 with { CommandId = Guid.NewGuid(), BodyId = plain[^1] });
        Assert.Equal(await Form(other, plain[^1]), await Form(objects, end));
    }

    // A copy that follows its source loses the step with it. A copy that MakeIndependent cut from its source keeps the step of its own time.
    [NativeManifoldFact]
    public async Task A_Copy_Follows_The_Removal_And_An_Independent_Body_Does_Not()
    {
        var (objects, bodies) = await Chain("RoundEdges");
        using var first = objects;
        AddInstanceCommand Copy(double x) => new() { SourceId = bodies[1], Dx = x, Dy = 0, Dz = 0, Qw = 1, Qx = 0, Qy = 0, Qz = 0 };
        var copy = await objects.Made(Copy(200));
        var alone = await objects.Made(new MakeIndependentCommand { BodyId = await objects.Made(Copy(400)) });
        var before = await Volume(objects.Session, alone);

        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = bodies[1] });

        Assert.Equal((180000.0, 180000.0, before), (Math.Round(await Volume(objects.Session, bodies[1]), 6), Math.Round(await Volume(objects.Session, copy), 6), await Volume(objects.Session, alone)));
        Assert.True(before < 179990);
    }

    // A block of 100 x 60 x 32 with one round edge of 4 mm, from sizes that changed one time, its copy in the same place, and the copy made independent.
    private static async Task<(Guid First, Guid Round, Guid Alone)> Alone(PlantedObjects objects, string kind)
    {
        var first = kind == "CreateBox" ? await Box(objects) : await objects.Profile(30, (0, 0), (100, 0), (100, 60), (0, 60));
        var edge = await Upright(objects, first, -1, -1);
        var round = await objects.Made(new RoundEdgesCommand { BodyId = first, Edges = edge, Radius = 3 });
        await Applied(objects.Session, new SetRoundCommand { RoundId = round, Edges = edge, Radius = 4 });
        await Applied(objects.Session, kind == "CreateBox"
            ? new SetBoxSizeCommand { BoxId = first, SizeX = 100, SizeY = 60, SizeZ = 32 }
            : new SetExtrudeDistanceCommand { ExtrudeId = first, Distance = 32 });
        var copy = await objects.Made(new AddInstanceCommand { SourceId = round, Dx = 0, Dy = 0, Dz = 0, Qw = 1, Qx = 0, Qy = 0, Qz = 0 });
        return (first, round, await objects.Made(new MakeIndependentCommand { BodyId = copy }));
    }

    // Each input of the source has a new value.
    private static async Task Changed(PlantedObjects objects, string kind, Guid first, Guid round)
    {
        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = round });
        if (kind == "CreateBox")
        {
            await Applied(objects.Session, new SetBoxSizeCommand { BoxId = first, SizeX = 90, SizeY = 50, SizeZ = 20 });
            return;
        }

        await Applied(objects.Session, new SetExtrudeDistanceCommand { ExtrudeId = first, Distance = 20 });
        var sketch = await objects.Session.Read((document, _) => document.Sketches.Single());
        await Applied(objects.Session, new MoveSketchPointCommand { SketchId = sketch.Id, PointId = sketch.Points.Single(point => point is { X: 0, Y: 60 }).Id, X = 0, Y = 70 });
    }

    // The name of the edge along z between the two faces of the first solid with these directions along x and y.
    private static async Task<string> Upright(PlantedObjects objects, Guid body, int x, int y)
    {
        var faces = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = body })).Faces;
        string Name(double nx, double ny) => faces.Single(face => face.Normal is { } n && n.X == nx && n.Y == ny).Reference is var face ? Face(face.FeatureId, face.Element, face.ItemId) : "";
        return $"{Name(x, 0)},{Name(0, y)}";
    }

    // ADR-0609 item 7: a step after a MakeIndependent changes and leaves on the shape that the body kept, also when each input of the source
    // has a new value. The second way is a project whose source does not change and whose steps have the last values from the start.
    [NativeManifoldTheory]
    [InlineData("CreateBox")]
    [InlineData("Extrude")]
    public async Task A_Step_After_MakeIndependent_Works_On_The_Kept_Shape(string kind)
    {
        using var objects = new PlantedObjects();
        using var other = new PlantedObjects();
        var (first, source, alone) = await Alone(objects, kind);
        var (_, _, plain) = await Alone(other, kind);
        var kept = await Form(other, plain);
        var (nearPlain, farPlain) = (await Upright(other, plain, 1, 1), await Upright(other, plain, 1, -1));
        var (near, far) = (await Upright(objects, alone, 1, 1), await Upright(objects, alone, 1, -1));
        var chamfer = await objects.Made(new ChamferEdgesCommand { BodyId = alone, Edges = near, Size = 2 });
        var round = await objects.Made(new RoundEdgesCommand { BodyId = chamfer, Edges = far, Radius = 1 });
        await Changed(objects, kind, first, source);

        await Applied(objects.Session, new SetChamferCommand { ChamferId = chamfer, Edges = near, Size = 4 });
        await Applied(objects.Session, new SetRoundCommand { RoundId = round, Edges = far, Radius = 5 });
        var expected = await other.Made(new ChamferEdgesCommand { BodyId = plain, Edges = nearPlain, Size = 4 });
        expected = await other.Made(new RoundEdgesCommand { BodyId = expected, Edges = farPlain, Radius = 5 });
        Assert.Equal(await Form(other, expected), await Form(objects, round));

        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = chamfer });
        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = round });
        Assert.Equal(kept, await Form(objects, round));
    }

    // ADR-0609 item 7: the body that a source and its independent copy make together. An edit of the source runs the chain of both, and the part of
    // the copy keeps its shape: 100 x 60 x 32 with its round, beside the block of the source.
    [NativeManifoldTheory]
    [InlineData("CreateBox")]
    [InlineData("Extrude")]
    public async Task An_Edit_Of_The_Source_Does_Not_Change_The_Kept_Shape_In_A_Body_Of_Both(string kind)
    {
        using var objects = new PlantedObjects();
        var (first, source, alone) = await Alone(objects, kind);
        var rounded = await Volume(objects.Session, alone);
        var both = await objects.Made(new UnionCommand { FirstBodyId = alone, SecondBodyId = await objects.Moved(source, 500, 0, 0) });
        Assert.Equal(2 * rounded, await Volume(objects.Session, both), 6);

        await Changed(objects, kind, first, source);

        Assert.Null((await objects.Session.Read((document, _) => document.Bodies.Single())).Fault);
        Assert.Equal(rounded + (kind == "CreateBox" ? 90 * 50 * 20 : 100 * 65 * 20), await Volume(objects.Session, both), 6);
    }

    // ADR-0609 item 4: a record that names the face of an edge keeps this edge in the list, and the other edges and the size can change. The ball at
    // a corner of three edges leaves with each one of them.
    [NativeManifoldFact]
    public async Task An_Edge_Whose_Face_Has_A_Reader_Does_Not_Leave_The_List()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        string Edge(string a, string b) => $"{Face(box, a)},{Face(box, b)}";
        var (one, two) = (Edge("+x", "+y"), Edge("-x", "-y"));
        var chamfer = await objects.Made(new ChamferEdgesCommand { BodyId = box, Edges = $"{one}|{two}", Size = 2 });
        var cut = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = chamfer })).Faces.Single(face => face.Reference.FeatureId == chamfer && face.Normal is { X: > 0 }).Reference;
        var joint = await objects.Made(new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = chamfer, ParentFeatureId = chamfer, ParentElement = cut.Element, ParentItemId = cut.ItemId, ChildBodyId = await objects.Moved(await Box(objects), 0, 0, 200), AsPlaced = true,
        }, "jointId");
        var message = (await Refused(objects, new SetChamferCommand { ChamferId = chamfer, Edges = two, Size = 2 }, DiagnosticCodes.FeatureNotRemovable)).Message;
        Assert.StartsWith($"The joint '{joint}' names a face of the ChamferEdges '{chamfer}' that the new list of edges takes out", message, StringComparison.Ordinal);
        await Applied(objects.Session, new SetChamferCommand { ChamferId = chamfer, Edges = one, Size = 3 });
        Assert.Equal(180000 - (4.5 * 30), await Volume(objects.Session, chamfer), 6);

        var solid = await Box(objects);
        string[] corner = [$"{Face(solid, "+x")},{Face(solid, "+y")}", $"{Face(solid, "+x")},{Face(solid, "+z")}", $"{Face(solid, "+y")},{Face(solid, "+z")}"];
        var round = await objects.Made(new RoundEdgesCommand { BodyId = solid, Edges = string.Join('|', corner), Radius = 4 });
        var sides = corner.Select(edge => Face(round, "round", EdgeName.Read(edge).Edges[0].Item)).ToList();
        var ball = (await objects.Solid(round)).Polygons.Select(polygon => polygon.Tag).First(tag => tag.Feature == round && !sides.Contains($"face:{tag}"));
        var requirement = await objects.Made(new AddRequirementCommand { Text = "R", References = $"face:{ball}", Status = "to-verify" }, "requirementId");
        Assert.StartsWith($"The requirement '{requirement}'", (await Refused(objects, new SetRoundCommand { RoundId = round, Edges = string.Join('|', corner[..2]), Radius = 4 }, DiagnosticCodes.FeatureNotRemovable)).Message, StringComparison.Ordinal);
        await Applied(objects.Session, new SetRoundCommand { RoundId = round, Edges = string.Join('|', corner), Radius = 5 });
    }

    // ADR-0609 item 4: a requirement can name a face that the step does not have. It loses nothing, so it stops no change.
    [NativeManifoldFact]
    public async Task A_Name_Of_No_Face_Stops_No_Change()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var (one, two) = ($"{Face(box, "+x")},{Face(box, "+y")}", $"{Face(box, "-x")},{Face(box, "-y")}");
        var chamfer = await objects.Made(new ChamferEdgesCommand { BodyId = box, Edges = $"{one}|{two}", Size = 2 });
        foreach (var name in new[] { $"face:{chamfer}:chamfer", $"face:{chamfer}:chamfer:{Guid.NewGuid()}" })
            await objects.Made(new AddRequirementCommand { Text = "R", References = name, Status = "to-verify" }, "requirementId");

        await Applied(objects.Session, new SetChamferCommand { ChamferId = chamfer, Edges = $"{one}|{two}", Size = 3 });
        await Applied(objects.Session, new SetChamferCommand { ChamferId = chamfer, Edges = two, Size = 3 });
        Assert.Equal(180000 - (4.5 * 30), await Volume(objects.Session, chamfer), 6);
    }

    // ADR-0609 item 4: an earlier change took an edge of the second chamfer away, so its faces are not known and the reader of one stops the change.
    [NativeManifoldFact]
    public async Task A_Reader_Of_A_Step_With_A_Lost_Edge_Stops_The_Change()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var (one, two, other) = ($"{Face(box, "+x")},{Face(box, "+y")}", $"{Face(box, "-x")},{Face(box, "-y")}", $"{Face(box, "-x")},{Face(box, "+y")}");
        var first = await objects.Made(new ChamferEdgesCommand { BodyId = box, Edges = two, Size = 2 });
        var second = await objects.Made(new ChamferEdgesCommand { BodyId = first, Edges = $"{one}|{other}", Size = 1 });
        var requirement = await objects.Made(new AddRequirementCommand { Text = "R", References = Face(second, "chamfer", EdgeName.Read(one).Edges[0].Item), Status = "to-verify" }, "requirementId");
        await Applied(objects.Session, new SetChamferCommand { ChamferId = first, Edges = $"{one}|{two}", Size = 2 });

        var message = (await Refused(objects, new SetChamferCommand { ChamferId = second, Edges = other, Size = 1 }, DiagnosticCodes.FeatureNotRemovable)).Message;
        Assert.StartsWith($"The requirement '{requirement}'", message, StringComparison.Ordinal);
    }

    // ADR-0805 item 2: a mass that a person typed before the change is not the mass of the new shape.
    [NativeManifoldFact]
    public async Task A_Typed_Mass_Is_Only_Supposed_After_An_Edit()
    {
        foreach (var remove in new[] { false, true })
        {
            using var objects = new PlantedObjects();
            var box = await Box(objects);
            var (one, two) = ($"{Face(box, "+x")},{Face(box, "+y")}", $"{Face(box, "-x")},{Face(box, "-y")}");
            var chamfer = await objects.Made(new ChamferEdgesCommand { BodyId = box, Edges = $"{one}|{two}", Size = 2 });
            await Applied(objects.Session, new SetBodyMassCommand { BodyId = chamfer, Mass = "200", MassLow = "200", MassHigh = "200", State = "measured", Source = "scale" });
            Assert.Equal("measured", (await objects.Asked<InertiaInfo>(new GetInertiaQuery { BodyId = chamfer })).State);
            await Applied(objects.Session, remove ? new RemoveFeatureCommand { FeatureId = chamfer } : new SetChamferCommand { ChamferId = chamfer, Edges = one, Size = 2 });
            Assert.Equal("supposed", (await objects.Asked<InertiaInfo>(new GetInertiaQuery { BodyId = chamfer })).State);
        }
    }

    // ADR-0609 item 3: a hole that is out cuts nothing from the wall of a cylinder, so the check of a fit has no step that it cannot read.
    [NativeManifoldFact]
    public async Task A_Removed_Hole_Meets_No_Wall()
    {
        using var objects = new PlantedObjects();
        var bar = await objects.Made(new CreateCylinderCommand { Radius = 20, Height = 40 });
        var hole = await objects.Made(new HoleCommand { BodyId = bar, FeatureId = bar, Element = "-z", X = 0, Y = 0, Z = -20, Diameter = 5, Depth = 2 });
        Task<int> Meets() => objects.Session.Read((document, _) => new HiddenParts(KernelWalk.Of(SectionView.Live(document))).Of(hole, new FaceTag(bar, "side")).Count);
        Assert.Equal(1, await Meets());

        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = hole });

        Assert.Equal(0, await Meets());
    }

    // A step that follows a removed step works as on the body without it. A HollowBody takes a plain box only, so the chamfer must be away.
    [NativeManifoldFact]
    public async Task A_New_Step_Works_On_The_Body_Without_The_Removed_Step()
    {
        var (objects, bodies) = await Chain("RoundEdges ChamferEdges");
        using var first = objects;
        await Refused(objects, Steps["HollowBody"](bodies[0], bodies[^1]), DiagnosticCodes.HollowForm);
        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = bodies[^1] });

        var hollow = await objects.Made(Steps["HollowBody"](bodies[0], bodies[^1]));

        var (other, plain) = await Chain("RoundEdges HollowBody");
        using var second = other;
        Assert.Equal(await Form(other, plain[^1]), await Form(objects, hollow));
        // The undo of the removal alone would put the chamfer under the hollow, so the history goes back in its order.
        await Applied(objects.Session, new UndoCommand());
        await Applied(objects.Session, new UndoCommand());
        Assert.Equal("consumed", (await Row(objects, bodies[1])).State);
        Assert.Equal("correct", (await Row(objects, bodies[2])).State);
    }

    // A judge with all the choices: random edges and radii, in random orders of the edits, against a new project with the last values only.
    [NativeManifoldFact]
    public async Task Random_Edits_Give_The_Body_Of_The_Last_Values()
    {
        var random = new Random(1214);
        string[] all = ["+x/+y", "+x/-y", "-x/+y", "-x/-y", "+y/+z", "-y/+z", "+y/-z", "-y/-z", "+x/+z", "-x/+z", "+x/-z", "-x/-z"];
        var states = new HashSet<string>();
        for (var run = 0; run < 4; run++)
        {
            using var objects = new PlantedObjects();
            using var other = new PlantedObjects();
            var (box, plain) = (await Box(objects), await Box(other));
            JsonArray Some() => new([.. all.OrderBy(_ => random.Next()).Take(random.Next(1, 4)).Select(name => (JsonNode)name)]);
            double Value() => random.Next(1, 40) / 8.0;
            var chamfer = await objects.Made(new ChamferEdgesCommand { BodyId = box, Edges = Edges(box, Some()), Size = 1 });
            var hole = await objects.Made(Steps["Hole"](box, chamfer));
            var (list, size, gone) = (Some(), 1.0, false);
            await Applied(objects.Session, new SetChamferCommand { ChamferId = chamfer, Edges = Edges(box, list), Size = size });
            for (var edit = 0; edit < 4; edit++)
            {
                var kind = random.Next(4);
                states.Add($"{kind} {gone}");
                if (kind == 0 && !gone)
                {
                    await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = chamfer });
                    gone = true;
                }
                else if (kind == 1 && gone)
                {
                    await Applied(objects.Session, new UndoCommand());
                    gone = false;
                }
                else if (!gone)
                {
                    (list, size) = (Some(), Value());
                    await Applied(objects.Session, new SetChamferCommand { ChamferId = chamfer, Edges = Edges(box, list), Size = size });
                }
            }

            var last = gone ? plain : await other.Made(new ChamferEdgesCommand { BodyId = plain, Edges = Edges(plain, list), Size = size });
            Assert.Equal(await Form(other, await other.Made(Steps["Hole"](plain, last))), await Form(objects, hole));
        }

        Assert.True(states.Count >= 5, string.Join(", ", states));
    }

    // Each refusal keeps the document. RND-58: another radius at the same corner is a step of its own, which the corner refuses.
    [NativeManifoldFact]
    public async Task An_Edit_That_Cannot_Be_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var corner = Edges(box, new JsonArray("+x/+y"));
        var round = await objects.Made(new RoundEdgesCommand { BodyId = box, Edges = corner, Radius = 3 });
        var chamfer = await objects.Made(new ChamferEdgesCommand { BodyId = round, Edges = Edges(box, new JsonArray("-x/-y")), Size = 2 });
        await Refused(objects, new RoundEdgesCommand { BodyId = chamfer, Edges = Edges(box, new JsonArray("+y/+z")), Radius = 2 }, DiagnosticCodes.EdgeCorner);

        var set = new SetRoundCommand { RoundId = round, Edges = corner, Radius = 3 };
        var cut = new SetChamferCommand { ChamferId = chamfer, Edges = Edges(box, new JsonArray("-x/-y")), Size = 2 };
        foreach (var bad in new[] { 0, -1, 0.0005, double.NaN, double.PositiveInfinity })
        {
            Assert.Contains("radius", (await Refused(objects, set with { Radius = bad }, DiagnosticCodes.GeomInvalidParam)).Message, StringComparison.Ordinal);
            Assert.Contains("size", (await Refused(objects, cut with { Size = bad }, DiagnosticCodes.GeomInvalidParam)).Message, StringComparison.Ordinal);
        }

        Assert.Contains("RemoveFeature", (await Refused(objects, set with { Edges = " " }, DiagnosticCodes.GeomInvalidParam)).Message, StringComparison.Ordinal);
        await Refused(objects, set with { Edges = "+x/+y" }, DiagnosticCodes.GeomInvalidParam);
        await Refused(objects, set with { Edges = Edges(box, new JsonArray("+x/-x")) }, DiagnosticCodes.EdgeInvalid);
        await Refused(objects, set with { Radius = 60 }, DiagnosticCodes.EdgeNoRoom);

        // The edge of the chamfer before it touches the new edge of the step, so the corner is not square.
        await Refused(objects, cut with { Edges = Edges(box, new JsonArray("+y/+z")) }, DiagnosticCodes.EdgeCorner);

        // A SetRound takes a round only, a SetChamfer takes a chamfer only, and an identifier with no step is not found.
        await Refused(objects, set with { RoundId = chamfer }, DiagnosticCodes.FeatureNotFound);
        await Refused(objects, cut with { ChamferId = round }, DiagnosticCodes.FeatureNotFound);
        await Refused(objects, set with { RoundId = box }, DiagnosticCodes.FeatureNotFound);
        await Refused(objects, new RemoveFeatureCommand { FeatureId = Guid.NewGuid() }, DiagnosticCodes.FeatureNotFound);

        // The bus answers a command sent again from its cache of 1024 results (PrimitiveSizeTests), so the cache forgets it first.
        for (var i = 0; i < 1024; i++)
            await objects.Session.Apply(new RedoCommand());
        await Refused(objects, set, DiagnosticCodes.FeatureIdInUse, round);
        await Refused(objects, new RemoveFeatureCommand { FeatureId = chamfer }, DiagnosticCodes.FeatureIdInUse, round);

        // A step under a step that failed has no solid, so its new values have no law to obey.
        var (second, chain) = await Chain("HollowBody ChamferEdges");
        using var failed = second;
        await Applied(second.Session, new SetBoxSizeCommand { BoxId = chain[0], SizeX = 100, SizeY = 5, SizeZ = 30 });
        var under = new SetChamferCommand { ChamferId = chain[2], Edges = Edges(chain[0], new JsonArray("+x/+y")), Size = 1 };
        Assert.Contains("repair the earlier step first", (await Refused(second, under, DiagnosticCodes.GeomFacesFailed)).Message, StringComparison.Ordinal);

        // The chamfer leaves while the hollow under it has its fault, and the body keeps the fault.
        await Applied(second.Session, new RemoveFeatureCommand { FeatureId = chain[2] });
        Assert.NotNull((await Row(second, chain[2])).Fault);
    }

    // ADR-0609 item 4: a step that makes a body or moves it, and a step of two bodies, do not leave.
    [NativeManifoldFact]
    public async Task A_Step_That_Is_Not_A_Change_Of_One_Body_Does_Not_Leave()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        Assert.Contains("RemoveBody", (await Refused(objects, new RemoveFeatureCommand { FeatureId = box }, DiagnosticCodes.FeatureNotRemovable)).Message, StringComparison.Ordinal);
        var moved = await objects.Moved(box, 5, 0, 0);
        var union = await objects.Made(new UnionCommand { FirstBodyId = moved, SecondBodyId = await Box(objects) });
        var instance = await objects.Made(new AddInstanceCommand { SourceId = union, Dx = 200, Dy = 0, Dz = 0, Qw = 1, Qx = 0, Qy = 0, Qz = 0 });
        var alone = await objects.Made(new MakeIndependentCommand { BodyId = instance });
        foreach (var step in new[] { moved, union, instance, alone })
            Assert.Contains(step == instance ? "RemoveBody" : "in its place", (await Refused(objects, new RemoveFeatureCommand { FeatureId = step }, DiagnosticCodes.FeatureNotRemovable)).Message, StringComparison.Ordinal);
    }

    // ADR-0609 item 4: the step or the record that names a face of the feature must change first, and the message names it.
    [NativeManifoldFact]
    public async Task A_Feature_Whose_Face_Has_A_Name_In_Use_Does_Not_Leave()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var hollow = await objects.Made(Steps["HollowBody"](box, box));
        var faces = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = hollow })).Faces;
        var floor = faces.Single(face => face.Reference.FeatureId == hollow && face.Normal is { Z: 1 }).Reference;
        var hole = await objects.Made(new HoleCommand { BodyId = hollow, FeatureId = hollow, Element = floor.Element, ItemId = floor.ItemId, X = 0, Y = 0, Z = -12, Diameter = 5.5 });
        var second = await Box(objects);
        var other = await objects.Moved(second, 0, 0, 200);

        async Task Held(Guid feature, string kind, Guid reader)
        {
            var message = (await Refused(objects, new RemoveFeatureCommand { FeatureId = feature }, DiagnosticCodes.FeatureNotRemovable)).Message;
            Assert.StartsWith($"The {kind} '{reader}' names a face of the feature '{feature}'", message, StringComparison.Ordinal);
        }

        await Held(hollow, "Hole", hole);

        // Each record in its turn: with it the hole stays, and after its removal the next one has its turn.
        var wall = $"face:{hole}:wall";
        foreach (var (kind, output, add) in new (string, string, Func<Command>)[]
        {
            ("screw", "screwId", () => new AddScrewCommand { BodyId = hole, HoleFeatureId = hole, HoleElement = "wall", SeatFeatureId = hollow, SeatElement = floor.Element, SeatItemId = floor.ItemId, Size = "M5", Length = 20, Head = "ISO 4762" }),
            ("requirement", "requirementId", () => new AddRequirementCommand { Text = "R", References = wall, Status = "to-verify" }),
            ("fit", "fitId", () => new AddFitCommand { Function = "never-touch", Minimum = 1, Faces = $"{wall},face:{second}:-z" }),
        })
        {
            var record = await objects.Made(add(), output);
            await Held(hole, kind, record);
            await Applied(objects.Session, new UndoCommand());
        }

        // Without a reader the hole leaves, then a joint on the floor of the hollow holds the hollow in its turn.
        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = hole });
        var joint = await objects.Made(new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = hole, ParentFeatureId = hollow, ParentElement = floor.Element, ParentItemId = floor.ItemId, ChildBodyId = other, AsPlaced = true }, "jointId");
        await Held(hollow, "joint", joint);
        await Applied(objects.Session, new UndoCommand());
        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = hollow });
        Assert.Equal(180000, await Volume(objects.Session, hole), 6);
    }

    // The log with the three commands gives the same document when a session opens it, and it opens after one more edit of a step.
    [NativeManifoldFact]
    public async Task A_Saved_Project_Opens_With_The_Edits()
    {
        var path = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N") + DocumentFile.Extension);
        try
        {
            using var backend = new ManifoldGeometryBackend();
            var session = new DocumentSession(DesignHosting.CreateDefault(backend));
            DocumentFile.Create(session, path);
            var (box, chamfer, round, hole) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            await Applied(session, new CreateBoxCommand { CommandId = box, SizeX = 100, SizeY = 60, SizeZ = 30 });
            await Applied(session, Steps["ChamferEdges"](box, box) with { CommandId = chamfer });
            await Applied(session, Steps["RoundEdges"](box, chamfer) with { CommandId = round });
            await Applied(session, Steps["Hole"](box, round) with { CommandId = hole });
            await Applied(session, new SetChamferCommand { ChamferId = chamfer, Edges = Edges(box, new JsonArray("+x/+y", "+x/-y")), Size = 3 });
            await Applied(session, new SetRoundCommand { RoundId = round, Edges = Edges(box, new JsonArray("-x/+y")), Radius = 5 });
            await Applied(session, new RemoveFeatureCommand { FeatureId = hole });
            var bodies = await session.Read((document, _) => document.Bodies.ToList());
            var volume = await Volume(session, hole);
            Assert.Equal(180000 - (2 * 4.5 * 30) - (25 * 30 * (1 - (8 * Math.Sin(Math.PI / 32)))), volume, 6);
            session.Close();

            using var second = new ManifoldGeometryBackend();
            var opened = new DocumentSession(DesignHosting.CreateDefault(second));
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
            Assert.Equal(volume, await Volume(opened, hole));
            await Applied(opened, new UndoCommand());
            Assert.NotEqual(volume, await Volume(opened, hole));
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }
}
