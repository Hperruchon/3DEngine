using System.Globalization;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Making;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0613 items 2 and 7 (row B7.2, TASK-1221): what the project says about how one body is made. A value with a condition is not used: nothing says
// that this part has the condition, except the length of its measured parts (ADR-0827 item 4). A value that is absent goes in the list of the missing ones, and no other value takes its place.
internal sealed class MadePart
{
    public const string Inside = "inside", Hole = "hole", Outside = "outside";
    public const string DropKey = "lipDrop";

    private const string BoughtSheet = "bought";

    // The keys that only a process with layers has. One of them is sufficient, so a sheet with some values left out is still a print.
    private static readonly string[] LayerKeys = ["firstLayer", "layer", "line", "minWall", DropKey, "plateX", "plateY", "plateZ", "cornerX", "cornerY"];

    private static readonly string[] LimitKeys = ["insideLow", "insideHigh", "outsideLow", "outsideHigh"];

    private readonly Dictionary<string, DataValue> _values = [];
    private readonly HashSet<string> _limits = [];
    private readonly List<(string Key, double UpTo, LowHigh Limit)> _long = [];
    private readonly IReadOnlyList<SizeError> _errors = [];

    private MadePart(Document document, BodyRecord body, Guid? process)
    {
        var making = MakingResults.Of(document, body).Making;
        BodyId = body.Handle.Id;
        HasMaterial = making?.MaterialId is { } material && DataSheetResults.Find(document, material) is not null;
        if (making?.Down is { } down)
        {
            var (x, y, z) = Placements.Direction(Placements.Of(body), down.X, down.Y, down.Z);
            Down = FlatGap.Point.Unit(new FlatGap.Point(x, y, z));
        }

        var own = making?.ProcessId is { } id ? DataSheetResults.Find(document, id) : null;
        var sheet = process is { } other && (own is null || !IsBought(own, DataValues.InEffect(own))) ? DataSheetResults.Find(document, other) : own;
        if (sheet is null)
            return;
        ProcessId = sheet.Id;
        var values = DataValues.InEffect(sheet);
        Bought = IsBought(sheet, values);
        Layered = values.Any(value => LayerKeys.Contains(value.Key));
        foreach (var value in values.Where(value => value.Condition is null))
            _values.TryAdd(value.Key, value);
        _limits.UnionWith(values.Where(IsLimit).Select(value => value.Key));

        // A new value with no condition does not take away a long limit of the text: only a value of the same length does.
        var text = DataSheetText.Read(sheet.Text).Sheet!;
        foreach (var value in sheet.Changes.Concat(text.Values.Where(value => !sheet.Changes.Any(change => DataValues.SamePlace(change, value)))).Where(IsLimit))
        {
            if (SizeOf(value.Condition) is { } upTo)
                _long.Add((value.Key, upTo, DataValues.Numbers(value, "mm")));
        }

        _errors = text.Errors;
    }

    // ADR-0827 item 4: the condition of a limit that comes from parts longer than the measuring piece.
    public static string UpTo(double size) => string.Create(CultureInfo.InvariantCulture, $"up to {size:0.####} mm");

    private static double? SizeOf(string? condition)
        => condition is not null && condition.StartsWith("up to ", StringComparison.Ordinal) && condition.EndsWith(" mm", StringComparison.Ordinal) && condition.Length > 9
            && double.TryParse(condition[6..^3], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var size) ? size : null;

    public static MadePart Of(Document document, BodyRecord body, Guid? process) => new(document, body, process);

    public Guid BodyId { get; }

    public Guid? ProcessId { get; }

    public bool HasMaterial { get; }

    public bool Bought { get; }

    public bool Layered { get; }

    // Down in the frame of the project, with the length 1. It is null until a person typed it or PlateFaces found it.
    public FlatGap.Point? Down { get; private set; }

    // The face on the plate, for a part with layers that PlateFaces looked at.
    public PlateFace? Plate { get; private set; }

    // The same part on its plate. A typed direction stays.
    public MadePart On(PlateFace plate, FlatGap.Point? down)
    {
        var part = (MadePart)MemberwiseClone();
        (part.Plate, part.Down) = (plate, Down ?? down);
        return part;
    }

