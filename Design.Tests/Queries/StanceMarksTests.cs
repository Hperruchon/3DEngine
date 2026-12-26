using Design.Contracts.Mechanics;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Mechanics;

namespace Design.Tests.Queries;

// ADR-0846 (row S7.13, TASK-1688): the marks of a block of 20 x 40 x 60 mm on the floor.
public class StanceMarksTests
{
    // Low is the lowest side of the block. A place that is more than 10 mm over the floor has no mark.
    [Theory]
    [InlineData(0, true, 4, true, 4, true)]
    [InlineData(5, true, 4, false, 0, false)]
    [InlineData(20, true, 0, false, 0, false)]
    [InlineData(5, false, 0, false, 0, false)]
    public async Task The_Marks_Say_What_Touches_And_Where_The_Centre_Is(int low, bool hasFloor, int places, bool touches, int outline, bool isInside)
    {
        var project = new MachineReaderTests.Project();
        if (hasFloor)
            await project.Do(new SetFloorCommand { Height = 0, NormalX = 0, NormalY = 0, NormalZ = 1, Surface = "steel" });
        var body = await project.Box((-10, -20, low), (20, 40, 60), "100");
        await project.Do(new SetContactShapeCommand { BodyId = body, Kind = ContactShapeRecord.Faces, Surface = "pla" });
        var marks = (await project.Session.Query<StanceMarksInfo>(new GetStanceMarksQuery { BodyId = body })).Result!;

        Assert.Equal((places, outline, isInside), (marks.Places.Count, marks.Outline.Count, marks.IsInside));
        Assert.All(marks.Places, place => Assert.Equal((touches, 10, 20, (double)low), (place.Touches, Math.Abs(place.At.X), Math.Abs(place.At.Y), place.At.Z)));
        Assert.Equal((double)low, marks.LowestHeight!.Value, 6);
        Assert.Equal(hasFloor ? new MarkPoint(0, 0, 0) : null, marks.Centre);
        if (places > 0)
            Assert.Equal((body, new MarkPoint(0, 0, 0), new MarkPoint(1, 0, 0), 30, 20), marks.Rounds.Select(round => (round.BodyId, round.Centre, round.Axis, round.Radius, round.Width)).Single());
    }
}
