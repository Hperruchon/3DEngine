using System.Text.Json.Nodes;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Handlers;
using Design.Contracts.Wiring;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

// Rows S5.8 and S5.9 (TASK-1678, TASK-1679, EL-09): what the tool « Câbler » says of the parts and of the wires. The queries calculate off the thread of the frame,
// and again after each change of the project. No word of an older project shows. This class only puts their answers in words.
internal sealed class SessionComponents
{
    private (object Session, long Changes, object Lengths)? _key;
    private Task<Known?>? _knowing;
    private Task<Answers?>? _reading;
    private Known? _known, _shownOf;
    private Answers? _answers, _shownWith;
    private WiringTool.State? _shown;
    private long _restUntil;
    private bool _ended, _shownEnded, _answered;

    private sealed record Known(WiringStepsInfo Steps, IReadOnlyList<ComponentEntry> Parts, ElectricNetsInfo Nets, IReadOnlyList<LibrarySheet> Library, IReadOnlyList<DataSheetRecord> Sheets);

    // A check that gives no answer is null, and its word is « Pas vérifié ».
    private sealed record Answers(ElectricReport Report, IReadOnlyList<(Guid Part, string Connector, PlugAccessInfo? Check)> Plugs, IReadOnlyList<(WirePathInfo Path, WirePathCheckInfo? Check, WireMotionInfo? Motion)> Paths);

    // The person asks for the check again after it stopped.
    public void Again() => _key = null;

    // One time in each frame.
    public void Show(WiringTool tool, DocumentSession session, long changes, WindowTexts texts, Func<Guid, Vector4?> box)
    {
        ArgumentNullException.ThrowIfNull(tool);
        if (!tool.Open)
            return;
        Read(session, changes, tool.FreeLengths);
        if (_shown is null || !ReferenceEquals(_shownOf, _known) || !ReferenceEquals(_shownWith, _answers) || _shownEnded != _ended)
            (_shown, _shownOf, _shownWith, _shownEnded) = (StateOf(texts), _known, _answers, _ended);
        tool.Show(_shown, box);
    }

    private void Read(DocumentSession session, long changes, IReadOnlyDictionary<Guid, double> lengths)
    {
        if (_key != (session, changes, lengths) && _reading is not { IsCompleted: false } && Environment.TickCount64 >= Interlocked.Read(ref _restUntil))
        {
            _key = (session, changes, lengths);
            _knowing = Task.Run(async () =>
            {
                var parts = await Ask<ComponentsInfo>(new GetComponentsQuery()).ConfigureAwait(false);
                var nets = await Ask<ElectricNetsInfo>(new GetElectricNetsQuery()).ConfigureAwait(false);
                var library = await Ask<LibraryInfo>(new GetLibraryQuery()).ConfigureAwait(false);
                var sheets = await Ask<DataSheetsInfo>(new GetDataSheetsQuery()).ConfigureAwait(false);
                var steps = await Ask<WiringStepsInfo>(new GetWiringStepsQuery()).ConfigureAwait(false);
                return parts is null || nets is null || steps is null ? null : new Known(steps, parts.Components, nets, library?.Sheets ?? [], [.. (sheets?.Sheets ?? []).Select(sheet => sheet.Sheet)]);
            });
            _reading = Task.Run(async () =>
            {
                var time = Stopwatch.StartNew();
                var report = await Ask<ElectricReport>(new CheckElectricQuery()).ConfigureAwait(false);
                var parts = await Ask<ComponentsInfo>(new GetComponentsQuery()).ConfigureAwait(false);
                var paths = await Ask<WirePathsInfo>(new GetWirePathsQuery()).ConfigureAwait(false);
                if (report is null || parts is null || paths is null)
                    return null;
                var plugs = new List<(Guid, string, PlugAccessInfo?)>();
                foreach (var part in parts.Components.Where(part => part.LiveBodyId is not null))
                {
                    foreach (var connector in part.Parts.Connectors.Where(connector => connector.Plug is not null))
                        plugs.Add((part.Component.Id, connector.Id, await Ask<PlugAccessInfo>(new CheckPlugAccessQuery { ComponentId = part.Component.Id, ConnectorId = connector.Id }).ConfigureAwait(false)));
                }

                var ways = new List<(WirePathInfo, WirePathCheckInfo?, WireMotionInfo?)>();
                foreach (var path in paths.Paths)
                    ways.Add((path, await Ask<WirePathCheckInfo>(new CheckWirePathQuery { WirePathId = path.WirePathId }).ConfigureAwait(false), await Travel(path.WirePathId).ConfigureAwait(false)));
                // After a long check the next one waits as long, so a part that moves does not use a processor alone.
                Interlocked.Exchange(ref _restUntil, Environment.TickCount64 + Math.Min(time.ElapsedMilliseconds, 5000));
                return new Answers(report, plugs, ways);
            });
        }

        if (_knowing is { IsCompletedSuccessfully: true } known)
            _known = known.Result;
        _ended = _key == (session, changes, lengths) && _reading is { IsCompleted: true } && _knowing is { IsCompleted: true };
        _answers = _ended && _reading!.IsCompletedSuccessfully ? _reading.Result : null;
        _answered |= _answers is not null;
        _ = _ended ? (_reading!.Exception, _knowing!.Exception) : default;

        async Task<T?> Ask<T>(Query query)
            where T : class
            => (await session.Query<T>(query).ConfigureAwait(false)).Result;

        // The project refuses a typed length when the wire has not one moving section any more. Then the drawn length counts, and the answer says so.
        async Task<WireMotionInfo?> Travel(Guid path)
            => (lengths.TryGetValue(path, out var length) ? await Ask<WireMotionInfo>(new CheckWireMotionQuery { WirePathId = path, FreeLength = length }).ConfigureAwait(false) : null)
                ?? await Ask<WireMotionInfo>(new CheckWireMotionQuery { WirePathId = path }).ConfigureAwait(false);
    }

