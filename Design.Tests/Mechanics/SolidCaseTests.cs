using System.Text.Json;
using Design.Tests.Governance;

namespace Design.Tests.Mechanics;

// Row S8.0 (TASK-0812): the expected answers of the strength of a whole part. No code of the calculation exists yet, so this test holds the files
// only. In addition to the rules of each file of answers, a number has its unit and its tolerance, and each answer says how sure it is.
public sealed class SolidCaseTests
{
    private static readonly string Folder = RepositoryFiles.Path("Design.Tests", "Mechanics", "Cases", "Solid");

    // Case 40 is a real measure that a person can make. It has no file.
    private static readonly string[] Names = [.. Enumerable.Range(23, 17).Append(41).Select(number => $"SOL-{number}"), "SOL-CLAMP", "SOL-CLAMP-5E"];

    [Fact]
    public void Each_Case_Has_Its_File_And_Each_Answer_Says_How_Sure_It_Is()
    {
        var files = Directory.GetFiles(Folder, "*.json");
        Assert.Equal(Names.Order(StringComparer.Ordinal), files.Select(file => Path.GetFileNameWithoutExtension(file)).Order(StringComparer.Ordinal));
        var faults = ExpectedCaseFiles.Faults(files, More);
        Assert.True(faults.Length == 0, string.Join("\n", faults));
    }

    private static IEnumerable<string> More(JsonElement root)
    {
        static string? Text(JsonElement element, string member) => element.TryGetProperty(member, out var value) ? value.GetString() : null;
        if (string.IsNullOrWhiteSpace(Text(root, "source")) || string.IsNullOrWhiteSpace(Text(root, "checked")) || root.GetProperty("readings").GetArrayLength() == 0)
            yield return "it has no source, no line about its check or no note";
        var units = new Dictionary<string, string?>();
        foreach (var answer in root.GetProperty("answers").EnumerateArray())
        {
            var name = Text(answer, "name")!;
            units[name] = Text(answer, "unit");
            if (Text(answer, "kind") is not ("formula" or "published" or "own-calculation" or "rule"))
                yield return $"the answer '{name}' does not say how sure it is";
            if (string.IsNullOrWhiteSpace(Text(answer, "how")))
                yield return $"the answer '{name}' does not say how a person calculates it";
            var isNumber = answer.TryGetProperty("value", out var value) || answer.TryGetProperty("atMost", out _) || answer.TryGetProperty("atLeast", out _);
            if (isNumber && string.IsNullOrWhiteSpace(units[name]))
                yield return $"the answer '{name}' has no unit";
            if (value.ValueKind != JsonValueKind.Undefined
                && !(value.ValueKind == JsonValueKind.Number && answer.TryGetProperty("tolerance", out var tolerance) && tolerance.GetDouble() >= 0))
                yield return $"the answer '{name}' has a value that is no number, or no tolerance";
        }

        foreach (var error in root.GetProperty("plantedErrors").EnumerateArray())
            if (error.TryGetProperty("value", out _) && Text(error, "unit") != units.GetValueOrDefault(Text(error, "name")!))
                yield return $"a planted error of '{Text(error, "name")}' has another unit";
    }
}
