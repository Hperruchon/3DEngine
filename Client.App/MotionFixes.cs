using System.Globalization;
using System.Text.Json.Nodes;
using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Mechanics;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Mechanics.Motors;
using Design.Values;

namespace Client.App;

// Row S3.10 (TASK-1695): « Corriger » of the card of a motion. Each proposal is the changed input itself: a copy of the project takes it, and the same
// calculation gives its word. Only a proposal with the whole word "bon" shows, and the project changes when the person takes one.
internal sealed class MotionFixes : IDisposable
{
    // The motion becomes at most eight times slower. The factor goes by tenths, and it goes up.
    private const double Slowest = 8;

    // The most other motors that the copy tries. The next one is much too strong, or the motor is not the cause.
    private const int MostMotors = 12;

    private readonly CopyTrial<Guid, Found> _trial = new();
    private Guid? _subject;

    private sealed record Kept(string Title, string Before, string After, string Cost, Func<Guid, List<Command>> Make);

    private sealed record Found(IReadOnlyList<Kept> Fixes);

    private sealed record Option(string Name, Guid? Own, string Text, double Torque);

    public bool Settled => _subject is null || _trial.Settled;

    // One time in each frame while « Corriger » is open. The answer holds the word that the card shows now.
    public AnswerCard.Answer Show(ISessionHost host, long version, Guid id, SessionMotion motion, Verdict word, CalculationAnswer answer, WindowTexts texts)
    {
        _subject = id;
        var bad = MotionCard.Worst(word, answer);
        var who = bad is null ? string.Empty : MotionCard.Who(bad, motion.PartOf, texts);
        var joints = motion.Motion!.Joints;
        _trial.Follow(host, version, id, (copy, stop) => Look(copy, id, joints, word, bad, who, texts, stop));
        var waits = _trial.Waits(id, "wiring.fix.no-copy");
        var fixes = waits is null ? _trial.Answer!.Fixes : [];
        return new(MotionCard.Title(motion, texts), waits ?? texts.Get(fixes.Count == 0 ? "motion.fix.none" : "motion.fix.found"), [])
        {
            Offers = [.. fixes.Select((fix, number) => new AnswerCard.Offer(fix.Title, [fix.Before, fix.After, fix.Cost], texts.Get("wiring.fix.apply"), new ApplyMotionFixAction(number)))],
            Foot = _trial.Stops ? [(texts.Get("motion.stop"), new StopMotionAction()), (texts.Get("wiring.back"), new FixMotionAction())] : [(texts.Get("wiring.back"), new FixMotionAction())],
        };
    }

    // The commands of a proposal that shows now, as one group.
    public IReadOnlyList<Command> Commands(int number, Guid group)
        => _subject is { } subject && _trial.Settled && _trial.Fresh(subject) && _trial.Answer is { } found && number < found.Fixes.Count ? found.Fixes[number].Make(group) : [];

    // A stop outside « Corriger » leaves no mark on the next question.
    public void Stop()
    {
        if (_subject is not null)
            _trial.Stop();
    }

    public void End()
    {
        if (_subject is not null)
            _trial.End();
        _subject = null;
    }

    public void Dispose() => _trial.Dispose();

