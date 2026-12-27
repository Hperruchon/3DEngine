using System.Globalization;
using System.Numerics;
using System.Text.Json.Nodes;
using Client.Core.Numeric;
using Design.Contracts.Data;
using Design.Core.Queries;

namespace Client.App.Ui;

// P0.548 (TASK-1727): the page « Matières »: the list, one sheet, where a number comes from, two or three side by side, and a material of the person.
// The page says no good and no bad: a bar is a length, and its colour is always the same.
internal sealed class MaterialsTool(WindowTexts texts)
{
    // The two frictions come from the sheets of the pairs of surfaces, so they are no value of a sheet of a material.
    private const string FrictionSelf = "friction-self", FrictionSteel = "friction-steel";

    public const string SearchItem = "Material search", NewItem = "Material name", KindItem = "Material kind", OriginItem = "Material origin", CompareItem = "Material compare", CopyItem = "Material copy";

    private static readonly string[] Kinds = ["plastic", "metal", "wood", "other"];

    // The values in the order of the page.
    private static readonly string[] Lines =
    [
        "density", "stiffnessInPlane", "stiffnessAcross", "stiffnessBending", "strengthInPlane", "strengthAcross", "strengthSlip", "strainBreak", "softening", "useUpTo", FrictionSelf, FrictionSteel,
    ];

    private static readonly NumberFormatInfo Groups = new() { NumberGroupSeparator = "\u00A0" };

    private readonly DriveWords _words = new(texts);
    private readonly List<string> _compared = [];
    private readonly Dictionary<string, double?> _typed = [];

    private Page _page;
    private string? _key, _value, _awaited;
    private string _search = string.Empty, _name = string.Empty, _kind = Kinds[0];
    private Card? _from;
    private int _origin;

    public enum Page { List, Sheet, Source, Pick, Compare, Own }

    // Sheet is the sheet of the project, or null while the material is only in the library.
    public sealed record Card(string Key, string Name, string Kind, Guid? Sheet, string Text, IReadOnlyList<DataValue> Values, IReadOnlyList<DataValue> OnItself, IReadOnlyList<DataValue> OnSteel, bool Own)
    {
        internal IEnumerable<DataValue> Line(string key) => key switch
        {
            FrictionSelf => OnItself,
            FrictionSteel => OnSteel,
            _ => Values.Where(value => value.Key == key),
        };
    }

    public ToolLines Column { get; } = new(texts, "Materials");

    public bool Open { get; private set; }

    // Null until the first reading ends.
    public IReadOnlyList<Card>? Cards { get; private set; }

    // What the page draws now.
    public ToolLines.Sheet? Shown { get; private set; }

    public static string CardItem(string key) => $"Material {key}";

    public static string ValueItem(string key) => $"Material value {key}";

    public void Toggle()
    {
        if (Open)
            Close();
        else
            (Open, _page, _search) = (true, Page.List, string.Empty);
    }

    public void Close()
    {
        Open = false;
        Column.Close();
    }

    public void Show(IReadOnlyList<Card>? cards)
    {
        Cards = cards;
        // The page keeps what the person typed until the project has the sheet, so a refusal loses nothing.
        if (_awaited is not null && cards?.FirstOrDefault(card => card.Text == _awaited) is { } made)
            (_awaited, _key, _page) = (null, made.Key, Page.Sheet);
        if (_page is Page.Sheet or Page.Source or Page.Pick or Page.Compare && Of(_key) is null)
            _page = Page.List;
        _compared.RemoveAll(key => Of(key) is null);
    }

    // One step back, then the page closes.
    public void Back()
    {
        if (_page == Page.List)
            Close();
        else
            _page = _page switch
            {
                Page.Source or Page.Compare => Page.Sheet,
                Page.Pick => _compared.Count > 1 ? Page.Compare : Page.Sheet,
                Page.Own when _from is not null => Page.Sheet,
                _ => Page.List,
            };
    }

