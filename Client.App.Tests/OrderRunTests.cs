using System.Globalization;
using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;

namespace Client.App.Tests;

// Row B2.9 (TASK-0676): a clear order changes the size that it names, one time, or it changes nothing. The judge measures the whole part with
// the kernel: it does not read the list of the sizes.
[Collection(DearImGui.Collection)]
public sealed class OrderRunTests : IDisposable
{
    private readonly LocalSessionHost _host = new(new ManifoldGeometryBackend());
    private readonly SessionSketches _sketches;
    private readonly BodyActions _actions;
    private readonly CommandField _field;
    private readonly OrderRun _run;
    private string? _told;
    private readonly IDisposable _taken;
    private int _ends;

    public OrderRunTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
        var steps = new StepTexts();
        steps.Seed(Array.Empty<string>());
        _taken = _host.Subscribe(steps.Take);
        (_sketches, _actions, _field) = (new SessionSketches(_host), new BodyActions(_host.Session), new CommandField(WindowTexts.Of(CultureInfo.CurrentUICulture)));
        _run = new OrderRun(_host, _actions, new SketchActions(_host.Session), _sketches, steps, _field, () => _ends++, text => _told = text);
    }

    public void Dispose()
    {
        _taken.Dispose();
        _sketches.Dispose();
        _host.Dispose();
    }

    private IReadOnlyList<LiveBody> Live => _host.Session.Read((document, _) => (IReadOnlyList<LiveBody>)[.. document.Bodies.Select(body => new LiveBody(body.Handle.Id, "Part", body.Name, body.Visible, body.Fault))]).GetAwaiter().GetResult();

    private int Count => _host.Session.Read((document, _) => document.Log.Count).GetAwaiter().GetResult();

    private string? Say(string text)
    {
        _run.Run(text, Live);
        return _field.Answer?.Text.Replace('\u00a0', ' ');
    }

    private async Task<Guid> Send(Command command, string key = "bodyId")
    {
        var result = await _host.Session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, result.Error?.Message);
        return result.Outputs.TryGet<Guid>(key, out var id) ? id : result.CommandId;
    }

    private async Task<Guid> Box(string name, double x, double y, double z)
    {
        var body = await Send(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z });
        await Send(new RenameBodyCommand { BodyId = body, NewName = name });
        return body;
    }

    private async Task<double[]> Extents(Guid body)
    {
        var box = (Aabb)(await _host.Session.Query<object>(new GetBoundingBoxQuery { BodyId = body })).Result!;
        return [box.MaxX - box.MinX, box.MaxY - box.MinY, box.MaxZ - box.MinZ];
    }

    private async Task Measures(Guid body, params double[] sizes) => Assert.Equal(sizes, await Extents(body));

    private static bool Near(double[] one, double[] other) => one.Zip(other).All(pair => Math.Abs(pair.First - pair.Second) < 1e-6 * Math.Max(1, pair.First));

    [Fact]
    public async Task The_Orders_Of_The_Plan_Work_And_One_Undo_Takes_One_Back()
    {
        var part = await Box("Socle", 100, 60, 30);
        await Box("Couvercle", 80, 50, 5);
        Assert.Equal("Socle : largeur de 100 à 120 mm", Say("socle plus large"));
        Assert.True(_field.Answer!.Again);
        await Measures(part, 120, 60, 30);
        Assert.Null(_actions.Undo());
        await Measures(part, 100, 60, 30);
        _run.Refresh();
        Assert.Null(_field.Answer);
        _run.Again(1.5);
        await Measures(part, 100, 60, 30);

        _actions.Select(part);
        Assert.Equal("Socle : largeur de 100 à 140 mm", Say("de 100 à 140 mm"));
        await Measures(part, 140, 60, 30);
        _run.Again(0.5);
        await Measures(part, 120, 60, 30);
        _run.Again(1.5);
        await Measures(part, 130, 60, 30);
        _run.Refresh();
        Assert.NotNull(_field.Answer);
        Assert.Equal(4, _ends);
    }

    // Each text that is not clear changes nothing.
    [Theory]
    [InlineData("ne pas socle plus large", "Aucune pièce ne porte ce nom.")]
    [InlineData("socle et couvercle plus larges", "Aucune pièce ne porte ce nom.")]
    [InlineData("plus large", "Touche une pièce, ou écris son nom.")]
    [InlineData("socle à 40", "Laquelle ?")]
    [InlineData("plaque plus large", "Laquelle ?")]
    [InlineData("socle plus long", "Laquelle ?")]
    [InlineData("socle de 77 à 80", "Socle n’a aucune taille de 77 mm.")]
    [InlineData("largeur du socle 0", "Une taille doit être plus grande que zéro.")]
    [InlineData("largeur du socle 100", "C’est déjà cette taille.")]
    [InlineData("fais une boîte", "L’assistant n’est pas relié.")]
    [InlineData("vis plus haute", "Laquelle ?")]
    public async Task An_Order_That_Is_Not_Clear_Changes_Nothing(string text, string answer)
    {
        await Box("Socle", 100, 60, 30);
        await Box("Plaque 1", 80, 50, 5);
        await Box("Plaque 2", 80, 50, 5);
        await Box("Vis", 5, 5, 20);
        await Box("Vis", 9, 9, 4);
        var count = Count;
        Assert.Equal(answer, Say(text));
        Assert.Equal(count, Count);
        Assert.Equal(0, _ends);
    }

    // A choice of « Laquelle ? » changes the size of its line. After an other change of the design it changes nothing.
    [Fact]
    public async Task A_Choice_Changes_Its_Size_And_An_Old_Choice_Changes_Nothing()
    {
        var part = await Box("Socle", 100, 60, 30);
        Say("socle plus long");
        Assert.Equal(["Socle : largeur de 100 à 120 mm", "Socle : profondeur de 60 à 72 mm", "Socle : hauteur de 30 à 36 mm"], _field.Answer!.Options.Order(StringComparer.Ordinal).Select(line => line.Replace('\u00a0', ' ')).OrderBy(line => line.Contains("hauteur") ? 2 : line.Contains("profondeur") ? 1 : 0));
        var deep = _field.Answer.Options.ToList().FindIndex(line => line.Contains("profondeur", StringComparison.Ordinal));
        _run.Choose(deep);
        await Measures(part, 100, 72, 30);
        Say("socle plus long");
        await Send(new PlaceBodyCommand { BodyId = part, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 5, Dy = 0, Dz = 0 });
        _run.Choose(deep);
        await Measures(part, 100, 72, 30);
        Assert.Empty(_field.Answer!.Options);
    }

    [Fact]
    public async Task Three_Sizes_Make_A_Box_Or_Change_The_Box_In_Hand()
    {
        Say("100 × 60 × 30");
        var part = Assert.Single(Live).Id;
        await Measures(part, 100, 60, 30);
        // A quarter turn round z: the width of the part is then the second size of the box.
        part = await Send(new RotateCommand { BodyId = part, Qw = Math.Sqrt(0.5), Qx = 0, Qy = 0, Qz = Math.Sqrt(0.5) });
        _actions.Select(part);
        Say("50 × 40 × 20");
        Assert.True(Near([50, 40, 20], await Extents(part)));
        Assert.Single(Live);
    }

    // A round part: the diameter is two times the radius. A hole makes the size of a round part not sure.
    [Fact]
    public async Task A_Round_Part_Takes_Its_Diameter()
    {
        var part = await Send(new CreateCylinderCommand { Radius = 10, Height = 40 });
        await Send(new RenameBodyCommand { BodyId = part, NewName = "Axe" });
        Assert.Equal("Axe : diamètre de 20 à 25 mm", Say("diamètre de l’axe à 25"));
        Assert.Equal(40, (await Extents(part))[2], 6);
        Assert.Equal("Axe : rayon de 12,5 à 13 mm", Say("rayon 13 "));
        await Send(new HoleCommand { BodyId = part, FeatureId = part, Element = "+z", X = 0, Y = 0, Z = 20, Diameter = 5 });
        Assert.Equal("Laquelle ?", Say("diamètre 30"));
    }

    // A copy takes the shape of its source, so one order would change two parts: the app asks first, and names them.
    [Fact]
    public async Task An_Order_That_Changes_A_Copy_Too_Asks_First()
    {
        var part = await Box("Socle", 100, 60, 30);
        var copy = await Send(new AddInstanceCommand { SourceId = part, Qw = Math.Sqrt(0.5), Qx = 0, Qy = 0, Qz = Math.Sqrt(0.5), Dx = 200, Dy = 0, Dz = 0 });
        await Send(new RenameBodyCommand { BodyId = copy, NewName = "Copie" });
        var count = Count;
        Assert.StartsWith("Cela change plusieurs pièces", Say("copie plus large"));
        Assert.StartsWith("Copie, Socle : largeur de 60 à 72 mm", Assert.Single(_field.Answer!.Options).Replace('\u00a0', ' '));
        Assert.StartsWith("Socle partage ses tailles avec Copie", Say("socle 120 x 60 x 30"));
        Assert.Equal(count, Count);
        Say("socle plus large");
        _run.Choose(0);
        await Measures(part, 120, 60, 30);
        Assert.Null(_actions.Undo());
        await Measures(part, 100, 60, 30);

        // The copy follows a later step of its source too.
        var pin = await Send(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 90 });
        var both = await Send(new UnionCommand { FirstBodyId = part, SecondBodyId = pin });
        await Send(new RenameBodyCommand { BodyId = both, NewName = "Socle" });
        Assert.StartsWith("Cela change plusieurs pièces", Say("socle de 90 à 95"));
        for (var step = 0; step < 3; step++)
            Assert.Null(_actions.Undo());

        // A copy that became independent does not follow its source: the size of the source is not its size, and the source changes alone.
        var own = await Send(new MakeIndependentCommand { BodyId = copy });
        await Send(new RenameBodyCommand { BodyId = own, NewName = "Libre" });
        count = Count;
        Assert.StartsWith("Libre", Say("libre plus large"));
        Assert.Equal(count, Count);
        Assert.Equal("Socle : largeur de 100 à 120 mm", Say("socle plus large"));
    }

    // The number can be the end of a name that no part has.
    [Fact]
    public async Task A_Number_After_The_Name_Asks_First()
    {
        await Box("Socle", 100, 60, 30);
        var count = Count;
        foreach (var text in new[] { "socle 3 plus large", "socle 3 wider", "largeur du socle 2" })
            Assert.Equal("Laquelle ?", Say(text));
        Assert.DoesNotContain("Socle", Say("socle 2 100 x 60 x 30"));
        Assert.Equal("Laquelle ?", Say("largeur du socle 2 100 mm"));
        Assert.Equal(count, Count);
        Assert.Equal("Socle : largeur de 100 à 103 mm", Say("socle 3 mm plus large"));
    }

    // Two equal sides of a sketch: the depth follows the width, so the app asks first.
    [Fact]
    public async Task A_Size_That_An_Other_Size_Follows_Asks_First()
    {
        var sketch = await Send(new CreateSketchCommand { DatumId = Design.Contracts.Sketch.Datums.XY.Id }, "sketchId");
        var points = new List<Guid>();
        foreach (var (x, y) in new[] { (0, 0), (100, 0), (100, 100), (0, 100) })
            points.Add(await Send(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId"));
        var lines = new List<Guid>();
        for (var side = 0; side < 4; side++)
        {
            lines.Add(await Send(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[side], EndPointId = points[(side + 1) % 4] }, "lineId"));
            await Send(new AddSketchConstraintCommand { SketchId = sketch, Kind = side % 2 == 0 ? "horizontal" : "vertical", First = lines[side] }, "constraintId");
        }

        await Send(new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = lines[0], Value = 100 }, "constraintId");
        await Send(new AddSketchConstraintCommand { SketchId = sketch, Kind = "equal", First = lines[0], Second = lines[1] }, "constraintId");
        var part = await Send(new ExtrudeCommand { SketchId = sketch, Distance = 30 });
        await Send(new RenameBodyCommand { BodyId = part, NewName = "Socle" });
        var count = Count;
        Assert.StartsWith("D’autres tailles peuvent changer", Say("socle plus large"));
        Assert.Equal(count, Count);
    }

    // The judge: random parts and random orders. A direct change gives the whole part the width, the depth or the height that the text names,
    // it changes no other size and no other part, and one undo takes it back.
    [Fact]
    public async Task A_Direct_Change_Is_Always_The_Change_That_The_Text_Names()
    {
        var random = new Random(676);
        string[][] nouns = [["largeur", "plus large", "moins large"], ["profondeur", "plus profond", "moins profond"], ["hauteur", "plus haut", "moins haut"]];
        var (direct, asked) = (0, 0);
        double Size() => 2 * random.Next(5, 40);
        for (var design = 0; design < 14; design++)
        {
            var plain = design % 3 == 0;
            var name = $"Pièce {(char)('a' + design)}";
            var part = await Box(name, Size(), Size(), Size());
            if (random.Next(2) == 0)
                part = await Send(new RotateCommand { BodyId = part, Qw = Math.Sqrt(0.5), Qx = design % 2 == 0 ? Math.Sqrt(0.5) : 0, Qy = 0, Qz = design % 2 == 0 ? 0 : Math.Sqrt(0.5) });
            if (design % 3 == 1)
                part = await Send(new UnionCommand { FirstBodyId = part, SecondBodyId = await Send(new CreateBoxCommand { SizeX = Size(), SizeY = Size(), SizeZ = Size() }) });
            else if (design % 3 == 2)
                part = await Send(new UnionCommand { FirstBodyId = part, SecondBodyId = await Send(new CreateCylinderCommand { Radius = Size() / 2, Height = Size() }) });
            if (!plain)
                await Send(new RenameBodyCommand { BodyId = part, NewName = name });

            for (var order = 0; order < 8; order++)
            {
                var axis = random.Next(3);
                var before = await Extents(part);
                var number = random.Next(3, 30);
                var (text, next) = random.Next(5) switch
                {
                    0 => ($"{name} {nouns[axis][1]} de {number}", before[axis] + number),
                    1 => ($"{name} un peu {nouns[axis][2]}", before[axis] * 0.9),
                    2 => ($"{nouns[axis][0]} de la {name} à {number}", number),
                    3 => ($"{name} beaucoup {nouns[axis][1]}", before[axis] * 1.5),
                    _ => ($"{name} {nouns[axis][0]} de {before[axis].ToString("0.######", CultureInfo.InvariantCulture)} à {number} mm", number),
                };
                var others = Live.Where(body => body.Id != part).Select(body => body.Id).ToList();
                var still = others.Count == 0 ? null : await Extents(others[random.Next(others.Count)]);
                var count = Count;
                Say(text);
                if (Count == count)
                {
                    asked++;
                    Assert.False(plain && Math.Abs(next - before[axis]) > 1e-9, $"{text}: {_field.Answer?.Text}");
                    continue;
                }

                direct++;
                Assert.Equal(count + 1, Count);
                Assert.True(still is null || others.Count == Live.Count - 1);
                var after = await Extents(part);
                if (_field.Answer!.Text.Contains("reste plus grande", StringComparison.Ordinal))
                    Assert.True(after[axis] > next + 1e-6);
                else
                    Assert.True(Math.Abs(after[axis] - next) < 0.001, $"{text}: {string.Join(' ', before)} gives {string.Join(' ', after)}, {_field.Answer.Text}");
                if (plain)
                    Assert.True(Near([.. after.Where((_, index) => index != axis)], [.. before.Where((_, index) => index != axis)]), text);
                if (order % 2 == 0)
                {
                    Assert.Null(_actions.Undo());
                    Assert.True(Near(before, await Extents(part)), text);
                }
            }
        }

        Assert.True(direct > 40 && asked > 10, $"{direct} direct, {asked} asked");
    }
}
