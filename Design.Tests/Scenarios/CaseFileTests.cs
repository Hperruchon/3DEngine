using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Mechanics;

namespace Design.Tests.Scenarios;

// P0.568 (TASK-1767): each file of a folder Cases with the member "run" is a test, with no line of C# for it. CaseRun.cs gives the form.
public sealed partial class CaseFileTests
{
    private static readonly IReadOnlyDictionary<string, string> Files = Directory.EnumerateDirectories(RepositoryFiles.Path("Design.Tests")).Where(folder => Path.GetFileName(folder) is not ("bin" or "obj"))
        .SelectMany(folder => Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories)).Where(file => file.Split('/', '\\').Contains("Cases") && Runnable().IsMatch(File.ReadAllText(file)))
        .ToDictionary(RepositoryFiles.Relative);

    // The cases run side by side, and each test waits for its own.
    private static readonly SemaphoreSlim Free = new(Math.Max(1, Environment.ProcessorCount / 2));
    private static readonly ConcurrentDictionary<(string File, string Host), Lazy<Task>> Runs = new();

    // A line of a run in a file with no member "run" is a mistake, so that file is in the list too and fails.
    [GeneratedRegex("\"(run|do|ask|send)\"\\s*:")]
    private static partial Regex Runnable();

    public static TheoryData<string, string> RouteCases() => Cases(file => !CaseRun.IsSlow(file) && !CaseRun.HasGeometry(file), withFaults: true);

    public static TheoryData<string, string> GeometryCases() => Cases(file => !CaseRun.IsSlow(file) && CaseRun.HasGeometry(file));

    public static TheoryData<string, string> SlowCases() => Cases(CaseRun.IsSlow);

    private static TheoryData<string, string> Cases(Func<JsonObject, bool> isIn, bool withFaults = false)
    {
        var cases = new TheoryData<string, string>();
        foreach (var (name, path) in Files)
        {
            try
            {
                var file = CaseRun.Parsed(File.ReadAllText(path));
                foreach (var host in isIn(file) ? CaseRun.Hosts(file) : [])
                    cases.Add(name, host);
            }
            catch (Exception fault) when (fault is CaseFault or JsonException)
            {
                if (withFaults)
                    cases.Add(name, "plain"); // Its own test fails, and says the fault.
            }
        }

        return cases;
    }

    [Theory]
    [MemberData(nameof(RouteCases))]
    public Task The_Case_Of_A_Route_Has_Its_Answers(string file, string host) => Start(file, host);

    [NativeManifoldTheory]
    [MemberData(nameof(GeometryCases))]
    public async Task The_Case_Has_Its_Answers(string file, string host)
    {
        foreach (var one in GeometryCases())
            _ = Start((string)one[0], (string)one[1]);
        await Start(file, host);
    }

    [NativeManifoldTheory]
    [MemberData(nameof(SlowCases))]
    public Task The_Slow_Case_Has_Its_Answers(string file, string host) => Start(file, host);

    // The quick check runs the slow test only when a file of its line changes.
    [Fact]
    public void Each_Slow_Case_Is_In_The_Line_Of_The_Slow_Test()
    {
        var line = File.ReadLines(RepositoryFiles.Path("eng/quick-check/slow-tests.txt")).Single(one => one.Contains(nameof(The_Slow_Case_Has_Its_Answers), StringComparison.Ordinal));
        Assert.Empty(SlowCases().Select(one => (string)one[0]).Except(line.Split(' ')));
    }

    private static Task Start(string file, string host) => Runs.GetOrAdd((file, host), key => new(() => Task.Run(async () =>
    {
        await Free.WaitAsync();
        try
        {
            var read = CaseRun.Parsed(File.ReadAllText(Files[key.File]));
            if (read.ContainsKey("answers"))
                Assert.Empty(ExpectedCaseFiles.Faults([Files[key.File]]));
            await CaseRun.Run(read, key.Host);
        }
        finally
        {
            Free.Release();
        }
    }))).Value;

    // The reader itself: a case that it cannot read, or that checks nothing, never passes.
    [NativeManifoldTheory]
    [InlineData("""{ "do": "CreateBoxes" }""", "E-CMD-UNKNOWN")]
    [InlineData("""{ "do": "CreateBox", "with": { "sizeX": 1, "sizeY": 1, "sizeZ": 1, "size": 1 } }""", "size")]
    [InlineData("""{ "do": "CreateBox", "with": { "sizeX": 1, "sizeY": 1, "sizeZ": 1 }, "refused": "E-GEOM-BODY-NOT-FOUND" }""", "accepted")]
    [InlineData("""{ "do": "CreateBox", "with": { "sizeX": 1, "sizeY": 1, "sizeZ": 1 } }""", "checks nothing")]
    [InlineData("""{ "do": "CreateBox", "with": { "sizeX": "${other.id}" } }""", "other")]
    [InlineData("""{ "ask": "GetBody", "expect": { "bodies.length": 0 } }""", "E-QRY-UNKNOWN")]
    [InlineData("""{ "ask": "GetBodies" }""", "checks nothing")]
    [InlineData("""{ "ask": "GetBodies", "expect": { "body.length": 0 } }""", "body")]
    [InlineData("""{ "ask": "GetBodies", "expect": { "bodies[*].name": "a" } }""", "empty")]
    [InlineData("""{ "ask": "GetBodies", "expect": { "bodies.length": 1 } }""", "1 was expected, and it is 0")]
    [InlineData("""{ "ask": "GetBodies", "expect": { "bodies.length": { "value": 0 } } }""", "is not known")]
    [InlineData("""{ "ask": "GetBodies", "expect": { "bodies.length": { "value": 0, "tolerance": 0, "unit": "mm" } } }""", "is not known")]
    [InlineData("""{ "ask": "GetBodies", "expect": { "bodies.length": { "answer": "none" } } }""", "no answer 'none'")]
    [InlineData("""{ "ask": "GetBodies", "expects": {}, "as": "a" }""", "expects")]
    [InlineData("""{ "send": "GET /nothing", "expect": { "status": 404 } }""", "has no route")]
    [InlineData("""{ "send": "* /nothing", "expect": { "status": 404 } }""", "no route")]
    [InlineData("""{ "send": "GET /document?${q}", "each": { "q": ["a=1", "b=2"] }, "expect": { "status": 403 } }""", "a=1")]
    [InlineData("""{ "send": "GET /document", "each": { "origin": ["https://evil.example"] }, "expect": { "status": 200 } }""", "name of each")]
    [InlineData("""{ "send": "GET /document", "with": { "name": "a" }, "expect": { "status": 200 } }""", "no body")]
    [InlineData("""{ "send": "GET /document", "refused": "E-API-PERSON-ONLY" }""", "E-API-PERSON-ONLY")]
    [InlineData("""{ "ask": "GetBodies", "expect": { "bodies.length": 99 }, "expect": { "bodies.length": 0 } }""", "expect")]
    [InlineData("""{ "ask": "GetBodies", "expect": { "bodies.length": { "value": 99, "tolerance": 0, "contains": "0" } } }""", "contains")]
    [InlineData("""{ "ask": "GetBodies", "expect": { "bodies.length": { "from": [0, 0], "value": 0, "tolerance": 0 } } }""", "count of numbers")]
    public async Task A_Case_With_A_Mistake_Fails(string line, string said)
    {
        var fault = await Assert.ThrowsAnyAsync<Exception>(() => CaseRun.Run(CaseRun.Parsed($$"""{ "run": { "lines": [{{line}}] } }"""), "plain"));
        Assert.Contains(said, fault.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "answers": [{ "name": "a", "value": 0, "tolerance": 0 }, { "name": "b", "value": 1, "tolerance": 0 }], "run": { "lines": [LINE] } }""", "answers: b")]
    [InlineData("""{ "answers": [{ "name": "a", "value": 0, "tolerance": 0 }], "plantedErrors": [{ "error": "e", "name": "a", "value": 0 }], "run": { "lines": [LINE] } }""", "accepts the planted error")]
    [InlineData("""{ "answers": [{ "name": "a", "value": 0, "tolerance": 0 }], "plantedErrors": [{ "error": "e", "name": "c", "value": 1 }], "run": { "lines": [LINE] } }""", "names no answer")]
    [InlineData("""{ "answers": [{ "name": "a", "value": 0, "tolerance": 0 }], "run": { "hosts": [], "lines": [LINE] } }""", "empty list of hosts")]
    public async Task A_File_With_A_Mistake_Fails(string file, string said)
    {
        var text = file.Replace("LINE", """{ "ask": "GetBodies", "expect": { "bodies.length": { "answer": "a" } } }""", StringComparison.Ordinal);
        Assert.Contains(said, (await Assert.ThrowsAsync<CaseFault>(() => CaseRun.Run(CaseRun.Parsed(text), "plain"))).Message, StringComparison.Ordinal);
    }
}
