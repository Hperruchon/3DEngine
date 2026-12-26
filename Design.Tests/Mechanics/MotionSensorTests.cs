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
