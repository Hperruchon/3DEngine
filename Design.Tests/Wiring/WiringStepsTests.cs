using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Electric;

namespace Design.Tests.Wiring;

// Row S5.16 (TASK-0832, ADR-0413): the steps of a person who makes the wiring.
public sealed class WiringStepsTests
{
    private const string Seen = "viewSide=mating";

    // Case 35: two addresses, 14 wires, the battery last, and the list before the first power.
    [Fact]
    public async Task Case_35_has_its_steps_in_the_order_of_the_sheet()
    {
        WiringProject project = new();
        Dictionary<string, Guid> parts = new()
        {
            ["BAT"] = await Part(project, "BAT", "battery", "plus plus, minus minus", "voltsEmpty 5 V, voltsFull 7.25 V, ohmLow 0.1 ohm, ohmHigh 0.2 ohm"),
            ["F1"] = await Part(project, "F1", "fuse", "in none, out none", "amps 3 A"),
            ["CARD"] = await Part(project, "CARD", "card", "plus plus, minus minus, bus servoBus, out digitalOut", "amps 0.1 A"),
            ["DRV"] = await Part(project, "DRV", "driver", "plus plus, minus minus, in digitalIn, outA motorOut, outB motorOut", ""),
            ["M1"] = await Part(project, "M1", "motor", "a plus, b minus", ""),
        };
        foreach (var (name, address) in new[] { ("S1", "2"), ("S2", "3") })
        {
            parts[name] = await Part(project, name, "servo", "minus minus number=1, plus plus number=2, bus servoBus number=3 addressDefault=1", "", $"plug minus plus bus {Seen}");
            await project.Applied(new SetComponentSettingCommand { ComponentId = parts[name], Key = "address", Value = address });
        }

        // The wires come in the order of the file, and the first one is a wire of the battery.
        var given = ElectricCase.Read("ELE-35").GetProperty("given").EnumerateArray().Single(one => one.GetProperty("name").GetString() == "connections, one wire each").GetProperty("value").GetString()!.Split("; ");
        foreach (var wire in given)
        {
            var ends = wire.Split(" - ").Select(end => end.Split('.')).ToList();
            await project.Wire(parts[ends[0][0]], ends[0][1], parts[ends[1][0]], ends[1][1]);
        }

        var info = await Steps(project);
        Assert.Equal(ElectricCase.Number("ELE-35", "number of steps"), info.Steps.Count);
        var order = ElectricCase.Read("ELE-35").GetProperty("answers").EnumerateArray().Single(one => one.GetProperty("name").GetString() == "order of the steps").GetProperty("list").EnumerateArray().Select(line => line.GetString()!.Split(": ")[^1]).ToList();
        Assert.Equal(["S1 2", "S2 3"], info.Steps.Take(2).Select(step => $"{step.A.ComponentName} {step.Address}"));
        var place = 2;
        foreach (var group in order.Skip(1).Select(line => line.Split("; ")))
        {
            Assert.Equal(group.Order(), info.Steps.Skip(place).Take(group.Length).Select(Said).Order());
            place += group.Length;
        }

        Assert.Equal([WiringStepsInfo.NoShort, WiringStepsInfo.EachWire, WiringStepsInfo.SourceAlone, WiringStepsInfo.CardAlone, WiringStepsInfo.OneMotor], info.FirstPower);
        var source = Assert.Single(info.Sources);
        Assert.Equal(ElectricCase.Number("ELE-35", "battery alone: lowest expected voltage"), source.VoltsLow!.Value, 5e-9);
        Assert.Equal(ElectricCase.Number("ELE-35", "battery alone: highest expected voltage"), source.VoltsHigh!.Value, 7.25e-9);

        static string Said(WiringStep step) => $"{step.A.ComponentName}.{step.Joins.Single().PinA} - {step.B!.ComponentName}.{step.Joins.Single().PinB}";
    }

    // Case 18, the picture: the sheet shows the plug from its mating side, from its wire side, or does not say it.
    [Theory]
    [InlineData("viewSide=mating", "3 2 1", true)]
    [InlineData("viewSide=wire", "1 2 3", true)]
    [InlineData("", "1 2 3", false)]
    public async Task Case_18_shows_a_plug_from_the_side_of_the_wire(string side, string order, bool isKnown)
    {
        WiringProject project = new();
        var card = await Part(project, "Card", "card", "p plus number=1, s servoBus number=2, m minus number=3", "", $"c p s m {side}".TrimEnd());
        var other = await Part(project, "Other", "card", "p plus, m minus", "");
        await project.Wire(card, "p", other, "p");
        var end = Assert.Single((await Steps(project)).Steps).A;
        Assert.Equal((order, isKnown), (string.Join(' ', end.Pins.Select(pin => pin.Number)), end.IsWireSide));
        Assert.False(end.IsOrderKnown);
        await project.Applied(new ConfirmPinOrderCommand { OwnerId = card, ConnectorId = "c", Method = "meter", Date = "2026-12-26" });
        Assert.True(Assert.Single((await Steps(project)).Steps).A.IsOrderKnown);
    }

    // A wire behind a fuse has the kind of its net, a cable is one step that comes with its last wire, and a servo that keeps its address has no step.
    [Fact]
    public async Task Each_connection_is_in_one_step()
    {
        WiringProject project = new();
        const string pins = "m minus number=1, p plus number=2, s servoBus number=3 addressDefault=1", plug = $"c m p s {Seen}";
        var (card, servo) = (await Part(project, "Card", "card", pins, "", plug), await Part(project, "Servo", "servo", pins, "", plug));
        await project.Applied(new SetComponentSettingCommand { ComponentId = servo, Key = "address", Value = "1" });
        var cable = await project.Sheet(WiringProject.Text("cable", values: "pinMap 1-1;2-2;3-3"));
        await project.Applied(new ConnectPlugsCommand { ComponentA = card, ConnectorA = "c", ComponentB = servo, ConnectorB = "c", CableSheetId = cable, LengthMillimetres = "150.2" });
        var (fuse, onOff) = (await Part(project, "Fuse", "fuse", "a none, b none", ""), await Part(project, "Switch", "switch", "a none, b none", ""));
        await project.Wire(fuse, "b", onOff, "a", length: "80");
        await project.Plug(onOff, "b", card, "p");
        var steps = (await Steps(project)).Steps;
        Assert.Equal([("plus", 1, 80.0), ("plus", 1, null), ("signal", 3, 150.2)], steps.Select(step => (step.Kind, step.Joins.Count, step.LengthMillimetres)));
        Assert.False(steps[2].IsCableOrderKnown);
        Assert.Equal((await project.Nets()).Connections.Select(wire => wire.Id).Order(), steps.SelectMany(step => step.Joins).Select(join => join.ConnectionId).Order());
    }

    private static async Task<WiringStepsInfo> Steps(WiringProject project) => (await project.Session.Query<WiringStepsInfo>(new GetWiringStepsQuery())).Result!;

    private static async Task<Guid> Part(WiringProject project, string name, string kind, string pins, string values, string connectors = "")
        => await project.Applied(new AddComponentCommand { ComponentName = name, SheetId = await project.Sheet(WiringProject.Text(kind, pins, values, connectors)) }, "componentId");
}
