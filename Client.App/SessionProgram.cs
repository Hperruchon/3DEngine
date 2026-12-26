using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Mechanics;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Queries;

namespace Client.App;

// Row S6.1 (TASK-1700): the floor, the conditions and the trials for the lines of « Programmer », and the commands of these lines. The
// queries and the files of the results run off the thread of the frame, and again after each change of the project.
internal sealed class SessionProgram
{
    private (object Session, long Changes)? _key;
    private Task<ProgramState?>? _reading;

    public ProgramState State { get; private set; } = ProgramState.None;

    // One time in each frame.
    public void Show(DocumentSession session, long changes)
    {
        if (_key?.Session is { } other && !ReferenceEquals(other, session))
            State = ProgramState.None;
        if (_key != (session, changes) && _reading is not { IsCompleted: false })
        {
            _key = (session, changes);
            _reading = Task.Run(() => Read(session));
        }

        if (_reading is { IsCompletedSuccessfully: true, Result: { } now } && ReferenceEquals(_key?.Session, session))
            State = now;
    }

    public static IReadOnlyList<Command> Conditions(MotionConditionsRecord now, Guid group) =>
    [
        new SetMotionConditionsCommand
        {
            CommandId = Guid.NewGuid(), GroupId = group, Gravity = now.Gravity, FrictionLow = now.FrictionLow, FrictionHigh = now.FrictionHigh, AcceptedDelay = now.AcceptedDelay,
        },
    ];

    public static IReadOnlyList<Command> Sensor(Guid component, string? seconds, Guid group)
        => [new SetComponentSettingCommand { CommandId = Guid.NewGuid(), GroupId = group, ComponentId = component, Key = "touchAt", Value = seconds }];

    public static IReadOnlyList<Command> Remove(Guid trial, Guid group) => [new RemoveMotionTrialCommand { CommandId = Guid.NewGuid(), GroupId = group, TrialId = trial }];

    // The trial that the person keeps, and the one whose numbers it replaced.
    public IReadOnlyList<Command> Keep(KeptRun run, string name, Guid group)
    {
        var mine = State.Trials.Where(trial => trial.MotionId == run.Motion).ToList();
        if (mine.Any(trial => trial.ResultKey == run.Key))
            return [];
        var number = Enumerable.Range(1, mine.Count + 1).First(one => mine.All(trial => trial.Name != $"{name} {one}"));
        return
        [
            .. mine.Where(trial => trial.ResultKey == run.Replaced).SelectMany(trial => Remove(trial.Id, group)),
            new AddMotionTrialCommand { CommandId = Guid.NewGuid(), GroupId = group, TrialName = $"{name} {number}", MotionId = run.Motion, ResultKey = run.Key },
        ];
    }

    private static async Task<ProgramState?> Read(DocumentSession session)
    {
        if ((await session.Query<FloorInfo>(new GetFloorQuery()).ConfigureAwait(false)).Result is not { } floor
            || (await session.Query<MotionConditionsInfo>(new GetMotionConditionsQuery()).ConfigureAwait(false)).Result is not { } conditions
            || (await session.Query<MotionTrialsInfo>(new GetMotionTrialsQuery()).ConfigureAwait(false)).Result is not { } trials)
            return null;
        var kept = trials.Trials.Select(trial => trial.MotionId).Distinct().SelectMany(motion => MotionChecks.TrialsOf(session, motion)).Select(result => result.Inputs);
        return new(floor.Floor, conditions.Conditions, trials.Trials, kept.ToHashSet(StringComparer.Ordinal));
    }
}
