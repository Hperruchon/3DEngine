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

        Assert.Contains("if [ \"$RUNNER_OS\" != \"Linux\" ]; then", step, StringComparison.Ordinal);
        Assert.Contains($"filter=(--filter \"{OneSystem.Filter}\")", step, StringComparison.Ordinal);
        Assert.Contains("dotnet test --no-build \"${filter[@]}\"", step, StringComparison.Ordinal);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(workflow, "--filter"));
    }

    private static bool Marked(MemberInfo member)
        => member.GetCustomAttributesData().Any(attribute =>
            attribute.AttributeType == typeof(TraitAttribute)
            && attribute.ConstructorArguments is [{ Value: OneSystem.Trait }, { Value: OneSystem.Linux }]);
}
