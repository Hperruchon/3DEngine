using Client.App.Ui;
using Design.Contracts.Joints;
using Design.Core.Mechanics;

namespace Client.App;

// Row S3.8 (TASK-1687): the space « Animer ». A change of the list is one step of the person. The play bar moves the drawing only.
internal sealed partial class WindowDispatch
{
    internal SessionMotion SessionMotion { get; } = new();
    private string? _pulled;

    // Row S3.9: the calculation of the motion.
    internal MotionChecks MotionChecks { get; } = new();

    // The box of each part on the whole way of the motion, so the card stays at one place while the parts move.
    // Row S7.15: the motion on the floor that the bar plays, or null for the motion that the orders ask.
    private FloorMotion? _walk;

    private readonly Dictionary<Guid, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)> _swept = [];
    private (MotionCourse? Course, FloorMotion? Walk, long Version) _sweptOf;

    // The view that the list gave on a phone. Its end gives the whole scene back if the person did not turn it.
    private ((double, double, double) Target, double Distance, double Yaw, double Pitch)? _ordersView;

    // The end of a pull by hand: in « Animer » it is one order at the end of the list, the same as the typed line. False when the pull belongs to another space.
    public bool Pull(Guid joint, JointValue value, out string? said)
    {
        said = null;
        if (_ui.Pieces.SpaceBar.Current != Space.Animate)
            return false;
        if (SessionMotion.Motion is not { } shown || shown.Joints.FirstOrDefault(one => one.Id == joint) is not { } moved)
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

        SessionMotion.Ask(new ChangeOrdersAction(shown.Orders, new AddOrders(read.Orders, null)));
        _pulled = said = WindowTexts.Say("orders.pulled", line);
        return true;
    }

    // One time in each frame: the place of the drawing of each part that plays, or null. Pulls is true while the hand holds a part: the drawing is then at the place of the project.
    public IReadOnlyDictionary<Guid, (SessionMotion.Quaterniond Turn, System.Numerics.Vector3 Shift)>? ShowMotion(long version, bool pulls, uint width, uint height)
    {
        var (tool, bar) = (_ui.Pieces.OrdersTool, _ui.Pieces.PlayBar);
        SessionMotion.Show(_host.Session, version, id => _scene.LiveBodies.FirstOrDefault(body => body.Id == id)?.Label ?? string.Empty, tool.TakeNext());
        if (SessionMotion.Next(_host.Session, version) is { } next)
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
        // A hand on the machine ends the travel of a wire (S6.4).
        if (pulls)
            _ui.Pieces.WiringTool.Rest();
        var shown = SessionMotion.Motion;
        tool.Show(shown);
        // A calculation that ends while the bar plays waits for the next start, so no part jumps.
        _walk = MotionChecks.Walk is not { } walk || !here ? null : bar.Time <= 0 ? walk : _walk;
        bar.Show(shown?.Course, shown?.Rows.Count > 0, _walk is not null);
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

        MotionChecks.Show(_host, version, SessionMotion, here, bar.TakeAsked(), tool.Ceiling is not null || (CameraLight.Open && Theme.Small(new System.Numerics.Vector2(width, height))), _ui.Pieces.AnswerCard, () => Travel(version, width, height), _ui.Pieces.Texts);
        ShowProgram(version);
        if (here && _walk is { } plays)
            _ui.Pieces.FloorMarks.Play(plays, WalkPlay.At(plays, bar.Time), Camera, width, height);
        return Follow(here && bar.Time > 0 ? PosesAt(bar.Time) : pulls ? null : WirePoses);

        ((double, double, double), double, double, double) View() => (Camera.Target, Camera.Distance, Camera.YawDegrees, Camera.PitchDegrees);
    }

    private IReadOnlyDictionary<Guid, (SessionMotion.Quaterniond Turn, System.Numerics.Vector3 Shift)> PosesAt(double time)
        => _walk is { } walk ? WalkPlay.Poses(walk, time) : SessionMotion.Poses(time, _scene.PlacementOf);

    // « Appliquer » of a proposal of the card (S3.10): its commands are one group, thus one undo step.
    private void TakeFix(int number)
    {
        var group = Guid.NewGuid();
        var commands = MotionChecks.Take(number, group);
        if (commands.Count == 0)
            return;
        _steps.ExpectGroup([.. commands.Select(command => command.CommandId)], group, WindowTexts.Say("motion.fix.step"));
        if (_actions.SendGroup(commands) is { } refusal)
            _line.Text = refusal;
        else
            MotionChecks.Took();
    }

    // The visible parts on the window, at nine times of the motion.
    // A limit: a part that turns more than 45 degrees between two of these times can pass a little outside the box. Take more times if a card covers a part.
    private System.Numerics.Vector4? Travel(long version, uint width, uint height)
    {
        const int steps = 8;
        var course = SessionMotion.Motion?.Course;
        if (_sweptOf != (course, _walk, version))
            _swept.Clear();
        _sweptOf = (course, _walk, version);
        var seen = _scene.LiveBodies.Where(body => _scene.BoxOf(body.Id) is not null).Select(body => body.Id).ToList();
        if (seen.Any(body => !_swept.ContainsKey(body)))
        {
            var poses = Enumerable.Range(0, steps + 1).Select(step => PosesAt((course?.End ?? 0) * step / steps)).ToList();
            foreach (var body in seen)
            {
                if (_scene.RestBoxOf(body) is not { } rest)
                    continue;
                var corners = new[] { rest.Min.X, rest.Max.X }.SelectMany(x => new[] { rest.Min.Y, rest.Max.Y }.SelectMany(y => new[] { rest.Min.Z, rest.Max.Z }
                    .Select(z => new System.Numerics.Vector3((float)x, (float)y, (float)z)))).ToList();
                var places = poses.SelectMany(pose => corners.Select(corner => pose.TryGetValue(body, out var at) ? at.Turn.Of(corner) + at.Shift : corner)).Concat(corners).ToList();
                _swept[body] = ((places.Min(at => at.X), places.Min(at => at.Y), places.Min(at => at.Z)), (places.Max(at => at.X), places.Max(at => at.Y), places.Max(at => at.Z)));
            }
        }

        var boxes = seen.Where(_swept.ContainsKey).Select(body => SessionScreen.ScreenBox(Camera, width, height, _swept[body])).OfType<System.Numerics.Vector4>().ToList();
        return boxes.Count == 0 ? null : new(boxes.Min(box => box.X), boxes.Min(box => box.Y), boxes.Max(box => box.Z), boxes.Max(box => box.W));
    }
}