    public void Draw(BarsState bars, float head, float under, (Guid Id, string Name, string? Material)? part, Action<NumericPad, Action<double[]>> local, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var card = Of(_key);
        var rows = Cards is null ? [new(null, texts.Get("making.running"), Whole: true)] : _page switch
        {
            Page.Sheet => Sheet(card!),
            Page.Source => Source(card!),
            Page.Compare => Compare(),
            Page.Own => Own(local),
            _ => List(),
        };
        var title = _page switch
        {
            Page.Sheet => card!.Name,
            Page.Source => Name(_value!),
            Page.Pick => texts.Get("materials.compare"),
            Page.Compare => texts.Get("materials.side-by-side"),
            Page.Own => texts.Get("materials.new"),
            _ => texts.Get("tool.materials"),
        };
        (string, Action)? main = _page switch
        {
            Page.List when Cards is not null => (texts.Get("materials.new"), () => Start(null)),
            Page.Sheet when part is { } body && body.Material != card!.Name => (FitCard.With(texts.Get("materials.give"), body.Name),
                () => actions.Add(new ChooseMakingAction(body.Id, DataSheetRecord.Material, card.Key, card.Sheet))),
            Page.Own when _awaited is null && !string.IsNullOrWhiteSpace(_name) => (texts.Get("materials.make"), () => actions.Add(new AddMaterialAction(_awaited = Text()))),
            _ => null,
        };
        Shown = new($"{_page} {(_page == Page.List ? null : _key)} {(_page == Page.Compare ? _compared.Count : null)}", title, _page == Page.List ? null : Back, [.. rows], main, Tall: _page is Page.List or Page.Pick);
        if (Column.Draw(Shown, bars, head, under, items))
            Close();
    }

    private Card? Of(string? key) => Cards?.FirstOrDefault(card => card.Key == key);

    private string Name(string key) => texts.Get(key switch
    {
        "density" => "materials.density",
        "stiffnessInPlane" => "materials.stiffness-in-plane",
        "stiffnessAcross" => "materials.stiffness-across",
        "stiffnessBending" => "materials.stiffness-bending",
        "strengthInPlane" => "materials.strength-in-plane",
        "strengthAcross" => "materials.strength-across",
        "strengthSlip" => "materials.strength-slip",
        "strainBreak" => "materials.strain-break",
        "softening" => "materials.softening",
        "useUpTo" => "materials.use-up-to",
        FrictionSelf => "materials.friction-self",
        _ => "materials.friction-steel",
    });

    private string KindName(string kind) => texts.Get(kind switch
    {
        "plastic" => "materials.kind.plastic",
        "metal" => "materials.kind.metal",
        "wood" => "materials.kind.wood",
        _ => "materials.kind.other",
    });

    // The unit of a number that the person types. Null: he does not type it.
    private static string? TypedUnit(string key) => key switch
    {
        "density" => "kg/m3",
        "strainBreak" => "%",
        "softening" or "useUpTo" => "C",
        FrictionSelf or FrictionSteel => null,
        _ => "MPa",
    };

