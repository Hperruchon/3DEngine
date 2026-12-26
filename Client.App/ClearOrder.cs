using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Client.App;

// The size that an order names. Any is each size, and Length is each straight size.
internal enum SizeWord
{
    Any,
    Length,
    Width,
    Depth,
    Height,
    Thickness,
    Radius,
    Diameter,
}

// One reading of an order: the words of the part as the person wrote them (empty for the part in hand), the size, and the change in
// millimetres. To is the new value; else the value becomes value * Factor + Add. From is the value that the size has now. Box is the three sizes of a box.
// Unsure is true when the number can be the end of the name of the part: « socle 3 plus large » with no « Socle 3 ».
internal sealed record OrderReading(string Part, SizeWord Size, double? To = null, double Factor = 1, double Add = 0, double? From = null, (double X, double Y, double Z)? Box = null, bool Unsure = false)
{
    // The new value of a size that is now. A part of a value gets at most three decimals.
    public double Next(double now)
    {
        if (To is { } to)
            return to;
        if (Factor == 1)
            return Math.Round(now + Add, 9);
        var exact = now * Factor;
        var round = Math.Round(exact, 3);
        return round > 0 && round != now ? round : exact;
    }
}

// Row B2.9 (TASK-0676, screens.md 2.4): the clear orders, which the window reads with no assistant: one part and one size. Each word of
// the text has its place: the words that are no word of an order are the name of the part, and OrderRun refuses a name that no part has.
// So « ne pas » or « et » never goes away. A text with two readings gives the two.
internal static class ClearOrder
{
    // With no number a size changes by 20 percent, « un peu » by 10 percent and « beaucoup » by 50 percent.
    private const double Plenty = 0.5, Usual = 0.2, Little = 0.1;

    private static readonly Dictionary<string, SizeWord> Nouns = new(StringComparer.Ordinal)
    {
        ["largeur"] = SizeWord.Width, ["width"] = SizeWord.Width, ["profondeur"] = SizeWord.Depth, ["depth"] = SizeWord.Depth,
        ["hauteur"] = SizeWord.Height, ["height"] = SizeWord.Height, ["epaisseur"] = SizeWord.Thickness, ["thickness"] = SizeWord.Thickness,
        ["longueur"] = SizeWord.Length, ["length"] = SizeWord.Length, ["rayon"] = SizeWord.Radius, ["radius"] = SizeWord.Radius,
        ["diametre"] = SizeWord.Diameter, ["diameter"] = SizeWord.Diameter, ["taille"] = SizeWord.Any, ["size"] = SizeWord.Any,
    };

    // The words of a comparison: the size, and 1 for more or -1 for less.
    private static readonly (string Words, SizeWord Size, int Way)[] French =
    [
        ("larges?", SizeWord.Width, 1), ("etroite?s?", SizeWord.Width, -1), ("haute?s?", SizeWord.Height, 1), ("bas|basses?", SizeWord.Height, -1),
        ("profonde?s?", SizeWord.Depth, 1), ("epais|epaisses?", SizeWord.Thickness, 1), ("minces?|fine?s?", SizeWord.Thickness, -1),
        ("long|longs|longues?", SizeWord.Length, 1), ("courte?s?", SizeWord.Length, -1), ("grande?s?|gros|grosses?", SizeWord.Any, 1), ("petite?s?", SizeWord.Any, -1),
    ];

    private static readonly (string Words, SizeWord Size, int Way)[] English =
    [
        ("wider", SizeWord.Width, 1), ("narrower", SizeWord.Width, -1), ("taller|higher", SizeWord.Height, 1), ("lower", SizeWord.Height, -1),
        ("deeper", SizeWord.Depth, 1), ("thicker", SizeWord.Thickness, 1), ("thinner", SizeWord.Thickness, -1), ("longer", SizeWord.Length, 1),
        ("shorter", SizeWord.Length, -1), ("bigger|larger", SizeWord.Any, 1), ("smaller", SizeWord.Any, -1),
    ];

