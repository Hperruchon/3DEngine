using Design.Contracts;
using Design.Core.Queries;

namespace Client.App;

// ADR-0229 item 3 (phase R49, TASK-0541): the count of the overlaps of the status line. The host asks CheckInterference for each
// live body after each change of the bodies, off the thread of the frame, one check at a time. Until a check ends, the status
// line keeps the count of the last check that ended; before the first, the count is 0. The check holds the serial lock of the
// session, so it has a tenth of the full limit of work (about 1 s on the computer of the owner); a check that does not end gives
// null, and the status line says so. The count is presentation (ADR-0007): the window reads it, and sends nothing.
// ADR-0245 item 8 (phase P12, TASK-0558): a pair of bodies whose overlap is a fault, with the lower identifier first.
internal readonly record struct OverlapPair(Guid A, Guid B)
{
    public static OverlapPair Of(Guid a, Guid b) => a.CompareTo(b) <= 0 ? new(a, b) : new(b, a);
}

internal sealed class OverlapCheck
{
    // Item 3: a tenth of the limit of a check of a client.
    public const long Work = CheckInterferenceQuery.FullWork / 10;

    // Items 1 and 3: the check of each live body. ADR-0239 item 1 (phase P11e, TASK-0552): an overlap of the two bodies of a joint is
    // a fault too, and their contact is not.
    public static CheckInterferenceQuery Query { get; } = new() { WorkLimit = Work };

    private object? _session;
    private long _version = -1;
    private Task? _reading;
    private Func<(int? Count, IReadOnlyList<OverlapPair>? Pairs)>? _answer;
    private int _readingOrdinal;
    private int? _last = 0;

    // The number of checks that started, for a test. ADR-0245 item 8 (phase P12, TASK-0558): the ordinal of the last check that
    // started, which SizeNote reads.
    public int Computed { get; private set; }

    // ADR-0245 item 8: the ordinal of the last check that ended, and its pairs whose overlap is a fault; null when that check
    // failed. Before the first check, no pair.
    public int Ended { get; private set; }

    public IReadOnlyList<OverlapPair>? Pairs { get; private set; } = [];

    // Row B2.9 (TASK-0676): true when the last check read the present bodies and ended, and true when it stopped with a fault or gave no answer.
    public bool Current => _reading is null;

    public bool Stopped { get; private set; }

    // ADR-0245 item 8: the pairs whose overlap is a fault, from the answer of a check, each with the lower identifier first; null
    // when the check failed.
    public static IReadOnlyList<OverlapPair>? FaultPairs(QueryResult<InterferenceInfo> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Error is null && result.Result is { } info
            ? [.. info.Pairs.Where(pair => pair.Fault).Select(pair => OverlapPair.Of(pair.BodyIdA, pair.BodyIdB))]
            : null;
    }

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
        ArgumentNullException.ThrowIfNull(check);
        return Read(session, version, () =>
        {
            var count = check();
            return (count, () => (count.Result, null));
        });
    }

    // ADR-0245 item 8: the same count, from a check that gives its pairs, so a note of an edit can name the new pairs.
    public int? Check(object session, long version, Func<Task<IReadOnlyList<OverlapPair>?>> check)
    {
        ArgumentNullException.ThrowIfNull(check);
        return Read(session, version, () =>
        {
            var pairs = check();
            return (pairs, () => (pairs.Result?.Count, pairs.Result));
        });
    }

    // The task of a check and the reader of its answer, which runs only on a task that ended with no fault.
    private int? Read(object session, long version, Func<(Task Task, Func<(int? Count, IReadOnlyList<OverlapPair>? Pairs)> Answer)> check)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_reading is { IsCompleted: true } done)
        {
            if (done.IsCompletedSuccessfully)
                (_last, Pairs) = _answer!();
            _ = done.Exception;
            Stopped = !done.IsCompletedSuccessfully || Pairs is null;
            (_reading, _answer) = (null, null);
            Ended = _readingOrdinal;
        }

        if ((!ReferenceEquals(_session, session) || _version != version) && _reading is null)
        {
            (_session, _version) = (session, version);
            (_reading, _answer) = check();
            Computed++;
            _readingOrdinal = Computed;
        }

        return _last;
    }
}
