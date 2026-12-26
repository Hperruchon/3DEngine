using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Design.Contracts;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;

namespace Client.App;

// Row S3.9 (TASK-1693): the calculation of the motion of « Animer », and its card. « Jouer » asks for it when no answer of the present project is there.
// A change of the project starts nothing: the card says that its answer is old. The word is the word of CheckMotion.
internal sealed class MotionChecks
{
    private static readonly ErrorDetail Lost = new(DiagnosticCodes.RunFailed, "The calculation did not start.");

    // Row S7.15: the runs that a person keeps, for a comparison. Their files are beside the project. The next one takes the place of the oldest one.
    public const int MostKept = 2;

    private IReadOnlyList<CalculationResult> _trials = [];

    // The motion that the calculation found on the floor, or null. An answer from a file does not have it.
    internal FloorMotion? Walk { get; private set; }

    private DocumentSession? _session;
    private Guid? _motion;

    // The version of the project of the last look. An answer counts for this version only.
    private long? _seen;
    private long _looks;
    private bool _wanted;
    private bool _open;
    private bool _offered;
    private Task<(CalculationRun? Run, ErrorDetail? Refusal)>? _starting;
    private Task<(CalculationRun? Run, KeptResult? Kept, IReadOnlyList<CalculationResult> Trials)>? _looking;
    private CalculationRun? _run;
    private KeptResult? _kept;
    private ErrorDetail? _refusal;

    // « Corriger » is open. After « Appliquer », the version from which the person took a proposal: the new version is calculated at once.
    private readonly MotionFixes _fixes = new();
    private bool _fixing;
    private long? _took;

    internal bool Settled { get; private set; } = true;

    // The card of the last frame, or null.
    internal AnswerCard.Answer? Card { get; private set; }

    internal bool Runs => _run is { State: RunState.Waiting or RunState.Running };

    // The answer that counts for the project as it is now, or null.
    private KeptResult? Fresh(long version) => _seen != version ? null
        : _run is { State: RunState.Done, Result: { } result } run ? run.Stale == false ? new(result, false) : null
        : _kept is { Stale: false } ? _kept : null;

    // One time in each frame. Asked is true after a press on « Jouer ». Hidden is true while the list of the orders has the place of the card.
    public void Show(ISessionHost host, long version, SessionMotion motion, bool here, bool asked, bool hidden, AnswerCard card, Func<Vector4?> part, WindowTexts texts)
    {
        var session = host.Session;
        var id = here ? motion.Motion?.Id : null;
        if (_session != session || _motion != id)
        {
            if (_motion is { } old && card.Body == old)
                card.Close();
            End();
            (_session, _motion) = (session, id);
        }

        (Card, Walk) = (null, null);
        if (id is not { } shown)
            return;
        if (_open && card.Body != shown)
        {
            // The person closed the card, or the card of a part has its place: the question ends.
            Stop();
            _open = false;
        }

        if (_took is { } before && before != version)
            (_took, asked) = (null, true);
        Follow(session, version, shown, asked);
        var offers = !_offered && (_kept is not null || _run?.Result is not null) && card.Body is null;
        _offered |= offers || asked;
        if (asked || offers)
        {
            _open = true;
            if (card.Body != shown)
                card.Toggle(shown);
        }

        var fresh = Fresh(version);
        Walk = fresh?.Result.Answer.OnFloor;
        Card = _open && !hidden ? MotionCard.Of(motion, _wanted || _starting is not null, _run, _refusal, fresh, _trials, texts) : null;
        _fixing &= _open && !Runs && fresh is { } now && MotionCard.Fails(now.Verdict);
        if (!_fixing)
            _fixes.End();
        else if (Card is not null && fresh is { } bad)
            Card = _fixes.Show(host, version, shown, motion, bad.Verdict, bad.Result.Answer, texts);
        if (_open)
            card.Show(Card, hidden ? null : part());
        Settled &= _took is null && (!_fixing || _fixes.Settled);
    }

    // « Corriger », then « Revenir ».
    public void Fix() => (_fixing, Settled) = (!_fixing, false);

    public IReadOnlyList<Command> Take(int number, Guid group) => _fixing ? _fixes.Commands(number, group) : [];

    public void Took() => (_fixing, _took, Settled) = (false, _seen, false);

    public void Stop()
    {
        _fixes.Stop();
        _wanted = false;
        if (_session is { } session && _run is { } run && Runs)
            session.Runs.Stop(run.Id);
        else if (_session is { } other && _starting is { } starting)
            starting.ContinueWith(done => done.Result.Run is { } late ? other.Runs.Stop(late.Id) : null, TaskContinuationOptions.OnlyOnRanToCompletion);
    }

    // « Garder l'essai »: the numbers of the answer that shows go to their own file, which the next calculation does not replace.
    public KeptRun? KeepRun()
    {
        if (_session is not { } session || _motion is not { } motion || _seen is not { } seen || Fresh(seen)?.Result is not { } result)
            return null;
        var oldest = _trials.Count < MostKept ? _trials.Count : _trials.Index().MinBy(trial => trial.Item.Date).Index;
        var replaced = oldest < _trials.Count ? _trials[oldest].Inputs : null;
        session.Results.Write(ResultStore.TrialName(motion, oldest + 1), result);
        _trials = TrialsOf(session, motion);
        return new(motion, result.Inputs, replaced);
    }

