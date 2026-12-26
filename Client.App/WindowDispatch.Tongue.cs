using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Numeric;
using Client.Core.Picking;

namespace Client.App;

// Row B5.12 (TASK-0693, ADR-0315): the taps and the buttons of the card « Languette ».
internal sealed partial class WindowDispatch
{
    internal TongueArm TongueArm { get; } = new();

    // The card shows while its part is in the hand. An open pad has its place.
    public void ShowTongue(WindowFrame pieces, Camera camera, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        bool Live(Guid id) => _scene.LiveBodies.Any(live => live.Id == id && live.Visible);
        if (TongueArm.Body is { } body && (Selection != body || !Live(body)))
            TongueArm.End();
        if (TongueArm.Other is { } other && !Live(other))
            TongueArm.Turn(other);
        TongueArm.Follow(_host, _steps.LogCount);
        pieces.TongueTool.Show(TongueArm.Lines, TongueArm.Mark, camera, width, height);
        if (TongueArm.Body is { } shown && pieces.NumberPad.Pad is null)
            pieces.FunctionTool.Show(shown, TongueArm.Sheet(_host.Session.LengthUnit), []);
    }

    // An edge that is in the hand is the first tap.
    private void OpenTongue(TongueAction action)
    {
        var edge = _actions.Selection == action.Body ? _actions.Edge : null;
        EndArms();
        _ui.Pieces.NumberPad.End(null);
        if (_actions.Selection != action.Body)
            _actions.Select(action.Body);
        TongueArm.Open(_host.Session, action.Body, action.Step);
        if (edge is { } first && TongueArm.Step is null)
            TongueArm.Turn(FitChecks.Names([first.First, first.Second]));
    }

    // True when the card took the tap: an edge of its part, or the other part for the groove.
    private bool TakeTongueTap(Intent intent, bool held)
    {
        if (TongueArm.Body is not { } body)
            return false;
        if (intent is CancelIntent { ByKey: true })
        {
            TongueArm.End();
            return true;
        }

        if (intent is not SelectIntent tap || TongueArm.Step is not null)
            return false;
        PickHit? hit = Pick(tap.X, tap.Y);
        var window = _port.Extent;
        if (TongueArm.Edges?.At(Camera, window.width, window.height, tap.X, tap.Y, hit, [], 0) is { } edge)
        {
            if (held)
                _line.Text = AcceptHold.Text;
            else
                TongueArm.Turn(edge);
        }
        else if (hit is { } on && on.Id != body)
        {
            TongueArm.Turn(on.Id);
        }
        else
        {
            TongueArm.Note = WindowTexts.Say("round.no-edge");
        }

        return true;
    }

    private void PressTongue(TongueButton button)
    {
        if (TongueArm.Body is not { } body)
            return;
        switch (button)
        {
            case TongueButton.Close:
                TongueArm.End();
                break;
            case TongueButton.Stop:
                TongueArm.Stop();
                break;
            case TongueButton.Outline:
                TongueArm.Choose(TongueArm.Outline);
                break;
            case TongueButton.Thickness or TongueButton.Height:
                var height = button == TongueButton.Height;
                _ui.Pieces.NumberPad.Open(new NumericPad(WindowTexts.Say("tool.tongue"), _host.Session.LengthUnit, new PadField(WindowTexts.Say(height ? "tongue.height" : "tongue.thickness"), LidPlan.Shown(height ? TongueArm.Height : TongueArm.Thickness))),
                    values => new TongueNumberAction(height, values[0]), NumberPad.Scope.Body);
                break;
            case TongueButton.Make when TongueArm.Made is { } choice:
                var (commands, tongue) = TongueArm.Commands(choice);
                if (SendHollow(body, commands, choice.Step is null ? tongue : null, choice.Step is null ? "step.add-tongue" : "step.set-tongue"))
                {
                    TongueArm.End();
                    _line.Text = WindowTexts.Say(choice.Step is not null ? "tongue.changed" : choice.Other is null ? "tongue.made" : "tongue.made-pair");
                }

                break;
        }
    }
}
