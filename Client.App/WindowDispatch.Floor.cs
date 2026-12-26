using Client.App.Ui;

namespace Client.App;

// Row S7.13 (TASK-1688): « Équilibre » and the floor. One action is one step of the person.
internal sealed partial class WindowDispatch
{
    private readonly SessionFloor _floor = new();

    private bool _floorView;

    public void ShowFloor(long version, uint width, uint height)
    {
        var pieces = _ui.Pieces;
        _floor.Show(pieces.FloorTool, pieces.CheckList, _host.Session, version, _actions.Selection, _scene.LiveBodies);
        // The sheet of a phone takes a part of the scene, so the machine comes above it or beside it, and back at the end.
        if ((pieces.FloorTool.Column.Ceiling ?? pieces.FloorTool.Column.Side) is not null != _floorView)
        {
            _floorView = !_floorView;
            FrameBodies();
        }

        // The marks of an older project would be at a wrong place.
        var shown = pieces.FloorTool is { Open: true, Shown: { Running: false } now } ? now : null;
        pieces.FloorMarks.Show(shown?.Floor, shown?.Marks, FloorWords.Slides(shown?.Answer), Camera, width, height);
    }

    private void Floor(FloorAction action)
    {
        EndArms();
        var group = Guid.NewGuid();
        var (commands, reason) = _floor.Commands(action, group);
        var refusal = reason is null ? null : WindowTexts.Say(reason);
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
