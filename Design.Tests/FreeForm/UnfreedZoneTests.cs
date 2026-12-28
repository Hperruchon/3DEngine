using System.Globalization;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Determinism;
using Design.Core.Features;
using Design.Core.FreeForm;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Mechanics;
using Design.Tests.Making;

namespace Design.Tests.FreeForm;

// Row B9.4: the cuts, holes and unions of a free form stay exact when a person pulls its skin. The measures of this page read the
// triangles of the part, and not the words of the check. Places are from the middle of the base; z of a case is from its lower face.
public sealed class UnfreedZoneTests : IDisposable
{
    private const double Up = 18.66;
    private readonly ManifoldGeometryBackend _backend = new();
    private readonly DesignKit _kit;
    private readonly DocumentSession _session;

    public UnfreedZoneTests() => _session = new(_kit = DesignHosting.CreateDefault(_backend));

    public void Dispose() => _backend.Dispose();

    [Fact]
    public async Task The_slot_of_the_lid_stays_when_its_side_is_pulled_outward()
    {
        var c8 = Case("C8");
        // The cuts come before the base becomes free. The other cases cut after it.
        var (root, part, _) = await Lamp(free: false);
        var (volume, before) = (Volume(Mesh(part)), Slot(part));
        await Applied(new FreeBaseCommand { FeatureId = root, CellsX = 2, CellsY = 2, CellsZ = 2 });
        Assert.Equal(volume, Volume(Mesh(part)), 1e-6);
        await Applied(Pull(root, "15", dy: 18));
        Assert.Equal("Free", _kit.Document.Bodies.Single(body => body.Handle.Id == part).Kind);

        var after = Slot(part);
        c8.Is("groove, side -y", after[0].Y);
        c8.Is("groove, side +y", after[1].Y);
        c8.Is("groove, floor", after[0].Z + Up);
        c8.Is("groove, roof", after[2].Z + Up);
        c8.Is("groove, end in x", after[0].X);
        var points = Mesh(part).SelectMany(triangle => triangle).ToList();
        var room = points.Where(point => Math.Abs(point.Z + Up - 2.4) < 1e-6).ToList();
        c8.Is("free room, length", room.Max(point => point.X) - room.Min(point => point.X));
        c8.Is("free room, width", room.Max(point => point.Y) - room.Min(point => point.Y));
        c8.Is("free room, height", after[0].Z - room.Max(point => point.Z));
        c8.Is("gap on each side of the lid", after[1].Y - 31.435);
        c8.Is("gap above the lid", after[2].Z + Up - 34.8);
        c8.Is("each plane above has the same bits before and after the pull", before.SequenceEqual(after) ? "yes" : "no");
        c8.Is("answer on the sides of the lid", after[1].Y - after[0].Y - 62.87 is >= 0.14 and <= 0.52 ? Zones(await Ask(part)).Distinct().Single() : "refused");
        c8.Whole();
    }

    [Fact]
    public async Task A_pull_that_opens_a_wall_is_refused_with_its_place_and_changes_nothing()
    {
        var c12 = Case("C12");
        var (root, part, _) = await Lamp();
        var hash = Hash();
        var result = await _session.Apply(Pull(root, "15", dy: -8));
        Assert.Equal(hash, Hash());
        c12.Is("answer", result.Status == CommandStatus.Applied ? "good" : "refused");
        Assert.Contains("near (", result.Error!.Message);
        c12.Is("reason", result.Error.Message.Contains("cuts into an exact", StringComparison.Ordinal) ? "zone entamée" : result.Error.Message);

        // The same pull of a base with no cut gives the skin.
        var skin = await Free(new CreateBoxCommand { SizeX = 106.4, SizeY = 66.4, SizeZ = 37.32 });
        await Applied(Pull(skin, "15", dy: -8));
        var side = Mesh(skin).Where(triangle => triangle.All(point => point.Y > 20)).ToList();
        var y = side.SelectMany(triangle => triangle).MinBy(point => Math.Abs(point.X) + Math.Abs(point.Z)).Y;
        c12.Is("skin at the point, y", y);
        c12.Is("level", (double)((FreedBase)FeatureList.Of(_kit.Document).Creator(skin)!).Skin().Skin!.Level);
        c12.Is("area that the inner face loses", side.Sum(triangle => Area(Below(triangle, point => 30 - point.Y))));
        c12.Is("wall behind the slot", Distance(side.Where(triangle => triangle.Any(point => Math.Abs(point.X) < 53))));
        c12.Is("push of the first opening", 3.2 / ((y - 33.2) / 8));
        c12.Whole("area that the inner face loses, ideal surface");
    }

