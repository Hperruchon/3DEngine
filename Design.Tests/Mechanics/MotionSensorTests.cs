// The order that waits for a sensor, and the settings of the sensor (row S6.2, ADR-0855, TASK-1701).

using Design.Contracts;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Tests.Electric;
using Design.Tests.Wiring;
using Design.Values;

namespace Design.Tests.Mechanics;

public sealed class MotionSensorTests
{
    private const string Move = "{'do':'moveTo','axis':'joint:@','to':'140','unit':'mm','in':'0.5'}";
    private const string Wait = "{'do':'wait','component':'component:#','atMost':'2'}";
    private const string Back = "{'do':'moveTo','axis':'joint:@','to':'40','unit':'mm','in':'0.5'}";

    // Acceptance: case 36. The word is the one of the whole check, and the sensor is never the reason of a "good" when it cannot touch.
    [Fact]
    public async Task Case_36_The_Order_Follows_The_Part_And_Not_Its_Name()
    {
        var carriage = await CheckMotionTests.Build();
        var project = carriage.Project;
        async Task<Guid> Part(string kind, string pins, string links = "") => await project.Do(new AddComponentCommand
        {
            ComponentName = "Butée", SheetId = await project.Do(new AddDataSheetCommand { Sheet = WiringProject.Text(kind, pins, links: links) }, "sheetId"),
        }, "componentId");
        var (stop, battery) = (await Part("sensor", "p plus, m minus"), await Part("battery", "p plus, m minus"));
        await project.Do(new SetComponentSettingCommand { ComponentId = stop, Key = "touchAt", Value = "0.8" }, "componentId");
        var motion = await project.Do(new AddMotionCommand
        {
            MotionName = "Lift", HeldBodyIds = carriage.Rail.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1, AllowedGap = 0.1, AllowedTurn = "1",
            Orders = $"[{Move.Replace("0.5", "2")},{{'do':'wait','component':'component:{stop}','atMost':'3'}}]".Replace("@", carriage.Slider.ToString()).Replace('\'', '"'),
        }, "motionId");
        async Task<CalculationAnswer> Check() => (await project.Session.Query<CalculationAnswer>(new CheckMotionQuery { MotionId = motion })).Result!;
        async Task<ResultLine> Line() => Assert.Single((await Check()).Lines, line => line.Name == $"sensor {stop}");

        await project.Do(new ConnectPinsCommand { ComponentA = battery, PinA = "p", ComponentB = stop, PinB = "p" }, "connectionId");
        var open = await Line();
        Assert.Equal(MotionOrders.NotWired, open.Reason);
        await project.Do(new ConnectPinsCommand { ComponentA = battery, PinA = "m", ComponentB = stop, PinB = "m" }, "connectionId");
        await project.Do(new RenameComponentCommand { ComponentId = stop, ComponentName = "Fin de course" }, "componentId");
        var (wired, whole) = (await Line(), await Check());
        Assert.Equal((Verdict.Good, MotionOrders.TouchesInTime), (whole.Verdict, wired.Reason));
        Assert.Contains(MotionOrders.TouchGiven, whole.NotCounted);

        await project.Do(new RemoveComponentCommand { ComponentId = stop }, "componentId");
        var gone = await Line();
        ElectricCase.Check("ELE-36", new()
        {
            ["word of the order, with no component of that identifier"] = gone.Verdict,
            ["word of the order, with the minus of the sensor not connected"] = open.Verdict,
            ["word of the order, with the sensor connected and then renamed to \"Fin de course\""] = wired.Verdict,
        });
    }

