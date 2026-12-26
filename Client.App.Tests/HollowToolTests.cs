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

    // A tap on a side opens it, and a tap on the plane of an open side closes it. The last open side stays.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Tap_On_A_Side_Turns_It(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        screen.Actions.Select(screen.Sent(new HollowBodyCommand { BodyId = Box(screen), Thickness = 2, OpenFaces = "+z", Keep = HollowBodyCommand.Inside }, "bodyId"));
        Open(screen);
        foreach (var (at, said) in new[] { ((52, 0), "2 côtés ouverts."), ((52, 0), "1 côté ouvert."), ((0, 15), "1 côté ouvert.") })
        {
            screen.Tap(screen.Place(at.Item1, 0, at.Item2));
            screen.SettleRepeat();
            Assert.Contains(said, Said(screen), StringComparison.Ordinal);
            screen.Frames(60);
        }

        Assert.Equal("Il faut au moins un côté ouvert.", screen.Line.Text);
        Assert.True(screen.Place(50, 30, -15).Y < screen.Ui.Pieces.FunctionTool.Rectangle!.Value.Y || !phone);
    });

    // Annex 8, HOL-W06 to W13: the wall at a round that is made after the hollow, and the offer of the inside round.
    [Theory]
    [InlineData(3, "+x/+y", "Attention : à l’arrondi, la paroi n’a que 1,59 mm au lieu de 2.", "1")]
    [InlineData(3, "+y/-z", "Attention : à l’arrondi, la paroi n’a que 1,59 mm au lieu de 2.", "1")]
    [InlineData(3, "+x/+y|+x/-z|+y/-z", "Attention : à l’arrondi, la paroi n’a que 1,27 mm au lieu de 2.", "1")]
    [InlineData(6, "+x/+y|+x/-y|-x/+y|-x/-y", "Attention : à l’arrondi, la paroi n’a que 0,34 mm au lieu de 2.", "4")]
    [InlineData(2, "+x/+y", "La paroi garde ses 2 mm aux arrondis.", null)]
    public void A_Later_Round_Tells_The_Wall(double radius, string edges, string line, string? offer) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(false);
        var body = screen.Sent(new HollowBodyCommand { BodyId = Box(screen), Thickness = 2, OpenFaces = "+z", Keep = HollowBodyCommand.Inside }, "bodyId");
        Round(screen, body, radius, edges.Split('|'));
        Open(screen);
        Assert.Contains(line, Said(screen), StringComparison.Ordinal);
        var label = Labels(screen).FirstOrDefault(text => text.StartsWith("Arrondir", StringComparison.Ordinal));
        Assert.Equal(offer is null ? null : $"Arrondir aussi l’intérieur\n{offer} mm", label);
        if (offer is null)
            return;
        Tap(screen, "Arrondir");
        Open(screen);
        Assert.DoesNotContain("Attention", Said(screen), StringComparison.Ordinal);
        if (edges == "+x/+y" && radius == 3)
            Assert.Equal(32936.632726, screen.Query<MassProperties>(new GetMassPropertiesQuery { BodyId = screen.Actions.Selection!.Value }).Volume, 4);
    });

    // A refusal and a step that has no shape any more take « Créer » away, and nothing is in the project.
    [Fact]
    public void An_Impossible_Choice_Has_Its_Reason() => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(false);
        var box = Box(screen);
        Open(screen);
        Number(screen, HollowField.Wall, "40");
        Assert.Equal((WindowTexts.Say("reason.hollow-invalid").Replace('\u00a0', ' '), false), (Said(screen), Labels(screen).Contains("Créer")));
        screen.Actions.Select(box);
        Round(screen, box, 14, ["+y/-z"]);
        screen.Actions.Select(screen.Sent(new HollowBodyCommand { BodyId = screen.Actions.Selection!.Value, Thickness = 2, OpenFaces = "+z", Keep = HollowBodyCommand.Outside }, "bodyId"));
        var log = screen.Log().Count;
        Open(screen);
        Number(screen, HollowField.Height, "5");
        Assert.StartsWith("Pas vérifié : ", Said(screen), StringComparison.Ordinal);
        Assert.DoesNotContain("Changer", Labels(screen));
        screen.Key(Client.Core.Input.InputKey.Escape);
        Assert.Equal((null, log), (screen.Ui.Pieces.FunctionTool.Rectangle, screen.Log().Count));
    });

    [VulkanImageFact]
    public void The_Card_Has_Its_Pictures() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var phone in new[] { false, true })
        {
            using var screen = new StartScreen(phone);
            var box = Box(screen);
            Open(screen);
            screen.Picture(device, "hollow-ready");
            Number(screen, HollowField.Wall, "40");
            screen.Picture(device, "hollow-refused");
            screen.Actions.Select(box);
            var body = screen.Sent(new HollowBodyCommand { BodyId = box, Thickness = 2, OpenFaces = "+z", Keep = HollowBodyCommand.Inside }, "bodyId");
            Round(screen, body, 6, Corners);
            Open(screen);
            screen.Picture(device, "hollow-thin");
            Tap(screen, "Arrondir");
            screen.Picture(device, "hollow-rounded");
        }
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
