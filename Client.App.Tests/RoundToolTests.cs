using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B3.4 (TASK-0691): the card « Arrondir ». The cases and their numbers come from Design.Tests/Rounds/Cases/edits.json, on a box of 100 x 60 x 30.
[Collection(DearImGui.Collection)]
public sealed class RoundToolTests
{
    private const double Whole = 180000;

    // « Tout le tour » needs a side, and the tool stays after an undo. A tap on a face or « Terminé » ends it, and the step of the list opens it again.
    [Fact]
    public void The_Tool_Stays_Until_Its_End() => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(false);
        Box(screen);
        Do(screen, "+x/+y");
        Assert.DoesNotContain("Tout le tour", screen.Ui.Pieces.FunctionTool.Choices);
        var step = screen.Rounds.Step;
        screen.Tap(screen.Place(0, 0, 15));
        screen.Frames(60);
        Assert.Null(screen.Rounds.Body);
        screen.Do(new RoundAction(screen.Actions.Selection!.Value, step));
        screen.SettleRepeat();
        Assert.Equal((step, 1), (screen.Rounds.Step, screen.Rounds.Chosen.Count));
        Do(screen, "Terminé");
        Assert.Null(screen.Rounds.Body);
    });

    private static void Box(StartScreen screen)
    {
        var box = screen.Sent(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 }, "bodyId");
        screen.Actions.Select(box);
        screen.Do(new RoundAction(box));
        screen.SettleRepeat();
    }

    private static void Do(StartScreen screen, string step)
    {
        screen.Frames(3);
        if (step == "face")
        {
            screen.Do(new RoundButtonAction(RoundButton.Done));
            screen.Tap(screen.Place(0, 0, 15));
            screen.Frames(60);
            screen.Do(new RoundAction(screen.Actions.Selection!.Value));
        }
        else if (step[0] == '=')
        {
            Press(screen, "rayon");
            screen.Press(NumberPad.Item("Clear"));
            screen.Press(NumberPad.Item(step[1..]));
            screen.Press(NumberPad.Item("Apply"));
        }
        else if (step.Contains('/', StringComparison.Ordinal))
        {
            double At(char axis, double half) => step.IndexOf(axis, StringComparison.Ordinal) is > 0 and var at ? step[at - 1] == '+' ? half : -half : 0;
            screen.Tap(screen.Place(At('x', 50), At('y', 30), At('z', 15)));
            screen.Frames(60);
        }
        else
        {
            Press(screen, step);
        }

        screen.SettleRepeat();
        screen.Frames(3);
    }

    private static void Press(StartScreen screen, string label)
        => screen.Press(FunctionTool.Item(screen.Ui.Pieces.FunctionTool.Choices.Select((text, i) => (text, i)).First(one => one.text.StartsWith(label, StringComparison.Ordinal)).i));
}
