using System.Diagnostics;
using Client.App.Ui;
using Design.Core.Commands;

namespace Client.App;

// Row B6.4 (TASK-0689): the row of ribs in the hand, a state of the client (ADR-0007). Each choice is tried on a copy of the document,
// off the thread of the frame and one at a time, so the card tells the answer of the engine and nothing is in the document.
internal sealed class RepeatArm : IDisposable
{
    private static readonly TimeSpan Slow = TimeSpan.FromSeconds(1);

    private (long? Log, RepeatPlace Place, RepeatChoice Choice)? _asked;
    private (long? Log, RepeatPlace Place, RepeatChoice Choice)? _answered;
    private Task<RepeatTrial?>? _work;
    private CancellationTokenSource? _stop;
    private Stopwatch _since = new();
    private bool _stopped;

    // Waits for the tap of its face.
    public PartArm Tap { get; } = new();

    public RepeatPlace? Place { get; private set; }

    public RepeatChoice Choice { get; private set; } = new();

    // The choice of a row before the person changed it, or null for a new row.
    public RepeatChoice? Loaded { get; private set; }

    public bool More { get; private set; }

    // The last answer, or null. Stale is true while the document or the choice is newer than it.
    public RepeatTrial? Trial { get; private set; }

    // For a test: no answer waits.
    public bool Settled { get; private set; }

    public bool Active => Place is not null || Tap.Body is not null;

    public void Open(RepeatPlace place, RepeatChoice? loaded)
    {
        End();
        (Place, Loaded, Choice, More) = (place, loaded, loaded ?? new RepeatChoice(), false);
    }

    // The same choice on another face of the part.
    public void Move(RepeatPlace place) => (Place, Trial) = (place, null);

    public void Choose(RepeatChoice choice) => Choice = choice;

    public void Fold() => More = !More;

    public void Stop()
    {
        _stopped = true;
        _stop?.Cancel();
    }

    public void End()
    {
        Tap.End();
        _stop?.Cancel();
        (Place, Loaded, Trial, _asked, _answered, _stopped, Settled) = (null, null, null, null, null, false, false);
    }

    public void Dispose()
    {
        _stop?.Cancel();
        _stop?.Dispose();
    }

    // One time for each frame: takes the answer, and asks again after a change.
    public void Follow(ISessionHost host, long? log)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (Place is not { } place)
            return;
        var now = (log, place, Choice);
        if (_work is { IsCompleted: true } done)
        {
            if (done.IsCompletedSuccessfully && _asked is not null)
                (Trial, _answered) = (done.Result, _asked);
            else if (done.IsFaulted && _asked is not null)
                (Trial, _answered, _stopped) = (null, _asked, true);
            _work = null;
        }

        if (_asked is { } asked && asked != now)
        {
            _stopped = false;
            _stop?.Cancel();
        }

        Settled = _work is null && _asked == now;
        if (_work is not null || Settled)
            return;
        _stop?.Dispose();
        _stop = new CancellationTokenSource();
        var (stop, choice) = (_stop.Token, Choice);
        (_asked, _since) = (now, Stopwatch.StartNew());
        _work = Task.Run(() => host.Try(copy => RepeatTrial.Run(copy, place, choice, stop), stop), CancellationToken.None);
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

        var slow = _work is not null && _since.Elapsed > Slow;
        var fresh = _answered is { } answered && answered == (_asked?.Log, Place!, Choice);
        List<FunctionTool.Choice> last = [];
        if (slow && !_stopped)
            last.Add(new(WindowTexts.Say("repeat.stop"), new RepeatButtonAction(RepeatButton.Stop)));
        // « Créer » stays while no answer refuses the choice: the engine checks it again.
        if (!(fresh && Trial?.Code is not null))
            last.Add(new(WindowTexts.Say(Loaded is null ? "repeat.create" : "repeat.change"), new RepeatButtonAction(RepeatButton.Make), Loaded != Choice));
        else
            last.Add(new(WindowTexts.Say("repeat.close"), new RepeatButtonAction(RepeatButton.Close)));
        return new(WindowTexts.Say("tool.repeat"), Lines(unit, slow, fresh), last) { Cross = new RepeatButtonAction(RepeatButton.Close), Rows = rows };
    }

    private IReadOnlyList<string> Lines(string unit, bool slow, bool fresh)
    {
        if (_stopped)
            return [WindowTexts.Say("repeat.stopped")];
        if (slow)
            return [WindowTexts.Say("repeat.slow", (int)_since.Elapsed.TotalSeconds)];
        if (Trial is null)
            return [WindowTexts.Say(fresh ? "repeat.no-trial" : "repeat.calculating")];
        return _answered?.Log != _asked?.Log ? [WindowTexts.Say("repeat.stale")] : Trial.Lines(unit);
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
