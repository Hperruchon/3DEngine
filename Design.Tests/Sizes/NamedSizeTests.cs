using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Codes = Design.Core.DiagnosticCodes;

namespace Design.Tests.Sizes;

// ADR-0878 (row B17.4, TASK-1739): the named sizes of a design, with the cases SIZE-7 to SIZE-10, SIZE-12, SIZE-14 and SIZE-15.
public sealed class NamedSizeTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("3de-sizes-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static DocumentSession NewSession(IGeometryBackend? backend = null) => new(DesignHosting.CreateDefault(backend ?? new InProcessMeshBackend()));

    private static JsonNode? Answer(int number, string name, string field = "value")
        => JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Sizes", "Cases", $"size-{number}.json"))!["answers"]!.AsArray()
            .Single(answer => (string?)answer!["name"] == name)![field];

    // The answer of one command: the code of its refusal, the code of its warning, or null.
    private static async Task<string?> Code(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        return result.Error?.Code ?? result.Diagnostics.FirstOrDefault()?.Code;
    }

    private static async Task<Guid> Made(DocumentSession session, Command command, string output)
    {
        var result = await session.Apply(command);
        Assert.True(result.Outputs.TryGet<Guid>(output, out var id), result.Error?.Message);
        return id;
    }

    private static async Task<NamedSizesInfo> Sizes(DocumentSession session) => (await session.Query<NamedSizesInfo>(new GetNamedSizesQuery())).Result!;

    private static AddNamedSizeCommand New(string name, string formula, string kind = "length") => new() { SizeName = name, Kind = kind, Formula = formula };

    private static SetBoxSizeCommand Box(Guid box, double x, double y, double z) => new() { BoxId = box, SizeX = x, SizeY = y, SizeZ = z };

    // A wall of 3.2 with four links on two boxes.
    private static async Task<(DocumentSession Session, Guid Wall, Guid First, Guid Second)> Four(string? path = null)
    {
        var session = NewSession();
        if (path is not null)
            DocumentFile.Create(session, path);
        var wall = await Made(session, New("paroi", "3.2"), "namedSizeId");
        var first = await Made(session, new CreateBoxCommand { SizeX = 3.2, SizeY = 6.4, SizeZ = 3.2 }, "bodyId");
        var second = await Made(session, new CreateBoxCommand { SizeX = 10, SizeY = 3.2, SizeZ = 10 }, "bodyId");
        foreach (var (box, field, formula) in new[] { (first, "sizeX", "paroi"), (first, "sizeY", "2*PAROI"), (first, "sizeZ", " paroi "), (second, "sizeY", "paroi") })
            Assert.Null(await Code(session, new SetSizeFormulaCommand { TargetId = box, Field = field, Formula = formula }));
        return (session, wall, first, second);
    }

    private static Task<string> Log(DocumentSession session) => session.Read((document, _) => string.Join(",", document.Log.Select(entry => entry.Command.Name)));

    // The commands of the query, as a client makes them.
    private static async Task<(Command[] Steps, IReadOnlyList<NamedSizeChange> Changes)> Proposed(DocumentSession session, Guid? size = null, string? formula = null)
    {
        var result = await session.Query<NamedSizeChangeInfo>(new ProposeNamedSizeChangeQuery { NamedSizeId = size, Formula = formula });
        Assert.Null(result.Error);
        var handlers = HandlerCatalog.CommandHandlers();
        var group = Guid.NewGuid();
        return ([.. result.Result!.Steps.Select(step => handlers.First(one => one.CommandName == step.Name && one.SchemaVersion == step.SchemaVersion)
            .Create(new CommandInput(step.Parameters, step.CommandId, null)) with { GroupId = group })], result.Result.Changes);
    }

    [Fact]
    public async Task One_change_moves_each_linked_part_and_one_undo_gives_all_back()
    {
        var session = NewSession(new Design.Geometry.Manifold.ManifoldGeometryBackend());
        var place = await Made(session, New("place", "100"), "namedSizeId");
        foreach (var (name, formula) in new[] { ("paroi", "3.2"), ("jeu", "0.33"), ("exterieur", "place + 2 * paroi"), ("rainure", "60 + 2 * 1.6"), ("couvercle", "rainure - jeu"), ("long", "exterieur - 1.6") })
            await Made(session, New(name, formula), "namedSizeId");
        foreach (var size in (await Sizes(session)).Sizes.Where(size => size.Name is not ("place" or "paroi" or "jeu")))
            Assert.Equal((double)Answer(1, size.Name)!, size.Value);

        var outer = await Made(session, new CreateBoxCommand { SizeX = 106.4, SizeY = 66.4, SizeZ = 53.2 }, "bodyId");
        var room = await Made(session, new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 50 }, "bodyId");
        Assert.Null(await Code(session, new SetSizeFormulaCommand { TargetId = outer, Field = "sizeX", Formula = "exterieur" }));
        Assert.Null(await Code(session, new SetSizeFormulaCommand { TargetId = room, Field = "sizeX", Formula = "place" }));
        // The top of the room is flush with the top of the box: an open box.
        var moved = await Made(session, new TranslateCommand { BodyId = room, Dx = 0, Dy = 0, Dz = 1.6 }, "bodyId");
        var open = await Made(session, new SubtractCommand { MinuendBodyId = outer, SubtrahendBodyId = moved }, "bodyId");
        async Task<double> Volume() => (await session.Query<MassProperties>(new GetMassPropertiesQuery { BodyId = open })).Result!.Volume;
        Assert.Equal((double)Answer(2, "volume before")!, await Volume(), 1e-6);

        var (steps, changes) = await Proposed(session, place, "140");
        Assert.Equal([(outer, "sizeX", 106.4, (double)Answer(2, "exterieur after")!), (room, "sizeX", 100, 140)], changes.Select(one => (one.TargetId, one.Field, one.Old, one.New)));
        Assert.Equal(["SetNamedSize", "SetBoxSize", "SetBoxSize"], steps.Select(step => step.Name));
        Assert.Null((await session.ApplyGroup(steps, null, CancellationToken.None)).FailedIndex);
        Assert.Equal((double)Answer(2, "volume after")!, await Volume(), 1e-6);
        Assert.Empty((await Proposed(session)).Steps);
        Assert.Null(await Code(session, new UndoCommand()));
        Assert.Equal((double)Answer(2, "volume after one undo")!, await Volume(), 1e-6);
        Assert.Equal("100", (await Sizes(session)).Sizes.First(size => size.Id == place).Formula);
    }

    [Fact]
    public async Task A_proposal_takes_what_does_not_follow_and_passes_on_a_refusal()
    {
        var (session, wall, first, second) = await Four();
        Assert.Equal(Codes.NamedSizeNotFollowed, await Code(session, new SetNamedSizeCommand { NamedSizeId = wall, SizeName = "paroi", Formula = "4" }));
        var (steps, changes) = await Proposed(session);
        Assert.Equal([(first, "sizeX", 4), (first, "sizeY", 8), (first, "sizeZ", 4), (second, "sizeY", 4)], changes.Select(one => (one.TargetId, one.Field, one.New)));
        Assert.Null((await session.ApplyGroup(steps, null, CancellationToken.None)).FailedIndex);
        Assert.All((await Sizes(session)).Links, link => Assert.True(link.Follows));

        foreach (var (size, formula, code) in new (Guid?, string?, string)[] { (Guid.NewGuid(), "4", Codes.NamedSizeNotFound), (null, "4", Codes.NamedSizeNotFound), (wall, "4*", Codes.NamedSizeFormula) })
            Assert.Equal(code, (await session.Query<NamedSizeChangeInfo>(new ProposeNamedSizeChangeQuery { NamedSizeId = size, Formula = formula })).Error?.Code);
    }

    [Fact]
    public async Task A_new_name_and_a_kept_removal_change_no_shape()
    {
        var (session, wall, _, _) = await Four();
        Assert.Null(await Code(session, new SetNamedSizeCommand { NamedSizeId = wall, SizeName = "épaisseur", Formula = "3.2" }));
        Assert.DoesNotContain("SetBoxSize", await Log(session));
        Assert.All((await Sizes(session)).Links, link => Assert.True(link.Follows && link.Formula.Contains("épaisseur")));

        Assert.Equal((int)Answer(8, "users in the text")!, (await Sizes(session)).Sizes.Single().Users.Count);
        Assert.Equal((string)Answer(8, "removal", "code")!, await Code(session, new RemoveNamedSizeCommand { NamedSizeId = wall }));
        var third = await Made(session, New("tiers", "1/3", "number"), "namedSizeId");
        await Made(session, New("un", "tiers*3", "number"), "namedSizeId");
        Assert.Null(await Code(session, new RemoveNamedSizeCommand { NamedSizeId = wall, Users = "keep" }));
        Assert.Null(await Code(session, new RemoveNamedSizeCommand { NamedSizeId = third, Users = "keep" }));

        var after = await Sizes(session);
        Assert.Equal((double)Answer(8, "second: value after keep")!, after.Sizes.Single().Value);
        Assert.Equal(["(3.2)", "(3.2)", "(3.2)", "2*(3.2)"], after.Links.Select(link => link.Formula).Order(StringComparer.Ordinal));
        Assert.All(after.Links, link => Assert.True(link.Follows));
        Assert.DoesNotContain("SetBoxSize", await Log(session));
    }

    [Fact]
    public async Task A_new_value_moves_nothing_until_the_numbers_are_sent()
    {
        var (session, wall, first, second) = await Four();
        Assert.Equal((string)Answer(10, "answer", "code")!, await Code(session, new SetNamedSizeCommand { NamedSizeId = wall, SizeName = "paroi", Formula = "4" }));
        Assert.Equal((int)Answer(10, "links that do not follow")!, (await Sizes(session)).Links.Count(link => !link.Follows));
        Assert.Equal(Codes.NamedSizeLinked, await Code(session, Box(first, 4, 8, 3.2)));
        Assert.Null(await Code(session, Box(first, 4, 8, 4)));
        Assert.Null(await Code(session, Box(second, 11, 4, 12)));
        Assert.Equal((int)Answer(10, "links that do not follow after Recalculer")!, (await Sizes(session)).Links.Count(link => !link.Follows));
    }

    [NativeManifoldFact]
    public async Task A_linked_distance_and_a_linked_radius_take_only_the_number_of_their_formula()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var sketch = await Made(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var centre = await Made(session, new AddSketchPointCommand { SketchId = sketch, X = 0, Y = 0 }, "pointId");
        var circle = await Made(session, new AddSketchCircleCommand { SketchId = sketch, CenterPointId = centre, Radius = 5 }, "circleId");
        var radius = await Made(session, new AddSketchConstraintCommand { SketchId = sketch, Kind = "radius", First = circle, Value = 5 }, "constraintId");
        var extrude = await Made(session, new ExtrudeCommand { SketchId = sketch, Distance = 10 }, "bodyId");
        await Made(session, New("h", "10"), "namedSizeId");
        foreach (var (target, field, formula) in new[] { (extrude, "distance", "h"), (radius, "value", "h/2") })
            Assert.Null(await Code(session, new SetSizeFormulaCommand { TargetId = target, Field = field, Formula = formula }));
        Assert.Equal(Codes.NamedSizeField, await Code(session, new SetSizeFormulaCommand { TargetId = extrude, Field = "radius", Formula = "h" }));

        Assert.Equal((string)Answer(9, "another number", "code")!, await Code(session, new SetExtrudeDistanceCommand { ExtrudeId = extrude, Distance = Math.BitIncrement(10) }));
        Assert.Null(await Code(session, new SetExtrudeDistanceCommand { ExtrudeId = extrude, Distance = 10 }));
        Assert.Equal(Codes.NamedSizeLinked, await Code(session, new SetSketchConstraintValueCommand { SketchId = sketch, ConstraintId = radius, Value = 6 }));
        Assert.Null(await Code(session, new SetSizeFormulaCommand { TargetId = radius, Field = "value", Formula = "" }));
        Assert.Null(await Code(session, new SetSketchConstraintValueCommand { SketchId = sketch, ConstraintId = radius, Value = 6 }));
    }

    // SIZE-13 with row B11.6: SetHole is a command of a size, so the diameter of a hole can follow a named size.
    [NativeManifoldFact]
    public async Task The_diameter_of_a_hole_takes_only_the_number_of_its_formula()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        await Made(session, New("passage", "4.5"), "namedSizeId");
        var box = await Made(session, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 5 }, "bodyId");
        var hole = new HoleCommand { BodyId = box, FeatureId = box, Element = "+z", X = 0, Y = 0, Z = 2.5, Diameter = 4.5 };
        Assert.Null(await session.Apply(hole) is { Error: { } error } ? error.Message : null);
        Assert.Null(await Code(session, new SetSizeFormulaCommand { TargetId = hole.CommandId, Field = "diameter", Formula = "passage" }));
        Assert.True(Assert.Single((await Sizes(session)).Links).Follows);
        Assert.Equal(DiagnosticCodes.NamedSizeLinked, await Code(session, new SetHoleCommand { HoleId = hole.CommandId, Diameter = 6 }));
    }

    [Fact]
    public async Task A_removed_step_takes_its_links_and_undo_gives_both_back()
    {
        var (session, _, first, _) = await Four();
        Assert.Null(await Code(session, new RemoveBodyCommand { BodyId = first }));
        Assert.Single((await Sizes(session)).Links);
        Assert.Null(await Code(session, new UndoCommand()));
        Assert.Equal(4, (await Sizes(session)).Links.Count(link => link.Follows));
    }

    // ADR-0878 item 8: a step that is taken out, or whose body is removed, takes no new link.
    [NativeManifoldFact]
    public async Task A_removed_step_takes_no_new_link()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        await Made(session, New("r", "1"), "namedSizeId");
        var box = await Made(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }, "bodyId");
        var round = await Made(session, new RoundEdgesCommand { BodyId = box, Edges = $"face:{box}:+x,face:{box}:+y", Radius = 1 }, "bodyId");
        var link = new SetSizeFormulaCommand { TargetId = round, Field = "radius", Formula = "r" };
        Assert.Null(await Code(session, link));
        Assert.Null(await Code(session, new RemoveFeatureCommand { FeatureId = round }));
        Assert.Equal(Codes.NamedSizeNotFound, await Code(session, link));
        var side = new SetSizeFormulaCommand { TargetId = box, Field = "sizeX", Formula = "10*r" };
        Assert.Null(await Code(session, side));
        Assert.Null(await Code(session, new RemoveBodyCommand { BodyId = round }));
        Assert.Equal(Codes.NamedSizeNotFound, await Code(session, side));
        Assert.Empty((await Sizes(session)).Links);
    }

    // SIZE-14, and the last answer of SIZE-9: a replay applies the number of the log, also when the formula gives another one here.
    [Fact]
    public async Task A_file_keeps_its_numbers_and_the_link_says_that_it_does_not_follow()
    {
        var path = Path.Combine(_folder, "sizes" + DocumentFile.Extension);
        var (session, _, _, second) = await Four(path);
        Assert.Null(await Code(session, Box(second, 1, 3.2, 1)));
        session.Close();
        var text = File.ReadAllText(path);
        var at = text.LastIndexOf("3.2", StringComparison.Ordinal);
        File.WriteAllText(path, text[..at] + "3.3" + text[(at + 3)..]);

        var opened = NewSession();
        await DocumentFile.Open(opened, path);
        var link = Assert.Single((await Sizes(opened)).Links, link => link.TargetId == second);
        Assert.Equal((3.3, 3.2, false), (link.Present, link.Value, link.Follows));
        Assert.Equal(3.3, (await opened.Query<MassProperties>(new GetMassPropertiesQuery { BodyId = second })).Result!.Volume, 12);
        Assert.Equal(3, (await Sizes(opened)).Links.Count(other => other.Follows));
        opened.Close();
    }

    [Fact]
    public async Task A_name_or_a_formula_that_is_not_good_is_refused()
    {
        var session = NewSession();
        const string pow = "4294967296*4294967296*4294967296*4294967296";
        (Command Command, string? Code)[] cases =
        [
            (New("p", pow, "number"), null), (New("q", "p*p", "number"), null),
            (New("r", "q*q", "number"), (string?)Answer(15, "first", "code")), (New("r", "(q-1)*(q+1)", "number"), null),
            (New("s", new string('1', 65)), (string?)Answer(15, "65 characters", "code")),
            (New("P", "1"), Codes.NamedSizeName), (New("é", "1"), null), (New("E\u0301", "1"), Codes.NamedSizeName),
            (New(" ", "1"), Codes.NamedSizeName), (New("a}", "1"), Codes.NamedSizeName), (New(new string('a', 33), "1"), Codes.NamedSizeName),
            (New("s", "s+1"), Codes.NamedSizeCircle), (New("s", "p"), Codes.NamedSizeUnit), (New("t", "1", "area"), Codes.NamedSizeUnit),
            (new SetNamedSizeCommand { NamedSizeId = Guid.NewGuid(), SizeName = "s", Formula = "1" }, Codes.NamedSizeNotFound),
        ];
        foreach (var (command, code) in cases)
            Assert.Equal((command.ToString(), code), (command.ToString(), await Code(session, command)));

        for (var size = (await Sizes(session)).Sizes.Count; size < 200; size++)
            await session.Apply(New("n" + size, "1"));
        Assert.Equal((string?)Answer(15, "201 sizes", "code"), await Code(session, New("last", "1")));
        Assert.Equal(200, (await Sizes(session)).Sizes.Count);
    }
}
