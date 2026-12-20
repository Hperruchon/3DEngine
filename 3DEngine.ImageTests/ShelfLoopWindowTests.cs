using System.Text;
using System.Text.Json;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Queries;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Models;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;
using ThreeDEngine.Vulkan;
using Vortice.Vulkan;

namespace ThreeDEngine.ImageTests;

// Row R45 (TASK-0560, the answers of the owner of 2026-12-16): the four acceptance examples of the review of the owner on the PC
// (docs/proposals/2026-12-04-owner-review-pc.md, items 1 to 4) in the window. Each test runs the window of the desktop host: the
// dispatch of the actions and the taps of WindowDispatch on the HostedSession of a real DesktopSurface, so a scripted agent that
// talks HTTP to the same surface sees the same Document. The owner runs the same examples with a real agent, from the run sheet
// docs/guides/r45-the-shelf-with-the-agent.md, and closes the row.
//
// The shelf: the five panels of the open case of the bookcase of K10a (BookcaseCase), each a box with its centre at the origin of
// the Document, which the person moves to its place.
[Collection(DearImGui.Collection)]
public sealed class ShelfLoopWindowTests
{
    private const uint Width = 1280;
    private const uint Height = 720;

    // The name, the size and the centre of each panel, in mm, from BookcaseCase (docs/proposals/2026-11-21-the-bookcase-case-of-k10.md).
    private static readonly (string Name, double SizeX, double SizeY, double SizeZ, double X, double Y, double Z)[] Panels =
    [
        ("Cote gauche", 18, 400, 800, -291, 0, 1000),
        ("Cote droit", 18, 400, 800, 891, 0, 1000),
        ("Bas", 1164, 394, 18, 300, -3, 609),
        ("Haut", 1164, 394, 18, 300, -3, 1391),
        ("Fond", 1164, 6, 800, 300, 197, 1000),
    ];

    // The port of a test: the size of the window, a camera, and no dialog.
    private sealed class Port(Camera camera) : IWindowPort, IFileDialogs
    {
        public VkExtent2D Extent => new(Width, Height);

        public Camera Camera => camera;

        public IFileDialogs Dialogs => this;

        public bool Open(IReadOnlyList<(string Name, string Pattern)> filters, DialogPurpose purpose) => false;

        public bool Save(string filterName, string pattern, DialogPurpose purpose, string? location) => false;
    }

    // The window of the desktop host on a real surface, with no Vulkan window: the scene of a device with no window, the dispatch,
    // and the HTTP address of the surface for the scripted agent.
    private sealed class ShelfWindow : IDisposable
    {
        private readonly List<IDisposable> _owned = [];
        private readonly string _folder;
        private readonly DesktopSurface _surface;
        private readonly GraphicsDevice _device;
        private readonly Dictionary<string, GpuMesh> _meshes = [];
        private readonly Scene _scene = SessionScene.Create();

        public ShelfWindow()
        {
            _folder = Path.Combine(Path.GetTempPath(), "3de-shelf-loop-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_folder, "documents"));
            string[] args =
            [
                "--port", "0",
                "--file", Path.Combine(_folder, "documents", "shelf.3de"),
                $"--{DesktopSurface.DocumentFolderSetting}={Path.Combine(_folder, "documents")}",
                $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(_folder, "unsaved")}",
                $"--Engine:AssetFolder={Path.Combine(_folder, "assets")}",
            ];
            var (surface, code, message) = DesktopEngineHost.Start(args, null);
            Assert.True(surface is not null, $"{code}: {message}");
            _surface = surface;
            Desk = new HostedSession(surface.Host);
            Session = surface.Host.Session;
            Bodies = Own(new SessionBodies(Desk));
            Ui = Own(new DesktopUi(surface.Address, Document.Millimetre));
            Camera = new Camera { ZUp = true, YawDegrees = -60, PitchDegrees = 25, FarPlane = 20000f };
            Actions = new BodyActions(Session);
            Line = new MessageLine();
            var assets = (Engine.Core.Assets.AssetStore?)null;
            Dispatch = new WindowDispatch(new WindowParts(Desk, Bodies, new Port(Camera), Ui, Actions, Line, new StepTexts(), new TurnActions(Session),
                Own(new SessionSketches(Desk)), new SketchActions(Session), Own(new SessionSheets(Desk)), new SheetActions(Session),
                new SheetCommandQueue(), Own(new SessionImages(Desk, assets)), new ImageActions(Session, assets), Desk: Desk));
            _device = new GraphicsDevice("3DEngine.ImageTests", enableValidation: true, window: null);
        }

