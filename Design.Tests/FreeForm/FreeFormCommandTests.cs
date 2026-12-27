using System.Collections.Immutable;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Determinism;
using Design.Core.Features;
using Design.Core.FreeForm;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Mechanics;
using Design.Tests.Making;

namespace Design.Tests.FreeForm;

// ADR-0879 (row B9.3): a box or a cylinder becomes free, a person pulls its points and creases its edges, through a real session.
public sealed class FreeFormCommandTests : IDisposable
{
    private readonly ManifoldGeometryBackend _backend = new();
    private readonly DesignKit _kit;
    private readonly DocumentSession _session;

    public FreeFormCommandTests() => _session = new(_kit = DesignHosting.CreateDefault(_backend));

    public void Dispose() => _backend.Dispose();

    // The box of the lamp, its middle at the origin: 2 x 2 x 2 cells, and point 15 is the middle of its side +y.
    private static CreateBoxCommand Lamp => new() { SizeX = 106.4, SizeY = 66.4, SizeZ = 37.32 };

    [Fact]
    public async Task A_side_is_pulled_then_the_box_gets_a_new_length()
    {
        var (c7, c15) = (Case("C7"), Case("C15"));
        var body = await Free(Lamp, 2, 2, 2);
        var before = Volume(Skin(body));
        await Applied(Pull(body, "15", dy: 18));

        var skin = Skin(body);
        var y = OnAxis(skin, place => place.Y).Y;
        c7.Is("movement of the skin at the point", y - Lamp.SizeY / 2);
        c7.Is("skin at the point, y", y);
        c7.Is("level", (double)skin.Level);
        c7.Is("triangles", (double)skin.Triangles.Count / 3);
        c7.Is("e", skin.Error);
        c7.Is("added volume", Volume(skin) - before);
        c7.Is("volume of the box before", before - Voids(100));
        c7.Is("volume of the box after", Volume(skin) - Voids(100));
        c7.Whole();

        await Applied(new SetBoxSizeCommand { BoxId = body, SizeX = 146.4, SizeY = Lamp.SizeY, SizeZ = Lamp.SizeZ });
        skin = Skin(body);
        var point = skin.Points.Where(place => place.Y > 41).MinBy(place => Math.Abs(place.X) + Math.Abs(place.Z));
        c15.Is("skin at the point, y", point.Y);
        c15.Is("skin at the point, x from the middle of the length", point.X);
        c15.Is("level", (double)skin.Level);
        c15.Is("volume of F", Volume(skin));
        c15.Is("volume of the voids", Voids(140));
        c15.Is("volume of the part", Volume(skin) - Voids(140));
        var hash = Hash();
        await Applied(new UndoCommand());
        Assert.NotEqual(hash, Hash());
        await Applied(new RedoCommand());
        c15.Is("undo then redo gives the same hash", hash == Hash() ? "yes" : "no");
        c15.Whole();
    }

    [Fact]
    public async Task A_pull_with_a_mirror_moves_both_sides_outward()
    {
        var c32 = Case("C32");
        var body = await Free(Lamp, 2, 2, 2);
        var start = Points(await ReadCage(body));
        var before = Volume(Skin(body));
        await Applied(Pull(body, "15", dy: 18, mirror: "y"));
        var skin = Skin(body);
        c32.Is("side +y: movement of the skin", OnAxis(skin, place => place.Y).Y - Lamp.SizeY / 2);
        c32.Is("side -y: movement of the skin", -OnAxis(skin, place => -place.Y).Y - Lamp.SizeY / 2);
        c32.Is("level", (double)skin.Level);
        c32.Is("added volume", Volume(skin) - before);

        var top = Enumerable.Range(0, start.Length).Single(i => start[i] is { X: 0, Y: 0 } && start[i].Z == Lamp.SizeZ / 2);
        await Applied(Pull(body, $"{top}", dy: 5, mirror: "y"));
        c32.Is("a pull of 5 along y on the middle point of the top: movement of the point along y", Points(await ReadCage(body))[top].Y);
        c32.Whole();
    }

