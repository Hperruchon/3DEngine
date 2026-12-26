using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B5.12 (TASK-0693): the card « Languette », on the parts of Design.Tests/Lids/Cases/tongue.json: box 1 with its opening up, and a plate that lies on it.
[Collection(DearImGui.Collection)]
public sealed class TongueToolTests
{
    // Each step: a tap on an edge of the front of the box, a tap on the plate, a button, or a number. Then the edges, the words, and the steps after « Créer ».
    [Theory]
    [InlineData(false, "", 1, "Touche l’autre pièce", 1)]
    [InlineData(true, "plate", 1, "L’autre pièce reçoit la rainure", 2)]
    [InlineData(false, "plate;Glisser large;Tout le tour", 4, "L’autre pièce reçoit la rainure", 2)]
    [InlineData(true, "plate;Tout le tour;plate", 4, "Touche l’autre pièce", 1)]
    [InlineData(false, "edge", 0, "Touche une arête", 0)]
    [InlineData(true, "plate;hauteur=4", 1, "n’a pas la place", 0)]
    public void The_Card_Makes_What_It_Shows(bool phone, string steps, int edges, string words, int made) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        var parts = Parts(screen);
        Do(screen, "edge");
        foreach (var step in steps.Split(';', StringSplitOptions.RemoveEmptyEntries))
            Do(screen, step);
        Assert.Contains(words, Said(screen), StringComparison.Ordinal);
        Assert.Equal(edges, screen.Tongue.Chosen.Count);
        var (lines, mark) = screen.Ui.Pieces.TongueTool.Drawn;
        Assert.Equal((made > 0, words.Contains("place", StringComparison.Ordinal)), (lines > 0, mark is not null));
        if (edges == 0)
            return;

        // The button of a refused choice asks the engine, and the engine refuses it: no step and the card stays.
        Do(screen, "Créer");
        Assert.Equal((made, made == 0), (Steps(screen).Length, screen.Tongue.Body is not null));
        Assert.Equal(made == 2, screen.Log().OfType<CutTongueGrooveCommand>().SingleOrDefault()?.GapFunction == (steps.Contains("large", StringComparison.Ordinal) ? "slide-wide" : "drop-in"));
        if (made == 0 || edges > 1)
            return;

        // The tongue of the list opens the card again, with its sizes only. One undo takes the tongue and the groove back.
        screen.Do(new TongueAction(screen.Actions.Selection!.Value, Steps(screen)[0].FeatureId));
        screen.SettleRepeat();
        Do(screen, "hauteur=1");
        Do(screen, "Changer");
        Assert.Equal((1, null), (Steps(screen)[0].Values!["height"], screen.Tongue.Body));
        screen.Do(new UndoAction());
        screen.Do(new UndoAction());
        Assert.Empty(Steps(screen));
        Assert.Equal(parts, Bodies(screen));
    });

    [VulkanImageFact]
    public void The_Card_Has_Its_Pictures() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var phone in new[] { false, true })
        {
            using var screen = new StartScreen(phone);
            Parts(screen);
            screen.Picture(device, "tongue-start");
            foreach (var step in new[] { "edge", "Tout le tour", "plate" })
                Do(screen, step);
            screen.Picture(device, "tongue-pair");
            Do(screen, "hauteur=4");
            screen.Picture(device, "tongue-refused");
            Do(screen, "hauteur=2");
            Do(screen, "Créer");
            screen.Frames(10);
            screen.Picture(device, "tongue-made");
        }
    });

    private static Guid[] Parts(StartScreen screen)
    {
        var box = screen.Sent(new CreateBoxCommand { SizeX = 106.4, SizeY = 66.4, SizeZ = 32.4 }, "bodyId");
        box = screen.Sent(new HollowBodyCommand { BodyId = box, Thickness = 3.2, OpenFaces = "+z", Keep = HollowBodyCommand.Outside }, "bodyId");
        var plate = screen.Sent(new CreateBoxCommand { SizeX = 106.4, SizeY = 66.4, SizeZ = 4 }, "bodyId");
        screen.Do(new MoveBodyAction(plate, 0, 0, 18.2));
        screen.Actions.Select(box);
        screen.Do(new TongueAction(box));
        screen.SettleRepeat();
        return Bodies(screen);
    }

    private static Guid[] Bodies(StartScreen screen) => [.. screen.Query<BodiesInfo>(new GetBodiesQuery()).Bodies.Select(body => body.BodyId)];

    private static FeatureInfo[] Steps(StartScreen screen) => [.. screen.Query<FeaturesInfo>(new GetFeaturesQuery()).Features.Where(step => step.Kind is "AddTongue" or "CutTongueGroove")];

    private static void Do(StartScreen screen, string step)
    {
        screen.Frames(3);
        if (step is "edge" or "plate")
        {
            screen.Tap(step == "edge" ? screen.Place(-20, 33.2, 16.2) : screen.Place(10, 5, 20.2));
            screen.Frames(25);
        }
        else if (step.Split('=') is [var name, var value])
        {
            Press(screen, name);
            screen.Press(NumberPad.Item("Clear"));
            screen.Press(NumberPad.Item(value));
            screen.Press(NumberPad.Item("Apply"));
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