    private const string UnknownSign = "[^\\p{L}\\p{N} _.,=()#&\"«»+-]";

    private static readonly Regex[] Forms = Built();

    // The text with no accents and no capitals.
    public static string Plain(string text)
        => new string([.. text.Normalize(NormalizationForm.FormD).Where(sign => CharUnicodeInfo.GetUnicodeCategory(sign) != UnicodeCategory.NonSpacingMark)]).ToLowerInvariant().Trim();

    // The words of a name, as an order gives them.
    public static IReadOnlyList<string> Words(string name) => [.. Regex.Split(Plain(name), "[^\\p{L}\\p{N}]+").Where(word => word.Length > 0)];

    public static bool Reads(string text) => Readings(text).Count > 0;

    public static IReadOnlyList<OrderReading> Readings(string text)
    {
        // A sign that this reader does not know can turn the meaning: « / 2 », « < 50 », « 5' » in feet.
        if (Regex.IsMatch(text, @"\d\s*['’`]"))
            return [];
        var said = Said(text);
        // « 1 200 » is a thousand, or the part « Plaque 1 » and 200. « 1,200 » is a thousand in English, and a little more than one in French.
        var joined = Regex.Replace(said, @"(?<![\d.,])(\d{1,3}) (\d{3})(?!\d)", "$1$2");
        var thousands = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? Regex.Replace(said, @"(?<![\d.,])(\d{1,3}),(\d{3})(?![\d,])", "$1$2") : said;
        return [.. new[] { said, joined, thousands }.Distinct().SelectMany(one => Forms.Select(form => form.Match(one)).Where(match => match.Success).Select(match => Read(match, one != said))).OfType<OrderReading>().Where(reading => !Regex.IsMatch(reading.Part, UnknownSign)).Distinct()];
    }

    // The text with one space between its words, its numbers, its units and its signs.
    private static string Said(string text)
    {
        var plain = Regex.Replace(Plain(text), "[’'`]", " ").Replace('−', '-').Replace('–', '-').Replace('×', 'x').Replace('*', 'x');
        plain = Regex.Replace(plain, @"(?<=\d) ?(mm|cm|m|%)(?![\p{L}])", " $1 ");
        plain = Regex.Replace(plain, @"(?<=\d|\d (?:mm|cm|m)) *x *(?=\d)", " x ");
        plain = Regex.Replace(plain, @"(?<=^|\s)([+-])\s*(?=\d)", "$1 ");
        plain = Regex.Replace(plain, "[=:]", " = ");
        return Regex.Replace(plain, @"\s+", " ").Trim().TrimEnd('.', '!').TrimEnd();
    }

    private static Regex[] Built()
    {
        const string verb = "^(?:(?:rends|rendre|fais|faire|mets|mettre|met|change|changer|passe|passer|make|set|put|change) )?";
        const string part = "(?:(?<part>.+?) )?", needed = "(?<part>.+?) ";
        const string to = "(?:a|=|to|at)", many = "(?:(?:(?<little>un peu|legerement|a bit|a little|slightly)|(?<plenty>beaucoup|bien|much|a lot)) )?";
        static string Number(string name) => $@"(?<{name}>\d+(?:[.,]\d+)?)(?: (?<{name}u>mm|cm|m))?";
        const string amount = @"(?<by>\d+(?:[.,]\d+)?)(?: (?<byu>mm|cm|m|%))?";
        var noun = $"(?:(?:la|le|l|the|its|sa|son) )?(?<size>{string.Join('|', Nouns.Keys)})";
        var french = $"(?<way>plus|moins) (?<fr>{string.Join('|', French.Select(one => one.Words))})";
        var english = $"(?<en>{string.Join('|', English.Select(one => one.Words))})";
        var after = $"(?: (?:de )?{noun})?";
        string[] forms =
        [
            $"{part}{many}{french}(?: de {amount})?",
            $"{part}{amount} (?:de )?{french}",
            $"{part}{many}{english}(?: by {amount})?",
            $"{part}{amount} {english}",
            $"{noun} {part}(?:(?:{to}|de|of) )?{Number("to")}",
            $"{part}{noun} (?:(?:{to}|de|of) )?{Number("to")}",
            $"{needed}{to} {Number("to")}{after}",
            $"(?:{noun} )?{part}(?:de|from) {Number("from")} {to} {Number("to")}",
            $"{part}{noun} (?:de|from) {Number("from")} {to} {Number("to")}",
            $"{part}(?:de|from) {Number("from")} {to} {Number("to")} (?:de )?{noun}",
            $"{part}(?:{to} )?{Number("x")} x {Number("y")} x {Number("z")}",
            $@"{noun} {part}(?<sign>\+|-|plus|moins) {amount}",
            $@"{part}{noun} (?<sign>\+|-|plus|moins) {amount}",
        ];
        return [.. forms.Select(form => new Regex(verb + form + "$", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture))];
    }

