using Design.Contracts;
using Design.Contracts.Wiring;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Design.Tests.Wiring;

// Row S5.16 (TASK-1689): the wiring in the order of the hands.
public class WiringStepsTests
{
    // Case ELE-35: 2 addresses and 14 wires. The order inside a kind is free.
    [Fact]
    public async Task The_steps_have_the_order_of_the_sheet()
    {
        var project = new WiringProject();
        const string driver = "p plus, m minus, in digitalIn, a motorOut, b motorOut", servo = "p plus, m minus, bus digitalBoth addressDefault=1";
        var bat = await project.Part("battery", "p plus, m minus", "voltsEmpty 5 V, voltsFull 7.25 V");
        var fuse = await project.Part("fuse", "in none, out none", links: "in-out");
        var card = await project.Part("card", "p plus, m minus, bus digitalBoth, out digitalOut");
        var (s1, s2) = (await project.Part("servo", servo), await project.Part("servo", servo));
        var drv = await project.Part("driver", driver);
        var motor = await project.Part("motor", "a none, b none");
        await project.Applied(new SetComponentSettingCommand { ComponentId = s1, Key = "address", Value = "2" });
        await project.Applied(new SetComponentSettingCommand { ComponentId = s2, Key = "address", Value = "3" });
        (Guid A, string PinA, Guid B, string PinB)[] wires =
        [
            (bat, "p", fuse, "in"), (bat, "m", card, "m"), (fuse, "out", card, "p"), (card, "m", s1, "m"), (card, "m", s2, "m"), (card, "m", drv, "m"), (card, "p", s1, "p"),
            (card, "p", s2, "p"), (card, "p", drv, "p"), (card, "bus", s1, "bus"), (card, "bus", s2, "bus"), (card, "out", drv, "in"), (drv, "a", motor, "a"), (drv, "b", motor, "b"),
        ];
        foreach (var (a, pinA, b, pinB) in wires)
            await project.Wire(a, pinA, b, pinB);
        var info = await Steps(project);
        Assert.Equal("address address minus minus minus plus plus plus plus signal signal signal motor motor battery battery", string.Join(' ', info.Steps.Select(step => step.Kind)));
        Assert.Equal([(s1, "2", "1"), (s2, "3", "1")], info.Steps.Take(2).Select(step => (step.ComponentId!.Value, step.Address!, step.FactoryAddress!)));
        Assert.Equal(wires.ToHashSet(), info.Steps.SelectMany(step => step.Leads).Select(lead => (lead.A.ComponentId, lead.A.PinId, lead.B.ComponentId, lead.B.PinId)).ToHashSet());
        Assert.Equal([new WiringSource(bat, "Part", 5, 7.25)], info.Sources);
        Assert.Empty(info.Lost);
    }

    // Section 7: a plug is seen from the side of the wire, and an order that nobody confirmed is not sure.
    [Theory]
    [InlineData("mating", "3 2 1")]
    [InlineData("wire", "1 2 3")]
    [InlineData(null, "1 2 3")]
    public async Task A_plug_is_seen_from_the_side_of_the_wire(string? side, string cells)
    {
        var project = new WiringProject();
        const string pins = "p plus number=1, s digitalIn number=2, m minus number=3";
        var plug = side is null ? "c p s m" : $"c p s m viewSide={side}";
        var (a, b) = (await project.Part("card", pins, connectors: plug), await project.Part("sensor", pins, connectors: plug));
        await project.Applied(new ConnectPlugsCommand { ComponentA = a, ConnectorA = "c", ComponentB = b, ConnectorB = "c", CableSheetId = await project.Sheet(WiringProject.Text("cable")), PinMap = "1-1, 2-2, 3-3" }, "cableId");
        var step = Assert.Single((await Steps(project)).Steps);
        Assert.Equal(3, step.Leads.Count);
        Assert.All(step.Leads, lead => Assert.Equal((cells, false), (string.Join(' ', lead.B.Cells.Select(cell => cell.Label)), lead.B.IsSure)));
        foreach (var part in new[] { a, b })
            await project.Applied(new ConfirmPinOrderCommand { OwnerId = part, ConnectorId = "c", Method = PinOrderRecord.Meter, Date = "2026-12-26" }, "pinOrderId");
        // With no side on the sheet, nobody knows which order the hand sees.
        Assert.All((await Steps(project)).Steps[0].Leads, lead => Assert.Equal(side is not null, lead.B.IsSure));
    }

    private static async Task<WiringStepsInfo> Steps(WiringProject project) => (await project.Session.Query<WiringStepsInfo>(new GetWiringStepsQuery())).Result!;
}
