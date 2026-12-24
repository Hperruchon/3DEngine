using System.Reflection;

namespace Engine.Tests.Governance;

// The owner, 2026-12-20, Q1 A (TASK-0614): the tests that run on Ubuntu only are the members of OneSystem, and the step "Test"
// of the job "Gate" excludes them off Linux with the filter of OneSystem.
public class OneSystemListTests
{
    // Each class and each method of Engine.Tests with the trait of OneSystem, and no other, is in OneSystem.Members.
    [Fact]
    public void Each_Test_Of_One_System_Is_In_The_List()
    {
        var marked = new List<string>();
        foreach (var type in typeof(OneSystem).Assembly.GetTypes())
        {
            if (Marked(type))
                marked.Add(type.FullName!);
            marked.AddRange(type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(Marked)
                .Select(method => $"{type.FullName}.{method.Name}"));
        }

        Assert.Equal(OneSystem.Members.Order(StringComparer.Ordinal), marked.Order(StringComparer.Ordinal));
    }

    // The step "Test" gives the filter off Linux, and only there.
    [Fact]
    public void The_Step_Test_Excludes_The_Tests_Of_One_System_Off_Linux()
    {
        var workflow = RepositoryFiles.Read(".github", "workflows", "ci.yml").Replace("\r\n", "\n");
        var start = workflow.IndexOf("      - name: Test\n", StringComparison.Ordinal);
        Assert.True(start >= 0, "ci.yml has no step \"Test\".");
        var end = workflow.IndexOf("\n      - name: ", start + 1, StringComparison.Ordinal);
        var step = workflow[start..(end < 0 ? workflow.Length : end)];

        Assert.Contains($"filter=(--filter \"{OneSystem.LinuxFilter}\")\n          if [ \"$RUNNER_OS\" != \"Linux\" ]; then", step, StringComparison.Ordinal);
        Assert.Contains($"filter=(--filter \"{OneSystem.Filter}\")", step, StringComparison.Ordinal);
        Assert.Contains("dotnet test --no-build \"${filter[@]}\"", step, StringComparison.Ordinal);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(workflow, "--filter").Count);
    }

    // The filter on Linux leaves out the gates of the program repo-gates, and no other test (ADR-0290): each class that it
    // leaves out is in a file that the program compiles, and each such file is there.
    [Fact]
    public void The_Filter_On_Linux_Leaves_Out_The_Gates_Of_The_Program_Only()
    {
        var project = RepositoryFiles.Read("eng", "repo-gates", "RepoGates.csproj");
        Assert.Contains(@"Engine.Tests\Governance\*GateTests.cs", project, StringComparison.Ordinal);
        Assert.Contains(@"Engine.Tests\Diagnostics\DiagnosticsRegistryGateTests.cs", project, StringComparison.Ordinal);

        // The words of LinuxFilter, on the full name of each test method: "namespace.class.method".
        var left = typeof(OneSystem).Assembly.GetTypes()
            .Where(type => type.GetMethods().Any(method => method.IsDefined(typeof(FactAttribute), inherit: true)))
            .Where(type => $"{type.FullName}.".Contains(".Governance.", StringComparison.Ordinal) && $"{type.FullName}.".Contains("GateTests.", StringComparison.Ordinal)
                || $"{type.FullName}.".Contains(".DiagnosticsRegistryGateTests.", StringComparison.Ordinal))
            .Select(type => type.Name).Order(StringComparer.Ordinal).ToList();
        var compiled = Directory.EnumerateFiles(RepositoryFiles.Path("Engine.Tests", "Governance"), "*GateTests.cs")
            .Append(RepositoryFiles.Path("Engine.Tests", "Diagnostics", "DiagnosticsRegistryGateTests.cs"))
            .Select(file => Path.GetFileNameWithoutExtension(file)!).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(compiled, left);
    }

    private static bool Marked(MemberInfo member)
        => member.GetCustomAttributesData().Any(attribute =>
            attribute.AttributeType == typeof(TraitAttribute)
            && attribute.ConstructorArguments is [{ Value: OneSystem.Trait }, { Value: OneSystem.Linux }]);
}
