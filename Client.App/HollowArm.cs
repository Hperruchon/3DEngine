using Client.App.Ui;
using Design.Core;
using Design.Core.Commands;

namespace Client.App;

// Row B4.4 (TASK-0690): the hollow in the hand, a state of the client (ADR-0007). CopyTrial gives the answer of the engine to each choice.
internal sealed class HollowArm : IDisposable
{
    private readonly CopyTrial<(HollowPlace Place, HollowChoice Choice), HollowTrial> _trial = new();
    private long? _log;

    public HollowPlace? Place { get; private set; }

    public HollowChoice? Choice { get; private set; }

    // The part as it is in the document, with 2 mm for a new hollow.
    public HollowChoice? Start { get; private set; }

    public HollowTrial? Trial => _trial.Answer;

    // No answer waits, so the card has its last size.
    public bool Settled => _trial.Settled;

    public bool Active => Place is not null;

    private bool Changes => Place?.Hollow is null || Choice != Start;

    public void Open(HollowPlace place, HollowChoice start, string? side)
    {
        End();
        (Place, Start, Choice) = (place, start, side is null ? start : start with { Open = side });
    }

    public void Choose(HollowChoice choice) => Choice = choice;

    public void Stop() => _trial.Stop();

    public void End()
    {
        _trial.End();
        (Place, Choice, Start, _log) = (null, null, null, null);
    }

    public void Dispose() => _trial.Dispose();

    // One time for each frame. An agent can change the part between two frames: a card with no change of the person then takes the new values.
    public void Follow(ISessionHost host, long? log)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (Place is not { } was || Choice is not { } chosen)
            return;
        if (log != _log)
        {
            if (HollowPlace.Of(host.Session, was.Body) is not { } now || now.Place != was)
            {
                End();
                return;
            }

            if (chosen == Start)
                Choice = chosen = now.Choice;
            (Start, _log) = (now.Choice, log);
        }

        var start = Start!;
        _trial.Follow(host, log, (was, chosen), (copy, stop) => HollowTrial.Run(copy, was, chosen, start, stop));
    }

    // The words on the part, or null.
    public string? Label(string unit) => Place is { Sized: true } place && Trial is { Good: true } && _trial.Fresh((place, Choice!))
        ? WindowTexts.Say("hollow.inside", HollowTrial.Sizes(place, Choice!.Inside), unit) : null;

    public FunctionTool.Sheet Sheet(string unit)
    {
        var (place, choice) = (Place!, Choice!);
        FunctionTool.Choice Size(HollowField field) => new($"{Name(field, place.IsRound)}\n{(choice.Inside(field) > 0 ? WindowTexts.Say("lid.size", LidPlan.Shown(choice.Inside(field)), unit) : WindowTexts.Say("hollow.none"))}", new HollowFieldAction(field));
        FunctionTool.Choice Keep(string keep, string text) => new(WindowTexts.Say(text), new HollowChoiceAction(choice with { Keep = keep }), choice.Keep == keep);
        List<FunctionTool.Row> rows = [];
        if (place.Sized)
            rows.Add(new(WindowTexts.Say("hollow.sizes"), place.IsRound ? [Size(HollowField.Length), Size(HollowField.Height)] : [Size(HollowField.Length), Size(HollowField.Width), Size(HollowField.Height)]));
        rows.Add(new(WindowTexts.Say("hollow.keep"), [Size(HollowField.Wall), Keep(HollowBodyCommand.Outside, "hollow.keep-outside"), Keep(HollowBodyCommand.Inside, "hollow.keep-inside")]));

        var fresh = _trial.Fresh((place, choice));
        List<FunctionTool.Choice> last = [];
        if (_trial.Stops)
            last.Add(new(WindowTexts.Say("repeat.stop"), new HollowButtonAction(HollowButton.Stop)));
        if (fresh && Trial is { Good: true, Wall.Offer: { } inner } && !Changes)
            last.Add(new($"{WindowTexts.Say("hollow.round-inside")}\n{WindowTexts.Say("lid.size", LidPlan.Shown(inner), unit)}", new HollowButtonAction(HollowButton.RoundInside), true));
        // « Créer » stays while no answer refuses the choice: the engine checks it again.
        if (Changes && !(fresh && Trial is { Good: false }))
            last.Add(new(WindowTexts.Say(place.Hollow is null ? "repeat.create" : "repeat.change"), new HollowButtonAction(HollowButton.Make), true));
        else
            last.Add(new(WindowTexts.Say("repeat.close"), new HollowButtonAction(HollowButton.Close)));
        return new(WindowTexts.Say("tool.hollow"), _trial.Waits((place, choice), "hollow.no-trial") is { } waits ? [waits] : Trial!.Lines(place, choice, unit), last) { Cross = new HollowButtonAction(HollowButton.Close), Rows = rows };
    }

    public static string Name(HollowField field, bool round) => WindowTexts.Say(field switch
    {
        HollowField.Length => round ? "hollow.diameter" : "hollow.length",
        HollowField.Width => "hollow.width",
        HollowField.Height => "hollow.height",
        _ => "hollow.wall",
    });
}
