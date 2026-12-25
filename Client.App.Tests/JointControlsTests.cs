using Client.App.Ui;
using Design.Contracts.Joints;

namespace Client.App.Tests;

// Row B2.8 (TASK-0673, ADR-0309 item 5): which part a joint holds, and where a pull by hand stops.
public sealed class JointControlsTests
{
    [Fact]
    public void Only_The_Child_Of_A_Pivot_Turns()
    {
        var controls = new JointControls();
        var (body, other) = (Guid.NewGuid(), Guid.NewGuid());
        Assert.False(controls.Held(body));
        foreach (var (kind, turns) in new[] { (JointRecord.Pivot, true), (JointRecord.Slider, false), (JointRecord.Fixed, false) })
        {
            controls.Show(new JointShown(body, Guid.NewGuid(), kind, new JointValue(1, 0, 0)));
            Assert.Equal((true, turns, false, false), (controls.Held(body), controls.Turns(body), controls.Held(other), controls.Turns(other)));
        }
    }

    // The limits go from 0 to 90 degrees and the first contact is at 20 degrees.
    [Theory]
    [InlineData(0, 10, 20.0, 10)]
    [InlineData(0, 45, 20.0, 20)]
    [InlineData(0, 45, null, 45)]
    [InlineData(20, 45, 20.0, 45)]
    [InlineData(30, 60, 20.0, 60)]
    [InlineData(60, 5, 20.0, 5)]
    public void A_Pull_Stops_At_The_First_Contact(double start, double value, double? contact, double expected)
    {
        var limits = new JointLimits(TurnHandle.FromDegrees(0)!, TurnHandle.FromDegrees(90)!);
        var stopped = TurnHandle.Stopped(TurnHandle.FromDegrees(start)!, TurnHandle.FromDegrees(value)!, contact is { } at ? TurnHandle.FromDegrees(at) : null, limits);
        Assert.Equal(expected, TurnHandle.Degrees(stopped), 9);
    }

    // With no limits the app knows no travel, so it stops nothing.
    [Fact]
    public void A_Joint_With_No_Limits_Has_No_Stop()
        => Assert.Equal(45, TurnHandle.Degrees(TurnHandle.Stopped(TurnHandle.FromDegrees(0)!, TurnHandle.FromDegrees(45)!, TurnHandle.FromDegrees(20), null)), 9);
}
