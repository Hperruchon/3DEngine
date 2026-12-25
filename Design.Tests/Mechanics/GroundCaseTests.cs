using System.Text.Json;
using Design.Tests.Governance;

namespace Design.Tests.Mechanics;

// ADR-0402 item 8 (row S7.0, TASK-0808): the expected answers of the ground, the shocks and the walk. No code of the ground exists yet, so this
// test holds the files only: each one has its name, its rows and its answers, and each planted error names an answer and misses it.
public sealed class GroundCaseTests
{
    private static readonly string Folder = RepositoryFiles.Path("Design.Tests", "Mechanics", "Cases", "Ground");

    [Fact]
    public void Each_Planted_Error_Misses_The_Answer_That_It_Names()
    {
        var files = Directory.GetFiles(Folder, "*.json").Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(50, files.Length);
        var faults = files.SelectMany(file => Faults(file).Select(fault => $"{Path.GetFileName(file)}: {fault}")).ToArray();
        Assert.True(faults.Length == 0, string.Join("\n", faults));
    }

    private static IEnumerable<string> Faults(string file)
    {
        using var read = JsonDocument.Parse(File.ReadAllBytes(file));
        var root = read.RootElement;
        if (root.GetProperty("case").GetString() != Path.GetFileNameWithoutExtension(file))
            yield return "the case has another name";
        if (root.GetProperty("rows").GetArrayLength() == 0 || root.GetProperty("given").GetArrayLength() == 0 || root.GetProperty("plantedErrors").GetArrayLength() == 0)
            yield return "it has no row, no input or no planted error";
        var answers = root.GetProperty("answers").EnumerateArray().ToLookup(answer => answer.GetProperty("name").GetString()!);
        if (answers.Count == 0 || answers.Any(same => same.Count() > 1))
            yield return "it has no answer, or two answers with one name";
        foreach (var answer in answers.SelectMany(same => same).Where(answer => !IsComplete(answer)))
            yield return $"the answer '{answer.GetProperty("name").GetString()}' has no number, no word and no text, or a word that is not one of the four";
        foreach (var error in root.GetProperty("plantedErrors").EnumerateArray())
        {
            var name = error.GetProperty("name").GetString()!;
            if (!answers.Contains(name))
                yield return $"a planted error names '{name}', which is no answer";
            else if (Holds(answers[name].First(), error))
                yield return $"a planted error gives the answer '{name}'";
        }
    }

    private static bool IsComplete(JsonElement answer)
    {
        foreach (var member in new[] { "verdict", "notVerdict" })
            if (answer.TryGetProperty(member, out var word))
                return word.GetString() is "good" or "refused" or "depends" or "not-verified";
        return answer.TryGetProperty("property", out _) || answer.TryGetProperty("atMost", out _) || answer.TryGetProperty("value", out _) && answer.TryGetProperty("tolerance", out _);
    }

    // True when the answer also takes the wrong answer.
    private static bool Holds(JsonElement answer, JsonElement error)
    {
        double? Number(JsonElement element, string member) => element.TryGetProperty(member, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;
        string? Text(JsonElement element, string member) => element.TryGetProperty(member, out var value) ? value.GetString() : null;
        if (Text(error, "verdict") is { } word)
            return Text(answer, "verdict") is { } right ? word == right : word != Text(answer, "notVerdict");
        if (Text(error, "property") is { } property)
            return property == Text(answer, "property");
        if (Number(error, "value") is not { } wrong)
            return true;
        var (value, tolerance) = (Number(answer, "value"), Number(answer, "tolerance") ?? 0);
        return !(Math.Abs(wrong - value ?? 0) > tolerance || wrong > Number(answer, "atMost") || wrong < Number(answer, "atLeast"));
    }
}
