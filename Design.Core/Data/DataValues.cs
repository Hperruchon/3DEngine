using System.Globalization;
using Design.Contracts.Data;
using Design.Core.Persistence;
using Design.Values;

namespace Design.Core.Data;

// ADR-0604 items 1, 3 and 4 (row B2.1, TASK-1205): the one check of a value, for a sheet and for a value that a person gives, and the values in
// effect of a sheet.
internal static class DataValues
{
    private const int MaxText = 1000;

    // The reason that a sheet with this list of keys cannot hold the value, or null. DataKeys.ListOf gives the name of the list.
    public static string? Fault(string list, DataValue value)
    {
        if (DataKeys.Of(list, value.Key) is not { } rule)
            return $"the key is not in the list of '{list}': {string.Join(", ", DataKeys.Of(list))}";
        return Fault(rule, value);
    }

    // The same for a value of no family, such as the mass of a body (ADR-0805 item 1).
    public static string? Fault(DataKeys.Rule rule, DataValue value)
    {
        if (ValueStates.Read(value.State) is not { } state)
            return $"the state '{value.State}' is not in the list: {string.Join(", ", ValueStates.Words)}";
        if (string.IsNullOrWhiteSpace(value.Source))
            return "a value needs its source, or the reason of its state";
        if (new[] { value.Source, value.Text, value.Condition }.Any(text => text is not null && (text.Length > MaxText || !EntryCodec.IsWellFormed(text))))
            return $"a text has more than {MaxText} characters or is not well-formed";
        if (value.Condition is { } condition && condition.Trim() != condition)
            return "the condition starts or ends with a space";
        if (value.Date is { } date && !IsDate(date))
            return $"the date '{date}' is not a day in the form yyyy-mm-dd";
        if (Units.DimensionOf(value.Unit) is not { } dimension)
            return $"the unit '{value.Unit}' is not in the table of the units";
        if (dimension != Units.DimensionOf(rule.Unit ?? "1") || (rule.Unit is null && value.Unit != "1"))
            return rule.Unit is null ? "a text has the unit 1" : $"the unit '{value.Unit}' is for a {dimension}, and the key is for a {Units.DimensionOf(rule.Unit)}";

        var numbers = new[] { value.Low, value.Value, value.High }.Where(text => text is not null).ToList();
        if (numbers.Count == 0 && value.Text is null)
            return state == ValueState.Unknown ? null : "the value has no number and no text, and only the state 'unknown' permits this";
        if (state == ValueState.Unknown)
            return "a value with the state 'unknown' has no number and no text";
        if (rule.Unit is null)
            return numbers.Count > 0 ? "the key takes a text and no number"
                : rule.Words is { } words && !words.Contains(value.Text) ? $"the text '{value.Text}' is not in the list: {string.Join(", ", words)}"
                : null;
        if (value.Text is not null)
            return "the key takes a number and no text";
        return NumberFault(numbers!, value, state, rule);
    }

    private static string? NumberFault(IReadOnlyList<string> texts, DataValue value, ValueState state, DataKeys.Rule rule)
    {
        var typed = new List<DecimalText>();
        foreach (var text in texts)
        {
            if (DecimalText.Read(text) is not { } number)
                return $"'{text}' is not a decimal number, such as 0.25";
            if (typed.Count > 0 && typed[^1].IsAbove(number))
                return $"{typed[^1].Text} is above {text}, and the order is low, value, high";
            typed.Add(number);
        }

        if (rule.Range == DataKeys.Range.Grade && typed.Any(number => number.Shortest.Contains('.', StringComparison.Ordinal) || DecimalText.Read("6")!.IsAbove(number) || number.IsAbove(DecimalText.Read("14")!)))
            return "a grade is a whole number from 6 to 14";
        var read = Units.Read(Number(value.Low), Number(value.Value), Number(value.High), state, value.Unit, rule.Unit!);
        if (rule.Range is DataKeys.Range.Part or DataKeys.Range.PartBack && (read.High ?? read.Value ?? read.Low) > 1)
            return "the number must be 1 or less: no transmission gives more work than it takes";
        return (read.Low ?? read.Value ?? read.High) switch
        {
            <= 0 when rule.Range is DataKeys.Range.AboveZero or DataKeys.Range.Part => "the number must be above 0. A value that is not known is absent, and never 0",
            < 0 when rule.Range == DataKeys.Range.ZeroOrMore => "the number must be 0 or more",
            _ => null,
        };
    }

    private static DecimalText? Number(string? text) => text is null ? null : DecimalText.Read(text);

    // The numbers of a checked value in another unit of its dimension.
    public static LowHigh Numbers(DataValue value, string unit)
        => Units.Read(Number(value.Low), Number(value.Value), Number(value.High), ValueStates.Read(value.State) ?? ValueState.Unknown, value.Unit, unit);

    public static bool IsDate(string text) => DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    // An empty text is an absent one.
    public static string? Known(string? text) => string.IsNullOrEmpty(text) ? null : text;

    // Two values with one place take the place of each other.
    public static bool SamePlace(DataValue a, DataValue b) => a.Key == b.Key && a.Condition == b.Condition;

    // Item 3: the values of the sheet as the project uses them. A value that a person gives with a condition replaces the value with the same
    // condition. With no condition, it replaces each value of its key in the text.
    public static IReadOnlyList<DataValue> InEffect(DataSheetRecord sheet)
        => [.. DataSheetText.Read(sheet.Text).Sheet!.Values
            .Where(value => !sheet.Changes.Any(change => SamePlace(change, value) || (change.Key == value.Key && change.Condition is null)))
            .Concat(sheet.Changes)
            .OrderBy(value => value.Key, StringComparer.Ordinal).ThenBy(value => value.Condition, StringComparer.Ordinal)];
}
