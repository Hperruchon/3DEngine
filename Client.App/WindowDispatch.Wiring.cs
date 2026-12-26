using Client.App.Ui;
using Design.Core.Queries;

namespace Client.App;

// Rows S5.8 to S5.10 (TASK-1678, TASK-1679, TASK-1681): the actions of the tool « Câbler ». One action is one step of the person.
internal sealed partial class WindowDispatch
{
    internal SessionComponents Components { get; } = new();

    internal WiringFixes WiringFixes { get; } = new();

    // The view that the tool gave on a phone, so that the end of the tool gives the whole scene back if the person did not turn it.
    private ((double, double, double) Target, double Distance, double Yaw, double Pitch)? _wiringView;

    // Row S5.9: on an upright phone the parts stand above the sheet of the tool, so the sheet does not hide the part that it names.
    public void ShowWiring(long version, Func<Guid, System.Numerics.Vector4?> boxOf)
    {
        var tool = _ui.Pieces.WiringTool;
        Components.Show(tool, _host.Session, version, _ui.Pieces.Texts, boxOf);
        _screenBox = boxOf;
        ShowPaths(tool, version);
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

    private void Wire(WiringAction action)
    {
        if (action is WiringAgainAction)
        {
            Components.Again();
            return;
        }

        if (action is WirePointAction point)
        {
            Change(point);
            return;
        }

        if (action is KeepStepsAction keep)
        {
            if (_device is not null)
                _device.WiringSteps = keep.Done;
            return;
        }

        if (action is ExportNoticeAction export)
        {
            if (_projects is not null && _host.Session.Query<WiringStepsInfo>(new GetWiringStepsQuery()).GetAwaiter().GetResult().Result is { } steps)
                Report(_projects.ExportNotice(export.Format, name => new WiringNotice(_ui.Pieces.Texts, steps, name).Bytes(export.Format)));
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
                WirePathAction => "wiring.draw",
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
