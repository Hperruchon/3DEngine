using System.Globalization;
using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Wiring;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

// Row S5.10 (TASK-1681, sheet electronique.md 5): « Corriger », on request only. Three kinds of correction run in this order on a copy of the project: the next thicker wire,
// one wire for each motor, and another fuse. One stays when it takes away a "refused" or an "it depends" of the part or of the wire, and when the whole wiring gets no other
// "refused" and no other "not verified". So a correction never hides a problem behind a missing number.
internal sealed class WiringFixes : IDisposable
{
    private readonly CopyTrial<Guid, Found> _trial = new();
    private Guid? _subject;

    // Name and About are the keys of the texts, and Sheet and Part are the names in them.
    private sealed record Fix(string Name, string Sheet, string About, string Part, Func<Guid, List<Command>> Make);

    private sealed record Kept(Fix Fix, ElectricLine Before, ElectricLine? After, string Count, int CountBefore, int CountAfter);

    private sealed record Found(IReadOnlyList<Kept> Fixes);

    // One line of a check that is not good. Line is null for the way of a wire in the machine.
    private sealed record Fault((string Kind, Guid? Subject, string? Pin) Key, Verdict Word, ElectricLine? Line);

    private sealed record Option(string Name, Guid? Own, string Text, double Size);

    // One time in each frame.
    public void Follow(WiringTool tool, ISessionHost host, long version, WindowTexts texts, WiringWords words)
    {
        if (tool.Fixing is not { } subject)
        {
            if (_subject is not null)
                _trial.End();
            _subject = null;
            return;
        }

        _subject = subject;
        _trial.Follow(host, version, subject, (copy, stop) => Look(copy, subject, stop));
        var waits = _trial.Waits(subject, "wiring.fix.no-copy");
        tool.ShowFixes(waits, waits is not null ? [] : [.. _trial.Answer!.Fixes.Select(kept => new WiringTool.Fix(
            FitCard.With(texts.Get(kept.Fix.Name), kept.Fix.Sheet), FitCard.With(texts.Get(kept.Fix.About), kept.Fix.Part),
            Said("wiring.fix.before", kept.Before),
            kept.After is { } after ? Said("wiring.fix.after", after) : new(texts.Get("wiring.fix.gone"), Verdict.Good),
            FitCard.With(texts.Get(kept.Count), kept.CountBefore, kept.CountAfter)))]);

        WiringTool.Reason Said(string key, ElectricLine line)
        {
            var reason = words.Of(line, line.Subject is { } at && at != subject ? words.NameOf(at) : null, line.Subject);
            return reason with { Text = FitCard.With(texts.Get(key), reason.Text) };
        }
    }

    // The commands of a correction that shows now, as one group.
    public IReadOnlyList<Command> Commands(int number, Guid group)
        => _subject is { } subject && _trial.Settled && _trial.Fresh(subject) && _trial.Answer is { } found && number < found.Fixes.Count ? found.Fixes[number].Fix.Make(group) : [];

    public void Dispose() => _trial.Dispose();