    // Acceptance: "Attends Butée" stops the list. The carriage goes from 40 to 140 mm in 0.5 s, so it is at 90 mm at 0.25 s.
    // from and to are the range on the joint, in mm. "end" is the second when the list ends, "place" the place of the carriage then.
    [Fact]
    public async Task The_Wait_Stops_The_List()
    {
        var carriage = await CheckMotionTests.Build();
        var reading = await carriage.Project.Session.Read((view, _) => MachineReader.Begin(
            SectionView.Live(view), new InProcessMeshBackend(), view.Records<MotionRecord>().Single(item => item.Id == carriage.Motion), CancellationToken.None));
        var id = Guid.NewGuid();
        MachineSensor Given(double? touches, double? leaves = double.PositiveInfinity, bool body = false) => new(id, true, null, double.NegativeInfinity, double.PositiveInfinity, body, touches, touches is null ? null : leaves);
        MachineSensor On(double from, double to = double.PositiveInfinity, double? touches = null) => new(id, true, carriage.Slider, from / 1000, to / 1000, false, touches, touches is null ? null : double.PositiveInfinity);
        const string Beside = "{'do':'together','lines':[[" + Wait + "],[" + Move + "]]}";
        (string Case, string Orders, MachineSensor Sensor, Verdict Word, string Reason, double End, double Place)[] cases =
        [
            ("touches at 0.8 s and stays", $"{Move},{Wait},{Back}", Given(0.8), Verdict.Good, MotionOrders.TouchesInTime, 1.3, 40),
            ("touches before the wait and stays", $"{Move},{Wait},{Back}", Given(0.2), Verdict.Good, MotionOrders.TouchesInTime, 1, 40),
            ("touches and leaves before the wait", $"{Move},{Wait},{Back}", Given(0.2, 0.3), Verdict.Refused, MotionOrders.NeverTouched, 2.5, 140),
            ("leaves at the first instant of the wait", $"{Move},{Wait},{Back}", Given(0.2, 0.5), Verdict.Refused, MotionOrders.NeverTouched, 2.5, 140),
            ("leaves at the end of five waits of 0.1 s", $"{Move},{string.Join(',', Enumerable.Repeat("{'do':'wait','for':'0.1'}", 5))},{Wait},{Back}", Given(0.9, 1), Verdict.Refused, MotionOrders.NeverTouched, 3, 140),
            ("touches after the longest wait", $"{Move},{Wait},{Back}", Given(2.6), Verdict.Refused, MotionOrders.NeverTouched, 2.5, 140),
            ("touches at the last instant of the wait", $"{Move},{Wait},{Back}", Given(2.5), Verdict.Refused, MotionOrders.NeverTouched, 2.5, 140),
            ("two waits, the second fails", $"{Wait},{Move},{Wait},{Back}", Given(0.1, 0.2), Verdict.Refused, MotionOrders.NeverTouched, 2.6, 140),
            ("a body, with an instant", $"{Move},{Wait},{Back}", Given(0.8, body: true), Verdict.Depends, MotionOrders.OnBody, 1.3, 40),
            ("a body, with no instant", $"{Move},{Wait},{Back}", Given(null, body: true), Verdict.Depends, MotionOrders.OnBody, 0, 0),
            ("no setting", $"{Move},{Wait},{Back}", Given(null), Verdict.Depends, MotionOrders.Waits, 0, 0),
            ("a range that the motion crosses", $"{Beside},{Back}", On(90), Verdict.Depends, MotionOrders.OnJoint, 1, 40),
            ("the wait ends at the crossing", Beside.Replace(Wait, Wait + ",{'do':'wait','for':'1'}"), On(90), Verdict.Depends, MotionOrders.OnJoint, 1.25, 140),
            ("the joint touches at the last instant of the wait", Beside.Replace("'2'", "'0.25'"), On(90), Verdict.Refused, MotionOrders.NeverTouched, 0.25, 90),
            ("a range that starts below", $"{Wait},{Move}", On(double.NegativeInfinity, 50), Verdict.Depends, MotionOrders.NoWatched, 0, 0),
            ("a range that the motion does not reach", $"{Beside},{Back}", On(141), Verdict.Refused, MotionOrders.NeverTouched, 2, 140),
            ("the joint wins over the instant", $"{Move},{Wait}", On(100, touches: 1), Verdict.Depends, MotionOrders.OnJoint, 0.5, 140),
        ];
        foreach (var one in cases)
        {
            var orders = MotionOrders.Of($"[{one.Orders}]".Replace("@", carriage.Slider.ToString()).Replace("#", id.ToString()).Replace('\'', '"'), reading.Joints, [one.Sensor]);
            var (word, reason) = orders.Fault is { } fault ? (orders.FaultWord, fault) : (Assert.Single(orders.Notes).Word, orders.Notes[0].Reason);
            Assert.Equal((one.Case, one.Word, one.Reason), (one.Case, word, reason));
            if (one.End == 0)
                continue;
            Assert.True(Math.Abs(one.End - orders.End) < 1e-6, $"{one.Case}: {orders.End}");
            Assert.True(Math.Abs(one.Place - (orders.Joints.Values.Single().Wanted(orders.End, orders.End)!.Value.Value * 1000)) < 1e-6, one.Case);
        }

        // The second way: the first of many equal steps where the plan is in the range. The wait must end in this step.
        var move = MotionOrders.Of($"[{Move}]".Replace("@", carriage.Slider.ToString()).Replace('\'', '"'), reading.Joints).Joints.Values.Single();
        foreach (var from in new[] { 41.0, 55.5, 90, 123.4, 139.99 })
        {
            const double Step = 0.0001;
            var first = Enumerable.Range(0, 5001).First(step => move.Wanted(step * Step, step * Step)!.Value.Value >= (from / 1000) - 1e-12) * Step;
            var end = MotionOrders.Of($"[{Beside.Replace(Wait, Wait + ",{'do':'wait','for':'1'}")}]".Replace("@", carriage.Slider.ToString()).Replace("#", id.ToString()).Replace('\'', '"'), reading.Joints, [On(from)]).End - 1;
            Assert.InRange(end, first - Step - 1e-9, first + 1e-9);
        }
    }

