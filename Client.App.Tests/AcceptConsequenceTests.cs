using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Preview;
using Design.Core.Queries;
using Client.Core.Input;
using Client.App;
using Client.Desktop;
using Client.App.Ui;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0218 (phase R43, TASK-0527): the consequence on Accept. From the shown preview, Accept says "· N new faults", "· M bodies
// go" and "· K not checked" for each count above 0, each on a line under the word, and no count while the preview is not
// current. The header of the panel says what the preview never checks. In "Both" a body that goes has a dotted grey outline and
// the word "goes". ADR-0218 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class AcceptConsequenceTests
{
    private static readonly DocumentLine File = new("shelf", null);
    private static readonly Guid Proposal = Guid.Parse("95000000-0000-0000-0000-0000000000a1");
    private static readonly Guid Back = Guid.Parse("95000000-0000-0000-0000-000000000001");
    private static readonly Guid Shelf = Guid.Parse("95000000-0000-0000-0000-000000000002");
    private static readonly Guid Post = Guid.Parse("95000000-0000-0000-0000-000000000003");

    private static readonly LiveBody[] Bodies =
    [
        new(Back, "Box", "Back panel", true),
        new(Shelf, "Extrude", "Shelf", true),
        new(Post, "Box", "Post", true),
    ];

    private static BodyRecord Record(Guid id, string name) => new(new BodyHandle(id), "Box", name, true, Guid.NewGuid());

    // The state of a pair: a class of the check, with its fault, or the state limit with no check.
    private static PairState State(PairClass kind, bool fault = false)
        => new(kind switch { PairClass.Apart => PairStates.Apart, PairClass.Touching => PairStates.Touching, _ => PairStates.Overlapping },
            new PairCheck(Shelf, Post, kind, kind == PairClass.Overlapping ? 10 : 0, null, 0, null, null, !fault && kind == PairClass.Overlapping, fault, false, CheckBasis.Guaranteed), null);

    private static readonly PairState Limit = new(PairStates.Limit, null, null);

    private static PreviewCard Card(IReadOnlyList<BodyRecord> removed, IReadOnlyList<PairChange> checks, bool current = true)
        => new(Proposal, 7, current, null, null, null, new BodyDifferences([], removed, []), [], [], checks, [], 0);

    // The row of the roadmap: the proposal removes the back panel, and the post now overlaps the shelf.
    private static PreviewCard Row(bool current = true)
        => Card([Record(Back, "Back panel")], [new PairChange(Shelf, Post, State(PairClass.Apart), State(PairClass.Overlapping, fault: true))], current);

    private static ProposalCard Waiting() => new(Proposal, "Remove the back panel", ["Subtract a b"]);

    // The ring of the selected body has its centre at the middle across, at 0.72 of the height, or at the place that a test gives.
    private static void Step(WindowUi ui, Vector2 display, PreviewCard? preview, Guid? selection = null, params InputSample[] samples)
        => Step(ui, display, preview, selection, null, samples);

    private static void Step(WindowUi ui, Vector2 display, PreviewCard? preview, Guid? selection, Vector2? centre, params InputSample[] samples)
    {
        ui.ShowProposalPreview(preview);
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, Bodies, selection, File, ringCentre: selection is null ? null : centre ?? display * new Vector2(0.5f, 0.72f), proposals: [Waiting()]);
    }

    private static void Steps(WindowUi ui, Vector2 display, PreviewCard? preview, Guid? selection = null, Vector2? centre = null)
    {
        for (var i = 0; i < 3; i++)
            Step(ui, display, preview, selection, centre);
    }

    private static Vector4 Item(WindowUi ui, string item) => ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");

    private static bool Meets(Vector4 a, Vector4 b) => a.X < b.Z && b.X < a.Z && a.Y < b.W && b.Y < a.W;

    // Item 1: N counts the pairs that become a fault, M the removed bodies, K the pairs in the state limit after the commands.
    // An intended overlap, a pair that was a fault before and a touch are no new fault. One gives "1 new fault" and "1 body goes".
    [Fact]
    public void The_Counts_Come_From_The_Preview()
    {
        Assert.Equal((1, 1, 0), WindowUi.Consequence(Row()));
        Assert.Equal(["Accept", "· 1 new fault", "· 1 body goes"], WindowUi.AcceptLines(Row()));

        var checks = new List<PairChange>
        {
            new(Shelf, Post, null, State(PairClass.Overlapping, fault: true)),
            new(Back, Post, State(PairClass.Touching), State(PairClass.Overlapping, fault: true)),
            new(Back, Shelf, State(PairClass.Apart), State(PairClass.Overlapping)),
            new(Shelf, Back, State(PairClass.Overlapping, fault: true), State(PairClass.Overlapping, fault: true) with { Error = null }),
            new(Post, Back, State(PairClass.Apart), State(PairClass.Touching)),
            new(Post, Shelf, State(PairClass.Apart), Limit),
            new(Back, Back, Limit, State(PairClass.Apart)),
        };
        var many = Card([Record(Back, "Back panel"), Record(Post, "Post")], checks);
        Assert.Equal((2, 2, 1), WindowUi.Consequence(many));
        Assert.Equal(["Accept", "· 2 new faults", "· 2 bodies go", "· 1 not checked"], WindowUi.AcceptLines(many));
        Assert.Equal(["Accept", "· 1 not checked"], WindowUi.AcceptLines(Card([], [new PairChange(Shelf, Post, State(PairClass.Apart), Limit)])));

        // No count with no preview, while the preview is not current, for a failed preview and for a preview that stops.
        Assert.Equal(["Accept"], WindowUi.AcceptLines(null));
        Assert.Equal(["Accept"], WindowUi.AcceptLines(Row(current: false)));
        Assert.Equal(["Accept"], WindowUi.AcceptLines(Row() with { Error = "E-API-PREVIEW-FAILED" }));
        Assert.Equal(["Accept"], WindowUi.AcceptLines(Row() with { FailedIndex = 0, FailedCode = "E-GEOM-BODY-FAULTED" }));
        Assert.Equal(["Accept"], WindowUi.AcceptLines(Card([], [])));
    }

    // The acceptance of row R43: the proposal that removes the back panel and makes one overlap shows "Accept · 1 new fault ·
    // 1 body goes", with the counts under the word, in the amber of a proposal; a tap on a count accepts. While the panel says
    // "updating" Accept shows no count, and the preview of another proposal gives none.
    [Theory]
    [InlineData(1280, 720, false)]
    [InlineData(1280, 720, true)]
    [InlineData(1920, 1080, true)]
    public void Accept_Says_The_New_Fault_And_The_Body_That_Goes(int width, int height, bool selected)
    {
        var display = new Vector2(width, height);
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var selection = selected ? Shelf : (Guid?)null;
        Steps(ui, display, Row(), selection);

        Assert.Equal("Accept · 1 new fault · 1 body goes", ui.AcceptShown);
        var label = Item(ui, WindowUi.ProposalAcceptWordItem);
        var circle = Item(ui, WindowUi.ProposalAcceptItem);
        Assert.True(label.X > circle.Z && label.Y < (circle.Y + circle.W) / 2f, $"The label {label} does not start right of Accept {circle} at its middle.");
        var line = ui.ProposalWords[0].W - ui.ProposalWords[0].Y;
        Assert.True(Math.Abs(label.W - label.Y - (3 * line)) < 0.5f, $"The label {label} is not three lines of {line} pixels high.");
        // The targets of Accept are the box of the word and the box of the counts, and the label holds both.
        var parts = ui.ProposalWords.Skip(1).ToList();
        Assert.Equal(2, parts.Count);
        Assert.Equal(label, new Vector4(parts.Min(part => part.X), parts.Min(part => part.Y), parts.Max(part => part.Z), parts.Max(part => part.W)));

        // A tap on the last count, under the word, accepts.
        var count = new Vector2(label.X + 20f, label.W - 4f);
        Step(ui, display, Row(), selection, new PointerSample(DeviceKind.Touch, 1, 3UL, count.X, count.Y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Down, 0));
        Step(ui, display, Row(), selection, new PointerSample(DeviceKind.Touch, 1, 3UL, count.X, count.Y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Up, 0));
        Step(ui, display, Row(), selection);
        Assert.Equal([new AcceptProposalAction(Proposal)], ui.TakeActions());

        Steps(ui, display, Row(current: false), selection);
        Assert.Equal("Accept", ui.AcceptShown);
        Steps(ui, display, Row() with { Proposal = Guid.NewGuid() }, selection);
        Assert.Equal("Accept", ui.AcceptShown);
    }

    // The longest label, three counts of two digits, against the rule of ADR-0136 item 1, at 11 landscape sizes, at 30 places of
    // the ring of a body and with the ring of the part: wherever the word alone lies in the display, on no target of a tool of
    // the ring and on no window, Accept and its label do too. The rule tests the whole label, so the arc ends earlier, down to
    // 255 degrees, when the label needs it. At 640 by 360 with the ring of the part no angle frees the word alone.
    [Fact]
    public void The_Longest_Label_Lies_On_No_Tool()
    {
        var twelve = Enumerable.Range(0, 12).ToList();
        var longest = Card([.. twelve.Select(i => Record(Guid.NewGuid(), $"Board {i}"))],
            [.. twelve.Select(_ => new PairChange(Guid.NewGuid(), Guid.NewGuid(), State(PairClass.Apart), State(PairClass.Overlapping, fault: true))),
             .. twelve.Select(_ => new PairChange(Guid.NewGuid(), Guid.NewGuid(), State(PairClass.Apart), Limit))]);
        Assert.Equal(["Accept", "· 12 new faults", "· 12 bodies go", "· 12 not checked"], WindowUi.AcceptLines(longest));

        var (places, tested) = (0, 0);
        var over = new List<string>();
        foreach (var (width, height) in new[] { (1920, 1080), (1440, 900), (1366, 768), (1280, 720), (1024, 640), (960, 540), (900, 600), (800, 600), (800, 480), (720, 480), (640, 360) })
        {
            var display = new Vector2(width, height);
            var bars = new WindowFrame(WindowTexts.Of(System.Globalization.CultureInfo.InvariantCulture)).Reserve(Vector4.Zero, display, home: false, waits: false);
            var centres = new[] { 0.2f, 0.35f, 0.5f, 0.65f, 0.8f }.SelectMany(x => new[] { 0.2f, 0.3f, 0.45f, 0.6f, 0.72f, 0.85f }.Select(y => (Vector2?)new Vector2(display.X * x, bars.Y + ((display.Y - bars.Y - bars.W) * y))));
            foreach (var (selection, centre) in centres.Select(centre => ((Guid?)Shelf, centre)).Append((null, null)))
            {
                using var plain = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
                Steps(plain, display, null, selection, centre);
                using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
                Steps(ui, display, longest, selection, centre);
                Assert.Equal("Accept · 12 new faults · 12 bodies go · 12 not checked", ui.AcceptShown);
                var label = Item(ui, WindowUi.ProposalAcceptWordItem);
                places++;
                if (!Free(plain) || !Inside(Item(plain, WindowUi.ProposalAcceptWordItem), display))
                    continue;
                tested++;
                Assert.True(Inside(label, display), $"{width}x{height} at {centre}: the label {label} is out of the display.");
                Assert.True(Free(ui, line: false), $"{width}x{height} at {centre}: the label {label} lies on a tool or a window.");
                if (!Free(ui))
                    over.Add($"{width}x{height} {centre}");
            }
        }

        // Row B2.7: the bar of the top puts the command line lower. With the middle of the ring high at the right, the counts can lie on the command
        // line, and on nothing else. Rows B2.9 and B2.13 replace the two.
        Assert.True(over.Count <= 20, $"{over.Count} of {tested}: {string.Join("; ", over)}");
        Assert.Equal(11 * 31, places);
        Assert.True(tested >= places / 2, $"The word alone lies on a tool or a window at {places - tested} of {places} places.");
    }

    private static bool Inside(Vector4 box, Vector2 display) => box.X >= 0f && box.Z <= display.X && box.Y >= 0f && box.W <= display.Y;

    // True when the circle of Accept and each part of its label lie on no target of a tool of the ring and on no window but the preview panel, which ends
    // left of the targets of the ring and lies under the arc.
    private static bool Free(WindowUi ui, bool line = true)
    {
        var parts = ui.ProposalWords.Skip(1).Append(Item(ui, WindowUi.ProposalAcceptItem)).ToList();
        var tools = ui.RingLabels.Select(ui.RingTarget).OfType<Vector4>().ToList();
        var windows = ui.PanelRectangles.Concat(ui.FixedRectangles).Where(panel => (ui.PreviewRectangle is not { } preview || panel != preview) && (line || panel.Y is not (80f or 68f))).ToList();
        return !parts.Any(part => tools.Any(tool => Meets(tool, part)) || windows.Any(window => Meets(window, part)));
    }

    // Item 2: the header of the panel says what the preview never checks, wrapped under the title and above the switch.
    [Fact]
    public void The_Header_Of_The_Panel_Says_What_The_Preview_Never_Checks()
    {
        var display = new Vector2(1280, 720);
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        Steps(ui, display, Row());

        var lines = ui.PreviewTexts.Where(entry => entry.Key == WindowUi.PreviewNeverItem || entry.Key.StartsWith(WindowUi.PreviewNeverItem + ":", StringComparison.Ordinal))
            .OrderBy(entry => entry.Key.Length).ThenBy(entry => entry.Key, StringComparer.Ordinal).Select(entry => entry.Value).ToList();
        Assert.Equal(WindowUi.PreviewNeverText, string.Join(' ', lines));
        Assert.True(lines.Count >= 2, "The header is one line, so the test does not see the wrap.");
        var (title, first, last) = (Item(ui, WindowUi.PreviewTitleItem), Item(ui, WindowUi.PreviewNeverItem), Item(ui, $"{WindowUi.PreviewNeverItem}:{lines.Count - 1}"));
        Assert.True(first.Y > title.Y && last.W <= Item(ui, WindowUi.PreviewSwitchItem(PreviewMode.Before)).Y, $"The header {first} to {last} is not between the title {title} and the switch.");
        var panel = ui.PreviewRectangle ?? throw new InvalidOperationException("No panel.");
        Assert.True(last.Z <= panel.Z, $"The header {last} passes the panel {panel}.");
    }

    // Item 3: in "Both" each body that goes has the word "goes" 6 pixels above the top of its box on the screen; "Before" and "After" have none, and
    // a body that the proposal keeps has none.
    [Fact]
    public void In_Both_A_Body_That_Goes_Has_The_Word_Goes()
    {
        var display = new Vector2(1280, 720);
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var at = new Vector2(400, 380);
        ui.ShowGoing([(Back, at), (Shelf, new Vector2(500, 380))]);
        Steps(ui, display, Row());

        Assert.Equal(PreviewMode.Both, ui.PreviewMode);
        var word = Item(ui, WindowUi.PreviewGoesItem(Back));
        Assert.Equal(WindowUi.PreviewGoesText, ui.PreviewTexts[WindowUi.PreviewGoesItem(Back)]);
        Assert.True(Math.Abs(((word.X + word.Z) / 2f) - at.X) < 0.5f && Math.Abs(word.W - (at.Y - 6f)) < 0.5f, $"The word {word} does not end 6 pixels above {at}.");
        Assert.Null(ui.ItemRectangle(WindowUi.PreviewGoesItem(Shelf)));

        foreach (var mode in new[] { PreviewMode.After, PreviewMode.Before, PreviewMode.Both })
        {
            var tap = Item(ui, WindowUi.PreviewSwitchItem(mode));
            var middle = new Vector2((tap.X + tap.Z) / 2f, (tap.Y + tap.W) / 2f);
            Step(ui, display, Row(), null, new PointerSample(DeviceKind.Mouse, 1, 0, middle.X, middle.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Down, 0));
            Step(ui, display, Row(), null, new PointerSample(DeviceKind.Mouse, 1, 0, middle.X, middle.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Up, 1_000_000));
            Steps(ui, display, Row());
            Assert.Equal(mode, ui.PreviewMode);
            Assert.Equal(mode == PreviewMode.Both, ui.ItemRectangle(WindowUi.PreviewGoesItem(Back)) is not null);
        }
    }

    // ADR-0260 item 1 (phase P0.224, TASK-0576): a word "goes" whose first place meets a text or a control of the proposal goes up
    // until it meets none of them. Register entry R-0102: in the run of R45 the word covered the summary of the proposal.
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(360, 640)]
    public void The_Word_Goes_Does_Not_Cover_The_Proposal(int width, int height)
    {
        var display = new Vector2(width, height);
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        Steps(ui, display, Row());
        List<Vector4> Texts() => [.. ui.ItemRectangles.Where(entry => entry.Key.StartsWith("Proposal:", StringComparison.Ordinal)).Select(entry => entry.Value)];
        var caption = Texts().OrderBy(rectangle => rectangle.Y).First();
        var at = new Vector2((caption.X + caption.Z) / 2f, caption.Y + 8f);
        ui.ShowGoing([(Back, at)]);
        Steps(ui, display, Row());

        var word = Item(ui, WindowUi.PreviewGoesItem(Back));
        var plate = new Vector4(word.X - 6f, word.Y - 2f, word.Z + 6f, word.W + 2f);
        Assert.All(Texts(), text => Assert.False(Meets(plate, text), $"The word {word} meets {text}."));
        Assert.True(word.Y >= 0f && word.W <= display.Y, $"The word {word} is outside the display {display}.");

        Assert.Equal(100f, WindowUi.FreeHeight(new Vector2(50, 100), new Vector2(30, 14), [new Vector4(0, 0, 200, 40)]));
        Assert.Equal(40f - 6f - 14f - 2f, WindowUi.FreeHeight(new Vector2(50, 30), new Vector2(30, 14), [new Vector4(0, 40, 200, 60)]));
        Assert.Equal(60f + 6f + 2f, WindowUi.FreeHeight(new Vector2(50, 10), new Vector2(30, 14), [new Vector4(0, 10, 200, 60)]));
    }

    private static Guid Out(CommandResult result, string name)
    {
        Assert.True(result.Outputs.TryGet<Guid>(name, out var value), $"{result.CommandName}: {result.Error?.Code} {result.Error?.Message}");
        return value;
    }

    // The counts from the fork of a real proposal, and the pictures. A shelf of 60 by 40 by 10 and a post of 10 by 10 by 10 at
    // z 15 to 25 above it. The proposal moves the post down by 15 with Translate, which consumes the post and makes a new body, so
    // the post goes and the new post overlaps the shelf: "Accept · 1 new fault · 1 body goes". Until TASK-0559 (ADR-0246) the
    // engine had no command that removes one body alone. In "Both" about half of the points along the edges of the post that
    // goes are grey; in "Before" none is. The validation layer gives no message.
    [VulkanImageFact]
    public async Task The_Fork_Gives_The_Counts_And_The_Body_That_Goes_Has_A_Dotted_Grey_Outline()
    {
        var messagesBefore = GraphicsDevice.ValidationMessageCount;
        const uint width = 1280, height = 720;
        await Hosted(async surface =>
        {
            var session = surface.Host.Session;
            var shelf = Out(await session.Apply(new CreateBoxCommand { SizeX = 60, SizeY = 40, SizeZ = 10 }), "bodyId");
            await session.Apply(new RenameBodyCommand { BodyId = shelf, NewName = "Shelf" });
            var box = Out(await session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }), "bodyId");
            var post = Out(await session.Apply(new TranslateCommand { BodyId = box, Dx = 0, Dy = 0, Dz = 20 }), "bodyId");
            await session.Apply(new RenameBodyCommand { BodyId = post, NewName = "Post" });
            var id = await PostProposal(surface, $"{{\"summary\":\"Lower the post\",\"commands\":[{{\"name\":\"Translate\",\"schemaVersion\":1,\"parameters\":{{\"bodyId\":\"{post}\",\"dx\":0,\"dy\":0,\"dz\":-15}}}}]}}");
            var desk = new HostedSession(surface.Host);
            var preview = desk.Preview(id) ?? throw new InvalidOperationException("No preview.");
            Assert.Equal([post], preview.Bodies?.Removed.Select(body => body.Handle.Id));
            Assert.Equal((1, 1, 0), WindowUi.Consequence(preview));

            using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
            var scene = SessionScene.Create();
            var camera = scene.Cameras[0];
            var display = new Vector2(width, height);
            var pictures = new Dictionary<string, byte[]>();
            using (var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true))
            {
                using var target = new OffscreenTarget(device, new VkExtent2D(width, height));
                using var renderer = new SceneRenderer(device, target.RenderPass, desk);
                using var panelRenderer = new UiRenderer(device, target.RenderPass);
                var (atlasWidth, atlasHeight, rgba) = ui.FontAtlas();
                ui.SetFontTexture(panelRenderer.CreateTexture(atlasWidth, atlasHeight, rgba));
                renderer.Update(scene, camera, (float)width / height);
                var bounds = renderer.Bounds ?? throw new InvalidOperationException("No bounds.");
                camera.Frame(bounds.Min, bounds.Max, (float)width / height);

                foreach (var mode in new[] { PreviewMode.Before, PreviewMode.Both })
                {
                    renderer.ProposalPreview = new PreviewDraw(preview, mode);
                    renderer.Update(scene, camera, (float)width / height);
                    await renderer.PreviewMeshes.Preparing;
                    renderer.Update(scene, camera, (float)width / height);
                    pictures[mode.ToString()] = target.Render((commandBuffer, framebuffer, extent) => renderer.Record(commandBuffer, framebuffer, extent, scene, camera));
                }

                // The window as the person sees it, with the word "goes" over the top of the box of the post on the screen, as the
                // host gives it.
                var box10 = renderer.BoxOf(post) ?? throw new InvalidOperationException("The post has no mesh.");
                var corners = new[] { box10.Min.X, box10.Max.X }.SelectMany(x => new[] { box10.Min.Y, box10.Max.Y }.SelectMany(y => new[] { box10.Min.Z, box10.Max.Z }.Select(z => (x, y, z))))
                    .Select(corner => SketchOverlay.Segment(camera, width, height, corner, corner)?.A ?? throw new InvalidOperationException("A corner of the post is behind the eye.")).ToList();
                var at = new Vector2((corners.Min(corner => corner.X) + corners.Max(corner => corner.X)) / 2f, corners.Min(corner => corner.Y));
                var cards = ProposedValues.Named(desk.Waiting(), [], renderer.LiveBodies, null);
                var data = UiDrawData.Empty;
                ui.ShowGoing([(post, at)]);
                for (var frame = 0; frame < 3; frame++)
                {
                    ui.ShowProposalPreview(preview);
                    ui.Route([]);
                    data = ui.Frame(1f / 60f, display, Vector2.One, renderer.LiveBodies, null, File, proposals: cards);
                }

                Assert.Equal("Accept · 1 new fault · 1 body goes", ui.AcceptShown);
                Assert.NotNull(ui.ItemRectangle(WindowUi.PreviewGoesItem(post)));
                renderer.ProposalPreview = new PreviewDraw(preview, ui.PreviewMode);
                pictures["window"] = target.Render((commandBuffer, framebuffer, extent) => renderer.Record(commandBuffer, framebuffer, extent, scene, camera,
                    overlay => panelRenderer.Record(overlay, extent, data, 0)));
            }

            foreach (var (name, pixels) in pictures)
                Save(pixels, width, height, $"accept-consequence-{name.ToLowerInvariant()}-{width}x{height}.png");

            // The post that goes: a cube of 10 at z 15 to 25.
            var gone = Cube(10, 20);
            var (before, both) = (GreyAlong(pictures["Before"], width, height, camera, gone), GreyAlong(pictures["Both"], width, height, camera, gone));
            Assert.True(before < 0.05, $"{before:P0} of the points along the edges of the post are grey before.");
            Assert.True(both is > 0.2 and < 0.8, $"{both:P0} of the points along the edges of the post are grey with both.");
        });

        Assert.True(GraphicsDevice.ValidationMessageCount == messagesBefore,
            $"The validation layer gave {GraphicsDevice.ValidationMessageCount - messagesBefore} messages:\n"
            + string.Join("\n", GraphicsDevice.ValidationMessages.Skip(messagesBefore)));
    }

    // A cube of the size with its centre at (0, 0, z), as 12 triangles.
    private static Design.Contracts.Geometry.Tessellation Cube(double size, double z)
    {
        var h = size / 2;
        double[] positions = [-h, -h, z - h, h, -h, z - h, h, h, z - h, -h, h, z - h, -h, -h, z + h, h, -h, z + h, h, h, z + h, -h, h, z + h];
        uint[] indices = [0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7, 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7];
        return new Design.Contracts.Geometry.Tessellation(positions, indices);
    }

    // The share of the points along the middle of each feature edge of the shape whose pixel is the grey of an outline that goes:
    // the three channels near one another and near the grey, not the light line of a body and not the blue of its fill.
    private static double GreyAlong(byte[] pixels, uint width, uint height, Client.Core.Models.Camera camera, Design.Contracts.Geometry.Tessellation shape)
    {
        var grey = ((int)MathF.Round(SceneRenderer.GoneColour.X * 255f), (int)MathF.Round(SceneRenderer.GoneColour.Y * 255f), (int)MathF.Round(SceneRenderer.GoneColour.Z * 255f));
        var (covered, samples) = (0, 0);
        var positions = shape.Positions;
        foreach (var (a, b) in EdgeLines.Feature(positions, shape.Indices))
        {
            var from = (positions[3 * a], positions[(3 * a) + 1], positions[(3 * a) + 2]);
            var to = (positions[3 * b], positions[(3 * b) + 1], positions[(3 * b) + 2]);
            if (SketchOverlay.Segment(camera, width, height, from, to) is not { } segment)
                continue;
            var length = Vector2.Distance(segment.A, segment.B);
            if (length < 30f)
                continue;
            for (var t = 0.1f; t <= 0.9f; t += 1f / length)
            {
                var point = Vector2.Lerp(segment.A, segment.B, t);
                var (column, row) = ((int)MathF.Round(point.X), (int)MathF.Round(point.Y));
                if (column < 0 || row < 0 || column >= width || row >= height)
                    continue;
                samples++;
                var i = ((row * (int)width) + column) * 4;
                if (Math.Abs(pixels[i] - grey.Item1) <= 20 && Math.Abs(pixels[i + 1] - grey.Item2) <= 20 && Math.Abs(pixels[i + 2] - grey.Item3) <= 20)
                    covered++;
            }
        }

        Assert.True(samples > 200, $"Only {samples} points lie on the edges of the shape.");
        return (double)covered / samples;
    }

    // The desktop host of a test, with a document file in a new folder, as ProposalPreviewWindowTests starts it.
    // ADR-0220 (TASK-0529): AgentForkWindowTests starts its host here too.
    // ADR-0246 item 6 (phase P25, TASK-0559): the host gives the dependants of a removal of a proposal to the card of the preview,
    // and Accept counts them under the bodies that go.
    [Fact]
    public async Task The_Host_Gives_The_Dependants_Of_A_Removal_To_The_Preview()
    {
        await Hosted(async surface =>
        {
            var session = surface.Host.Session;
            var back = Out(await session.Apply(new CreateBoxCommand { SizeX = 60, SizeY = 4, SizeZ = 40 }), "bodyId");
            var side = Out(await session.Apply(new CreateBoxCommand { SizeX = 4, SizeY = 40, SizeZ = 40 }), "bodyId");
            var joint = Out(await session.Apply(new AddJointCommand
            {
                Kind = Design.Contracts.Joints.JointRecord.Fixed, ParentBodyId = back, ParentFeatureId = back, ParentElement = "-x", ChildBodyId = side, AsPlaced = true,
            }), "jointId");
            var id = await PostProposal(surface, $"{{\"summary\":\"Remove the back\",\"commands\":[{{\"name\":\"RemoveBody\",\"schemaVersion\":1,\"parameters\":{{\"bodyId\":\"{back}\"}}}}]}}");
            var preview = new HostedSession(surface.Host).Preview(id) ?? throw new InvalidOperationException("No preview.");
            Assert.Equal(joint, Assert.Single(preview.Dependants).Id);
            Assert.Equal(["Accept", "· 1 body goes", "· 1 becomes unresolved"], WindowUi.AcceptLines(preview));
        });
    }

    internal static async Task Hosted(Func<DesktopSurface, Task> test)
    {
        var folder = Path.Combine(Path.GetTempPath(), "3de-accept-consequence-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "documents"));
        try
        {
            string[] args =
            [
                "--port", "0",
                "--file", Path.Combine(folder, "documents", "shelf.3de"),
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
    private static async Task<Guid> PostProposal(DesktopSurface surface, string json)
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

    private static void Save(byte[] pixels, uint width, uint height, string name)
    {
        var folder = Environment.GetEnvironmentVariable("IMAGE_TEST_OUTPUT") is { Length: > 0 } output
            ? output
            : Path.Combine(AppContext.BaseDirectory, "pictures");
        Directory.CreateDirectory(folder);
        Png.Write(Path.Combine(folder, name), (int)width, (int)height, pixels);
    }
}
