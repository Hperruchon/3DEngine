using Client.App.Ui;
using Design.Contracts.Joints;

namespace Client.App.Tests;

// Row B2.8 (TASK-0673, ADR-0309 item 5): which part a joint holds, and where a pull by hand stops.
public sealed class JointControlsTests
{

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
}
