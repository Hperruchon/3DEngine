using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts;
using Design.Core.Commands;
using Design.Contracts.Requirements;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B6.4 (TASK-0689): the card of the repeat, with the mouse on the PC and by touch on the phone.
[Collection(DearImGui.Collection)]
public sealed class RepeatToolTests
{
    // Made by touch, followed by a new size, and changed by a tap on a rib.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Row_Is_Made_Followed_And_Changed(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(phone);
        var steps = screen.Log().Count;
        Assert.Equal("11 nervures, 7,8 mm entre deux.", Said(screen));
        Assert.True(screen.Ui.Pieces.RepeatTool.Drawn > 6);
        AssertCard(screen);
        Number(screen, RepeatField.Pitch, "20");
        Assert.Equal("6 nervures, 17,6 mm entre deux.", Said(screen));
        Tap(screen, "Plus");
        AssertCard(screen);
        Assert.Equal(steps, screen.Log().Count);
        Tap(screen, "Créer");
        Assert.Equal(("6 nervures posées.", steps + 1), (screen.Line.Text, screen.Log().Count));
        Assert.Null(screen.Ui.Pieces.FunctionTool.Rectangle);

        screen.Do(new SetBoxSizeAction(screen.Log().OfType<CreateBoxCommand>().Single().CommandId, 140, 60, 30));
        Assert.Equal("La rangée a suivi la nouvelle taille : 8 au lieu de 6.", screen.Line.Text?.Replace('\u00a0', ' '));

        var rib = screen.Query<FacesInfo>(new GetFacesQuery { BodyId = screen.Actions.Selection!.Value }).Faces.First(face => RepeatTrial.IsTop(face));
        screen.Tap(screen.Place(rib.Point.X, rib.Point.Y, rib.Point.Z));
        Settle(screen);
        Assert.Contains(Labels(screen), label => label == "Changer");
        Number(screen, RepeatField.Width, "3");
        Tap(screen, "Changer");
        Assert.Equal(3, Assert.IsType<SetRepeatCommand>(screen.Log()[^1]).Width);
    });

    // A drawn wall below the limit warns, also when a round face leaves the word undecided. A wall with no complete measure is not shown.
    [Theory]
    [InlineData(1.19, LimitCheck.Undecided, true, "Attention : il reste 1,19 mm de paroi, la limite est 1,2 mm.")]
    [InlineData(1.21, LimitCheck.Undecided, true, "Paroi la plus mince : 1,21 mm.")]
    [InlineData(1.21, LimitCheck.Undecided, false, "Paroi pas vérifiée.")]
    public void The_Wall_Of_A_Groove_Warns_Below_The_Limit(double wall, string outcome, bool complete, string line) => TestLanguage.In("fr", () =>
    {
        var body = Guid.NewGuid();
        var check = new LimitCheck(Guid.NewGuid(), LimitCheck.Wall, 1.2, outcome, [new LimitItem(body, null, wall, outcome, true)], CheckBasis.DependsOnData);
        var answer = new WallsAndGapsInfo([body], [new WallMeasure(body, wall, null, null, complete, true)], null, 0, CheckBasis.DependsOnData, [check]);
        Assert.Equal(line, RepeatCopies.Wall(answer, body).Replace('\u00a0', ' '));
    });

    private static readonly RepeatChoice Four = new() { Mode = RepeatShapeCommand.FixedCount, Count = 4 };
    private static readonly RepeatChoice Grid = Four with { Shape = RepeatShapeCommand.Hole, Height = 31, Margin = 5, Count = 13, Grid = true, Count2 = 4 };

    private static StartScreen Open(bool phone)
    {
        var screen = new StartScreen(phone);
        screen.Actions.Select(screen.Sent(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 }, "bodyId"));
        screen.Do(new RepeatAction(screen.Actions.Selection!.Value));
        Assert.Equal(WindowTexts.Say("repeat.armed"), screen.Line.Text);
        screen.Tap(screen.Place(20, 10, 15));
        Settle(screen);
        return screen;
    }

    private static void Settle(StartScreen screen) => screen.SettleRepeat();

    private static string Said(StartScreen screen) => string.Join('\n', screen.Ui.Pieces.FunctionTool.Lines).Replace('\u00a0', ' ');

    private static IReadOnlyList<string> Labels(StartScreen screen) => screen.Ui.Pieces.FunctionTool.Choices;

    private static void Tap(StartScreen screen, string label)
    {
        screen.Frames(3);
        screen.Press(FunctionTool.Item(Labels(screen).Select((text, i) => (text, i)).First(one => one.text.StartsWith(label, StringComparison.Ordinal)).i));
        Settle(screen);
    }

    private static void Number(StartScreen screen, RepeatField field, string value)
    {
        Tap(screen, RepeatArm.Name(field));
        screen.Press(NumberPad.Item("Clear"));
        foreach (var key in value)
            screen.Press(NumberPad.Item(key.ToString()));
        screen.Press(NumberPad.Item("Apply"));
        Settle(screen);
    }

    private static void AssertCard(StartScreen screen)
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