    [Fact]
    public async Task An_opening_stays_open_above_a_top_that_is_pulled_up()
    {
        var c13 = Case("C13");
        var (root, part, _) = await Lamp();
        await Applied(Pull(root, "" + await At(root, new(0, 0, Up)), dz: 9));
        var mesh = Mesh(part);
        c13.Is("movement of the skin at the point", Skin(root).Points.Max(point => point.Z) - Up);
        c13.Is("level", (double)Skin(root).Level);
        c13.Is("matter of the part above z = 37.32 in the opening", Above(mesh, point => point.X < 50));
        var rim = mesh.SelectMany(triangle => triangle).Where(point => point.Z > Up + 1e-6 && Math.Abs(point.Y) < 30.001).ToList();
        c13.Is("width of the opening", rim.Max(point => point.Y) - rim.Min(point => point.Y));
        // No triangle closes the front between the sides, the floor and the roof of the groove.
        c13.Is("the groove stays open at the front", mesh.Any(triangle => Middle(triangle) is var m && Math.Abs(m.X + 53.2) < 0.01 && Math.Abs(m.Y) < 31.6
            && m.Z + Up is > 32.4 and < 34.92) ? "no" : "yes");
        c13.Whole();
    }

    [Fact]
    public async Task An_opening_stays_open_in_a_corner_that_is_pulled_out()
    {
        var c14 = Case("C14");
        var (root, part, _) = await Lamp();
        var edge = string.Join(",", await At(root, new(-53.2, -33.2, Up)), await At(root, new(-53.2, 0, Up)), await At(root, new(-53.2, 33.2, Up)));
        await Applied(Pull(root, edge, dx: -3, dz: 3));
        c14.Is("smallest x of the skin", Skin(root).Points.Min(point => point.X));
        c14.Is("largest z of the skin", Skin(root).Points.Max(point => point.Z) + Up);
        c14.Is("level", (double)Skin(root).Level);
        c14.Is("matter of the part in the region", Above(Mesh(part), point => point.X < -53.2));
        c14.Whole();
    }

    [Fact]
    public async Task Kept_matter_gives_the_thickness_behind_the_slot()
    {
        var c16 = Case("C16");
        var (root, part, groove) = await Lamp();
        await Applied(Pull(root, "15", dy: -2.5));
        var (slot, before) = (Slot(part), Hash());
        foreach (var (name, thickness) in new[] { ("thickness 1.6: ", 1.6), ("thickness 1.2: ", 1.2) })
        {
            // The application gives the ledge before the person accepts, and the question changes nothing.
            before = Hash();
            var tried = (await Ask(part, groove, thickness: thickness)).Zones.Single(zone => zone.StepId == groove);
            Assert.Equal(before, Hash());
            Assert.Equal(1.6, tried.WallBefore!.Value, 1e-9);
            await Applied(new KeepMatterCommand { FeatureId = root, StepId = groove, Thickness = thickness });
            var after = (await Ask(part)).Zones.Single(zone => zone.StepId == groove);
            Assert.Equal((tried.Ledge, thickness), (after.Ledge, after.Thickness));
            var mesh = Mesh(part);
            var bump = mesh.Where(triangle => triangle.All(point => point.Y > 31.7)).ToList();
            c16.Is(name + "plane of the kept matter, y", bump.Where(t => t.Max(point => point.Y) - t.Min(point => point.Y) < 1e-9).GroupBy(t => Math.Round(t[0].Y, 9)).MaxBy(flat => flat.Sum(t => (t[1] - t[0]).Cross(t[2] - t[0]).Length()))!.Key);
            c16.Is(name + "wall behind the slot", Distance(bump));
            c16.Is(name + "ledge", after.Ledge);
            c16.Is(name + "answer", Distance(bump) >= 1.2 - 1e-9 ? after.Answer : "refused");
        }
        c16.Is("the groove is whole", slot.SequenceEqual(Slot(part)) ? "yes" : "no");
        c16.Whole();

        await Applied(new KeepMatterCommand { FeatureId = root, StepId = groove, Thickness = 0 });
        Assert.Equal(0, (await Ask(part)).Zones.Single(zone => zone.StepId == groove).Thickness);
    }

