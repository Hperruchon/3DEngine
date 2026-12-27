using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Design.Contracts.Data;
using Design.Core.Persistence;
using Design.Values;

namespace Design.Core.Data;

// ADR-0604 item 4 (row B2.1, TASK-1205): the reader of the text of a data sheet. It refuses each thing that it does not know, so no part of a
// sheet is lost in silence. A refusal names the line of the value and its key.
internal static class DataSheetText
{
    public const int MaxBytes = 64 * 1024;

    // The content of a sheet that is right. Reference is the exact model that the maker names, or null.
    internal sealed record Content(string Family, string? Kind, string Key, int Version, string Name, string? Reference, string Hash, IReadOnlyList<DataValue> Values, IReadOnlyList<SizeError> Errors, SheetParts Parts);

    private static readonly string[] SheetTexts = ["family", "kind", "key", "name", "maker", "reference", "standard", "edition"];

    private static readonly string[] SheetMembers = [.. SheetTexts, "format", "version", "values", "sources"];

    // ADR-0610 item 4 (row B7.1, TASK-1216): only a process has the list "errors".
    private static readonly string[] ProcessMembers = [.. SheetMembers, "errors"];

    // ADR-0812 item 5 (row S5.5, TASK-1634): only a component has pins, plugs, links and tables.
    private static readonly string[] ComponentMembers = [.. SheetMembers, .. ComponentParts.Members];

    private static readonly string[] ErrorMembers = ["feature", "sizeFrom", "sizeTo", "low", "high", "unit", "state", "source", "date"];

    private static readonly string[] ValueMembers = ["key", "value", "low", "high", "text", "unit", "condition", "state", "source", "date"];

    private static readonly string[] SourceMembers = ["title", "link", "date", "sha256", "licence", "readerA", "readerB"];

    // Two sheets with the same canonical text are one sheet, so two texts of one number give one text here.
    private static readonly string[] NumberMembers = ["value", "low", "high", "sizeFrom", "sizeTo", .. ComponentParts.NumberMembers];

    // A part of the text that is wrong.
    internal sealed class FaultException(string message) : Exception(message);

    // The content, or the code and the reason of the refusal.
    public static (Content? Sheet, string? Code, string? Fault) Read(string text)
    {
        if (Encoding.UTF8.GetByteCount(text) > MaxBytes)
            return TooLarge();
        if (!EntryCodec.IsWellFormed(text))
            return (null, DiagnosticCodes.DataSheetInvalid, "The text is not well-formed UTF-16.");
        try
        {
            using var parsed = JsonDocument.Parse(text, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var sheet = Sheet(parsed.RootElement, name => Lines(Encoding.UTF8.GetBytes(text), name));
            var canonical = new StringBuilder();
            Canonical(parsed.RootElement, null, canonical);
            var bytes = Encoding.UTF8.GetBytes(canonical.ToString());
            return bytes.Length > MaxBytes ? TooLarge() : (sheet with { Hash = Convert.ToHexStringLower(SHA256.HashData(bytes)) }, null, null);
        }
        catch (FaultException fault)
        {
            return (null, DiagnosticCodes.DataSheetInvalid, fault.Message);
        }
        // JsonElement gives the second exception for a text with one half of a surrogate pair.
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            var line = (error as JsonException)?.LineNumber is { } number ? $"Line {(number + 1).ToString(CultureInfo.InvariantCulture)}: " : string.Empty;
            return (null, DiagnosticCodes.DataSheetInvalid, $"{line}the text is not JSON, or it has one member two times. {error.Message}");
        }

        static (Content?, string?, string?) TooLarge() => (null, DiagnosticCodes.DataSheetTooLarge, $"A data sheet has at most {MaxBytes} bytes.");
    }