    private static async Task<Found> Look(DocumentSession copy, Guid subject, CancellationToken stop)
    {
        var parts = (await Ask<ComponentsInfo>(copy, new GetComponentsQuery()).ConfigureAwait(false)).Components;
        var wires = (await Ask<ElectricNetsInfo>(copy, new GetElectricNetsQuery()).ConfigureAwait(false)).Connections;
        var sheets = (await Ask<DataSheetsInfo>(copy, new GetDataSheetsQuery()).ConfigureAwait(false)).Sheets;
        var library = (await Ask<LibraryInfo>(copy, new GetLibraryQuery()).ConfigureAwait(false)).Sheets;
        var paths = (await Ask<WirePathsInfo>(copy, new GetWirePathsQuery()).ConfigureAwait(false)).Paths;
        var before = await Faults(copy).ConfigureAwait(false);
        var wire = wires.FirstOrDefault(one => one.Id == subject);
        var targets = before.Where(fault => fault is { Word: Verdict.Refused or Verdict.Depends, Line: not null, Key.Subject: { } at } && (at == subject || at == wire?.CableId || at == wire?.ComponentA || at == wire?.ComponentB))
            .OrderBy(fault => SessionComponents.Rank(fault.Word)).ToList();
        List<Kept> kept = [];
        foreach (var kind in targets.Count == 0 ? [] : (IEnumerable<Fix>[])[Thicker(), Each(), Fuses()])
        {
            Kept? second = null;
            foreach (var fix in kind)
            {
                stop.ThrowIfCancellationRequested();
                var outcome = await copy.ApplyGroup(fix.Make(Guid.NewGuid()), null, CancellationToken.None).ConfigureAwait(false);
                if (outcome.FailedIndex is not null || outcome.Stale)
                    continue;
                var after = await Faults(copy).ConfigureAwait(false);
                if ((await copy.Apply(new UndoCommand { CommandId = Guid.NewGuid() }, CancellationToken.None).ConfigureAwait(false)).Status != CommandStatus.Applied)
                    throw new InvalidOperationException("The copy did not take the correction back.");
                if (Better(targets, before, after) is not { } target)
                    continue;
                var isRefused = target.Word == Verdict.Refused;
                Kept found = new(fix, target.Line!, after.Where(fault => fault.Key == target.Key).MinBy(fault => SessionComponents.Rank(fault.Word))?.Line,
                    isRefused ? "wiring.fix.count" : "wiring.fix.count-depends", Count(before, target.Word), Count(after, target.Word));
                second ??= found;
                if (!isRefused)
                    continue;
                second = found;
                break;
            }

            if (second is not null)
                kept.Add(second);
        }

        return new(kept);

        // The wires that carry the problem: the wire and each refused one with the same sheet, or the power wires of the part.
        IEnumerable<Fix> Thicker()
        {
            var options = Options("wire", "coreMm2");
            var refused = before.Where(fault => fault.Word == Verdict.Refused).Select(fault => fault.Key.Subject).ToHashSet();
            var changed = wires.Where(one => one is { Carrier: ConnectionRecord.Wire, CableId: null } && options.Any(option => option.Own == one.WireSheetId)
                && (one.Id == subject || (wire is not null ? one.WireSheetId == wire.WireSheetId && refused.Contains(one.Id) : IsPower(one, subject)))).ToList();
            var size = changed.Select(one => options.First(option => option.Own == one.WireSheetId).Size).DefaultIfEmpty(double.MaxValue).Max();
            return options.Where(option => option.Size > size).OrderBy(option => option.Size).Select(option => new Fix("wiring.fix.wire", option.Name, "wiring.fix.wires", Number(changed.Count), group =>
            {
                var (commands, sheet) = Start(option, group);
                commands.AddRange(changed.Select(one => new SetConnectionCommand
                {
                    CommandId = Guid.NewGuid(), GroupId = group, ConnectionId = one.Id, Carrier = one.Carrier, WireSheetId = sheet, LengthMillimetres = one.LengthMillimetres, ConnectionName = one.Name, Color = one.Color,
                }));
                return commands;
            }));
        }

        // Motors that take their power from the pin of another motor get it from the pin at the start of the chain. The new wire is as long as the old way.
        IEnumerable<Fix> Each()
        {
            var motors = parts.Where(part => SessionComponents.IsMotor(part)).Select(part => part.Component.Id).ToHashSet();
            var chained = wires.Where(one => one is { Carrier: ConnectionRecord.Wire, CableId: null } && motors.Contains(one.ComponentA) && motors.Contains(one.ComponentB) && IsPower(one, one.ComponentA)).ToList();
            if (chained.Count == 0 || paths.Any(path => path.ConnectionIds.Any(id => chained.Any(one => one.Id == id))))
                yield break;
            Dictionary<(Guid, string), (Guid Part, string Pin, decimal? Length)> starts = [];
            foreach (var one in wires.Where(one => motors.Contains(one.ComponentA) != motors.Contains(one.ComponentB)))
            {
                var (root, motor) = motors.Contains(one.ComponentB) ? ((one.ComponentA, one.PinA), (one.ComponentB, one.PinB)) : ((one.ComponentB, one.PinB), (one.ComponentA, one.PinA));
                starts.TryAdd(motor, (root.Item1, root.Item2, Length(one)));
            }

            List<(ConnectionRecord Old, Guid Motor, string Pin, (Guid Part, string Pin, decimal? Length) Start)> made = [];
            for (var found = true; found;)
            {
                found = false;
                foreach (var one in chained.Where(one => made.All(done => done.Old != one)))
                {
                    var (a, b) = ((one.ComponentA, one.PinA), (one.ComponentB, one.PinB));
                    if (starts.ContainsKey(a) == starts.ContainsKey(b))
                        continue;
                    var (near, far) = starts.ContainsKey(a) ? (a, b) : (b, a);
                    starts[far] = starts[near] with { Length = starts[near].Length + Length(one) };
                    made.Add((one, far.Item1, far.Item2, starts[far]));
                    found = true;
                }
            }

            if (made.Count == chained.Count)
            {
                yield return new("wiring.fix.each", string.Empty, "wiring.fix.wires", Number(made.Count), group =>
                [
                    .. made.Select(one => new DisconnectPinsCommand { CommandId = Guid.NewGuid(), GroupId = group, ConnectionId = one.Old.Id }),
                    .. made.Select(one => new ConnectPinsCommand
                    {
                        CommandId = Guid.NewGuid(), GroupId = group, ComponentA = one.Start.Part, PinA = one.Start.Pin, ComponentB = one.Motor, PinB = one.Pin, WireSheetId = one.Old.WireSheetId,
                        LengthMillimetres = one.Start.Length?.ToString(CultureInfo.InvariantCulture), Color = one.Old.Color,
                    }),
                ]);
            }
        }

        // The smaller fuses first, from the nearest one. A larger one is for a fuse that opens in the normal work.
        IEnumerable<Fix> Fuses()
            => from part in parts
               where part.Kind == "fuse"
               let options = Options("fuse", "amps")
               from now in options.Where(option => option.Own == part.Component.SheetId)
               from option in options.Where(option => option.Size < now.Size).OrderByDescending(option => option.Size).Concat(options.Where(option => option.Size > now.Size).OrderBy(option => option.Size))
               select new Fix("wiring.fix.fuse", option.Name, "wiring.fix.in-place", part.Component.Name, step =>
               {
                   var (commands, sheet) = Start(option, step);
                   commands.Add(new SetComponentSheetCommand { CommandId = Guid.NewGuid(), GroupId = step, ComponentId = part.Component.Id, SheetId = sheet });
                   return commands;
               });

        // The sheets of the project, then those of the library that the project does not have.
        List<Option> Options(string kind, string key)
        {
            var own = sheets.Where(sheet => sheet.Sheet.Family == DataSheetRecord.Component).ToList();
            return
            [
                .. own.Where(sheet => SessionComponents.KindOf(sheet.Sheet.Text) == kind).SelectMany(sheet => Sized(sheet.Values, size => new Option(sheet.Sheet.Name, sheet.Sheet.Id, sheet.Sheet.Text, size))),
                .. library.Where(sheet => sheet.Family == DataSheetRecord.Component && SessionComponents.KindOf(sheet.Text) == kind && own.All(other => other.Sheet.Key != sheet.Key))
                    .SelectMany(sheet => Sized(sheet.Values, size => new Option(sheet.Name, null, sheet.Text, size))),
            ];

            IEnumerable<Option> Sized(IReadOnlyList<DataValue> values, Func<double, Option> make) => values.Where(value => value.Key == key).Take(1)
                .Where(value => (value.Value ?? value.Low) is not null).Select(value => make(double.Parse(value.Value ?? value.Low!, CultureInfo.InvariantCulture)));
        }

        // The two plus pins or the two minus pins of a wire give power. A signal wire is not one.
        bool IsPower(ConnectionRecord one, Guid part) => one.ComponentA == part && RoleOf(part, one.PinA) is "plus" or "minus" || one.ComponentB == part && RoleOf(part, one.PinB) is "plus" or "minus";

        string? RoleOf(Guid part, string pin) => parts.FirstOrDefault(entry => entry.Component.Id == part)?.Parts.Pins.FirstOrDefault(found => found.Id == pin)?.Role;
    }

