using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Numeric;
using Design.Contracts;

namespace Client.App;

// Row B4.4 (TASK-0690): the actions of the card « Vider ».
internal sealed partial class WindowDispatch
{
    internal HollowArm HollowArm { get; } = new();

    // The card shows while its part is in the hand. An open pad has its place.
    public void ShowHollow(WindowFrame pieces, Camera camera, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        if (HollowArm.Place?.Body is { } body && (Selection != body || !_scene.LiveBodies.Any(live => live.Id == body && live.Visible)))
            HollowArm.End();
        HollowArm.Follow(_host, _steps.LogCount);
        var unit = _host.Session.LengthUnit;
        // On an upright display the part is small above the card, and the card has the same sizes.
        pieces.HollowTool.Show(HollowArm.Trial?.Faces ?? [], width < height ? null : HollowArm.Label(unit), camera, width, height);
        if (HollowArm.Place is { } place && pieces.NumberPad.Pad is null)
            pieces.FunctionTool.Show(place.Body, HollowArm.Sheet(unit), []);
        ClearOfCard(TongueArm.Body ?? RoundArm.Body ?? HollowArm.Place?.Body ?? RepeatArm.Place?.Body, TongueArm.Body is not null ? TongueArm.Settled : RoundArm.Body is not null ? RoundArm.Settled : HollowArm.Place is null ? RepeatArm.Settled : HollowArm.Settled, camera, width, height);
    }

    // The top of the card that the part already left, or null, and the top in the last frame: a new card takes two frames to have its size.
    private float? _cardTop;
    private float _cardLast;
    private Guid? _cardBody;
    private int _away;

    // On an upright display the card covers the lower half, so the part goes above it one time, and again when the card grows.
    private void ClearOfCard(Guid? body, bool settled, Camera camera, double width, double height)
    {
        if (body is not { } id)
        {
            // The card is away, so the part takes the free place again: the panels of the window need some frames to have their place.
            if (_cardTop is null || ++_away < 4)
                return;
            if (_cardBody is { } left && _scene.BoxOf(left) is { } whole)
                camera.Frame(whole.Min, whole.Max, (float)(width / height), _ui.FreePart());
            _cardTop = null;
            return;
        }

        _away = 0;

        if (!settled || width >= height || _ui.Pieces.FunctionTool.Rectangle is not { } card || _ui.Pieces.NumberPad.Pad is not null || _scene.BoxOf(id) is not { } box)
            return;
        var steady = card.Y == _cardLast;
        _cardLast = card.Y;
        if (!steady || card.Y > (_cardTop ?? float.MaxValue) - 8f)
            return;
        _cardTop = card.Y;
        _cardBody = id;
        var free = _ui.FreePart();
        var low = Math.Max(free.Y0, 1.0 - (2.0 * (card.Y - 8f) / height));
        if (free.Y1 - low > 0.2)
            camera.Frame(box.Min, box.Max, (float)(width / height), (free.X0, low, free.X1, free.Y1));
    }

    // A flat side of the box that is selected is the first open side.
    private void OpenHollow(HollowAction action)
    {
        var face = _actions.Selection == action.Body ? _actions.Face : null;
        EndArms();
        _ui.Pieces.NumberPad.End(null);
        if (_actions.Selection != action.Body)
            _actions.Select(action.Body);
        if (HollowPlace.Of(_host.Session, action.Body) is not { } found)
            _line.Text = WindowTexts.Say("hollow.no-steps");
        else if (action.Step is null || action.Step == found.Place.Hollow)
            HollowArm.Open(found.Place, found.Choice, found.Place.Hollow is null && face is { } flat && flat.FeatureId == found.Place.First ? found.Place.Side(flat.Element) : null);
    }

    // True when the card took the tap: a tap on a side of its part opens it or closes it.
    private bool TakeHollowTap(Intent intent, bool held)
    {
        if (HollowArm.Place is not { } place)
            return false;
        if (intent is CancelIntent { ByKey: true })
        {
            HollowArm.End();
            return true;
        }

        if (held || intent is not SelectIntent tap || Pick(tap.X, tap.Y) is not { } hit || hit.Id != place.Body)
            return false;
        var side = place.SideAt(_host.Session, hit, Camera);
        _line.Text = side is null ? WindowTexts.Say("hollow.no-side") : null;
        if (side is not null)
        {
            var next = HollowArm.Choice!.Turn(side);
            if (next == HollowArm.Choice)
                _line.Text = WindowTexts.Say("hollow.last-side");
            HollowArm.Choose(next);
        }

        return true;
    }

    private void OpenHollowField(HollowField field)
    {
        if (HollowArm is { Place: { } place, Choice: { } choice })
        {
            _ui.Pieces.NumberPad.Open(new NumericPad(WindowTexts.Say("tool.hollow"), _host.Session.LengthUnit, new PadField(HollowArm.Name(field, place.IsRound), LidPlan.Shown(choice.Inside(field)))),
                values => new HollowNumberAction(field, values[0]), NumberPad.Scope.Body);
        }
    }

    private void ChooseHollow(HollowNumberAction action)
    {
        var next = HollowArm.Choice?.With(action.Field, action.Value, HollowArm.Place!.IsRound);
        if (next is not null)
            HollowArm.Choose(next);
        _ui.Pieces.NumberPad.End(next is null ? WindowTexts.Say("hollow.number") : null);
    }

    private void PressHollow(HollowButton button)
    {
        if (HollowArm is not { Place: { } place, Choice: { } choice, Start: { } start })
            return;
        var made = Guid.NewGuid();
        switch (button)
        {
            case HollowButton.Stop:
                HollowArm.Stop();
                break;
            case HollowButton.Close:
                HollowArm.End();
                break;
            case HollowButton.Make when place.Commands(_host.Session, choice, start, made) is { Count: > 0 } commands:
                if (SendHollow(place.Body, commands, place.Hollow is null ? made : null, place.Hollow is null ? "step.hollow-body" : "step.set-hollow"))
                {
                    HollowArm.End();
                    _line.Text = place.Sized ? WindowTexts.Say("hollow.made", HollowTrial.Sizes(place, choice.Inside), HollowTrial.Sizes(place, choice.Outside), _host.Session.LengthUnit) : WindowTexts.Say("hollow.done");
                }

                break;
            case HollowButton.RoundInside when choice == start && HollowWall.Rebuild(_host.Session, place.Body) is { } again:
                if (SendHollow(place.Body, again.Commands, again.Body, "step.round-inside"))
                {
                    HollowArm.End();
                    _line.Text = WindowTexts.Say("hollow.rounded");
                }

                break;
        }
    }

    // One step of the window. The part that it makes is in the hand after it.
    private bool SendHollow(Guid body, IReadOnlyList<Command> commands, Guid? made, string step)
    {
        _steps.ExpectGroup([.. commands.Select(command => command.CommandId)], commands[0].GroupId!.Value, WindowTexts.Say(step));
        var refused = _actions.Group(body, commands, made);
        _steps.Forget();
        if (refused is { } error)
            _line.Text = HollowTrial.Reason(error.Code);
        return refused is null;
    }
}
