using Engine.Contracts;
using Engine.Core.Queries;

namespace ThreeDEngine.Desktop;

// ADR-0229 item 3 (phase R49, TASK-0541): the count of the overlaps of the status line. The host asks CheckInterference for each
// live body after each change of the bodies, off the thread of the frame, one check at a time. Until a check ends, the status
// line keeps the count of the last check that ended; before the first, the count is 0. The check holds the serial lock of the
// session, so it has a tenth of the full limit of work (about 1 s on the computer of the owner); a check that does not end gives
// null, and the status line says so. The count is presentation (ADR-0007): the window reads it, and sends nothing.
internal sealed class OverlapCheck
{
    // Item 3: a tenth of the limit of a check of a client.
    public const long Work = CheckInterferenceQuery.FullWork / 10;

    // Items 1 and 3: the check of each live body. ADR-0239 item 1 (phase P11e, TASK-0552): an overlap of the two bodies of a joint is
    // a fault too, and their contact is not.
    public static CheckInterferenceQuery Query { get; } = new() { WorkLimit = Work };

    private object? _session;
    private long _version = -1;
    private Task<int?>? _reading;
    private int? _last = 0;

    // The number of checks that started, for a test.
    public int Computed { get; private set; }

    // Item 1: the count of the pairs whose overlap is a fault, from the answer of a check; null when the check failed.
    public static int? Count(QueryResult<InterferenceInfo> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Error is null && result.Result is { } info ? info.Pairs.Count(pair => pair.Fault) : null;
    }

    // The count of the last check that ended. A check starts for a new session or a new version of the bodies, when no check
    // runs. A check that throws, for example of a session that closes, keeps the last count.
    public int? Overlaps(object session, long version, Func<Task<int?>> check)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(check);
        if (_reading is { IsCompleted: true } done)
        {
            if (done.IsCompletedSuccessfully)
                _last = done.Result;
            _ = done.Exception;
            _reading = null;
        }

        if ((!ReferenceEquals(_session, session) || _version != version) && _reading is null)
        {
            (_session, _version) = (session, version);
            _reading = check();
            Computed++;
        }

        return _last;
    }
}