    private static async Task<Found> Look(DocumentSession copy, Guid id, IReadOnlyList<OrderJoint> joints, Verdict word, ResultLine? bad, string who, WindowTexts texts, CancellationToken stop)
    {
        var record = (await Ask<MotionsInfo>(copy, new GetMotionsQuery()).ConfigureAwait(false)).Motions.First(entry => entry.Motion.Id == id).Motion;
        var motors = (await Ask<MotorsInfo>(copy, new GetMotorsQuery()).ConfigureAwait(false)).Motors.Select(entry => entry.Motor).ToList();
        var motor = bad is null || MotionCard.IdOf(bad) is not { } at ? null : motors.FirstOrDefault(one => one.Id == at) ?? motors.FirstOrDefault(one => one.JointId == at);
        var before = texts.Get(MotionCard.WordOf(word));
        List<Kept> kept = [];
        if (await Slower().ConfigureAwait(false) is { } slower)
            kept.Add(slower);
        if (motor is not null && await Stronger(motor).ConfigureAwait(false) is { } stronger)
            kept.Add(stronger);
        return new(kept);

        async Task<bool> Passes(List<Command> commands)
        {
            stop.ThrowIfCancellationRequested();
            var outcome = await copy.ApplyGroup(commands, null, CancellationToken.None).ConfigureAwait(false);
            if (outcome.FailedIndex is not null || outcome.Stale)
                return false;
            var after = await copy.Query<CalculationAnswer>(await MotionChecks.QueryOf(copy, id).ConfigureAwait(false), stop).ConfigureAwait(false);
            if ((await copy.Apply(new UndoCommand { CommandId = Guid.NewGuid() }, CancellationToken.None).ConfigureAwait(false)).Status != CommandStatus.Applied)
                throw new InvalidOperationException("The copy did not take the proposal back.");
            return after.Result is { Verdict: Verdict.Good };
        }

        // The least factor that passes. A motion with a wait for a sensor has no end that is known.
        async Task<Kept?> Slower()
        {
            var orders = OrderWords.Parse(record.Orders);
            if (Course(orders) is not { Watching: false } now || Slow(orders, Slowest) is null)
                return null;
            Dictionary<double, bool> words = [];
            async Task<bool> At(double factor) => Slow(orders, factor) is { } slow && await Passes([Orders(slow, Guid.NewGuid())]).ConfigureAwait(false);
            if (!(words[Slowest] = await At(Slowest).ConfigureAwait(false)))
                return null;
            var least = LimitSearch.WrittenTime(LimitSearch.Smallest(Slowest, factor =>
            {
                var written = LimitSearch.WrittenTime(factor);
                if (written is <= 1 or > Slowest)
                    return false;
                if (!words.TryGetValue(written, out var passes))
                    words[written] = passes = At(written).GetAwaiter().GetResult();
                return passes;
            })!.Value);
            var kept = Slow(orders, least)!;
            var then = Course(kept)!;
            return new(texts.Get("motion.fix.slower"), With("motion.fix.before", before, Seconds(now.End)), With("motion.fix.after", texts.Get("motion.word-good"), Seconds(then.End)),
                With("motion.fix.cost-time", Seconds(then.End - now.End)), group => [Orders(kept, group)]);
        }

        MotionCourse? Course(JsonArray orders) => MotionCourse.Of(orders, OrderWords.Rows(orders, joints), joints) is { Refused.Count: 0 } course ? course : null;

        SetMotionCommand Orders(JsonArray orders, Guid group) => new()
        {
            CommandId = Guid.NewGuid(), GroupId = group, MotionId = record.Id, MotionName = record.Name, Orders = orders.ToJsonString(), HeldBodyIds = string.Join(',', record.HeldBodyIds),
            WeightX = record.WeightX, WeightY = record.WeightY, WeightZ = record.WeightZ, AcceptedDelay = record.AcceptedDelay, AllowedGap = record.AllowedGap, AllowedTurn = record.AllowedTurn,
        };

        // The other motors of the same kind, the weakest first: those of the project, then those of the library.
        async Task<Kept?> Stronger(MotorRecord motor)
        {
            var sheets = (await Ask<DataSheetsInfo>(copy, new GetDataSheetsQuery()).ConfigureAwait(false)).Sheets.Where(sheet => sheet.Sheet.Family == DataSheetRecord.Component).ToList();
            var library = (await Ask<LibraryInfo>(copy, new GetLibraryQuery()).ConfigureAwait(false)).Sheets;
            if (sheets.FirstOrDefault(sheet => sheet.Sheet.Id == motor.SheetId) is not { } old)
                return null;
            var kind = SessionComponents.KindOf(old.Sheet.Text);
            IEnumerable<Option> options =
            [
                .. sheets.Where(sheet => sheet != old && SessionComponents.KindOf(sheet.Sheet.Text) == kind).SelectMany(sheet => Of(sheet.Values, torque => new Option(sheet.Sheet.Name, sheet.Sheet.Id, sheet.Sheet.Text, torque))),
                .. library.Where(sheet => sheet.Family == DataSheetRecord.Component && SessionComponents.KindOf(sheet.Text) == kind && sheets.All(other => other.Sheet.Key != sheet.Key))
                    .SelectMany(sheet => Of(sheet.Values, torque => new Option(sheet.Name, null, sheet.Text, torque))),
            ];
            foreach (var option in options.OrderBy(option => option.Torque).TakeLast(MostMotors))
            {
                if (!await Passes(Change(option, Guid.NewGuid())).ConfigureAwait(false))
                    continue;
                return new(With("motion.fix.motor", who), With("motion.fix.before", before, old.Sheet.Name),
                    With("motion.fix.after", texts.Get("motion.word-good"), option.Name), texts.Get(option.Own is null ? "motion.fix.cost-motor" : "motion.fix.cost-other"), group => Change(option, group));
            }

            return null;

            static IEnumerable<Option> Of(IReadOnlyList<DataValue> values, Func<double, Option> make)
                => values.Where(value => value.Key == "stallTorque" && (value.Low ?? value.Value) is not null).Take(1).Select(value => make(double.Parse(value.Low ?? value.Value!, CultureInfo.InvariantCulture)));

            List<Command> Change(Option option, Guid group)
            {
                List<Command> commands = [];
                if (option.Own is null)
                    commands.Add(new AddDataSheetCommand { CommandId = Guid.NewGuid(), GroupId = group, Sheet = option.Text });
                var sheet = option.Own ?? commands[0].CommandId;
                commands.Add(motor.ComponentId is { } part
                    ? new SetComponentSheetCommand { CommandId = Guid.NewGuid(), GroupId = group, ComponentId = part, SheetId = sheet }
                    : new SetMotorCommand { CommandId = Guid.NewGuid(), GroupId = group, MotorId = motor.Id, JointId = motor.JointId, SheetId = sheet, Reverse = motor.Reverse });
                return commands;
            }
        }

        string With(string key, params object[] values) => FitCard.With(texts.Get(key), values);

        static string Seconds(double time) => OrderWords.Amount(OrderList.Place(time), "s");
    }

