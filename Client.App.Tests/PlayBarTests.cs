using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;

namespace Client.App.Tests;

// Row S3.8 (TASK-1687, screens.md 2.2): the play bar of the space « Animer ».
[Collection(DearImGui.Collection)]
public sealed class PlayBarTests
{
    // Jouer, Pause, the rail and the speed. The time is that of the motion: at the speed 1/2, one second takes two.
    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(360, 640, true)]
    public void The_Bar_Plays_Stops_And_Goes_To_A_Time(uint width, uint height, bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = OrdersToolTests.Open(width, height, phone, out _, out _);
        var bar = screen.Ui.Pieces.PlayBar;
        screen.Press(PlayBar.RunItem);
        Assert.False(bar.Playing);
        OrdersToolTests.Type(screen, "Chariot va à 90 mm en 4 s");
        OrdersToolTests.Press(screen, OrdersTool.CloseItem);
        screen.Press(PlayBar.SpeedItem);
        screen.Key(InputKey.J);
        Assert.True(bar.Playing);
        var from = bar.Time;
        for (var i = 0; i < 30; i++)
            screen.Frame();
        Assert.Equal(0.25, bar.Time - from, 2);
        screen.Press(PlayBar.RunItem);
        Assert.False(bar.Playing);
        var rail = screen.Ui.ItemRectangle(PlayBar.RailItem)!.Value;
        screen.Tap(new Vector2(rail.X + ((rail.Z - rail.X) / 2f), (rail.Y + rail.W) / 2f));
        Assert.InRange(bar.Time, 1.8, 2.2);
        Assert.NotNull(screen.Posed);
        // The keys of the command field open the list at its field, with what the person typed.
        if (!phone)
        {
            screen.Frame(new KeySample(InputKey.K, true, KeyModifiers.Control, 0), new TextSample("Roue 1 ", 0));
            screen.Frames(3);
            Assert.True(screen.Ui.Pieces.OrdersTool.Writes);
        }

        // Another space gives each part back.
        screen.Press(SpaceBar.SpaceItem(Space.Assemble));
        Assert.Equal((0d, null), (bar.Time, screen.Posed));
    });
}
