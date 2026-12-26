using System.Globalization;
using Design.Core.Queries;
using Design.Electric;
using Design.Values;

namespace Design.Core.Wiring;

// The words of the signals: who speaks to whom, the levels with the rise of the minus, and the addresses (docs/design/sheets/electronique.md, sections 4.1 and 4.11).
// A pin that is an input and an output is an input when another pin of the net is an output only.
internal sealed class SignalCheck
{
    private static readonly string[] Outputs = ["digitalOut", "pwmOut", "uartTx"];
    private static readonly string[] Buses = ["sda", "scl", "servoBus"];
    private static readonly string[] Signals = [.. Outputs, "digitalIn", "digitalBoth", "analogIn", "uartRx", .. Buses];

    private readonly ElectricNets _nets;
    private readonly PowerCheck _power;
    private readonly ElectricLines _lines;

    // The nets when each switch is open.
    private readonly PinSets _open;

    public SignalCheck(ElectricNets nets, PowerCheck power, ElectricLines lines)
    {
        (_nets, _power, _lines, _open) = (nets, power, lines, new(nets.Pins.Count));
        foreach (var pin in nets.Pins)
            _open.Join(pin.Index, nets.OnePin.Root(pin.Index));
        foreach (var wire in nets.Wired)
            _open.Join(wire.A.Index, wire.B.Index);
        foreach (var link in nets.Links.Where(link => link.Part.Kind != "switch"))
            _open.Join(link.A.Index, link.B.Index);
    }

    public void Check()
    {
        foreach (var net in _nets.Pins.Where(pin => _nets.ConnectedPins.Contains(pin.Index)).GroupBy(pin => _nets.Net(pin.Index)))
        {
            List<PartPin> pins = [.. net.Where(pin => Signals.Contains(pin.Pin.Role))];
            if (pins.Count == 0)
                continue;
            if (net.FirstOrDefault(pin => pin.Part.IsMotor && !Signals.Contains(pin.Pin.Role)) is { } motor && pins.FirstOrDefault(IsOutput) is { } driving && !IsMinus(net.Key))
                _lines.OfPart("motor-on-signal", Verdict.Refused, driving.Part, driving, default, [new("motor", motor.Part.Id)]);
            if (_power.Parts.Sources.Any(source => _nets.Net(source.Plus.Index) == net.Key || _nets.Net(source.Minus.Index) == net.Key))
                OnPower(net.Key, pins);
            else
                Signal(net.Key, pins);
        }

        foreach (var part in _nets.Parts)
            PinCurrents(part);
    }

