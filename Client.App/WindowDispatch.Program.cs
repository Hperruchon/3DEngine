using Client.App.Ui;
using Design.Contracts;
using Design.Core;

namespace Client.App;

// Row S6.1 (TASK-1700): the lines of « Programmer » under the list of the orders.
internal sealed partial class WindowDispatch
{
    private readonly SessionProgram _program = new();

    // One time in each frame, after the motion.
    private void ShowProgram(long version)
    {
        _program.Show(_host.Session, version);
        var lines = _ui.Pieces.OrdersTool.Program;
        (lines.State, lines.MayKeep) = (_program.State, MotionChecks.MayKeep);
        _ui.Pieces.PlayBar.Active = lines.Active();
    }

    // The numbers go to their file, and the project keeps the name of the trial.
    private void KeepRun()
    {
        if (MotionChecks.KeepRun() is { } kept)
            Send(group => _program.Keep(kept, _ui.Pieces.Texts.Get("program.trial"), group));
    }

    private void Program(ProgramAction action) => Send(group => action switch
    {
        SetConditionsAction set => SessionProgram.Conditions(set.Conditions, group),
        RemoveTrialAction remove => SessionProgram.Remove(remove.Id, group),
        SetSensorAction sensor => SessionProgram.Sensor(sensor.Component, sensor.Seconds, group),
        _ => [],
    });

    private void Send(Func<Guid, IReadOnlyList<Command>> make)
    {
        EndArms();
        var group = Guid.NewGuid();
        var commands = make(group);
        string? refusal = null;
        if (commands.Count > 0)
        {
            _steps.ExpectGroup([.. commands.Select(command => command.CommandId)], group, StepTexts.StepName(commands[^1].Name));
            refusal = _actions.SendGroup(commands);
        }

        _line.Text = refusal;
        if (_ui.Pieces.NumberPad.Pad is not null)
            _ui.Pieces.NumberPad.End(refusal);
    }
}
