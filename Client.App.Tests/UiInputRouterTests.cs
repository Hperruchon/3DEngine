using Client.Core.Input;
using Client.App.Ui;

namespace Client.App.Tests;

// The routing of the samples between the panels and the intents (ADR-0027 item 4,
// TASK-0084), with no library and no GPU. These tests live here because only this verifier
// may reference the host (ADR-0027 item 8). They run on each runner.
public class UiInputRouterTests
{
    // A panel that covers the left half of a display of 1000 x 1000.
    private static bool OverPanel(double x, double y) => x < 500;

    private static PointerSample Mouse(double x, double y, PointerButtons buttons, PointerPhase phase)
        => new(DeviceKind.Mouse, 1, 0, x, y, 1, buttons, KeyModifiers.None, phase, 0);

    [Fact]
    public void A_Gesture_That_Starts_Over_A_Panel_Stays_With_The_Panel_When_It_Leaves_It()
    {
        var router = new UiInputRouter();

        var (panel, intents) = router.Route(
        [
            Mouse(100, 100, PointerButtons.Left, PointerPhase.Down),
            Mouse(700, 100, PointerButtons.Left, PointerPhase.Move),
            Mouse(700, 100, PointerButtons.Left, PointerPhase.Up),
        ], OverPanel, textActive: false);

        Assert.Equal(3, panel.Count);
        Assert.Empty(intents);
    }
}