    private IEnumerable<ToolLines.Row> List()
    {
        yield return new(SearchItem, texts.Get("materials.search"), Right: _search, Write: written => _search = written, Hint: texts.Get("materials.search-hint"));
        var compare = CultureInfo.CurrentUICulture.CompareInfo;
        var found = Cards!.Where(card => compare.IndexOf(card.Name, _search.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0 && !(_page == Page.Pick && _compared.Contains(card.Key))).ToList();
        if (found.Count == 0)
            yield return new(null, texts.Get("materials.no-match"), Whole: true);
        foreach (var kind in Kinds)
        {
            var group = found.Where(card => KindOf(card) == kind).OrderBy(card => card.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            if (group.Count > 0)
                yield return new(null, KindName(kind), Whole: true);
            foreach (var card in group)
                yield return new(CardItem(card.Key), card.Name, Right: card.Own ? texts.Get("materials.own") : null, Run: () => Take(card));
        }
    }

    private static string KindOf(Card card) => Kinds.Contains(card.Kind) ? card.Kind : Kinds[^1];

    private void Take(Card card)
    {
        if (_page == Page.Pick)
        {
            _compared.Add(card.Key);
            _page = Page.Compare;
        }
        else
            (_key, _page) = (card.Key, Page.Sheet);
    }

    private IEnumerable<ToolLines.Row> Sheet(Card card)
    {
        foreach (var key in Lines)
        {
            if (Main(card, key) is not { } value)
            {
                yield return new(null, Name(key), Right: texts.Get("materials.unknown"));
                continue;
            }

            var numbers = Read(key, value);
            yield return new(ValueItem(key), Name(key), numbers.Value is null ? null : Range(numbers), Said(numbers), Run: () => (_value, _page) = (key, Page.Source));
        }

        yield return new(CompareItem, texts.Get("materials.compare"), Run: () =>
        {
            _compared.Clear();
            _compared.Add(card.Key);
            (_search, _page) = (string.Empty, Page.Pick);
        });
        yield return new(CopyItem, texts.Get("materials.copy"), Run: () => Start(card));
    }

    private IEnumerable<ToolLines.Row> Source(Card card)
    {
        foreach (var value in card.Line(_value!))
        {
            var numbers = Read(_value!, value);
            yield return new(null, value.Condition is { } condition ? Condition(condition) : Name(_value!), numbers.Value is null ? null : Range(numbers), Said(numbers));
            yield return new(null, string.Join(" · ", new[] { _words.State(value.State), value.Source, value.Date }.Where(part => !string.IsNullOrWhiteSpace(part))), Whole: true);
        }
    }

    // The condition of a value is a word of the sheet: the known ones have the words of the person.
    private string Condition(string condition) => condition switch
    {
        "full" => texts.Get("materials.at.full"),
        "part" => texts.Get("materials.at.part"),
        "bending" => texts.Get("materials.at.bending"),
        "start" => texts.Get("materials.at.start"),
        "slide" => texts.Get("materials.at.slide"),
        _ => WindowTexts.Number(condition),
    };

    private IEnumerable<ToolLines.Row> Compare()
    {
        var cards = _compared.Select(key => Of(key)!).ToList();
        yield return new(null, string.Empty, Cells: [.. cards.Select(card => (card.Name, (double?)null))]);
        foreach (var key in Lines)
        {
            var numbers = cards.Select(card => Main(card, key) is { } value ? Read(key, value) : (Numbers?)null).ToList();
            var units = numbers.OfType<Numbers>().Select(entry => entry.Unit).Distinct().ToList();
            // Two units on one row have no common length.
            var most = units.Count == 1 ? numbers.Max(entry => entry?.Length) ?? 0 : 0;
            yield return new(null, units is [{ Length: > 0 } unit] ? $"{Name(key)} ({unit})" : Name(key), Cells:
            [
                .. numbers.Select(entry => entry is not { } known ? (texts.Get("materials.unknown"), (double?)null)
                    : (Said(units.Count == 1 ? known with { Unit = string.Empty } : known), most > 0 && known.Length is { } length ? Math.Clamp(length / most, 0, 1) : null)),
            ]);
        }

        if (_compared.Count < 3 && _compared.Count < Cards!.Count)
            yield return new(CompareItem, texts.Get("materials.add"), Run: () => (_search, _page) = (string.Empty, Page.Pick));
    }

    private void Start(Card? from)
    {
        _typed.Clear();
        (_from, _awaited, _page) = (from, null, Page.Own);
        (_name, _kind) = from is null ? (string.Empty, Kinds[0]) : (FitCard.With(texts.Get("materials.copy-of"), from.Name), KindOf(from));
    }

    private IEnumerable<ToolLines.Row> Own(Action<NumericPad, Action<double[]>> local)
    {
        yield return new(NewItem, texts.Get("materials.name"), Right: _name, Write: written => (_name, _awaited) = (written, null));
        yield return new(KindItem, texts.Get("materials.kind"), Right: KindName(_kind), Run: () => (_kind, _awaited) = (Kinds[(Array.IndexOf(Kinds, _kind) + 1) % Kinds.Length], null));
        foreach (var key in Lines)
        {
            if (TypedUnit(key) is not { } unit)
                continue;
            var shown = Scale(key, unit).Unit;
            Numbers? now = _typed.TryGetValue(key, out var typed) ? typed is { } number ? new(null, number, null, shown) : null
                : _from is { } from && Main(from, key) is { } value ? Read(key, value) : null;
            yield return new(ValueItem(key), Name(key), Right: now is { } known ? Said(known) : texts.Get("materials.unknown"), Run: () =>
            {
                var pad = new NumericPad(Name(key), shown, new PadField(Name(key), now?.Value is { } first ? WindowTexts.Number(SessionDrives.Text(Math.Round(first, 4))) : string.Empty, MayBeEmpty: true));
                local(pad, values =>
                {
                    if (string.IsNullOrWhiteSpace(pad.Fields[0].Text))
                        (_typed[key], _awaited) = (null, null);
                    else if (values[0] > 0 || unit == "C")
                        (_typed[key], _awaited) = (values[0], null);
                });
            });
        }

        yield return new(OriginItem, texts.Get("drive.origin"), Right: _words.State(DriveWords.Origins[_origin]), Run: () => (_origin, _awaited) = ((_origin + 1) % DriveWords.Origins.Length, null));
        yield return new(null, texts.Get("materials.empty-is-unknown"), Whole: true);
    }

    // A value that the person did not touch keeps its sides, its condition and its source. One that he typed replaces each value of its key.
    private string Text()
    {
        var kept = (_from?.Values ?? []).Where(value => !_typed.ContainsKey(value.Key)).Select(Json);
        // A typed number of a plastic is for the full plastic: a part with a low filling must not take it as its own.
        var typed = Lines.Where(key => _typed.GetValueOrDefault(key) is not null)
            .Select(key => SessionDrives.Value(key, _typed[key]!.Value, TypedUnit(key)!, _kind == "plastic" && TypedUnit(key) != "C" ? "full" : null, DriveWords.Origins[_origin]));
        return SessionDrives.NewText(DataSheetRecord.Material, _kind, _name.Trim(), [.. kept, .. typed]);
    }

    private static JsonObject Json(DataValue value)
    {
        var json = new JsonObject();
        foreach (var (name, text) in new[] { ("key", value.Key), ("value", value.Value), ("low", value.Low), ("high", value.High), ("text", value.Text), ("unit", value.Unit), ("condition", value.Condition), ("state", value.State), ("source", value.Source), ("date", value.Date) })
        {
            if (text is not null)
                json[name] = text;
        }

        return json;
    }

    // The value of the full material comes first. The page of the source gives the others.
    private static DataValue? Main(Card card, string key)
        => card.Line(key).OrderBy(value => value.Condition is null or "full" ? 0 : 1).FirstOrDefault();

    // A unit that the page does not know stays as the sheet writes it.
    private static (string Unit, double Factor, double Shift) Scale(string key, string unit) => unit switch
    {
        "1" when key == "strainBreak" => ("%", 100, 0),
        "1" => (string.Empty, 1, 0),
        "K" => ("°C", 1, -273.15),
        "C" => ("°C", 1, 0),
        "MPa" => (DriveWords.Unit("MPa"), 1, 0),
        "GPa" => (DriveWords.Unit("MPa"), 1000, 0),
        "g/cm3" => (DriveWords.Unit("kg/m3"), 1000, 0),
        "kg/m3" => (DriveWords.Unit("kg/m3"), 1, 0),
        _ => (unit, 1, 0),
    };

    private static Numbers Read(string key, DataValue value)
    {
        var (unit, factor, shift) = Scale(key, value.Unit);
        double? Of(string? text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? (number * factor) + shift : null;
        return new(Of(value.Low), Of(value.Value), Of(value.High), unit);
    }

    private static string Number(double number, string unit) => $"{WindowTexts.Number(number.ToString("#,##0.###", Groups))}\u00A0{unit}".TrimEnd();

    private string Said(Numbers numbers) => numbers.Value is { } value ? Number(value, numbers.Unit) : Range(numbers) ?? texts.Get("materials.unknown");

    private string? Range(Numbers numbers) => numbers switch
    {
        { Low: { } low, High: { } high } => low < high ? string.Format(CultureInfo.InvariantCulture, texts.Get("drive.between"), Number(low, string.Empty), Number(high, numbers.Unit)) : numbers.Value is null ? Number(low, numbers.Unit) : null,
        { Low: { } low } when low != numbers.Value => FitCard.With(texts.Get("materials.at-least"), Number(low, numbers.Unit)),
        { High: { } high } when high != numbers.Value => FitCard.With(texts.Get("materials.at-most"), Number(high, numbers.Unit)),
        _ => null,
    };

    private readonly record struct Numbers(double? Low, double? Value, double? High, string Unit)
    {
        public double? Length => Value ?? Low ?? High;
    }
}