    [Fact]
    public async Task A_shorter_hole_says_its_useful_depth()
    {
        var c33 = Case("C33");
        var root = await Free(new CreateBoxCommand { SizeX = 106.4, SizeY = 66.4, SizeZ = 37.32 });
        var part = Output(await Applied(new HoleCommand { BodyId = root, FeatureId = root, Element = "+y", X = 0, Y = 33.2, Z = 0, Diameter = 8, Depth = 10 }));
        Assert.Equal("good", Zones(await Ask(part)).Single());
        var pulled = await Applied(Pull(root, "15", dy: -2));
        Assert.Contains(pulled.Diagnostics, warning => warning.Code == DiagnosticCodes.FreeFaceGone);
        var zone = (await Ask(part)).Zones.Single();
        c33.Is("level", (double)Skin(root).Level);
        c33.Is("useful depth", zone.UsefulDepth);
        c33.Is("answer", zone.Answer);
        c33.Is("missing value", zone.Reason == "useful-depth" ? "profondeur utile" : zone.Reason);
        c33.Is("answer when the person types 9", Zones(await Ask(part, zone.StepId, depth: 9)).Single());
        c33.Is("answer when the person types 9.5", Zones(await Ask(part, zone.StepId, depth: 9.5)).Single());
        c33.Whole();
    }

    // The review found these inputs. The true depth is the lowest point of the top line less the highest point of the bottom line, measured on the mesh.
    // The floor of a pocket is an exact end, 14 above the bottom. A plug in the middle of the cut closes it, so no depth is known.
    [Fact]
    public async Task A_depth_is_never_larger_than_the_true_one()
    {
        foreach (var (shape, top, bottom, truth) in new (string, double, double, double?)[]
        {
            ("hole", -13, 0, 4.237), ("hole", -16, 0, 2.907), ("hole", -20, 0, 1.134), ("hole", 0, 13, 4.237), ("hole", -13, 4, 2.464), ("hole", -8, 0, 6.454),
            ("plug", 0, 0, null), ("plug", -6, 0, null),
            ("cut, pocket", 0, 0, 14), ("pocket, cut", 0, 0, 14), ("cut, pocket", 0, 13, double.NaN), ("pocket, cut", 0, 13, double.NaN),
        })
        {
            using var plate = new UnfreedZoneTests();
            var half = shape == "hole" ? 5.0 : 10;
            var root = await plate.Free(new CreateBoxCommand { SizeX = 100, SizeY = 100, SizeZ = 2 * half });
            var part = root;
            if (shape == "hole")
                part = Output(await plate.Applied(new HoleCommand { BodyId = root, FeatureId = root, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = 4 }));
            foreach (var step in shape == "hole" ? [] : shape.Split(", "))
                part = step == "pocket" ? await plate.Cut(part, new(-6, -6, 4 + Up), new(6, 6, 12 + Up)) : await plate.Cut(part, new(-3, -3, -12 + Up), new(3, 3, 12 + Up));
            if (shape == "plug")
                part = Output(await plate.Applied(new UnionCommand { FirstBodyId = part, SecondBodyId = Output(await plate.Applied(new CreateBoxCommand { SizeX = 8, SizeY = 8, SizeZ = 4 })) }));
            if (top != 0)
                await plate.Applied(Pull(root, (await plate.At(root, new(0, 0, half))).ToString(), dz: top));
            if (bottom != 0)
                await plate.Applied(Pull(root, (await plate.At(root, new(0, 0, -half))).ToString(), dz: bottom));
            var zone = (await plate.Ask(part)).Zones[shape == "pocket, cut" ? 1 : 0];
            // The rim of the cut: the points of its walls that the skin outside it also has.
            static double Across(Vector3D point) => Math.Max(Math.Abs(point.X), Math.Abs(point.Y));
            async Task<string> Typed(double depth) => (await plate.Ask(part, zone.StepId, depth)).Zones.Single(other => other.StepId == zone.StepId) is var typed ? typed.Reason ?? typed.Answer : "";
            if (truth is not { } known)
            {
                Assert.Null(zone.UsefulDepth);
                Assert.Equal("unknown-depth", await Typed(15));
                continue;
            }

            if (double.IsNaN(known))
                known = 4 - plate.Mesh(part).Where(triangle => triangle.Any(point => Across(point) > 3.001)).SelectMany(triangle => triangle)
                    .Where(point => Across(point) < 3.001 && point.Z < 3.999).Max(point => point.Z);
            Assert.Equal(known == 14 ? "good" : "depends", zone.Answer);
            Assert.InRange(zone.UsefulDepth!.Value, known - 0.001, known + 0.001);
            Assert.Equal("refused", await Typed(known + 0.01));
            Assert.Equal("good", await Typed(known - 0.01));
        }
    }

