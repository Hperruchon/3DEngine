using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B5.3 (TASK-0685, C14): the lid of a box is chosen, opened and closed on the screen, with the mouse on the PC and by touch on the phone.
[Collection(DearImGui.Collection)]
public sealed class LidCardTests
{
    // The task of the mock-up.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Lid_Is_Chosen_Made_Opened_And_Closed(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        HollowBox(screen);
        var before = screen.Log().Count;
        screen.Do(new LidAction(screen.Actions.Selection!.Value));
        Settle(screen);

        // The card opens on the slide, whole on the display, and nothing is in the document before « Créer ».
        AssertCard(screen);
        Assert.Equal(["Glissière", "Emboîté", "Clip", "Charnière", "Longueur\n104,8 mm", "Largeur\n62,87 mm", "Épaisseur\n2,4 mm", "Hauteur du rebord\n2,4 mm", "Rainure, de chaque côté\n1,6 mm", "Libre", "Tenu par un cran", "Créer"], Labels(screen));
        Tap(screen, "Tenu par un cran");
        Tap(screen, "Charnière");
        Assert.Equal(["Glissière", "Emboîté", "Clip", "Charnière", "Longueur", "Largeur", "Épaisseur", "S'ouvre jusqu'à", "Créer"], Labels(screen).Select(label => label.Split('\n')[0].Replace('’', '\'')));
        AssertCard(screen);
        Tap(screen, "Glissière");
        Tap(screen, "Libre");
        Assert.Equal(before, screen.Log().Count);

        Tap(screen, "Créer");
        Assert.Null(screen.Line.Text);
        var plan = Plan(screen);
        Assert.Equal((CutForLidCommand.Slide, false), (plan.Loaded!.Kind, plan.Loaded.Held));
        AssertCard(screen);
        var closed = screen.Placement(plan.Lid!.Value).Dx;
        Tap(screen, "Ouvrir le couvercle");
        Assert.True(Math.Abs(screen.Placement(plan.Lid.Value).Dx - closed) > 50);
        Tap(screen, "Fermer le couvercle");
        Assert.Equal(closed, screen.Placement(plan.Lid.Value).Dx, 6);