    // A part that takes its power from an output of a card. What the outputs give together has a limit too, and an output with another thing on it has a current that no
    // sheet gives, so the word is then not good.
    private void PinCurrents(ElectricPart part)
    {
        // The most and the least that the parts take: "refused" needs the least.
        List<(double Most, double Least)> known = [];
        List<ElectricInput> missing = [];
        var words = new List<Verdict>();
        void Compare(IEnumerable<(double Most, double Least)> amps, double limit)
        {
            Verdict Word(IEnumerable<double> all) => global::Design.Electric.Signals.PinCurrents([.. all], limit, limit);
            var most = Word(amps.Select(one => one.Most));
            words.Add(most == Verdict.Refused && Word(amps.Select(one => one.Least)) != Verdict.Refused ? Verdict.Depends : most);
        }

        // Another plus pin of the same part can give its current.
        bool IsShared(ElectricPart taker) => _nets.PinsOf(taker).Count(pin => pin.Pin.Role == "plus" && _nets.ConnectedPins.Contains(pin.Index)) > 1;

        List<PartPin> outputs = [.. _nets.PinsOf(part).Where(pin => IsOutput(pin) && _nets.ConnectedPins.Contains(pin.Index))];
        if (!outputs.Any(output => Fed(output).Any()))
            return;
        foreach (var output in outputs)
        {
            var takers = Fed(output).ToList();
            var numbers = takers.Select(taker => taker.Sheet.Number("amps")).ToList();
            known.Add((numbers.Sum(one => one.High ?? 0), takers.Sum(taker => IsShared(taker) ? 0 : taker.Sheet.Number("amps").Low ?? 0)));
            if (part.Sheet.OfPin(output.Pin, output.Pin.AmpsMax) is { } limit)
                Compare([known[^1]], limit);
            else
                missing.Add(Input(output));
            // What a part gives further is not in its own current.
            missing.AddRange(takers.SelectMany(taker => _nets.PinsOf(taker)).Where(pin => pin.Pin.Role != "plus" && pin.Pin.Role != "minus" && (pin.Pin.Role == "plusOut" || IsOutput(pin) && Fed(pin).Any()) && _nets.ConnectedPins.Contains(pin.Index)).Select(Input));
            missing.AddRange(takers.Where(taker => taker.Sheet.Number("amps").High is null).Select(taker => taker.Sheet.Input("amps")));
            if (_nets.Pins.Any(pin => pin != output && _nets.Net(pin.Index) == _nets.Net(output.Index) && pin.Pin.Role != "plus"))
                missing.Add(Input(output));
        }

        var all = outputs.Select(output => part.Sheet.OfPin(output.Pin, output.Pin.AmpsMaxAll)).Min();
        if (all is { } most)
            Compare(known, most);
        else
            missing.Add(part.Sheet.Input("ampsMaxAll"));
        // A sheet knows what is supposed only after its number was read.
        List<ElectricInput> supposed = [.. part.Sheet.Supposed.Where(outputs.Select(Input).Contains), .. outputs.SelectMany(Fed).SelectMany(taker => taker.Sheet.Supposed.Where(one => one == taker.Sheet.Input("amps")))];
        var word = words.Contains(Verdict.Refused) ? Verdict.Refused : missing.Count > 0 ? Verdict.NotVerified : supposed.Count > 0 ? Verdicts.Worst([Verdict.Depends, .. words]) : Verdicts.Worst(words);
        _lines.OfPart("pin-currents", word, part, null, new("A", known.Sum(one => one.Most), High: all), missing.Count > 0 ? missing : supposed);
    }

    // The parts whose plus is on this output.
    private IEnumerable<ElectricPart> Fed(PartPin output)
        => _nets.Pins.Where(pin => pin.Pin.Role == "plus" && _nets.Net(pin.Index) == _nets.Net(output.Index)).Select(pin => pin.Part).DistinctBy(part => part.Id);

    private static bool IsOutput(PartPin pin) => Outputs.Contains(pin.Pin.Role) || pin.Pin.Role == "digitalBoth";

    private static bool IsBus(PartPin pin) => Buses.Contains(pin.Pin.Role);

    private static ElectricInput Input(PartPin pin) => pin.Part.Sheet.Input(ElectricSheet.OfPin(pin.Pin));

    private bool IsMinus(int net) => _power.Parts.Sources.Any(source => _nets.Net(source.Minus.Index) == net);

    // A pin on the net of a source: an input reads one constant level or a switch, and an output fights with the source.
    private void OnPower(int net, List<PartPin> pins)
    {
        var volts = _power.Parts.Sources.Where(source => _nets.Net(source.Plus.Index) == net).Select(source => source.Volts.High ?? double.NaN).ToList();
        foreach (var pin in pins)
        {
            if (Outputs.Contains(pin.Pin.Role) || IsBus(pin))
            {
                _lines.OfPart("signal-voltage", Verdict.Refused, pin.Part, pin, new(null, Situation: "on-power"));
                continue;
            }

            var limit = pin.Part.Sheet.OfPin(pin.Pin, pin.Pin.VoltsMax);
            if (volts.Count == 0)
            {
                // The rise of the minus of the part puts a pin on the minus of the source below the minus of the part.
                var least = pin.Part.Sheet.OfPin(pin.Pin, pin.Pin.VoltsMin);
                Level("signal-voltage", pin, pin, new("V", 0, least, limit), rise => Pin(0, 0, least, limit ?? double.MaxValue, rise), least is null, rise => -least - rise, volts: true);
            }
            else
            {
                double? highest = volts.Any(double.IsNaN) ? null : volts.Max();
                // The lowest voltage here is the one of the minus, which each input holds.
                Level("signal-voltage", pin, pin, new("V", highest, High: limit), rise => global::Design.Electric.Signals.PinVoltage(highest, highest, 0, limit, rise), highest is null || limit is null,
                    rise => limit - highest - rise, volts: true);
            }

            var isSwitched = _nets.Pins.Where(one => _open.Root(one.Index) == _open.Root(pin.Index)).All(one => !_power.Parts.Sources.Any(source => source.Plus == one || source.Minus == one));
            if (isSwitched)
                PullUp(pin, pins.Where(one => _open.Root(one.Index) == _open.Root(pin.Index)));
        }
    }

