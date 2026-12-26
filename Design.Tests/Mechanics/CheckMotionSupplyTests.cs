using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Tests.Wiring;
using Design.Values;
using Xunit.Abstractions;

namespace Design.Tests.Mechanics;

// ADR-0410 (row S6.5, TASK-0826): the line of the supply of a motor in CheckMotion, from the commands of an agent to the word.
public sealed class CheckMotionSupplyTests(ITestOutputHelper output)
{
    private static string Value(string key, string value, string unit, string? condition = null, string state = "sheet") => MotorRecordTests.Value(key, value, unit, condition, state, true);

    private static string Servo(string friction = "0.000000001") => MotorRecordTests.Text("component", string.Join(',',
    [
        Value("stallTorque", "0.5", "N.m", "7.4 V"), Value("stallAmps", "2", "A", "7.4 V"), Value("freeSpeed", "300", "deg/s", "7.4 V"), Value("freeAmps", "0.1", "A", "7.4 V"),
        Value("stallTorque", "0.4", "N.m", "6 V"), Value("stallAmps", "1.6", "A", "6 V"), Value("freeSpeed", "240", "deg/s", "6 V"), Value("freeAmps", "0.09", "A", "6 V"),
        Value("ratedTorque", "0.3", "N.m", "7.4 V"), Value("ratedTorque", "0.3", "N.m", "6 V"), Value("rotorInertia", "0.000001", "kg.m2"), Value("gearRatio", "1", "1"), Value("holdFriction", friction, "N.m"),
        Value("slideFriction", friction, "N.m"), Value("gearLimit", "100", "N.m"), Value("play", "0.001", "deg"), Value("voltsLow", "4", "V"), Value("voltsHigh", "8.4", "V"),
    ]), "\"reference\":\"ST-1\",\"pins\":[{\"id\":\"p\",\"role\":\"plus\",\"state\":\"sheet\",\"source\":\"test\"},{\"id\":\"m\",\"role\":\"minus\",\"state\":\"sheet\",\"source\":\"test\"}],");

    // A fuse that holds two times its rating for 2 s, and that is open after 3 s.
    private const string Times = "\"tables\":[{\"key\":\"rows\",\"columns\":[{\"key\":\"percent\",\"unit\":\"%\"},{\"key\":\"shortestSeconds\",\"unit\":\"s\"},{\"key\":\"longestSeconds\",\"unit\":\"s\"}],"
        + "\"rows\":[[\"200\",\"2\",\"3\"],[\"900\",\"0.05\",\"0.1\"]],\"state\":\"sheet\",\"source\":\"test\"}],";

    // An arm of 100 mm and 100 g that a servo lifts from level to vertical, with a source and two wires.
    private async Task<(CalculationAnswer Answer, ResultLine? Supply)> Check(string source = "supply", string values = "voltsLow 7.1 V, voltsHigh 7.2 V, ampsRated 5 A, ampsLimitMax 5 A, takesCurrentBack yes", string seconds = "1",
        string? length = "300", string ohm = "0.05", bool wired = true, string? sheet = null, Func<WiringProject, Guid, Guid, Guid, Task>? change = null, string? fuse = null, string first = "0", string wait = "", string core = "coreMm2 0.33 mm2, coreDiameter 0.8 mm, outerDiameter 1.6 mm")
    {
        var project = new MachineReaderTests.Project();
        var trunk = await project.Box((-10, -10, -10), (20, 20, 20));
        var pivot = await project.Join(JointRecord.Pivot, trunk, "+y", await project.Box((0, 10, -10), (100, 20, 20), "100"));
        var wiring = new WiringProject(project.Session);
        var servo = await wiring.Sheet(sheet ?? Servo());
        Guid? part = null;
        if (wired)
        {
            part = await wiring.Applied(new AddComponentCommand { ComponentName = "Servo", SheetId = servo }, "componentId");
            var power = await wiring.Part(source, "p plus, m minus", values);
            var wire = await wiring.Sheet(WiringProject.Text("wire", values: $"ohmPerMetre20 {ohm} ohm/m, {core}, insulationCelsius 200 C"));
            var (from, pin) = (power, "p");
            if (fuse is not null)
            {
                (from, pin) = (await wiring.Applied(new AddComponentCommand { ComponentName = "Fuse", SheetId = await wiring.Sheet(WiringProject.Text("fuse", "a none, b none", $"amps {fuse} A, voltsMax 32 V, breakingAmps 1000 A, ohmCold 0.01 ohm", more: Times)) }, "componentId"), "b");
                await wiring.Wire(power, "p", from, "a", wire, "10");
            }

            await wiring.Wire(from, pin, part.Value, "p", wire, length);
            await wiring.Wire(part.Value, "m", power, "m", wire, length);
            await (change?.Invoke(wiring, power, part.Value, wire) ?? Task.CompletedTask);
        }

        await project.Do(new AddMotorCommand { SheetId = servo, JointId = pivot, ComponentId = part }, "motorId");
        var motion = await project.Do(new AddMotionCommand
        {
            MotionName = "Lift", HeldBodyIds = trunk.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1, AllowedTurn = "1",
            Orders = $$"""[{"do":"start","axis":"joint:{{pivot}}","at":"{{first}}","unit":"deg"},{"do":"moveTo","axis":"joint:{{pivot}}","to":"-90","unit":"deg","in":"{{seconds}}"}{{wait}}]""",
        }, "motionId");
        var answer = (await project.Session.Query<CalculationAnswer>(new CheckMotionQuery { MotionId = motion, Volts = 7.4 })).Result!;
        foreach (var line in answer.Lines)
            output.WriteLine($"  line {line.Name}: {Verdicts.Token(line.Verdict)}, {line.Reason}; {string.Join(", ", line.Numbers.Select(number => $"{number.Name} {number.Value:g6} {number.Unit}"))}");
        return (answer, answer.Lines.SingleOrDefault(line => line.Name.StartsWith("supply", StringComparison.Ordinal)));
    }

