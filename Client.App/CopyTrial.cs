using System.Diagnostics;
using Client.App.Ui;
using Design.Core;

namespace Client.App;

// Rows B6.4 and B4.4: a choice of a card, tried on a copy of the document, off the thread of the frame and one at a time. So the card tells the
// answer of the engine and nothing is in the document.
internal sealed class CopyTrial<TChoice, TAnswer> : IDisposable
    where TChoice : struct
    where TAnswer : class
{
    private static readonly TimeSpan Slow = TimeSpan.FromSeconds(1);

    private (long? Log, TChoice Choice)? _asked;
    private (long? Log, TChoice Choice)? _answered;
    private Task<TAnswer?>? _work;
    private CancellationTokenSource? _stop;
    private Stopwatch _since = new();
    private bool _stopped;

    // The last answer, or null. It is of an older choice or document while Fresh is false.
    public TAnswer? Answer { get; private set; }

    // No answer waits.
    public bool Settled { get; private set; }

    public bool Stops => _work is not null && _since.Elapsed > Slow && !_stopped;

    // One time for each frame: takes the answer, and asks again after a change.
    public void Follow(ISessionHost host, long? log, TChoice choice, Func<DocumentSession, CancellationToken, Task<TAnswer>> run)
    {
        ArgumentNullException.ThrowIfNull(host);
        var now = (log, choice);
        if (_work is { IsCompleted: true } done)
        {
            if (done.IsCompletedSuccessfully && _asked is not null)
                (Answer, _answered) = (done.Result, _asked);
            else if (done.IsFaulted && _asked is not null)
                (Answer, _answered, _stopped) = (null, _asked, true);
            _work = null;
        }

        if (_asked is { } asked && !asked.Equals(now))
        {
            _stopped = false;
            _stop?.Cancel();
        }

        Settled = _work is null && _asked is { } same && same.Equals(now);
        if (_work is not null || Settled)
            return;
        _stop?.Dispose();
        _stop = new CancellationTokenSource();
        var stop = _stop.Token;
        (_asked, _since) = (now, Stopwatch.StartNew());
        _work = Task.Run(() => host.Try(copy => run(copy, stop), stop), CancellationToken.None);
    }

    // The answer is the one of this choice.
    public bool Fresh(TChoice choice) => _answered is { } answered && answered.Equals((_asked?.Log, choice));

    // The line of a card while the answer is not there, or null. None is the text of a host that tries nothing.
    public string? Waits(TChoice choice, string none)
        => _stopped ? WindowTexts.Say("repeat.stopped")
            : _work is not null && _since.Elapsed > Slow ? WindowTexts.Say("repeat.slow", (int)_since.Elapsed.TotalSeconds)
            : Answer is null ? WindowTexts.Say(Fresh(choice) ? none : "repeat.calculating")
            : _answered?.Log != _asked?.Log ? WindowTexts.Say("repeat.stale") : null;

    public void Stop()
    {
        _stopped = true;
        _stop?.Cancel();
    }

    public void Drop() => Answer = null;

    public void End()
    {
        _stop?.Cancel();
        (Answer, _asked, _answered, _stopped, Settled) = (null, null, null, false, false);
    }

    public void Dispose()
    {
        _stop?.Cancel();
        _stop?.Dispose();
    }
}
