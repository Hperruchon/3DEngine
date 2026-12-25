using System.Text.Json;
using Design.Tests.Governance;

namespace Design.Tests.Mechanics;

// The answers of a case file of the motion against the results of the code.
internal static class MotionCase
{
    // Each answer of the case with a number is in results, or in later: another row calculates it. No planted number is in results.
    public static void Judge(string name, Dictionary<string, double> results, params string[] later)
    {
        var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", name)).RootElement;
        string Key(JsonElement item) => item.GetProperty("name").GetString()!;
        var answers = file.GetProperty("answers").EnumerateArray().Where(answer => answer.TryGetProperty("value", out _)).ToDictionary(Key);
        Assert.Equal(answers.Keys.Order(), results.Keys.Concat(later).Order());
        Assert.All(results, result =>
            Assert.Equal(answers[result.Key].GetProperty("value").GetDouble(), result.Value, answers[result.Key].GetProperty("tolerance").GetDouble()));
        var planted = file.GetProperty("plantedErrors").EnumerateArray().ToList();
        Assert.Subset(file.GetProperty("answers").EnumerateArray().Select(Key).ToHashSet(), planted.Select(Key).ToHashSet());
        Assert.All(planted.Where(error => error.TryGetProperty("value", out _) && results.ContainsKey(Key(error))), error =>
            Assert.NotEqual(error.GetProperty("value").GetDouble(), results[Key(error)], answers[Key(error)].GetProperty("tolerance").GetDouble()));
    }
}
