using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Numeric;
using Design.Contracts.Sketch;

namespace Client.App;

// Row B6.4 (TASK-0689): the actions of the card of the repeat.
internal sealed partial class WindowDispatch
{
    internal RepeatArm RepeatArm { get; } = new();

    // The card shows while its part is in the hand. An open pad has its place.
    public void ShowRepeat(WindowFrame pieces, Camera camera, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        if ((RepeatArm.Tap.Body ?? RepeatArm.Place?.Body) is { } body && (Selection != body || !_scene.LiveBodies.Any(live => live.Id == body && live.Visible)))
        {
            if (RepeatArm.Tap.Body is not null)
                _line.Text = null;
            RepeatArm.End();
        }

        RepeatArm.Follow(_host, _steps.LogCount);
        pieces.RepeatTool.Show(RepeatArm.Place is null ? null : RepeatArm.Trial, camera, width, height);
        if (RepeatArm.Place is { } place && pieces.NumberPad.Pad is null)
            pieces.FunctionTool.Show(place.Body, RepeatArm.Sheet(_host.Session.LengthUnit), []);
    }

    // A face that is selected is the face of the row. With no face, the next tap gives it.
    private void OpenRepeat(RepeatAction action)
    {
        var face = _actions.Selection == action.Body ? _actions.Face : null;
        EndArms();
        _ui.Pieces.NumberPad.End(null);
        if (_actions.Selection != action.Body)
            _actions.Select(action.Body);
        if (action.Row is { } row)
        {
            if (RepeatPlace.Of(_host.Session, action.Body, row) is { } found)
                RepeatArm.Open(found.Place, found.Choice);
            return;
        }

        if (face is { } flat && PlaceOf(action.Body, flat).Place is { } place)
        {
            RepeatArm.Open(place, null);
            return;
        }

        RepeatArm.Tap.Arm(action.Body);
        _line.Text = WindowTexts.Say("repeat.armed");
    }

    // The face of a new row, or the reason why it takes none.
    private (RepeatPlace? Place, string? Refused) PlaceOf(Guid body, DatumReference face)
        => _actions.FaceWays(body, face, _scene.PlacementOf(body)) is { } ways ? (new RepeatPlace(body, face, null, ways.Along, ways.Across), null) : (null, WindowTexts.Say("repeat.not-flat"));

    // True when the repeat took the tap.
    private bool TakeRepeatTap(Intent intent, bool held)
    {
        if (RepeatArm.Tap.Body is { } waits && RepeatArm.Tap.Take(intent, out var tap))
        {
            _line.Text = tap is null ? null : held ? AcceptHold.Text : FaceOfRow(waits, tap);
            return true;
        }

        if (RepeatArm.Place is { } place)
        {
            if (intent is CancelIntent { ByKey: true })
            {
                RepeatArm.End();
                return true;
            }

            // Row B6.5: a tap on a copy leaves it out.
            if (!held && intent is SelectIntent copy && Pick(copy.X, copy.Y) is { } struck && struck.Id == place.Body && RepeatArm.LeaveOut(struck.Point, _scene.PlacementOf(place.Body)))
                return true;

            // The row goes to another face of the same part with the same choice.
            if (!held && place.Row is null && intent is SelectIntent next && Pick(next.X, next.Y) is { } on && on.Id == place.Body)
            {
                _line.Text = FaceOfRow(place.Body, next);
                return true;
            }
        }

        // A tap on a rib of the part in the hand selects its face, and it opens the card of its row too.
        if (!held && intent is SelectIntent touch && Selection is { } body && Pick(touch.X, touch.Y) is { } hit && hit.Id == body && RepeatPlace.RowAt(_host.Session, hit) is { } row
            && RepeatArm.Place?.Row != row && RepeatPlace.Of(_host.Session, body, row) is { } found)
        {
            EndArms();
            RepeatArm.Open(found.Place, found.Choice);
        }

        return false;
    }

    private string? FaceOfRow(Guid body, SelectIntent tap)
    {
        if (Pick(tap.X, tap.Y) is not { } hit || hit.Id != body)
            return WindowTexts.Say("hole.not-part");
        if (_actions.FaceAt(hit) is not { } face)
            return WindowTexts.Say(_actions.IsCurved(hit) ? "repeat.not-flat" : "repeat.no-face");
        var (place, refused) = PlaceOf(body, face);
        if (place is null)
            return refused;
        if (RepeatArm.Place is null)
            RepeatArm.Open(place, null);
        else
            RepeatArm.Move(place);
        return null;
    }

    private void OpenRepeatField(RepeatField field)
    {
        if (RepeatArm.Place is not null)
        {
            _ui.Pieces.NumberPad.Open(new NumericPad(WindowTexts.Say("tool.repeat"), RepeatChoice.IsCount(field) ? "" : _host.Session.LengthUnit, new PadField(RepeatArm.Name(field, RepeatArm.Choice.Shape), RepeatTrial.Shown(RepeatArm.Choice.Value(field)))),
                values => new RepeatNumberAction(field, values[0]), NumberPad.Scope.Body);
        }
    }

    private void ChooseRepeat(RepeatNumberAction action)
    {
        var next = RepeatArm.Choice.With(action.Field, action.Value);
        if (next is not null)
            RepeatArm.Choose(next);
        _ui.Pieces.NumberPad.End(next is null ? WindowTexts.Say("reason.repeat-value") : null);
    }

    private void PressRepeat(RepeatButton button)
    {
        switch (button)
        {
            case RepeatButton.More:
                RepeatArm.Fold();
                break;
            case RepeatButton.Stop:
                RepeatArm.Stop();
                break;
            case RepeatButton.Close:
                RepeatArm.End();
                break;
            case RepeatButton.Make when RepeatArm.Place is { } place && RepeatArm.Loaded != RepeatArm.Choice:
                var command = place.Command(RepeatArm.Choice);
                _steps.Expect(command.CommandId, WindowTexts.Say(place.Row is null ? "step.repeat-shape" : "step.set-repeat"));
                var (refused, copies, cut) = _actions.Repeat(place.Body, command);
                _steps.Forget();
                if (refused is { } error)
                {
                    _line.Text = RepeatTrial.Refused(error.Code, error.Message, _host.Session.LengthUnit);
                    break;
                }

                _line.Text = RepeatCopies.Made(RepeatArm.Choice.Shape, copies) + (cut == 0 ? "" : " " + WindowTexts.Say("repeat.cut", cut));
                RepeatArm.End();
                break;
        }
    }

    // A new size of a part moves its rows, and the line tells their new counts.
    private string? Followed(IReadOnlyDictionary<Guid, int> before)
        => before.Count == 0 || Selection is not { } body ? null
            : RepeatPlace.Rows(_host.Session, body).Where(row => before.TryGetValue(row.Key, out var old) && old != row.Value)
                .Select(row => WindowTexts.Say("repeat.followed", row.Value, before[row.Key])).FirstOrDefault();
}
