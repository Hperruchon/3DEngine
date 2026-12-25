using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Fits;

// ADR-0298 items 1 to 4 (row B1.1, TASK-0659): the function of a gap in the Document. The scene is a box A and a box B.
public sealed class FitCommandTests
{
    private static async Task<(DocumentSession Session, Guid A, Guid B)> Scene(string? path = null, IGeometryBackend? backend = null)
    {
        var session = new DocumentSession(DesignHosting.CreateDefault(backend ?? new InProcessMeshBackend()));
        if (path is not null)
            DocumentFile.Create(session, path);
        return (session, await Box(session, 10), await Box(session, 8));
    }

    private static Task<Guid> Box(DocumentSession session, double size) => Applied(session, new CreateBoxCommand { SizeX = size, SizeY = size, SizeZ = size }, "bodyId");

    private static async Task<Guid> Applied(DocumentSession session, Command command, string? output = null)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return output is not null && result.Outputs.TryGet<Guid>(output, out var id) ? id : Guid.Empty;
    }

    private static async Task Refused(DocumentSession session, Command command, string code, string words)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        Assert.Contains(words, result.Error!.Message, StringComparison.Ordinal);
    }

    private static async Task<IReadOnlyList<FitEntry>> Fits(DocumentSession session) => (await session.Query<FitsInfo>(new GetFitsQuery())).Result!.Fits;

    private static AddFitCommand Slide(Guid a, Guid b) => new() { Function = FitRecord.SlideWide, Faces = $"face:{a}:+x, face:{b}:-x,face:{a}:-x,face:{b}:+x" };

    private static SetFitCommand Set(Guid id, AddFitCommand fit)
        => new() { FitId = id, Function = fit.Function, Faces = fit.Faces, Minimum = fit.Minimum, Maximum = fit.Maximum, Source = fit.Source };

    // Add, change and remove, each with an Undo and a Redo, then the file: the opened project holds the same record and its Undo works.
    [Fact]
    public async Task A_Function_Survives_Undo_Redo_Save_And_Open()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{DocumentFile.Extension}");
        try
        {
            var (session, a, b) = await Scene(path);
            var id = await Applied(session, Slide(a, b), "fitId");
            var first = new FitEntry(new FitRecord(id, "slide-wide", new DatumReference(a, "+x", null), new DatumReference(b, "-x", null),
                new DatumReference(a, "-x", null), new DatumReference(b, "+x", null), null, null, null), "H11/c11");
            Assert.Equal([first], await Fits(session));

            var typed = new AddFitCommand { Function = FitRecord.LockTurn, Faces = $"face:{b}:-x,face:{a}:+x", Minimum = 0.1 + 0.2, Maximum = 0.4, Source = "The drawing of the bit." };
            await Applied(session, Set(id, typed));
            var second = new FitEntry(new FitRecord(id, "lock-turn", new DatumReference(b, "-x", null), new DatumReference(a, "+x", null), null, null, 0.1 + 0.2, 0.4, "The drawing of the bit."), null);
            Assert.Equal([second], await Fits(session));
            await Applied(session, new UndoCommand());
            Assert.Equal([first], await Fits(session));
            await Applied(session, new RedoCommand());
            Assert.Equal([second], await Fits(session));

            await Applied(session, new RemoveFitCommand { FitId = id });
            Assert.Empty(await Fits(session));
            await Applied(session, new UndoCommand());
            Assert.Equal([second], await Fits(session));
            session.Close();

            var opened = new DocumentSession(DesignHosting.CreateDefault(new InProcessMeshBackend()));
            await DocumentFile.Open(opened, path);
            Assert.Equal([second], await Fits(opened));
            await Applied(opened, new UndoCommand());
            Assert.Equal([first], await Fits(opened));
            await Applied(opened, new UndoCommand());
            Assert.Empty(await Fits(opened));
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    // A move and a new size keep the names of the faces, so the record stays. A removed body leaves it too: CheckFits names the lost face.
    [Fact]
    public async Task A_Function_Stays_When_Its_Bodies_Change()
    {
        var (session, a, b) = await Scene();
        await Applied(session, Slide(a, b));
        var before = await Fits(session);
        await Applied(session, new SetBoxSizeCommand { BoxId = a, SizeX = 12, SizeY = 10, SizeZ = 10 });
        await Applied(session, new PlaceBodyCommand { BodyId = b, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 1, Dy = 0, Dz = 0 });
        await Applied(session, new RemoveBodyCommand { BodyId = b });
        Assert.Equal(before, await Fits(session));
    }

    // Item 4: the class of each function, in the order of the list. A typed range takes the place of the class.
    [Fact]
    public async Task Each_Function_Gives_Its_Class()
    {
        var (session, a, b) = await Scene();
        var elements = new[] { "+x", "-x", "+y", "-y", "+z", "-z" };
        for (var i = 0; i < FitRecord.Functions.Count; i++)
        {
            var function = FitRecord.Functions[i];
            await Applied(session, new AddFitCommand
            {
                Function = function,
                Faces = $"face:{a}:{elements[i % 6]},face:{b}:{elements[i / 6]}",
                Minimum = function is FitRecord.LockTurn or FitRecord.NeverTouch ? 0.04 : null,
                Maximum = function == FitRecord.LockTurn ? 0.156 : null,
            });
        }

        await Applied(session, new AddFitCommand { Function = FitRecord.Press, Faces = $"face:{a}:-z,face:{b}:-z", Minimum = -0.02, Maximum = -0.01 });
        Assert.Equal([null, "H7/g6", "H11/c11", "H8/f7", "H11/c11", "H7/h6", "H11/c11", "H7/p6", null, null, null], (await Fits(session)).Select(entry => entry.FitClass));
    }

    [Theory]
    [InlineData("glide", null, null, null, "is not in the list")]
    [InlineData("slide-wide", 0.1, null, null, "a minimum and a maximum")]
    [InlineData("slide-wide", null, 0.1, null, "a minimum and a maximum")]
    [InlineData("slide-wide", 0.2, 0.1, null, "is above the maximum")]
    [InlineData("slide-wide", -0.1, 0.1, null, "below 0")]
    [InlineData("slide-wide", double.NaN, 0.1, null, "finite")]
    [InlineData("slide-wide", 0.1, double.PositiveInfinity, null, "finite")]
    [InlineData("slide-wide", null, null, "s", "source")]
    [InlineData("slide-wide", 0.1, 0.2, " ", "source")]
    [InlineData("rest", 0.0, 0.0, null, "takes no limit")]
    [InlineData("lock-turn", null, null, null, "no range in the table")]
    [InlineData("never-touch", null, null, null, "above 0")]
    [InlineData("never-touch", 0.0, null, null, "above 0")]
    [InlineData("never-touch", 0.1, 0.2, null, "above 0")]
    public async Task A_Wrong_Limit_Is_Refused(string function, double? minimum, double? maximum, string? source, string words)
    {
        var (session, a, b) = await Scene();
        await Refused(session, new AddFitCommand { Function = function, Faces = $"face:{a}:+x,face:{b}:-x", Minimum = minimum, Maximum = maximum, Source = source }, DiagnosticCodes.FitInvalid, words);
        Assert.Empty(await Fits(session));
    }

    // <a> and <b> are the two boxes.
    [Theory]
    [InlineData("face:<a>:+x", "2 or 4")]
    [InlineData("face:<a>:+x,face:<b>:-x,face:<a>:-x", "2 or 4")]
    [InlineData("body:<a>,face:<b>:-x", "is not 'face:")]
    [InlineData("face:<a>:,face:<b>:-x", "is not 'face:")]
    [InlineData("face:<a>:+x:one,face:<b>:-x", "is not 'face:")]
    [InlineData("face:<a>:top,face:<b>:-x", "No live body has the face")]
    [InlineData("face:00000000-0000-0000-0000-000000000001:+x,face:<b>:-x", "No live body has the face")]
    [InlineData("face:<a>:+x,face:<a>:+x", "two times")]
    [InlineData("face:<a>:+x,face:<a>:-x", "on one body")]
    [InlineData("face:<a>:+x,face:<b>:-x,face:<b>:+x,face:<a>:-x", "The third face")]
    public async Task A_Wrong_Face_Is_Refused(string faces, string words)
    {
        var (session, a, b) = await Scene();
        var text = faces.Replace("<a>", a.ToString(), StringComparison.Ordinal).Replace("<b>", b.ToString(), StringComparison.Ordinal);
        await Refused(session, new AddFitCommand { Function = FitRecord.SlideWide, Faces = text }, DiagnosticCodes.FitInvalid, words);
    }

    [Fact]
    public async Task A_Second_Function_An_Unknown_One_And_A_Change_Of_Nothing_Are_Refused()
    {
        var (session, a, b) = await Scene();
        await Refused(session, Slide(a, b) with { Function = FitRecord.Rest }, DiagnosticCodes.FitInvalid, "takes two faces");
        var id = await Applied(session, Slide(a, b), "fitId");
        await Refused(session, new AddFitCommand { Function = FitRecord.Center, Faces = $"face:{b}:-x,face:{a}:+x,face:{b}:+x,face:{a}:-x" }, DiagnosticCodes.FitInvalid, "as a pair");
        await Refused(session, new AddFitCommand { Function = FitRecord.Rest, Faces = $"face:{b}:+x,face:{a}:-x" }, DiagnosticCodes.FitInvalid, "as a pair");
        await Refused(session, Set(id, Slide(a, b)), DiagnosticCodes.FitInvalid, "changes nothing");
        await Refused(session, Set(id, Slide(a, b) with { Function = "glide" }), DiagnosticCodes.FitInvalid, "is not in the list");
        await Refused(session, Set(a, Slide(a, b)), DiagnosticCodes.FitNotFound, a.ToString());
        await Refused(session, new RemoveFitCommand { FitId = a }, DiagnosticCodes.FitNotFound, a.ToString());
        Assert.Single(await Fits(session));

        // A function takes the identifier of its command. Refused Redo commands fill the cache of the results first, as for a contact.
        for (var i = 0; i < 1024; i++)
            await session.Apply(new RedoCommand());
        var again = await session.Apply(new AddFitCommand { CommandId = a, Function = FitRecord.Rest, Faces = $"face:{a}:+z,face:{b}:-z" });
        Assert.Equal(DiagnosticCodes.FitIdInUse, again.Error!.Code);
    }

    // Item 2: a body and its copy have the same face names, so the name does not say which one. The app does not choose in silence.
    [Fact]
    public async Task A_Face_Of_A_Body_And_Of_Its_Copy_Is_Refused()
    {
        var (session, a, b) = await Scene();
        await Applied(session, new AddInstanceCommand { SourceId = a, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 50, Dy = 0, Dz = 0 });
        await Refused(session, Slide(a, b), DiagnosticCodes.FitInvalid, "2 live bodies");
    }

    // A copy that comes after the function does not stop a new limit, but the function cannot go to other faces of the two bodies.
    [Fact]
    public async Task A_Change_That_Keeps_The_Faces_Does_Not_Look_For_Them_Again()
    {
        var (session, a, b) = await Scene();
        var id = await Applied(session, Slide(a, b), "fitId");
        await Applied(session, new AddInstanceCommand { SourceId = a, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 50, Dy = 0, Dz = 0 });
        await Applied(session, Set(id, Slide(a, b) with { Minimum = 0.1, Maximum = 0.2 }));
        Assert.Equal(0.2, Assert.Single(await Fits(session)).Fit.Maximum);
        await Refused(session, Set(id, new AddFitCommand { Function = FitRecord.Rest, Faces = $"face:{a}:+z,face:{b}:-z" }), DiagnosticCodes.FitInvalid, "2 live bodies");
    }

    // A source with a fault has no faces to read. The function does not go to its independent copy in silence.
    [NativeManifoldFact]
    public async Task A_Body_With_A_Fault_Stops_The_Search()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, a, b) = await Scene(backend: backend);
        var tool = await Box(session, 4);
        var cut = await Applied(session, new SubtractCommand { MinuendBodyId = a, SubtrahendBodyId = tool }, "bodyId");
        var copy = await Applied(session, new AddInstanceCommand { SourceId = cut, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 50, Dy = 0, Dz = 0 }, "bodyId");
        await Applied(session, new MakeIndependentCommand { BodyId = copy });
        await Applied(session, new SetBoxSizeCommand { BoxId = tool, SizeX = 20, SizeY = 20, SizeZ = 20 });
        Assert.NotNull(await session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == cut).Fault));
        await Refused(session, Slide(a, b), DiagnosticCodes.FitInvalid, "cannot be read");
    }
}
