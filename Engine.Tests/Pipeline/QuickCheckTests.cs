using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Engine.Tests.Governance;

namespace Engine.Tests.Pipeline;

// The quick check of the PC (ADR-0290, TASK-0643): eng/quick-check/plan.js chooses the tests of a change, and
// eng/quick-check/quick-check.js runs them at the same time. A wrong choice hides a fault until the run of GitHub after the
// merge, so these tests hold the choice, the list of the slow tests, and the answer of the program when a part fails.
public sealed class QuickCheckTests
{
    private static (int Code, string Text) Node(params string[] arguments)
    {
        var start = new ProcessStartInfo("node") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, WorkingDirectory = RepositoryFiles.Path() };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync();
        var text = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, text + error.GetAwaiter().GetResult());
    }

    private static JsonElement Plan(params string[] files)
    {
        var (code, text) = Node("eng/quick-check/quick-check.js", "--plan", "--files", string.Join(',', files));
        Assert.True(code == 0, text);
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    private static string[] Parts(JsonElement plan) => [.. plan.GetProperty("parts").EnumerateArray().Select(part => part.GetString()!)];

    private static string[] Slow(JsonElement plan, string project, string list)
        => [.. plan.GetProperty("projects").EnumerateArray().Where(one => one.GetProperty("name").GetString() == project)
            .SelectMany(one => one.GetProperty(list).EnumerateArray()).Select(test => test.GetString()!)];

    private static readonly string[] Gates = ["gates 1 of 4", "gates 2 of 4", "gates 3 of 4", "gates 4 of 4"];

    // A change of a document cannot break a calculation: the gates only.
    [Theory]
    [InlineData("docs/register.md")]
    [InlineData("tasks/TASK-0643-a-merge-waits-for-the-quick-tests.md")]
    [InlineData("CLAUDE.md")]
    public void A_Document_Runs_The_Gates_Only(string file)
        => Assert.Equal(Gates, Parts(Plan(file)));

    // A project runs each test project that references it, directly or through another project.
    [Theory]
    [InlineData("Engine.Kernel/Rational.cs", "3DEngine.ImageTests,Engine.Tests")]
    [InlineData("Engine.Cli/Program.cs", "Engine.Tests")]
    [InlineData("3DEngine.App/FaceArm.cs", "3DEngine.ImageTests a,3DEngine.ImageTests b")]
    [InlineData("3DEngine.Core/Any.cs", "3DEngine.ImageTests,3DEngine.Tests")]
    public void A_Project_Runs_The_Test_Projects_That_Use_It(string file, string expected)
        => Assert.Equal([.. Gates, .. expected.Split(',')], Parts(Plan(file)));

    // A doubt never removes a test: a file that no rule knows runs each test, with each slow one.
    [Theory]
    [InlineData("global.json")]
    [InlineData("Directory.Build.props")]
    [InlineData("a-new-folder/a-file.xyz")]
    public void A_File_That_No_Rule_Knows_Runs_Each_Test(string file)
    {
        var plan = Plan(file);
        Assert.True(plan.GetProperty("all").GetBoolean());
        foreach (var project in plan.GetProperty("projects").EnumerateArray())
            Assert.Equal(0, project.GetProperty("without").GetArrayLength());
        Assert.Equal([.. Gates, "3DEngine.ImageTests a", "3DEngine.ImageTests b", "3DEngine.Tests", "3DEngine.VisionTests", "Engine.Tests"], Parts(plan));
    }

    // A slow test runs when the change touches what it proves, or the test itself. Another change leaves it to GitHub.
    [Fact]
    public void A_Slow_Test_Runs_When_The_Change_Touches_What_It_Proves()
    {
        const string cut = "Engine.Tests.Drawing.SectionCutTests";
        const string filter = "Engine.Tests.Kernel.SideFilterTests.The_Filter_Gives_The_Exact_Side_Of_Each_Vertex_Of_A_Sphere";
        Assert.Contains(cut, Slow(Plan("Engine.Core/Drawing/SectionCut.cs"), "Engine.Tests", "with"));
        Assert.Contains(filter, Slow(Plan("Engine.Core/Drawing/SectionCut.cs"), "Engine.Tests", "without"));
        Assert.Contains(filter, Slow(Plan("Engine.Kernel/Rational.cs"), "Engine.Tests", "with"));
        Assert.Contains(cut, Slow(Plan("Engine.Kernel/Rational.cs"), "Engine.Tests", "with"));
        Assert.Contains(filter, Slow(Plan("Engine.Tests/Kernel/SideFilterTests.cs"), "Engine.Tests", "with"));
        Assert.Contains(cut, Slow(Plan("Engine.Tests/Kernel/SideFilterTests.cs"), "Engine.Tests", "without"));
        // "Engine.Api.Http" is not a path of "Engine.Api.Http.Server".
        Assert.DoesNotContain("Engine.Tests.Http.AgentForkTests", Slow(Plan("Engine.Api.Http.Server/Program.cs"), "Engine.Tests", "with"));
    }

    // A script runs the tests of the scripts, and a tool of the list runs its own tests.
    [Fact]
    public void A_Script_Runs_The_Tests_Of_The_Scripts()
    {
        var plan = Plan("eng/lane/lane.js");
        Assert.Equal([.. Gates, "Engine.Tests"], Parts(plan));
        Assert.Equal(["Engine.Tests.Pipeline.LaneToolTests"], Slow(plan, "Engine.Tests", "with"));
        Assert.Contains("Engine.Tests.Pipeline.", Slow(plan, "Engine.Tests", "only"));
        Assert.Contains("Engine.Tests.Pipeline.LaneToolTests", Slow(Plan("docs/design/order.md"), "Engine.Tests", "only"));
    }

    // Each test and each path of the list exists, so a new name of a test or of a folder does not take it out in silence.
    [Fact]
    public void The_List_Names_Tests_And_Paths_That_Exist()
    {
        var problems = new List<string>();
        var sources = new[] { "Engine.Tests", "3DEngine.ImageTests" }
            .SelectMany(folder => Directory.EnumerateFiles(RepositoryFiles.Path(folder), "*Tests.cs", SearchOption.AllDirectories))
            .ToLookup(file => Path.GetFileNameWithoutExtension(file)!);
        var lines = RepositoryFiles.Read("eng", "quick-check", "slow-tests.txt").Split('\n')
            .Select(line => Regex.Replace(line, "#.*$", "").Trim()).Where(line => line.Length > 0).ToList();
        Assert.True(lines.Count > 40, "the list is almost empty");
        foreach (var line in lines)
        {
            var halves = line.Split('|', StringSplitOptions.TrimEntries);
            foreach (var path in halves[1].Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(path => path[0] != '@'))
                if (!Path.Exists(RepositoryFiles.Path(path.Split('/'))))
                    problems.Add($"{halves[0]}: the path {path} does not exist");
            if (halves[0][0] == '@')
                continue;
            var name = halves[0].Split('.');
            var method = name[^1].EndsWith("Tests", StringComparison.Ordinal) ? null : name[^1];
            var type = method is null ? name[^1] : name[^2];
            var space = string.Join('.', name[..^(method is null ? 1 : 2)]);
            if (!sources[type].Any(file => File.ReadAllText(file) is var text && text.Contains($"namespace {space};", StringComparison.Ordinal)
                && Regex.IsMatch(text, $@"class {type}\b") && (method is null || Regex.IsMatch(text, $@"\b{method}\("))))
                problems.Add($"{halves[0]} is not a test");
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    // The quick check leaves out the gates of the program repo-gates with the words of the pipeline.
    [Fact]
    public void The_Quick_Check_And_The_Pipeline_Leave_Out_The_Same_Gates()
    {
        var program = RepositoryFiles.Read("eng", "quick-check", "quick-check.js");
        foreach (var word in OneSystem.LinuxFilter.Split('&'))
            Assert.Contains($"'{word}'", program, StringComparison.Ordinal);
    }

    // A part that fails, a part that cannot start and a part that ran no test each give a red answer, and a part that passes does
    // not hide them.
    [Theory]
    [InlineData("{name:'a',file:'node',args:['-e','console.log(\"Total: 3\")'],count:/Total: (\\d+)/}", true)]
    [InlineData("{name:'a',file:'node',args:['-e','console.log(\"Total: 3\");process.exit(1)'],count:/Total: (\\d+)/}", false)]
    [InlineData("{name:'a',file:'node',args:['-e','console.log(\"No test matches\")'],count:/Total: (\\d+)/}", false)]
    [InlineData("{name:'a',file:'no-such-program',args:[],count:/Total: (\\d+)/}", false)]
    [InlineData("{name:'a',file:'no-such-program',args:[]}", false)]
    public void A_Part_That_Fails_Or_Runs_Nothing_Is_Red(string part, bool passes)
    {
        const string good = "{name:'b',file:'node',args:['-e','console.log(\"Total: 1\")'],count:/Total: (\\d+)/}";
        var (code, text) = Node("-e", $"require('./eng/quick-check/quick-check.js').runAll([{part},{good}]).then(passed=>console.log('answer',passed))");
        Assert.Equal(0, code);
        Assert.Contains($"answer {(passes ? "true" : "false")}", text, StringComparison.Ordinal);
        Assert.Contains(passes ? "pass  a" : "FAIL  a", text, StringComparison.Ordinal);
    }

    // The parts of the gates hold each check one time: --part takes the places of one list, and a wrong part is refused.
    [Fact]
    public void The_Parts_Of_The_Gates_Are_One_List_Cut_By_Place()
    {
        var program = RepositoryFiles.Read("eng", "repo-gates", "Program.cs");
        Assert.Contains(".Where((_, index) => index % parts == part - 1)", program, StringComparison.Ordinal);
        Assert.Contains("part >= 1 && part <= parts", program, StringComparison.Ordinal);
        var quick = RepositoryFiles.Read("eng", "quick-check", "quick-check.js");
        Assert.Contains("for (let i = 1; i <= GATE_PARTS; i++)", quick, StringComparison.Ordinal);
        Assert.Contains("`${i}/${GATE_PARTS}`", quick, StringComparison.Ordinal);
    }
}