    // The judge: random cuts and pulls. The free base without its cuts, in a second document, says which points of each wall still lie in matter.
    // A word "good" with a lost point is a false answer.
    // In these three pulls a wall loses matter: one answer has no depth, one is refused, and one has a depth. The seeds 1 to 60 gave no false word.
    [Fact]
    public async Task No_random_pull_gives_a_word_that_the_free_base_alone_denies()
    {
        foreach (var seed in new[] { 23, 25, 29 })
            await Judge(new Random(seed), seed);
    }

    private static async Task Judge(Random random, int seed)
    {
        using var cut = new UnfreedZoneTests();
        using var alone = new UnfreedZoneTests();
        double[] half = [.. Enumerable.Range(0, 3).Select(_ => random.Next(10, 31) + 0.2)];
        var box = new CreateBoxCommand { SizeX = 2 * half[0], SizeY = 2 * half[1], SizeZ = 2 * half[2] };
        var (root, bare) = (await cut.Free(box), await alone.Free(box));
        var part = root;
        var cuts = new List<(double[] Low, double[] High, Guid Step)>();
        for (var i = random.Next(1, 4); i > 0; i--)
        {
            var (low, high) = (new double[3], new double[3]);
            for (var a = 0; a < 3; a++)
            {
                var ends = new[] { random.Next(-9, 10), random.Next(-9, 10) }.Order().ToArray();
                (low[a], high[a]) = (ends[0] * half[a] / 10.5, (ends[1] + 0.7) * half[a] / 10.5);
                if (random.Next(4) == 0)
                    low[a] = -half[a];
                if (random.Next(4) == 0)
                    high[a] = half[a];
            }

            if (Enumerable.Range(0, 3).All(a => low[a] == -half[a] && high[a] == half[a]))
                continue;
            var tool = Output(await cut.Applied(new CreateBoxCommand { SizeX = high[0] - low[0], SizeY = high[1] - low[1], SizeZ = high[2] - low[2] }));
            tool = Output(await cut.Applied(new TranslateCommand { BodyId = tool, Dx = (low[0] + high[0]) / 2, Dy = (low[1] + high[1]) / 2, Dz = (low[2] + high[2]) / 2 }));
            var made = await cut._session.Apply(new SubtractCommand { MinuendBodyId = part, SubtrahendBodyId = tool });
            if (made.Status != CommandStatus.Applied)
                return;
            part = Output(made);
            cuts.Add((low, high, part));
        }

        var pull = Pull(root, random.Next(26).ToString(CultureInfo.InvariantCulture), random.Next(-8, 9), random.Next(-8, 9), random.Next(-8, 9));
        var pulled = await cut._session.Apply(pull);
        if (pulled.Status != CommandStatus.Applied)
            return;
        await alone.Applied(pull with { FeatureId = bare });
        var (skin, mesh) = (alone.Mesh(bare), cut.Mesh(part));
        var zones = (await cut.Ask(part)).Zones;
        foreach (var (low, high, step) in cuts)
        {
            var zone = zones.Single(one => one.StepId == step);
            var lost = false;
            for (var side = 0; side < 6; side++)
            {
                var (axis, up) = (side / 2, side % 2 == 1);
                var place = up ? high[axis] : low[axis];
                if (Math.Abs(place) == half[axis])
                    continue;
                for (var k = 0; k < 144; k++)
                {
                    var point = new double[3];
                    var (b, c) = ((axis + 1) % 3, (axis + 2) % 3);
                    (point[axis], point[b], point[c]) = (place + (up ? 1e-5 : -1e-5), At(low[b], high[b], k / 12), At(low[c], high[c], k % 12));
                    if (cuts.Any(other => Enumerable.Range(0, 3).All(a => point[a] > other.Low[a] - 1e-3 && point[a] < other.High[a] + 1e-3) && other.Step != step))
                        continue;
                    var spot = new Vector3D(point[0], point[1], point[2]);
                    lost |= !Inside(skin, spot);
                    Assert.True(Inside(skin, spot) == Inside(mesh, spot), $"seed {seed}: the matter at {spot} is not that of the free base");
                }

                static double At(double from, double to, int i) => from + 0.01 + ((to - from - 0.02) * i / 11.0);
            }

            Assert.False(lost && zone.Answer == "good", $"seed {seed}: a wall is lost and the answer is good, depth {zone.UsefulDepth}");
        }
    }

