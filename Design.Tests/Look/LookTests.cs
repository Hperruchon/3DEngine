using System.Text.Json;
using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;

namespace Design.Tests.Look;

// ADR-0874 (row B18.1, TASK-1734): the cases COL-1 to COL-4 and COL-10 of the folder Cases.
public sealed class LookTests : IDisposable
{
    private const string Blue = "#4f7fe8", Yellow = "#f0d53c";
    private static readonly (string?, string?, string) NoLook = (null, null, "usual");

    private readonly string _folder = Directory.CreateTempSubdirectory("3de-look-").FullName;
    private readonly ManifoldGeometryBackend _backend = new();

    public void Dispose()
    {
        _backend.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private DocumentSession NewSession() => new(DesignHosting.CreateDefault(_backend));

    private static async Task<(Guid Body, CommandResult Result)> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return (result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : default, result);
    }

    private static async Task<Guid> Box(DocumentSession session, double size, double x = 0)
    {
        var (box, _) = await Applied(session, new CreateBoxCommand { SizeX = size, SizeY = size, SizeZ = size });
        return x == 0 ? box : (await Applied(session, new TranslateCommand { BodyId = box, Dx = x, Dy = 0, Dz = 0 })).Body;
    }

    private static Task<(Guid, CommandResult)> Set(DocumentSession session, Guid body, string? colour, string? texture = null)
        => Applied(session, new SetBodyLookCommand { BodyId = body, Colour = colour, Texture = texture });

    private static async Task<Guid> Instance(DocumentSession session, Guid source, double x)
        => (await Applied(session, new AddInstanceCommand { SourceId = source, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = x, Dy = 0, Dz = 0 })).Body;

    private static async Task<(string?, string?, string)> Shown(DocumentSession session, Guid body)
    {
        var entry = (await session.Query<LooksInfo>(new GetLooksQuery())).Result!.Looks.Single(item => item.BodyId == body);
        return (entry.Colour, entry.Texture, entry.From);
    }

    [Fact]
    public async Task COL_1_A_Colour_Is_Undone_Made_Again_And_Saved()
    {
        var (file, session) = (Path.Combine(_folder, "box.3de"), NewSession());
        DocumentFile.Create(session, file);
        var box = await Box(session, 20);
        Assert.Equal(NoLook, await Shown(session, box));
        await Set(session, box, Blue);
        Assert.Equal((Blue, null, "own"), await Shown(session, box));
        await Applied(session, new UndoCommand());
        Assert.Equal(NoLook, await Shown(session, box));
        await Applied(session, new RedoCommand());
        session.Close();

        using var second = new ManifoldGeometryBackend();
        var opened = new DocumentSession(DesignHosting.CreateDefault(second));
        await DocumentFile.Open(opened, file);
        Assert.Equal((Blue, null, "own"), await Shown(opened, box));
        opened.Close();
    }

    [Fact]
    public async Task COL_2_An_Instance_Shows_Its_Source_Until_It_Has_Its_Own_Look()
    {
        var session = NewSession();
        var a = await Box(session, 10);
        var b = await Instance(session, a, 20);
        await Set(session, a, Blue);
        Assert.Equal((Blue, null, "source"), await Shown(session, b));
        await Set(session, b, Yellow);
        Assert.Equal((Yellow, null, "own"), await Shown(session, b));
        Assert.Equal((Blue, null, "own"), await Shown(session, a));
        await Set(session, b, null);
        Assert.Equal((Blue, null, "source"), await Shown(session, b));

        // A removed source, and a copy that is made independent, change no picture.
        var c = await Instance(session, a, 40);
        c = (await Applied(session, new MakeIndependentCommand { BodyId = c })).Body;
        Assert.Equal((Blue, null, "own"), await Shown(session, c));
        await Applied(session, new RemoveBodyCommand { BodyId = a });
        Assert.Equal((Blue, null, "own"), await Shown(session, b));
    }

