using Client.Core.Input;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// The arm of the button Face (ADR-0053 item 6, finding V77 of the second codebase review of 2026-11-03, TASK-0177): the
// button arms a tap when no sketch is active, a tap to select takes it, and each start of a sketch and of a calibration
// ends it. Finding V84 of the codebase review of 2026-11-05 (TASK-0181): the panel applies each of its actions to the
// arm, so a press of the real buttons drives it.
[Collection(DearImGui.Collection)]
public class FaceArmTests
{
    private static readonly SelectIntent Tap = new(10, 20);

    private static void Run(AppWindow ui, string name) => ui.Commands.Of([], null).Single(command => command.Name == name).Run();

    [Fact]
    public void The_Button_Arms_A_Tap_And_The_Tap_Takes_It_One_Time()
    {
        var arm = new FaceArm();
        Assert.False(arm.Take(Tap, out _));

        Assert.Equal(FaceArm.ArmedMessage, arm.Panel(new SketchOnFaceAction(), sketchActive: false));
        Assert.False(arm.Take(new OrbitIntent(1, 1), out _));
        Assert.True(arm.Take(Tap, out var taken));

        Assert.Equal(Tap, taken);
        Assert.False(arm.Armed);
        Assert.False(arm.Take(Tap, out _));
    }
}
