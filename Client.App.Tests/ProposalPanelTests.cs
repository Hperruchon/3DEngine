using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Preview;
using Design.Core.Proposing;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B2.13 (TASK-0680; screens.md 2.4): the proposal of the assistant in the window, with the real document, the real queue and the real
// previews. The computer has a mouse and the phone has a finger.
[Collection(DearImGui.Collection)]
public sealed class ProposalPanelTests
{
    private static readonly string[] Buttons = [ProposalPanel.AcceptItem, ProposalPanel.RejectItem, ProposalPanel.ChangeItem];

    private static Guid Block(StartScreen screen, double x = 40, double at = 0)
    {
        var body = screen.Sent(new CreateBoxCommand { SizeX = x, SizeY = 30, SizeZ = 20 }, "bodyId");
        if (at != 0)
            screen.Send(new PlaceBodyCommand { BodyId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = at, Dy = 0, Dz = 0 });
        return body;
    }

    private static SetBoxSizeCommand Wider(Guid body, double x = 60) => new() { BoxId = body, SizeX = x, SizeY = 30, SizeZ = 20 };

    private static double Width(StartScreen screen, Guid body)
    {
        var (min, max) = screen.Box(body);
        return Math.Round(max.X - min.X, 6);
    }

    private static ProposalPanel Panel(StartScreen screen) => screen.Ui.Pieces.ProposalPanel;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Person_Accepts_And_Takes_It_Back(bool phone)
    {
        using var screen = new StartScreen(phone);
        var body = Block(screen);
        screen.Offer("Élargir le bloc à 60 mm", Wider(body));
        Assert.Equal(40, Width(screen, body));

        screen.Press(ProposalPanel.AcceptItem);
        screen.Answered();

        Assert.Equal(60, Width(screen, body));
        Assert.False(Panel(screen).Open);
        Assert.StartsWith("Proposition acceptée", Panel(screen).Shown[ProposalPanel.OutcomeItem], StringComparison.Ordinal);
        screen.Press(ProposalPanel.UndoItem);
        Assert.Equal(40, Width(screen, body));
        Assert.Null(screen.Ui.ItemRectangle(ProposalPanel.UndoItem));
    }

