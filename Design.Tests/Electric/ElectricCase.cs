using System.Text.Json;
using Design.Tests.Governance;
using Design.Values;

namespace Design.Tests.Electric;

// One file of expected answers. Another agent wrote it before the code (row S5.0).
internal static class ElectricCase
{
    public static JsonElement Read(string name) => JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Electric", "Cases", name + ".json")).RootElement;

    public static string[] Names(string name) => [.. Read(name).GetProperty("answers").EnumerateArray().Select(answer => answer.GetProperty("name").GetString()!)];

    public static double Number(string name, string answer)
        => Read(name).GetProperty("answers").EnumerateArray().Single(one => one.GetProperty("name").GetString() == answer).GetProperty("value").GetDouble();

    // Each answer of the file has a result that agrees with it: a number, a word, or a sentence of the file. A planted error is the result of a program with this
    // error, so it must not agree. "Without" names the steps of a formula by hand that the code does not have.
    public static void Check(string name, Dictionary<string, object> results, params string[] without)
    {
        var file = Read(name);
        var answers = file.GetProperty("answers").EnumerateArray().ToDictionary(answer => answer.GetProperty("name").GetString()!);
        Assert.Equal(answers.Keys.Except(without).Order(), results.Keys.Order());
        Assert.All(results, result => Assert.True(Passes(answers[result.Key], result.Value), $"{name}, {result.Key}: {result.Value}"));
        foreach (var planted in file.GetProperty("plantedErrors").EnumerateArray())
        {
            var answer = answers[planted.GetProperty("name").GetString()!];
            if (without.Contains(answer.GetProperty("name").GetString()))
                continue;
            object wrong = planted.TryGetProperty("value", out var value) ? value.GetDouble() : Word(planted.GetProperty("verdict"));
            Assert.False(Passes(answer, wrong), planted.GetProperty("error").GetString());
        }
    }

    private static Verdict Word(JsonElement word) => Enum.Parse<Verdict>(word.GetString()!, ignoreCase: true);

    private static bool Passes(JsonElement answer, object result) => result switch
    {
        double number => answer.TryGetProperty("value", out _) && Math.Abs(number - answer.GetProperty("value").GetDouble()) <= answer.GetProperty("tolerance").GetDouble(),
        Verdict word => answer.TryGetProperty("notVerdict", out var not) ? word != Word(not) : word == Word(answer.GetProperty("verdict")),
        string text => answer.TryGetProperty("property", out var property) && property.GetString() == text,
        _ => false,
    };
}
