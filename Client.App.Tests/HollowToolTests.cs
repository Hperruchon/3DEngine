using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B4.4 (TASK-0690): the card « Vider », with the mouse on the PC and by touch on the phone.
[Collection(DearImGui.Collection)]
public sealed class HollowToolTests
{
    private static readonly string[] Corners = ["+x/+y", "+x/-y", "-x/+y", "-x/-y"];

    // A rounded block becomes a box by its three inside sizes. A tap on a step of the list opens its card.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Rounded_Block_Becomes_A_Box(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        Round(screen, Box(screen), 6, Corners);
        var steps = screen.Log().Count;
        Open(screen);
        Assert.StartsWith("Dehors : 100 × 60 × 30 mm.", Said(screen), StringComparison.Ordinal);
        foreach (var (field, value) in new[] { (HollowField.Length, "100"), (HollowField.Width, "60"), (HollowField.Height, "30") })
            Number(screen, field, value);
        Assert.StartsWith("Dehors : 104 × 64 × 32 mm.", Said(screen), StringComparison.Ordinal);
        Assert.Equal(phone ? null : "Dedans 100 × 60 × 30 mm", screen.Ui.Pieces.HollowTool.Label);
        Assert.True(screen.Ui.Pieces.HollowTool.Drawn > 8);
        AssertCard(screen);
        Assert.Equal(steps, screen.Log().Count);
        Tap(screen, "Créer");
        Assert.Equal(("Dedans 100 × 60 × 30, dehors 104 × 64 × 32 mm.", steps + 1), (screen.Line.Text, screen.Log().Count));
        AssertSize(screen, 104, 64, 32);

        screen.Do(new HollowAction(screen.Actions.Selection!.Value, screen.Log()[^1].CommandId));
        screen.SettleRepeat();
        Assert.Contains("Fermer", Labels(screen));
        Number(screen, HollowField.Wall, "3");
        Number(screen, HollowField.Length, "120");
        Tap(screen, "Changer");
        Assert.IsType<SetHollowCommand>(screen.Log()[^1]);
        AssertSize(screen, 126, 66, 33);
    });

    private static Guid Box(StartScreen screen) => screen.Sent(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 }, "bodyId");

    private static void Round(StartScreen screen, Guid body, double radius, string[] edges)
    {
        // The outside of a hollow that keeps the inside has the names of the hollow.
        var id = screen.Log().OfType<HollowBodyCommand>().LastOrDefault(hollow => hollow.Keep == HollowBodyCommand.Inside)?.CommandId ?? screen.Log().OfType<CreateBoxCommand>().Single().CommandId;
        screen.Actions.Select(screen.Sent(new RoundEdgesCommand { BodyId = body, Radius = radius, Edges = string.Join('|', edges.Select(edge => string.Join(',', edge.Split('/').Select(side => $"face:{id}:{side}")))) }, "bodyId"));
    }

    private static void Open(StartScreen screen)
    {
        if (screen.Actions.Selection is null)
            screen.Actions.Select(screen.Live.Single().Id);
        screen.Do(new HollowAction(screen.Actions.Selection!.Value));
        screen.SettleRepeat();
        screen.Frames(3);
    }

    private static void AssertSize(StartScreen screen, double x, double y, double z)
    {
        var outline = screen.Query<FacesInfo>(new GetFacesQuery { BodyId = screen.Actions.Selection!.Value }).Faces.SelectMany(face => face.Outline).Select(side => side.Start).ToList();
        double Length(Func<Design.Contracts.Sketch.DatumPoint, double> of) => Math.Round(outline.Max(of) - outline.Min(of), 6);
        Assert.Equal((x, y, z), (Length(point => point.X), Length(point => point.Y), Length(point => point.Z)));
    }

    private static string Said(StartScreen screen) => string.Join('\n', screen.Ui.Pieces.FunctionTool.Lines).Replace('\u00a0', ' ');

    private static IReadOnlyList<string> Labels(StartScreen screen) => screen.Ui.Pieces.FunctionTool.Choices;

    private static void Tap(StartScreen screen, string label)
    {
        screen.Frames(3);
        screen.Press(FunctionTool.Item(Labels(screen).Select((text, i) => (text, i)).First(one => one.text.StartsWith(label, StringComparison.Ordinal)).i));
        screen.SettleRepeat();
    }

    private static void Number(StartScreen screen, HollowField field, string value)
    {
        Tap(screen, HollowArm.Name(field, false));
        screen.Press(NumberPad.Item("Clear"));
        foreach (var key in value)
            screen.Press(NumberPad.Item(key.ToString()));
        screen.Press(NumberPad.Item("Apply"));
        screen.SettleRepeat();
    }

    private static void AssertCard(StartScreen screen)
    {
        var card = screen.Ui.Pieces.FunctionTool.Rectangle!.Value;
        Assert.True(card.X >= 0 && card.Y >= 0 && card.Z <= screen.Width && card.W <= screen.Height, card.ToString());
    }
}