    // The case of the kept result, 0 out of date, is in CalculationRunnerTests.
    [Fact]
    public async Task COL_3_A_Look_Changes_No_Answer()
    {
        var session = NewSession();
        var (a, b) = (await Box(session, 10), await Box(session, 10, 15));
        var before = await Answers();
        await Set(session, a, Blue, "checks");
        Assert.Equal(before, await Answers());

        async Task<string> Answers()
        {
            var gap = (await session.Query<InterferenceInfo>(new CheckInterferenceQuery())).Result!;
            var mass = (await session.Query<MassProperties>(new GetMassPropertiesQuery { BodyId = a })).Result!;
            Assert.Equal((5d, 1000d), (Math.Round(Assert.Single(gap.Pairs).Gap, 9), Math.Round(mass.Volume, 6)));
            Assert.NotEqual(a, b);
            return JsonSerializer.Serialize(gap) + JsonSerializer.Serialize(mass);
        }
    }

    [Fact]
    public async Task COL_4_A_Hole_Keeps_The_Look()
    {
        var session = NewSession();
        var box = await Box(session, 20);
        await Set(session, box, Blue);
        var (bored, _) = await Applied(session, new HoleCommand { BodyId = box, FeatureId = box, Element = "+z", X = 0, Y = 0, Z = 10, Diameter = 5 });
        Assert.Equal((Blue, null, "own"), await Shown(session, bored));
    }

    [Theory]
    [InlineData(Blue, null, Blue, null, Blue, null, 0)]
    [InlineData(Blue, null, Yellow, null, null, null, 1)]
    [InlineData(Blue, "checks", Yellow, "checks", null, "checks", 1)]
    [InlineData(Blue, "checks", Blue, "dots", Blue, null, 1)]
    [InlineData(Blue, "checks", Yellow, "dots", null, null, 1)]
    [InlineData(Blue, null, null, null, null, null, 1)]
    public async Task COL_4_A_Union_Keeps_Only_What_Is_The_Same(
        string? colourA, string? textureA, string? colourB, string? textureB, string? colour, string? texture, int codes)
    {
        var session = NewSession();
        var (a, b) = (await Box(session, 20), await Box(session, 20, 10));
        await Set(session, a, colourA, textureA);
        await Set(session, b, colourB, textureB);
        var (joined, result) = await Applied(session, new UnionCommand { FirstBodyId = a, SecondBodyId = b });
        Assert.Equal((colour, texture), (await Shown(session, joined)) is var (shown, pattern, _) ? (shown, pattern) : default);
        var said = result.Diagnostics.Where(item => item.Code == DiagnosticCodes.LookDropped).ToList();
        Assert.Equal(codes, said.Count);
        Assert.All(said, item => Assert.True(item.Message.Contains(a.ToString()) && item.Message.Contains(b.ToString()), item.Message));
    }

    [Theory]
    [InlineData("#4f7fe", null)]
    [InlineData("red", null)]
    [InlineData(null, "zebra")]
    public async Task COL_10_A_Bad_Look_Is_Refused(string? colour, string? texture)
    {
        var session = NewSession();
        var box = await Box(session, 10);
        var result = await session.Apply(new SetBodyLookCommand { BodyId = box, Colour = colour, Texture = texture });
        Assert.Equal((CommandStatus.Rejected, DiagnosticCodes.LookInvalid), (result.Status, result.Error?.Code));
        Assert.Contains($"'{colour ?? texture}'", result.Error!.Message, StringComparison.Ordinal);
        Assert.Equal(NoLook, await Shown(session, box));
    }

    [Fact]
    public async Task COL_10_All_Identical_Parts_Change_In_One_Undo()
    {
        var session = NewSession();
        var a = await Box(session, 10);
        var parts = new List<Guid>();
        for (var i = 1; i <= 5; i++)
            parts.Add(await Instance(session, a, 20 * i));
        await Set(session, a, "#4F7FE8");
        Assert.Equal((Blue, null, "own"), await Shown(session, a));
        var absent = await session.Apply(new SetBodyLookCommand { BodyId = Guid.NewGuid(), Colour = Blue });
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, absent.Error?.Code);

        var group = Guid.NewGuid();
        var done = await session.ApplyGroup([.. parts.Prepend(a).Select(id => new SetBodyLookCommand { BodyId = id, Colour = Blue, GroupId = group })], null);
        Assert.Null(done.FailedIndex);
        foreach (var part in parts)
            Assert.Equal((Blue, null, "own"), await Shown(session, part));
        await Applied(session, new UndoCommand());
        foreach (var part in parts)
            Assert.Equal((Blue, null, "source"), await Shown(session, part));
        Assert.Equal((Blue, null, "own"), await Shown(session, a));
    }
}
