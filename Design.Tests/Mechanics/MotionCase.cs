using System.Text.Json;
using Design.Tests.Governance;

namespace Design.Tests.Mechanics;

// The answers of a case file of the motion against the results of the code.
internal static class MotionCase
{
    public static void Judge(string name, Dictionary<string, double> results, params string[] later) => Judge(name, results, [], later);

    // Each answer of the case is in results when it is a number, in words when it is a word, or in later: another row calculates it. No planted number and no
    // planted word is an answer.
    public static void Judge(string name, Dictionary<string, double> results, Dictionary<string, string> words, params string[] later)
    {
        var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", name)).RootElement;
        string Key(JsonElement item) => item.GetProperty("name").GetString()!;
        string? Word(JsonElement item) => item.TryGetProperty("verdict", out var word) ? word.GetString() : null;
        var answers = file.GetProperty("answers").EnumerateArray().Where(answer => answer.TryGetProperty("value", out _) || Word(answer) is not null).ToDictionary(Key);
        Assert.Equal(answers.Keys.Order(), results.Keys.Concat(words.Keys).Concat(later).Order());
        Assert.All(words, word => Assert.Equal(Word(answers[word.Key]), word.Value));
        Assert.All(results, result =>
            Assert.Equal(answers[result.Key].GetProperty("value").GetDouble(), result.Value, answers[result.Key].GetProperty("tolerance").GetDouble()));
        var planted = file.GetProperty("plantedErrors").EnumerateArray().ToList();
        Assert.Subset(file.GetProperty("answers").EnumerateArray().Select(Key).ToHashSet(), planted.Select(Key).ToHashSet());
        Assert.All(planted.Where(error => Word(error) is not null && words.ContainsKey(Key(error))), error => Assert.NotEqual(Word(error), words[Key(error)]));
        Assert.All(planted.Where(error => error.TryGetProperty("value", out _) && results.ContainsKey(Key(error))), error =>
            Assert.NotEqual(error.GetProperty("value").GetDouble(), results[Key(error)], answers[Key(error)].GetProperty("tolerance").GetDouble()));
    }
}
