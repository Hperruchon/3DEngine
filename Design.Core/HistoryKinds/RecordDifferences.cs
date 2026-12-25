using Design.Contracts;

namespace Design.Core.HistoryKinds;

// ADR-0297 item 6 (P0.287, TASK-0657): the live records of each kind before the commands of a fork and after them. Each difference of
// a preview comes from here.
public sealed class RecordDifferences
{
    private readonly RecordKinds _kinds;
    private readonly IReadOnlyDictionary<Type, IReadOnlyList<IDesignRecord>> _before;
    private readonly IReadOnlyDictionary<Type, IReadOnlyList<IDesignRecord>> _after;

    internal RecordDifferences(RecordKinds kinds, IReadOnlyDictionary<Type, IReadOnlyList<IDesignRecord>> before, IReadOnlyDictionary<Type, IReadOnlyList<IDesignRecord>> after)
        => (_kinds, _before, _after) = (kinds, before, after);

    // The records of each kind of the list, copied, for one side.
    internal static IReadOnlyDictionary<Type, IReadOnlyList<IDesignRecord>> Copy(RecordKinds kinds, IDocumentView document)
        => kinds.List.ToDictionary(kind => kind.Record, kind => kind.Copy(document));

    public IReadOnlyList<T> Before<T>() where T : class, IDesignRecord => (IReadOnlyList<T>)_before[typeof(T)];

    public IReadOnlyList<T> After<T>() where T : class, IDesignRecord => (IReadOnlyList<T>)_after[typeof(T)];

    // The records of one kind that the commands add, remove and change, each list in the order of the identifiers.
    public (IReadOnlyList<T> Added, IReadOnlyList<T> Removed, IReadOnlyList<(T Before, T After)> Changed) Of<T>()
        where T : class, IDesignRecord
    {
        var kind = (RecordKind<T>)_kinds.Of(typeof(T));
        var was = Before<T>().ToDictionary(record => record.Id);
        var now = After<T>().ToDictionary(record => record.Id);
        return (
            [.. now.Values.Where(record => !was.ContainsKey(record.Id)).OrderBy(record => record.Id)],
            [.. was.Values.Where(record => !now.ContainsKey(record.Id)).OrderBy(record => record.Id)],
            [.. now.Values
                .Where(record => was.TryGetValue(record.Id, out var old) && !kind.Same(old, record))
                .OrderBy(record => record.Id)
                .Select(record => (was[record.Id], record))]);
    }
}
