using Client.App.Ui;
using Design.Core.Commands;

namespace Client.App.Tests;

// Row B6.8 (TASK-1717): the third task of the mock-up as one chain, on the PC and on the phone. The other tasks have their own tests.
[Collection(DearImGui.Collection)]
public sealed class MockUpTasksTests
{
    // A hollow box with its lid gets rounds and ribs, then it grows from 100 to 140. The lid, the rounds, the ribs and the gap follow.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Task_3_The_Box_Grows_And_All_Follows(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        LidCardTests.HollowBox(screen);
        screen.Do(new LidAction(screen.Actions.Selection!.Value));
        LidCardTests.Make(screen);
        var gap = LidCardTests.Fit(screen).Split('\n')[0];
        var plan = LidCardTests.Plan(screen);
        var cut = screen.Actions.Selection!.Value;
        var body = screen.Sent(new RoundEdgesCommand { BodyId = cut, Radius = 2, Edges = $"face:{cut}:-x,face:{cut}:-y|face:{cut}:-x,face:{cut}:+y" }, "bodyId");
        screen.Actions.Select(body);
        screen.Do(new RepeatAction(body));
        screen.Tap(screen.Place(0, 33.2, 0));
        screen.SettleRepeat();
        screen.Do(new RepeatChoiceAction(new RepeatChoice { Margin = 5 }));
        screen.SettleRepeat();
        screen.Do(new RepeatButtonAction(RepeatButton.Make));
        var ribs = Assert.IsType<RepeatShapeCommand>(screen.Log()[^1]);
        Assert.Equal((body, "+y", 0, 0, 10), (ribs.BodyId, ribs.Element, ribs.DirectionY, ribs.DirectionZ, ribs.Pitch));

        screen.Do(new SetBoxSizeAction(plan.Box, 140, 60, 30));

        Assert.Equal("La rangée a suivi la nouvelle taille\u00a0: 14 au lieu de 10.", screen.Line.Text);
        Assert.Equal((-73.2, 73.2, 35.2), (screen.Box(screen.Actions.Selection!.Value).Min.X, screen.Box(screen.Actions.Selection!.Value).Max.X, screen.Box(screen.Actions.Selection!.Value).Max.Y));
        screen.Do(new LidAction(screen.Actions.Selection!.Value));
        LidCardTests.Settle(screen);
        Assert.Contains("Longueur\n144,8 mm", LidCardTests.Labels(screen));
        Assert.Equal(gap, LidCardTests.Fit(screen).Split('\n')[0]);
    });
}