    [Fact]
    public async Task The_end_of_a_cylinder_moves_and_its_rim_stays()
    {
        var c31 = Case("C31");
        var body = await Free(new CreateCylinderCommand { Radius = 20, Height = 120 }, 16, 0, 6);
        var (start, places) = (Skin(body), Points(await ReadCage(body)));
        c31.Is("points of the cage", (double)places.Length);
        var end = Enumerable.Range(0, places.Length).Single(i => places[i] is { X: 0, Y: 0, Z: 60 });
        await Applied(Pull(body, $"{end}", dz: 9));
        var skin = Skin(body);
        c31.Is("movement of the skin at the point", OnAxis(skin, place => place.Z).Z - 60);
        // The rim is the outer ring of the end. Each of its places before the pull is still a place of the skin.
        var radius = start.Points.Max(place => place.X);
        var rim = start.Points.Where(place => place.Z > 59.999 && Math.Sqrt(place.X * place.X + place.Y * place.Y) > 0.999 * radius).ToList();
        Assert.True(rim.Count >= 16);
        c31.Is("largest movement of the rim", rim.Max(old => skin.Points.Min(place => (place - old).Length())));
        c31.Whole();
    }

    [Fact]
    public async Task A_crease_gives_the_radius_and_a_round_before_it_is_refused()
    {
        var c35 = Case("C35");
        var block = Output(await Applied(Lamp));
        await Applied(new RoundEdgesCommand { BodyId = block, Edges = $"face:{block}:+x,face:{block}:+y", Radius = 3 });
        var refused = await _session.Apply(new FreeBaseCommand { FeatureId = block, CellsX = 2, CellsY = 2, CellsZ = 2 });
        c35.Is("the command FreeBase", refused.Error?.Code == DiagnosticCodes.FreeUnsupported ? "refused" : "done");
        // A refusal leaves the block as it was, so its rounds cannot stay in the voids of a free form.
        c35.Is("the rounds of 3 mm stay in the voids", FeatureList.Of(_kit.Document).Creator(block) is FreedBase ? "yes" : "no");

        var body = await Free(Lamp, 2, 2, 2);
        var cage = await ReadCage(body);
        var upright = cage.Edges.Where(edge => cage.Points[edge.From].Z != cage.Points[edge.To].Z && edge.Crease == Cage.Sharp).ToList();
        await Applied(new SetCageCreaseCommand { FeatureId = body, Edges = string.Join(',', upright.Select(edge => $"{edge.From}:{edge.To}")), Crease = 3 });
        var form = ((FreedBase)FeatureList.Of(_kit.Document).Creator(body)!).Form;
        var button = Enumerable.Range(0, 5).MinBy(crease => Math.Abs(Radius(Lamp, crease) - 3));
        c35.Is("Pli of the button", (double)button);
        c35.Is("measured radius of this Pli", Radius(Lamp, button));
        var cells = new CreateBoxCommand { SizeX = 2, SizeY = 2, SizeZ = 2 };
        for (var crease = 0; crease < 5; crease++)
            c35.Is($"two equal cells of length 1 at 90 degrees, Pli {crease}: radius", Radius(cells, crease));
        c35.Is("two equal cells of length 1 at 90 degrees, Vif: radius", Radius(cells, Cage.Sharp));
        c35.Whole();

        // The distance from the old edge to the limit skin at half height, as the radius of a round that has this distance.
        double Radius(CreateBoxCommand box, int crease)
        {
            var grid = form.Grid(box).Grid!;
            var creased = form with { Creases = form.Creases.ToImmutableSortedDictionary(item => item.Key, _ => crease) };
            var edge = new Vector3D(box.SizeX / 2, box.SizeY / 2, 0);
            var places = FreeSkin.Places([new Cage(creased.Points(grid), grid.Faces, creased.AllCreases(grid)).Net], 6);
            return places.Where(place => Math.Abs(place.Z) < 1e-9).Min(place => (place - edge).Length()) / (Math.Sqrt(2) - 1);
        }
    }

