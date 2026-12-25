using Client.Core.Input;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0116 item 2 (phase R20a, TASK-0341): the marks on the scene fade while the view turns, pans or zooms. ADR-0116 names this file in
// its enforced-by field. ToolRingTests looks at the ring.
public sealed class GestureFadeTests
{
    // Item 2: an orbit, a pan or a zoom starts the gesture; it runs while such intents come and for the hold after the last one;
    // a select does not start it.
    [Fact]
    public void A_Gesture_Runs_Until_The_Hold_After_Its_Last_Intent()
    {
        var timer = new GestureFadeTimer();
        timer.Step([new SelectIntent(1, 1)], 1d / 60);
        Assert.False(timer.Running);

        foreach (Intent intent in new Intent[] { new OrbitIntent(1, 0), new PanIntent(2, 0), new ZoomIntent(1.1) })
        {
            timer.Step([intent], 1d / 60);
            Assert.True(timer.Running, $"{intent} does not start the gesture.");
            timer.Step([], GestureFadeTimer.Hold / 2);
            Assert.True(timer.Running, $"The gesture of {intent} ends before the hold.");
            timer.Step([], GestureFadeTimer.Hold);
            Assert.False(timer.Running, $"The gesture of {intent} runs after the hold.");
        }
    }
}
