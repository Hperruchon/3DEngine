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

    // Each step: a tap on an edge, a button, or a number. Then the edges of the step, the volume that is removed, and words of the card.
    [Theory]
    [InlineData(false, "RND-31", "+x/+y;+y/+z", 3, 364.50346, 364.605387, "d’un coup")]
    [InlineData(true, "RND-31", "+x/+y;+y/+z;+x/+y", 2, 308.229285, 308.229285, "2 arêtes arrondies à 3 mm")]
    [InlineData(false, "RND-57", "+x/+y;Les 4 coins;+y/+z", 8, 836.328754, 836.736463, "4 arêtes d’un coup")]
    [InlineData(true, "RND-58", "+x/+y;Les 4 coins;=2;+y/+z", 4, 233.131908, 233.131908, "Ce coin a déjà 3 mm")]
    [InlineData(false, "RND-59", "+x/+y;-x/+y", 2, 116.565954, 116.565954, "2 arêtes arrondies")]
    [InlineData(false, "RND-59", "+x/+y;-x/+y;+x/+y;-x/+y", 0, 0, 0, "Touche une arête")]
    [InlineData(true, "RND-60", "face;+y/+z;Tout le tour", 4, 611.232055, 611.232055, "4 arêtes arrondies")]
    [InlineData(false, "RND-32", "+x/+y;=2;Tout passer", 1, 25.9, 25.91, "1 arête arrondie à 2 mm")]
    [InlineData(true, "RND-34", "+x/+y;Enlever", 0, 0, 0, "Touche une arête")]
    [InlineData(false, "RND-33", "Biseau;+x/+y", 1, 135, 135, "1 arête en biseau de 3 mm")]
    public void Each_Tap_Turns_One_Edge(bool phone, string id, string steps, int edges, double least, double most, string words) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        Box(screen);
        foreach (var step in steps.Split(';'))
            Do(screen, step);
        var volume = screen.Volume(screen.Actions.Selection!.Value);
        Assert.InRange(Whole - volume, least - 1e-4, most + 1e-4);
        Assert.Contains(words, Said(screen), StringComparison.Ordinal);
        Assert.Equal((edges, true), (screen.Rounds.Chosen.Count, id.Length > 0));
        Assert.Equal(edges, screen.Ui.Pieces.RoundTool.Drawn);
        // One step holds all the edges, and a step with no edge is gone.
        Assert.Equal(edges == 0 ? 0 : 1, screen.Query<FeaturesInfo>(new GetFeaturesQuery()).Features.Count(RoundArm.IsCut));
    });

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

    [VulkanImageFact]
    public void The_Card_Has_Its_Pictures() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var phone in new[] { false, true })
        {
            using var screen = new StartScreen(phone);
            Box(screen);
            Do(screen, "face");
            screen.Frames(8);
            screen.Picture(device, "round-start");
            foreach (var step in new[] { "+x/+y", "Les 4 coins", "+y/+z" })
                Do(screen, step);
            screen.Picture(device, "round-line");
            Do(screen, "=2");
            Do(screen, "+x/-z");
            screen.Picture(device, "round-refused");
            Do(screen, "Terminé");
            screen.Frames(10);
            screen.Picture(device, "round-done");
        }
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

    private static string Said(StartScreen screen) => string.Join('\n', screen.Ui.Pieces.FunctionTool.Lines).Replace('\u00a0', ' ');
}
