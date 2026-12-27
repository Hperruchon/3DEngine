using System.Diagnostics;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Electric;
using Design.Values;

namespace Design.Tests.Wiring;

// ADR-0813 (row S5.6, TASK-1635): the electric check through the commands. The cases are files of row S5.0.
public sealed class CheckElectricTests
{
    private const string Awg20 = "ohmPerMetre20 0.032415 ohm/m, coreMm2 0.5189 mm2, coreDiameter 0.96 mm, outerDiameter 1.8 mm, insulationCelsius 200 C";
    private const string Awg22 = "ohmPerMetre20 0.05315 ohm/m, coreMm2 0.324 mm2, coreDiameter 0.76 mm, outerDiameter 1.7 mm, insulationCelsius 200 C";
    private const string Battery = "voltsFull 6 V, voltsEmpty 6 V, ohmLow 0.05 ohm, ohmHigh 0.1 ohm, ampsLong 20 A, capacityAh 2 Ah";
    private const string BatteryPins = "p plus, m minus";

    private static Verdict Word(ElectricLine line) => Verdicts.Of(line.Verdict);

    [Fact]
    public async Task Case_8_a_motor_with_a_plus_and_no_return_is_refused()
    {
        WiringProject project = new();
        var battery = await project.Part("battery", BatteryPins, "voltsFull 7.4 V, voltsEmpty 7.4 V, ohmLow 0.1 ohm, ohmHigh 0.1 ohm");
        var motor = await project.Part("motor", "p plus, m minus", "voltsLow 3 V, voltsHigh 9 V, stallAmps 2 A @6 V");
        await project.Join(battery, "p", motor, "p");
        ElectricCase.Check("ELE-08", new() { ["word of the circuit"] = Verdicts.Of((await project.Check()).Verdict) });
        Assert.Equal("refused", (await project.Line("no-return", motor, "m")).Verdict);
        Assert.Equal("not-verified", (await project.Line("not-calculated")).Verdict);
    }

    [Fact]
    public async Task Case_17_two_batteries_on_one_plus_are_refused_with_their_current()
    {
        async Task<ElectricLine> Joined(string second)
        {
            WiringProject project = new();
            Task<Guid> Source(string volts) => project.Part("battery", BatteryPins, $"voltsFull {volts} V, voltsEmpty {volts} V, ohmLow 0.1 ohm, ohmHigh 0.1 ohm");
            var (one, two) = (await Source("5.1"), await Source(second));
            await project.Join(one, "p", two, "p");
            await project.Join(one, "m", two, "m");
            return await project.Line("two-sources");
        }

        var (first, other) = (await Joined("5.0"), await Joined("4.0"));
        ElectricCase.Check("ELE-17", new()
        {
            ["current from source 1 into source 2, first variant"] = first.Value!.Value, ["word, first variant"] = Word(first),
            ["current from source 1 into source 2, second variant"] = other.Value!.Value, ["word, second variant"] = Word(other),
        });
    }

    // The same cable is right between two parts with one order, and wrong when its two plugs have the order turned.
    [Fact]
    public async Task Case_18_a_crossed_cable_is_reversed_or_has_no_return()
    {
        async Task<ElectricReport> Joined(string roles, string map)
        {
            WiringProject project = new();
            string Pins(string signal) => string.Join(", ", roles.Split(' ').Select((role, i) => $"{role[0]} {(role == "signal" ? signal : role)} number={i + 1}{(role == "plus" ? " voltsMin=4 voltsMax=7" : "")}"));
            var battery = await project.Part("battery", Pins("none"), Battery, "c p s m");
            var servo = await project.Part("sensor", Pins("digitalIn"), "amps 0 A", "c p s m");
            var cable = await project.Sheet(WiringProject.Text("cable", values: Awg22));
            await project.Applied(new ConnectPlugsCommand { ComponentA = battery, ConnectorA = "c", ComponentB = servo, ConnectorB = "c", CableSheetId = cable, PinMap = map, LengthMillimetres = "100" }, "cableId");
            return await project.Check();
        }

        static ElectricLine Line(ElectricReport report, string code) => report.Lines.Single(line => line.Kind == code);
        var good = await Joined("plus signal minus", "1-1, 2-2, 3-3");
        var crossed = await Joined("plus signal minus", "1-3, 2-2, 3-1");
        var other = await Joined("minus plus signal", "1-3, 2-2, 3-1");
        ElectricCase.Check("ELE-18", new()
        {
            ["variant A, good cable: voltage from plus to minus of the component"] = Line(good, "voltage").Value!.Value,
            ["variant A, crossed cable: voltage from plus to minus of the component"] = Line(crossed, "reversed").Value!.Value,
            ["variant A, crossed cable: word"] = Verdicts.Of(crossed.Verdict),
            ["variant B, crossed cable: word"] = Verdicts.Of(other.Verdict),
        }, "picture, wire side: order of the pins");
        Assert.Contains(other.Lines, line => line.Kind == "no-return");
        // Nobody looked at the cable, so also the good one is not verified.
        Assert.All(good.Lines.Where(line => line.Kind == "pin-order"), line => Assert.Equal("not-verified", line.Verdict));
        Assert.Equal(3, good.Lines.Count(line => line.Kind == "pin-order"));
    }