    private void Signal(int net, List<PartPin> pins)
    {
        var parts = pins.Select(pin => pin.Part).DistinctBy(part => part.Id).ToList();
        CommonMinus(pins[0], parts);
        var buses = pins.Where(IsBus).ToList();
        if (buses.Any(pin => pin.Pin.Role == "sda") && buses.Any(pin => pin.Pin.Role == "scl"))
            _lines.OfPart("bus-crossed", Verdict.Refused, buses[0].Part, buses[0]);
        List<PartPin> sure = [.. pins.Where(pin => Outputs.Contains(pin.Pin.Role))];
        if (sure.Count > 1 || sure.Count > 0 && buses.Count > 0)
            _lines.OfPart("two-outputs", Verdict.Refused, sure[0].Part, sure[0], default, pins.Where(pin => pin != sure[0] && (sure.Contains(pin) || IsBus(pin))).Select(Input));

        List<PartPin> outputs = [.. sure.Count > 0 ? sure : pins.Where(pin => pin.Pin.Role == "digitalBoth"), .. buses];
        foreach (var input in pins.Where(pin => !Outputs.Contains(pin.Pin.Role)))
        {
            var from = outputs.Where(output => output != input && (!IsBus(input) || IsBus(output) || sure.Count > 0)).ToList();
            if (from.Count == 0)
                _lines.OfPart("signal-level", Verdict.NotVerified, input.Part, input, new(null, Situation: _power.IsOpaque(net) ? "no-model" : "no-output"));
            foreach (var output in from)
                Between(output, input);
        }

        if (outputs.Count > 0 && pins.Count == 1)
            _lines.OfPart("signal-level", Verdict.NotVerified, pins[0].Part, pins[0], new(null, Situation: "no-input"));
        foreach (var role in Buses)
        {
            var bus = buses.Where(pin => pin.Pin.Role == role).ToList();
            if (bus.Count == 0)
                continue;
            if (role != "servoBus")
                PullUp(bus[0], pins);
            if (role != "scl")
                Addresses(bus);
        }

        foreach (var input in pins.Where(pin => !IsOutput(pin) && !IsBus(pin) && buses.Count == 0 && outputs.All(output => _open.Root(output.Index) != _open.Root(pin.Index))
                     && _nets.Links.Any(link => link.Part.Kind == "switch" && _nets.Net(link.A.Index) == net)))
            PullUp(input, pins.Where(one => _open.Root(one.Index) == _open.Root(input.Index)));
    }

    private void CommonMinus(PartPin first, List<ElectricPart> parts)
    {
        if (parts.Count < 2)
            return;
        var minus = parts.Select(part => (Part: part, Nets: _nets.PinsOf(part, "minus").Select(pin => _nets.Net(pin.Index)).Distinct().ToList())).ToList();
        foreach (var (part, nets) in minus.Skip(1))
        {
            var before = minus[0].Nets;
            var word = nets.Count == 0 || before.Count == 0 ? Verdict.NotVerified
                : nets.Intersect(before).Any() ? Verdict.Good
                : nets.Concat(before).Any(_power.IsOpaque) ? Verdict.NotVerified : Verdict.Refused;
            _lines.OfPart("no-common-minus", word, part, null, default, word == Verdict.Good ? [] : [new("minus", first.Part.Id)]);
        }
    }

