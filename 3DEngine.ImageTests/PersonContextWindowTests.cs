using System.Numerics;
using System.Text;
using System.Text.Json;
using Engine.Api.Http;
using Engine.Contracts;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Queries;
using ThreeDEngine.Core.Models;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;
using ThreeDEngine.Vulkan;

namespace ThreeDEngine.ImageTests;

// ADR-0243 (phase R39, TASK-0556): the window sends the context of the person to its host on each change, draws the targets of the
// shown proposal in amber, and shows a proposal with targets and no command as the question "Is this the piece?". ADR-0243 names
// this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class PersonContextWindowTests
{
    private static readonly Vector2 Display = new(1440, 900);

    private static readonly DatumReference Top = new(Guid.Parse("74000000-0000-0000-0000-000000000001"), "+z", null);
    private static readonly DatumReference Side = new(Guid.Parse("74000000-0000-0000-0000-000000000001"), "+x", null);

    private static PersonContextCard Context(Guid? body = null, (double X, double Y, double Z)? view = null, string? tool = null, IReadOnlyList<Guid>? hidden = null, DatumReference? face = null)
        => new(body, face, null, null, hidden ?? [], view ?? (0, 0, -1), tool, null);

    // Item 1: the first frame sends; a frame with the same state and view sends nothing; a change of the selection, of a face, of
    // the tool or of the hidden bodies sends with the view of that frame; a new list with the same hidden bodies sends nothing.
    [Fact]
    public void The_Window_Sends_The_Context_On_Each_Change_And_Only_Then()
    {
        var sender = new PersonContextSender();
        var (panel, other) = (Guid.NewGuid(), Guid.NewGuid());
        Assert.NotNull(sender.Next(Context()));
        Assert.Null(sender.Next(Context()));
        Assert.Equal(panel, sender.Next(Context(panel))?.Body);
        Assert.Equal(Top, sender.Next(Context(panel, face: Top))?.Face);
        Assert.Equal(PersonContextSender.SnapTool, sender.Next(Context(panel, tool: PersonContextSender.SnapTool, face: Top))?.Tool);
        Assert.NotNull(sender.Next(Context(panel, tool: PersonContextSender.SnapTool, face: Top, hidden: [other])));
        Assert.Null(sender.Next(Context(panel, tool: PersonContextSender.SnapTool, face: Top, hidden: [other])));
        Assert.Equal(other, sender.Last?.Hidden.Single());
    }

    // Item 1: during an orbit the view changes at each frame, and the window sends nothing; at the first frame with the same view
    // as the frame before, it sends the new view once. A change of the selection during the orbit sends at once.
    [Fact]
    public void An_Orbit_Sends_Its_View_Once_At_Its_End()
    {
        var sender = new PersonContextSender();
        var panel = Guid.NewGuid();
        Assert.NotNull(sender.Next(Context(panel, (0, 0, -1))));
        foreach (var step in new[] { 0.1, 0.2, 0.3 })
            Assert.Null(sender.Next(Context(panel, (step, 0, -1))));
        var end = sender.Next(Context(panel, (0.3, 0, -1)));
        Assert.Equal((0.3, 0.0, -1.0), end?.View);
        Assert.Null(sender.Next(Context(panel, (0.3, 0, -1))));
        Assert.Null(sender.Next(Context(panel, (0.4, 0, -1))));
        Assert.Equal((0.5, 0.0, -1.0), sender.Next(Context(Guid.NewGuid(), (0.5, 0, -1)))?.View);
    }

    // Item 1: the view is the forward direction of the camera, of length 1 in the Document; the tool is the first armed tool.
    [Fact]
    public void The_View_Is_The_Forward_Direction_And_The_Tool_Is_The_Armed_One()
    {
        var camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 20 };
        var view = PersonContextSender.ViewOf(camera)!.Value;
        var forward = camera.Axes().Forward;
        Assert.Equal(1.0, Math.Sqrt((view.X * view.X) + (view.Y * view.Y) + (view.Z * view.Z)), 12);
        Assert.Equal(forward.X, view.X, 12);
        Assert.Equal(forward.Z, view.Z, 12);
        Assert.True(view.Z < 0, "The eye is above the plane of x and y, so it looks down.");

        Assert.Null(PersonContextSender.ToolOf(false, false, false, false, false, false));
        Assert.Equal(PersonContextSender.SnapTool, PersonContextSender.ToolOf(true, true, true, true, true, true));
        Assert.Equal(PersonContextSender.FixHereTool, PersonContextSender.ToolOf(false, true, true, false, false, true));
        Assert.Equal(PersonContextSender.JointTool, PersonContextSender.ToolOf(false, true, false, false, false, true));
        Assert.Equal(PersonContextSender.FaceOnFaceTool, PersonContextSender.ToolOf(false, false, false, true, true, true));
        Assert.Equal(PersonContextSender.NewSketchTool, PersonContextSender.ToolOf(false, false, false, false, true, true));
        Assert.Equal(PersonContextSender.SketchTool, PersonContextSender.ToolOf(false, false, false, false, false, true));
    }

    private static Camera Looking()
    {
        var camera = new Camera { ZUp = true, Target = (0, 0, 5), Distance = 200, YawDegrees = 30, PitchDegrees = 25 };
        return camera;
    }

    // A box of 40 by 30 by 10 and its faces.
    private static async Task<(EngineHost Host, Guid Box, FacesInfo Faces)> Box()
    {
        var host = new EngineHost(new Engine.Geometry.Manifold.ManifoldGeometryBackend());
        var session = host.Session;
        var result = await session.Apply(new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 });
        Assert.True(result.Outputs.TryGet<Guid>("bodyId", out var box));
        var faces = (await session.Query<FacesInfo>(new GetFacesQuery { BodyId = box })).Result!;
        return (host, box, faces);
    }

    // Item 2: a body target shows each edge of the body; a face target its outline and a fill of its four corners; an edge target
    // its segment, in either order of its faces; a mesh body with no faces shows the twelve edges of its box; a face that the body
    // does not have shows nothing.
    [Fact]
    public async Task Each_Target_Gives_Its_Amber_Lines()
    {
        var (host, box, faces) = await Box();
        using (host)
        {
            var camera = Looking();
            var top = faces.Faces.Single(face => face.Normal is { } normal && normal.Z > 0.5);
            var edge = faces.Edges.First(entry => entry.First == top.Reference || entry.Second == top.Reference);
            FacesInfo? Faces(Guid id) => id == box ? faces : null;
            ((double, double, double), (double, double, double))? Extent(Guid id) => ((-20, -15, -5), (20, 15, 5));

            var body = TargetOverlay.Of([new ProposalTarget(box, null, null)], Faces, Extent, camera, Display.X, Display.Y);
            Assert.Equal(faces.Edges.Sum(entry => entry.Segments.Count), body.Body.Count);
            Assert.Empty(body.Face);

            var face = TargetOverlay.Of([new ProposalTarget(box, top.Reference, null)], Faces, Extent, camera, Display.X, Display.Y);
            Assert.Equal(top.Outline.Count, face.Face.Count);
            Assert.Equal(4, Assert.Single(face.Fills).Count);

            var swapped = TargetOverlay.Of([new ProposalTarget(box, null, (edge.Second, edge.First))], Faces, Extent, camera, Display.X, Display.Y);
            Assert.Equal(edge.Segments.Count, swapped.Edge.Count);
            Assert.Equal(swapped.Edge, TargetOverlay.Of([new ProposalTarget(box, null, (edge.First, edge.Second))], Faces, Extent, camera, Display.X, Display.Y).Edge);

            var mesh = TargetOverlay.Of([new ProposalTarget(Guid.NewGuid(), null, null)], Faces, Extent, camera, Display.X, Display.Y);
            Assert.Equal(12, mesh.Body.Count);

            var gone = TargetOverlay.Of([new ProposalTarget(box, Top with { Element = "no-such-face" }, null)], Faces, Extent, camera, Display.X, Display.Y);
            Assert.True(gone.IsEmpty);
        }
    }

    // Item 2: a fill needs a flat face of one part and no hole whose outline is one loop, with each corner in the window.
    [Fact]
    public void A_Fill_Needs_A_Flat_Face_Of_One_Loop_In_The_Window()
    {
        var corners = new[] { new DatumPoint(-20, -15, 5), new DatumPoint(20, -15, 5), new DatumPoint(20, 15, 5), new DatumPoint(-20, 15, 5) };
        // The segments in a mixed order and direction, as a B-Rep can give them.
        FaceSegment[] outline = [new(corners[0], corners[1]), new(corners[3], corners[2]), new(corners[1], corners[2]), new(corners[0], corners[3])];
        var normal = new DatumAxis(0, 0, 1);
        var flat = new FaceEntry(Top, 1, 0, 1200, new DatumPoint(0, 0, 5), normal, outline);
        var camera = Looking();

        Assert.Equal(4, TargetOverlay.Loop(outline)?.Count);
        Assert.Equal(4, TargetOverlay.Fill(flat, camera, Display.X, Display.Y)?.Count);
        Assert.Null(TargetOverlay.Fill(flat with { Normal = null }, camera, Display.X, Display.Y));
        Assert.Null(TargetOverlay.Fill(flat with { Holes = 1 }, camera, Display.X, Display.Y));
        Assert.Null(TargetOverlay.Fill(flat with { Outline = outline[..3] }, camera, Display.X, Display.Y));
        // The face is out of the window when the camera looks at a point 500 mm away.
        var away = new Camera { ZUp = true, Target = (500, 0, 5), Distance = 200, YawDegrees = 30, PitchDegrees = 25 };
        Assert.Null(TargetOverlay.Fill(flat, away, Display.X, Display.Y));
    }

    private static ProposalCard Card(IReadOnlyList<ProposalTarget> targets, int commands = 0)
        => new(Guid.NewGuid(), "This panel?", [.. Enumerable.Range(1, commands).Select(i => $"NoOp {i}")], Targets: targets);

    private static readonly LiveBody Panel = new(Guid.Parse("74000000-0000-0000-0000-000000000002"), "Box", "Panel", true);

    private static void Frames(DesktopUi ui, IReadOnlyList<ProposalCard> cards, TargetLines? targets)
    {
        for (var i = 0; i < 2; i++)
            ui.Frame(1f / 60f, Display, Vector2.One, [Panel], Panel.Id, new DocumentLine("panel", null), ringCentre: new Vector2(720, 520), proposals: cards, targets: targets);
    }

    private static readonly TargetLines Lines = new([(new Vector2(100, 100), new Vector2(200, 100))], [(new Vector2(100, 120), new Vector2(200, 120))],
        [[new Vector2(100, 120), new Vector2(200, 120), new Vector2(200, 200), new Vector2(100, 200)]], [(new Vector2(100, 220), new Vector2(200, 220))]);

    // Items 2 and 3: the window draws the targets only while a card shows; the card of a question has the line "Is this the piece?"
    // and the word "Yes, this one" in place of the count and of "Accept"; a card with commands and targets keeps both.
    [Fact]
    public void The_Card_Of_A_Question_Asks_And_The_Targets_Show_While_It_Shows()
    {
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        var target = new ProposalTarget(Panel.Id, null, null);

        Frames(ui, [], Lines);
        Assert.Equal(0, ui.TargetStrokes);

        Frames(ui, [Card([target])], Lines);
        Assert.Equal(4, ui.TargetStrokes);
        Assert.Equal(DesktopUi.QuestionText, ui.ProposalTexts[DesktopUi.ProposalQuestionItem]);
        Assert.False(ui.ProposalTexts.ContainsKey(DesktopUi.ProposalCountItem));
        Assert.Equal(DesktopUi.QuestionAcceptLabel, ui.AcceptShown);
        Assert.Equal(("Wrong piece", "wrong-target"), DesktopUi.RejectReasons[0]);

        Frames(ui, [Card([target], commands: 1)], Lines);
        Assert.Equal(4, ui.TargetStrokes);
        Assert.False(ui.ProposalTexts.ContainsKey(DesktopUi.ProposalQuestionItem));
        Assert.StartsWith("1 command", ui.ProposalTexts[DesktopUi.ProposalCountItem], StringComparison.Ordinal);
        Assert.Equal(DesktopUi.AcceptLabel, ui.AcceptShown);

        Frames(ui, [Card([])], Lines);
        Assert.False(Card([]).IsQuestion);
    }

    // Item 3: the status line of the accept of a question.
    [Fact]
    public void The_Accept_Of_A_Question_Says_It_Is_Answered()
    {
        var answered = new ProposalOutcome("accepted", 0, 0);
        Assert.Equal(ProposalOutcome.AnsweredText, answered.Text);
        Assert.Equal(ProposalOutcome.AnsweredText, answered.AppliedText("Panel"));
        Assert.Equal("Applied · Panel rebuilt", new ProposalOutcome("accepted", 1, 1).AppliedText("Panel"));
    }

    // The acceptance of row R39 (ADR-0213 item 8), with a scripted agent: the person selects the panel, the window sends the context,
    // the agent reads GET /context, names that panel in a proposal "remove this", and the window shows the proposal with the panel
    // in amber before the accept; nothing changes before it. Then the agent asks "Is this the piece?", and the accept of the
    // question applies nothing and closes it as accepted.
    [Fact]
    public async Task The_Agent_Names_The_Selected_Panel_And_The_Window_Shows_It_Before_The_Accept()
    {
        var folder = Path.Combine(Path.GetTempPath(), "3de-context-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "documents"));
        try
        {
            string[] args =
            [
                "--port", "0",
                "--file", Path.Combine(folder, "documents", "panel.3de"),
                $"--{DesktopSurface.DocumentFolderSetting}={Path.Combine(folder, "documents")}",
                $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(folder, "unsaved")}",
                $"--Engine:AssetFolder={Path.Combine(folder, "assets")}",
            ];
            var (surface, code, message) = DesktopEngineHost.Start(args, null);
            Assert.True(surface is not null, $"{code}: {message}");
            using var session = surface.Session;
            using (surface)
            {
                using var client = new HttpClient { BaseAddress = new Uri(surface.Address) };
                var created = await surface.Host.Session.Apply(new CreateBoxCommand { SizeX = 600, SizeY = 18, SizeZ = 400 });
                Assert.True(created.Outputs.TryGet<Guid>("bodyId", out var panel));
                var faces = (await surface.Host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = panel })).Result!;
                var face = faces.Faces[0].Reference;

                // The person selects the panel and its first face; the window sends the context.
                IProposalDesk desk = new HostedSession(surface.Host);
                // A camera far enough that each edge of the panel is in front of the eye and in the window.
                var camera = new Camera { ZUp = true, Target = (0, 0, 0), Distance = 3000, YawDegrees = 30, PitchDegrees = 25 };
                var sender = new PersonContextSender();
                var sent = sender.Next(new PersonContextCard(panel, face, null, null, [], PersonContextSender.ViewOf(camera), null, null));
                desk.SendContext(sent!);

                // The scripted agent reads the context and proposes to remove the selected panel.
                using var read = JsonDocument.Parse(await client.GetStringAsync("/context"));
                var selection = read.RootElement.GetProperty("context").GetProperty("selection");
                var named = selection.GetProperty("bodyId").GetGuid();
                Assert.Equal(panel, named);
                Assert.Equal(face.Element, selection.GetProperty("face").GetProperty("element").GetString());
                var target = $"{{\"bodyId\":\"{named}\",\"face\":null,\"edge\":null}}";
                async Task<Guid> Post(string json)
                {
                    using var body = new StringContent(json, Encoding.UTF8, "application/json");
                    using var response = await client.PostAsync("/proposals", body);
                    var text = await response.Content.ReadAsStringAsync();
                    Assert.True(response.StatusCode == System.Net.HttpStatusCode.Created, text);
                    return JsonDocument.Parse(text).RootElement.GetProperty("id").GetGuid();
                }

                await Post($"{{\"summary\":\"Remove this panel from the view\",\"commands\":[{{\"name\":\"SetBodyVisibility\",\"schemaVersion\":1,\"parameters\":{{\"bodyId\":\"{named}\",\"visible\":false}}}}],\"targets\":[{target}]}}");

                // The window shows the proposal with the panel in amber, and the panel is still visible.
                var card = Assert.Single(desk.Waiting());
                Assert.Equal(panel, Assert.Single(card.Targets!).BodyId);
                var lines = TargetOverlay.Of(card.Targets!, id => id == panel ? faces : null, _ => null, camera, Display.X, Display.Y);
                Assert.Equal(faces.Edges.Sum(entry => entry.Segments.Count), lines.Body.Count);
                using (var ui = new DesktopUi(surface.Address, Document.Millimetre))
                {
                    Frames(ui, [card], lines);
                    Assert.Equal(lines.Body.Count, ui.TargetStrokes);
                }

                Assert.True(await surface.Host.Session.Read((document, _) => document.Bodies.Single().Visible));
                Assert.Equal("rejected", desk.Reject(card.Id, "wrong-target", null).State);

                // The question: its accept applies nothing and closes it as accepted.
                var question = await Post($"{{\"summary\":\"Is this the panel?\",\"commands\":[],\"targets\":[{target}]}}");
                Assert.True(Assert.Single(desk.Waiting()).IsQuestion);
                var version = await surface.Host.Session.Read((document, _) => document.Version);
                var answered = await desk.Accept(question, null);
                Assert.Equal(("accepted", 0, 0), (answered.State, answered.Applied, answered.Count));
                Assert.Equal(ProposalOutcome.AnsweredText, answered.Text);
                Assert.Equal(version, await surface.Host.Session.Read((document, _) => document.Version));
                Assert.Empty(desk.Waiting());
            }
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    // Item 1: the context of a frame holds the selection and the focus of BodyActions, the bodies that the window does not draw,
    // the view, the tool and the proposal of the first card.
    [Fact]
    public async Task The_Context_Of_A_Frame_Comes_From_The_Selection_And_The_Window()
    {
        var (host, box, _) = await Box();
        using (host)
        {
            var actions = new BodyActions(host.Session);
            var hidden = new LiveBody(Guid.NewGuid(), "Box", "Hidden", false);
            var camera = Looking();
            var card = Card([new ProposalTarget(box, null, null)]);

            var none = PersonContextSender.CardOf(actions, [Panel, hidden], camera, null, []);
            Assert.Equal((null, null, (Guid?)null), (none.Body, none.Proposal, none.Focus));
            Assert.Equal(hidden.Id, Assert.Single(none.Hidden));

            actions.Select(box);
            actions.ToggleFocus();
            var chosen = PersonContextSender.CardOf(actions, [Panel], camera, PersonContextSender.SnapTool, [card]);
            Assert.Equal((box, box, card.Id, PersonContextSender.SnapTool), (chosen.Body, chosen.Focus, chosen.Proposal, chosen.Tool));
            Assert.Empty(chosen.Hidden);
            Assert.Equal(PersonContextSender.ViewOf(camera), chosen.View);
        }
    }

    // Item 2: the faces of a target body come from one query for each geometry key; a new key asks again, and a body with no key
    // asks nothing.
    [Fact]
    public void The_Faces_Of_A_Target_Are_Asked_Once_For_Each_Key()
    {
        var (body, key) = (Guid.NewGuid(), Guid.NewGuid());
        Guid? current = key;
        var asked = 0;
        var faces = new FacesInfo([], []);
        var cache = new TargetFaces(id => id == body ? current : null, _ => { asked++; return faces; });

        Assert.Same(faces, cache.Of(body));
        Assert.Same(faces, cache.Of(body));
        Assert.Equal(1, asked);
        current = Guid.NewGuid();
        cache.Of(body);
        Assert.Equal(2, asked);
        Assert.Null(cache.Of(Guid.NewGuid()));
        Assert.Equal(2, asked);
    }

    // Item 1: each context that the window can send is a valid message of ADR-0242, with a face, an edge, hidden bodies, a view, a
    // tool and a proposal, so the host keeps it.
    [Fact]
    public void Each_Context_Of_The_Window_Is_A_Valid_Message()
    {
        var host = new EngineHost(new Engine.Geometry.Manifold.ManifoldGeometryBackend());
        try
        {
            var card = new PersonContextCard(Guid.NewGuid(), Top, (Top, Side), Guid.NewGuid(), [Guid.NewGuid()],
                PersonContextSender.ViewOf(Looking()), PersonContextSender.FaceOnFaceTool, Guid.NewGuid());
            var message = HostedSession.MessageOf(card);
            Assert.Null(PersonContext.Refusal(message));
            Assert.Null(host.SetContext(message));
            Assert.Equal((Top, Side), (host.Context!.Selection!.Edge!.First, host.Context.Selection.Edge.Second));
            Assert.Null(HostedSession.MessageOf(card with { Body = null }).Selection);
        }
        finally
        {
            host.Dispose();
        }
    }
}