    public bool Has(string key) => Value(key) is not null;

    // One value of the process in mm, with its two sides, or null with the key in the list of the missing ones.
    public LowHigh? Length(string key, List<MissingValue> missing)
    {
        if (Value(key) is { } value && DataValues.Numbers(value, "mm") is { } read && (read.Low ?? read.Value) is { } low && (read.High ?? read.Value) is { } high)
            return new LowHigh(low, null, high, read.State);
        missing.Add(new MissingValue(BodyId, key));
        return null;
    }

    // The two thicknesses of the layers with the weakest state, or null. The program that prepares the print takes one number, so a value with two sides is
    // missing. Layer is the thickness to use in place of the one of the process.
    public (LayerHeight Height, ValueState State)? Layers(List<MissingValue> missing, double? layer = null)
    {
        var (first, own) = (Thickness("firstLayer", missing), layer is { } other ? (other, ValueState.Standard) : Thickness("layer", missing));
        return first is { } a && own is { } b && LayerHeight.Of(a.Number, b.Number) is { } height ? (height, Weaker(a.State, b.State)) : null;
    }

    private (double Number, ValueState State)? Thickness(string key, List<MissingValue> missing)
    {
        if (Length(key, missing) is not { } read)
            return null;
        if (read.High - read.Low <= FitTable.OnLimit && LayerHeight.Of(read.Low!.Value, read.Low.Value) is not null)
            return (read.Low.Value, read.State);
        missing.Add(new MissingValue(BodyId, key));
        return null;
    }

    // The error of one size, or null with the values that are missing. Band is the width of the slot or of the hole for the two sizes. The order is:
    // the two limits, then the line of the list "errors", then the grades. A limit that exists only with a condition is missing: a grade does not
    // take its place.
    public (PartError? Error, string? Best, string? Worst) ErrorOf(string feature, double band, List<MissingValue> missing)
    {
        var side = feature == Outside ? "outside" : "inside";
        var (lowKey, highKey) = ($"{side}Low", $"{side}High");
        if (_limits.Contains(lowKey) || _limits.Contains(highKey) || Bought)
        {
            var (from, to) = (Number(lowKey, missing, value => value.Low ?? value.Value), Number(highKey, missing, value => value.High ?? value.Value));
            if (from is not { } low || to is not { } high)
                return default;

            // The two texts are two values, so the low one can be above the high one. This is a fault of the sheet, and no error comes from it.
            if (low.Number > high.Number)
            {
                missing.Add(new MissingValue(BodyId, lowKey));
                return default;
            }

            return (OfLengths((low.Number, high.Number, Weaker(low.State, high.State)), (low.State, high.State), lowKey, highKey, band), null, null);
        }

        if (_errors.Where(line => line.Error.Key == feature).ToList() is { Count: > 0 } lines)
        {
            if (lines.FirstOrDefault(line => !(Edge(line.SizeFrom) >= band - FitTable.OnLimit) && !(Edge(line.SizeTo) < band - FitTable.OnLimit)) is { } line
                && DataValues.Numbers(line.Error, "mm") is var half && (half.Low ?? half.Value) is { } best && (half.High ?? half.Value) is { } worst)
                return (PartError.OfClass(best, worst, half.State), null, null);
            missing.Add(new MissingValue(BodyId, "error for this size"));
            return default;
        }

        var end = feature == Outside ? "Outside" : "Inside";
        var (first, last) = (Number($"gradeBest{end}", missing, value => value.Low ?? value.Value), Number($"gradeWorst{end}", missing, value => value.High ?? value.Value));
        if (first is not { } fine || last is not { } coarse)
            return default;
        var (bestGrade, worstGrade) = ($"IT{(int)fine.Number}", $"IT{(int)coarse.Number}");
        if (FitTable.Width((int)fine.Number, band) is { } small && FitTable.Width((int)coarse.Number, band) is { } large)
            return (PartError.OfClass(small / 2, large / 2, Weaker(fine.State, coarse.State)), bestGrade, worstGrade);
        missing.Add(new MissingValue(BodyId, "error for this size"));
        return (null, bestGrade, worstGrade);
    }

