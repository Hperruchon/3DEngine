using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Wiring;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;

namespace Design.Tests.Wiring;

// ADR-0813, items 1 to 8 (row S5.6, TASK-1635): the commands of the connections, and what a project keeps of them.
public sealed class WiringCommandTests
{
    private const string Pins = "p plus number=1, s digitalBoth number=2, m minus number=3";
    private const string Wire = "ohmPerMetre20 0.05 ohm/m";

    private static async Task<(WiringProject Project, Guid A, Guid B, Guid Wire, Guid Cable)> New(string? path = null)
    {
        WiringProject project = new();
        if (path is not null)
            DocumentFile.Create(project.Session, path);
        var (a, b) = (await project.Part("sensor", Pins, "", "c p s m"), await project.Part("sensor", Pins, "", "c p s m"));
        return (project, a, b, await project.Sheet(WiringProject.Text("wire", values: Wire)), await project.Sheet(WiringProject.Text("cable", values: Wire + ", pinMap 1-3; 2-2; 3-1")));
    }

    private static Task<List<T>> Records<T>(WiringProject project) where T : class, IDesignRecord
        => project.Session.Read((document, _) => ((IDocumentView)document).Records<T>().OrderBy(one => one.Id).ToList());

    private static async Task<string> Content(WiringProject project)
        => JsonSerializer.Serialize(new object[] { (await Records<ConnectionRecord>(project)), (await Records<PinOrderRecord>(project)), (await Records<ElectricConditionsRecord>(project)), await project.Nets(), await project.Check() });

    [Fact]
    public async Task A_connection_a_pin_order_and_the_conditions_live_through_undo_redo_and_a_file()
    {
        var path = Path.Combine(Path.GetTempPath(), $"S5.6-{Guid.NewGuid()}{DocumentFile.Extension}");
        var (project, a, b, wire, cable) = await New(path);
        var connection = await project.Applied(new ConnectPinsCommand { ComponentA = a, PinA = "m", ComponentB = b, PinB = "m", WireSheetId = wire, LengthMillimetres = "120", ConnectionName = "Minus", Color = "black" });
        await project.Applied(new SetConnectionCommand { ConnectionId = connection, Carrier = "wire", WireSheetId = wire, LengthMillimetres = "130" });
        var bundle = await project.Applied(new ConnectPlugsCommand { ComponentA = a, ConnectorA = "c", ComponentB = b, ConnectorB = "c", CableSheetId = cable, LengthMillimetres = "200" }, "cableId");
        await project.Applied(new SetConnectionCommand { ConnectionId = bundle, Carrier = "cable", WireSheetId = cable, LengthMillimetres = "250" });
        await project.Applied(new ConfirmPinOrderCommand { OwnerId = a, ConnectorId = "c", Method = "marking", Date = "2026-12-26", Note = "Seen" }, "pinOrderId");
        var order = await project.Applied(new ConfirmPinOrderCommand { OwnerId = a, ConnectorId = "c", Method = "meter", Date = "2026-12-26" }, "pinOrderId");
        await project.Applied(new ConfirmPinOrderCommand { OwnerId = bundle, Method = "meter", Date = "2026-12-26" }, "pinOrderId");
        await project.Applied(new SetElectricConditionsCommand { AmbientCelsius = "30", WantedMinutes = "10" }, "conditionsId");

        var kept = (await Records<ConnectionRecord>(project)).Single(one => one.Id == connection);
        Assert.Equal(("130", null, null), (kept.LengthMillimetres, kept.Name, kept.Color));
        var wires = (await Records<ConnectionRecord>(project)).Where(one => one.CableId == bundle).ToList();
        Assert.Equal(["m-p", "p-m", "s-s"], wires.Select(one => $"{one.PinA}-{one.PinB}").Order());
        Assert.All(wires, one => Assert.Equal("250", one.LengthMillimetres));
        Assert.Equal(["meter", "meter"], (await Records<PinOrderRecord>(project)).Select(one => one.Method));
        Assert.Contains((await Records<PinOrderRecord>(project)), one => one.Id == order);

        var before = await Content(project);
        await project.Applied(new RemoveComponentCommand { ComponentId = b });
        await project.Applied(new UndoCommand());
        Assert.Equal(before, await Content(project));
        await project.Applied(new RedoCommand());
        Assert.Empty((await Records<ConnectionRecord>(project)));
        await project.Applied(new UndoCommand());

        try
        {
            project.Session.Close();
            var opened = new DocumentSession(DesignHosting.CreateDefault(new InProcessMeshBackend()));
            Assert.Empty(await DocumentFile.Open(opened, path));
            var after = await Content(new WiringProject(opened));
            opened.Close();
            Assert.Equal(before, after);
        }
        finally
        {
            File.Delete(path);
        }
    }