    private const string TurnOn = "{'do':'turnAt','axis':'joint:@','speed':'90','speedUnit':'deg/s','in':'0.2'}";
    private const string TurnOff = "{'do':'stop','axis':'joint:@','in':'0.2'}";

    // Row S6.11, by hand: 90 deg/s is there after 0.2 s and 9 degrees, and the stop takes 0.2 s and 9 degrees too. With a touch at 0.8 s, the arm goes 9 + 54 + 9 = 72 degrees in 1 s.
    // end is the second when the list ends, place the place of the arm then, in degrees. The arm can turn from -30 to 80 degrees.
    [Fact]
    public async Task A_Pivot_Turns_Until_Its_Sensor_Touches()
    {
        var (project, pivot, motion, stop) = await Arm("[]");
        var joint = (await project.Session.Read((view, _) => MachineReader.Begin(
            SectionView.Live(view), new InProcessMeshBackend(), view.Records<MotionRecord>().Single(item => item.Id == motion), CancellationToken.None))).Joints.Single(item => item.JointId == pivot);
        MachineSensor Touch(double at) => new(stop, true, null, double.NegativeInfinity, double.PositiveInfinity, false, at, double.PositiveInfinity);
        MachineSensor From(double degrees) => new(stop, true, pivot, degrees * SineCosine.Degree, double.PositiveInfinity, false, null, null);
        const string Rest = "{'do':'wait','for':'0.3'}";
        var other = TurnOn.Replace("'90'", "'-90'").Replace("'0.2'", "'0.4'");
        (string Case, string Orders, MachineSensor Sensor, Verdict Word, string Reason, double End, double Place)[] cases =
        [
            ("touches at 0.8 s", $"{TurnOn},{Wait},{TurnOff}", Touch(0.8), Verdict.Good, MotionOrders.TouchesInTime, 1, 72),
            ("then it comes back", $"{TurnOn},{Wait},{TurnOff},{Rest},{{'do':'moveTo','axis':'joint:@','to':'0','unit':'deg','in':'1'}}", Touch(0.8), Verdict.Good, MotionOrders.TouchesInTime, 2.3, 0),
            ("a wait more before the stop", $"{TurnOn},{Wait},{{'do':'wait','for':'0.05'}},{TurnOff}", Touch(0.8), Verdict.Good, MotionOrders.TouchesInTime, 1.05, 76.5),
            ("the other way: 9 + 27, then 9 - 9 in 0.4 s, 0.3 s back, and 9 to stop", $"{TurnOn},{Wait},{other},{Rest},{TurnOff}", Touch(0.5), Verdict.Good, MotionOrders.TouchesInTime, 1.4, 0),
            ("a speed that is almost zero is still a turn", $"{TurnOn},{Wait},{TurnOn.Replace("'90'", "'-0.000000000000000001'")},{TurnOff}", Touch(0.8), Verdict.Good, MotionOrders.TouchesInTime, 1.2, 72),
            ("its own place, at 45 degrees", $"{TurnOn},{Wait},{TurnOff}", From(45), Verdict.Depends, MotionOrders.OnJoint, 0.8, 54),
            ("past the limit of the joint", $"{TurnOn},{Wait},{TurnOff}", Touch(0.9), Verdict.Refused, MotionOrders.OutOfStops, 0, 0),
            ("past the limit, and back before the end", $"{TurnOn},{Wait},{other},{Rest},{TurnOff}", Touch(0.95), Verdict.Refused, MotionOrders.OutOfStops, 0, 0),
            ("a sensor past the limit", $"{TurnOn},{Wait},{TurnOff}", From(85), Verdict.Refused, MotionOrders.OutOfStops, 0, 0),
            ("no touch, and the arm passes its limit", $"{TurnOn},{Wait},{TurnOff}", Touch(5), Verdict.Refused, MotionOrders.NeverTouched, 0, 0),
            ("no touch before the arm is at its limit", $"{TurnOn},{Wait.Replace("'2'", "'0.5'")},{TurnOff}", Touch(5), Verdict.Refused, MotionOrders.NeverTouched, 0.7, 54),
            ("no stop", $"{TurnOn},{Wait}", Touch(0.8), Verdict.NotVerified, MotionOrders.FreeTurn, 0, 0),
            ("a move before the stop", $"{TurnOn},{Wait},{{'do':'moveTo','axis':'joint:@','to':'0','unit':'deg','in':'1'}}", Touch(0.8), Verdict.NotVerified, MotionOrders.FreeTurn, 0, 0),
            ("a released motor", $"{TurnOn},{Wait},{TurnOff.Replace("}", ",'then':'release'}")}", Touch(0.8), Verdict.NotVerified, MotionOrders.FreeTurn, 0, 0),
            ("a turn with no time", $"{TurnOn.Replace(",'in':'0.2'", "")},{Wait},{TurnOff}", Touch(0.8), Verdict.NotVerified, MotionOrders.NoTime, 0, 0),
            ("a stop with no time", $"{TurnOn},{Wait},{TurnOff.Replace(",'in':'0.2'", "")}", Touch(0.8), Verdict.NotVerified, MotionOrders.NoTime, 0, 0),
        ];
        foreach (var one in cases)
        {
            var orders = MotionOrders.Of($"[{one.Orders}]".Replace("@", pivot.ToString()).Replace("#", stop.ToString()).Replace('\'', '"'), [joint], [one.Sensor]);
            var (word, reason) = orders.Fault is { } fault ? (orders.FaultWord, fault) : (Assert.Single(orders.Notes).Word, orders.Notes[0].Reason);
            Assert.Equal((one.Case, one.Word, one.Reason), (one.Case, word, reason));
            if (one.End == 0)
                continue;
            Assert.True(Math.Abs(one.End - orders.End) < 1e-6, $"{one.Case}: {orders.End}");
            var order = orders.Joints.Values.Single();
            Assert.True(Math.Abs(one.Place - (order.Wanted(orders.End, orders.End)!.Value.Value / SineCosine.Degree)) < 1e-4, one.Case);
            // Each planned end is the end of an order: the rest inside a change of direction is not one.
            Assert.Equal(one.Word == Verdict.Refused ? 0 : one.Case.StartsWith("then it", StringComparison.Ordinal) ? 2 : 1, order.Ends.Count());
            // The second way: the sum of the speeds of many short steps is the place, so the place has no jump.
            const int Steps = 20_000;
            var sum = Enumerable.Range(0, Steps).Sum(step => order.Wanted((step + 0.5) * orders.End / Steps, (step + 0.5) * orders.End / Steps)!.Value.Speed) * orders.End / Steps;
            Assert.True(Math.Abs(one.Place - (sum / SineCosine.Degree)) < 0.01, $"{one.Case}: {sum / SineCosine.Degree}");
        }
    }

    // The arm has 50 g x ((60 x 60 + 10 x 10) / 12 + 25 x 25) mm2 = 0.0000467 kg.m2 about its pivot, so 90 deg/s in 0.2 s needs 0.00037 N.m. A motor of 0.0001 N.m is too weak.
    [Theory]
    [InlineData("0.4", "360", "0.8", "good", null)]
    [InlineData("0.4", "360", "5", "refused", MotionOrders.NeverTouched)]
    [InlineData("0.0001", "360", "0.8", "refused", MotionCheck.DoesNotFollow)]
    public async Task An_Arm_That_Stops_At_Its_Sensor_Has_Its_Word(string stall, string speed, string touch, string word, string? reason)
    {
        var (project, _, motion, _) = await Arm($"[{TurnOn},{Wait},{TurnOff}]", stall, speed, touch);
        var answer = (await project.Session.Query<CalculationAnswer>(new CheckMotionQuery { MotionId = motion })).Result!;
        Assert.True(word == Verdicts.Token(answer.Verdict), string.Join('\n', answer.Lines.Select(line => $"{line.Name}: {Verdicts.Token(line.Verdict)} {line.Reason}")));
        if (reason is not null)
            Assert.Contains(answer.Lines, line => line.Verdict == Verdict.Refused && line.Reason!.StartsWith(reason, StringComparison.Ordinal));
    }

    // An arm of 60 mm and 50 g on a pivot along the weight, from -30 to 80 degrees, with a sensor that is connected.
    private static async Task<(MachineReaderTests.Project Project, Guid Pivot, Guid Motion, Guid Sensor)> Arm(string orders, string stall = "0.4", string speed = "360", string touch = "0.8")
    {
        var project = new MachineReaderTests.Project();
        var foot = await project.Box((0, 0, 0), (20, 20, 20));
        var pivot = await project.Join(JointRecord.Pivot, foot, "+y", await project.Box((5, 21, 5), (60, 10, 10), "50"));
        await project.Do(new SetJointLimitsCommand
        {
            JointId = pivot, LowerCos = Math.Cos(30 * SineCosine.Degree), LowerSin = -Math.Sin(30 * SineCosine.Degree), UpperCos = Math.Cos(80 * SineCosine.Degree), UpperSin = Math.Sin(80 * SineCosine.Degree),
        });
        await project.Do(new AddMotorCommand { SheetId = await project.Sheet("component", CheckMotionTests.Motor(stall, speed, "deg/s", stall == "0.4" ? "0.2" : stall)), JointId = pivot }, "motorId");
        async Task<Guid> Part(string kind) => await project.Do(new AddComponentCommand
        {
            ComponentName = kind, SheetId = await project.Do(new AddDataSheetCommand { Sheet = WiringProject.Text(kind, "p plus, m minus") }, "sheetId"),
        }, "componentId");
        var (stop, battery) = (await Part("sensor"), await Part("battery"));
        foreach (var pin in new[] { "p", "m" })
            await project.Do(new ConnectPinsCommand { ComponentA = battery, PinA = pin, ComponentB = stop, PinB = pin }, "connectionId");
        await project.Do(new SetComponentSettingCommand { ComponentId = stop, Key = "touchAt", Value = touch }, "componentId");
        var motion = await project.Do(new AddMotionCommand
        {
            MotionName = "Swing", HeldBodyIds = foot.ToString(), WeightX = 0, WeightY = -1, WeightZ = 0, AllowedGap = 0.1, AllowedTurn = "1",
            Orders = orders.Replace("@", pivot.ToString()).Replace("#", stop.ToString()).Replace('\'', '"'),
        }, "motionId");
        return (project, pivot, motion, stop);
    }

    // The settings of a sensor are read when they are set. The empty reason is a value that is accepted.
    [Fact]
    public async Task A_Setting_That_Says_Nothing_Is_Refused()
    {
        var carriage = await CheckMotionTests.Build();
        var fixedJoint = await carriage.Project.Join(JointRecord.Fixed, carriage.Rail, "-x", await carriage.Project.Box((-20, 0, 0), (20, 20, 20)));
        var (slider, body, none) = ($"joint:{carriage.Slider}", $"body:{carriage.Body}", Guid.NewGuid());
        (string Key, string Value, string Reason)[] cases =
        [
            ("watchJoint", $"{slider} from 90 mm", ""), ("watchJoint", $"{slider} to -12.5 mm", ""), ("watchJoint", $"{slider} from 90 deg", "has the unit 'mm'"), ("watchJoint", $"{slider} at 90 mm", "is not of the form"),
            ("watchJoint", $"{slider} from 9.0.1 mm", "is not of the form"), ("watchJoint", $"joint:{none} from 90 mm", "no joint with the id"), ("watchJoint", $"joint:{fixedJoint} from 1 mm", "a pivot or a slider"),
            ("watchBody", body, ""), ("watchBody", slider, "is not of the form"), ("watchBody", $"body:{none}", "No live body"),
            ("activeWhen", "closed", ""), ("activeWhen", "open", ""), ("activeWhen", "Open", "'closed' or 'open'"),
            ("touchAt", "0", ""), ("touchAt", "0.2 to 0.3", ""), ("touchAt", "0.3 to 0.3", "is not a number of seconds"), ("touchAt", "-1", "is not a number of seconds"), ("touchAt", "1e3", "is not a number of seconds"), ("touchAt", "1 to 2 to 3", "is not a number of seconds"),
        ];
        var sheet = await carriage.Project.Do(new AddDataSheetCommand { Sheet = WiringProject.Text("sensor", "p plus, m minus") }, "sheetId");
        var part = await carriage.Project.Do(new AddComponentCommand { ComponentName = "Butée", SheetId = sheet }, "componentId");
        foreach (var one in cases)
        {
            var result = await carriage.Project.Session.Apply(new SetComponentSettingCommand { ComponentId = part, Key = one.Key, Value = one.Value });
            Assert.True(result.Status == CommandStatus.Applied ? one.Reason.Length == 0 : one.Reason.Length > 0 && result.Error!.Message.Contains(one.Reason, StringComparison.Ordinal), $"{one}: {result.Error?.Message}");
        }
    }
}