    private static Content Sheet(JsonElement root, Func<string, IReadOnlyList<int>> lines)
    {
        Members(root, (root.ValueKind == JsonValueKind.Object ? Text(root, "family", "The sheet") : null) switch
        {
            DataSheetRecord.Process => ProcessMembers,
            DataSheetRecord.Component => ComponentMembers,
            _ => SheetMembers,
        }, "The sheet");
        if (Whole(root, "format") != 1)
            throw new FaultException("The member 'format' must be 1.");
        var texts = SheetTexts.ToDictionary(name => name, name => Text(root, name, "The sheet"));
        var family = texts["family"];
        if (family is null || !DataKeys.FamilyNames.Contains(family))
            throw new FaultException($"The family '{family}' is not in the list: {string.Join(", ", DataKeys.FamilyNames)}.");
        var key = texts["key"];
        if (key is null || key.Length > 100 || !key.All(letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter) || letter is '-' or '.' or '+'))
            throw new FaultException("The key of a sheet has 1 to 100 small letters, digits and the signs '-', '.' and '+'.");
        if (Whole(root, "version") is not { } version || version < 1)
            throw new FaultException("The member 'version' must be a whole number of 1 or more.");
        if (string.IsNullOrWhiteSpace(texts["name"]))
            throw new FaultException("The sheet has no name.");
        var kind = texts["kind"];
        if (family == DataSheetRecord.Component && !DataKeys.KindNames.Contains(kind))
            throw new FaultException($"The kind '{kind}' of a component is not in the list: {string.Join(", ", DataKeys.KindNames)}.");
        Sources(root);
        var (values, parts) = (Values(root, DataKeys.ListOf(family, kind), lines("values")), ComponentParts.Read(root, kind, lines));
        if (family == DataSheetRecord.Fastener)
            FastenerRules.Check(kind, texts["maker"], texts["reference"], values, lines("values"));
        if (values.Select(value => ComponentParts.PinMapFault(value.Key, parts)).FirstOrDefault(text => text is not null) is { } fault)
            throw new FaultException($"The key '{DataKeys.PinMap}': {fault}.");
        return new Content(family, kind, key, version, texts["name"]!, texts["reference"], string.Empty, values, Errors(root, lines("errors")), parts);
    }

    private static List<SizeError> Errors(JsonElement root, IReadOnlyList<int> lines)
    {
        var errors = new List<SizeError>();
        foreach (var item in List(root, "errors") ?? [])
        {
            var place = $"Line {lines[errors.Count].ToString(CultureInfo.InvariantCulture)}, the error {errors.Count + 1}";
            Members(item, ErrorMembers, place);
            string? Of(string name) => Text(item, name, place);
            if (DataKeys.Feature(Of("feature")) is not { } rule)
                throw new FaultException($"{place}: the feature '{Of("feature")}' is not in the list: {string.Join(", ", DataKeys.FeatureNames)}.");
            var error = new SizeError(Of("sizeFrom"), Of("sizeTo"), new DataValue(Of("feature")!, null, Of("low"), Of("high"), null, Of("unit") ?? string.Empty,
                null, Of("state") ?? string.Empty, Of("source") ?? string.Empty, Of("date")));
            if (DataValues.Fault(rule, error.Error) is { } fault)
                throw new FaultException($"{place}: {fault}.");
            var (from, to) = (End(error.SizeFrom, place), End(error.SizeTo, place));
            if (from is not null && to is not null && !to.IsAbove(from))
                throw new FaultException($"{place}: 'sizeTo' must be above 'sizeFrom'.");
            // Two lines for one size would give two errors, and nothing says which one is right.
            if (errors.Any(other => other.Error.Key == error.Error.Key && IsBelow(from, End(other.SizeTo, place)) && IsBelow(End(other.SizeFrom, place), to)))
                throw new FaultException($"{place}: two lines of this feature are for the same size.");
            errors.Add(error);
        }

        return errors;

        // An absent end has no limit.
        static bool IsBelow(DecimalText? low, DecimalText? high) => low is null || high is null || high.IsAbove(low);

        static DecimalText? End(string? text, string place)
            => text is null ? null
                : DecimalText.Read(text) is { } size && !DecimalText.Read("0")!.IsAbove(size) ? size
                : throw new FaultException($"{place}: the size '{text}' is not a decimal number of 0 or more, in mm.");
    }

    private static List<DataValue> Values(JsonElement root, string keys, IReadOnlyList<int> lines)
    {
        var values = new List<DataValue>();
        foreach (var item in List(root, "values") ?? throw new FaultException("The sheet has no list 'values'."))
        {
            var place = $"Line {lines[values.Count].ToString(CultureInfo.InvariantCulture)}, the value {values.Count + 1}";
            if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("key", out var named) && named.ValueKind == JsonValueKind.String)
                place = $"Line {lines[values.Count].ToString(CultureInfo.InvariantCulture)}, the key '{named.GetString()}'";
            Members(item, ValueMembers, place);
            string? Of(string name) => Text(item, name, place);
            var value = new DataValue(Of("key") ?? string.Empty, Of("value"), Of("low"), Of("high"), Of("text"), Of("unit") ?? string.Empty,
                Of("condition"), Of("state") ?? string.Empty, Of("source") ?? string.Empty, Of("date"));
            if (DataValues.Fault(keys, value) is { } fault)
                throw new FaultException($"{place}: {fault}.");
            if (values.Any(other => DataValues.SamePlace(other, value)))
                throw new FaultException($"{place}: the sheet has this key two times with the same condition.");
            values.Add(value);
        }

        return values;
    }

    // Two persons read one source of this sheet. The text is the one of a sheet that was read before.
    public static bool HasTwoReaders(string text)
    {
        using var json = JsonDocument.Parse(text);
        return (List(json.RootElement, "sources") ?? []).Any(source => Text(source, "readerA", "A source") is { } one && Text(source, "readerB", "A source") is { } two && one != two);
    }

    private static void Sources(JsonElement root)
    {
        foreach (var source in List(root, "sources") ?? [])
        {
            Members(source, SourceMembers, "A source");
            var texts = SourceMembers.ToDictionary(name => name, name => Text(source, name, "A source"));
            if (string.IsNullOrWhiteSpace(texts["title"]))
                throw new FaultException("A source has no title.");
            if (texts["date"] is { } date && !DataValues.IsDate(date))
                throw new FaultException($"The date '{date}' of a source is not a day in the form yyyy-mm-dd.");
        }
    }

    internal static void Members(JsonElement item, string[] known, string place)
    {
        if (item.ValueKind != JsonValueKind.Object)
            throw new FaultException($"{place}: it is not a JSON object.");
        if (item.EnumerateObject().Select(member => member.Name).FirstOrDefault(name => !known.Contains(name)) is { } other)
            throw new FaultException($"{place}: the member '{other}' is not known. The members are {string.Join(", ", known)}.");
    }

    internal static string? Text(JsonElement item, string name, string place)
    {
        if (!item.TryGetProperty(name, out var value))
            return null;
        return value.ValueKind == JsonValueKind.String
            ? DataValues.Known(value.GetString())
            : throw new FaultException($"{place}: the member '{name}' is not a text. A number is a text too, such as \"0.25\".");
    }

    private static int? Whole(JsonElement root, string name)
        => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) ? number : null;

    internal static IEnumerable<JsonElement>? List(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var list))
            return null;
        return list.ValueKind == JsonValueKind.Array ? list.EnumerateArray() : throw new FaultException($"The member '{name}' is not a list.");
    }

    // The line of each item of one list of the sheet. Line 1 is the first line.
    private static List<int> Lines(byte[] bytes, string list)
    {
        var lines = new List<int>();
        var reader = new Utf8JsonReader(bytes);
        var (line, at, inList) = (1, 0, false);
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.PropertyName && reader.CurrentDepth == 1)
                inList = reader.ValueTextEquals(list);
            if (!inList || reader.CurrentDepth != 2 || reader.TokenType is JsonTokenType.EndObject or JsonTokenType.EndArray)
                continue;
            for (; at < reader.TokenStartIndex; at++)
                line += bytes[at] == '\n' ? 1 : 0;
            lines.Add(line);
        }

        return lines;
    }

    // The canonical text: the members in the order of their names, no space, no empty text, and the shortest text of each number. This class
    // writes it itself, because the escapes of a library can change with its version, and then the hash of an old sheet changes.
    internal static void Canonical(JsonElement item, string? member, StringBuilder text)
    {
        switch (item.ValueKind)
        {
            case JsonValueKind.Object:
                var members = item.EnumerateObject().Where(other => other.Value.ValueKind != JsonValueKind.String || other.Value.GetString()!.Length > 0);
                Join('{', members.OrderBy(other => other.Name, StringComparer.Ordinal), other =>
                {
                    Quoted(other.Name, text);
                    text.Append(':');
                    Canonical(other.Value, other.Name, text);
                }, '}');
                break;
            case JsonValueKind.Array:
                Join('[', item.EnumerateArray(), other => Canonical(other, member, text), ']');
                break;
            case JsonValueKind.String:
                // A cell of a table can be empty.
                Quoted(NumberMembers.Contains(member) && DecimalText.Read(item.GetString()!) is { } number ? number.Shortest : item.GetString()!, text);
                break;
            case JsonValueKind.True or JsonValueKind.False:
                text.Append(item.GetBoolean() ? "true" : "false");
                break;
            default:
                text.Append(item.GetInt32().ToString(CultureInfo.InvariantCulture));
                break;
        }

        void Join<T>(char open, IEnumerable<T> items, Action<T> write, char close)
        {
            text.Append(open);
            var first = true;
            foreach (var part in items)
            {
                if (!first)
                    text.Append(',');
                first = false;
                write(part);
            }

            text.Append(close);
        }
    }

    private static void Quoted(string value, StringBuilder text)
    {
        text.Append('"');
        foreach (var letter in value)
        {
            if (letter is '"' or '\\')
                text.Append('\\').Append(letter);
            else if (letter < ' ')
                text.Append("\\u").Append(((int)letter).ToString("x4", CultureInfo.InvariantCulture));
            else
                text.Append(letter);
        }

        text.Append('"');
    }
}
