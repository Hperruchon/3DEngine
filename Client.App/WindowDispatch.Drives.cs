using Client.App.Ui;

namespace Client.App;

// Row S3.7 (TASK-1682): the motor, the springs and the transmission of a joint. One action is one step of the person.
internal sealed partial class WindowDispatch
{
    private readonly SessionDrives _drives = new();

    // The view that the tool gave on a phone. The end of the tool gives the whole scene back if the person did not turn it.
    private ((double, double, double) Target, double Distance, double Yaw, double Pitch)? _drivesView;

    public void ShowDrives(long version)
    {
        var (tool, pieces) = (_ui.Pieces.DriveTool, _ui.Pieces);
        _drives.Show(tool, _host.Session, version, pieces.JointControls.Joint, _actions.Selection);
        if (tool.Open is null && _drivesView is { } given)
        {
            _drivesView = null;
            if (given == View())
                FrameBodies();
        }
        else if (tool.Column.Ceiling is not null && _drivesView is null)
        {
            FrameBodies();
            _drivesView = View();
        }

        ((double, double, double), double, double, double) View() => (Camera.Target, Camera.Distance, Camera.YawDegrees, Camera.PitchDegrees);
    }

    private void Drive(DriveAction action)
    {
        EndArms();
        var group = Guid.NewGuid();
        // The numbers of a motor go with it, so the window says what a change of the motor took away.
        var replaced = action is UseMotorAction && _ui.Pieces.DriveTool.Shown.Motor is not null;
        var (commands, reason) = _drives.Commands(action, group);
        var refusal = reason is null ? null : WindowTexts.Say(reason);
        if (commands.Count > 0)
        {
            _steps.ExpectGroup([.. commands.Select(command => command.CommandId)], group, StepTexts.StepName(commands[^1].Name));
            refusal = _actions.SendGroup(commands);
        }

        _line.Text = refusal ?? (replaced ? WindowTexts.Say("drive.replaced") : null);
        if (_ui.Pieces.NumberPad.Pad is not null)
            _ui.Pieces.NumberPad.End(refusal);
    }
}