    [Fact]
    public async Task Case_45_a_battery_with_no_resistance_has_the_limit_of_it()
    {
        async Task<ElectricLine> Alone(string needed)
        {
            WiringProject project = new();
            var battery = await project.Part("battery", BatteryPins, "voltsFull 3.7 V, voltsEmpty 3.7 V", "c p m contactOhmMax=0");
            var load = await project.Part("card", $"p plus voltsMin={needed} voltsMax=6, m minus", "amps 2 A", "c p m contactOhmMax=0");
            await project.Plug(battery, "p", load, "p");
            await project.Plug(battery, "m", load, "m");
            return await project.Line("voltage");
        }

        // The four servos hold a leg at the instant that decides: each one takes its current and needs its voltage.
        async Task<ElectricLine> Servos(bool chain)
        {
            WiringProject project = new();
            await project.Applied(new SetElectricConditionsCommand { AmbientCelsius = "20" });
            // The case has its wires at 20 °C. The same resistance on ten times the length keeps them there.
            var (thick, thin) = (await project.Sheet(WiringProject.Text("wire", values: Awg20.Replace("0.032415", "0.0032415", StringComparison.Ordinal))), await project.Sheet(WiringProject.Text("wire", values: Awg22.Replace("0.05315", "0.005315", StringComparison.Ordinal))));
            var battery = await project.Part("battery", BatteryPins, "voltsFull 6 V, voltsEmpty 6 V", "a p contactOhmMax=0.040, b m contactOhmMax=0.010");
            var card = await project.Part("card", "p plus voltsMin=3 voltsMax=7, m minus", "watts 0.625 W");
            var servos = new List<Guid>();
            for (var i = 0; i < 4; i++)
                servos.Add(await project.Part("sensor", "p plus voltsMin=4.55372531793 voltsMax=7, q plus, m minus, n minus", "amps 0.523220715517 A", "a p contactOhmMax=0.020, b m contactOhmMax=0.020", "p-q ohm=0, m-n ohm=0"));
            await project.Wire(battery, "p", card, "p", thick, "1500");
            await project.Wire(battery, "m", card, "m", thick, "1500");
            foreach (var (servo, i) in servos.Select((servo, i) => (servo, i)))
            {
                var isFirst = i == 0 || !chain;
                await project.Wire(isFirst ? card : servos[i - 1], isFirst ? "p" : "q", servo, "p", thin, isFirst ? "3000" : "2000");
                await project.Wire(isFirst ? card : servos[i - 1], isFirst ? "m" : "n", servo, "m", thin, isFirst ? "3000" : "2000");
            }

            return (await project.Check()).Lines.Where(line => line.Kind == "voltage").MinBy(line => line.Limit ?? double.MaxValue)!;
        }

        var (low, high, own, chained) = (await Alone("3.5"), await Alone("3.8"), await Servos(chain: false), await Servos(chain: true));
        ElectricCase.Check("ELE-45", new()
        {
            ["part 1, it needs 3.5 V: limit of the resistance"] = low.Limit!.Value, ["part 1, it needs 3.5 V: word"] = Word(low), ["part 1, it needs 3.8 V: word"] = Word(high),
            ["part 2, own wires: limit of the resistance of the battery"] = own.Limit!.Value, ["part 2, own wires: word"] = Word(own),
            ["part 2, chain: limit of the resistance of the battery"] = chained.Limit!.Value, ["part 2, chain: word"] = Word(chained),
        }, "part 2: torque of each servo at 1/3 s", "part 2: current of each servo at 1/3 s", "part 2: voltage that each servo needs at 1/3 s");
        Assert.Equal("ohmHigh", low.LimitOf!.Key);
    }

    // A circuit where each number is known, each pin has its wire and somebody looked at each plug. Each other test takes one thing away.
    private static async Task<(WiringProject Project, Guid Battery, Guid Load, Guid Plus)> Known(string pins = "p plus voltsMin=4 voltsMax=7, m minus", string values = "amps 0.5 A", string wire = Awg22)
    {
        WiringProject project = new();
        var battery = await project.Part("supply", BatteryPins, "voltsLow 5.9 V, voltsHigh 6 V, ampsRated 1 A, ampsLimitMax 1.2 A", "c p m contactOhmMax=0.02 contactAmpMax=3");
        var load = await project.Part("card", pins, values, "c p m contactOhmMax=0.02 contactAmpMax=3");
        var sheet = await project.Sheet(WiringProject.Text("wire", values: wire));
        var plus = await project.Wire(battery, "p", load, "p", sheet, "200");
        await project.Wire(battery, "m", load, "m", sheet, "200");
        foreach (var part in new[] { battery, load })
            await project.Applied(new ConfirmPinOrderCommand { OwnerId = part, ConnectorId = "c", Method = "meter", Date = "2026-12-26" }, "pinOrderId");
        return (project, battery, load, plus);
    }

    [Fact]
    public async Task A_known_circuit_is_good_and_a_body_or_a_name_changes_nothing()
    {
        var (project, _, load, plus) = await Known();
        var before = await project.Check();
        Assert.True(before.Verdict == "good", await project.Words());
        Assert.True(before.AmbientIsDefault);
        var body = await project.Applied(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }, "bodyId");
        foreach (var step in new Command[]
        {
            new SetComponentBodyCommand { ComponentId = load, BodyId = body }, new RemoveBodyCommand { BodyId = body }, new RenameComponentCommand { ComponentId = load, ComponentName = "Other" },
        })
        {
            await project.Applied(step);
            var after = await project.Check();
            Assert.Equal((before.Key, await Json(before)), (after.Key, await Json(after)));
        }

