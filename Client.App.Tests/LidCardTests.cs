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
