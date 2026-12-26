using Design.Contracts.Data;
using Design.Core.Data;
using Design.Core.Queries;
using Design.Electric;
using Design.Values;

namespace Design.Core.Wiring;

// The two sides of a number of a sheet. Null: nobody knows this side. A value that nobody confirmed gives no side.
internal readonly record struct SheetNumber(double? Low, double? High, bool IsSupposed);

// The numbers of one sheet in a calculation (ADR-0813 item 9). Owner is the component or the connection that the answers name.
internal sealed class ElectricSheet
{
    // The first number is never above the second one in the same part. A sheet that says so has an error, and the check does not guess which one is right.
    private static readonly (string Small, string Large)[] InOrder =
    [
        ("voltsEmpty", "voltsNominal"), ("voltsNominal", "voltsFull"), ("voltsEmpty", "voltsFull"), ("ohmLow", "ohmHigh"), ("voltsLow", "voltsHigh"), ("voltsOutLow", "voltsOutHigh"),
        ("ampsLong", "ampsPeak"), ("ampsRated", "ampsLimitMax"), ("ampMin", "ampMax"), ("freeAmps", "stallAmps"), ("coreDiameter", "outerDiameter"),
    ];

    private readonly Guid _owner;
    private readonly IReadOnlyList<DataValue> _values;
    private readonly HashSet<string> _disagree = [];

    public ElectricSheet(Guid owner, DataSheetText.Content content, IReadOnlyList<DataValue> values)
    {
        (_owner, _values, Kind, Parts) = (owner, values, content.Kind ?? string.Empty, content.Parts);
        HasExactModel = !string.IsNullOrWhiteSpace(content.Reference);
        foreach (var (small, large) in InOrder)
        {
            if (_values.Where(value => value.Key == small).Any(a => _values.Any(b => b.Key == large && b.Condition == a.Condition && Side(a, high: false) > Side(b, high: true))))
                _disagree.UnionWith([small, large]);
        }

        foreach (var pin in Parts.Pins)
        {
            if (Volts(pin.VoltsMin) > Volts(pin.VoltsMax) || Volts(pin.LowInMax) > Volts(pin.HighInMin) || Volts(pin.LowOutMax) > Volts(pin.HighOutMin))
                _disagree.Add(OfPin(pin));
        }
    }

    public string Kind { get; }

    public SheetParts Parts { get; }

    public bool HasExactModel { get; }

    // The keys of the numbers that contradict each other. A pin is "pin " and its id.
    public IReadOnlyList<ElectricInput> Disagree => [.. _disagree.Order(StringComparer.Ordinal).Select(Input)];

    // The numbers that a person supposed, among those that the calculation read.
    public HashSet<ElectricInput> Supposed { get; } = [];

    public ElectricInput Input(string key) => new(key, _owner);

    // The worst sides of the rows of a key, in the unit of the calculation. Condition: only the rows of this condition.
    public SheetNumber Number(string key, string? condition = null)
    {
        SheetNumber? all = null;
        foreach (var value in _values.Where(value => value.Key == key && (condition is null || value.Condition == condition)))
        {
            SheetNumber one = Usable(value.State) ? new(Side(value, high: false), Side(value, high: true), IsSupposed(value.State)) : default;
            all = all is not { } other ? one : new(Smaller(other.Low, one.Low), -Smaller(-other.High, -one.High), other.IsSupposed || one.IsSupposed);
        }

        if (_disagree.Contains(key) || all is not { } number)
            return default;
        if (number.IsSupposed)
            Supposed.Add(Input(key));
        return number;
    }

    // The conditions of a key, such as "6 V".
    public IReadOnlyList<string> Conditions(string key) => [.. _values.Where(value => value.Key == key).Select(value => value.Condition ?? string.Empty)];

    public string? Word(string key)
    {
        var value = _values.FirstOrDefault(value => value.Key == key && Usable(value.State));
        if (IsSupposed(value?.State))
            Supposed.Add(Input(key));
        return value?.Text;
    }

    // The times of a fuse at each part of its rating. A row with no shortest time can open at once. A sheet with no table that a person confirmed gives no row.
    public IReadOnlyList<FuseRow> FuseRows()
    {
        if (Parts.Tables.FirstOrDefault(table => Usable(table.State)) is not { } table)
            return [];
        if (IsSupposed(table.State))
            Supposed.Add(Input(table.Key));
        int Place(string key) => table.Columns.ToList().FindIndex(column => column.Key == key);
        var (percent, shortest, longest) = (Place("percent"), Place("shortestSeconds"), Place("longestSeconds"));
        return [.. table.Rows.Select(row => new FuseRow(Real(row[percent])!.Value, shortest < 0 ? 0 : Real(row[shortest]) ?? 0, Real(row[longest])!.Value))];
    }

    // The models that the sheet of a fuse can be: one for each end of its rating. Null: nobody knows the rating.
    public IReadOnlyList<FuseModel>? FuseModels()
    {
        if (Number("amps") is not { Low: { } low, High: { } high })
            return null;
        FuseModel Model(double rating) => new(rating, Number("voltsMax").Low ?? 0, Number("breakingAmps").Low ?? 0, FuseRows(), []);
        return [Model(low), Model(high)];
    }

    // A number of a pin, or null when nobody knows it.
    public double? OfPin(SheetPin pin, string? number)
        => _disagree.Contains(OfPin(pin)) ? null : Of(pin.State, number, OfPin(pin));

    public double? OfConnector(SheetConnector connector, string? number) => Of(connector.State, number, "connector " + connector.Id);

    public double? OfLink(SheetLink link, string? number) => Of(link.State, number, OfLink(link));

    // True when the calculation can use the size of a form of the part.
    public bool HasForm(SheetForm form)
    {
        if (IsSupposed(form.State))
            Supposed.Add(Input("shape"));
        return Usable(form.State);
    }

    public static string OfPin(SheetPin pin) => "pin " + pin.Id;

    public static string OfLink(SheetLink link) => $"link {link.FromPin}-{link.ToPin}";

    public static double? Real(string? text)
        => text is null || DecimalText.Read(text) is not { } number ? null : Units.Read(null, number, null, ValueState.Standard, "V", "V").Value;

    private double? Of(string? state, string? number, string key)
    {
        if (number is null || !Usable(state))
            return null;
        if (IsSupposed(state))
            Supposed.Add(Input(key));
        return Real(number);
    }

    private static double? Volts(string? text) => Real(text);

    private static bool IsSupposed(string? state) => ValueStates.Read(state ?? string.Empty) == ValueState.Supposed;

    private static bool Usable(string? state) => ValueStates.Read(state ?? string.Empty) is > ValueState.Unconfirmed;

    // The number in the unit of its key: a sheet can give 420 mA or 85 %, and the calculation takes amperes and parts of 1.
    private double? Side(DataValue value, bool high)
    {
        var numbers = DataValues.Numbers(value, DataKeys.Of(DataKeys.ListOf(DataSheetRecord.Component, Kind), value.Key)?.Unit ?? value.Unit);
        return high ? numbers.High ?? numbers.Value : numbers.Low ?? numbers.Value;
    }

    private static double? Smaller(double? a, double? b) => a is { } one && b is { } two ? Math.Min(one, two) : null;
}