    /// <summary>The number of times that a slanted line from the point goes through the mesh is odd.</summary>
    private static bool Inside(List<Vector3D[]> mesh, Vector3D point)
    {
        var way = new Vector3D(0.5377, 0.2113, 0.8161);
        var count = 0;
        foreach (var t in mesh)
        {
            var (a, b, c) = (t[0] - point, t[1] - point, t[2] - point);
            var (u, v, w) = (way.Dot(b.Cross(c)), way.Dot(c.Cross(a)), way.Dot(a.Cross(b)));
            if ((u > 0 && v > 0 && w > 0) || (u < 0 && v < 0 && w < 0))
                count += a.Dot(b.Cross(c)) / (u + v + w) > 0 ? 1 : 0;
        }

        return count % 2 == 1;
    }

    private static MakingCase Case(string id) => MakingCase.Read(id, "FreeForm");

    /// <summary>The box of the lamp with its room, its groove and the opening above its lid.</summary>
    private async Task<(Guid Root, Guid Part, Guid Groove)> Lamp(bool free = true)
    {
        var box = new CreateBoxCommand { SizeX = 106.4, SizeY = 66.4, SizeZ = 37.32 };
        var root = free ? await Free(box) : Output(await Applied(box));
        var room = await Cut(root, new(-50, -30, 2.4), new(50, 30, 32.4));
        var groove = await Cut(room, new(-53.2, -31.6, 32.4), new(51.6, 31.6, 34.92));
        return (root, await Cut(groove, new(-53.2, -30, 34.92), new(50, 30, 37.32)), groove);
    }

    private async Task<Guid> Cut(Guid body, Vector3D low, Vector3D high)
    {
        var (size, middle) = (high - low, (low + high) * 0.5);
        var tool = Output(await Applied(new CreateBoxCommand { SizeX = size.X, SizeY = size.Y, SizeZ = size.Z }));
        tool = Output(await Applied(new TranslateCommand { BodyId = tool, Dx = middle.X, Dy = middle.Y, Dz = middle.Z - Up }));
        return Output(await Applied(new SubtractCommand { MinuendBodyId = body, SubtrahendBodyId = tool }));
    }

