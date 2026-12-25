using System.Numerics;
using System.Text.Json;
using Design.Contracts;
using Client.Core.Input;
using Client.App;
using Client.Desktop;
using Client.App.Ui;
using Client.Vulkan;

namespace Client.App.Tests;

// ADR-0092 item 7 (the agent arc, phase R16r, TASK-0326): a proposal of an agent in the window, with no GPU. On a landscape
// display it is an amber arc on the band of a ring from 235 to 305 degrees, with Reject and Accept at its ends; on a
// portrait display the arc at the top and a sheet of the lines under it (ADR-0135); nothing on the home screen.
[Collection(DearImGui.Collection)]
public sealed class ProposalArcTests
{
    private static readonly Vector2 Display = new(1440, 900);
    private static readonly Vector2 Low = new(720, 520);

    // A small landscape display, as a phone turned on its side, where no angle of the arc frees its ends (finding V186).
    private static readonly Vector2 Small = new(640, 360);

    private static readonly Guid Bracket = Guid.Parse("73000000-0000-0000-0000-000000000001");
    private static readonly LiveBody BracketBody = new(Bracket, "Extrude", "Bracket", true);

    private static ProposalCard Card(string summary = "Widen the bracket to 75 mm", int commands = 1, bool stale = false, bool applying = false)
        => new(Guid.NewGuid(), summary, [.. Enumerable.Range(1, commands).Select(i => $"NoOp {i}")], stale, applying);

    private static UiDrawData Frame(WindowUi ui, IReadOnlyList<ProposalCard> cards, Guid? selection = null, Vector2? display = null, Vector2? centre = null, params InputSample[] samples)
    {
        var size = display ?? Display;
        ui.Route(samples);
        return ui.Frame(1f / 60f, size, Vector2.One, [BracketBody], selection, new DocumentLine("bracket", null),
            ringCentre: selection is null ? null : centre ?? Low, proposals: cards);
    }

    // Two frames, so that the windows and the items of the last frame are in their places.
    private static UiDrawData Frames(WindowUi ui, IReadOnlyList<ProposalCard> cards, Guid? selection = null, Vector2? display = null, Vector2? centre = null)
    {
        Frame(ui, cards, selection, display, centre);
        return Frame(ui, cards, selection, display, centre);
    }

    private static Vector2 Middle(Vector4 rectangle) => new((rectangle.X + rectangle.Z) / 2, (rectangle.Y + rectangle.W) / 2);

    private static Vector4 Item(WindowUi ui, string item) => ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");

    // The angle of a point around a centre, in degrees from 0 to 360, y down.
    private static double Degrees(Vector2 point, Vector2 centre)
    {
        var angle = Math.Atan2(point.Y - centre.Y, point.X - centre.X) * 180 / Math.PI;
        return angle < 0 ? angle + 360 : angle;
    }

    private static void Tap(WindowUi ui, IReadOnlyList<ProposalCard> cards, Vector2 from, Vector2 to, DeviceKind kind, Vector2? display = null)
    {
        var (pointer, buttons) = kind == DeviceKind.Mouse ? (0UL, PointerButtons.Left) : (3UL, PointerButtons.None);
        var size = display ?? Display;
        Assert.Empty(ui.Route([new PointerSample(kind, 1, pointer, from.X, from.Y, 1, buttons, KeyModifiers.None, PointerPhase.Down, 0)]));
        ui.Frame(1f / 60f, size, Vector2.One, [BracketBody], Bracket, new DocumentLine("bracket", null), ringCentre: Low, proposals: cards);
        Frame(ui, cards, Bracket, size, null, new PointerSample(kind, 1, pointer, to.X, to.Y, 1, buttons, KeyModifiers.None, PointerPhase.Up, 0));
        Frame(ui, cards, Bracket, size);
    }

    // Item 7: the arc is on the band of the ring of the selected body, above its centre, with Reject at 235 degrees and Accept
    // at 305 degrees at most, each a circle of at least 44 pixels that is a part of the panels for a tap; the caption is on the
    // arc. Finding V184 of the codebase review of 2026-11-14 (c) (TASK-0367): Accept ends before each tool of the ring, so
    // neither Accept nor its word lies on the target of a tool; until TASK-0367 Accept was at 305 degrees on "Edit sketch".
    [Fact]
    public void The_Arc_Is_On_The_Band_Of_The_Ring_From_235_To_305_Degrees()
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        Frames(ui, [Card()], Bracket);

        // ADR-0101 item 3 (TASK-0315): an extrude has Move, Distance, Hide and Focus; ADR-0119 item 1 (TASK-0346): and Rename.
        // ADR-0122 item 1 (TASK-0348): and Dimensions. Phase R27 (TASK-0503): and "Turn". ADR-0228 item 4 (TASK-0540): and "Joint".
        // ADR-0233 item 1 (TASK-0545): and "Fix here"; this ring has no room for "Face on face", which leaves first.
        // Row B2.7 (TASK-0672): the ring stays between the bars of the window.
        var bars = ui.Pieces.Reserve(default, Display, home: false, waits: false);
        var ring = WindowUi.Layout(Display, Low, 9, 0f, bars, Display.Y - 16f - bars.W);
        Assert.Contains(WindowUi.FixHereLabel, ui.RingLabels);
        Assert.DoesNotContain(WindowUi.FaceOnFaceLabel, ui.RingLabels);
        Assert.Equal(ring, ui.ProposalRing);
        var band = ring.Inner + (WindowUi.RingBand / 2f);
        foreach (var (item, least, most) in new[] { (WindowUi.ProposalRejectItem, 235.0, 235.0), (WindowUi.ProposalAcceptItem, 255.0, 305.0) })
        {
            var target = Item(ui, item);
            var middle = Middle(target);
            Assert.True(target.Z - target.X >= WindowUi.MinimumControlHeight && target.W - target.Y >= WindowUi.MinimumControlHeight, $"{item} {target} is less than 44 pixels.");
            Assert.True(Math.Abs(Vector2.Distance(middle, ring.Centre) - band) < 0.5f, $"{item} at {middle} is not on the middle of the band ({band} from {ring.Centre}).");
            var degrees = Degrees(middle, ring.Centre);
            Assert.True(degrees > least - 0.5 && degrees < most + 0.5, $"{item} at {middle} is at {degrees} degrees, not from {least} to {most}.");
            Assert.True(ui.OverPanel(middle.X, middle.Y), $"A tap on {item} reaches the scene.");
            Assert.True(ui.OverPanel(target.X + 4, middle.Y), $"A tap on the edge of {item} reaches the scene.");
        }

