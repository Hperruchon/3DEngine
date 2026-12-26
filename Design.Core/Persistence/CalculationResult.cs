using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Design.Core.Mechanics;
using Design.Mechanics.Solid;
using Design.Values;

namespace Design.Core.Persistence;

// ADR-0605 item 3 (row B2.2, TASK-1206): what a calculation answers. The word of the whole is not a field that a calculation can give:
// it comes from the lines and the self checks (docs/design/registry.md, sections 11.2 and 11.4), so a calculation cannot say "good" over
// a line that is not good.
public sealed record CalculationAnswer(IReadOnlyList<ResultLine> Lines)
{
    // The answer holds copies of its lists, so a calculation that continues does not change what a client reads.
    public IReadOnlyList<ResultLine> Lines { get; init => field = [.. value]; } = [.. Lines];

    // A part of an answer never has a word that proves something, because the rest did not run. The runner sets it.
    internal bool IsPartial { get; init; }

    // The limits that the word leaves out, for the line "Pas compté".
    public IReadOnlyList<string> NotCounted { get; init => field = [.. value]; } = [];

    public IReadOnlyList<SelfCheck> SelfChecks { get; init => field = [.. value]; } = [];

    // The points of each curve for one second, or null when the answer has no curve over time.
    public int? PointsPerSecond { get; init; }

    public IReadOnlyList<ResultCurve> Curves { get; init => field = [.. value]; } = [];

    // The drawing of a bent part, for the window only. ResultText does not write it, so no file and no client on the network has it (row S8.11).
    [JsonIgnore]
    public BentPart? Picture { get; init; }

    // The motion of a machine on its floor, for the window only, as Picture (row S7.15).
    [JsonIgnore]
    public FloorMotion? OnFloor { get; init; }

    // A self check that fails comes first: a result that is not valid cannot refuse either.
    public Verdict Verdict => IsPartial || SelfChecks.Any(check => !check.Passed) ? Verdict.NotVerified : Verdicts.Worst([.. Lines.Select(line => line.Verdict)]);
}

public sealed record ResultLine(string Name, Verdict Verdict, string? Reason, IReadOnlyList<ResultNumber> Numbers)
{
    public IReadOnlyList<ResultNumber> Numbers { get; } = [.. Numbers];
}

public sealed record ResultNumber(string Name, double Value, string Unit)
{
    public double Value { get; } = Finite.Of(Value);
}

public sealed record SelfCheck(string Name, bool Passed);

public sealed record ResultCurve(string Name, string Unit, IReadOnlyList<double> Points)
{
    public IReadOnlyList<double> Points { get; } = [.. Points.Select(Finite.Of)];
}

internal static class Finite
{
    // JSON has no form for another number, and such a number is a fault of the calculation.
    public static double Of(double value)
        => double.IsFinite(value) ? value : throw new ArgumentException($"A result holds only finite numbers, and this one is {value.ToString(CultureInfo.InvariantCulture)}.");
}

// The answer with what made it. Inputs is the key of ADR-0605 item 2. App is null for a host that gives no version.
public sealed record CalculationResult(string Query, int Method, string? App, string Inputs, DateTime Date, CalculationAnswer Answer);

// The JSON text of a result: the file of the store and the member "result" of GET /runs/{id} have the same members.
public static class ResultText
{
    public const int Format = 1;

    private const string DateForm = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    public static byte[] Of(CalculationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return Write(writer =>
        {
            writer.WriteNumber("format", Format);
            writer.WriteString("query", result.Query);
            writer.WriteNumber("method", result.Method);
            writer.WriteString("app", result.App);
            writer.WriteString("inputs", result.Inputs);
            writer.WriteString("date", result.Date.ToString(DateForm, CultureInfo.InvariantCulture));
            Answer(writer, result.Answer);
        });
    }

    // The partial answer of a run, with the members that a result has for its answer.
    public static byte[] OfPartial(CalculationAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        return Write(writer => Answer(writer, answer));
    }

    // The result of a text, or null when the text is not a whole result of this format. The word comes from the lines again, so a word
    // that disagrees with them has no effect.
    public static CalculationResult? Read(byte[] text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.GetProperty("format").GetInt32() != Format)
                return null;
            var answer = new CalculationAnswer(List(root, "lines", line => new ResultLine(
                Text(line, "name"),
                Verdicts.Of(Text(line, "verdict")),
                line.GetProperty("reason").GetString(),
                List(line, "numbers", number => new ResultNumber(Text(number, "name"), number.GetProperty("value").GetDouble(), Text(number, "unit"))))))
            {
                NotCounted = List(root, "notCounted", text => text.GetString() ?? throw new FormatException("A text is null.")),
                SelfChecks = List(root, "selfChecks", check => new SelfCheck(Text(check, "name"), check.GetProperty("passed").GetBoolean())),
                PointsPerSecond = root.GetProperty("pointsPerSecond") is { ValueKind: not JsonValueKind.Null } points ? points.GetInt32() : null,
                Curves = List(root, "curves", curve => new ResultCurve(Text(curve, "name"), Text(curve, "unit"), List(curve, "points", point => point.GetDouble()))),
            };
            return new CalculationResult(
                Text(root, "query"),
                root.GetProperty("method").GetInt32(),
                root.GetProperty("app").GetString(),
                Text(root, "inputs"),
                DateTime.ParseExact(Text(root, "date"), DateForm, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal),
                answer);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or ArgumentException)
        {
            return null;
        }
    }

    private static string Text(JsonElement element, string name) => element.GetProperty(name).GetString() ?? throw new FormatException($"The member {name} is null.");

    private static List<T> List<T>(JsonElement element, string name, Func<JsonElement, T> read) => [.. element.GetProperty(name).EnumerateArray().Select(read)];

    private static void Answer(Utf8JsonWriter writer, CalculationAnswer answer)
    {
        writer.WriteString("verdict", Verdicts.Token(answer.Verdict));
        Array(writer, "lines", answer.Lines, line =>
        {
            writer.WriteStartObject();
            writer.WriteString("name", line.Name);
            writer.WriteString("verdict", Verdicts.Token(line.Verdict));
            writer.WriteString("reason", line.Reason);
            Array(writer, "numbers", line.Numbers, number =>
            {
                writer.WriteStartObject();
                writer.WriteString("name", number.Name);
                writer.WriteNumber("value", number.Value);
                writer.WriteString("unit", number.Unit);
                writer.WriteEndObject();
            });
            writer.WriteEndObject();
        });
        Array(writer, "notCounted", answer.NotCounted, writer.WriteStringValue);
        Array(writer, "selfChecks", answer.SelfChecks, check =>
        {
            writer.WriteStartObject();
            writer.WriteString("name", check.Name);
            writer.WriteBoolean("passed", check.Passed);
            writer.WriteEndObject();
        });
        if (answer.PointsPerSecond is { } points)
            writer.WriteNumber("pointsPerSecond", points);
        else
            writer.WriteNull("pointsPerSecond");
        Array(writer, "curves", answer.Curves, curve =>
        {
            writer.WriteStartObject();
            writer.WriteString("name", curve.Name);
            writer.WriteString("unit", curve.Unit);
            Array(writer, "points", curve.Points, writer.WriteNumberValue);
            writer.WriteEndObject();
        });
    }

    private static void Array<T>(Utf8JsonWriter writer, string name, IReadOnlyList<T> items, Action<T> write)
    {
        writer.WriteStartArray(name);
        foreach (var item in items)
            write(item);
        writer.WriteEndArray();
    }

    private static byte[] Write(Action<Utf8JsonWriter> members)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            members(writer);
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }
}
