using Client.App.Ui;

namespace Client.App;

// Rows S5.8 to S5.10 (TASK-1678, TASK-1679, TASK-1681): the actions of the tool « Câbler ». One action is one step of the person.
internal sealed partial class WindowDispatch
{
    internal SessionComponents Components { get; } = new();

    internal WiringFixes WiringFixes { get; } = new();

    private readonly WiringNotice _notice = new();

    // Row S5.16: the pages of the notice that are « Fait ». A device with no settings keeps them until the app closes.
    private HashSet<string>? _wiringDone;

    // The view that the tool gave on a phone, so that the end of the tool gives the whole scene back if the person did not turn it.
    private ((double, double, double) Target, double Distance, double Yaw, double Pitch)? _wiringView;

    // Row S5.9: on an upright phone the parts stand above the sheet of the tool, so the sheet does not hide the part that it names.
    public void ShowWiring(long version, Func<Guid, System.Numerics.Vector4?> boxOf)
    {
        var tool = _ui.Pieces.WiringTool;
        Components.Show(tool, _host.Session, version, _ui.Pieces.Texts, boxOf);
        _notice.Follow(tool, _host.Session, version);
        if (tool.ReadsNotice)
            tool.Done = _wiringDone ??= [.. _device?.WiringDone ?? []];
        WiringFixes.Follow(tool, _host, version, _ui.Pieces.Texts, Components.Words(_ui.Pieces.Texts));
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

    private void KeepDone(WiringDoneAction action)
    {
        var pages = _wiringDone ??= [.. _device?.WiringDone ?? []];
        if ((action.Done ? pages.Add(action.Page) : pages.Remove(action.Page)) && _device is not null)
            _device.WiringDone = [.. pages];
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
        var commands = action is FixAction fix ? WiringFixes.Commands(fix.Number, group) : Components.Commands(action, group, _host.Session, _ui.Pieces.Texts);
        string? refusal = WindowTexts.Say("wiring.cannot");
        if (commands.Count > 0)
        {
            _steps.ExpectGroup([.. commands.Select(command => command.CommandId)], group, WindowTexts.Say(action switch
            {
                AddPartAction => "wiring.add",
                ConnectAction or ConnectCableAction => "wiring.connect",
                FixAction => "wiring.fix",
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
        else if (refusal is not null && action is ConnectAction or ConnectCableAction)
            _ui.Pieces.WiringTool.Back();
    }
}