    private static (List<Command> Commands, Guid Sheet) Start(Option option, Guid group)
    {
        if (option.Own is { } own)
            return ([], own);
        var add = new AddDataSheetCommand { CommandId = Guid.NewGuid(), GroupId = group, Sheet = option.Text };
        return ([add], add.CommandId);
    }

    // The line that the correction takes away, a refused one first, or null when it takes none away or brings a new problem.
    private static Fault? Better(List<Fault> targets, List<Fault> before, List<Fault> after)
    {
        return More(fault => fault.Word == Verdict.Refused, fault => fault.Key) || More(fault => fault.Word == Verdict.NotVerified, fault => (fault.Key.Kind, null, null)) ? null
            : targets.FirstOrDefault(target => Count(after, target.Word) < Count(before, target.Word)
                && !after.Any(fault => fault.Key == target.Key && SessionComponents.Rank(fault.Word) <= SessionComponents.Rank(target.Word)));

        bool More(Func<Fault, bool> takes, Func<Fault, (string, Guid?, string?)> of)
        {
            var had = before.Where(takes).CountBy(of).ToDictionary();
            return after.Where(takes).CountBy(of).Any(now => now.Value > had.GetValueOrDefault(now.Key));
        }
    }

    private static int Count(List<Fault> faults, Verdict word) => faults.Count(fault => fault.Word == word);

    private static async Task<List<Fault>> Faults(DocumentSession copy)
    {
        List<Fault> faults = [.. (await Ask<ElectricReport>(copy, new CheckElectricQuery()).ConfigureAwait(false)).Lines.Select(line => new Fault((line.Kind, line.Subject, line.Pin), Verdicts.Of(line.Verdict), line))];
        foreach (var path in (await Ask<WirePathsInfo>(copy, new GetWirePathsQuery()).ConfigureAwait(false)).Paths)
        {
            faults.AddRange((await Ask<WirePathCheckInfo>(copy, new CheckWirePathQuery { WirePathId = path.WirePathId }).ConfigureAwait(false)).Findings
                .Select(finding => new Fault((finding.Reason, path.WirePathId, null), Verdicts.Of(finding.Verdict), null)));
        }

        return faults;
    }

    // A question with no answer stops the work, and the page says that the calculation stopped.
    private static async Task<T> Ask<T>(DocumentSession copy, Query query)
        where T : class
        => (await copy.Query<T>(query).ConfigureAwait(false)).Result ?? throw new InvalidOperationException($"{query.Name} gives no answer.");

    private static decimal? Length(ConnectionRecord wire) => wire.LengthMillimetres is { } text ? decimal.Parse(text, CultureInfo.InvariantCulture) : null;

    private static string Number(int count) => count.ToString(CultureInfo.CurrentUICulture);
}