        // A number that changes gives another key, also when no word changes.
        await project.Applied(new SetConnectionCommand { ConnectionId = plus, Carrier = "wire", WireSheetId = (await project.Nets()).Connections[0].WireSheetId, LengthMillimetres = "210" });
        Assert.NotEqual(before.Key, (await project.Check()).Key);

        static Task<string> Json(ElectricReport report) => Task.FromResult(System.Text.Json.JsonSerializer.Serialize(report));
    }

    // Each row takes one number away. No word of the project stays good, and a line names the number.
    [Theory]
    [InlineData("p plus voltsMax=7, m minus", "amps 0.5 A", Awg22, "voltage", "voltsMin")]
    [InlineData("p plus voltsMin=4, m minus", "amps 0.5 A", Awg22, "voltage", "voltsMax")]
    [InlineData("p plus voltsMin=4 voltsMax=7, m minus", "amps 0.5 A", "ohmPerMetre20 0.05315 ohm/m, coreMm2 0.324 mm2, coreDiameter 0.76 mm, outerDiameter 1.7 mm", "wire-heat", "wireHeat")]
    [InlineData("p plus voltsMin=4 voltsMax=7, m minus", "amps 0.5 A !unconfirmed", Awg22, "current", "amps")]
    [InlineData("p plus voltsMin=4 voltsMax=7, m minus, d digitalOut", "amps 0.5 A", Awg22, "pin-free", null)]
    public async Task A_number_that_is_not_there_is_never_good(string pins, string values, string wire, string code, string? missing)
    {
        var (project, _, _, _) = await Known(pins, values, wire);
        var report = await project.Check();
        Assert.True(report.Verdict is "not-verified" or "depends", await project.Words());
        Assert.Contains(report.Lines, line => line.Kind == code && line.Verdict != "good" && (missing is null || line.Inputs.Any(input => input.Key == missing)));
    }

    // The two numbers of a battery that are in the wrong order: the check does not guess which one is wrong.
    [Fact]
    public async Task A_pair_in_the_wrong_order_is_not_verified_with_its_names()
    {
        WiringProject project = new();
        var battery = await project.Part("battery", BatteryPins, "voltsFull 5 V, voltsEmpty 6 V, ohmLow 0.05 ohm, ohmHigh 0.1 ohm, ampsLong 20 A");
        var card = await project.Part("card", "p plus voltsMin=4 voltsMax=7, m minus", "amps 0.5 A");
        await project.Join(battery, "p", card, "p");
        await project.Join(battery, "m", card, "m");
        var line = await project.Line("values-disagree", battery);
        Assert.Equal("not-verified", line.Verdict);
        Assert.Equal(["voltsEmpty", "voltsFull"], line.Inputs.Select(input => input.Key));
        Assert.DoesNotContain((await project.Check()).Lines, one => one.Kind is "voltage" or "source-voltage" or "current" && one.Verdict == "good");
    }

    [Fact]
    public async Task Each_absence_has_a_word()
    {
        WiringProject empty = new();
        Assert.Equal("not-verified", (await empty.Check()).Verdict);

        // A part with no wire, a wire with no sheet, and a sheet that loses a pin with a wire.
        var (project, _, load, plus) = await Known();
        var alone = await project.Part("card", "p plus, m minus");
        Assert.Equal("not-verified", (await project.Line("not-connected", alone)).Verdict);
        await project.Applied(new SetConnectionCommand { ConnectionId = plus, Carrier = "wire" });
        Assert.Equal("not-verified", (await project.Line("sheet-missing", plus)).Verdict);
        Assert.Equal("not-verified", (await project.Line("wire-heat", plus)).Verdict);
        await project.Applied(new SetComponentSheetCommand { ComponentId = load, SheetId = await project.Sheet(WiringProject.Text("card", "x plus voltsMin=4 voltsMax=7, m minus", "amps 0.5 A")) });
        Assert.Equal(("not-verified", "p"), ((await project.Line("pin-missing", plus)).Verdict, (await project.Line("pin-missing", plus)).Pin));
        Assert.Equal("not-verified", (await project.Line("pin-not-connected", load, "x")).Verdict);
        Assert.Contains((await project.Nets()).Connections, connection => connection.Id == plus);
    }

    // A supposed number gives "depends", a part of an unknown kind gives "not verified", and a voltage above 30 V is refused.
    [Fact]
    public async Task A_supposed_number_an_unknown_part_and_a_high_voltage()
    {
        var (project, _, load, _) = await Known(values: "amps 0.5 A !supposed");
        Assert.Equal(("depends", "amps"), ((await project.Line("voltage")).Verdict, (await project.Line("voltage")).Inputs[0].Key));
        var stepper = await project.Part("stepper", "p plus, m minus");
        await project.Join(load, "p", stepper, "p");
        Assert.All((await project.Check()).Lines.Where(line => line.Kind is "voltage" or "current" or "short-circuit"), line => Assert.Equal("not-verified", line.Verdict));

        WiringProject high = new();
        var supply = await high.Part("supply", BatteryPins, "voltsLow 30 V, voltsHigh 30.1 V");
        await high.Join(supply, "p", await high.Part("card", "p plus, m minus"), "p");
        Assert.Equal("refused", (await high.Line("source-voltage")).Verdict);
    }

    // A supply keeps its voltage up to its current. Without this current, its voltage is not known when a load takes some.
    [Fact]
    public async Task A_supply_with_no_current_has_no_known_voltage()
    {
        WiringProject project = new();
        var supply = await project.Part("supply", BatteryPins, "voltsLow 5.9 V, voltsHigh 6 V, ampsLimitMax 1.2 A");
        var card = await project.Part("card", "p plus voltsMin=4 voltsMax=7, m minus", "amps 0.5 A");
        await project.Join(supply, "p", card, "p");
        await project.Join(supply, "m", card, "m");
        var line = await project.Line("voltage", card);
        Assert.Equal(("not-verified", "ampsRated"), (line.Verdict, line.Inputs[0].Key));
    }

    // One wire that joins the two pins of a battery through a closed switch.
    [Fact]
    public async Task A_short_circuit_through_a_switch_is_refused()
    {
        WiringProject project = new();
        var battery = await project.Part("battery", BatteryPins, Battery);
        var button = await project.Part("switch", "a none, b none", "ohmMax 0.05 ohm, ampMax 3 A, ampMin 0.01 A, voltsMax 30 V");
        await project.Join(battery, "p", button, "a");
        await project.Join(button, "b", battery, "m");
        Assert.Equal("refused", (await project.Line("short-circuit")).Verdict);
    }

    // The fault of the row: a battery with no fuse before its load, a fuse too small, a motor with no word on its motion, and a time that the battery does not hold.
    [Fact]
    public async Task The_protection_the_fuse_the_motion_and_the_time_have_a_word()
    {
        async Task<WiringProject> Fed(string load, string pins, string fuse)
        {
            WiringProject project = new();
            await project.Applied(new SetElectricConditionsCommand { AmbientCelsius = "25", WantedMinutes = "600" });
            var (battery, part) = (await project.Part("battery", BatteryPins, Battery), await project.Part(load.Split(' ')[0], pins, load[(load.IndexOf(' ') + 1)..]));
            var before = battery;
            if (fuse.Length > 0)
            {
                before = await project.Part("fuse", "a none, p none", fuse);
                await project.Join(battery, "p", before, "a");
            }

            await project.Join(before, "p", part, "p");
            await project.Join(battery, "m", part, "m");
            return project;
        }

        const string Pins = "p plus voltsMin=4 voltsMax=7, m minus";
        var bare = await Fed("card amps 1 A", Pins, "");
        Assert.Equal(("refused", "no-fuse"), ((await bare.Line("protection")).Verdict, (await bare.Line("protection")).Situation));
        Assert.True((await bare.Line("battery-time")).Verdict == "refused", await bare.Words());
        var small = await Fed("card amps 1 A", Pins, "amps 0.5 A, voltsMax 32 V, breakingAmps 1000 A, ohmCold 0.05 ohm");
        Assert.Equal(("refused", "not-verified", "good"), ((await small.Line("fuse-current")).Verdict, (await small.Line("protection")).Verdict, (await small.Line("part-voltage")).Verdict));
        var motor = await Fed("motor voltsLow 3 V, voltsHigh 9 V, stallAmps 2 A @6 V", "p plus, m minus", "amps 1 A, voltsMax 32 V, breakingAmps 1000 A, ohmCold 0.05 ohm");
        Assert.Equal(("depends", "not-verified", "not-verified"), ((await motor.Line("fuse-current")).Verdict, (await motor.Line("motion")).Verdict, (await motor.Line("battery-time")).Verdict));
    }

    // A card and a motor behind one fuse of 1 A. The card alone opens it above 1.1 A, also with the motors stopped.
    [Theory]
    [InlineData("amps 1.2 A", "", "refused", "motors-still")]
    [InlineData("amps 1.05 A", "", "depends", null)]
    [InlineData("amps 1.2 A", "regulator", "depends", null)]
    [InlineData("amps 1.2 A", "missing", "depends", null)]
    public async Task The_current_with_stopped_motors_can_open_the_fuse(string card, string other, string word, string? situation)
    {
        WiringProject project = new();
        var (battery, fuse) = (await project.Part("battery", BatteryPins, Battery), await project.Part("fuse", "a none, p none", "amps 1 A, voltsMax 32 V, breakingAmps 1000 A" + (other == "missing" ? "" : ", ohmCold 0.05 ohm")));
        await project.Join(battery, "p", fuse, "a");
        if (other == "regulator")
        {
            var second = await project.Part("regulator", "i plus voltsMin=5.5 voltsMax=12, o plusOut, m minus", "type linear, voltsOutLow 4.9 V, voltsOutHigh 5.1 V, ampsOutMax 1 A, dropVolts 0.4 V, ownAmps 0.01 A");
            await project.Join(fuse, "p", second, "i");
            await project.Join(battery, "m", second, "m");
            await Both(project, second, "o", await project.Part("sensor", "p plus voltsMin=4 voltsMax=6, m minus", "amps 0.1 A"), "p");
        }

        foreach (var (kind, numbers) in new[] { ("card", card), ("motor", "voltsLow 3 V, voltsHigh 9 V, stallAmps 2 A @6 V") })
        {
            var part = await project.Part(kind, kind == "card" ? "p plus voltsMin=4 voltsMax=7, m minus" : "p plus, m minus", numbers);
            await project.Join(fuse, "p", part, "p");
            await project.Join(battery, "m", part, "m");
        }

        var line = await project.Line("fuse-current");
        Assert.True((word, situation) == (line.Verdict, line.Situation), await project.Words());
        Assert.True(situation is null || Math.Abs(line.Value!.Value - 1.2) < 1e-9 && line.High == 1, await project.Words());
    }

    // A linear regulator takes at its input what it gives, and a motor on a driver has the current of the two bridges.
    [Fact]
    public async Task A_regulator_and_a_driver_carry_their_current()
    {
        WiringProject project = new();
        var battery = await project.Part("battery", BatteryPins, Battery);
        var regulator = await project.Part("regulator", "i plus voltsMin=5.5 voltsMax=12, o plusOut, m minus", "type linear, voltsOutLow 4.9 V, voltsOutHigh 5.1 V, ampsOutMax 1 A, dropVolts 0.4 V, ownAmps 0.01 A");
        var card = await project.Part("card", "p plus voltsMin=4.5 voltsMax=5.5, m minus", "amps 0.8 A");
        await project.Join(battery, "p", regulator, "i");
        await project.Join(battery, "m", regulator, "m");
        await project.Join(regulator, "o", card, "p");
        await project.Join(regulator, "m", card, "m");
        Assert.Equal(0.81, (await project.Line("current", battery)).Value!.Value, 6);
        Assert.Equal(("good", 0.8), ((await project.Line("current", regulator)).Verdict, Math.Round((await project.Line("current", regulator)).Value!.Value, 9)));
        // 6 V less 0.81 A in 0.1 ohm: above 5.1 V and the 0.4 V that the regulator loses.
        Assert.Equal(("good", "good"), ((await project.Line("voltage", regulator)).Verdict, (await project.Line("voltage", card)).Verdict));

        var driver = await project.Part("driver", "v plus voltsMin=4 voltsMax=12, m minus, a motorOut, b motorOut, s digitalIn", "ohmPath 0.5 ohm, ampsLong 1 A, logicAmps 0 A", "", "v-a ohm=0.25, v-b ohm=0.25");
        var motor = await project.Part("motor", "1 none, 2 none", "voltsLow 3 V, voltsHigh 9 V, stallAmps 3 A @6 V");
        await project.Join(battery, "p", driver, "v");
        await project.Join(battery, "m", driver, "m");
        await project.Join(driver, "a", motor, "1");
        await project.Join(driver, "b", motor, "2");
        var line = await project.Line("current", driver);
        // The cold motor has 1.8 ohm, and the current is the one of 6 V with no loss before it.
        Assert.True(line.Verdict != "good" && line.Value > 1, await project.Words());
        Assert.Equal("not-verified", (await project.Line("motion", motor)).Verdict);
    }

    // Two cards on one battery. The current of the second one lifts its minus above the first one.
    [Theory]
    [InlineData("0.1", "good")]
    [InlineData("0.25", "refused")]
    public async Task A_signal_has_the_rise_of_the_minus(string ohm, string word)
    {
        WiringProject project = new();
        var supply = await project.Part("supply", "p plus, m minus", "voltsLow 6 V, voltsHigh 6 V, ampsRated 3 A, ampsLimitMax 3 A");
        var card = await project.Part("card", "p plus voltsMin=4 voltsMax=7, m minus, o digitalOut voltsMax=3.3 lowOutMax=0.4 highOutMin=2.9", "amps 0.1 A");
        var load = await project.Part("sensor", "p plus voltsMin=4 voltsMax=7, m minus, i digitalIn voltsMin=-1 voltsMax=5 lowInMax=0.8 highInMin=2", "amps 2 A", $"c m contactOhmMax={ohm} contactAmpMax=5");
        await project.Join(supply, "p", card, "p");
        await project.Join(supply, "m", card, "m");
        await project.Join(supply, "p", load, "p");
        await project.Join(supply, "m", load, "m");
        await project.Join(card, "o", load, "i");
        var lines = (await project.Check()).Lines.Where(line => line.Kind == "signal-level").ToList();
        Assert.Equal((word, "good"), (lines.Single(line => line.Situation == "low").Verdict, lines.Single(line => line.Situation == "high").Verdict));
        Assert.Equal(("good", "good"), ((await project.Line("no-common-minus")).Verdict, (await project.Line("signal-voltage")).Verdict));
    }

    // Each row joins two signal pins of two cards. The first part of the text is the pin of card one, then the one of card two.
    [Theory]
    [InlineData("digitalOut", "digitalOut", "two-outputs", "refused")]
    [InlineData("sda", "scl", "bus-crossed", "refused")]
    [InlineData("sda addressDefault=54", "sda addressDefault=54", "same-address", "refused")]
    [InlineData("sda addressDefault=54", "sda addressDefault=64", "same-address", "good")]
    [InlineData("sda addressDefault=54", "sda addressDefault=64", "pull-up", "depends")]
    [InlineData("sda addressDefault=54 pullUpOhm=4700", "sda addressDefault=64", "pull-up", "good")]
    [InlineData("digitalIn", "digitalIn", "signal-level", "not-verified")]
    [InlineData("digitalOut lowOutMax=0.1", "digitalIn highInMin=2", "signal-level", "not-verified")]
    [InlineData("digitalOut voltsMax=5", "digitalIn voltsMax=3.6", "signal-voltage", "depends")]
    [InlineData("digitalOut", "digitalIn", "no-common-minus", "refused")]
    public async Task Two_signal_pins_have_their_word(string first, string second, string code, string word)
    {
        WiringProject project = new();
        var one = await project.Part("sensor", "m minus, s " + first);
        var two = await project.Part("sensor", "m minus, s " + second);
        await project.Join(one, "s", two, "s");
        if (code != "no-common-minus")
            await project.Join(one, "m", two, "m");
        var lines = (await project.Check()).Lines.Where(line => line.Kind == code).ToList();
        Assert.NotEmpty(lines);
        Assert.All(lines, line => Assert.Equal(word, line.Verdict));
    }

    [Fact]
    public async Task A_motor_on_a_signal_a_typed_address_and_a_switch_have_their_word()
    {
        WiringProject project = new();
        var card = await project.Part("card", "p plus voltsMin=4 voltsMax=7, m minus, o digitalOut, i digitalIn, d sda", "amps 0.1 A");
        var motor = await project.Part("motor", "p plus, m minus", "voltsLow 3 V, voltsHigh 9 V, stallAmps 2 A @6 V");
        await project.Join(card, "o", motor, "p");
        await project.Join(card, "m", motor, "m");
        Assert.Equal("refused", (await project.Line("motor-on-signal")).Verdict);

        var sensor = await project.Part("sensor", "m minus, d sda addressDefault=54");
        await project.Join(card, "d", sensor, "d");
        await project.Applied(new SetComponentSettingCommand { ComponentId = sensor, Key = "address", Value = "9" });
        Assert.Equal("not-verified", (await project.Line("address-not-possible")).Verdict);

        var battery = await project.Part("battery", BatteryPins, Battery);
        await project.Join(battery, "m", card, "m");
        var button = await project.Part("switch", "a none, b none", "ohmMax 0.05 ohm, ampMax 3 A, ampMin 0.01 A, voltsMax 30 V");
        await project.Join(card, "i", button, "a");
        await project.Join(button, "b", card, "m");
        Assert.Equal("depends", (await project.Line("pull-up", card, "i")).Verdict);
    }

    // Chains of ten sensors, each one behind the plugs of the ones before it: the resistances of the contacts and the links with no resistance are many.
    [Fact]
    public async Task A_project_of_long_chains_has_its_words_in_time()
    {
        WiringProject project = new();
        var supply = await project.Part("supply", string.Join(", ", Enumerable.Range(0, 6).Select(i => $"p{i} plus, m{i} minus")), "voltsLow 6 V, voltsHigh 6 V, ampsRated 60 A, ampsLimitMax 60 A",
            string.Join(", ", Enumerable.Range(0, 6).Select(i => $"j{i} p{i} m{i} contactOhmMax=0.002 contactAmpMax=9")));
        var load = await project.Sheet(WiringProject.Text("sensor", "p plus voltsMin=4 voltsMax=7, m minus, q plus, n minus", "amps 0.2 A",
            "a p m contactOhmMax=0.002 contactAmpMax=9, b q n contactOhmMax=0.002 contactAmpMax=9", "p-q ampMax=9 ohm=0, m-n ampMax=9 ohm=0"));
        for (var i = 0; i < 6; i++)
        {
            var (before, plus, minus) = (supply, $"p{i}", $"m{i}");
            for (var at = 0; at < (i == 5 ? 9 : 10); at++)
            {
                var part = await project.Applied(new AddComponentCommand { ComponentName = $"C{i}{at}", SheetId = load }, "componentId");
                await project.Plug(before, plus, part, "p");
                await project.Plug(before, minus, part, "m");
                (before, plus, minus) = (part, "q", "n");
            }
        }

        var clock = Stopwatch.StartNew();
        var report = await project.Check();
        Assert.True(clock.ElapsedMilliseconds < 10_000, $"{clock.ElapsedMilliseconds} ms");
        Assert.Equal(59, report.Lines.Count(line => line.Kind == "voltage"));
        Assert.DoesNotContain(report.Lines, line => line.Kind == "not-calculated");
    }

    // The largest project that the commands take: 60 parts and 200 connections. It takes 0.6 s; the limit is wide, because other tests run at the same time.
    [Fact]
    public async Task The_largest_project_has_its_words_in_time()
    {
        WiringProject project = new();
        var battery = await project.Part("supply", string.Join(", ", Enumerable.Range(0, 59).Select(i => $"p{i} plus, m{i} minus")), "voltsLow 6 V, voltsHigh 6 V, ampsRated 60 A, ampsLimitMax 60 A");
        var (wire, load) = (await project.Sheet(WiringProject.Text("wire", values: Awg20)), await project.Sheet(WiringProject.Text("sensor", "p plus voltsMin=4 voltsMax=7, m minus, i digitalIn, o digitalOut", "amps 0.2 A")));
        var parts = new List<Guid>();
        for (var i = 0; i < 59; i++)
            parts.Add(await project.Applied(new AddComponentCommand { ComponentName = $"C{i}", SheetId = load }, "componentId"));
        for (var i = 0; i < 59; i++)
        {
            await project.Wire(battery, $"p{i}", parts[i], "p", wire, "300");
            await project.Wire(battery, $"m{i}", parts[i], "m", wire, "300");
            await project.Wire(parts[i], "o", parts[(i + 1) % 59], "i", wire);
        }

        var clock = Stopwatch.StartNew();
        var report = await project.Check();
        Assert.True(clock.ElapsedMilliseconds < 10_000, $"{clock.ElapsedMilliseconds} ms");
        Assert.Equal(59, report.Lines.Count(line => line.Kind == "voltage"));
    }

    private const string Supply = "voltsLow 6 V, voltsHigh 6 V, ampsRated 5 A, ampsLimitMax 5 A";

    private static async Task Both(WiringProject project, Guid a, string plus, Guid b, string other)
    {
        await project.Join(a, plus, b, other);
        await project.Join(a, "m", b, "m");
    }

    // A person looked at the cable, and then its sheet gets another order: the look says nothing about this order.
    [Fact]
    public async Task A_cable_whose_sheet_changes_its_map_is_not_verified()
    {
        WiringProject project = new();
        const string plug = "c p m contactOhmMax=0.01 contactAmpMax=5";
        var supply = await project.Part("supply", "p plus number=1, m minus number=2", Supply, plug);
        var card = await project.Part("card", "p plus number=1 voltsMin=4 voltsMax=7, m minus number=2", "amps 0.5 A", plug);
        var sheet = await project.Sheet(WiringProject.Text("cable", values: Awg22 + ", pinMap 1-1; 2-2"));
        var cable = await project.Applied(new ConnectPlugsCommand { ComponentA = supply, ConnectorA = "c", ComponentB = card, ConnectorB = "c", CableSheetId = sheet, LengthMillimetres = "200" }, "cableId");
        await project.Applied(new ConfirmPinOrderCommand { OwnerId = cable, Method = "meter", Date = "2026-12-26" }, "pinOrderId");
        Assert.Equal("good", (await project.Line("pin-order", cable)).Verdict);
        await project.Applied(new SetDataValueCommand { SheetId = sheet, Key = "pinMap", Text = "1-2, 2-1", Unit = "1", State = "measured", Source = "Meter.", Date = "2026-12-26" });
        var line = await project.Line("pin-order", cable);
        Assert.Equal(("not-verified", "pinMap"), (line.Verdict, Assert.Single(line.Inputs).Key));
    }

    // Two outputs of one card, each below its own limit, and an input pin that takes more than it holds.
    [Theory]
    [InlineData("0.6", " ampsMaxAll=0.6", "refused")]
    [InlineData("1.1", " ampsMaxAll=1.1", "good")]
    [InlineData("0.6", "", "not-verified")]
    public async Task The_outputs_of_a_card_have_one_limit_together(string all, string other, string word)
    {
        WiringProject project = new();
        var supply = await project.Part("supply", BatteryPins, Supply);
        var card = await project.Part("card", $"p plus voltsMin=4 voltsMax=7, m minus, x plusOut voltsMin=3.2 voltsMax=3.4 ampsMax=0.6 ampsMaxAll={all}, y plusOut voltsMin=3.2 voltsMax=3.4 ampsMax=0.6{other}", "amps 0.1 A");
        await Both(project, supply, "p", card, "p");
        foreach (var output in new[] { "x", "y" })
            await Both(project, card, output, await project.Part("sensor", "p plus voltsMin=3 voltsMax=3.6, m minus", "amps 0.5 A"), "p");
        var line = Assert.Single((await project.Check()).Lines, line => line.Situation == "all-outputs");
        Assert.Equal((word, "current", card), (line.Verdict, line.Kind, line.Subject));
        Assert.Equal(1.0, line.Value!.Value, 6);
    }

    [Theory]
    [InlineData("0.5", false, "refused")]
    [InlineData("2.5", false, "good")]
    [InlineData("0.5", true, "not-verified")]
    public async Task A_power_pin_has_the_limit_of_its_sheet(string most, bool isTwice, string word)
    {
        WiringProject project = new();
        var supply = await project.Part("supply", BatteryPins, Supply);
        var card = await project.Part("card", $"p plus voltsMin=4 voltsMax=7 ampsMax={most}, m minus", "amps 2 A");
        await Both(project, supply, "p", card, "p");
        if (isTwice)
            await Both(project, card, "p", await project.Part("sensor", "p plus voltsMin=4 voltsMax=7, m minus", "amps 0.1 A"), "p");
        Assert.Equal(word, (await project.Line("current", card, "p")).Verdict);
    }

    // The minus of the sensor rises by 0.6 V, so a low level gets 0.6 V below it. The same holds for a pin on the minus of the source.
    [Theory]
    [InlineData(" voltsMin=-0.3", "depends")]
    [InlineData(" voltsMin=-0.7", "good")]
    [InlineData("", "not-verified")]
    public async Task A_signal_below_the_minus_of_its_pin_is_not_good(string least, string word)
    {
        WiringProject project = new();
        var supply = await project.Part("supply", BatteryPins, Supply);
        var card = await project.Part("card", "p plus voltsMin=3 voltsMax=7, m minus, o digitalOut voltsMax=3.3 lowOutMax=0.1 highOutMin=3.0", "amps 0.1 A");
        var sensor = await project.Part("sensor", $"p plus voltsMin=3 voltsMax=7, m minus, i digitalIn voltsMax=5 lowInMax=0.8 highInMin=2{least}, j digitalIn voltsMax=5{least}", "amps 3 A", "c m contactOhmMax=0.2 contactAmpMax=9");
        await Both(project, supply, "p", card, "p");
        await Both(project, supply, "p", sensor, "p");
        await project.Join(card, "o", sensor, "i");
        await project.Join(supply, "m", sensor, "j");
        Assert.Equal((word, word), ((await project.Line("signal-voltage", sensor, "i")).Verdict, (await project.Line("signal-voltage", sensor, "j")).Verdict));
        var stepper = await project.Part("stepper", "a none, b none");
        await project.Join(card, "o", stepper, "a");
        Assert.All((await project.Check()).Lines.Where(line => line.Pin == "i" && line.Kind.StartsWith("signal", StringComparison.Ordinal)), line => Assert.Equal("not-verified", line.Verdict));
    }

    // 24 V to 5 V at 0.9 A: (24 - 4.9) V x 0.9 A and 24 V x 0.01 A of its own are 17430 mW.
    [Fact]
    public async Task The_heat_of_a_linear_regulator_is_not_verified()
    {
        WiringProject project = new();
        var supply = await project.Part("supply", BatteryPins, Supply.Replace("6 V", "24 V", StringComparison.Ordinal));
        var regulator = await project.Part("regulator", "i plus voltsMin=5.5 voltsMax=30, o plusOut, m minus", "type linear, voltsOutLow 4.9 V, voltsOutHigh 5.1 V, ampsOutMax 1 A, dropVolts 0.4 V, ownAmps 0.01 A");
        await Both(project, supply, "p", regulator, "i");
        await Both(project, regulator, "o", await project.Part("card", "p plus voltsMin=4.5 voltsMax=5.5, m minus", "amps 0.9 A"), "p");
        var line = await project.Line("regulator-heat", regulator);
        Assert.Equal("not-verified", line.Verdict);
        Assert.Equal((17430, "mW"), (Math.Round(line.Value!.Value), line.Unit));
    }

    // The careful side of the two limits of a motor, a free minus pin before the connected one, and a power that the current does not give.
    [Fact]
    public async Task The_limits_of_a_motor_a_free_minus_and_a_power_have_their_word()
    {
        WiringProject project = new();
        var supply = await project.Part("supply", BatteryPins, Supply.Replace("voltsHigh 6 V", "voltsHigh 8 V", StringComparison.Ordinal));
        var motor = await project.Part("servo", BatteryPins, "voltsLow 5 V, voltsHigh 7.4..8.4 V, stallAmps 1 A @6 V");
        await Both(project, supply, "p", motor, "p");
        Assert.NotEqual("good", (await project.Line("voltage", motor)).Verdict);
        var card = await project.Part("card", "p plus voltsMin=4 voltsMax=36, g minus, m minus", "amps 0.1 A, watts 3 W");
        await Both(project, supply, "p", card, "p");
        Assert.Equal(["amps", "watts"], (await project.Line("values-disagree", card)).Inputs.Select(input => input.Key));
        Assert.DoesNotContain((await project.Check()).Lines, line => line.Subject == card && line.Kind == "no-return");
    }

    // A sheet can give a number in another unit of the same dimension. 85 % is not 85, and 900 mA is not 900 A (S5.7, TASK-0824).
    [Fact]
    public async Task The_unit_of_a_sheet_changes_no_word()
    {
        async Task<(string Words, ElectricLine Current)> Check(string battery, string regulator, string motor)
        {
            WiringProject project = new();
            var source = await project.Part("battery", "p plus, m minus", battery);
            var change = await project.Part("regulator", "i plus voltsMin=5.5 voltsMax=12, o plusOut, m minus", "type switching, " + regulator);
            var servo = await project.Part("servo", "p plus, m minus", motor);
            await project.Join(source, "p", change, "i");
            await project.Join(source, "m", change, "m");
            await project.Join(change, "o", servo, "p");
            await project.Join(change, "m", servo, "m");
            return (await project.Words(), await project.Line("current", source));
        }

        var usual = await Check("voltsFull 8.4 V, voltsEmpty 6 V, ohmLow 0.02 ohm, ohmHigh 0.05 ohm, ampsLong 0.7 A", "voltsOutLow 4.9 V, voltsOutHigh 5.1 V, ampsOutMax 2 A, efficiencyLow 0.85 1, ownAmps 0.01 A",
            "voltsLow 4 V, voltsHigh 6 V, freeAmps 0.2 A @5 V, stallAmps 0.9 A @5 V");
        var other = await Check("voltsFull 8400 mV, voltsEmpty 6000 mV, ohmLow 0.02 ohm, ohmHigh 0.05 ohm, ampsLong 700 mA", "voltsOutLow 4900 mV, voltsOutHigh 5100 mV, ampsOutMax 2000 mA, efficiencyLow 85 %, ownAmps 10 mA",
            "voltsLow 4000 mV, voltsHigh 6000 mV, freeAmps 200 mA @5 V, stallAmps 900 mA @5 V");
        Assert.Equal(usual.Words, other.Words);
        Assert.DoesNotContain("values-disagree", other.Words, StringComparison.Ordinal);
        // The blocked motor takes 5.1 V / 5 ohm = 1.02 A, so the battery gives 5.1 x 1.02 / 0.85 = 6.12 W at 6 V or less, which is more than 1.02 A.
        Assert.Equal("depends", other.Current.Verdict);
        Assert.InRange(other.Current.Value!.Value, 1.03, 1.1);
    }
}
