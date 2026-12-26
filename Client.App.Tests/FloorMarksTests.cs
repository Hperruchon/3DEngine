using Design.Contracts.Mechanics;
using Design.Core.Queries;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0846 (row S7.13, TASK-1688): the marks of the floor in pixels. The arrows go down the slope at the feet that touch, and only when the machine slides.
public sealed class FloorMarksTests
{
    [Theory]
    [InlineData(false, 0.0, true, 0)]
    [InlineData(true, 0.0, true, 0)]
    [InlineData(true, 0.6, false, 0)]
    [InlineData(true, 0.6, true, 3)]
    public void The_Marks_Follow_The_Floor(bool hasFloor, double lean, bool slides, int arrows)
    {
        StancePlace At(double x, double y, bool touches) => new(Guid.NewGuid(), new(x, y, 0), touches);
        MarkPoint[] outline = [new(0, 0, 0), new(10, 0, 0), new(0, 10, 0)];
        var marks = new StanceMarksInfo([], [At(0, 0, true), At(10, 0, true), At(0, 10, true), At(9, 9, false)], outline, new(3, 3, 0), true, 0, []);
        var tool = new FloorMarks();
        tool.Show(hasFloor ? new FloorRecord(0, lean, 0, Math.Sqrt(1 - lean * lean), FloorRecord.UnknownSurface) : null, marks, slides, ScrewMarksTests.Seen(), 1280, 720);
        Assert.Equal(hasFloor ? (4, 3, 4, arrows, true) : (0, 0, 0, 0, null), tool.Drawn);
    }
}