    private static double Number(ResultLine line, string name) => Assert.Single(line.Numbers, number => number.Name.StartsWith(name, StringComparison.Ordinal)).Value;

    [Theory]
    [InlineData("good", null, "supply", "voltsLow 7.1 V, voltsHigh 7.2 V, ampsRated 5 A, ampsLimitMax 5 A, takesCurrentBack yes", "1", "300")]
    // The weak motor of the sheet is late, and the strong one is not.
    [InlineData("depends", MotorSupplyCheck.Depends, "supply", "voltsLow 6.5 V, voltsHigh 6.6 V, ampsRated 5 A, ampsLimitMax 5 A, takesCurrentBack yes", "0.55", "300")]
    [InlineData("refused", MotorSupplyCheck.IsLate, "supply", "voltsLow 6.5 V, voltsHigh 6.6 V, ampsRated 5 A, ampsLimitMax 5 A, takesCurrentBack yes", "0.4", "300")]
    // Below the lowest row of the sheet, the same motion proves nothing.
    [InlineData("depends", MotorSupplyCheck.OutsideRows, "supply", "voltsLow 5 V, voltsHigh 5.1 V, ampsRated 5 A, ampsLimitMax 5 A, takesCurrentBack yes", "0.4", "300")]
    [InlineData("depends", MotorSupplyCheck.AboveLimit, "supply", "voltsLow 7.1 V, voltsHigh 7.2 V, ampsRated 0.2 A, ampsLimitMax 0.2 A, takesCurrentBack yes", "1", "300")]
    [InlineData("not-verified", MotorSupplyCheck.NoLimit, "battery", "voltsFull 7.2 V, voltsEmpty 7.1 V, ohmLow 0.1 ohm, ohmHigh 0.1 ohm", "1", "300")]
    [InlineData("not-verified", MotorSupplyCheck.NotSure, "supply", "voltsLow 7.1 V, voltsHigh 7.2 V, ampsRated 5 A, ampsLimitMax 5 A, takesCurrentBack yes", "1", null)]
    public async Task Each_Word_Of_The_Supply(string word, string? reason, string source, string values, string seconds, string? length)
    {
        var (answer, supply) = await Check(source, values, seconds, length);
        Assert.Equal(word, Verdicts.Token(supply!.Verdict));
        Assert.StartsWith(reason ?? string.Empty, supply.Reason ?? string.Empty, StringComparison.Ordinal);
        Assert.Equal(word == "good", answer.Lines.All(line => line.Verdict == Verdict.Good));
        Assert.Contains(MotorSupplyCheck.NotInMotion, answer.NotCounted);
    }