    private async Task<Guid> Free(Command made)
    {
        var body = Output(await Applied(made));
        await Applied(new FreeBaseCommand { FeatureId = body, CellsX = 2, CellsY = 2, CellsZ = 2 });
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

    private static MoveCagePointsCommand Pull(Guid body, string points, double dx = 0, double dy = 0, double dz = 0) =>
        new() { FeatureId = body, Points = points, Dx = dx, Dy = dy, Dz = dz };

    private async Task<int> At(Guid root, Vector3D place)
    {
        var cage = await _session.Query<CageInfo>(new GetCageQuery { FeatureId = root });
        return cage.Result!.Points.Select((point, index) => (Far: (new Vector3D(point.X, point.Y, point.Z) - place).Length(), index)).Single(point => point.Far < 1e-9).index;
    }

    private async Task<UnfreedZonesInfo> Ask(Guid part, Guid? step = null, double? depth = null, double? thickness = null)
    {
        var result = await _session.Query<UnfreedZonesInfo>(new GetUnfreedZonesQuery { BodyId = part, StepId = step, Depth = depth, Thickness = thickness });
        return result.Result ?? throw new InvalidOperationException(result.Error?.Message);
    }

    private static IEnumerable<string> Zones(UnfreedZonesInfo info) => info.Zones.Select(zone => zone.Answer);

    private FreeSkin Skin(Guid root) => ((FreedBase)FeatureList.Of(_kit.Document).Creator(root)!).Skin().Skin!;

    private string Hash() => CrossPlatformProbe.State(_kit.Document, _backend).Hash;

    private List<Vector3D[]> Mesh(Guid body)
    {
        var mesh = _backend.Tessellate(new BodyHandle(_kit.Document.Bodies.Single(record => record.Handle.Id == body).GeometryKey));
        return [.. mesh.Indices.Select(i => new Vector3D(mesh.Positions[3 * i], mesh.Positions[(3 * i) + 1], mesh.Positions[(3 * i) + 2])).Chunk(3)];
    }

    /// <summary>The two lower inner corners and one upper inner corner of the groove, with the bits of the mesh.</summary>
    private Vector3D[] Slot(Guid part)
    {
        var points = Mesh(part).SelectMany(triangle => triangle).ToList();
        return [.. new Vector3D[] { new(51.6, -31.6, 32.4 - Up), new(51.6, 31.6, 32.4 - Up), new(51.6, 31.6, 34.92 - Up) }
            .Select(corner => points.MinBy(point => (point - corner).Length()))];
    }

    private static double Volume(IEnumerable<Vector3D[]> mesh) => mesh.Sum(t => t[0].Dot(t[1].Cross(t[2]))) / 6;

    private static Vector3D Middle(Vector3D[] t) => (t[0] + t[1] + t[2]) * (1 / 3.0);

    /// <summary>The matter above the lower plane of a region with |y| below 30, from the prisms under its triangles.</summary>
    private static double Above(IEnumerable<Vector3D[]> mesh, Func<Vector3D, bool> region) => Math.Abs(mesh.Where(t => Middle(t) is var m
        && m.Z > Up + 1e-9 && Math.Abs(m.Y) < 30 - 1e-9 && region(new(m.X + 1e-9, m.Y, m.Z)))
        .Sum(t => (t[1] - t[0]).Cross(t[2] - t[0]).Z / 2 * (Middle(t).Z - Up)));

    /// <summary>The part of a triangle on which a linear function is positive, then inside the inner face of the case C12.</summary>
    private static List<Vector3D> Below(Vector3D[] triangle, Func<Vector3D, double> over)
    {
        List<Vector3D> shape = [.. triangle];
        foreach (var side in new[] { over, point => 50 - point.X, point => 50 + point.X, point => point.Z + Up - 2.4, point => 32.4 - point.Z - Up })
        {
            var cut = new List<Vector3D>();
            for (var i = 0; i < shape.Count; i++)
            {
                var (from, to) = (shape[i], shape[(i + 1) % shape.Count]);
                var (a, b) = (side(from), side(to));
                if (a >= 0)
                    cut.Add(from);
                if (a * b < 0)
                    cut.Add(from + ((to - from) * (a / (a - b))));
            }
            shape = cut;
        }
        return shape;
    }

    private static double Area(List<Vector3D> shape) =>
        Math.Abs(shape.Select((point, i) => (point.X * shape[(i + 1) % shape.Count].Z) - (shape[(i + 1) % shape.Count].X * point.Z)).Sum()) / 2;

    /// <summary>The distance from the edge y = 31.6, z = 32.4 of the groove, which is a line along x, to the edges of the triangles.</summary>
    private static double Distance(IEnumerable<Vector3D[]> mesh) => mesh.SelectMany(t => new[] { (t[0], t[1]), (t[1], t[2]), (t[2], t[0]) }).Min(edge =>
    {
        var (from, way) = (new Vector3D(0, edge.Item1.Y - 31.6, edge.Item1.Z + Up - 32.4), new Vector3D(0, edge.Item2.Y - edge.Item1.Y, edge.Item2.Z - edge.Item1.Z));
        var length = way.Dot(way);
        return (from + (way * (length == 0 ? 0 : Math.Clamp(-from.Dot(way) / length, 0, 1)))).Length();
    });
}