        public HostedSession Desk { get; }

        public DocumentSession Session { get; }

        public string Address => _surface.Address;

        public SessionBodies Bodies { get; }

        public DesktopUi Ui { get; }

        public Camera Camera { get; }

        public BodyActions Actions { get; }

        public MessageLine Line { get; }

        public WindowDispatch Dispatch { get; }

        private T Own<T>(T item)
        {
            if (item is IDisposable owned)
                _owned.Add(owned);
            return item;
        }

        // The scene takes the changes of the log, as at the start of a frame, and the camera frames the bodies again.
        public void Refresh()
        {
            Bodies.Apply(_scene, _meshes, _device);
            Dispatch.FrameBodies();
        }

        // The five panels, each a box at the origin with its name, as an agent or a script makes them before the person arranges them.
        public async Task<IReadOnlyDictionary<string, Guid>> Boxes()
        {
            var made = new Dictionary<string, Guid>(StringComparer.Ordinal);
            foreach (var panel in Panels)
            {
                var box = Output(await Applied(Session, new CreateBoxCommand { SizeX = panel.SizeX, SizeY = panel.SizeY, SizeZ = panel.SizeZ }), "bodyId");
                await Applied(Session, new RenameBodyCommand { BodyId = box, NewName = panel.Name });
                made[panel.Name] = box;
            }

            return made;
        }

        // The live body of each name.
        public Task<Dictionary<string, Guid>> Named()
            => Session.Read((document, _) => document.Bodies.Where(body => body.Name is not null).ToDictionary(body => body.Name!, body => body.Handle.Id, StringComparer.Ordinal));

        public async Task<Aabb> Box(Guid body) => ((Aabb)(await Session.Query<object>(new GetBoundingBoxQuery { BodyId = body })).Result!);

        // The middle one of the points of the window, on a grid of 4 pixels, where the pick hits the body.
        public SelectIntent TapOn(Guid body)
        {
            var found = new List<SelectIntent>();
            for (var y = 2.0; y < Height; y += 4)
            {
                for (var x = 2.0; x < Width; x += 4)
                {
                    if (Dispatch.Pick(x, y) is { } hit && hit.Id == body)
                        found.Add(new SelectIntent(x, y));
                }
            }

            Assert.True(found.Count > 0, $"No point of the window picks the body {body}.");
            return found[found.Count / 2];
        }

        public Task<List<Command>> Log() => Session.Read((document, _) => document.Log.Select(entry => entry.Command).ToList());

        // A scripted agent posts a proposal to the surface, as a real agent does, and gets its id.
        public async Task<Guid> Propose(string json)
        {
            using var client = new HttpClient { BaseAddress = new Uri(Address) };
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var response = await client.PostAsync("/proposals", content);
            var text = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == System.Net.HttpStatusCode.Created, text);
            var id = JsonDocument.Parse(text).RootElement.GetProperty("id").GetGuid();
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            Assert.NotNull(await _surface.Host.Proposals.Preview(id, limit.Token));
            return id;
        }