    // A pin holds the voltage of its own minus. Below it, only its sheet says what it holds.
    private static Verdict Pin(double? lowest, double? highest, double? least, double? limit, double rise)
        => global::Design.Electric.Signals.PinVoltage(lowest, highest, least ?? (rise == 0 ? 0 : null), limit, rise);

    // One output and one input: the low level, the high level, and the voltage that the input holds.
    private void Between(PartPin output, PartPin input)
    {
        var (from, to) = (output.Part.Sheet, input.Part.Sheet);
        double? Out(string? number) => from.OfPin(output.Pin, number);
        double? In(string? number) => to.OfPin(input.Pin, number);
        var (highest, limit) = (Out(output.Pin.VoltsMax), In(input.Pin.VoltsMax));
        var (lowest, least) = (Math.Min(0, Out(output.Pin.VoltsMin) ?? 0), In(input.Pin.VoltsMin));
        Level("signal-voltage", output, input, new("V", highest, least, limit), rise => Pin(lowest, highest, least, limit, rise), highest is null || limit is null || least is null,
            rise => limit - highest is { } above && lowest - least is { } below ? Math.Min(above, below) - rise : null, volts: true);
        if (input.Pin.Role == "analogIn")
            return;
        var (lowOut, lowIn, highOut, highIn) = (Out(output.Pin.LowOutMax), In(input.Pin.LowInMax), Out(output.Pin.HighOutMin), In(input.Pin.HighInMin));
        Level("signal-level", output, input, new("V", lowOut, High: lowIn, Situation: "low"), rise => global::Design.Electric.Signals.LowLevel(lowOut, lowIn, rise), lowOut is null || lowIn is null,
            rise => lowIn - lowOut - rise, volts: false);
        Level("signal-level", output, input, new("V", highOut, highIn, Situation: "high"), rise => global::Design.Electric.Signals.HighLevel(highOut, highIn, rise), highOut is null || highIn is null,
            rise => highOut - highIn - rise, volts: false);
    }

    // The highest voltage of an output is no proof that it comes, so a voltage above the limit depends on the output. A voltage of a source is one.
    private void Level(string kind, PartPin output, PartPin input, LineNumbers numbers, Func<double, Verdict> word, bool isUnknown, Func<double, double?> margin, bool volts)
    {
        var unknown = isUnknown ? [Input(output), Input(input)] : Array.Empty<ElectricInput>();
        Judged Of(double rise) => word(rise) is var found && found == Verdict.Good ? new(found, []) : new(found, unknown);
        var isSame = output == input;
        var net = _nets.Net(input.Index);
        var isOnMinus = isSame && _power.Parts.Sources.All(source => _nets.Net(source.Plus.Index) != net);
        var (island, a, b) = isOnMinus ? (IslandOf(net), input, _nets.PinsOf(input.Part, "minus").FirstOrDefault(pin => _nets.Net(pin.Index) == net))
            : isSame ? Ground(output.Part, SourceOf(output)) : Ground(output.Part, input.Part);
        Judged judged;
        if (a is not null && b is not null && _nets.OnePin.Root(a.Index) == _nets.OnePin.Root(b.Index))
        {
            judged = Of(0);
        }
        else if (island is null || a is null || b is null || island.Island.Rise(island.Island.At(0), a, b) is not { } rise)
        {
            judged = new(word(0) == Verdict.Refused ? Verdict.Refused : Verdict.NotVerified, [.. unknown, new("minus", input.Part.Id)]);
        }
        else
        {
            judged = island.Capped(island.Island.Unknown(Of(rise), at => margin(island.Island.Rise(at, a, b) ?? double.NaN) is { } left && !double.IsNaN(left) ? left : null));
        }

        if (volts && judged.Word == Verdict.Refused && (!isSame || isOnMinus))
            judged = judged with { Word = Verdict.Depends };
        if (_power.IsOpaque(net))
            judged = judged.AtMost(Verdict.NotVerified, _power.Parts.Opaque.Distinct().Where(part => _nets.PinsOf(part).Any(pin => _nets.Net(pin.Index) == net)).Select(part => new ElectricInput("model", part.Id)));
        foreach (var pin in new[] { output, input }.Distinct())
            judged = judged.AtMost(Verdict.Depends, pin.Part.Sheet.Supposed.Where(one => one == Input(pin)));
        _lines.OfPart(kind, judged.Word, input.Part, input, numbers with { Limit = judged.Limit, LimitOf = judged.LimitOf }, isSame ? judged.Inputs : [.. judged.Inputs, Input(output)]);
    }