    // The orders with each time of a move multiplied, and each speed divided. A wait keeps its time. Null: nothing would change.
    internal static JsonArray? Slow(JsonArray orders, double factor)
    {
        var by = (decimal)factor;
        var changes = false;
        var slow = orders.DeepClone().AsArray();
        Each(slow);
        return changes ? slow : null;

        void Each(JsonNode? node)
        {
            if (node is JsonArray list)
            {
                foreach (var one in list)
                    Each(one);
            }
            else if (node is JsonObject order)
            {
                Set(order, "in", time => time * by);
                Set(order, "speed", speed => Math.Round(speed / by, 9, MidpointRounding.ToZero));
                foreach (var (_, value) in order.ToList())
                    Each(value);
            }
        }

        void Set(JsonObject order, string name, Func<decimal, decimal> to)
        {
            if (OrderWords.Member(order, name) is not { } text || !decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || to(number) is var next && (next <= 0 || next == number))
                return;
            order[name] = next.ToString("0.############", CultureInfo.InvariantCulture);
            changes = true;
        }
    }

    private static async Task<T> Ask<T>(DocumentSession copy, Query query)
        where T : class
        => (await copy.Query<T>(query).ConfigureAwait(false)).Result ?? throw new InvalidOperationException($"{query.Name} gives no answer.");
}
