using Client.App.Ui;
using Design.Core.Commands;

namespace Client.App;

// Row B6.4 (TASK-0689): the row of ribs in the hand, a state of the client (ADR-0007). Each choice is tried on a copy of the document,
// off the thread of the frame and one at a time, so the card tells the answer of the engine and nothing is in the document.
internal sealed class RepeatArm : IDisposable
{
    private readonly CopyTrial<(RepeatPlace Place, RepeatChoice Choice), RepeatTrial> _trial = new();

    // Waits for the tap of its face.
    public PartArm Tap { get; } = new();

    public RepeatPlace? Place { get; private set; }

    public RepeatChoice Choice { get; private set; } = new();

    // The choice of a row before the person changed it, or null for a new row.
    public RepeatChoice? Loaded { get; private set; }

    public bool More { get; private set; }

    public RepeatTrial? Trial => _trial.Answer;

    // No answer waits, so the card has its last size.
    public bool Settled => _trial.Settled;

    public bool Active => Place is not null || Tap.Body is not null;

    public void Open(RepeatPlace place, RepeatChoice? loaded)
    {
        End();
        (Place, Loaded, Choice, More) = (place, loaded, loaded ?? new RepeatChoice(), false);
    }

    // The same choice on another face of the part.
    public void Move(RepeatPlace place)
    {
        Place = place;
        _trial.Drop();
    }

    public void Choose(RepeatChoice choice) => Choice = choice;

    public void Fold() => More = !More;

    public void Stop() => _trial.Stop();

    public void End()
    {
        Tap.End();
        _trial.End();
        (Place, Loaded) = (null, null);
    }

    public void Dispose() => _trial.Dispose();

    // One time for each frame.
    public void Follow(ISessionHost host, long? log)
    {
        var choice = Choice;
        if (Place is { } place)
            _trial.Follow(host, log, (place, choice), (copy, stop) => RepeatTrial.Run(copy, place, choice, stop));
    }

    public FunctionTool.Sheet Sheet(string unit)
    {
        FunctionTool.Choice Size(RepeatField field) => new($"{Name(field)}\n{(field == RepeatField.Count ? RepeatTrial.Shown(Choice.Value(field)) : WindowTexts.Say("lid.size", RepeatTrial.Shown(Choice.Value(field)), unit))}", new RepeatFieldAction(field));
        FunctionTool.Choice Mode(string mode, string text) => new(WindowTexts.Say(text), new RepeatChoiceAction(Choice with { Mode = mode }), Choice.Mode == mode);
        List<FunctionTool.Row> rows = [new(null, [Size(RepeatField.Width), Size(RepeatField.Height), Size(Choice.Mode == RepeatShapeCommand.FixedCount ? RepeatField.Count : RepeatField.Pitch)])];
        List<FunctionTool.Choice> second = [Size(RepeatField.Margin)];
        if (Choice.Mode == RepeatShapeCommand.Fixed)
            second.Insert(0, Size(RepeatField.Count));
        if (Place?.Across is not null)
            second.Add(new(WindowTexts.Say("repeat.turn"), new RepeatChoiceAction(Choice with { Turned = !Choice.Turned }), Choice.Turned));
        second.Add(new(WindowTexts.Say(More ? "repeat.less" : "repeat.more"), new RepeatButtonAction(RepeatButton.More)));
        rows.Add(new(null, second));
        if (More)
        {
            rows.Add(new(null, [Mode(RepeatShapeCommand.Spacing, "repeat.mode-spacing"), Mode(RepeatShapeCommand.FixedCount, "repeat.mode-count"), Mode(RepeatShapeCommand.Fixed, "repeat.mode-fixed")]));
            rows.Add(new(null, [Size(RepeatField.Low), Size(RepeatField.High), Size(RepeatField.Clearance)]));
        }

        var fresh = _trial.Fresh((Place!, Choice));
        List<FunctionTool.Choice> last = [];
        if (_trial.Stops)
            last.Add(new(WindowTexts.Say("repeat.stop"), new RepeatButtonAction(RepeatButton.Stop)));
        // « Créer » stays while no answer refuses the choice: the engine checks it again.
        if (!(fresh && Trial?.Code is not null))
            last.Add(new(WindowTexts.Say(Loaded is null ? "repeat.create" : "repeat.change"), new RepeatButtonAction(RepeatButton.Make), Loaded != Choice));
        else
            last.Add(new(WindowTexts.Say("repeat.close"), new RepeatButtonAction(RepeatButton.Close)));
        return new(WindowTexts.Say("tool.repeat"), _trial.Waits((Place!, Choice), "repeat.no-trial") is { } waits ? [waits] : Trial!.Lines(unit), last) { Cross = new RepeatButtonAction(RepeatButton.Close), Rows = rows };
    }

    public static string Name(RepeatField field) => WindowTexts.Say(field switch
    {
        RepeatField.Width => "repeat.width",
        RepeatField.Height => "repeat.height",
        RepeatField.Pitch => "repeat.pitch",
        RepeatField.Count => "repeat.count",
        RepeatField.Margin => "repeat.margin",
        RepeatField.Low => "repeat.low",
        RepeatField.High => "repeat.high",
        _ => "repeat.clearance",
    });
}