        public void Dispose()
        {
            foreach (var mesh in _meshes.Values)
                mesh.Dispose();
            _device.Dispose();
            foreach (var owned in Enumerable.Reverse(_owned))
                owned.Dispose();
            _surface.Session.Dispose();
            _surface.Dispose();
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    // The box of a panel at its place in the table, moved by (dx, dy, dz).
    private static Aabb Placed((string Name, double SizeX, double SizeY, double SizeZ, double X, double Y, double Z) panel, double dx = 0, double dy = 0, double dz = 0)
        => new(panel.X - (panel.SizeX / 2) + dx, panel.Y - (panel.SizeY / 2) + dy, panel.Z - (panel.SizeZ / 2) + dz,
            panel.X + (panel.SizeX / 2) + dx, panel.Y + (panel.SizeY / 2) + dy, panel.Z + (panel.SizeZ / 2) + dz);

    // The person moves each panel to its place with "Move", as on the ring, and fixes the two shelves to the back panel and the two
    // sides to the bottom shelf, with "Fix here" and a tap. Each panel keeps its box. The back panel is the root of the tree.
    private static async Task Arrange(ShelfWindow window)
    {
        await window.Boxes();
        foreach (var panel in Panels)
        {
            var body = (await window.Named())[panel.Name];
            window.Actions.Select(body);
            window.Dispatch.Apply([new MoveBodyAction(body, panel.X, panel.Y, panel.Z)], window.Bodies.Live);
            Assert.Null(window.Line.Text);
        }

        window.Refresh();
        foreach (var (child, parent) in new[] { ("Bas", "Fond"), ("Haut", "Fond"), ("Cote gauche", "Bas"), ("Cote droit", "Bas") })
        {
            var named = await window.Named();
            window.Actions.Select(named[child]);
            window.Dispatch.Apply([new FixHereAction(named[child])], window.Bodies.Live);
            Assert.Equal(JointArm.FixHereMessage, window.Line.Text);
            Assert.True(window.Dispatch.TakeTap(window.TapOn(named[parent]), held: false));
            Assert.True(window.Line.Text is null, window.Line.Text);
            var joint = Assert.IsType<AddJointCommand>((await window.Log())[^1]);
            Assert.Equal((JointRecord.Fixed, named[child], named[parent], true), (joint.Kind, joint.ChildBodyId, joint.ParentBodyId, joint.AsPlaced));
            window.Refresh();
        }
    }

    // Example 1: "arrange a shelf manually, fix its panels together, and retain the exact arrangement. Moving the assembly should
    // preserve all internal relationships." After the four joints each panel has its box of the table, the back panel is free and
    // each other panel is fixed. A move of the back panel by 100 mm moves each panel by 100 mm, and each joint still holds.
    [VulkanImageFact]
    public async Task Example_1_The_Fixed_Shelf_Keeps_Its_Arrangement_And_Moves_As_One()
    {
        using var window = new ShelfWindow();
        await Arrange(window);

        var named = await window.Named();
        foreach (var panel in Panels)
            Assert.Equal(Placed(panel), await window.Box(named[panel.Name]));
        var motions = (await window.Session.Query<FreeMotionsInfo>(new GetFreeMotionsQuery())).Result!.Bodies.ToDictionary(body => body.BodyId);
        Assert.Equal(BodyMotions.Free, motions[named["Fond"]].State);
        foreach (var name in new[] { "Cote gauche", "Cote droit", "Bas", "Haut" })
            Assert.Equal(BodyMotions.Fixed, motions[named[name]].State);

        window.Actions.Select(named["Fond"]);
        window.Dispatch.Apply([new MoveBodyAction(named["Fond"], 100, 0, 0)], window.Bodies.Live);
        Assert.Null(window.Line.Text);
        named = await window.Named();
        foreach (var panel in Panels)
            Assert.Equal(Placed(panel, dx: 100), await window.Box(named[panel.Name]));
        motions = (await window.Session.Query<FreeMotionsInfo>(new GetFreeMotionsQuery())).Result!.Bodies.ToDictionary(body => body.BodyId);
        Assert.All(motions.Values.SelectMany(body => body.Constraints), constraint => Assert.NotEqual(ConstraintStates.Fails, constraint.State));
        Assert.Equal(4, await window.Session.Read((document, _) => document.Joints.Count));
    }

    // The state of each named body: free, partly fixed or fixed.
    private static async Task<Dictionary<string, string>> States(ShelfWindow window)
    {
        var named = await window.Named();
        var motions = (await window.Session.Query<FreeMotionsInfo>(new GetFreeMotionsQuery())).Result!.Bodies.ToDictionary(body => body.BodyId);
        return named.ToDictionary(pair => pair.Key, pair => motions[pair.Value].State, StringComparer.Ordinal);
    }

    // The unresolved rows of the structure view, after the read off the frame ends.
    private static async Task<IReadOnlyList<UnresolvedRow>> Unresolved(ShelfWindow window, int count)
    {
        IReadOnlyList<UnresolvedRow> rows = [];
        for (var attempt = 0; attempt < 300 && rows.Count != count; attempt++)
        {
            rows = window.Actions.Unresolved((await window.Log()).Count);
            if (rows.Count != count)
                await Task.Delay(10);
        }

        return rows;
    }

    // Example 2: "removing a back panel shows which shelves or constraints depend on it and lets the user resolve those
    // dependencies." "Remove" on the back panel opens the card, which names the joint of each shelf that the back panel holds, and
    // sends nothing. "Remove with its joints" removes the back panel and its two joints in one step; the two shelves are then free,
    // and each panel keeps its box. The person fixes the top shelf to the left side with "Fix here", so only the bottom shelf is
    // free. One Undo takes the new joint back, and one more Undo gives the back panel and its two joints back.
    [VulkanImageFact]
    public async Task Example_2_Removing_The_Back_Panel_Shows_Its_Dependants_And_The_Person_Resolves_Them()
    {
        using var window = new ShelfWindow();
        await Arrange(window);
        var named = await window.Named();
        var count = (await window.Log()).Count;

        window.Actions.Select(named["Fond"]);
        window.Dispatch.Apply([new RemoveBodyAction(named["Fond"])], window.Bodies.Live);
        Assert.Equal(count, (await window.Log()).Count);
        var card = window.Ui.RemoveCard!.Value;
        Assert.True(card.Joints);
        Assert.Equal(["Joint fixed with Bas", "Joint fixed with Haut"], card.Lines);

        window.Dispatch.Apply([new ConfirmRemoveAction(named["Fond"], true)], window.Bodies.Live);
        Assert.Null(window.Line.Text);
        named = await window.Named();
        Assert.False(named.ContainsKey("Fond"));
        Assert.Equal(2, await window.Session.Read((document, _) => document.Joints.Count));
        foreach (var panel in Panels.Where(panel => panel.Name != "Fond"))
            Assert.Equal(Placed(panel), await window.Box(named[panel.Name]));
        var states = await States(window);
        Assert.Equal((BodyMotions.Free, BodyMotions.Free, BodyMotions.Fixed, BodyMotions.Fixed),
            (states["Bas"], states["Haut"], states["Cote gauche"], states["Cote droit"]));
        Assert.Empty(await Unresolved(window, 0));

        window.Refresh();
        window.Actions.Select(named["Haut"]);
        window.Dispatch.Apply([new FixHereAction(named["Haut"])], window.Bodies.Live);
        Assert.True(window.Dispatch.TakeTap(window.TapOn(named["Cote gauche"]), held: false));
        Assert.True(window.Line.Text is null, window.Line.Text);
        states = await States(window);
        Assert.Equal((BodyMotions.Free, BodyMotions.Fixed), (states["Bas"], states["Haut"]));
        Assert.Equal(Placed(Panels.Single(panel => panel.Name == "Haut")), await window.Box(named["Haut"]));

        window.Dispatch.Apply([new UndoAction()], window.Bodies.Live);
        Assert.Equal(2, await window.Session.Read((document, _) => document.Joints.Count));
        window.Dispatch.Apply([new UndoAction()], window.Bodies.Live);
        Assert.True((await window.Named()).ContainsKey("Fond"));
        Assert.Equal(4, await window.Session.Read((document, _) => document.Joints.Count));
    }

    // A scripted agent: opens a fork, sends commands to it, and asks for a review. Each command gives its outputs.
    private sealed class Agent(string address) : IDisposable
    {
        private readonly HttpClient _client = new() { BaseAddress = new Uri(address) };

        public async Task<JsonElement> Post(string route, string json)
        {
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var response = await _client.PostAsync(route, content);
            var text = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"{route} gave {response.StatusCode}: {text}");
            return JsonDocument.Parse(text).RootElement.Clone();
        }

        public Task<string> Get(string route) => _client.GetStringAsync(route);

        public Task Close() => _client.DeleteAsync("/fork");

        // One command on the fork, and the output bodyId when the command gives one.
        public async Task<Guid?> Command(string name, string parameters)
        {
            var result = await Post("/fork/commands", $"{{\"name\":\"{name}\",\"schemaVersion\":1,\"parameters\":{parameters}}}");
            return result.TryGetProperty("outputs", out var outputs) && outputs.ValueKind == JsonValueKind.Object
                && outputs.TryGetProperty("bodyId", out var body) ? body.GetGuid() : null;
        }

        // A middle shelf of this width at z 1000 between the two sides, in a new fork, and the review of the fork.
        public async Task<Guid> MiddleShelf(double width, string summary)
        {
            await Post("/fork", "{}");
            var box = await Command("CreateBox", $"{{\"sizeX\":{width.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"sizeY\":394,\"sizeZ\":18}}");
            var placed = await Command("Translate", $"{{\"bodyId\":\"{box}\",\"dx\":300,\"dy\":-3,\"dz\":1000}}");
            await Command("RenameBody", $"{{\"bodyId\":\"{placed}\",\"name\":\"Milieu\"}}");
            return (await Post("/fork/review", $"{{\"summary\":\"{summary}\"}}")).GetProperty("id").GetGuid();
        }

        public void Dispose() => _client.Dispose();
    }

