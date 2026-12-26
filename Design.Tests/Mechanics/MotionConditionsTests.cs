// The conditions and the trials of the motions, and the order that waits for a part (row S6.1, ADR-0854, TASK-1700).

using Design.Contracts;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Core.Geometry;
using Design.Tests.Wiring;
using Design.Values;

namespace Design.Tests.Mechanics;

public sealed class MotionConditionsTests
{
    private static SetMotionConditionsCommand Set(double gravity, double low = 1, double high = 1, double? delay = null)
        => new() { Gravity = gravity, FrictionLow = low, FrictionHigh = high, AcceptedDelay = delay };

    private static AddMotionTrialCommand Trial(Guid motion, string name, string key) => new() { TrialName = name, MotionId = motion, ResultKey = key };

    private static async Task Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, result.Error?.Message);
    }

    private static async Task<(MotionConditionsRecord?, string)> Kept(DocumentSession session)
        => ((await session.Query<MotionConditionsInfo>(new GetMotionConditionsQuery())).Result!.Conditions,
            string.Join(',', (await session.Query<MotionTrialsInfo>(new GetMotionTrialsQuery())).Result!.Trials.Select(trial => trial.Name + "=" + trial.ResultKey)));

    private static Task<MachineReading> Reading(DocumentSession session, Guid motion) => session.Read((view, _) => MachineReader.Begin(
        SectionView.Live(view), new InProcessMeshBackend(), view.Records<MotionRecord>().Single(item => item.Id == motion), CancellationToken.None));

    private static async Task<CalculationAnswer> Check(CheckMotionTests.Carriage carriage)
        => (await carriage.Project.Session.Query<CalculationAnswer>(new CheckMotionQuery { MotionId = carriage.Motion })).Result!;

    // Acceptance: undo, redo, save, open. The file is open from the start, so it holds each step.
    [Fact]
    public async Task The_Conditions_And_The_Trials_Survive_Undo_Redo_Save_And_Open()
    {
        var project = new MachineReaderTests.Project();
        var session = project.Session;
        var path = Path.Combine(Path.GetTempPath(), $"S6.1-{Guid.NewGuid()}{DocumentFile.Extension}");
        DocumentFile.Create(session, path);
        var motion = await project.Motion([await project.Box((0, 0, 0), (20, 20, 20))]);
        Assert.Equal(((MotionConditionsRecord?)null, string.Empty), await Kept(session));
        await Applied(session, Set(1.62, 0.8, 1.25, 0.1));
        await Applied(session, Set(3.71));
        await Applied(session, new UndoCommand());
        var kept = new MotionConditionsRecord(1.62, 0.8, 1.25, 0.1);
        var first = Trial(motion, "Trial 1", "key-1");
        await Applied(session, first);
        await Applied(session, Trial(motion, "Trial 2", "key-2"));
        Assert.Equal((kept, "Trial 1=key-1,Trial 2=key-2"), await Kept(session));
        await Applied(session, new RemoveMotionTrialCommand { TrialId = first.CommandId });
        // The motion goes away with its trials, in one step.
        await Applied(session, new RemoveMotionCommand { MotionId = motion });
        Assert.Equal((kept, string.Empty), await Kept(session));
        await Applied(session, new UndoCommand());
        Assert.Equal((kept, "Trial 2=key-2"), await Kept(session));
        await Applied(session, new UndoCommand());
        await Applied(session, new RedoCommand());
        try
        {
            session.Close();
            var opened = new MachineReaderTests.Project().Session;
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal((kept, "Trial 2=key-2"), await Kept(opened));
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    // Each refused value, with a word of its reason. The last ones are the rules of a trial.
    [Fact]
    public async Task A_Wrong_Value_Is_Refused()
    {
        var project = new MachineReaderTests.Project();
        var motion = await project.Motion([await project.Box((0, 0, 0), (20, 20, 20))]);
        await Applied(project.Session, Set(9.81));
        await Applied(project.Session, Trial(motion, "Trial 1", "key-1"));
        foreach (var (command, code) in new (Command, string)[]
        {
            (Set(0), DiagnosticCodes.MotionConditionsInvalid),
            (Set(-1), DiagnosticCodes.MotionConditionsInvalid),
            (Set(100.1), DiagnosticCodes.MotionConditionsInvalid),
            (Set(1, low: 0), DiagnosticCodes.MotionConditionsInvalid),
            (Set(1, low: 1.1, high: 1.2), DiagnosticCodes.MotionConditionsInvalid),
            (Set(1, high: 0.9), DiagnosticCodes.MotionConditionsInvalid),
            (Set(1, high: 11), DiagnosticCodes.MotionConditionsInvalid),
            (Set(1, delay: -0.1), DiagnosticCodes.MotionConditionsInvalid),
            (Set(9.81), DiagnosticCodes.MotionConditionsInvalid),
            (Trial(motion, "Trial 2", "key-1"), DiagnosticCodes.MotionInvalid),
            (Trial(motion, "Trial 2", " "), DiagnosticCodes.MotionInvalid),
            (Trial(motion, "a\nb", "key-2"), DiagnosticCodes.MotionInvalid),
            (Trial(Guid.NewGuid(), "Trial 2", "key-2"), DiagnosticCodes.MotionNotFound),
            (new RemoveMotionTrialCommand { TrialId = motion }, DiagnosticCodes.MotionTrialNotFound),
        })
        {
            var result = await project.Session.Apply(command);
            Assert.True((result.Status, result.Error?.Code) == (CommandStatus.Rejected, code), $"{command}: {result.Status} {result.Error?.Code}");
        }
    }

    // Each condition is counted, and it is in the key of the result. Factors of 1 and the usual gravity change nothing.
    [Fact]
    public async Task Each_Condition_Changes_The_Reading_And_Its_Key()
    {
        var carriage = await CheckMotionTests.Build();
        var (session, motion) = (carriage.Project.Session, carriage.Motion);
        string Key(MachineReading reading) => MotionInputs.Of("Test", 1, reading).Key();
        var plain = await Reading(session, motion);
        await Applied(session, Set(9.81));
        var keys = new List<string> { Key(plain) };
        Assert.Equal(keys[0], Key(await Reading(session, motion)));
        foreach (var set in new[] { Set(19.62), Set(9.81, low: 0.5), Set(9.81, high: 2), Set(9.81, delay: 0.3) })
        {
            await Applied(session, set);
            var reading = await Reading(session, motion);
            keys.Add(Key(reading));
            Assert.Equal(set.Gravity / 9.81 * plain.Gravity.Z, reading.Gravity.Z, 12);
            Assert.Equal(set.AcceptedDelay, reading.Motion.AcceptedDelay);
            var (before, after) = (plain.Motors[0].Points[0].SlideFriction, reading.Motors[0].Points[0].SlideFriction);
            Assert.Equal(set.FrictionLow, after!.Low!.Value / before!.Low!.Value, 9);
            Assert.Equal(set.FrictionHigh, after.High!.Value / before.High!.Value, 9);
        }
        Assert.Equal(5, keys.Distinct().Count());
        // Twice the gravity: the load of 12 N on the way is 24 N, so the motor needs more.
        double Effort(CalculationAnswer answer) => answer.Lines[0].Numbers.Single(number => number.Name == "highest effort of the motor").Value;
        await Applied(session, Set(9.81));
        var light = Effort(await Check(carriage));
        await Applied(session, Set(19.62));
        Assert.True(Effort(await Check(carriage)) > 1.5 * light);
    }

    // Acceptance: the leg of three steps lasts 2.4 s (docs/design/fiches/ordres.txt). At 1.4 s the hip is at 35 - 40 x (0.4 s) and the knee is at 30.
    [Fact]
    public async Task The_Leg_Of_Three_Steps_Lasts_Two_Seconds_And_Four_Tenths()
    {
        var project = new MachineReaderTests.Project();
        var hip = await project.Box((0, 0, 0), (20, 20, 20));
        var thigh = await project.Box((20, 0, 0), (20, 20, 20));
        var (first, second) = (await project.Join(JointRecord.Pivot, hip, "+x", thigh), await project.Join(JointRecord.Pivot, thigh, "+x", await project.Box((40, 0, 0), (20, 20, 20))));
        await project.Turn(first, -5 * Math.PI / 180);
        await project.Turn(second, 30 * Math.PI / 180);
        string To(Guid joint, int place, string time) => $"{{'do':'moveTo','axis':'joint:{joint}','to':'{place}','unit':'deg','in':'{time}'}}";
        var motion = await project.Motion([hip],
            $"[{{'do':'repeat','times':'3','orders':[{{'do':'together','lines':[[{To(first, 35, "0.4")}],[{To(second, 70, "0.2")},{To(second, 30, "0.2")}]]}},{To(first, -5, "0.4")}]}}]");
        var reading = await Reading(project.Session, motion);
        var orders = MotionOrders.Of(reading.Motion.Orders, reading.Joints);
        Assert.Null(orders.Fault);
        Assert.Equal(2.4, orders.End, 12);
        double Place(Guid joint, double time) => orders.Joints[reading.Joints.ToList().FindIndex(item => item.JointId == joint)].Wanted(time, time)!.Value.Value * 180 / Math.PI;
        foreach (var (time, hipAt, kneeAt) in new[] { (0.0, -5.0, 30.0), (0.2, 15.0, 70.0), (0.4, 35.0, 30.0), (0.8, -5.0, 30.0), (1.8, 15.0, 70.0), (2.4, -5.0, 30.0) })
            Assert.Equal((hipAt, kneeAt), (Math.Round(Place(first, time), 6), Math.Round(Place(second, time), 6)));
    }

    // An order that the calculation does not count takes the word "good" away, in each check that follows the orders.
    [Theory]
    [InlineData("{'do':'wait','component':'component:@','atMost':'2'}", "sensor ", Verdict.Refused)]
    [InlineData("{'do':'switch','component':'component:@','state':'on'}", "orders", Verdict.Depends)]
    public async Task A_Wait_For_A_Part_That_Is_No_Sensor_Or_A_Switch_Is_Never_Good(string order, string name, Verdict word)
    {
        var carriage = await CheckMotionTests.Build();
        Assert.Equal(Verdict.Good, (await Check(carriage)).Verdict);
        var sheet = await carriage.Project.Do(new AddDataSheetCommand { Sheet = WiringProject.Text("battery", "p plus, m minus") }, "sheetId");
        var part = await carriage.Project.Do(new AddComponentCommand { ComponentName = "Stop", SheetId = sheet }, "componentId");
        CheckMotionTests.Carriage With(Guid motion) => carriage with { Motion = motion };
        AddMotionCommand Motion(Guid component) => new()
        {
            MotionName = "Lift and stop", HeldBodyIds = carriage.Rail.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1, AllowedGap = 0.1, AllowedTurn = "1",
            Orders = $"[{{'do':'moveTo','axis':'joint:{carriage.Slider}','to':'140','unit':'mm','in':'2'}},{order.Replace("@", component.ToString(), StringComparison.Ordinal)}]".Replace('\'', '"'),
        };
        var answer = await Check(With(await carriage.Project.Do(Motion(part), "motionId")));
        Assert.NotEqual(Verdict.Good, answer.Verdict);
        Assert.Contains(answer.Lines, line => line.Name.StartsWith(name, StringComparison.Ordinal) && line.Verdict == word);
        Assert.DoesNotContain(answer.Lines, line => line.Name == "contact" && line.Verdict == Verdict.Good);
        Assert.Equal(DiagnosticCodes.MotionOrderInvalid, (await carriage.Project.Session.Apply(Motion(Guid.NewGuid()))).Error?.Code);
    }
}
