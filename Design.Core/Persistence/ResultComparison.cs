using Design.Values;

namespace Design.Core.Persistence;

// ADR-0408 item 4 (row S4.3, TASK-0823): what changed between two results of one query, for example before and after another motor. It has each line and each number of the
// two, with the same name for the same thing. A line or a number that one result does not have is null there: it is never 0. No word says which result is better.
public sealed record ResultComparison(Verdict Before, Verdict After, IReadOnlyList<LineChange> Lines, NotCountedChange NotCounted)
{
    // The lines have the order of the later result, and then come the ones that it does not have any more.
    public static ResultComparison Of(CalculationAnswer before, CalculationAnswer after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        return new(before.Verdict, after.Verdict,
            [.. Pairs(before.Lines, after.Lines, line => line.Name).Select(pair => new LineChange((pair.After ?? pair.Before)!.Name, pair.Before, pair.After,
                [.. Pairs(pair.Before?.Numbers ?? [], pair.After?.Numbers ?? [], number => (number.Name, number.Unit)).Select(number => new NumberChange(number.Before, number.After))]))],
            new([.. after.NotCounted.Except(before.NotCounted)], [.. before.NotCounted.Except(after.NotCounted)]));
    }

    // Two things with one name in one list go with their equals in the same order.
    private static IEnumerable<(T? Before, T? After)> Pairs<T, TName>(IReadOnlyList<T> before, IReadOnlyList<T> after, Func<T, TName> name)
        where T : class
        where TName : notnull
    {
        var rest = before.ToList();
        foreach (var item in after)
        {
            var old = rest.Find(other => name(other).Equals(name(item)));
            if (old is not null)
                rest.Remove(old);
            yield return (old, item);
        }

        foreach (var old in rest)
            yield return (old, null);
    }
}

// Null: the result of this side does not have the line.
public sealed record LineChange(string Name, ResultLine? Before, ResultLine? After, IReadOnlyList<NumberChange> Numbers);

public sealed record NumberChange(ResultNumber? Before, ResultNumber? After)
{
    // The change of two very large numbers can be above each number of JSON.
    public double? Change => After?.Value - Before?.Value is { } change && double.IsFinite(change) ? change : null;
}

// The limits that only one of the two results leaves out. A word that is better because the calculation counts less is seen here.
public sealed record NotCountedChange(IReadOnlyList<string> Now, IReadOnlyList<string> Before);
