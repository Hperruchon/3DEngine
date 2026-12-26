using Design.Core.Data;
using Design.Core.Queries;
using Design.Electric;

namespace Design.Core.Wiring;

// A battery, a supply, the output of a regulator, or a pin of a card that gives power. HighOhm is null when nobody knows it. Regulator is the part whose input
// takes what this output gives.
internal sealed record PowerSource(ElectricPart Part, PartPin Plus, PartPin Minus, SheetNumber Volts, double LowOhm, double? HighOhm, double HighLimitAmps, double? LimitAmps, string LimitKey)
{
    public bool IsOutput => !Part.IsSource;
}

// What a part takes between two pins. Least is the lowest amount that the sheet gives, and Most is null when nobody knows it: Key is then the missing number.
// Needed and Accepted are the two limits of its voltage.
internal sealed record PowerLoad(ElectricPart Part, PartPin Plus, PartPin Minus, LoadKind Kind, double Least, double? Most, string Key, double? Needed, double? Accepted, IReadOnlyList<ElectricInput> NoLimit)
{
    // The bridge of a driver turns the motor in the two directions, so the side of its pins says nothing.
    public MotorBridge? Bridge { get; init; }

    // What the part itself takes beside the first amount. It has no voltage line of its own.
    public bool IsSecond { get; init; }

    // The pin whose current comes through this load, and what one ampere there takes here: 1 A, or the watts of a switching regulator.
    public PartPin? Takes { get; init; }
    public double Factor { get; init; } = 1;
}

// A motor between two pins of a driver.
internal sealed record MotorBridge(ElectricPart Driver, PartPin Plus, PartPin Minus, PartPin OutA, PartPin OutB, double? HighOhm, double? LimitAmps);

// The sources, the loads and the bridges of the project, as the sheets of the parts give them. Opaque holds each connected part that the check has no model for:
// nothing that touches it is good (ADR-0813 item 9).
internal sealed class PowerParts
{
    // The usual spread of a motor (docs/design/sheets/electronique.md, section 4.2): 10 % more or less current than the number of its sheet. It is on the resistance here.
    private const double LowSpread = 0.9;
    private const double HighSpread = 1.1;

    private readonly ElectricNets _nets;

    public PowerParts(ElectricNets nets)
    {
        _nets = nets;
        foreach (var part in nets.Parts.Where(IsConnected))
        {
            var fits = part.Kind switch
            {
                "battery" or "supply" => Source(part),
                "motor" or "servo" => true,
                "card" or "sensor" => Card(part),
                "regulator" => Regulator(part),
                "driver" => Driver(part),
                _ => part.IsPassive && nets.Links.Any(link => ReferenceEquals(link.Part, part)),
            };
            if (!fits)
                Opaque.Add(part);
        }

        // The bridges come first: a motor on a driver has no plus pin of a source.
        foreach (var part in nets.Parts.Where(part => part.IsMotor && IsConnected(part)))
        {
            if (!Motor(part))
                Opaque.Add(part);
        }

        // Nobody calculates what a driver takes for its stepper (ADR-0412 item 8), so nothing in the circuit of this driver is good.
        Opaque.AddRange(nets.Parts.Where(part => part.Kind == DataKeys.Stepper).SelectMany(part => nets.PinsOf(part)).SelectMany(DriverPins).Select(pin => pin.Part));
    }

    public List<PowerSource> Sources { get; } = [];
    public List<PowerLoad> Loads { get; } = [];
    public List<MotorBridge> Bridges { get; } = [];
    public List<ElectricPart> Opaque { get; } = [];

    // A regulator with no word for its type, and each other thing that keeps the check from a word.
    public List<(PartPin Pin, ElectricInput Input)> Doubts { get; } = [];

    // The parts whose current and power do not agree. The check calculates with the current.

    private bool IsConnected(ElectricPart part) => _nets.PinsOf(part).Any(pin => _nets.ConnectedPins.Contains(pin.Index));

