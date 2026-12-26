using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Numeric;
using Client.Core.Picking;
using Design.Contracts;
using Design.Core.Commands;
using Codes = Design.Core.DiagnosticCodes;

namespace Client.App;

// Row B3.4 (TASK-0691, C27): the taps and the buttons of the card « Arrondir ». Each one is one command, so the undo takes one back.
internal sealed partial class WindowDispatch
{
    internal RoundArm RoundArm { get; } = new();

    // The card shows while its part is in the hand. An open pad has its place.
    public void ShowRound(WindowFrame pieces, Camera camera, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        if (RoundArm.Body is { } body && (Selection != body || !_scene.LiveBodies.Any(live => live.Id == body && live.Visible)))
            RoundArm.End();
        RoundArm.Follow(_host, _steps.LogCount);
        pieces.RoundTool.Show(RoundArm.Lines, camera, width, height);
        if (RoundArm.Body is { } shown && pieces.NumberPad.Pad is null)
            pieces.FunctionTool.Show(shown, RoundArm.Sheet(_host.Session.LengthUnit), []);
    }

    // An edge that is in the hand is the first tap.
    private void OpenRound(RoundAction action)
    {
        var (face, edge) = _actions.Selection == action.Body ? (_actions.Face, _actions.Edge) : (null, null);
        EndArms();
        _ui.Pieces.NumberPad.End(null);
        if (_actions.Selection != action.Body)
            _actions.Select(action.Body);
        RoundArm.Open(_host.Session, action.Body, action.Step, face);
        if (edge is { } first && RoundArm.Step is null)
        {
            RoundArm.Follow(_host, _steps.LogCount);
            TurnEdge(FitChecks.Names([first.First, first.Second]));
        }
    }

    // True when the card took the tap. A tap on a face ends the tool and selects as before.
    private bool TakeRoundTap(Intent intent, bool held)
    {
        if (RoundArm.Body is not { } body)
            return false;
        if (intent is CancelIntent { ByKey: true })
        {
            RoundArm.End();
            return true;
        }

        if (intent is not SelectIntent tap)
            return false;
        PickHit? hit = Pick(tap.X, tap.Y) is { } on && on.Id == body ? on : null;
        var window = _port.Extent;
        if (RoundArm.Edges?.At(Camera, window.width, window.height, tap.X, tap.Y, hit, RoundArm.Chosen, RoundArm.StepValue) is { } edge)
        {
            if (held)
                _line.Text = AcceptHold.Text;
            else
                TurnEdge(edge);
            return true;
        }

        if (hit is not null && RoundArm.Edges is not null)
        {
            RoundArm.End();
            return false;
        }

        RoundArm.Note = WindowTexts.Say("round.no-edge");
        return true;
    }

    private void TurnEdge(string edge)
    {
        if (PartEdges.Has(RoundArm.Chosen, edge))
        {
            List<string> left = [.. RoundArm.Chosen.Where(other => PartEdges.Key(other) != PartEdges.Key(edge))];
            Set(left, RoundArm.StepValue, null);
            return;
        }

        var line = RoundArm is { Bevel: false, StepBevel: false, Edges: { } edges } ? edges.Line(edge, RoundArm.Chosen) : [edge];
        Add(line, line.Count > 1 ? WindowTexts.Say("round.line", line.Count) : null);
    }

    // The same kind and value go into the step in the hand. Others make a new step, and the engine tells when a corner cannot have the two.
    private void Add(IReadOnlyList<string> edges, string? note)
    {
        List<string> more = [.. edges.Where(edge => !PartEdges.Has(RoundArm.Chosen, edge))];
        if (RoundArm.Extends)
        {
            Set([.. RoundArm.Chosen, .. more], RoundArm.StepValue, note);
            return;
        }

        var (body, text) = (RoundArm.Body!.Value, string.Join('|', more));
        Command command = RoundArm.Bevel ? new ChamferEdgesCommand { GroupId = Guid.NewGuid(), BodyId = body, Edges = text, Size = RoundArm.Value }
            : new RoundEdgesCommand { GroupId = Guid.NewGuid(), BodyId = body, Edges = text, Radius = RoundArm.Value };
        if (SendRound(body, command, command.CommandId, RoundArm.Bevel ? "step.chamfer-edges" : "step.round-edges", note, more))
            RoundArm.Take(command.CommandId, command.CommandId);
    }

    // The whole new list of the step. With no edge the step goes.
    private void Set(IReadOnlyList<string> edges, double value, string? note)
    {
        if (RoundArm is not { Body: { } body, Step: { } step })
            return;
        var text = string.Join('|', edges);
        Command command = edges.Count == 0 ? new RemoveFeatureCommand { GroupId = Guid.NewGuid(), FeatureId = step }
            : RoundArm.StepBevel ? new SetChamferCommand { GroupId = Guid.NewGuid(), ChamferId = step, Edges = text, Size = value }
            : new SetRoundCommand { GroupId = Guid.NewGuid(), RoundId = step, Edges = text, Radius = value };
        SendRound(body, command, null, edges.Count == 0 ? "round.removed" : RoundArm.StepBevel ? "step.set-chamfer" : "step.set-round", note, edges);
    }

    private bool SendRound(Guid body, Command command, Guid? made, string step, string? note, IReadOnlyList<string> edges)
    {
        _steps.ExpectGroup([command.CommandId], command.GroupId!.Value, WindowTexts.Say(step));
        var refused = _actions.Group(body, [command], made);
        _steps.Forget();
        // Annex 7: one corner has one radius. The code tells only that the corner is not square.
        RoundArm.Note = refused is not { } error ? note
            : error.Code == Codes.EdgeCorner && RoundArm is { Step: not null, Extends: false, Edges: { } before } && edges.Any(edge => before.Touches(edge, RoundArm.Chosen))
                ? WindowTexts.Say("round.other-size", LidPlan.Shown(RoundArm.StepValue), _host.Session.LengthUnit) : HollowTrial.Reason(error.Code);
        return refused is null;
    }

    private void PressRound(RoundButton button)
    {
        if (RoundArm.Body is null)
            return;
        switch (button)
        {
            case RoundButton.Done:
                RoundArm.End();
                break;
            case RoundButton.Outline:
                Add(RoundArm.Outline, null);
                break;
            case RoundButton.Corners:
                Add(RoundArm.Edges?.Corners() ?? [], null);
                break;
            case RoundButton.All:
                Set(RoundArm.Chosen, RoundArm.Value, null);
                break;
            case RoundButton.Remove:
                Set([], RoundArm.StepValue, null);
                break;
            case RoundButton.Number:
                _ui.Pieces.NumberPad.Open(new NumericPad(WindowTexts.Say("tool.round"), _host.Session.LengthUnit, new PadField(WindowTexts.Say(RoundArm.Bevel ? "round.size" : "round.radius"), LidPlan.Shown(RoundArm.Value))),
                    values => new RoundNumberAction(values[0]), NumberPad.Scope.Body);
                break;
        }
    }
}