    // Each line: the command on the free cube of 10 mm (points 0 to 25, 22 on its side +y or +z), and the code of its refusal. A refusal leaves the document.
    [Fact]
    public async Task A_bad_cage_or_a_bad_name_is_refused_with_its_reason()
    {
        static CreateBoxCommand Cube() => new() { SizeX = 10, SizeY = 10, SizeZ = 10 };
        var free = await Free(Cube(), 2, 2, 2);
        var plain = await Free(Cube(), 1, 1, 1);
        var box = Output(await Applied(Cube()));
        var cone = Output(await Applied(new CreateConeCommand { Radius = 5, Height = 10 }));
        var used = Output(await Applied(Cube()));
        await Applied(new TranslateCommand { BodyId = used, Dx = 1, Dy = 0, Dz = 0 });
        SetCageCreaseCommand Crease(string edges, long crease) => new() { FeatureId = free, Edges = edges, Crease = crease };
        FreeBaseCommand Cells(Guid body, long count) => new() { FeatureId = body, CellsX = count, CellsY = count, CellsZ = count };
        (Command Command, string Code)[] table =
        [
            (Pull(free, "22", dz: -20), DiagnosticCodes.CageInvalid), // It crosses itself.
            (Pull(plain, "4,5,6,7", dz: -20), DiagnosticCodes.CageInvalid), // It points inward, and it does not cross itself.
            (Pull(free, "22", dz: double.NaN), DiagnosticCodes.CageInvalid),
            (Pull(free, "22", dz: 1e9), DiagnosticCodes.CageInvalid),
            (Pull(free, "", dz: 1), DiagnosticCodes.CageInvalid),
            (Pull(free, "1,x", dz: 1), DiagnosticCodes.CageInvalid),
            (Pull(free, "22", dz: 1, mirror: "q"), DiagnosticCodes.CageInvalid),
            (Pull(free, "26", dz: 1), DiagnosticCodes.CageItemNotFound),
            (Pull(free, "-1", dz: 1), DiagnosticCodes.CageInvalid),
            (Pull(box, "22", dz: 1), DiagnosticCodes.FeatureNotFound),
            (Crease("0:1", 5), DiagnosticCodes.CageInvalid),
            (Crease("0:1", (1L << 32) + 2), DiagnosticCodes.CageInvalid),
            (Crease("01", 2), DiagnosticCodes.CageInvalid),
            (Crease("0:22", 2), DiagnosticCodes.CageItemNotFound),
            (Cells(box, 0), DiagnosticCodes.CageInvalid),
            (Cells(box, 60), DiagnosticCodes.CageLimit),
            (Cells(box, (1L << 32) + 2), DiagnosticCodes.CageLimit),
            (Cells(free, 2), DiagnosticCodes.FreeUnsupported),
            (Cells(cone, 2), DiagnosticCodes.FreeUnsupported),
            (Cells(used, 2), DiagnosticCodes.FreeUnsupported),
            (new UnfreeBaseCommand { FeatureId = box }, DiagnosticCodes.FeatureNotFound),
        ];
        var before = Hash();
        foreach (var (command, code) in table)
        {
            var result = await _session.Apply(command);
            Assert.True(result.Error?.Code == code, $"{command}: {result.Error?.Code} {result.Error?.Message}");
        }
        Assert.Equal(before, Hash());
    }