    // The preview of the proposal, when its fork is complete.
    private static async Task<PreviewCard> Preview(ShelfWindow window, Guid id)
    {
        for (var attempt = 0; attempt < 600; attempt++)
        {
            if (window.Desk.Preview(id) is { Current: true } card)
                return card;
            await Task.Delay(20);
        }

        throw new InvalidOperationException($"No preview of the proposal {id}.");
    }

    // Example 3: "an agent proposes a shelf arrangement; the user inspects its appearance, dimensions, and interference results
    // before accepting." The agent proposes a middle shelf 16 mm too wide. The preview shows the new shelf, its size and the two
    // pairs that now overlap, and Accept says "· 2 new faults"; the Document does not change. The person rejects it with the reason
    // "wrong value", and the agent reads the answer. The agent proposes the shelf again at the width of the opening; the preview
    // shows two pairs that touch and no fault, and the accept adds the shelf at its place.
    [VulkanImageFact]
    public async Task Example_3_The_Person_Inspects_The_Proposal_Of_The_Agent_Before_The_Accept()
    {
        using var window = new ShelfWindow();
        await Arrange(window);
        using var agent = new Agent(window.Address);
        var version = await window.Session.Read((document, _) => document.Version);

        var wide = await agent.MiddleShelf(1180, "A middle shelf");
        var card = Assert.Single(window.Desk.Waiting());
        var preview = await Preview(window, wide);
        var lines = DesktopUi.PreviewLinesOf(preview, card, window.Bodies.Live, "mm").Select(line => line.Text).ToList();
        Assert.Equal((2, 0, 0), DesktopUi.Consequence(preview));
        Assert.Equal(["Accept", "· 2 new faults"], DesktopUi.AcceptLines(preview));
        // A check line names the two bodies in the order of their identifiers.
        foreach (var side in new[] { "Cote gauche", "Cote droit" })
            Assert.Contains(lines, line => line.Contains("Milieu", StringComparison.Ordinal) && line.Contains(side, StringComparison.Ordinal) && line.EndsWith("overlapping", StringComparison.Ordinal));
        Assert.Contains("Size 1180 x 394 x 18", lines);
        Assert.Equal(version, await window.Session.Read((document, _) => document.Version));

        window.Dispatch.Cards = window.Desk.Waiting();
        window.Dispatch.Apply([new RejectProposalAction(wide, "wrong-value", "The shelf is 16 mm too wide.")], window.Bodies.Live);
        Assert.Empty(window.Desk.Waiting());
        var answer = await agent.Get($"/proposals/{wide}");
        Assert.Contains("wrong-value", answer, StringComparison.Ordinal);
        Assert.Contains("16 mm too wide", answer, StringComparison.Ordinal);
        await agent.Close();

        var right = await agent.MiddleShelf(1164, "A middle shelf at the width of the opening");
        card = Assert.Single(window.Desk.Waiting());
        preview = await Preview(window, right);
        Assert.Equal((0, 0, 0), DesktopUi.Consequence(preview));
        Assert.Equal(["Accept"], DesktopUi.AcceptLines(preview));
        Assert.Contains("Size 1164 x 394 x 18", DesktopUi.PreviewLinesOf(preview, card, window.Bodies.Live, "mm").Select(line => line.Text));
        // The frame gives the dispatch the cards and the preview that it shows, so the accept compares with what the person saw.
        (window.Dispatch.Cards, window.Dispatch.ShownPreview) = (window.Desk.Waiting(), preview);
        window.Dispatch.Apply([new AcceptProposalAction(right)], window.Bodies.Live);
        var outcome = await window.Dispatch.ProposalAccept!;
        Assert.True(outcome.State == "accepted", outcome.Text);
        var named = await window.Named();
        Assert.Equal(new Aabb(-282, -200, 991, 882, 194, 1009), await window.Box(named["Milieu"]));
    }

