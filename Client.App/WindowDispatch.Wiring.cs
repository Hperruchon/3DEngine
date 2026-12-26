using Client.App.Ui;

namespace Client.App;

// Rows S5.8 and S5.9 (TASK-1678, TASK-1679): the actions of the tool « Câbler ». One action is one step of the person.
internal sealed partial class WindowDispatch
{
    internal SessionComponents Components { get; } = new();

    // The view that the tool gave on a phone, so that the end of the tool gives the whole scene back if the person did not turn it.
    private ((double, double, double) Target, double Distance, double Yaw, double Pitch)? _wiringView;

    // Row S5.9: on an upright phone the parts stand above the sheet of the tool, so the sheet does not hide the part that it names.
    public void ShowWiring(long version, Func<Guid, System.Numerics.Vector4?> boxOf)
    {
        var tool = _ui.Pieces.WiringTool;
        Components.Show(tool, _host.Session, version, _ui.Pieces.Texts, boxOf);
        if (!tool.Open && _wiringView is { } given)
        {
            _wiringView = null;
            if (given == View())
                FrameBodies();
        }
        else if (tool.Ceiling is not null && _wiringView is null)
        {
            FrameBodies();
            _wiringView = View();
        }

        ((double, double, double), double, double, double) View() => (Camera.Target, Camera.Distance, Camera.YawDegrees, Camera.PitchDegrees);
    }

    private void Wire(WiringAction action)
    {
        if (action is WiringAgainAction)
        {
            Components.Again();
            return;
        }

        EndArms();
        var group = Guid.NewGuid();
        var commands = Components.Commands(action, group, _host.Session, _ui.Pieces.Texts);
        string? refusal = WindowTexts.Say("wiring.cannot");
        if (commands.Count > 0)
        {
            _steps.ExpectGroup([.. commands.Select(command => command.CommandId)], group, WindowTexts.Say(action switch
            {
                AddPartAction => "wiring.add",
                ConnectAction => "wiring.connect",
                WireLengthAction => "wiring.step-length",
                DisconnectAction => "wiring.disconnect",
                RemovePartAction => "wiring.remove",
                ConfirmOrderAction => "wiring.confirm",
                _ => "wiring.place",
            }));
            refusal = _actions.SendGroup(commands);
        }

        _line.Text = refusal;
        if (action is WireLengthAction)
            _ui.Pieces.NumberPad.End(refusal);
        else if (refusal is not null && action is ConnectAction)
            _ui.Pieces.WiringTool.Back();
    }
}