    private WiringTool.State StateOf(WindowTexts texts)
    {
        var known = _known;
        var words = Words(texts);
        var used = (known?.Nets.Connections ?? []).SelectMany(wire => new[] { (wire.ComponentA, wire.PinA), (wire.ComponentB, wire.PinB) }).ToHashSet();
        var parts = (known?.Parts ?? []).Select(PartOf).ToList();
        var wires = (known?.Nets.Connections ?? []).Select(WireOf).ToList();
        var (guide, first) = Guide();
        var notice = known is null ? null : new WiringNotice(texts, known.Steps, string.Empty);
        return new(!_ended, _ended && _answers is null, !_ended && _answered, guide, first, parts, wires, Choices(kind => kind is not ("wire" or "cable")), Choices(kind => kind == "wire"), Choices(kind => kind == "cable"),
            [.. (known?.Steps.Steps ?? []).Select(step => new WiringTool.Stage(WiringNotice.Key(step), notice!.Title(step), notice.About(step)))])
        {
            Motions = (_answers?.Paths ?? []).Where(path => path.Motion is not null).ToDictionary(path => path.Path.WirePathId, path => path.Motion!),
        };

        string? Name(Guid id) => words.NameOf(id);

        WiringTool.Part PartOf(ComponentEntry entry)
        {
            var id = entry.Component.Id;
            var lines = Lines(id);
            var pins = entry.Parts.Pins.Select(pin => new WiringTool.Pin(pin.Id, NameOf(pin), pin.Role, words.Role(pin.Role), used.Contains((id, pin.Id)),
                !used.Contains((id, pin.Id)) && (pin.Role is "plus" or "minus" || lines.Any(line => line.Kind == "pin-not-connected" && line.Pin == pin.Id)), pin.ConnectorId)).ToList();
            var reasons = Sorted([.. lines.Select(line => words.Of(line, about: id)), .. (_answers?.Plugs ?? []).Where(plug => plug.Part == id).Select(plug => words.Plug(plug.Check, plug.Connector))]);
            return new(id, entry.Component.Name, words.Kind(entry.Kind), IsMotor(entry), entry.LiveBodyId, entry.LiveBodyId is null && entry.Parts.Shape.Count > 0,
                Worst(reasons), pins, lines.Where(line => line.Kind == "pin-order" && line.Verdict != Verdicts.Token(Verdict.Good)).SelectMany(line => line.Inputs).Select(input => input.Key.Split(' ')).FirstOrDefault(key => key[0] == "connector")?[^1], reasons);
        }

        // The word of a wire holds also what its two ends say, so a wire with the wrong end is never « Bon ».
        WiringTool.Wire WireOf(ConnectionRecord wire)
        {
            var ends = new[] { (Part: wire.ComponentA, Pin: wire.PinA), (Part: wire.ComponentB, Pin: wire.PinB) };
            var reasons = Sorted(
            [
                .. Lines(wire.Id).Concat(wire.CableId is { } cable ? Lines(cable) : []).Select(line => words.Of(line, about: wire.Id)),
                .. ends.SelectMany(end => Lines(end.Part).Where(line => Holds(line, end.Part, end.Pin)).Select(line => words.Of(line, Name(end.Part), end.Part))),
                .. (_answers?.Paths ?? []).Where(path => path.Path.ConnectionIds.Contains(wire.CableId ?? wire.Id)).SelectMany(path => words.Path(path.Check).Concat(words.Motion(path.Motion))).Select(reason => reason with { OnPath = true }),
            ]);
            return new(wire.Id, wire.Name ?? words.NameOf(wire.Id) ?? string.Empty, wire.ComponentA, wire.ComponentB, wire.Color, wire.LengthMillimetres is { } length ? FitCard.With(texts.Get("wiring.mm"), WindowTexts.Number(length)) : null,
                known?.Sheets.FirstOrDefault(sheet => sheet.Id == wire.WireSheetId)?.Name, Worst(reasons), reasons, wire.CableId, wire.WireSheetId,
                _answers is null ? null : [.. ends.Select(PlugOf)]);
        }

        PlugSpot? PlugOf((Guid Part, string Pin) end)
            => known?.Parts.FirstOrDefault(entry => entry.Component.Id == end.Part)?.Parts.Pins.FirstOrDefault(pin => pin.Id == end.Pin)?.ConnectorId is { } plug
                ? _answers!.Plugs.FirstOrDefault(entry => entry.Part == end.Part && entry.Connector == plug).Check?.Place : null;

        // A line about another signal pin says nothing of this wire. A line about the power or about the order of the pins does.
        bool Holds(ElectricLine line, Guid part, string pin) => line.Kind is not ("battery-time" or "motion" or "regulator-heat")
            && (line.Pin is null || line.Pin == pin || line.Kind == "pin-order" || (line.Kind is not ("pin-free" or "pin-not-connected") && RoleOf(part, line.Pin) is null or "plus" or "plusOut" or "minus" or "motorOut"));

        string? RoleOf(Guid part, string pin) => known?.Parts.FirstOrDefault(entry => entry.Component.Id == part)?.Parts.Pins.FirstOrDefault(found => found.Id == pin)?.Role;

        // What the person does next: a first part, a first wire, then the worst line.
        (string Text, Guid? First) Guide()
        {
            if (known is null)
                return (string.Empty, null);
            if (parts.Count == 0)
                return (texts.Get("wiring.empty"), null);
            if (wires.Count == 0)
                return (FitCard.With(texts.Get(parts.Count == 1 ? "wiring.one-part" : "wiring.no-wire"), parts.Count), null);
            if (_answers is not { } answers)
                return (string.Empty, null);
            var line = answers.Report.Lines.Where(line => line.Verdict != Verdicts.Token(Verdict.Good) && line.Subject is { } subject && Name(subject) is not null)
                .OrderBy(line => Rank(Verdicts.Of(line.Verdict))).ThenBy(line => line.Kind is "not-connected" or "pin-not-connected" ? 0 : 1).FirstOrDefault();
            return line is not null ? (words.Of(line, Name(line.Subject!.Value), line.Subject).Text, line.Subject)
                : (texts.Get(answers.Report.Verdict == Verdicts.Token(Verdict.Good) ? "wiring.all-good" : "wiring.not-counted"), null);
        }

        // The sheets of the project first, then those of the library that the project does not have.
        List<WiringTool.Choice> Choices(Func<string, bool> takes)
        {
            var own = (known?.Sheets ?? []).Where(sheet => sheet.Family == DataSheetRecord.Component && takes(KindOf(sheet.Text))).ToList();
            return
            [
                .. own.Select(sheet => new WiringTool.Choice(sheet.Name, Under(sheet.Text, "wiring.in-project"), sheet.Key, sheet.Id)),
                .. (known?.Library ?? []).Where(sheet => sheet.Family == DataSheetRecord.Component && takes(KindOf(sheet.Text)) && own.All(other => other.Key != sheet.Key))
                    .Select(sheet => new WiringTool.Choice(sheet.Name, Under(sheet.Text, "wiring.in-library"), sheet.Key, null)),
            ];

            string Under(string text, string place) => $"{words.Kind(KindOf(text))} · {texts.Get(place)}";
        }
    }