    // The library has a sheet for a bought part, with no value. A copy with the limits of the product keeps the key. Another sheet is a bought part only
    // when it says nothing but limits, and no limit is a measure: a limit in the sheet of a printer does not make its parts bought ones.
    private static bool IsBought(DataSheetRecord sheet, IReadOnlyList<DataValue> values)
        => sheet.Key == BoughtSheet
            || (values.All(value => LimitKeys.Contains(value.Key))
                && values.Where(IsLimit).ToList() is { Count: > 0 } limits
                && limits.All(value => ValueStates.Read(value.State) is not ValueState.Measured)
                && DataSheetText.Read(sheet.Text).Sheet!.Errors.Count == 0);

    // The error of a part is between the one of a shorter part and the one of a longer part, so it is inside the limits of all of them. The shorter ones count,
    // and the longer ones until the first length with its two limits. When one limit is a measure, only measures end this list: with none of them above ShortUpTo
    // the app supposes the rest, and a guess never gives "good".
    private PartError OfLengths((double Low, double High, ValueState State) own, (ValueState Low, ValueState High) states, string lowKey, string highKey, double band)
    {
        var all = _long.Where(item => item.Key == lowKey || item.Key == highKey).ToList();
        var isMeasured = states.Low == ValueState.Measured || states.High == ValueState.Measured || all.Exists(item => item.Limit.State == ValueState.Measured);
        if (band <= MeasuredSizes.Piece + FitTable.OnLimit || (all.Count == 0 && (band <= MeasuredSizes.ShortUpTo + FitTable.OnLimit || !isMeasured)))
            return PartError.OfLimits(own.Low, own.High, own.State, states is (ValueState.Measured, ValueState.Measured));

        var complete = all.Where(item => item.UpTo >= band - FitTable.OnLimit && (!isMeasured || item.Limit.State == ValueState.Measured)
                && ((item.Key == lowKey ? item.Limit.Low : item.Limit.High) ?? item.Limit.Value) is not null)
            .GroupBy(item => item.UpTo).Where(group => group.DistinctBy(item => item.Key).Count() == 2).Min(group => (double?)group.Key);
        var joined = all.Where(item => complete is not { } most || item.UpTo <= most).Select(item => item.Limit).ToList();
        var ends = joined.SelectMany(limit => new[] { limit.Low, limit.Value, limit.High }).OfType<double>().ToList();
        var state = joined.Aggregate(own.State, (weakest, limit) => Weaker(weakest, limit.State));
        var isSupposed = isMeasured && complete is null && band > MeasuredSizes.ShortUpTo + FitTable.OnLimit;
        return PartError.OfJoined(ends.Append(own.Low).Min(), ends.Append(own.High).Max(), isSupposed ? Weaker(state, ValueState.Supposed) : state);
    }

    // A limit that the sheet knows, with a condition or not.
    private static bool IsLimit(DataValue value) => LimitKeys.Contains(value.Key) && ValueStates.Read(value.State) is > ValueState.Unknown;

    private static ValueState Weaker(ValueState a, ValueState b) => a < b ? a : b;

    private static double? Edge(string? text) => text is not null && DecimalText.Read(text) is { } typed ? Units.Read(null, typed, null, ValueState.Standard, "mm", "mm").Value : null;

    // A value with the state "unknown" has no number, so it is missing too.
    private DataValue? Value(string key) => _values.GetValueOrDefault(key) is { } value && ValueStates.Read(value.State) is > ValueState.Unknown ? value : null;

    // The number of a key in mm, or in units of 1 for a grade. Side takes the side that counts.
    private (double Number, ValueState State)? Number(string key, List<MissingValue> missing, Func<LowHigh, double?> side)
    {
        if (Value(key) is { } value && DataValues.Numbers(value, key.StartsWith("grade", StringComparison.Ordinal) ? "1" : "mm") is var read && side(read) is { } number)
            return (number, read.State);
        missing.Add(new MissingValue(BodyId, key));
        return null;
    }
}