    // Finding V178: « Annuler » goes with the next change, and it does not come back.
    [Fact]
    public void The_Next_Change_Takes_The_Undo_Of_The_Notice_Away()
    {
        using var screen = new StartScreen(phone: false);
        var body = Block(screen);
        screen.Offer("Élargir", Wider(body));
        screen.Press(ProposalPanel.AcceptItem);
        screen.Answered();
        Assert.NotNull(screen.Ui.ItemRectangle(ProposalPanel.UndoItem));

        screen.Send(new RenameBodyCommand { BodyId = body, NewName = "Socle" });
        Assert.Null(screen.Ui.ItemRectangle(ProposalPanel.UndoItem));
        Assert.True(Panel(screen).Shown.ContainsKey(ProposalPanel.OutcomeItem));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Person_Refuses_With_One_Press(bool phone)
    {
        using var screen = new StartScreen(phone);
        var body = Block(screen);
        var offer = screen.Offer("Élargir", Wider(body));
        var before = screen.Log().Count;

        screen.Press(ProposalPanel.RejectItem);

        Assert.Equal("rejected", screen.ReasonOf(offer));
        Assert.Equal((40, before), (Width(screen, body), screen.Log().Count));
        Assert.False(Panel(screen).Open);
    }

    // Each reason of the surface is a place for a finger, goes to the assistant with its own value, and changes nothing.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Person_Asks_For_A_Change_With_A_Reason(bool phone)
    {
        Assert.Equal(ProposalReasons.MostText, ProposalPanel.MostRejectText);
        using var screen = new StartScreen(phone);
        var body = Block(screen);
        foreach (var reason in ProposalReasons.Known)
        {
            var offer = screen.Offer("Élargir", Wider(body));
            screen.Press(ProposalPanel.ChangeItem);
            Assert.All(Buttons, item => Assert.Null(screen.Ui.ItemRectangle(item)));
            screen.Press(ProposalPanel.ReasonItem(reason));
            Assert.Equal($"rejected {reason}", screen.ReasonOf(offer));
            var asked = Panel(screen).Shown[ProposalPanel.OutcomeItem] == WindowTexts.Say("proposal.asked");
            Assert.Equal(reason != "later", asked);
        }

        Assert.Equal(40, Width(screen, body));
    }

    // The words of the command field go with a reason or alone, and they never run a tool.
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void The_Person_Asks_For_A_Change_With_Words(bool phone, bool reason)
    {
        using var screen = new StartScreen(phone);
        var body = Block(screen);
        var offer = screen.Offer("Élargir", Wider(body));
        screen.Press(ProposalPanel.ChangeItem);
        Assert.Null(screen.Ui.ItemRectangle(ProposalPanel.SendItem));
        screen.Press(CommandField.Item);
        screen.Frame(new TextSample("garde 70", 0));
        screen.Frames(3);
        var before = screen.Log().Count;

        screen.Press(reason ? ProposalPanel.ReasonItem("wrong-value") : ProposalPanel.SendItem);

        Assert.Equal(reason ? "rejected wrong-value garde 70" : "rejected garde 70", screen.ReasonOf(offer));
        Assert.Equal((string.Empty, before), (screen.Ui.Pieces.CommandField.Text, screen.Log().Count));
        Assert.Equal(WindowTexts.Say("proposal.asked"), Panel(screen).Shown[ProposalPanel.OutcomeItem]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Reasons_Close_With_No_Answer(bool phone)
    {
        using var screen = new StartScreen(phone);
        var offer = screen.Offer("Élargir", Wider(Block(screen)));
        screen.Press(ProposalPanel.ChangeItem);
        Assert.True(Panel(screen).Asking);
        screen.Press(ProposalPanel.BackItem);
        Assert.False(Panel(screen).Asking);
        screen.Press(ProposalPanel.ChangeItem);
        screen.Key(InputKey.Escape);
        Assert.False(Panel(screen).Asking);
        Assert.All(Buttons, item => Assert.NotNull(screen.Ui.ItemRectangle(item)));
        Assert.Equal("open", screen.ReasonOf(offer));
    }

    // Nothing blocks the work while a proposal waits: the person selects another part in the scene, uses its ring, and then accepts.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Person_Works_While_A_Proposal_Waits_And_Then_Accepts(bool phone)
    {
        using var screen = new StartScreen(phone);
        var (body, other) = (Block(screen), Block(screen, 20, at: 70));
        screen.Camera.Distance = phone ? 420 : 300;
        var offer = screen.Offer("Élargir le bloc à 60 mm", Wider(body));
        Assert.True(Panel(screen).Open);

        screen.Tap(screen.Place(70, 0));
        Assert.Equal(other, screen.Actions.Selection);
        Assert.True(Panel(screen).Open);
        screen.Ui.Pieces.ToolRing.Open(screen.Place(70, 0).X, screen.Place(70, 0).Y);
        screen.Frame();
        var ring = screen.Ui.ItemRectangle(ToolRing.ToolItem("hide")) ?? throw new InvalidOperationException($"The tools of the part are {string.Join(',', screen.Ui.Pieces.ToolRing.Tools)}, {screen.Ui.Pieces.RingMay}.");
        var card = Panel(screen).Rectangle!.Value;
        Assert.False(ring.X < card.Z && card.X < ring.Z && ring.Y < card.W && card.Y < ring.W, $"The card {card} is over a tool {ring}.");
        screen.Press(ToolRing.ToolItem("hide"));
        Assert.False(screen.Live.Single(part => part.Id == other).Visible);

        // TASK-0821: the change by hand starts a new preview, and the buttons of the card move when it arrives (R-0301). The press waits for it.
        Assert.Equal(40, Width(screen, body));
        screen.Look(offer);
        screen.Press(ProposalPanel.AcceptItem);
        screen.Answered();
        Assert.False(Panel(screen).Open);

        Assert.Equal(60, Width(screen, body));
        Assert.False(screen.Live.Single(part => part.Id == other).Visible);
    }

    // The change by hand makes the proposal impossible: the card says it over the buttons, an accept applies nothing, and the work of the
    // person stays.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Change_By_Hand_That_Makes_The_Proposal_Impossible(bool phone)
    {
        using var screen = new StartScreen(phone);
        var (body, other) = (Block(screen), Block(screen, 20, at: 70));
        var offer = screen.Offer("Élargir un bloc et déplacer l’autre", Wider(other, 25), new TranslateCommand { BodyId = body, Dx = 10, Dy = 0, Dz = 0 });
        screen.Do(new RemoveBodyAction(body));
        Assert.DoesNotContain(screen.Live, part => part.Id == body);
        screen.Look(offer);
        Assert.True(Panel(screen).Shown.ContainsKey(ProposalPanel.WarningItem), string.Join('|', Panel(screen).Shown));
        Assert.StartsWith("Impossible maintenant\u00A0: l’étape 2 sur 2 ", Panel(screen).Shown[ProposalPanel.WarningItem], StringComparison.Ordinal);
        var before = screen.Log().Count;

        screen.Press(ProposalPanel.AcceptItem);
        screen.Answered();

        Assert.Equal((20, before), (Width(screen, other), screen.Log().Count));
        Assert.DoesNotContain("acceptée", Panel(screen).Shown[ProposalPanel.OutcomeItem], StringComparison.Ordinal);
        Assert.Null(screen.Ui.ItemRectangle(ProposalPanel.UndoItem));
        screen.Do(new UndoAction());
        Assert.Contains(screen.Live, part => part.Id == body);
    }

    // Finding V254: the answer of a part stood over « Accepter ». It waits while the card of a proposal is open, and it comes back when the
    // person folds the card.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Answer_Of_A_Part_Is_Never_Over_The_Buttons(bool phone)
    {
        using var screen = new StartScreen(phone);
        var body = Block(screen);
        screen.Offer("Élargir", Wider(body));
        void Answered()
        {
            for (var i = 0; i < 3; i++)
            {
                screen.Ui.Pieces.AnswerCard.Show(new AnswerCard.Answer("Pièce", "Elle est libre.", []), new Vector4(100, 100, 200, 200));
                screen.Frame();
            }
        }

        screen.Actions.Select(body);
        screen.Ui.Pieces.JointControls.Show(new JointShown(body, Guid.NewGuid(), Design.Contracts.Joints.JointRecord.Fixed, Design.Contracts.Joints.JointValue.None));
        screen.Ui.Pieces.AnswerCard.Toggle(body);
        Answered();
        Assert.Empty(screen.Ui.Pieces.AnswerCard.ItemRectangles);
        screen.Press(ProposalPanel.FoldItem);
        Assert.False(Panel(screen).Open);
        Assert.Equal("Proposition\u00A0: Élargir", Panel(screen).Shown[ProposalPanel.PillItem]);
        Answered();
        Assert.True(screen.Ui.Pieces.AnswerCard.ItemRectangles.Any(), $"{screen.Ui.Pieces.AnswerCard.Body} {screen.Actions.Selection} {screen.Ui.Pieces.AnswerCard.Rectangle}");
        screen.Press(ProposalPanel.PillItem);
        Assert.True(Panel(screen).Open);
    }

    [Theory]
    [InlineData(1440, 900, "none", true)]
    [InlineData(1440, 900, "none", false)]
    [InlineData(384, 823, "none", false)]
    [InlineData(1440, 900, "counts", true)]
    [InlineData(1440, 900, "counts", false)]
    [InlineData(384, 823, "counts", false)]
    [InlineData(1440, 900, "error", true)]
    [InlineData(1440, 900, "error", false)]
    [InlineData(384, 823, "error", false)]
    public void The_Buttons_Keep_Their_Place_While_The_Preview_Updates(int width, int height, string warning, bool details)
    {
        var display = new Vector2(width, height);
        using var ui = new AppWindow(Document.Millimetre, Theme.Small(display));
        var card = new ProposalCard(Guid.NewGuid(), "Widen the plate", ["SetBoxSize"]);
        var preview = new PreviewCard(card.Id, 1, true, null, null, null, null, [], [], [], [], 0);

        var panel = ui.Pieces.ProposalPanel;
        var next = preview with { Version = 2 };
        if (warning == "counts")
        {
            var plate = Guid.NewGuid();
            var part = new BodyRecord(new BodyHandle(plate), "Box", "Plate", true, Guid.NewGuid());
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            var fault = new PairCheck(a, b, PairClass.Overlapping, 10, null, 0, null, null, false, true, false, CheckBasis.Guaranteed);
            next = next with
            {
                Bodies = new BodyDifferences([], [part], []),
                Dependants = [new DependantEntry(Dependants.Joint, Guid.NewGuid(), "J2", plate)],
                Checks = [new PairChange(a, b, null, new PairState(PairStates.Overlapping, fault, null)),
                    new PairChange(a, plate, null, new PairState(PairStates.Limit, null, null))],
            };
            Assert.Equal((1, 1, 1, 1), PreviewTexts.Consequence(next));
        }
        else if (warning == "error")
            next = next with { Error = "The plate cannot grow because the hole touches the edge of the plate and the new face has no room for the joint." };

        void Frame() => ui.Frame(1f / 60f, display, Vector2.One, [], null, new DocumentLine("plate", null), proposals: [card]);

        Vector4[] Places(PreviewCard result, bool scrolls = false)
        {
            ui.Pieces.ProposalView.Show(result);
            for (var i = 0; i < 3; i++)
                Frame();

            var places = Buttons.Select(item => ui.ItemRectangle(item)!.Value).ToArray();
            Assert.All(places, box => Assert.True(box.X >= 0 && box.Y >= 0 && box.Z <= width && box.W <= height, box.ToString()));

            var lines = new List<string>();
            var key = ProposalPanel.WarningItem;
            while (panel.Shown.TryGetValue(key, out var line))
            {
                var box = ui.ItemRectangle(key)!.Value;
                Assert.True(box.X >= 0 && box.Y >= 0 && box.Z <= width, $"{line} {box}");
                if (!scrolls)
                    Assert.True(box.W <= places[0].Y, $"{line} {box}");
                lines.Add(line);
                key = $"{ProposalPanel.WarningItem}:{lines.Count + 1}";
            }

            Assert.Equal(PreviewTexts.Warning(result, 1) ?? string.Empty, string.Join(' ', lines));
            if (scrolls)
                Assert.True(ui.ItemRectangle(ProposalPanel.WarningItem + $":{lines.Count}")!.Value.W > places[0].Y);
            else if (result.Current && result.Version == 2 && warning != "none")
                Assert.True(lines.Count >= 2);
            return places;
        }

        Places(preview);
        if (!Theme.Small(display) && !details)
        {
            var box = ui.ItemRectangle(ProposalPanel.DetailsItem)!.Value;
            foreach (var phase in new[] { PointerPhase.Down, PointerPhase.Up })
            {
                ui.Route([new PointerSample(DeviceKind.Mouse, 1, 0, (box.X + box.Z) / 2f, (box.Y + box.W) / 2f, 1, PointerButtons.Left, KeyModifiers.None, phase, 0)]);
                Frame();
            }
        }

        var before = Places(preview);
        Assert.Equal(details, ui.ItemRectangle(ProposalPanel.SwitchItem(PreviewMode.Both)) is not null);
        Assert.Equal(before, Places(preview with { Current = false }));
        Assert.Equal(before, Places(next));
        Assert.Equal(before, Places(next with { Current = false }));
        Assert.Equal(before, Places(preview with { Version = 3 }));
        if (next.Error is { } reason)
            Assert.Equal(before, Places(next with { Version = 4, Error = string.Join(' ', Enumerable.Repeat(reason, 20)) }, scrolls: true));
    }

    // The buttons and the reasons stay in the display with the longest text of an assistant, and nothing of the card is under the bars.
    [Theory]
    [InlineData(1440, 900)]
    [InlineData(1024, 640)]
    [InlineData(844, 390)]
    [InlineData(640, 360)]
    [InlineData(390, 844)]
    [InlineData(360, 560)]
    public void Each_Button_Is_In_The_Display(int width, int height)
    {
        var display = new Vector2(width, height);
        using var ui = new AppWindow(Document.Millimetre, Theme.Small(display));
        var card = new ProposalCard(Guid.NewGuid(), string.Join(' ', Enumerable.Repeat("Widen the bracket and move the hole", 20)), [.. Enumerable.Range(1, 12).Select(i => $"NoOp {i}")]);
        void Frames()
        {
            for (var i = 0; i < 3; i++)
                ui.Frame(1f / 60f, display, Vector2.One, [], null, new DocumentLine("bracket", null), proposals: [card]);
        }

        var panel = ui.Pieces.ProposalPanel;
        Frames();
        foreach (var asking in new[] { false, true })
        {
            if (asking)
            {
                var at = ui.ItemRectangle(ProposalPanel.ChangeItem)!.Value;
                foreach (var phase in new[] { PointerPhase.Down, PointerPhase.Up })
                {
                    ui.Route([new PointerSample(DeviceKind.Touch, 1, 3, (at.X + at.Z) / 2f, (at.Y + at.W) / 2f, 1, PointerButtons.None, KeyModifiers.None, phase, 0)]);
                    ui.Frame(1f / 60f, display, Vector2.One, [], null, new DocumentLine("bracket", null), proposals: [card]);
                }

                Frames();
                Assert.True(panel.Asking);
            }

            foreach (var item in asking ? [.. ProposalReasons.Known.Select(ProposalPanel.ReasonItem), ProposalPanel.BackItem] : Buttons)
            {
                var box = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No {item}.");
                Assert.True(box.X >= 0 && box.Y >= 0 && box.Z <= width && box.W <= height, $"{item} {box} is out of the display.");
                Assert.True(box.W - box.Y >= (Theme.Small(display) ? Theme.Finger : Theme.Pointer) - 0.5f, $"{item} {box} is too low.");
                Assert.True(ui.OverPanel((box.X + box.Z) / 2f, (box.Y + box.W) / 2f));
                foreach (var bar in new[] { ui.ItemRectangle(SpaceBar.SearchItem) ?? Vector4.Zero })
                    Assert.False(box.X < bar.Z - 0.5f && bar.X < box.Z - 0.5f && box.Y < bar.W - 0.5f && bar.Y < box.W - 0.5f, $"{item} {box} is under the bar {bar}.");
            }
        }

        // The list of the start covers all: nothing of a proposal is there.
        ui.Pieces.StartSheet.Show(["bracket"], projects: true);
        Frames();
        Assert.False(panel.Open);
        Assert.All(Buttons, item => Assert.Null(ui.ItemRectangle(item)));
    }

    // The words of a refusal have no control character and no space at an end, and at most 280 characters with no half of a pair.
    [Fact]
    public void The_Words_Of_A_Refusal_Are_Clean()
    {
        Assert.Null(ProposalPanel.RejectText(""));
        Assert.Null(ProposalPanel.RejectText("  \t "));
        Assert.Equal("keep 70", ProposalPanel.RejectText("  keep\u0007 70 "));
        Assert.Equal(new string('x', 280), ProposalPanel.RejectText(new string('x', 300)));
        Assert.Equal(new string('x', 279), ProposalPanel.RejectText(new string('x', 279) + "\U0001F600"));
    }

    // ADR-0188 items 3, 6 and 7: a failed proposal applied nothing, and an accept whose result changed says so.
    [Fact]
    public void Each_Outcome_Has_Its_Words()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
        Assert.Equal(WindowTexts.Say("proposal.changed"), new ProposalOutcome("open", 0, 2, Held: "W-API-PROPOSAL-RESULT-CHANGED").Text);
        Assert.NotEqual(new ProposalOutcome("rejected", 0, 2).Text, ProposalOutcome.Gone.Text);
        Assert.DoesNotContain("acceptée", new ProposalOutcome("failed", 1, 3, 1, "E-GEOM-INVALID-PARAM").Text, StringComparison.Ordinal);
        // The run of R45 (TASK-0561): a proposal that removes the selected part does not change it.
        Assert.NotEqual(new ProposalOutcome("accepted", 2, 2).AppliedText("Socle"), new ProposalOutcome("accepted", 2, 2).AppliedText("Socle", removed: true));
        Assert.Equal(new ProposalOutcome("accepted", 2, 2).AppliedText(null), new ProposalOutcome("accepted", 2, 2).AppliedText(null, removed: true));
    }

    [VulkanImageFact]
    public void The_Proposal_On_A_Computer_And_On_A_Phone()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var phone in new[] { false, true })
        {
            using var screen = new StartScreen(phone);
            var (body, other) = (Block(screen), Block(screen, 20, at: 45));
            screen.Send(new RenameBodyCommand { BodyId = body, NewName = "Socle" });
            screen.Send(new RenameBodyCommand { BodyId = other, NewName = "Butée" });
            (screen.Camera.YawDegrees, screen.Camera.PitchDegrees, screen.Camera.Distance) = (20, 35, phone ? 300 : 220);
            screen.Tap(screen.Place(0, 0, 20));
            screen.Offer("Élargir le socle à 60 mm pour que la butée le touche", Wider(body, 60));
            screen.Picture(device, "proposal");
            screen.Press(ProposalPanel.ChangeItem);
            screen.Picture(device, "proposal-why");
            screen.Press(ProposalPanel.BackItem);
            screen.Press(ProposalPanel.FoldItem);
            screen.Picture(device, "proposal-folded");
            screen.Press(ProposalPanel.PillItem);
            screen.Press(ProposalPanel.AcceptItem);
            screen.Answered();
            screen.Picture(device, "proposal-accepted");
        }
    }
}