    // The words of the parts and of the wires that show now. The name of a cable is the name of its first wire.
    public WiringWords Words(WindowTexts texts)
    {
        var known = _known;
        return new(texts, Name, PinName);

        string? Name(Guid id) => known?.Parts.FirstOrDefault(part => part.Component.Id == id)?.Component.Name ?? (known?.Nets.Connections.FirstOrDefault(wire => wire.Id == id || wire.CableId == id) is { } wire
            ? FitCard.With(texts.Get("wiring.wire"), Name(wire.ComponentA), PinName(wire.ComponentA, wire.PinA), Name(wire.ComponentB), PinName(wire.ComponentB, wire.PinB)) : null);

        string PinName(Guid part, string pin) => known?.Parts.FirstOrDefault(entry => entry.Component.Id == part)?.Parts.Pins.FirstOrDefault(line => line.Id == pin) is { } found ? NameOf(found) : pin;
    }

    internal static bool IsMotor(ComponentEntry entry) => entry.MotorId is not null || entry.Kind is "motor" or "servo" or "stepper";

    internal static string KindOf(string sheet) => JsonNode.Parse(sheet)?["kind"]?.GetValue<string>() ?? string.Empty;

    private IEnumerable<ElectricLine> Lines(Guid subject) => (_answers?.Report.Lines ?? []).Where(line => line.Subject == subject);