    private ElectricPart SourceOf(PartPin pin) => _power.Parts.Sources.First(source => _nets.Net(source.Plus.Index) == _nets.Net(pin.Index)).Part;

    private SolvedIsland? IslandOf(int minus) => _power.Islands.FirstOrDefault(island => island.Island.Sources.Any(source => _nets.Net(source.Minus.Index) == minus));

    // The minus pins of the two parts, and the solved circuit that holds the two.
    private (SolvedIsland? Island, PartPin? A, PartPin? B) Ground(ElectricPart one, ElectricPart other)
    {
        foreach (var a in _nets.PinsOf(one, "minus"))
        {
            if (_nets.PinsOf(other, "minus").FirstOrDefault(pin => _nets.Net(pin.Index) == _nets.Net(a.Index)) is { } b)
                return (IslandOf(_nets.Net(a.Index)), a, b);
        }

        return (null, null, null);
    }

    private void PullUp(PartPin pin, IEnumerable<PartPin> pins)
        => _lines.OfPart("pull-up", global::Design.Electric.Signals.PullUp(pins.Count(one => one.Part.Sheet.OfPin(one.Pin, one.Pin.PullUpOhm) is > 0)), pin.Part, pin);

    // Each part of a bus answers to its own address. The only card with no address asks the others.
    private void Addresses(List<PartPin> bus)
    {
        var parts = bus.DistinctBy(pin => pin.Part.Id).Select(pin => (Pin: pin, Address: pin.Part.Component.Settings.FirstOrDefault(setting => setting.Key == "address")?.Value
            ?? (pin.Part.Sheet.OfPin(pin.Pin, pin.Pin.AddressDefault) is null ? null : pin.Pin.AddressDefault))).ToList();
        var asking = parts.Where(one => one.Address is null && one.Pin.Part.Kind == "card").ToList();
        foreach (var (pin, address) in parts.Where(one => asking.Count != 1 || one != asking[0]))
        {
            if (address is null)
            {
                _lines.OfPart("same-address", Verdict.NotVerified, pin.Part, pin, default, [pin.Part.Sheet.Input("address")]);
                continue;
            }

            var others = parts.Where(one => one.Pin != pin && one.Address == address).ToList();
            var isSupposed = pin.Part.Sheet.Supposed.Contains(Input(pin));
            _lines.OfPart("same-address", global::Design.Electric.Signals.Addresses([.. others.Select(one => one.Address!).Append(address).Select(one => int.Parse(one, CultureInfo.InvariantCulture))])
                    is Verdict.Refused ? Verdict.Refused : isSupposed ? Verdict.Depends : Verdict.Good, pin.Part, pin, new(null, double.Parse(address, CultureInfo.InvariantCulture)),
                [.. others.Select(one => one.Pin.Part.Sheet.Input("address")), .. isSupposed ? new[] { Input(pin) } : []]);
            if (address != pin.Pin.AddressDefault && !pin.Pin.AddressChoices.Contains(address))
                _lines.OfPart("address-not-possible", pin.Pin.AddressChoices.Count > 0 ? Verdict.Refused : Verdict.NotVerified, pin.Part, pin, new(null, double.Parse(address, CultureInfo.InvariantCulture)),
                    [Input(pin)]);
        }
    }
}