    // A part that leaves names each connection that leaves with it, and the look at the plugs of the cable leaves too.
    [Fact]
    public async Task Removing_a_component_names_its_connections()
    {
        var (project, a, b, wire, cable) = await New();
        var other = await project.Part("sensor", Pins, "", "c p s m");
        var single = await project.Wire(a, "p", b, "p", wire);
        await project.Wire(a, "p", other, "p", wire);
        var bundle = await project.Applied(new ConnectPlugsCommand { ComponentA = b, ConnectorA = "c", ComponentB = other, ConnectorB = "c", CableSheetId = cable }, "cableId");
        await project.Applied(new ConfirmPinOrderCommand { OwnerId = bundle, Method = "marking", Date = "2026-12-26" }, "pinOrderId");
        var result = await project.Session.Apply(new RemoveComponentCommand { ComponentId = b });
        Assert.True(result.Outputs.TryGet<IReadOnlyList<Guid>>("connectionIds", out var gone));
        Assert.Equal(4, gone!.Count);
        Assert.Contains(single, gone);
        Assert.Single((await Records<ConnectionRecord>(project)));
        Assert.Empty((await Records<PinOrderRecord>(project)));
        // The part that stays says that its pins have no wire any more.
        Assert.Equal("not-verified", (await project.Line("pin-not-connected", other, "m")).Verdict);
    }

    [Fact]
    public async Task Disconnecting_a_cable_takes_each_of_its_wires()
    {
        var (project, a, b, _, cable) = await New();
        var bundle = await project.Applied(new ConnectPlugsCommand { ComponentA = a, ConnectorA = "c", ComponentB = b, ConnectorB = "c", CableSheetId = cable }, "cableId");
        var one = (await Records<ConnectionRecord>(project))[0].Id;
        await project.Refused("E-WIRING-NOT-FOUND", "Name the cable", new DisconnectPinsCommand { ConnectionId = one });
        await project.Refused("E-WIRING-NOT-FOUND", "Name the cable", new SetConnectionCommand { ConnectionId = one, Carrier = "wire" });
        await project.Refused("E-WIRING-CARRIER", "its sheet stays", new SetConnectionCommand { ConnectionId = bundle, Carrier = "wire" });
        await project.Applied(new DisconnectPinsCommand { ConnectionId = bundle }, "connectionIds");
        Assert.Empty((await Records<ConnectionRecord>(project)));
        await project.Refused("E-WIRING-NOT-FOUND", "no connection", new DisconnectPinsCommand { ConnectionId = bundle });
    }

    [Fact]
    public async Task Each_connection_that_is_wrong_is_refused()
    {
        var (project, a, b, wire, cable) = await New();
        ConnectPinsCommand Pair(string pinA = "p", string pinB = "p") => new() { ComponentA = a, PinA = pinA, ComponentB = b, PinB = pinB };
        await project.Applied(Pair());
        await project.Refused("E-WIRING-EXISTS", "already joins", Pair());
        await project.Refused("E-WIRING-EXISTS", "already joins", new ConnectPinsCommand { ComponentA = b, PinA = "p", ComponentB = a, PinB = "p" });
        await project.Refused("E-WIRING-SAME-PIN", "itself", new ConnectPinsCommand { ComponentA = a, PinA = "m", ComponentB = a, PinB = "m" });
        await project.Refused("E-WIRING-PIN-NOT-FOUND", "Its pins are p, s, m", Pair("x"));
        await project.Refused("E-COMPONENT-NOT-FOUND", "", new ConnectPinsCommand { ComponentA = Guid.NewGuid(), PinA = "p", ComponentB = b, PinB = "p" });
        await project.Refused("E-WIRING-CARRIER", "not in the list", Pair("m", "m") with { Carrier = "board" });
        await project.Refused("E-WIRING-CARRIER", "", Pair("m", "m") with { Carrier = "plug", WireSheetId = wire });
        await project.Refused("E-WIRING-CARRIER", "not the one of a wire", Pair("m", "m") with { WireSheetId = await project.Sheet(WiringProject.Text("motor")) });
        await project.Refused("E-WIRING-INVALID", "The length '0'", Pair("m", "m") with { LengthMillimetres = "0" });
        await project.Refused("E-WIRING-INVALID", "changes nothing", new SetConnectionCommand { ConnectionId = (await Records<ConnectionRecord>(project))[0].Id, Carrier = "wire" });

        ConnectPlugsCommand Plugs(Guid sheet, string? map = null) => new() { ComponentA = a, ConnectorA = "c", ComponentB = b, ConnectorB = "c", CableSheetId = sheet, PinMap = map };
        await project.Refused("E-WIRING-CARRIER", "not the one of a cable", Plugs(wire));
        await project.Refused("E-WIRING-PIN-NOT-FOUND", "no connector 'd'", Plugs(cable) with { ConnectorB = "d" });
        var plain = await project.Sheet(WiringProject.Text("cable", values: Wire));
        await project.Refused("E-WIRING-CARRIER", "pin map", Plugs(plain, "1=1"));
        await project.Refused("E-WIRING-PIN-NOT-FOUND", "number '9'", Plugs(plain, "1-9"));
        await project.Refused("E-WIRING-EXISTS", "already joins", Plugs(plain, "1-1"));

        await project.Refused("E-WIRING-INVALID", "not in the list", new ConfirmPinOrderCommand { OwnerId = a, ConnectorId = "c", Method = "guess", Date = "2026-12-26" });
        await project.Refused("E-WIRING-INVALID", "yyyy-mm-dd", new ConfirmPinOrderCommand { OwnerId = a, ConnectorId = "c", Method = "marking", Date = "26/12/2026" });
        await project.Refused("E-WIRING-PIN-NOT-FOUND", "no connector", new ConfirmPinOrderCommand { OwnerId = a, ConnectorId = "x", Method = "marking", Date = "2026-12-26" });
        await project.Refused("E-WIRING-NOT-FOUND", "no component", new ConfirmPinOrderCommand { OwnerId = Guid.NewGuid(), Method = "marking", Date = "2026-12-26" });
        await project.Refused("E-WIRING-INVALID", "from 0 to 70", new SetElectricConditionsCommand { AmbientCelsius = "71" });
        await project.Refused("E-WIRING-INVALID", "in minutes", new SetElectricConditionsCommand { AmbientCelsius = "20", WantedMinutes = "0" });
    }

