using System.Text.Json;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Values;
using Xunit;

namespace Design.Tests.Mechanics;

// Row S7.15 (TASK-0834): the places, the feet and the numbers of the motion on the floor that the window plays.
public sealed class FloorMotionTests
{
    private const double G = 9.81;

    // A block of 100 g whose weight leans as on a slope of 0.41, with the friction 0.31. The judge is the slide of a block: half of g (sin - friction cos) t2, down the slope.
    [Fact]
    public async Task A_Block_Slides_And_Its_Foot_Says_How_Far()
    {
        var project = await Floor("0.31");
        var body = await Box(project, (0, 0, 0), (60, 60, 5));
        var size = Math.Sqrt(1 + 0.41 * 0.41);
        var answer = await Check(project, await project.Do(new AddMotionCommand { MotionName = "Slide", Orders = "[{\"do\":\"wait\",\"for\":\"0.1\"}]", HeldBodyIds = "", WeightX = 0.41 / size, WeightY = 0, WeightZ = -1 / size }, "motionId"));
        var motion = answer.OnFloor!;
        var way = 500 * G * (0.41 - 0.31) / size * 0.01;
        Assert.Equal((body, 0.1), (Assert.Single(motion.Bodies), Math.Round(motion.Instants[^1].Time, 9)));
        Assert.InRange(motion.Instants.Count, 10, 12);
        var last = motion.Instants[^1];
        var foot = Assert.Single(last.Feet);
        Assert.True(foot.Touches);
        Assert.InRange(foot.Slip, way * 0.98, way * 1.02);
        Assert.InRange(last.Places[0].Shift.Length(), way * 0.98, way * 1.02);
        Assert.InRange((foot.Slide - last.Places[0].Shift).Length(), 0, way * 0.02);
        Assert.InRange(Math.Abs(motion.Normal.Dot(foot.At)), 0, 1e-6);
        Assert.Equal(foot.Slip, Number(answer, MotionGround.Line, "largest slip of a body in one step"), way * 0.02);

        // The file of a result has the numbers and not the places. An agent that asks the query gets the same.
        Assert.DoesNotContain(nameof(FloorMotion.Instants), JsonSerializer.Serialize(answer), StringComparison.OrdinalIgnoreCase);
        var kept = ResultText.Read(ResultText.Of(new("CheckMotion", 1, null, "key", DateTime.UnixEpoch, answer)))!.Answer;
        Assert.Null(kept.OnFloor);
        Assert.Equal(answer.Lines[0].Numbers, kept.Lines[0].Numbers);
    }

    // The mass centres of the box and of its arm are on the axis, so the motor gives the same effort when a person holds the box. That one has its own calculation.
    [Fact]
    public async Task The_Part_Of_The_Motor_Is_The_One_Of_The_Held_Machine()
    {
        var project = await Floor("0.9");
        var box = await Box(project, (0, 0, 0), (60, 60, 60), "9000");
        var pivot = await project.Join(JointRecord.Pivot, box, "+y", await Box(project, (-10, 60, 25), (80, 10, 10), "1000"));
        await project.Do(new AddMotorCommand
        {
            JointId = pivot,
            SheetId = await project.Do(new AddDataSheetCommand { Sheet = MotorRecordTests.Text("component", string.Join(',', CheckMotionTests.Motor("0.4", "750", "1/min", "0.2")), "\"reference\":\"ST-3215-C046\",") }, "sheetId"),
        }, "motorId");
        var orders = $"[{{'do':'moveTo','axis':'joint:{pivot}','to':'12','unit':'deg','in':'0.05'}}]";
        var free = Number(await Check(project, await project.Motion([], orders)), "motor", MotionCheck.PartOfMotor);
        var held = Number(await Check(project, await project.Motion([box], orders)), "motor", MotionCheck.PartOfMotor);
        Assert.InRange(held, 0.1, 1);
        Assert.InRange(free, held - 0.05, held + 0.05);
    }

    // A foot slides at 0.1 m/s for 50 ms, and it is in the air in between. A lift of 10 ms or more starts a new step. A shorter one does not.
    [Theory]
    [InlineData(5, 10)]
    [InlineData(30, 5)]
    public void A_Step_Starts_When_The_Foot_Comes_Down(int lift, double slip)
    {
        var log = new FloorLog(default, new(0, 0, 1), [new(0, 0, 0.01)], (100 + lift) / 1000.0, [(1, 2)]);
        Go(0.05);
        Assert.Null(log.LongestStep);
        Go(0.1);
        Assert.Null(log.LongestStep);
        Go(0.1);
        Assert.Equal(slip / 1000, log.LongestStep!.Value, 9);
        Assert.Equal(0.5, log.PartOf(0)!.Value, 9);
        var motion = log.Motion([Guid.Empty])!;
        Assert.Equal(slip, motion.Instants[^1].Feet[0].Slip, 6);
        Assert.Equal(-slip, motion.Instants[^1].Feet[0].Slide.X, 6);
        Assert.Equal(lift == 30, motion.Instants.Any(instant => instant.Feet is [{ Touches: false }]));

        void Go(double speed)
        {
            var end = 100 + lift;
            for (var at = 0; at < end; at++)
            {
                var isDown = at < 50 || at >= 50 + lift;
                BodyMotion[] places = [new(new(0, 0, 0.01), new(1, 0, 0, 0), new(isDown ? -speed : 0, 0, 0), default)];
                GroundState State(int time) => new(time / 1000.0, [], [], [0, -1]);
                log.Read(new(State(at), State(at + 1), false, default, 0), at == 0, places, places, isDown ? [(0, default)] : [], [isDown ? speed : 0]);
            }
        }
    }

    private static async Task<MachineReaderTests.Project> Floor(string friction)
    {
        var project = new MachineReaderTests.Project();
        await project.Do(new SetFloorCommand { Height = 0, NormalX = 0, NormalY = 0, NormalZ = 1, Surface = "steel" });
        var sheet = await project.Do(new AddDataSheetCommand { Sheet = (await project.Session.Query<LibraryInfo>(new GetLibraryQuery())).Result!.Sheets.Single(sheet => sheet.Key == "pla+steel").Text }, "sheetId");
        foreach (var (key, value) in new[] { ("bounce", "0"), ("friction", friction) })
            await project.Do(new SetDataValueCommand { SheetId = sheet, Key = key, Value = value, Low = value, High = value, Unit = "1", State = "measured", Source = "Written for the test." });
        return project;
    }

    private static async Task<Guid> Box(MachineReaderTests.Project project, (double X, double Y, double Z) low, (int X, int Y, int Z) size, string mass = "100")
    {
        var body = await project.Box(low, size, mass);
        await project.Do(new SetContactShapeCommand { BodyId = body, Kind = ContactShapeRecord.Faces, Surface = "pla" });
        return body;
    }

    private static async Task<CalculationAnswer> Check(MachineReaderTests.Project project, Guid motion)
        => (await project.Session.Query<CalculationAnswer>(new CheckMotionQuery { MotionId = motion })).Result!;

    private static double Number(CalculationAnswer answer, string line, string name)
        => Assert.Single(Assert.Single(answer.Lines, one => one.Name.StartsWith(line, StringComparison.Ordinal)).Numbers, number => number.Name == name).Value;
}