    // ADR-0412 item 8: the driver of a stepper takes a current that nobody calculates, so the servo beside it is not good. The stepper has no motor in the project here.
    [Fact]
    public async Task A_Stepper_On_A_Driver_In_The_Circuit_Gives_No_Good()
    {
        var (answer, supply) = await Check(change: async (wiring, power, _, wire) =>
        {
            var driver = await wiring.Part("driver", "v plus voltsMin=4 voltsMax=12, m minus, a motorOut, b motorOut", "ohmPath 0.5 ohm, ampsLong 1 A, logicAmps 0 A");
            var stepper = await wiring.Part("stepper", "a none, b none", "ratedAmps 2 A");
            await wiring.Wire(power, "p", driver, "v", wire, "100");
            await wiring.Wire(driver, "m", power, "m", wire, "100");
            await wiring.Wire(driver, "a", stepper, "a", wire, "100");
            await wiring.Wire(stepper, "b", driver, "b", wire, "100");
        });
        Assert.Equal(Verdict.NotVerified, supply!.Verdict);
        Assert.DoesNotContain(answer.Lines, line => line.Verdict == Verdict.Good);
    }

    private static ResultLine Line(CalculationAnswer answer, string name) => answer.Lines.First(line => line.Name.StartsWith(name, StringComparison.Ordinal));

    // ADR-0411: the arm goes from its lowest place through level to its highest place, then it waits. Level needs 0.34 A, and the two ends need the free current only.
    [Theory]
    // A peak above the rating that the fuse holds, and the same peak six times longer.
    [InlineData("0.25", "90", "1.6", "8", "good", null)]
    [InlineData("0.25", "90", "10", "50", "depends", MotionCurrents.FuseCanOpen)]
    // More than two times the rating for more than 3 s.
    [InlineData("0.01", "90", "10", "50", "refused", MotionCurrents.FuseOpens)]
    // The arm can stay level before the motion, and 0.34 A are more than 75 % of the rating.
    [InlineData("0.36", "0", "1", "1", "depends", MotionCurrents.FuseInHold)]
    // The review of S6.10: the hold alone is good, and the motion alone too. The motion after a long hold is not.
    [InlineData("0.295", "60", "1.4", "8", "depends", MotionCurrents.FuseInHold)]
    public async Task Each_Word_Of_The_Fuse(string rating, string from, string seconds, string wait, string word, string? reason)
    {
        var (answer, supply) = await Check(fuse: rating, first: from, seconds: seconds, wait: $$""",{"do":"wait","for":"{{wait}}"}""");
        var fuse = Line(answer, "fuse");
        Assert.Equal((word, reason), (Verdicts.Token(fuse.Verdict), fuse.Reason));
        // The fuse is in series with the motor, and a current can be 1 % higher between two instants.
        Assert.Equal(1.01 * Number(supply!, "highest current"), Number(fuse, "highest current"), 1e-9);
        // A fuse that opens stops the motor.
        Assert.Equal((word == "good", word == "good"), (supply!.Verdict == Verdict.Good, Line(answer, "motor").Verdict == Verdict.Good));
    }

    // A thin wire. Its heat does not change the word of the motor.
    [Theory]
    [InlineData("5", "good", null)]
    [InlineData("11", "depends", MotionCurrents.WireInHold)]
    [InlineData("20", "depends", MotionCurrents.WireIsHot)]
    public async Task Each_Word_Of_The_Heat_Of_A_Wire(string ohm, string word, string? reason)
    {
        var (answer, supply) = await Check(ohm: ohm, length: "30");
        Assert.Equal(Verdict.Good, supply!.Verdict);
        Assert.All(answer.Lines.Where(line => line.Name.StartsWith("heat", StringComparison.Ordinal)), line => Assert.Equal((word, reason), (Verdicts.Token(line.Verdict), line.Reason)));
        Assert.Equal(word != "depends", Number(Line(answer, "heat"), "highest temperature of the wire") < 40);
    }

