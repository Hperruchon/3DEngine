using System.Globalization;
using System.Text.Json;
using Design.Tests.Governance;

namespace Design.Tests.Making;

// One file of Design.Tests/Making/Cases (rows B7.1 to B7.11), or of the same folder of another subject. Two agents calculated its answers before the code.
internal sealed class MakingCase
{
    private readonly JsonElement _root;
    private readonly HashSet<string> _seen = [];

    private MakingCase(string id, string folder) => _root = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", folder, "Cases", id + ".json")).RootElement;

    public static MakingCase Read(string id, string folder = "Making") => new(id, folder);

    public IEnumerable<string> Names => _root.GetProperty("answers").EnumerateArray().Select(answer => answer.GetProperty("name").GetString()!);

    // The value of the program is the answer with this name, and no planted error of the file gives the same value. A number has its tolerance.
    public void Is(string name, object? mine)
    {
        var answer = _root.GetProperty("answers").EnumerateArray().Single(item => item.GetProperty("name").GetString() == name);
        var tolerance = answer.TryGetProperty("tolerance", out var some) ? some.GetDouble() : 0;
        var expected = answer.TryGetProperty("value", out var value) ? value : answer.TryGetProperty("verdict", out var word) ? word : answer.GetProperty("property");
        Assert.True(Same(expected, mine, tolerance), string.Create(CultureInfo.InvariantCulture, $"{name}: {mine}, and not {expected}."));
        foreach (var error in _root.GetProperty("plantedErrors").EnumerateArray().Where(error => error.GetProperty("name").GetString() == name))
            Assert.False(Same(error.GetProperty("value"), mine, tolerance), $"{name}: the program has the planted error \"{error.GetProperty("error").GetString()}\".");
        _seen.Add(name);
    }

    // Each answer was compared, or its row is a later one.
    public void Whole(params string[] later) => Assert.Equal(Names.Order(StringComparer.Ordinal), _seen.Concat(later).Order(StringComparer.Ordinal));

    private static bool Same(JsonElement expected, object? mine, double tolerance) => expected.ValueKind == JsonValueKind.Number
        ? mine is double number && Math.Abs(number - expected.GetDouble()) <= tolerance + 1e-12
        : expected.GetString() == mine as string;
}
