using Client.App.Ui;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App;

// Row B5.3 (TASK-0685, screens.md 2.2 « Card of the lid »): the card of the lid, a state of the client (ADR-0007). A choice before
// « Créer » is only here. After it, each change of the card is a change of the lid of the document.
internal sealed class LidArm
{
    private readonly TravelCache _travel = new();
    private (object Session, int? Log, Guid Body)? _key;
    private Task<LidPlan?>? _reading;
    private LidPlan? _plan;
    private LidChoice? _choice;
    private string? _refusal;

    // The step that made the box of the open card, or null. It stays the same when the body of the box gets a new identifier.
    public Guid? Box { get; private set; }

    // Reads the box again now, for an action, and gives why the card cannot open.
    public string? Start(DocumentSession session, Guid body)
    {
        End();
        var plan = LidPlan.Read(session, body);
        if (plan is null)
            return WindowTexts.Say("lid.not-box");
        if (plan.Refusal is { } refusal)
            return refusal;
        (Box, _plan) = (plan.Box, plan);
        return null;
    }

    public void End() => (Box, _choice, _refusal) = (null, null, null);

    // The choice of the card: the one of the lid that exists, or the one of the hand.
    public LidChoice ChoiceOf(LidPlan plan) => plan.Lid is null && _choice is { } chosen ? chosen : plan.Start;

    // A choice that waits for « Créer », and why the last change is refused.
    public void Keep(LidChoice? choice, string? refusal) => (_choice, _refusal) = (choice ?? _choice, refusal);

    // The plan of the selected body, read off the frame thread one time for each change of the document. The frame keeps the old plan of
    // an open card until the new one comes. The second value is false while a read has not ended.
    public (LidPlan? Plan, bool Ended) Read(DocumentSession session, int? log, Guid body)
    {
        var key = (session, log, body);
        if (_key is { } old && old.Body != body && Box is null)
            _plan = null;
        if (_reading is { IsCompleted: true } done)
        {
            if (done.IsCompletedSuccessfully && _key == key)
                _plan = done.Result;
            _ = done.Exception;
            _reading = null;
        }

        if (_key != key && _reading is null)
        {
            _key = key;
            _reading = Task.Run(() => LidPlan.Read(session, body));
        }

        return (_plan, _key == key && _reading is null);
    }

    public FunctionTool.Sheet Sheet(LidPlan plan, DocumentSession session, long version, string? fit, IReadOnlyList<LiveBody> live)
    {
        var choice = ChoiceOf(plan);
        var made = plan.Lid is not null;
        FunctionTool.Choice Kind(string kind, string text) => new(WindowTexts.Say(text), new LidChoiceAction(plan.As(choice, kind)), choice.Kind == kind);
        FunctionTool.Choice Hold(bool held, string text) => new(WindowTexts.Say(text), new LidChoiceAction(choice with { Held = held }), choice.Held == held);
        FunctionTool.Choice Size(LidField field) => new($"{Name(field)}\n{WindowTexts.Say("lid.size", LidPlan.Shown(plan.Value(choice, field)), Unit(field))}", new LidFieldAction(field));
        var slide = choice.Kind == CutForLidCommand.Slide;
        var clip = choice.Kind == CutForLidCommand.Clip;
        var rim = LidPlan.IsRim(choice.Kind);
        var own = new List<FunctionTool.Choice>();
        foreach (var field in LidPlan.OwnFields(choice.Kind))
            own.Add(Size(field));
        // An open lid has a small card, so the person sees the lid on a phone too.
        var rows = new List<FunctionTool.Row>
        {
            new(null, [Kind(CutForLidCommand.Slide, "lid.slide"), Kind(CutForLidCommand.Rim, "lid.rim"), Kind(CutForLidCommand.Clip, "lid.clip"), Kind(CutForLidCommand.Hinge, "lid.hinge")]),
            new(WindowTexts.Say("lid.sizes", Unit(LidField.Length)), [Size(LidField.Length), Size(LidField.Width), Size(LidField.Thickness)]),
            new(null, own),
        };
        if (slide || rim && !clip)
            rows.Add(new(WindowTexts.Say("lid.closed"), [Hold(false, "lid.loose"), Hold(true, "lid.caught")]));

        var lines = new List<string>();
        if (_refusal is { } refused)
            lines.Add(refused);
        if (made)
            lines.AddRange(new[] { plan.Opened ? WindowTexts.Say("lid.fits-closed") : fit, Travel(plan, session, version, live) }.OfType<string>());
        else if (slide)
        {
            lines.Add(WindowTexts.Say("lid.read-slide", LidPlan.Shown(plan.Slot(choice)), LidPlan.Shown(plan.Value(choice, LidField.Width)), LidPlan.Shown(choice.LipRise is null ? LidPlan.SlideGap : LidPlan.SlopeRoom)));
            lines.Add(WindowTexts.Say("lid.read-walls", LidPlan.Shown(plan.Wall), LidPlan.Shown(plan.WallOf(choice)), LidPlan.Shown(LidPlan.Rise(choice))));
        }
        else if (rim)
            lines.Add(plan.RimText(choice));
        else
            lines.Add(WindowTexts.Say("lid.read-hinge", LidPlan.Shown(choice.Opening)));
        if ((slide || rim) && !plan.Opened)
            lines.Add(clip ? WindowTexts.Say("lid.clip-holds") : rim && choice.Held ? WindowTexts.Say("lid.rim-catch") : LidTexts.Hold(choice.Held ? CutForLidCommand.Arms : null));
        return new(WindowTexts.Say("tool.lid"), lines,
            [!made ? new(WindowTexts.Say("lid.create"), new LidChoiceAction(choice, Make: true)) : new(WindowTexts.Say(plan.Opened ? "lid.close" : "lid.open"), new TurnLidAction(!plan.Opened)),
                .. made && (slide || clip) && !plan.Opened ? [new(WindowTexts.Say("catch.open"), new CatchAction(plan.Body))] : Array.Empty<FunctionTool.Choice>()])
        {
            Cross = new CloseLidAction(),
            Rows = plan.Opened ? [] : rows,
        };
    }

    public static string Name(LidField field) => WindowTexts.Say(field switch
    {
        LidField.Length => "lid.length",
        LidField.Width => "lid.width",
        LidField.Thickness => "lid.thickness",
        LidField.Lip => "lid.lip",
        LidField.Groove => "lid.groove",
        LidField.RimDepth => "lid.rim-depth",
        LidField.Gap => "lid.rim-gap",
        _ => "lid.opening",
    });

    public static string Unit(LidField field) => WindowTexts.Say(field == LidField.Opening ? "lid.degree" : "lid.mm");

    // The word of the travel comes from CheckTravel, as on the card of a joint.
    private string? Travel(LidPlan plan, DocumentSession session, long version, IReadOnlyList<LiveBody> live)
    {
        if (plan.Joint is not { Limits: not null } joint)
            return null;
        var (answer, pending) = _travel.Read(version, joint.Id, () => Task.Run<Design.Contracts.QueryResult<TravelInfo>?>(async () =>
            await session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint.Id }).ConfigureAwait(false)));
        var (travel, state, refusal) = TurnHandle.StateOf(answer, pending);
        return TurnHandle.Note(state, travel, refusal, live);
    }
}
