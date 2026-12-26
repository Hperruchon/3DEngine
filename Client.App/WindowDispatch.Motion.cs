using Client.App.Ui;
using Design.Contracts.Joints;

namespace Client.App;

// Row S3.8 (TASK-1687): the space « Animer ». A change of the list is one step of the person. The play bar moves the drawing only.
internal sealed partial class WindowDispatch
{
    private readonly SessionMotion _motion = new();
    private string? _pulled;

    // The view that the list gave on a phone. Its end gives the whole scene back if the person did not turn it.
    private ((double, double, double) Target, double Distance, double Yaw, double Pitch)? _ordersView;

    // The end of a pull by hand: in « Animer » it is one order at the end of the list, the same as the typed line. False when the pull belongs to another space.
    public bool Pull(Guid joint, JointValue value, out string? said)
    {
        said = null;
        if (_ui.Pieces.SpaceBar.Current != Space.Animate)
            return false;
        if (_motion.Motion is not { } shown || shown.Joints.FirstOrDefault(one => one.Id == joint) is not { } moved)
        {
            said = WindowTexts.Say("orders.no-pull");
            return true;
        }

        var line = OrderWords.Go(moved, moved.Pulled(moved.Turns ? TurnHandle.Degrees(value) : value.Distance, shown.Course.At(joint, shown.Course.End) ?? moved.Now));
        var read = OrderWords.Read(line, shown.Joints);
        if (read.Faults is [var fault, ..])
        {
            said = fault.Text;
            return true;
        }

        _motion.Ask(new ChangeOrdersAction(shown.Orders, new AddOrders(read.Orders, null)));
        _pulled = said = WindowTexts.Say("orders.pulled", line);
        return true;
    }

    // One time in each frame: the place of the drawing of each part that plays, or null. Pulls is true while the hand holds a part: the drawing is then at the place of the project.
    public IReadOnlyDictionary<Guid, (SessionMotion.Quaterniond Turn, System.Numerics.Vector3 Shift)>? ShowMotion(long version, bool pulls)
    {
        var (tool, bar) = (_ui.Pieces.OrdersTool, _ui.Pieces.PlayBar);
        _motion.Show(_host.Session, version, id => _scene.LiveBodies.FirstOrDefault(body => body.Id == id)?.Label ?? string.Empty, tool.TakeNext());
        if (_motion.Next(_host.Session, version) is { } next)
        {
            var refusal = next.Refusal;
            if (next.Command is { } bare)
            {
                var group = Guid.NewGuid();
                var command = bare with { CommandId = Guid.NewGuid(), GroupId = group };
                _steps.ExpectGroup([command.CommandId], group, StepTexts.StepName(command.Name));
                refusal = _actions.SendGroup([command]);
            }

            _line.Text = refusal ?? _pulled;
            _pulled = null;
            // The answer card gives the reason of the project. The tool says where it is.
            tool.Answer(next.Refusal ?? (refusal is null ? null : WindowTexts.Say("orders.refused")), next.Row);
        }

        var here = _ui.Pieces.SpaceBar.Current == Space.Animate;
        if (pulls || !here)
            bar.Rewind();
        var shown = _motion.Motion;
        tool.Show(shown);
        bar.Show(shown?.Course, shown?.Rows.Count > 0);
        if (!tool.Open && _ordersView is { } given)
        {
            _ordersView = null;
            if (given == View())
                FrameBodies();
        }
        else if (tool.Ceiling is not null && _ordersView is null)
        {
            FrameBodies();
            _ordersView = View();
        }

        return here && bar.Time > 0 ? _motion.Poses(bar.Time, _scene.PlacementOf) : null;

        ((double, double, double), double, double, double) View() => (Camera.Target, Camera.Distance, Camera.YawDegrees, Camera.PitchDegrees);
    }
}