        Assert.True(Middle(Item(ui, WindowUi.ProposalRejectItem)).X < Middle(Item(ui, WindowUi.ProposalAcceptItem)).X, "Reject is not at the left end.");
        var tools = new[] { WindowUi.EditSketchLabel, WindowUi.MoveLabel, WindowUi.TurnLabel, WindowUi.SetDistanceLabel, WindowUi.HideLabel, WindowUi.FocusLabel, WindowUi.DimensionsLabel, WindowUi.RenameLabel }
            .Select(ui.RingTarget).Where(target => target is not null).Select(target => target!.Value).ToList();
        Assert.NotEmpty(tools);
        foreach (var end in new[] { Item(ui, WindowUi.ProposalAcceptItem), ui.ProposalWords[1] })
            Assert.DoesNotContain(tools, tool => end.X < tool.Z && tool.X < end.Z && end.Y < tool.W && tool.Y < end.W);

        // The caption is on the band of the arc, between its two ends, and says AGENT and the summary (ADR-0133 item 1, phase
        // R18m, TASK-0364; until TASK-0364 it was above the outer edge of the arc); the lines are inside the ring.
        var caption = Item(ui, WindowUi.ProposalCaptionItem);
        Assert.Equal("AGENT · Widen the bracket to 75 mm", ui.ProposalTexts[WindowUi.ProposalCaptionItem]);
        Assert.True(caption.Y >= ring.Centre.Y - ring.Outer && caption.X >= Item(ui, WindowUi.ProposalRejectItem).Z && caption.Z <= Item(ui, WindowUi.ProposalAcceptItem).X,
            $"The caption {caption} is not on the band of the arc of {ring}.");
        var line = Item(ui, WindowUi.ProposalLineItem(0));
        Assert.True(Vector2.Distance(new Vector2(line.X, line.Y), ring.Centre) < ring.Inner && Vector2.Distance(new Vector2(line.Z, line.Y), ring.Centre) < ring.Inner,
            $"The command line {line} is not inside the ring.");
        Assert.True(line.Y > Item(ui, WindowUi.ProposalAcceptItem).W, "The command line is not under the arc.");