        // One tap is one step of Undo.
        screen.Do(new UndoAction());
        Assert.NotEqual(closed, screen.Placement(plan.Lid.Value).Dx);
        Settle(screen);
        screen.Press(FunctionTool.CrossItem);
        Assert.Null(screen.Ui.ItemRectangle(FunctionTool.Item(0)));
    });

    // « Couvercle » is in Dessiner only while the hollow part has no lid, and in Assembler always.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Tool_Is_In_Dessiner_For_A_Hollow_Part_With_No_Lid(bool phone)
    {
        using var screen = new StartScreen(phone);
        var solid = screen.Sent(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 }, "bodyId");
        screen.Actions.Select(solid);
        Settle(screen);
        Assert.False(screen.Ui.Commands.LidInDraw);
        screen.Do(new LidAction(solid));
        Assert.Equal(WindowTexts.Say("lid.hollow-first"), screen.Line.Text);
        Assert.Null(screen.Ui.ItemRectangle(FunctionTool.Item(0)));

        HollowBox(screen);
        Assert.True(screen.Ui.Commands.LidInDraw);
        var draw = new SpaceTools(screen.Ui.Pieces.Texts).Of([(SpaceTools.LidInDraw, () => { })], [], sketching: false).Single(tool => tool.Key == SpaceTools.LidInDraw);
        Assert.Equal((Space.Draw, 5, 5), (draw.Space, draw.Slot, draw.Ring));
        screen.Do(new LidAction(screen.Actions.Selection!.Value));
        Make(screen);
        Assert.False(screen.Ui.Commands.LidInDraw);
    }

    // A second tap opens the card of the same lid with its values. A change of kind keeps its name and its hole.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Change_Of_Kind_Keeps_The_Lid(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        HollowBox(screen);
        screen.Do(new LidAction(screen.Actions.Selection!.Value));
        Settle(screen);
        Number(screen, LidField.Thickness, "3");
        Assert.Contains("Épaisseur\n3 mm", Labels(screen));
        Make(screen);
        var plan = Plan(screen);
        screen.Send(new RenameBodyCommand { BodyId = plan.Lid!.Value, NewName = "Trappe" });
        var face = screen.Query<FacesInfo>(new GetFacesQuery { BodyId = plan.Lid.Value }).Faces.First(one => one.Normal is { Z: > 0.5 });
        Assert.Null(screen.Actions.Hole(plan.Lid.Value, face.Reference, (face.Point.X, face.Point.Y, face.Point.Z), 5, 0));
        screen.Frames(4);
        var drilled = screen.Actions.Selection!.Value;
        screen.Do(new CloseLidAction());

        // The lid in the hand opens the card of its box.
        screen.Actions.Select(drilled);
        screen.Do(new LidAction(drilled));
        Settle(screen);
        Assert.Contains("Épaisseur\n3 mm", Labels(screen));
        Tap(screen, "Charnière");
        Assert.Null(screen.Line.Text);
        plan = Plan(screen);
        Assert.Equal((CutForLidCommand.Hinge, 3d), (plan.Loaded!.Kind, plan.Loaded.Thickness));
        var lid = screen.Live.Single(body => body.Id == plan.Lid);
        Assert.Equal("Trappe", lid.Name);
        Assert.Contains(screen.Query<FeaturesInfo>(new GetFeaturesQuery()).Features, step => step.Kind == "Hole");
    });

    // A size out of its range says the range in the pad and changes nothing. After a growth of the box, the lid keeps the typed difference.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Size_Has_Its_Range_And_Follows_The_Box(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        HollowBox(screen);
        screen.Do(new LidAction(screen.Actions.Selection!.Value));
        Make(screen);
        var before = screen.Log().Count;
        Number(screen, LidField.Width, "70");
        Assert.Equal(before, screen.Log().Count);
        Assert.Contains("de 60,01 à 63,19 mm", screen.Ui.Pieces.NumberPad.Pad!.Message);
        screen.Press(NumberPad.Item("Cancel"));
        Number(screen, LidField.Length, "106");
        Assert.Null(screen.Ui.Pieces.NumberPad.Pad);
        screen.Do(new SetBoxSizeAction(Plan(screen).Box, 140, 80, 45));
        Settle(screen);
        Assert.Contains("Longueur\n146 mm", Labels(screen));
    });

    // The growth of a box with an open lid on a hinge closes the lid.
    [Fact]
    public void An_Open_Hinge_Follows_The_Box() => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone: true);
        HollowBox(screen);
        screen.Do(new LidAction(screen.Actions.Selection!.Value));
        Settle(screen);
        Tap(screen, "Charnière");
        Make(screen);
        Tap(screen, "Ouvrir le couvercle");
        var plan = Plan(screen);
        Assert.True(plan.Opened);

        // The size and the return of the lid on its hinge are one step, with the text of the size.
        screen.Do(new SetBoxSizeAction(plan.Box, 140, 80, 45));
        plan = Plan(screen);
        Assert.Equal((144.8, false, false), (plan.Outside[plan.Along], plan.Opened, plan.Stale));
        screen.Do(new UndoAction());
        plan = Plan(screen);
        Assert.Equal((104.8, true, false), (plan.Outside[plan.Along], plan.Opened, plan.Stale));
    });

    // « Une boîte à couvercle » of the start opens a part with a lid that slides. Its gaps are good and it opens by hand.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Start_Has_A_Box_With_A_Lid(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        screen.Frames(3);
        screen.Press(StartSheet.LidItem);
        Assert.Null(screen.Line.Text);
        Assert.Equal(["Boîte", "Couvercle"], screen.Live.Select(body => body.Name));
        screen.Actions.Select(screen.Live[1].Id);
        Settle(screen);
        screen.Do(new LidAction(screen.Live[1].Id));
        Settle(screen);
        Assert.Contains("Bon", Fit(screen), StringComparison.Ordinal);
        Tap(screen, "Ouvrir le couvercle");
        Assert.True(Plan(screen).Opened);
        Assert.Equal(["Fermer le couvercle"], Labels(screen));
        Assert.StartsWith("Ferme le couvercle pour lire", Fit(screen, 2), StringComparison.Ordinal);
    });

    internal static void HollowBox(StartScreen screen)
    {
        var box = screen.Sent(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 }, "bodyId");
        screen.Actions.Select(screen.Sent(new HollowBodyCommand { BodyId = box, Thickness = 2.4, OpenFaces = "+z", Keep = HollowBodyCommand.Inside }, "bodyId"));
        Settle(screen);
    }

    // The card reads the box and the gaps off the frame thread.
    // The words of the gaps come later and move the choices of the card, so a finger waits for them.
    internal static void Settle(StartScreen screen)
    {
        screen.SettleLid();
        if (screen.Ui.Pieces.FunctionTool.Rectangle is null || screen.Actions.Selection is not { } body || LidPlan.Read(screen.Session, body) is not { Lid: not null } plan)
            return;
        var (lines, wait) = plan is { Opened: false, Loaded.Kind: not CutForLidCommand.Hinge } ? (3, 200) : (2, 30);
        for (var i = 0; i < wait && screen.Ui.Pieces.FunctionTool.Lines.Count < lines; i++)
        {
            Thread.Sleep(1);
            screen.Frame();
        }

        screen.Frames(3);
    }

    internal static IReadOnlyList<string> Labels(StartScreen screen) => screen.Ui.Pieces.FunctionTool.Choices;

    internal static string Fit(StartScreen screen, int lines = 3)
    {
        for (var i = 0; i < 100 && screen.Ui.Pieces.FunctionTool.Lines.Count < lines; i++)
        {
            Thread.Sleep(5);
            screen.Frame();
        }

        return string.Join('\n', screen.Ui.Pieces.FunctionTool.Lines);
    }

    internal static LidPlan Plan(StartScreen screen) => LidPlan.Read(screen.Session, screen.Actions.Selection!.Value)!;

    // A tap on the choice that starts with this text. A new line of the card moves its choices, so the card is drawn first.
    internal static void Tap(StartScreen screen, string label)
    {
        screen.Frames(3);
        var index = Labels(screen).Select((text, i) => (text, i)).First(one => one.text.Replace('\n', ' ').StartsWith(label, StringComparison.Ordinal)).i;
        screen.Press(FunctionTool.Item(index));
        Settle(screen);
    }

    internal static void Make(StartScreen screen)
    {
        Settle(screen);
        Tap(screen, WindowTexts.Say("lid.create"));
        Assert.Null(screen.Line.Text);
    }

    internal static void Number(StartScreen screen, LidField field, string value)
    {
        Tap(screen, LidArm.Name(field));
        screen.Press(NumberPad.Item("Clear"));
        foreach (var key in value)
            screen.Press(NumberPad.Item(key.ToString()));
        screen.Press(NumberPad.Item("Apply"));
        Settle(screen);
    }

    // The whole card is on the display, and each choice is a place for a finger.
    internal static void AssertCard(StartScreen screen)
    {
        var card = screen.Ui.Pieces.FunctionTool.Rectangle!.Value;
        Assert.True(card.X >= 0 && card.Y >= 0 && card.Z <= screen.Width && card.W <= screen.Height, card.ToString());
        for (var i = 0; i < Labels(screen).Count; i++)
        {
            var item = screen.Ui.ItemRectangle(FunctionTool.Item(i))!.Value;
            Assert.True(item.W <= card.W && item.Z <= card.Z && item.W - item.Y >= screen.Ui.LeastControlHeight - 1, $"{Labels(screen)[i]} {item} in {card}");
        }
    }
}
