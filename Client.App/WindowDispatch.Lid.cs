using Client.App.Ui;
using Client.Core.Numeric;
using Design.Contracts;

namespace Client.App;

// Row B5.3 (TASK-0685): the actions of the card of the lid.
internal sealed partial class WindowDispatch
{
    internal LidArm LidArm { get; } = new();

    // A size of a box that moves its lid is one step of the window with the text of the size.
    private static BodyActions Joined(WindowParts parts)
    {
        parts.Actions.Joined = parts.Steps.ExpectWith;
        return parts.Actions;
    }

    // The card shows while its box, its lid or the pin is in the hand. An open pad has its place.
    public void ShowLid(FunctionTool card, long version)
    {
        ArgumentNullException.ThrowIfNull(card);
        _ui.Commands.LidInDraw = false;
        if (Selection is not { } body)
        {
            LidArm.End();
            return;
        }

        var (plan, ended) = LidArm.Read(_host.Session, _steps.LogCount, body);
        _ui.Commands.LidInDraw = plan is { Refusal: null, Lid: null };
        if (LidArm.Box is not { } box)
            return;
        if (ended && (plan is not { Refusal: null } || plan.Box != box))
            LidArm.End();
        else if (plan is { Refusal: null } && _ui.Pieces.NumberPad.Pad is null)
            card.Show(body, LidArm.Sheet(plan, _host.Session, version, plan.Lid is { } lid ? Fits.Worst([plan.Body, lid, plan.Pin ?? lid], _scene.LiveBodies, _ui.Pieces.Texts) : null, _scene.LiveBodies), []);
    }

    private void OpenLid(Guid body)
    {
        EndArms();
        _actions.Select(body);
        _line.Text = LidArm.Start(_host.Session, body);
    }

    private void OpenLidField(LidField field)
    {
        if (PlanNow() is not { } plan)
            return;
        var choice = LidArm.ChoiceOf(plan);
        _ui.Pieces.NumberPad.Open(new NumericPad(WindowTexts.Say("tool.lid"), LidArm.Unit(field), new PadField(LidArm.Name(field), LidPlan.Shown(plan.Value(choice, field)))),
            values => new LidChoiceAction(choice, field, values[0]), NumberPad.Scope.Body);
    }

    // A choice before « Créer » stays in the card. A choice of a lid that exists goes to the document as one step.
    private void ChooseLid(LidChoiceAction action)
    {
        if (PlanNow() is not { } plan)
            return;
        var choice = action.Field is { } field ? plan.With(action.Choice, field, action.Value) : action.Choice;
        var refused = plan.Fault(choice, action.Field);
        if (refused is null && (action.Make || plan.Lid is not null))
        {
            refused = SendLid(plan.Commands(choice, Guid.NewGuid()), plan.Lid is null ? "step.lid" : "step.lid-set");
            if (refused is null && Selection == plan.Body && LidPlan.Read(_host.Session, plan.Body) is { } next)
                _actions.Select(next.Body);
        }

        LidArm.Keep(refused is null ? choice : null, action.Field is null ? refused : null);
        if (action.Field is not null)
            _ui.Pieces.NumberPad.End(refused);
    }

    private void SlantLip(Guid box)
    {
        if (LidPlan.Read(_host.Session, box) is { Slanted: { } choice } plan && SendLid(plan.Commands(choice, Guid.NewGuid()), "step.lid-set") is { } refused)
            _line.Text = refused;
    }

    private void TurnLid(bool open)
    {
        if (PlanNow() is { } plan)
            LidArm.Keep(null, SendLid(plan.Turn(open, Guid.NewGuid()), open ? "step.lid-open" : "step.lid-close"));
    }

    // The plan of this moment: an agent can change the box between two frames.
    private LidPlan? PlanNow()
    {
        if (LidArm.Box is { } box && Selection is { } body && LidPlan.Read(_host.Session, body) is { Refusal: null } plan && plan.Box == box)
            return plan;
        LidArm.End();
        _ui.Pieces.NumberPad.End(null);
        return null;
    }

    private string? SendLid(IReadOnlyList<Command> commands, string step)
        => commands.Count == 0 ? null : SendUnit(commands, commands[0].GroupId!.Value, WindowTexts.Say(step));

    // One group of the window with the text of its step; null when it applied.
    private string? SendUnit(IReadOnlyList<Command> commands, Guid group, string text)
    {
        _steps.ExpectGroup([.. commands.Select(command => command.CommandId)], group, text);
        if (_actions.SendGroup(commands) is not { } refused)
            return null;
        _steps.Forget();
        return refused;
    }
}