    // No line is no proof, so the word is then « Pas vérifié ».
    private Verdict? Worst(IReadOnlyList<WiringTool.Reason> reasons)
        => _answers is null ? null : reasons.Count == 0 ? Verdict.NotVerified : Verdicts.Worst([.. reasons.Select(reason => reason.Word)]);

    private static List<WiringTool.Reason> Sorted(IReadOnlyList<WiringTool.Reason> reasons) => [.. reasons.DistinctBy(reason => reason.Text).OrderBy(reason => Rank(reason.Word))];

    internal static int Rank(Verdict word) => word switch { Verdict.Refused => 0, Verdict.NotVerified => 1, Verdict.Depends => 2, _ => 3 };

    private static string NameOf(SheetPin pin) => pin.Role switch { "plus" or "plusOut" when pin.Name is null => "+", "minus" when pin.Name is null => "-", _ => pin.Name ?? pin.Id };

    // The commands of an action, as one group. An empty list is an action whose part or wire is gone.
    public IReadOnlyList<Command> Commands(WiringAction action, Guid group, DocumentSession session, WindowTexts texts)
    {
        if (_known is not { } known)
            return [];
        var commands = new List<Command>();
        switch (action)
        {
            case AddPartAction add when SheetOf(add.Sheet, add.Key) is { } sheet:
                commands.Add(new AddComponentCommand { CommandId = Guid.NewGuid(), GroupId = group, ComponentName = Free(add), SheetId = sheet });
                break;
            case ConnectAction wire:
                commands.Add(new ConnectPinsCommand
                {
                    CommandId = wire.Id, GroupId = group, ComponentA = wire.A, PinA = wire.PinA, ComponentB = wire.B, PinB = wire.PinB, WireSheetId = SheetOf(wire.Sheet, wire.Key),
                    LengthMillimetres = wire.Length?.ToString(CultureInfo.InvariantCulture), Color = wire.Color,
                });
                commands.Sort((a, b) => (a is ConnectPinsCommand).CompareTo(b is ConnectPinsCommand));
                break;
            case ConnectCableAction cable when known.Sheets.Any(sheet => sheet.Id == cable.Sheet) || cable.Sheet is null:
                commands.Add(new ConnectPlugsCommand
                {
                    CommandId = cable.Id, GroupId = group, ComponentA = cable.A, ConnectorA = cable.PlugA, ComponentB = cable.B, ConnectorB = cable.PlugB, CableSheetId = SheetOf(cable.Sheet, cable.Key) ?? Guid.Empty,
                    LengthMillimetres = cable.Length?.ToString(CultureInfo.InvariantCulture),
                });
                commands.Sort((a, b) => (a is ConnectPlugsCommand).CompareTo(b is ConnectPlugsCommand));
                break;
            case WireLengthAction length when known.Nets.Connections.FirstOrDefault(wire => wire.Id == length.Wire) is { } now:
                commands.Add(new SetConnectionCommand
                {
                    CommandId = Guid.NewGuid(), GroupId = group, ConnectionId = now.CableId ?? now.Id, Carrier = now.Carrier, WireSheetId = now.WireSheetId, ConnectionName = now.Name, Color = now.Color,
                    LengthMillimetres = length.Length.ToString(CultureInfo.InvariantCulture),
                });
                break;
            case WirePathAction path when known.Nets.Connections.FirstOrDefault(wire => wire.Id == path.Wire) is { } drawn:
                var name = drawn.CableId ?? drawn.Id;
                var old = Task.Run(() => session.Query<WirePathsInfo>(new GetWirePathsQuery())).GetAwaiter().GetResult().Result?.Paths.FirstOrDefault(line => line.ConnectionIds.Contains(name));
                if (path.Points.Length > 0)
                    commands.Add(new SetWirePathCommand
                    {
                        CommandId = Guid.NewGuid(), GroupId = group, ConnectionIds = string.Join(',', old?.ConnectionIds ?? [name]), Points = path.Points,
                        BendRadius = old?.BendRadiusFrom == "typed" ? old.BendRadius?.ToString(CultureInfo.InvariantCulture) : null, Slack = old?.Slack.ToString(CultureInfo.InvariantCulture),
                    });
                else if (old is not null)
                    commands.Add(new RemoveWirePathCommand { CommandId = Guid.NewGuid(), GroupId = group, WirePathId = old.WirePathId });
                break;
            case DisconnectAction cut:
                commands.Add(new DisconnectPinsCommand { CommandId = Guid.NewGuid(), GroupId = group, ConnectionId = known.Nets.Connections.FirstOrDefault(wire => wire.Id == cut.Wire)?.CableId ?? cut.Wire });
                break;
            case RemovePartAction remove:
                commands.AddRange(known.Nets.Connections.Where(wire => wire.ComponentA == remove.Part || wire.ComponentB == remove.Part).Select(wire => wire.CableId ?? wire.Id).Distinct()
                    .Select(wire => new DisconnectPinsCommand { CommandId = Guid.NewGuid(), GroupId = group, ConnectionId = wire }));
                commands.Add(new RemoveComponentCommand { CommandId = Guid.NewGuid(), GroupId = group, ComponentId = remove.Part });
                break;
            case ConfirmOrderAction seen:
                commands.Add(new ConfirmPinOrderCommand { CommandId = Guid.NewGuid(), GroupId = group, OwnerId = seen.Part, ConnectorId = seen.Connector, Method = seen.Method, Date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) });
                break;
            case PlacePartAction place:
                var steps = Task.Run(() => session.Query<ComponentBodyStepsInfo>(new GetComponentBodyStepsQuery { ComponentId = place.Part })).GetAwaiter().GetResult().Result?.Steps ?? [];
                var handlers = steps.Count == 0 ? [] : HandlerCatalog.CommandHandlers();
                commands.AddRange(steps.Select(step => handlers.First(handler => handler.CommandName == step.Name && handler.SchemaVersion == step.SchemaVersion).Create(new CommandInput(step.Parameters, step.CommandId, null)) with { GroupId = group }));
                break;
            default:
                break;
        }

        return commands;

        // The project first gets the sheet of the library when it has none.
        Guid? SheetOf(Guid? own, string? key)
        {
            if (own is not null || known.Library.FirstOrDefault(sheet => sheet.Family == DataSheetRecord.Component && sheet.Key == key) is not { } library)
                return own;
            commands.Add(new AddDataSheetCommand { CommandId = Guid.NewGuid(), GroupId = group, Sheet = library.Text });
            return commands[^1].CommandId;
        }

        // The name is short, because each wire shows it: « Batterie », then « Batterie 2 ».
        string Free(AddPartAction add)
        {
            var text = add.Sheet is { } own ? known.Sheets.First(sheet => sheet.Id == own).Text : known.Library.First(sheet => sheet.Key == add.Key && sheet.Family == DataSheetRecord.Component).Text;
            var name = new WiringWords(texts, _ => null).Kind(KindOf(text));
            return Enumerable.Range(1, known.Parts.Count + 1).Select(i => i == 1 ? name : $"{name} {i}").First(text => known.Parts.All(part => part.Component.Name != text));
        }
    }
}
