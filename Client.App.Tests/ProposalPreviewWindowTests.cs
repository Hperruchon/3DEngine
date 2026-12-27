using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Preview;
using Design.Core.Proposing;
using Design.Core.Queries;
using Client.Core.Input;
using Client.App;
using Client.Desktop;
using Client.App.Ui;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0187 (phase R25, TASK-0462): the preview of a proposal in the window. The desktop host asks the queue for the shape of each
// body with a new solid, and the fork reads its triangles while its backend lives. The window draws the new shapes in dashed
// amber lines, in the mode of the switch "Before, After, Both", and a panel at the lower right gives the table "measure,
// before, after", the state of the solver after the commands and the checks that change. ADR-0187 names this file in its
// enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class ProposalPreviewWindowTests
{
    private static readonly DocumentLine File = new("bracket", null);

    private static Guid Out(CommandResult result, string name)
    {
        Assert.True(result.Outputs.TryGet<Guid>(name, out var value), $"{result.CommandName}: {result.Error?.Code} {result.Error?.Message}");
        return value;
    }

    // The bracket of MixImageTests: the sketch "Plate" of 60 by 40 on XY with its two distances, extruded by 10, and a post of
    // 10 by 10 by 10 at z 15 to 25 above it. The proposal "Widen and thicken the bracket" sets the width to 75 and the distance
    // to 25, so the bracket gets a new solid and meets the post.
    private sealed record Bracket(Guid Sketch, Guid Width, Guid Body, Guid Post);

    private static async Task<Bracket> Build(Design.Core.DocumentSession session)
    {
        var sketch = Out(await session.Apply(new CreateSketchCommand { DatumId = Datums.XY.Id, SketchName = "Plate" }), "sketchId");
        (double X, double Y)[] corners = [(-30, -20), (30, -20), (30, 20), (-30, 20)];
        var points = new List<Guid>();
        foreach (var (x, y) in corners)
            points.Add(Out(await session.Apply(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }), "pointId"));
        var lines = new List<Guid>();
        for (var i = 0; i < points.Count; i++)
            lines.Add(Out(await session.Apply(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Count] }), "lineId"));
        var width = Out(await session.Apply(new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = lines[0], Value = 60 }), "constraintId");
        await session.Apply(new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = lines[1], Value = 40 });
        var body = Out(await session.Apply(new ExtrudeCommand { SketchId = sketch, Distance = 10 }), "bodyId");
        await session.Apply(new RenameBodyCommand { BodyId = body, NewName = "Bracket" });
        var box = Out(await session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }), "bodyId");
        var post = Out(await session.Apply(new TranslateCommand { BodyId = box, Dx = 0, Dy = 0, Dz = 20 }), "bodyId");
        await session.Apply(new RenameBodyCommand { BodyId = post, NewName = "Post" });
        return new Bracket(sketch, width, body, post);
    }

    private static string Proposal(Bracket bracket)
        => $"{{\"summary\":\"Widen and thicken the bracket\",\"commands\":["
           + $"{{\"name\":\"SetSketchConstraintValue\",\"schemaVersion\":1,\"parameters\":{{\"sketchId\":\"{bracket.Sketch}\",\"constraintId\":\"{bracket.Width}\",\"value\":75}}}},"
           + Thicker(bracket, 25) + "]}";

    private static string Thicker(Bracket bracket, double distance)
        => $"{{\"name\":\"SetExtrudeDistance\",\"schemaVersion\":1,\"parameters\":{{\"extrudeId\":\"{bracket.Body}\",\"distance\":{distance}}}}}";

    // The desktop host of a test, with a document file in a new folder, as ProposedSheetTests starts it.
    private static async Task Hosted(Func<DesktopSurface, Task> test)
    {
        var folder = Path.Combine(Path.GetTempPath(), "3de-preview-window-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "documents"));
        try
        {
            string[] args =
            [
                "--port", "0",
                "--file", Path.Combine(folder, "documents", "bracket.3de"),
                $"--{DesktopSurface.DocumentFolderSetting}={Path.Combine(folder, "documents")}",
                $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(folder, "unsaved")}",
                $"--Design:AssetFolder={Path.Combine(folder, "assets")}",
            ];
            var (surface, code, message) = DesktopHost.Start(args, null);
            Assert.True(surface is not null, $"{code}: {message}");
            using var session = surface.Session;
            using (surface)
                await test(surface);
        }
        finally
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    // Posts the proposal over HTTP, as an agent does, and waits for its preview at the version of the Document.
    private static async Task<Guid> Post(DesktopSurface surface, string json)
    {
        using var client = new HttpClient { BaseAddress = new Uri(surface.Address) };
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/proposals", content);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == System.Net.HttpStatusCode.Created, text);
        var id = System.Text.Json.JsonDocument.Parse(text).RootElement.GetProperty("id").GetGuid();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        Assert.NotNull(await surface.Host.Proposals.Preview(id, limit.Token));
        return id;
    }

    // ADR-0188 items 3, 6 and 9 (phase P16, TASK-0463): the person renames the bracket after the preview that the window showed,
    // so the result of the proposal changes. The accept with the version of that preview applies nothing: the outcome says so,
    // the window gets the new preview with its shapes and the note, and the panel shows the note first. The accept of the new
    // preview applies the two commands, and one Undo reverses both.
    [Fact]
    public async Task An_Accept_Whose_Result_Changed_Shows_The_New_Preview_With_A_Note()
    {
        await Hosted(async surface =>
        {
            var bracket = await Build(surface.Host.Session);
            var id = await Post(surface, Proposal(bracket));
            IProposalDesk desk = new HostedSession(surface.Host);
            var shown = desk.Preview(id) ?? throw new InvalidOperationException("No preview.");
            Assert.Null(shown.Held);
            Assert.Equal(CommandStatus.Applied, (await surface.Host.Session.Apply(new RenameBodyCommand { BodyId = bracket.Body, NewName = "Bracket 2" })).Status);
            var before = await surface.Host.Session.Read((document, _) => document.Bodies.OrderBy(body => body.Handle.Id).ToArray());

            var held = await desk.Accept(id, shown.Version);

            Assert.Equal(("open", Design.Core.DiagnosticCodes.ApiProposalResultChanged), (held.State, held.Held));
            Assert.Equal(WindowTexts.Say("proposal.changed"), held.Text);
            var card = desk.Preview(id) ?? throw new InvalidOperationException("No preview.");
            Assert.Equal(Design.Core.DiagnosticCodes.ApiProposalResultChanged, card.Held);
            Assert.True(card.Version > shown.Version);
            Assert.Equal([bracket.Body], card.Shapes.Select(shape => shape.BodyId));
            Assert.Equal(before, await surface.Host.Session.Read((document, _) => document.Bodies.OrderBy(body => body.Handle.Id).ToArray()));
            var lines = PreviewTexts.LinesOf(card, [new LiveBody(bracket.Body, "Extrude", "Bracket 2", true)], "mm");
            Assert.Equal((PreviewTexts.ChangedItem, WindowTexts.Say("proposal.changed"), true), (lines[0].Item, lines[0].Text, lines[0].Amber));

            var accepted = await desk.Accept(id, card.Version);
            Assert.Equal(("accepted", 2), (accepted.State, accepted.Applied));
            Assert.Equal("Proposal accepted: 2 changes, in one step.", accepted.Text);
            Assert.Equal(CommandStatus.Applied, (await surface.Host.Session.Apply(new UndoCommand())).Status);
            Assert.Equal(before, await surface.Host.Session.Read((document, _) => document.Bodies.OrderBy(body => body.Handle.Id).ToArray()));
        });
    }

    // A preview of one changed body for the tests of the panel, with no host.
    private static readonly Guid Plate = Guid.Parse("87000000-0000-0000-0000-000000000001");

    private static ProposalCard Waiting(Guid id) => new(id, "Widen the plate", ["SetSketchConstraintValue a b 75"]);

    private static (int R, int G, int B) Bytes(Vector4 colour)
        => ((int)MathF.Round(colour.X * 255f), (int)MathF.Round(colour.Y * 255f), (int)MathF.Round(colour.Z * 255f));

    private static int Distance((int R, int G, int B) a, (int R, int G, int B) b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);

    // The pixels within 12 of a colour in each channel: the middle of a line of that colour.
    private static int Near(byte[] pixels, (int R, int G, int B) colour)
    {
        var count = 0;
        for (var i = 0; i + 3 < pixels.Length; i += 4)
        {
            if (Math.Abs(pixels[i] - colour.R) <= 12 && Math.Abs(pixels[i + 1] - colour.G) <= 12 && Math.Abs(pixels[i + 2] - colour.B) <= 12)
                count++;
        }

        return count;
    }
}