    // The card of the motion offers « Garder l'essai ».
    public bool MayKeep => _seen is { } seen && Fresh(seen)?.Result is { } result && WalkCard.Has(result.Answer) && _trials.All(trial => trial.Inputs != result.Inputs);

    internal static IReadOnlyList<CalculationResult> TrialsOf(DocumentSession session, Guid motion)
        => [.. Enumerable.Range(0, MostKept).Select(number => session.Results.Read(ResultStore.TrialName(motion, number + 1))).OfType<CalculationResult>()];

    private void End()
    {
        Stop();
        _trials = [];
        (_seen, _run, _kept, _refusal, _starting, _looking) = (null, null, null, null, null, null);
        (_open, _offered, Settled, _fixing, _took) = (false, false, true, false, null);
        _fixes.End();
    }

    private void Follow(DocumentSession session, long version, Guid motion, bool asked)
    {
        _wanted |= asked;
        Settled = false;
        if (_starting is { IsCompleted: false } || _looking is { IsCompleted: false })
            return;
        if (_starting is { } started)
        {
            (_run, _refusal) = started.IsCompletedSuccessfully ? started.Result : (null, Lost);
            (_kept, _seen) = (null, _refusal is null ? null : version);
        }
        else if (_looking is { } looked)
        {
            _refusal = looked.IsCompletedSuccessfully ? null : Lost;
            ((_run, _kept, _trials), _seen) = (looked.IsCompletedSuccessfully ? looked.Result : (null, null, _trials), _looks);
        }

        (_starting, _looking) = (null, null);
        if (_wanted && !Runs && _seen == version)
        {
            _wanted = false;
            // A kept answer of a motion on the floor has no places, and the person wants to see them.
            if (Fresh(version) is not { } fresh || fresh.Result.Answer.OnFloor is null && WalkCard.Has(fresh.Result.Answer))
                _starting = Task.Run(async () => await session.Runs.Start(session, await QueryOf(session, motion).ConfigureAwait(false)).ConfigureAwait(false));
        }
        else if (Runs || _seen != version)
        {
            _wanted &= !Runs;
            _looks = version;
            var run = _run;
            _looking = Look(session, motion, run);
        }

        Settled = _starting is null && _looking is null;
    }

    // A run that is in progress gives its state. Without one, the answer that the machine kept counts.
    private static Task<(CalculationRun?, KeptResult?, IReadOnlyList<CalculationResult>)> Look(DocumentSession session, Guid motion, CalculationRun? run)
        => Task.Run(async () => run is not null && await session.Runs.Get(run.Id).ConfigureAwait(false) is { } now ? (now, (KeptResult?)null, TrialsOf(session, motion))
            : (null, await session.Runs.Kept(session, await QueryOf(session, motion).ConfigureAwait(false)).ConfigureAwait(false), TrialsOf(session, motion)));

    // ADR-0858: a sheet can have several voltages, and each motor of the circuit then takes the row nearest to the voltage of the one source. The line of the circuit
    // still judges the true voltage. Without one source, or with a motor that has no part, there is no voltage, and the calculation says that it needs one.
    internal static async Task<CheckMotionQuery> QueryOf(DocumentSession session, Guid motion)
    {
        var query = new CheckMotionQuery { MotionId = motion };
        var motors = (await session.Query<MotorsInfo>(new GetMotorsQuery()).ConfigureAwait(false)).Result?.Motors ?? [];
        if (motors.All(motor => motor.Voltages.Count < 2) || motors.Any(motor => motor.Motor.ComponentId is null))
            return query;
        var parts = (await session.Query<ComponentsInfo>(new GetComponentsQuery()).ConfigureAwait(false)).Result?.Components ?? [];
        if (parts.Where(part => part.Kind is "battery" or "supply" or "regulator").ToList() is not [{ Kind: not "regulator" } source])
            return query;
        var nominal = source.Kind == "battery" ? Of("voltsNominal") : (Of("voltsLow") + Of("voltsHigh")) / 2;
        var common = motors.Select(motor => motor.Voltages.Select(Volts)).Aggregate((some, others) => some.Intersect(others));
        return nominal is null ? query : query with { Volts = common.OrderBy(volts => Math.Abs((volts - nominal) ?? double.MaxValue)).ThenBy(volts => volts).FirstOrDefault() };

        double? Of(string key) => source.Values.FirstOrDefault(value => value.Key == key && value is { Unit: "V", Value: not null }) is { } value ? Volts(value.Value!) : null;
        static double? Volts(string text) => double.TryParse(text.EndsWith(" V", StringComparison.Ordinal) ? text[..^2] : text, NumberStyles.Float, CultureInfo.InvariantCulture, out var volts) ? volts : null;
    }
}

// The run that the person kept: its key, and the key of the older run whose numbers it replaced.
internal sealed record KeptRun(Guid Motion, string Key, string? Replaced);