    // The checks of walls, gaps, mass, making and strength come with row B9.5. Until then no answer about a free body or its instance is good.
    [Fact]
    public async Task No_check_says_good_about_a_free_body()
    {
        var free = await Free(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }, 2, 2, 2);
        var other = Output(await Applied(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        other = Output(await Applied(new TranslateCommand { BodyId = other, Dx = 0, Dy = 30, Dz = 0 }));
        var instance = Output(await Applied(new AddInstanceCommand { SourceId = free, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 50 }));
        var copy = Output(await Applied(new AddInstanceCommand { SourceId = free, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 90 }));
        copy = Output(await Applied(new MakeIndependentCommand { BodyId = copy }));
        foreach (var body in new[] { free, instance, copy })
        {
            Query[] refused =
            [
                new CheckBendingQuery { BodyId = body, HeldFeatureId = free, HeldElement = "-z", X = 0, Y = 0, Z = 5, Dx = 1, Dy = 0, Dz = 0, ForceLow = 1, ForceHigh = 2 },
                new CheckBoxHeatQuery { BodyIds = $"{body}", Watts = 1 },
                new CheckEnvelopeQuery { BodyId = body, FeatureId = other, Element = "+z" },
                new CheckAssemblyOrderQuery { BodyIds = $"{body},{other}" },
                new CheckInterferenceQuery { BodyIds = $"{body},{other}" },
                new CheckWallsAndGapsQuery { BodyIds = $"{body},{other}" },
                new GetMassPropertiesQuery { BodyId = body },
                new GetThinZonesQuery { BodyId = body },
                new GetWallRangeQuery { BodyId = body },
                new GetDistanceQuery { BodyIdA = body, BodyIdB = other },
                new GetFacesQuery { BodyId = body },
            ];
            foreach (var query in refused)
            {
                var answer = await _session.Query<object>(query);
                Assert.True(answer.Error is { } error && error.Message.Contains("free form", StringComparison.OrdinalIgnoreCase), $"{query}: {answer.Error?.Message}");
            }
            foreach (var query in new Query[] { new CheckMakingQuery { BodyIds = $"{body}" }, new CheckStanceQuery { BodyId = body }, new GetInertiaQuery { BodyId = body } })
            {
                var text = System.Text.Json.JsonSerializer.Serialize((await _session.Query<object>(query)).Result);
                Assert.DoesNotMatch("(?i)\"(good|bon)\"|\"Verdict\":3", text);
                Assert.Matches("not-verified|\"Verdict\":0", text);
            }
        }
    }

    // C3 through a session, then the saved file: the replay gives the same bits, and undo and redo change the kind of the body.
    [Fact]
    public async Task A_free_form_is_saved_replayed_undone_and_made_exact_again()
    {
        var path = Path.Combine(Path.GetTempPath(), $"b9-3-{Guid.NewGuid():N}.db");
        try
        {
            DocumentFile.Create(_session, path);
            var body = await Free(Lamp, 2, 2, 2);
            var skin = Skin(body);
            Assert.Equal((26, 24), ((await ReadCage(body)).Points.Count, (await ReadCage(body)).Faces.Count));
            Assert.Equal((2, 263664.3072), (skin.Level, Math.Round(Volume(skin), 6)));
            await Applied(Pull(body, "22", dz: 0.1));
            await Applied(new SetCageCreaseCommand { FeatureId = body, Edges = "0:1", Crease = 2 });
            var hash = Hash();
            await Applied(new UnfreeBaseCommand { FeatureId = body });
            Assert.Equal("Box", Kind(body));
            await Applied(new UndoCommand());
            Assert.Equal((ExactSolid.FreeKind, hash), (Kind(body), Hash()));
            _session.Close();
            using var backend = new ManifoldGeometryBackend();
            var kit = DesignHosting.CreateDefault(backend);
            var opened = new DocumentSession(kit);
            await DocumentFile.Open(opened, path);
            Assert.Equal(hash, CrossPlatformProbe.State(kit.Document, backend).Hash);
            opened.Close();
        }
        finally
        {
            _session.Close();
            File.Delete(path);
        }
    }

    // A pull keeps its millimetres. The new height is too small for it, so the base has a fault and no check reads the old shape as good.
    [Fact]
    public async Task A_new_size_that_spoils_the_skin_never_passes()
    {
        var body = await Free(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }, 2, 2, 2);
        await Applied(Pull(body, "21", dz: -6));
        var result = await _session.Apply(new SetBoxSizeCommand { BoxId = body, SizeX = 10, SizeY = 10, SizeZ = 2 });
        Assert.Equal(CommandStatus.Applied, result.Status);
        var fault = _kit.Document.Bodies.Single(record => record.Handle.Id == body).Fault;
        Assert.Equal(DiagnosticCodes.FeatureSizeRebuildFailed, fault?.Code);
        Assert.Contains("crosses", fault!.Message);
        foreach (var query in new Query[] { new CheckMakingQuery { BodyIds = $"{body}" }, new GetMassPropertiesQuery { BodyId = body }, new GetWallRangeQuery { BodyId = body } })
        {
            var answer = await _session.Query<object>(query);
            Assert.True(answer.Error is not null || System.Text.Json.JsonSerializer.Serialize(answer.Result).Contains("not-verified"), $"{query}");
        }
    }

    // The new size makes a face of the cage larger than the limit. A pull and a crease then say so.
    [Fact]
    public async Task A_form_over_the_limit_refuses_a_pull_and_a_crease()
    {
        var body = await Free(new CreateCylinderCommand { Radius = 10, Height = 20 }, 8, 0, 1);
        await Applied(new SetCylinderSizeCommand { CylinderId = body, Radius = 18, Height = 20 });
        foreach (var command in new Command[] { Pull(body, "3", dz: 1), new SetCageCreaseCommand { FeatureId = body, Edges = "0:1", Crease = 2 } })
            Assert.Equal(DiagnosticCodes.CageLimit, (await _session.Apply(command)).Error?.Code);
    }