    private bool Source(ElectricPart part)
    {
        if (OneSet(part, "plus") is not { } plus || OneSet(part, "minus") is not { } minus)
            return false;
        var sheet = part.Sheet;
        if (part.Kind == "battery")
        {
            Sources.Add(new(part, plus, minus, Sides(sheet.Number("voltsEmpty"), sheet.Number("voltsFull")), sheet.Number("ohmLow").Low ?? 0, sheet.Number("ohmHigh").High, double.PositiveInfinity,
                sheet.Number("ampsLong").Low, "ampsLong"));
            return true;
        }

        // A supply keeps its voltage up to its current, so its two voltages hold what its resistance does.
        var (rated, most) = (sheet.Number("ampsRated").Low, sheet.Number("ampsLimitMax").High);
        if (rated is null)
            Doubts.Add((plus, sheet.Input("ampsRated")));
        Sources.Add(new(part, plus, minus, Sides(sheet.Number("voltsLow"), sheet.Number("voltsHigh")), 0, 0, most ?? double.PositiveInfinity, rated is null ? null : Math.Min(rated.Value, most ?? rated.Value), "ampsRated"));
        return true;
    }

    private bool Card(ElectricPart part)
    {
        if (Minus(part) is not { } minus)
            return false;
        var (amps, watts) = (part.Sheet.Number("amps"), part.Sheet.Number("watts"));
        var inWatts = amps.High is null && watts.High is not null;
        var used = inWatts ? watts : amps;
        // A part with two inputs takes its current through one or the other, or through the two.
        var inputs = Inputs(part);
        foreach (var input in inputs)
            Loads.Add(Load(part, input, minus, inWatts ? LoadKind.Watts : LoadKind.Amps, inputs.Count == 1 ? used.Low ?? 0 : 0, used.High, "amps"));
        foreach (var output in Outputs(part))
        {
            // Without this voltage, the output is below the one of its sheet, and nobody says by how much.
            var volts = new SheetNumber(part.Sheet.OfPin(output.Pin, output.Pin.VoltsMin), part.Sheet.OfPin(output.Pin, output.Pin.VoltsMax), false);
            if (inputs is [var only])
                Loads.Add(Load(part, only, minus, LoadKind.Amps, 0, 0, "amps") with { IsSecond = true, Takes = output });
            if (inputs.Count != 1 || Needed(part, inputs[0]) is not { } needed || !(volts.High <= needed))
                Doubts.Add((output, part.Sheet.Input("dropVolts")));
            Sources.Add(new(part, output, minus, volts, 0, 0, double.PositiveInfinity, part.Sheet.OfPin(output.Pin, output.Pin.AmpsMax), ElectricSheet.OfPin(output.Pin)));
        }

        return true;
    }

    private bool Regulator(ElectricPart part)
    {
        if (Minus(part) is not { } minus || Inputs(part) is not [var input] || Outputs(part) is not [var output])
            return false;
        var sheet = part.Sheet;
        var volts = Sides(sheet.Number("voltsOutLow"), sheet.Number("voltsOutHigh"));
        var own = sheet.Number("ownAmps");
        var (type, efficiency) = (sheet.Word("type"), sheet.Number("efficiencyLow").Low);
        if (type is null)
            Doubts.Add((output, sheet.Input("type")));
        if (type == "switching" && efficiency is null)
            Doubts.Add((output, sheet.Input("efficiencyLow")));
        var load = Load(part, input, minus, type == "switching" ? LoadKind.Watts : LoadKind.Amps, 0, 0, "amps") with
        {
            Takes = output, Factor = type == "switching" ? (volts.High ?? 0) / (efficiency ?? 1) : 1,
        };
        // Below its output and what it loses, a regulator does not keep its output. A switching one can also raise the voltage, so its own pin gives the limit.
        if (type == "linear")
            load = load with
            {
                Needed = volts.High + sheet.Number("dropVolts").High is { } least ? Math.Max(least, load.Needed ?? 0) : null,
                NoLimit = [.. load.NoLimit.Where(one => one.Key != "voltsMin"), .. sheet.Number("dropVolts").High is null ? new[] { sheet.Input("dropVolts") } : []],
            };
        Loads.Add(load);
        Loads.Add(load with { Kind = LoadKind.Amps, Most = own.High, Key = "ownAmps", IsSecond = true, Takes = null });
        Sources.Add(new(part, output, minus, volts, 0, 0, double.PositiveInfinity, sheet.Number("ampsOutMax").Low, "ampsOutMax"));
        return true;
    }