    [Fact]
    public async Task More_than_60_connected_components_is_refused()
    {
        WiringProject project = new();
        var sheet = await project.Sheet(WiringProject.Text("sensor", Pins));
        var parts = new List<Guid>();
        for (var i = 0; i < 61; i++)
            parts.Add(await project.Applied(new AddComponentCommand { ComponentName = $"C{i}", SheetId = sheet }, "componentId"));
        for (var i = 1; i < 60; i++)
            await project.Wire(parts[0], "p", parts[i], "p");
        await project.Refused("E-WIRING-LIMIT", "between 61 components", new ConnectPinsCommand { ComponentA = parts[0], PinA = "p", ComponentB = parts[60], PinB = "p" });
        await project.Wire(parts[0], "m", parts[1], "m");
    }

    // A look at a plug is about its sheet. Another sheet for the part, and the order is not verified again.
    [Fact]
    public async Task A_new_sheet_makes_the_look_at_the_pins_old()
    {
        var (project, a, b, wire, _) = await New();
        await project.Wire(a, "m", b, "m", wire);
        Assert.Equal("not-verified", (await project.Line("pin-order", a)).Verdict);
        await project.Applied(new ConfirmPinOrderCommand { OwnerId = a, ConnectorId = "c", Method = "meter", Date = "2026-12-26" }, "pinOrderId");
        Assert.Equal("good", (await project.Line("pin-order", a)).Verdict);
        await project.Applied(new SetComponentSheetCommand { ComponentId = a, SheetId = await project.Sheet(WiringProject.Text("sensor", Pins, "", "c p s m")) });
        Assert.Equal("not-verified", (await project.Line("pin-order", a)).Verdict);
    }

    // The plug of a small battery has two orders on the market: its sheet alone is no look.
    [Fact]
    public async Task The_sheet_alone_does_not_confirm_the_plug_of_a_battery()
    {
        WiringProject project = new();
        var battery = await project.Applied(new AddComponentCommand { ComponentName = "B", SheetId = await project.Sheet(WiringProject.Text("battery", "p plus, m minus", connectors: "c p m family=JST_PH").Replace("JST_PH", "JST PH", StringComparison.Ordinal)) }, "componentId");
        await project.Wire(battery, "p", await project.Part("card", "p plus, m minus"), "p");
        await project.Applied(new ConfirmPinOrderCommand { OwnerId = battery, ConnectorId = "c", Method = "sheet", Date = "2026-12-26" }, "pinOrderId");
        Assert.Equal("not-verified", (await project.Line("pin-order", battery)).Verdict);
        await project.Applied(new ConfirmPinOrderCommand { OwnerId = battery, ConnectorId = "c", Method = "meter", Date = "2026-12-26" }, "pinOrderId");
        Assert.Equal("good", (await project.Line("pin-order", battery)).Verdict);
    }
}