    // The body is healthy, so the reason is the free form and not a fault.
    [Fact]
    public async Task A_check_with_no_solid_names_the_free_form()
    {
        var body = await Free(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }, 2, 2, 2);
        await Applied(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
        foreach (var query in new Query[] { new CheckFitsQuery(), new CheckMakingQuery { BodyIds = $"{body}" } })
        {
            var text = System.Text.Json.JsonSerializer.Serialize((await _session.Query<object>(query)).Result);
            Assert.Contains($"\"{FitReason.FreeForm}\"", text);
            Assert.DoesNotContain(FitReason.BodyFault, text);
        }
    }

    // The second way: each pair of triangles with the exact test, on cubes with random pulls. The two ways give one answer.
    [Fact]
    public void The_check_of_the_skin_agrees_with_the_exact_test_of_each_pair()
    {
        var box = new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 };
        var random = new Random(1740);
        var good = 0;
        for (var i = 0; i < 60; i++)
        {
            var form = FreeFormRecord.Start(1, 1, 1);
            var grid = form.Grid(box).Grid!;
            for (var point = 0; point < 8; point++)
                form = form.Moved(grid, [point], new Vector3D(Pulled(), Pulled(), Pulled()), "");
            var net = new Cage(form.Points(grid), grid.Faces, form.AllCreases(grid)).Net.Refine();
            var skin = new FreeSkin(1, net.Limit(), FreeSkin.Triangulated(net), 0);
            var pieces = skin.Triangles.Chunk(3).Select(t => t.Select(index => skin.Points[index]).Select(p => Vector3R.FromDoubles(p.X, p.Y, p.Z)).ToArray()).ToArray();
            var contact = MeshSolidCheck.Contacts(MeshSolidCheck.Trees([pieces]), new NearestPoints.WorkCount(100_000), default);
            var exact = contact is null && Volume(skin) > 0;
            Assert.True(exact == (SkinCheck.Fault(skin, default) is null), $"Cube {i}: exact {exact}, check {SkinCheck.Fault(skin, default)?.Message}");
            good += exact ? 1 : 0;
        }
        Assert.InRange(good, 10, 50);

        double Pulled() => (random.NextDouble() - 0.5) * 16;
    }

    private static MakingCase Case(string id) => MakingCase.Read(id, "FreeForm");

    private static double Voids(double inner) => inner * 60 * 30 + (inner + 4.8) * 63.2 * 2.52 + (inner + 3.2) * 60 * 2.4;

    private static double Volume(FreeSkin skin) =>
        skin.Triangles.Chunk(3).Sum(t => skin.Points[t[0]].Dot(skin.Points[t[1]].Cross(skin.Points[t[2]]))) / 6;

    /// <summary>The place of the skin that is farthest along a direction. It is one place, because a pull of one point makes a dome.</summary>
    private static Vector3D OnAxis(FreeSkin skin, Func<Vector3D, double> along) => skin.Points.MaxBy(along);

    private async Task<Guid> Free(Command made, int x, int y, int z)
    {
        var body = Output(await Applied(made));
        await Applied(new FreeBaseCommand { FeatureId = body, CellsX = x, CellsY = y, CellsZ = z });
        return body;
    }

    private async Task<CommandResult> Applied(Command command)
    {
        var result = await _session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result) =>
        result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : throw new InvalidOperationException("No body.");

    private static MoveCagePointsCommand Pull(Guid body, string points, double dx = 0, double dy = 0, double dz = 0, string mirror = "") =>
        new() { FeatureId = body, Points = points, Dx = dx, Dy = dy, Dz = dz, Mirror = mirror };

    private async Task<CageInfo> ReadCage(Guid body)
    {
        var result = await _session.Query<CageInfo>(new GetCageQuery { FeatureId = body });
        return result.Result ?? throw new InvalidOperationException(result.Error?.Message);
    }

    private static Vector3D[] Points(CageInfo cage) => [.. cage.Points.Select(point => new Vector3D(point.X, point.Y, point.Z))];

    private FreeSkin Skin(Guid body) =>
        ((FreedBase)FeatureList.Of(_kit.Document).Creator(body)!).Skin().Skin!;

    private string Kind(Guid body) => _kit.Document.Bodies.Single(record => record.Handle.Id == body).Kind;

    private string Hash() => CrossPlatformProbe.State(_kit.Document, _backend).Hash;
}
