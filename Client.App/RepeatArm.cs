using Client.App.Ui;
using Design.Contracts;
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

    // The same choice on another face of the part. The same face again keeps its answer: nothing would ask for a new one.
    public void Move(RepeatPlace place)
    {
        if (place == Place)
            return;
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
        FunctionTool.Choice Size(RepeatField field) => new($"{Name(field, Choice.Shape)}\n{(RepeatChoice.IsCount(field) ? RepeatTrial.Shown(Choice.Value(field)) : WindowTexts.Say("lid.size", RepeatTrial.Shown(Choice.Value(field)), unit))}", new RepeatFieldAction(field));
        FunctionTool.Choice Mode(string mode, string text) => new(WindowTexts.Say(text), new RepeatChoiceAction(Choice with { Mode = mode }), Choice.Mode == mode);
        // A hole at the edge of the face is open at its side, and the engine refuses it: the first choice of a hole takes margins.
        FunctionTool.Choice Shape(string shape, string text) => new(First(WindowTexts.Say(text)),
            new RepeatChoiceAction(shape == RepeatShapeCommand.Hole && Choice is { Margin: 0, Low: null or 0, High: null or 0 } ? Choice with { Shape = shape, Margin = 5, Low = 5, High = 5 } : Choice with { Shape = shape }), Choice.Shape == shape);
        List<FunctionTool.Row> rows =
        [
            new(null, [Shape(RepeatShapeCommand.Rib, "repeat.rib"), Shape(RepeatShapeCommand.Groove, "repeat.groove"), Shape(RepeatShapeCommand.Hole, "repeat.hole"),
                new(WindowTexts.Say("repeat.grid"), new RepeatChoiceAction(Choice with { Grid = !Choice.Grid, Skip = null }), Choice.Grid)]),
            new(null, [Size(RepeatField.Width), Size(RepeatField.Height), Size(Choice.Mode == RepeatShapeCommand.FixedCount ? RepeatField.Count : RepeatField.Pitch)]),
        ];
        // Three in a line: on the small phone a taller card hides the copies that a tap takes out.
        List<FunctionTool.Choice> second = [];
        if (Choice.Mode == RepeatShapeCommand.Fixed)
            second.Add(Size(RepeatField.Count));
        if (Choice.Grid && Choice.Mode != RepeatShapeCommand.FixedCount)
            second.Add(Size(RepeatField.Pitch2));
        if (Choice.Grid && Choice.Mode != RepeatShapeCommand.Spacing)
            second.Add(Size(RepeatField.Count2));
        second.Add(Size(RepeatField.Margin));
        if (Place?.Across is not null)
            second.Add(new(WindowTexts.Say("repeat.turn"), new RepeatChoiceAction(Choice with { Turned = !Choice.Turned, Skip = null }), Choice.Turned));
        second.Add(new(WindowTexts.Say(More ? "repeat.less" : "repeat.more"), new RepeatButtonAction(RepeatButton.More)));
        if (Choice.Skip is { } skip)
            second.Add(new(WindowTexts.Say("repeat.put-back", skip.Split(',').Length), new RepeatChoiceAction(Choice with { Skip = null })));
        rows.AddRange(second.Chunk(3).Select(line => new FunctionTool.Row(null, line)));
        if (More)
        {
            rows.Add(new(null, [Mode(RepeatShapeCommand.Spacing, "repeat.mode-spacing"), Mode(RepeatShapeCommand.FixedCount, "repeat.mode-count"), Mode(RepeatShapeCommand.Fixed, "repeat.mode-fixed")]));
            rows.Add(new(null, Choice.Grid ? [Size(RepeatField.Clearance)] : [Size(RepeatField.Low), Size(RepeatField.High), Size(RepeatField.Clearance)]));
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
        return new(WindowTexts.Say("tool.repeat"), _trial.Waits((Place!, Choice), "repeat.no-trial") is { } waits ? [waits] : [.. Trial!.Lines(unit), .. Trial.Copies > 1 && (More || Choice.Grid) ? [WindowTexts.Say("repeat.tap-out")] : (string[])[]], last) { Cross = new RepeatButtonAction(RepeatButton.Close), Rows = rows };
    }

    // The copy at a point of the part goes out, as the hand of Skip. False when there is no copy.
    public bool LeaveOut((double X, double Y, double Z) hit, BodyPlacement at)
    {
        if (Place is not { } place || Trial is not { } trial || RepeatCopies.At(trial, place, hit, at) is not { } number)
            return false;
        Choice = Choice with { Skip = RepeatCopies.Without(Choice.Skip, number) };
        return true;
    }

    private static string First(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    public static string Name(RepeatField field, string shape = RepeatShapeCommand.Rib) => WindowTexts.Say(field switch
    {
        RepeatField.Width => "repeat.width",
        RepeatField.Height when shape != RepeatShapeCommand.Rib => "repeat.depth",
        RepeatField.Height => "repeat.height",
        RepeatField.Pitch => "repeat.pitch",
        RepeatField.Count => "repeat.count",
        RepeatField.Margin => "repeat.margin",
        RepeatField.Low => "repeat.low",
        RepeatField.High => "repeat.high",
        RepeatField.Pitch2 => "repeat.pitch2",
        RepeatField.Count2 => "repeat.count2",
        _ => "repeat.clearance",
    });
}