    // Example 4: "selecting a panel and saying 'remove this' identifies that panel reliably and previews the consequences." The
    // person selects the back panel and the window sends the context. The scripted agent reads GET /context, sends RemoveBody of
    // that panel to its fork, and asks for the review with the panel as its target (TASK-0562), as the guide
    // tells a real agent. The window shows the panel as the target, the preview says that the panel goes
    // and names the joint of each shelf that becomes unresolved, and Accept counts them. The accept removes the back panel, and the
    // structure view lists its two joints as unresolved.
    [VulkanImageFact]
    public async Task Example_4_Remove_This_Names_The_Selected_Panel_And_Previews_The_Consequences()
    {
        using var window = new ShelfWindow();
        await Arrange(window);
        var named = await window.Named();
        window.Actions.Select(named["Fond"]);
        var sender = new PersonContextSender();
        window.Desk.SendContext(sender.Next(new PersonContextCard(named["Fond"], null, null, null, [], PersonContextSender.ViewOf(window.Camera), null, null))!);

        using var agent = new Agent(window.Address);
        using var context = JsonDocument.Parse(await agent.Get("/context"));
        var target = context.RootElement.GetProperty("context").GetProperty("selection").GetProperty("bodyId").GetGuid();
        Assert.Equal(named["Fond"], target);
        await agent.Post("/fork", "{}");
        await agent.Command("RemoveBody", $"{{\"bodyId\":\"{target}\"}}");
        var id = (await agent.Post("/fork/review", $"{{\"summary\":\"Remove this panel\",\"targets\":[{{\"bodyId\":\"{target}\",\"face\":null,\"edge\":null}}]}}"))
            .GetProperty("id").GetGuid();

        var card = Assert.Single(window.Desk.Waiting());
        Assert.Equal(named["Fond"], Assert.Single(card.Targets!).BodyId);
        var preview = await Preview(window, id);
        Assert.Equal([named["Fond"]], preview.Bodies!.Removed.Select(body => body.Handle.Id));
        Assert.Equal(["Accept", "· 1 body goes", "· 2 become unresolved"], DesktopUi.AcceptLines(preview));
        var lines = DesktopUi.PreviewLinesOf(preview, card, window.Bodies.Live, "mm").Select(line => line.Text).ToList();
        Assert.Contains("Joint fixed with Bas", lines);
        Assert.Contains("Joint fixed with Haut", lines);
        Assert.True((await window.Named()).ContainsKey("Fond"));

        (window.Dispatch.Cards, window.Dispatch.ShownPreview) = (window.Desk.Waiting(), preview);
        window.Dispatch.Apply([new AcceptProposalAction(id)], window.Bodies.Live);
        var outcome = await window.Dispatch.ProposalAccept!;
        Assert.True(outcome.State == "accepted", outcome.Text);
        // The run of R45 of 2026-12-17 (TASK-0561): the line after the accept says that the selected panel went.
        Assert.True(window.Dispatch.AcceptedBodyRemoved);
        Assert.Equal("Applied · Fond removed", outcome.AppliedText("Fond", window.Dispatch.AcceptedBodyRemoved));
        Assert.False((await window.Named()).ContainsKey("Fond"));
        var rows = await Unresolved(window, 2);
        Assert.Equal(["Joint fixed with Bas", "Joint fixed with Haut"], rows.Select(row => row.Text));
        Assert.All(rows, row => Assert.True(row.Removable));
    }
}