    // A battery of 1 Ah: an old one gives 0.72 Ah for the highest mean current. A new one gives 1 Ah for the current that stays in a pause: the 0.2 A of a card, or nothing. So only the card is a proof.
    [Theory]
    [InlineData("100", false, "depends", MotionCurrents.OldBattery)]
    [InlineData("1000", false, "depends", MotionCurrents.BatteryCanBeEmpty)]
    [InlineData("1000", true, "refused", MotionCurrents.BatteryIsEmpty)]
    public async Task The_Time_Of_The_Battery_Uses_The_Mean_Current_Of_The_Motion(string minutes, bool hasCard, string word, string reason)
    {
        var (answer, supply) = await Check("battery", "voltsFull 7.4 V, voltsEmpty 7.1 V, ohmLow 0.01 ohm, ohmHigh 0.01 ohm, ampsLong 5 A, capacityAh 1 Ah",
            change: async (wiring, power, _, wire) =>
            {
                await wiring.Applied(new SetElectricConditionsCommand { AmbientCelsius = "25", WantedMinutes = minutes });
                if (!hasCard)
                    return;
                var card = await wiring.Part("card", "p plus voltsMin=4 voltsMax=12, m minus", "amps 0.2 A");
                await wiring.Wire(power, "p", card, "p", wire, "300");
                await wiring.Wire(card, "m", power, "m", wire, "300");
            });
        var time = Line(answer, "time of the battery");
        Assert.Equal((Verdict.Good, word, reason), (supply!.Verdict, Verdicts.Token(time.Verdict), time.Reason));
        Assert.Equal(60 * 0.72 / (1.01 * (Number(supply, "mean current from the source, at most") + (hasCard ? 0.2 : 0))), Number(time, "time of the battery, at least"), 1e-6);
        if (hasCard)
            Assert.Equal(60 * 1.01 / 0.2, Number(time, "time of the battery, at most"), 1e-6);
        // The time of the battery changes no other line.
        Assert.All(answer.Lines.Where(line => line != time), line => Assert.Equal(Verdict.Good, line.Verdict));
    }

    // The voltage by hand: 7.1 V less the current of the weak motor through its two wires. The battery gives the voltage where the motion starts to work.
    [Fact]
    public async Task The_Numbers_Of_The_Line()
    {
        var (_, supply) = await Check(ohm: "0.5");
        var (volts, amps) = (Number(supply!, "lowest voltage"), Number(supply!, "highest current"));
        Assert.InRange(volts, 7.1 - amps * 2 * 0.3 * 0.5 * 1.55, 7.1);
        Assert.True(volts > Number(supply!, "voltage that the motion needs"));
        Assert.True(Number(supply!, "mean current from the source, at least") < Number(supply!, "mean current from the source, at most"));

        var (_, battery) = await Check("battery", "voltsFull 7.4 V, voltsEmpty 6.1 V, ohmLow 0.01 ohm, ohmHigh 0.01 ohm, ampsLong 5 A", "0.6");
        Assert.Equal("depends", Verdicts.Token(battery!.Verdict));
        var limit = Number(battery, "lowest open voltage of the battery").ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
        var (_, above) = await Check("battery", $"voltsFull 7.4 V, voltsEmpty {limit} V, ohmLow 0.01 ohm, ohmHigh 0.01 ohm, ampsLong 5 A", "0.6");
        Assert.InRange(Number(above!, "lowest voltage") - Number(above!, "voltage that the motion needs"), -0.002, 0.004);
    }

    // The friction can be 0 or the one of the sheet. The highest effort decides if the motor has enough.
    [Fact]
    public async Task The_Highest_Effort_Of_The_Motor_Counts()
    {
        var (_, supply) = await Check(sheet: Servo(friction: "0.2"));
        Assert.Equal((Verdict.Depends, MotorSupplyCheck.Depends), (supply!.Verdict, supply.Reason));
    }

    // A second way with a fuse makes a loop, and the two motors of the sheet then prove nothing. A sheet with no lowest voltage gives no "good".
    [Fact]
    public async Task A_Loop_And_An_Absent_Lowest_Voltage_Are_Not_Good()
    {
        var (_, loop) = await Check(change: async (wiring, power, servo, wire) =>
        {
            var fuse = await wiring.Part("fuse", "a none, b none", "amps 5 A, voltsMax 32 V, breakingAmps 1000 A, ohmCold 0.01 ohm");
            await wiring.Wire(power, "p", fuse, "a", wire, "300");
            await wiring.Wire(fuse, "b", servo, "p", wire, "300");
        });
        Assert.Equal((Verdict.Depends, MotorSupplyCheck.NoOrder), (loop!.Verdict, loop.Reason));

        var (_, absent) = await Check(sheet: Servo().Replace("\"key\":\"voltsLow\"", "\"key\":\"idleAmps\"").Replace("\"unit\":\"V\",\"state\":\"sheet\",\"source\":\"Written for the test.\"},{\"key\":\"voltsHigh\"", "\"unit\":\"A\",\"state\":\"sheet\",\"source\":\"Written for the test.\"},{\"key\":\"voltsHigh\""));
        Assert.Equal((Verdict.NotVerified, MotorSupplyCheck.NotSure + "voltsLow"), (absent!.Verdict, absent.Reason));
    }