        // The middle of the arc is a part of the band but no target: a tap there gives no action.
        var top = ring.Centre - new Vector2(0, band);
        Assert.False(ui.OverPanel(top.X, top.Y));
    }

    // Item 7: when the room above the arc is under the top bar, the caption is the first line inside the ring.
    [Fact]
    public void A_Ring_At_The_Top_Has_Its_Caption_Inside()
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        Frames(ui, [Card()], Bracket, centre: new Vector2(720, 0));

        var ring = ui.ProposalRing ?? throw new InvalidOperationException("No ring.");
        var caption = Item(ui, WindowUi.ProposalCaptionItem);
        Assert.True(caption.Y > Item(ui, WindowUi.ProposalAcceptItem).W && caption.W < Item(ui, WindowUi.ProposalLineItem(0)).Y + 0.5f,
            $"The caption {caption} is not the first line inside the ring {ring}.");
    }

    // ADR-0107 (phase P0.138, TASK-0330): with no selection the ring of the arc is at the middle of the room right of the
    // panel, with the inner radius of a ring of a body where the room is wide. Until TASK-0330 it was at the centre of the
    // display (ADR-0092 item 7).
    [Fact]
    public void With_No_Selection_The_Arc_Is_In_The_Room_Right_Of_The_Panel()
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        Frames(ui, [Card()]);

        var ring = ui.ProposalRing ?? throw new InvalidOperationException("No ring.");
        var panel = ui.Pieces.Reserve(default, Display, home: false, waits: false).X;
        Assert.Equal((panel + 16f + Display.X - 16f) / 2f, ring.Centre.X, 0.01f);
        Assert.Equal(WindowUi.Layout(Display, Display / 2f, 3, 0f, ui.Pieces.Reserve(default, Display, home: false, waits: false), ui.Pieces.SpaceBar.Current == Space.Draw ? Display.Y - 16f - SpaceBar.WideTools : 0f).Inner, ring.Inner);
        var accept = Middle(Item(ui, WindowUi.ProposalAcceptItem));
        Assert.True(Math.Abs(Degrees(accept, ring.Centre) - 305) < 0.5);
    }

    private static readonly Guid Plate = Guid.Parse("73000000-0000-0000-0000-0000000000a1");

    // ADR-0107: a live sketch and no selection, the state of finding V159 of the codebase review of 2026-11-09 (b).
    private static void LiveSketchFrame(WindowUi ui, IReadOnlyList<ProposalCard> cards, Vector2 display, params InputSample[] samples)
    {
        var sketch = new Design.Core.Queries.SketchInfo(Plate, Design.Contracts.Sketch.Datums.XY.Id, "Plate", [], [], [], [], [], true, 0);
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [BracketBody], null, new DocumentLine("bracket", null),
            sketchPanel: new SketchPanel([sketch], null, Client.Core.Sketching.SketchToolKind.Select, false, [], null), proposals: cards);
    }

    // ADR-0107, finding V159: at each display size, with a live sketch and no selection, the window of the live sketches does
    // not show, each end and its word are out of each panel, and a tap on each end gives its action. Until TASK-0330, at 1280
    // by 720, the window covered Accept and a tap on it gave nothing, and the panel covered the word "Reject".
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1440, 900)]
    [InlineData(1920, 1080)]
    [InlineData(1024, 640)]
    [InlineData(900, 600)]
    public void With_A_Live_Sketch_Each_End_Takes_Its_Tap(int width, int height)
    {
        var display = new Vector2(width, height);
        var card = Card();
        foreach (var (item, expected) in new[] { (WindowUi.ProposalAcceptItem, (WindowAction)new AcceptProposalAction(card.Id)), (WindowUi.ProposalRejectItem, new RejectProposalAction(card.Id)) })
        {
            using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
            LiveSketchFrame(ui, [card], display);
            LiveSketchFrame(ui, [card], display);

            Assert.DoesNotContain(ui.PanelRectangles, panel => panel.X >= display.X / 2f);
            var ring = ui.ProposalRing ?? throw new InvalidOperationException("No ring.");
            Assert.InRange(ring.Inner, WindowUi.ProposalInnerMinimum, WindowUi.Layout(display, display / 2f, 3).Inner);
            foreach (var part in ui.ProposalWords.Append(Item(ui, WindowUi.ProposalRejectItem)).Append(Item(ui, WindowUi.ProposalAcceptItem)))
            {
                foreach (var panel in ui.PanelRectangles)
                    Assert.False(part.X < panel.Z && part.Z > panel.X && part.Y < panel.W && part.W > panel.Y, $"{width}x{height}: {part} is under the panel {panel}.");
                Assert.True(part.X >= 0 && part.Z <= display.X, $"{width}x{height}: {part} is out of the display.");
            }

            void TapAt(Vector2 at)
            {
                LiveSketchFrame(ui, [card], display, new PointerSample(DeviceKind.Touch, 1, 3UL, at.X, at.Y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Down, 0));
                LiveSketchFrame(ui, [card], display, new PointerSample(DeviceKind.Touch, 1, 3UL, at.X, at.Y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Up, 0));
                LiveSketchFrame(ui, [card], display);
            }

            TapAt(Middle(Item(ui, item)));
            // ADR-0217 item 2 (phase P26, TASK-0526): a tap on Reject opens the reasons, in the display, and "No reason" rejects.
            if (item == WindowUi.ProposalRejectItem)
            {
                Assert.Empty(ui.TakeActions());
                var reasons = Item(ui, WindowUi.ProposalReasonsItem);
                Assert.True(reasons.X >= 0 && reasons.Y >= 0 && reasons.Z <= display.X && reasons.W <= display.Y, $"{width}x{height}: the reasons {reasons} are out of the display.");
                TapAt(Middle(Item(ui, WindowUi.ProposalReasonItem("No reason"))));
            }

            Assert.Equal([expected], ui.TakeActions());
        }
    }

    // ADR-0107: with no proposal, the window of the live sketches shows as before.
    [Fact]
    public void With_No_Proposal_The_Window_Of_The_Live_Sketches_Shows()
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var display = new Vector2(1280, 720);
        LiveSketchFrame(ui, [], display);
        LiveSketchFrame(ui, [], display);
        Assert.Contains(ui.PanelRectangles, panel => panel.X >= display.X / 2f);
    }

    // Item 6: a press and a release on Reject give the reject, on Accept the accept, by touch and by mouse; the tap does not
    // reach the scene. A press on one end and a release on the other gives nothing, and a proposal that applies takes no tap.
    [Theory]
    [InlineData(DeviceKind.Touch)]
    [InlineData(DeviceKind.Mouse)]
    public void A_Tap_On_Reject_Or_Accept_Gives_Its_Action(DeviceKind kind)
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var card = Card();
        Frames(ui, [card], Bracket);
        var reject = Middle(Item(ui, WindowUi.ProposalRejectItem));
        var accept = Middle(Item(ui, WindowUi.ProposalAcceptItem));

        // ADR-0217 item 2 (phase P26, TASK-0526): a tap on Reject opens the reasons, and a tap on a reason rejects.
        Tap(ui, [card], reject, reject, kind);
        Assert.Empty(ui.TakeActions());
        var none = Middle(Item(ui, WindowUi.ProposalReasonItem("No reason")));
        Tap(ui, [card], none, none, kind);
        Assert.Equal([new RejectProposalAction(card.Id)], ui.TakeActions());
        Tap(ui, [card], accept, accept, kind);
        Assert.Equal([new AcceptProposalAction(card.Id)], ui.TakeActions());

        // The word beside a circle is a part of its target.
        var word = Item(ui, WindowUi.ProposalAcceptItem);
        var right = new Vector2(word.Z + 20, Middle(word).Y);
        Tap(ui, [card], right, right, kind);
        Assert.Equal([new AcceptProposalAction(card.Id)], ui.TakeActions());

        Tap(ui, [card], reject, accept, kind);
        Assert.Empty(ui.TakeActions());

        var applying = card with { Applying = true };
        Frames(ui, [applying], Bracket);
        Tap(ui, [applying], accept, accept, kind);
        Assert.Empty(ui.TakeActions());
    }

    // Finding V160 of the codebase review of 2026-11-09 (b) (TASK-0331): the arc is on the band of the ring of the selected
    // body, over its tools. A tap on each end and around its middle gives only the action of the proposal: no tool of the
    // ring and no pad. Until TASK-0331 a tap on Accept also gave the tool of the ring under it, and the pad of Move opened.
    [Theory]
    [InlineData(DeviceKind.Touch)]
    [InlineData(DeviceKind.Mouse)]
    public void A_Tap_On_An_End_Uses_No_Tool_Of_The_Ring(DeviceKind kind)
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var card = Card();
        // A selected face that takes a sketch gives the ring a fourth tool, so its band reaches the end of Accept, as in the
        // probe of the review.
        var face = new FaceLine("Face +z of Bracket", true, []);
        var (pointer, buttons) = kind == DeviceKind.Mouse ? (0UL, PointerButtons.Left) : (3UL, PointerButtons.None);
        void Step(params InputSample[] samples)
        {
            ui.Route(samples);
            ui.Frame(1f / 60f, Small, Vector2.One, [BracketBody], Bracket, new DocumentLine("bracket", null), face: face, ringCentre: Small / 2f, proposals: [card]);
        }

        Step();
        Step();
        var ring = ui.ProposalRing ?? throw new InvalidOperationException("No ring.");
        // Finding V186 (TASK-0373): at 640 by 360 no angle frees an end, so the tools under the ends hide.
        Assert.NotEmpty(ui.HiddenTools);
        var onTools = 0;
        var words = ui.ProposalWords;
        // ADR-0217 item 2 (phase P26, TASK-0526): a tap on Reject gives no action and opens the reasons, which a second tap closes.
        foreach (var (item, word, expected) in new[] { (WindowUi.ProposalRejectItem, words[0], (WindowAction?)null), (WindowUi.ProposalAcceptItem, words[1], new AcceptProposalAction(card.Id)) })
        {
            var middle = Middle(Item(ui, item));
            var points = new[] { Vector2.Zero, new Vector2(16, 0), new Vector2(-16, 0), new Vector2(0, 16), new Vector2(0, -16) }.Select(offset => middle + offset)
                .Concat([Middle(word), new Vector2(word.X + 4, Middle(word).Y), new Vector2(word.Z - 4, Middle(word).Y)]);
            foreach (var at in points)
            {
                // At 640 by 360 the rows lie on the word Reject (R-0066); a tap there is the tap of the rows.
                static bool Inside(Vector4 box, Vector2 point) => point.X >= box.X && point.X < box.Z && point.Y >= box.Y && point.Y < box.W;
                if (ui.PanelRectangles.Concat(ui.FixedRectangles).Concat(ui.RowsArea is { } rows ? [rows] : Array.Empty<Vector4>()).Any(box => Inside(box, at)))
                    continue;
                if (ring.At([WindowUi.MoveLabel, WindowUi.SetDistanceLabel, WindowUi.HideLabel, WindowUi.SketchOnFaceButtonLabel], at) is not null)
                    onTools++;
                Step(new PointerSample(kind, 1, pointer, at.X, at.Y, 1, buttons, KeyModifiers.None, PointerPhase.Down, 0));
                Step(new PointerSample(kind, 1, pointer, at.X, at.Y, 1, buttons, KeyModifiers.None, PointerPhase.Up, 0));
                Step();
                Assert.Equal(expected is null ? [] : [expected], ui.TakeActions());
                Assert.Null(ui.Pad);
                Assert.Equal(expected is null, ui.ReasonsOpen);
                if (expected is not null)
                    continue;
                // A second tap on Reject closes the reasons with no action.
                Step(new PointerSample(kind, 1, pointer, at.X, at.Y, 1, buttons, KeyModifiers.None, PointerPhase.Down, 0));
                Step(new PointerSample(kind, 1, pointer, at.X, at.Y, 1, buttons, KeyModifiers.None, PointerPhase.Up, 0));
                Step();
                Assert.Empty(ui.TakeActions());
                Assert.False(ui.ReasonsOpen);
            }
        }

        // The control: some points are on a tool of the ring. Finding V187 of the codebase review of 2026-11-14 (d) (TASK-0373):
        // since ADR-0136 no end lies on a tool at 1440 by 900, so the scene is a display of 640 by 360, where no angle frees an end.
        Assert.True(onTools >= 1, "No point is on a tool of the ring.");
    }

    // Items 3 to 6: the four command lines and "and N more", the count and the step of undo, "1 of 3" when more proposals
    // wait, and the line of a stale proposal. ADR-0188 item 3 (TASK-0463): a proposal is one step of undo.
    [Fact]
    public void The_Lines_Show_Four_Commands_The_Count_And_The_Place()
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var six = Card(commands: 6);
        Frames(ui, [six, Card("Second"), Card("Third")], Bracket);

        var texts = ui.ProposalTexts;
        Assert.Equal(["NoOp 1", "NoOp 2", "NoOp 3", "NoOp 4"], Enumerable.Range(0, WindowUi.ProposalLines).Select(i => texts[WindowUi.ProposalLineItem(i)]));
        Assert.Null(ui.ItemRectangle(WindowUi.ProposalLineItem(4)));
        Assert.Equal("and 2 more", texts[WindowUi.ProposalMoreItem]);
        Assert.Equal("6 commands · 1 step of undo", texts[WindowUi.ProposalCountItem]);
        Assert.Equal("1 of 3", texts[WindowUi.ProposalPlaceItem]);
        Assert.False(texts.ContainsKey(WindowUi.ProposalStaleItem));
        Assert.Equal("AGENT · Widen the bracket to 75 mm", texts[WindowUi.ProposalCaptionItem]);
        var lines = new[] { WindowUi.ProposalLineItem(3), WindowUi.ProposalMoreItem, WindowUi.ProposalCountItem, WindowUi.ProposalPlaceItem }.Select(item => Item(ui, item).Y).ToArray();
        Assert.Equal(lines.Order(), lines);

        Frames(ui, [Card(stale: true)], Bracket);
        texts = ui.ProposalTexts;
        Assert.Equal("1 command · 1 step of undo", texts[WindowUi.ProposalCountItem]);
        Assert.False(texts.ContainsKey(WindowUi.ProposalMoreItem));
        Assert.False(texts.ContainsKey(WindowUi.ProposalPlaceItem));
        Assert.Equal(WindowUi.ProposalStaleText, texts[WindowUi.ProposalStaleItem]);

        // Item 5: the text of a command is its name and its parameters, with an identifier cut to 8 characters.
        var sketch = Guid.Parse("3f2a1b4c-0000-0000-0000-000000000001");
        var constraint = Guid.Parse("9e8d7c6b-0000-0000-0000-000000000002");
        using var parameters = JsonDocument.Parse($"{{\"sketchId\":\"{sketch}\",\"constraintId\":\"{constraint}\",\"value\":75}}");
        Assert.Equal("SetSketchConstraintValue 3f2a1b4c 9e8d7c6b 75",
            ProposalCard.Line("SetSketchConstraintValue", parameters.RootElement.EnumerateObject().Select(member => KeyValuePair.Create(member.Name, member.Value))));
    }

    // Item 7: the top bar says "AGENT IS WAITING" in amber while a proposal waits, and the status line gives the outcome of the
    // last accept or reject above the line of the status.
    [Fact]
    public void The_Top_Bar_Waits_And_A_Line_Gives_The_Outcome()
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        Frames(ui, [], Bracket);
        Assert.Null(ui.ItemRectangle(WindowUi.ProposalWaitingItem));
        var command = Item(ui, WindowUi.CommandItem);

        // Row B2.7: the command line waits for its keys while a proposal waits, and the word keeps its place.
        Frames(ui, [Card()], Bracket);
        Assert.Null(ui.ItemRectangle(WindowUi.CommandItem));
        var waiting = Item(ui, WindowUi.ProposalWaitingItem);
        Assert.Equal(WindowUi.AgentWaitingText, ui.ProposalTexts[WindowUi.ProposalWaitingItem]);
        // ADR-0108 item 6 (phase R18a, TASK-0332): the word ends 12 pixels left of the command line, in the middle of its height.
        Assert.True(Math.Abs(command.X - 12f - waiting.Z) < 1f, $"The word {waiting} does not end 12 pixels left of the command line {command}.");
        Assert.True(Math.Abs(((waiting.Y + waiting.W) / 2f) - ((command.Y + command.W) / 2f)) < 1f, $"The word {waiting} is not in the middle of the height of the command line {command}.");

        var outcome = new ProposalOutcome("failed", 1, 3, 1, "E-GEOM-INVALID-PARAM");
        // ADR-0188 items 3, 6 and 7 (TASK-0463): a failed proposal applied nothing, an accepted one is one step of undo, and an
        // accept whose result changed says so.
        Assert.Equal("Proposal failed at command 2 of 3 (E-GEOM-INVALID-PARAM): no command applied", outcome.Text);
        Assert.Equal("Proposal failed (E-API-PREVIEW-FAILED): no command applied", new ProposalOutcome("failed", 0, 3, null, "E-API-PREVIEW-FAILED").Text);
        Assert.Equal("Proposal accepted: 2 commands applied, 1 step of undo", new ProposalOutcome("accepted", 2, 2).Text);
        Assert.Equal(ProposalOutcome.ChangedText, new ProposalOutcome("open", 0, 2, Held: "W-API-PROPOSAL-RESULT-CHANGED").Text);
        Assert.Equal("Proposal rejected: no command applied", new ProposalOutcome("rejected", 0, 2).Text);
        Assert.Equal("The proposal is no longer open", ProposalOutcome.Gone.Text);

        ui.ShowProposalOutcome(outcome.Text);
        Frames(ui, [], Bracket);
        var line = Item(ui, WindowUi.ProposalOutcomeItem);
        Assert.Equal(outcome.Text, ui.ProposalTexts[WindowUi.ProposalOutcomeItem]);
        Assert.True(line.W <= Display.Y - SpaceBar.WideTools && line.Y > Display.Y / 2f, $"The outcome {line} is not above the bar of the tools.");
    }

    // Item 7: the tools of the ring stay, but dim, while a proposal waits: the label of each segment has a third of its alpha.
    [Fact]
    public void The_Tools_Of_The_Ring_Dim_While_A_Proposal_Waits()
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        byte Alpha(UiDrawData data)
        {
            var label = Item(ui, WindowUi.RingTextItem(WindowUi.MoveLabel));
            return data.Vertices.Where(vertex => vertex.Position.X >= label.X && vertex.Position.X <= label.Z && vertex.Position.Y >= label.Y && vertex.Position.Y <= label.W)
                .Select(vertex => (byte)(vertex.Colour >> 24)).DefaultIfEmpty().Max();
        }

        Assert.Equal(255, Alpha(Frames(ui, [], Bracket)));
        var dim = Alpha(Frames(ui, [Card()], Bracket));
        Assert.True(dim is > 0 and < 128, $"The label of Move has the alpha {dim} while a proposal waits.");
        Assert.NotNull(ui.ItemRectangle(WindowUi.RingItem(WindowUi.MoveLabel)));
    }

    // ADR-0135 item 2: the sheet of a portrait display is the smallest panel that holds the top left of its first text.
    private static Vector4 Sheet(WindowUi ui)
    {
        var first = new[] { WindowUi.ProposalWholeCaptionItem, WindowUi.ProposalCaptionItem, WindowUi.ProposalLineItem(0) }
            .Select(ui.ItemRectangle).Where(box => box is not null).Select(box => box!.Value).Where(box => ui.PanelRectangles.Any(panel => Holds(panel, box))).MinBy(box => box.Y);
        return ui.PanelRectangles.Where(panel => Holds(panel, first)).MinBy(panel => panel.W - panel.Y);
    }

    private static bool Holds(Vector4 panel, Vector4 box) => box.X >= panel.X && box.X < panel.Z && box.Y >= panel.Y && box.Y < panel.W;

    // ADR-0135 items 1 and 2 (phase R18o, TASK-0368): on a portrait display the arc is at the top, under the top bar, with Reject
    // and Accept, and the sheet under it holds the lines. Until TASK-0368 the proposal was a sheet above the anchors with the two
    // buttons (ADR-0092 item 7).
    [Theory]
    [InlineData(DeviceKind.Touch)]
    [InlineData(DeviceKind.Mouse)]
    public void A_Portrait_Display_Shows_The_Arc_At_The_Top_And_The_Lines_Under_It(DeviceKind kind)
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var portrait = new Vector2(390, 844);
        var card = Card(commands: 5);
        Frames(ui, [card, Card("Second")], Bracket, portrait);

        var ring = ui.ProposalRing ?? throw new InvalidOperationException("No ring of the arc.");
        Assert.True(Math.Abs(ring.Centre.X - (portrait.X / 2f)) < 0.5f, $"The arc {ring} is not at the middle across.");
        var bar = Math.Max(Item(ui, WindowUi.TitleItem).W, Item(ui, WindowUi.ProposalWaitingItem).W);
        Assert.True(ring.Centre.Y - ring.Outer >= bar, $"The arc {ring} is under the top bar, which ends at {bar}.");
        foreach (var item in new[] { WindowUi.ProposalRejectItem, WindowUi.ProposalAcceptItem })
        {
            var button = Item(ui, item);
            Assert.True(button.W - button.Y >= WindowUi.MinimumControlHeight && button.Z - button.X >= WindowUi.MinimumControlHeight, $"{item} {button} is less than 44 pixels.");
            Assert.True(button.X >= 0f && button.Z <= portrait.X, $"{item} {button} is out of the display.");
            Assert.True(ui.OverPanel(Middle(button).X, Middle(button).Y), $"A tap on {item} reaches the scene.");
        }

        Assert.True(ui.ProposalWords.All(word => word.X >= 0f && word.Z <= portrait.X), "A word of an end is out of the display.");
        var texts = ui.ProposalTexts;
        // The small arc of a phone cuts the caption, so the sheet gives it whole.
        Assert.StartsWith("AGENT · ", texts[WindowUi.ProposalCaptionItem], StringComparison.Ordinal);
        Assert.EndsWith("...", texts[WindowUi.ProposalCaptionItem], StringComparison.Ordinal);
        Assert.Equal("AGENT · Widen the bracket to 75 mm", texts[WindowUi.ProposalWholeCaptionItem]);
        Assert.Equal("NoOp 4", texts[WindowUi.ProposalLineItem(3)]);
        Assert.Equal("and 1 more", texts[WindowUi.ProposalMoreItem]);
        Assert.Equal("1 of 2", texts[WindowUi.ProposalPlaceItem]);
        Assert.Equal(WindowUi.AgentWaitingText, texts[WindowUi.ProposalWaitingItem]);

        // The sheet is under the arc and ends above the middle of the display, where the rows start.
        var sheet = Sheet(ui);
        Assert.True(sheet.Y >= Item(ui, WindowUi.ProposalAcceptItem).W && sheet.Y >= Item(ui, WindowUi.ProposalCaptionItem).W, $"The sheet {sheet} is not under the arc.");
        Assert.True(sheet.W <= portrait.Y / 2f, $"The sheet {sheet} passes the middle of the display.");

        var accept = Middle(Item(ui, WindowUi.ProposalAcceptItem));
        Tap(ui, [card, Card("Second")], accept, accept, kind, portrait);
        Assert.Equal([new AcceptProposalAction(card.Id)], ui.TakeActions());
        var reject = Middle(Item(ui, WindowUi.ProposalRejectItem));
        Tap(ui, [card, Card("Second")], reject, reject, kind, portrait);
        Assert.Empty(ui.TakeActions());
        // ADR-0217 item 3 (phase P26, TASK-0526): a portrait display has no command line, so its reject has no text.
        var later = Middle(Item(ui, WindowUi.ProposalReasonItem("Not now")));
        Tap(ui, [card, Card("Second")], later, later, kind, portrait);
        Assert.Equal([new RejectProposalAction(card.Id, "later", null)], ui.TakeActions());
    }

    // ADR-0135 item 3: on a portrait display the arc and the sheet are at the top, so each tool of the corner ring is free and
    // takes its tap; the proposal stays. ADR-0111 item 4 and finding V162 of the codebase review of 2026-11-09 (b) asked the
    // same of the sheet above the ring.
    [Theory]
    [InlineData(390, 844)]
    [InlineData(412, 915)]
    [InlineData(393, 873)]
    [InlineData(360, 640)]
    public void A_Portrait_Proposal_Leaves_The_Tools_Of_The_Ring_Free(int width, int height)
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var portrait = new Vector2(width, height);
        var card = Card(commands: 2);
        Frames(ui, [card], Bracket, portrait);
        Frames(ui, [card], Bracket, portrait);

        var sheet = Sheet(ui);
        var covers = new[] { sheet, Item(ui, WindowUi.ProposalRejectItem), Item(ui, WindowUi.ProposalAcceptItem), Item(ui, WindowUi.ProposalCaptionItem) };
        var top = ui.RingTop() ?? throw new InvalidOperationException("No ring.");
        Assert.All(covers, cover => Assert.True(cover.W <= top, $"{width}x{height}: {cover} is not above the ring, whose top is {top}."));
        foreach (var label in new[] { WindowUi.MoveLabel, WindowUi.SetDistanceLabel, WindowUi.HideLabel })
        {
            var tool = Middle(Item(ui, WindowUi.RingItem(label)));
            Assert.DoesNotContain(covers, cover => tool.X >= cover.X && tool.X < cover.Z && tool.Y >= cover.Y && tool.Y < cover.W);
        }

        // A tap on Move opens its pad, as with no proposal; the proposal stays.
        var move = Middle(Item(ui, WindowUi.RingItem(WindowUi.MoveLabel)));
        Tap(ui, [card], move, move, DeviceKind.Touch, portrait);
        Assert.DoesNotContain(ui.TakeActions(), action => action is AcceptProposalAction or RejectProposalAction);
        Assert.NotNull(ui.Pad);
    }

    // ADR-0135 item 3: on a small portrait display the sheet ends above the middle of the display, and lines that do not fit
    // scroll in it; Accept on the arc takes its tap. Until TASK-0368 the sheet with no room above the ring ended above the
    // anchors and covered the ring (ADR-0111 item 4).
    [Fact]
    public void On_A_Small_Portrait_Display_The_Sheet_Ends_Above_The_Middle()
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var portrait = new Vector2(390, 560);
        var card = Card(commands: 5);
        Frames(ui, [card], Bracket, portrait);
        Frames(ui, [card], Bracket, portrait);

        var sheet = Sheet(ui);
        Assert.True(sheet.W <= (portrait.Y / 2f) + 0.5f, $"The sheet {sheet} passes the middle of the display.");
        Assert.True(Item(ui, WindowUi.ProposalCountItem).Y > sheet.W, "The lines do not need to scroll, so the test does not see the limit.");
        var at = Middle(Item(ui, WindowUi.ProposalAcceptItem));
        Tap(ui, [card], at, at, DeviceKind.Touch, portrait);
        Assert.Equal([new AcceptProposalAction(card.Id)], ui.TakeActions());
    }

    // ADR-0111 item 3 (TASK-0331): while an accept runs, the host holds each action and each intent that can change the
    // Document; the selection, the camera, the frame and the tools that open a pad stay free. An action that the list does not
    // name is held. Finding V163 of the codebase review of 2026-11-09 (b): until TASK-0331 an Undo ran between two commands of
    // an accept.
    [Fact]
    public void The_Actions_That_Change_The_Document_Wait_For_An_Accept()
    {
        var body = Guid.NewGuid();
        WindowAction[] held =
        [
            new UndoAction(), new RedoAction(), new CreateBoxAction(10, 10, 10), new MoveBodyAction(body, 1, 0, 0),
            new SetDistanceAction(body, 20), new RenameBodyAction(body, "Plate"), new SetVisibleAction(body, false),
            new ShowAllAction(), new OpenProjectAction(), new NewPartAction(), new ImportStlAction(), new FinishSketchAction(),
        ];
        foreach (var action in held)
            Assert.True(AcceptHold.Holds(action), $"{action.GetType().Name} is not held.");
        WindowAction[] free =
        [
            new SelectBodyAction(body), new FrameAction(), new HomeAction(), new HomeViewAction(), new CloseHomeAction(), new EditDistanceAction(body),
            new AcceptProposalAction(body), new RejectProposalAction(body),
        ];
        foreach (var action in free)
            Assert.False(AcceptHold.Holds(action), $"{action.GetType().Name} is held.");

        foreach (var intent in new Intent[] { new UndoIntent(), new RedoIntent(), new HideIntent(1, 1), new ShowAllIntent(), new SketchPointIntent(1, 1), new GizmoEndIntent(1, 1) })
            Assert.True(AcceptHold.Holds(intent), $"{intent.GetType().Name} is not held.");
        foreach (var intent in new Intent[] { new OrbitIntent(1, 1), new PanIntent(1, 1), new ZoomIntent(2), new SelectIntent(1, 1), new GizmoMoveIntent(1, 1) })
            Assert.False(AcceptHold.Holds(intent), $"{intent.GetType().Name} is held.");
    }

    // ADR-0114 item 3 (finding V165 of the codebase review of 2026-11-10, TASK-0339): a tap on the path line and a focus on one
    // body write nothing to the log, so they stay free while an accept runs. Escape, which goes up one level too, was free.
    [Fact]
    public void The_Path_Line_And_The_Focus_Are_Free_During_An_Accept()
    {
        foreach (var action in new WindowAction[] { new SelectBodyAction(Guid.NewGuid()), new FocusAction(), new EndFocusAction() })
            Assert.False(AcceptHold.Holds(action), $"{action.GetType().Name} is held.");
    }

    // ADR-0114 item 4 (finding T181, TASK-0339): the decision of the host. With no accept each action and each intent passes;
    // while the task of an accept is not null, an action or an intent that changes the Document is held and the host shows the
    // text, the end of a drag of the gizmo becomes a cancel, and the camera passes.
    [Fact]
    public void The_Host_Holds_Only_While_An_Accept_Runs()
    {
        var running = new TaskCompletionSource<ProposalOutcome>().Task;
        Assert.False(AcceptHold.Held(new UndoAction(), null));
        Assert.True(AcceptHold.Held(new UndoAction(), running));
        Assert.False(AcceptHold.Held(new FrameAction(), running));

        Intent undo = new UndoIntent(), end = new GizmoEndIntent(1, 1), orbit = new OrbitIntent(1, 1);
        Assert.Equal((undo, false), AcceptHold.Pass(undo, null));
        Assert.Equal(((Intent?)null, true), AcceptHold.Pass(undo, running));
        Assert.Equal((end, false), AcceptHold.Pass(end, null));
        Assert.Equal((new GizmoCancelIntent(), true), AcceptHold.Pass(end, running));
        Assert.Equal((orbit, false), AcceptHold.Pass(orbit, running));
    }

    // Item 7: the arc does not show on the home screen; nothing of a proposal is there, and no tap reaches it.
    [Fact]
    public void Nothing_Shows_On_The_Home_Screen()
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        Frames(ui, [Card()], Bracket);
        var accept = Middle(Item(ui, WindowUi.ProposalAcceptItem));

        ui.ShowHome(["bracket"]);
        Frames(ui, [Card()], Bracket);

        Assert.Null(ui.ProposalRing);
        Assert.Empty(ui.ProposalTexts);
        foreach (var item in new[] { WindowUi.ProposalRejectItem, WindowUi.ProposalAcceptItem, WindowUi.ProposalCaptionItem, WindowUi.ProposalWaitingItem })
            Assert.Null(ui.ItemRectangle(item));
        Tap(ui, [Card()], accept, accept, DeviceKind.Touch);
        Assert.DoesNotContain(ui.TakeActions(), action => action is AcceptProposalAction or RejectProposalAction);
    }

    // ADR-0092 items 2, 6 and 7 (TASK-0326): the desktop host gives the window the queue of its surface. A proposal that an
    // agent posts over HTTP to the desktop reaches the window through HostedSession, an accept there applies its command,
    // and a reject applies nothing. Until the review of TASK-0326 the class did not give the queue, so the real window
    // showed no proposal although each test of the window passed.
    [Fact]
    public async Task A_Proposal_Posted_To_The_Desktop_Reaches_The_Window_And_Its_Accept_Applies()
    {
        var folder = Path.Combine(Path.GetTempPath(), "3de-proposal-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "documents"));
        try
        {
            string[] args =
            [
                "--port", "0",
                "--file", Path.Combine(folder, "documents", "plate.3de"),
                $"--{DesktopSurface.DocumentFolderSetting}={Path.Combine(folder, "documents")}",
                $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(folder, "unsaved")}",
                $"--Design:AssetFolder={Path.Combine(folder, "assets")}",
            ];
            var (surface, code, message) = DesktopHost.Start(args, null);
            Assert.True(surface is not null, $"{code}: {message}");
            using var session = surface.Session;
            using (surface)
            {
                using var client = new HttpClient { BaseAddress = new Uri(surface.Address) };
                const string box = "{\"name\":\"CreateBox\",\"schemaVersion\":1,\"parameters\":{\"sizeX\":75,\"sizeY\":40,\"sizeZ\":10}}";
                async Task Post(string summary)
                {
                    using var body = new StringContent($"{{\"summary\":\"{summary}\",\"commands\":[{box}]}}", System.Text.Encoding.UTF8, "application/json");
                    Assert.Equal(System.Net.HttpStatusCode.Created, (await client.PostAsync("/proposals", body)).StatusCode);
                }

                await Post("A plate");
                await Post("A second plate");

                IProposalDesk desk = new HostedSession(surface.Host);
                var waiting = desk.Waiting();
                Assert.Equal(["A plate", "A second plate"], waiting.Select(card => card.Summary));
                Assert.StartsWith("CreateBox", Assert.Single(waiting[0].Commands));

                // ADR-0188 item 6 (TASK-0463): the person saw the preview of the proposal, so the accept compares with it.
                var accepted = await desk.Accept(waiting[0].Id, (await surface.Host.Proposals.Preview(waiting[0].Id))!.DocumentVersion);
                Assert.Equal(("accepted", 1, 1), (accepted.State, accepted.Applied, accepted.Count));
                // ADR-0217 item 1 (phase P26, TASK-0526): the reason and the text of the window reach the answer of the proposal.
                var rejected = desk.Reject(waiting[1].Id, "wrong-value", "keep 70");
                Assert.Equal(("rejected", 0), (rejected.State, rejected.Applied));
                using (var read = JsonDocument.Parse(await client.GetStringAsync($"/proposals/{waiting[1].Id}")))
                {
                    var answer = read.RootElement.GetProperty("answer");
                    Assert.Equal(("wrong-value", "keep 70"), (answer.GetProperty("reason").GetString(), answer.GetProperty("text").GetString()));
                }

                Assert.Empty(desk.Waiting());
                Assert.Equal(1, await surface.Host.Session.Read((document, _) => document.Bodies.Count));
            }
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