    private static OrderReading? Read(Match match, bool joined)
    {
        // The number that comes just after the name of the part, with no unit, or made of two numbers.
        var first = new[] { "by", "to", "x" }.Select(name => match.Groups[name]).FirstOrDefault(group => group.Success);
        var near = match.Groups["part"] is { Success: true } named && first?.Index == named.Index + named.Length + 1;
        var unsure = near && (joined || (!match.Groups["byu"].Success && !match.Groups["tou"].Success));
        // Three sizes have no question to ask: the text then says nothing sure.
        if (match.Groups["x"].Success)
            unsure = near && joined;
        return Meaning(match) is not { } meaning || (unsure && meaning.Box is not null) ? null : meaning with { Unsure = unsure };
    }

    private static OrderReading? Meaning(Match match)
    {
        string? Group(string name) => match.Groups[name] is { Success: true } found ? found.Value : null;
        var part = Group("part") ?? string.Empty;
        var size = Group("size") is { } noun ? Nouns[noun] : SizeWord.Any;
        if (Group("x") is not null)
            return Lengths("x", "y", "z") is [var x, var y, var z] ? new OrderReading(part, SizeWord.Any, Box: (x, y, z)) : null;
        if (Group("to") is not null)
        {
            return Group("from") is null ? new OrderReading(part, size, To: Lengths("to")![0])
                : Lengths("from", "to") is [var from, var to] ? new OrderReading(part, size, To: to, From: from) : null;
        }

        int way;
        if (Group("fr") is { } french)
        {
            var (_, said, more) = French.First(one => Regex.IsMatch(french, $"^(?:{one.Words})$"));
            (size, way) = (said, Group("way") == "plus" ? more : -more);
        }
        else if (Group("en") is { } english)
        {
            var (_, said, more) = English.First(one => Regex.IsMatch(english, $"^(?:{one.Words})$"));
            (size, way) = (said, more);
        }
        else
        {
            way = Group("sign") is "+" or "plus" ? 1 : -1;
        }

        var (little, plenty) = (Group("little") is not null, Group("plenty") is not null);
        if (Group("by") is not { } by)
            return new OrderReading(part, size, Factor: 1 + (way * (little ? Little : plenty ? Plenty : Usual)));
        // « un peu » and a number say two things.
        if (little || plenty)
            return null;
        return Group("byu") == "%" ? new OrderReading(part, size, Factor: 1 + (way * Value(by) / 100)) : new OrderReading(part, size, Add: way * Lengths("by")![0]);

        // The lengths in millimetres. A number with no unit has the next unit: « 10 à 14 cm ». With no next unit and one before it, the text says nothing sure.
        double[]? Lengths(params string[] names)
        {
            var values = new double[names.Length];
            string? unit = null;
            for (var index = names.Length - 1; index >= 0; index--)
            {
                var own = Group(names[index] + "u");
                if (own is not null && unit is null && index < names.Length - 1)
                    return null;
                unit = own ?? unit;
                values[index] = Math.Round(Value(Group(names[index])!) * unit switch { "cm" => 10, "m" => 1000, _ => 1 }, 9);
            }

            return values;
        }
    }

    private static double Value(string number) => double.Parse(number.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
}