    [Fact]
    public async Task With_No_Wire_The_Voltage_Of_The_Sheet_Counts_And_The_Answer_Says_So()
    {
        var (answer, supply) = await Check(wired: false);
        Assert.Null(supply);
        Assert.Contains(MotorSupplyCheck.NoWire, answer.NotCounted);
        Assert.Equal(Verdict.Good, answer.Verdict);
    }

    // One light plate goes down with its weight, and one turns level to its minus side. No push of the air is the worst one for both motors, and their source gives the sum.
    [Fact]
    public async Task The_Air_On_Two_Motors_Of_One_Source_Counts_Together()
    {
        var project = new MachineReaderTests.Project();
        var wiring = new WiringProject(project.Session);
        var trunk = await project.Box((-10, -10, -10), (20, 20, 20));
        Guid[] pivots = [await project.Join(JointRecord.Pivot, trunk, "+y", await project.Box((0, 10, -100), (200, 2, 200), "100")),
            await project.Join(JointRecord.Pivot, trunk, "+z", await project.Box((-200, -100, 300), (200, 200, 2), "100"))];
        var servo = await wiring.Sheet(Servo());
        var wire = await wiring.Sheet(WiringProject.Text("wire", values: "ohmPerMetre20 0.05 ohm/m, coreMm2 0.33 mm2, coreDiameter 0.8 mm, outerDiameter 1.6 mm, insulationCelsius 200 C"));
        var power = await wiring.Part("supply", "p plus, m minus", "voltsLow 7.1 V, voltsHigh 7.2 V, ampsRated 1.05 A, ampsLimitMax 1.05 A, takesCurrentBack yes");
        foreach (var pivot in pivots)
        {
            var part = await wiring.Applied(new AddComponentCommand { ComponentName = "Servo", SheetId = servo }, "componentId");
            await wiring.Wire(power, "p", part, "p", wire, "300");
            await wiring.Wire(part, "m", power, "m", wire, "300");
            await project.Do(new AddMotorCommand { SheetId = servo, JointId = pivot, ComponentId = part }, "motorId");
        }

        var motion = await project.Do(new AddMotionCommand
        {
            MotionName = "Two", HeldBodyIds = trunk.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1, AllowedTurn = "1",
            Orders = $$"""[{"do":"start","axis":"joint:{{pivots[0]}}","at":"-10","unit":"deg"},{"do":"start","axis":"joint:{{pivots[1]}}","at":"0","unit":"deg"},{"do":"together","lines":[[{"do":"moveTo","axis":"joint:{{pivots[0]}}","to":"0","unit":"deg","in":"0.3"}],[{"do":"moveTo","axis":"joint:{{pivots[1]}}","to":"-10","unit":"deg","in":"0.3"}]]}]""",
        }, "motionId");
        var answer = (await project.Session.Query<CalculationAnswer>(new CheckMotionQuery { MotionId = motion, Volts = 7.4 })).Result!;
        Assert.Equal(Verdict.Depends, answer.Lines[0].Verdict);
        Assert.Contains(answer.Lines, line => line.Reason == MotionCheck.AirDecides);
    }

    // A second motor that has no motion can be blocked, so nobody knows the voltage of the first one.
    [Fact]
    public async Task Another_Motor_Of_The_Circuit_With_No_Motion_Is_Named()
    {
        var (_, supply) = await Check(change: async (wiring, power, _, wire) =>
        {
            var other = await wiring.Applied(new AddComponentCommand { ComponentName = "Other", SheetId = await wiring.Sheet(Servo().Replace("ST-1", "ST-2")) }, "componentId");
            await wiring.Wire(power, "p", other, "p", wire, "300");
            await wiring.Wire(other, "m", power, "m", wire, "300");
        });
        Assert.Equal((Verdict.NotVerified, MotorSupplyCheck.OtherMotor), (supply!.Verdict, supply.Reason));
    }
}