    private bool Driver(ElectricPart part)
    {
        if (Minus(part) is not { } minus)
            return false;
        var logic = part.Sheet.Number("logicAmps");
        foreach (var input in Inputs(part))
            Loads.Add(Load(part, input, minus, LoadKind.Amps, 0, logic.High, "logicAmps"));
        return true;
    }

    private bool Motor(ElectricPart part)
    {
        var all = _nets.PinsOf(part);
        var (plus, minus) = (OneSet(part, "plus"), OneSet(part, "minus"));
        if (plus is null && minus is null && all.Count == 2)
            (plus, minus) = (all[0], all[1]);
        if (plus is null || minus is null)
            return false;
        var bridge = Bridge(plus, minus);
        var onDriver = new[] { plus, minus }.Select(DriverPins).ToList();
        if (bridge is null && onDriver.Any(pins => pins.Count > 0))
        {
            Opaque.AddRange(onDriver.SelectMany(pins => pins).Select(pin => pin.Part).Distinct());
            return false;
        }

        if (bridge is not null && _nets.Net(bridge.OutA.Index) != _nets.Net(plus.Index))
            (plus, minus) = (minus, plus);
        var sheet = part.Sheet;
        // One name can hold several versions with other currents (case DAT-104), so a sheet with no exact model proves nothing.
        if (!sheet.HasExactModel)
            Doubts.Add((plus, sheet.Input("reference")));
        var (needed, accepted) = (sheet.Number("voltsLow").High, sheet.Number("voltsHigh").Low);
        List<ElectricInput> missing = [.. needed is null ? new[] { sheet.Input("voltsLow") } : [], .. accepted is null ? new[] { sheet.Input("voltsHigh") } : []];
        // A blocked motor is a resistance. The sheet gives its current at one voltage or more.
        var blocked = sheet.Conditions("stallAmps").Select(condition => (Volts: MechanicsValues.VoltsOf(condition), Amps: sheet.Number("stallAmps", condition))).ToList();
        var isKnown = blocked.Count > 0 && blocked.All(one => one is { Volts: > 0, Amps: { Low: > 0, High: not null } });
        Loads.Add(new(part, plus, minus, isKnown ? LoadKind.Ohm : LoadKind.Amps, isKnown ? HighSpread * blocked.Max(one => one.Volts!.Value / one.Amps.Low!.Value) : 0,
            isKnown ? LowSpread * blocked.Min(one => one.Volts!.Value / one.Amps.High!.Value) : null, "stallAmps", needed, accepted, missing) { Bridge = bridge });
        return true;
    }

    private IReadOnlyList<PartPin> DriverPins(PartPin motor)
        => [.. _nets.Pins.Where(pin => pin.Part.Kind == "driver" && pin.Pin.Role == "motorOut" && _nets.ConnectedPins.Contains(pin.Index) && _nets.Net(pin.Index) == _nets.Net(motor.Index))];

    // The two pins of one driver that hold this motor. A pin that two motors use in two pairs, or a driver that has no sure plus pin, gives none.
    private MotorBridge? Bridge(PartPin plus, PartPin minus)
    {
        if (DriverPins(plus) is not [var a] || DriverPins(minus) is not [var b] || !ReferenceEquals(a.Part, b.Part) || a.Index == b.Index)
            return null;
        if (Bridges.FirstOrDefault(bridge => new[] { bridge.OutA.Index, bridge.OutB.Index }.Intersect([a.Index, b.Index]).Any()) is { } before)
            return new[] { before.OutA.Index, before.OutB.Index }.Except([a.Index, b.Index]).Any() ? null : before;
        var links = a.Part.Sheet.Parts.Links;
        var feeds = Inputs(a.Part).Where(input => InnerSet(input).Any(pin => links.Any(link => (link.FromPin, link.ToPin) == (pin.Pin.Id, a.Pin.Id) || (link.FromPin, link.ToPin) == (a.Pin.Id, pin.Pin.Id)))).ToList();
        if (feeds.Count == 0)
            feeds = [.. Inputs(a.Part)];
        if (feeds is not [var feed] || Minus(a.Part) is not { } ground)
            return null;
        MotorBridge made = new(a.Part, feed, ground, a, b, a.Part.Sheet.Number("ohmPath").High, a.Part.Sheet.Number("ampsLong").Low);
        Bridges.Add(made);
        return made;
    }

    private PowerLoad Load(ElectricPart part, PartPin plus, PartPin minus, LoadKind kind, double least, double? most, string key)
    {
        var (needed, accepted) = (Needed(part, plus), InnerSet(plus).Select(pin => part.Sheet.OfPin(pin.Pin, pin.Pin.VoltsMax)).Where(volts => volts is not null).Min());
        List<ElectricInput> missing = [.. needed is null ? new[] { part.Sheet.Input("voltsMin") } : [], .. accepted is null ? new[] { part.Sheet.Input("voltsMax") } : []];
        return new(part, plus, minus, kind, least, most, key, needed, accepted, missing);
    }

    private double? Needed(ElectricPart part, PartPin plus) => InnerSet(plus).Select(pin => part.Sheet.OfPin(pin.Pin, pin.Pin.VoltsMin)).Where(volts => volts is not null).Max();

    // The connected plus pins of a part, one for each set that its links join. A plus pin with a wire comes before a pin that only gives the power on.
    private IReadOnlyList<PartPin> Inputs(ElectricPart part)
        => FirstOfEachSet(_nets.PinsOf(part, "plus").Where(pin => InnerSet(pin).Any(one => _nets.ConnectedPins.Contains(one.Index))));

    // The connected pins that give power from inside the part. A pin that a link joins to a plus pin only gives on what comes in.
    private IReadOnlyList<PartPin> Outputs(ElectricPart part)
        => FirstOfEachSet(_nets.PinsOf(part, "plusOut").Where(pin => _nets.ConnectedPins.Contains(pin.Index) && !GivesOn(pin)));

    // A link of the sheet joins the pin to a plus pin.
    public bool GivesOn(PartPin pin) => InnerSet(pin).Any(one => one.Pin.Role == "plus");

    // A minus pin with a wire comes before a free one.
    private PartPin? Minus(ElectricPart part) => _nets.PinsOf(part, "minus").OrderBy(pin => _nets.ConnectedPins.Contains(pin.Index) ? 0 : 1).FirstOrDefault();

    private PartPin? OneSet(ElectricPart part, string role) => FirstOfEachSet(_nets.PinsOf(part, role)) is [var only] ? only : null;

    private IReadOnlyList<PartPin> FirstOfEachSet(IEnumerable<PartPin> pins)
        => [.. pins.OrderBy(pin => _nets.ConnectedPins.Contains(pin.Index) ? 0 : 1).DistinctBy(pin => InnerSet(pin).Min(one => one.Index)).OrderBy(pin => pin.Index)];

    // The pins of the same part that are joined to this one inside it.
    private IReadOnlyList<PartPin> InnerSet(PartPin pin)
    {
        HashSet<int> found = [pin.Index];
        var pins = _nets.PinsOf(pin.Part);
        for (var before = 0; before < found.Count;)
        {
            before = found.Count;
            foreach (var link in _nets.Links.Where(link => ReferenceEquals(link.Part, pin.Part) && (found.Contains(link.A.Index) || found.Contains(link.B.Index))))
                found.UnionWith([link.A.Index, link.B.Index]);
            found.UnionWith([.. pins.Where(one => found.Any(other => _nets.OnePin.Root(other) == _nets.OnePin.Root(one.Index))).Select(one => one.Index)]);
        }

        return [.. pins.Where(one => found.Contains(one.Index))];
    }

    private static SheetNumber Sides(SheetNumber low, SheetNumber high) => new(low.Low, high.High, false);
}
