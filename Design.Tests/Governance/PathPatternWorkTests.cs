using WriteSetCheck;
using Xunit;

namespace Design.Tests.Governance;

// The work of the path patterns, as a count and not as a time (TASK-0442, R-0074, ADR-0173
// item 4). Until TASK-0442 TaskFiles.PathPattern compiled a new expression at each call, and a
// gate that compared many paths took near the hang limit of 2 minutes of the step "Test".
// The counter of TaskFiles counts the expressions of one thread only, so a test of another
// class that runs at the same time does not change the count.
public class PathPatternWorkTests
{
    [Fact]
    public void A_Pattern_Gives_One_Expression_That_Is_Built_Once()
    {
        // A pattern that only this call uses, so that this thread builds it. Until TASK-0455 the
        // pattern was the same at each call, and a second call of the test on another thread at
        // the same time could build it first.
        var pattern = $"eng/path-pattern-work-probe/{Guid.NewGuid():N}/*.cs";
        var before = TaskFiles.PatternsBuiltOnThisThread;

        var first = TaskFiles.PathPattern(pattern);
        var second = TaskFiles.PathPattern(pattern);

        Assert.Same(first, second);
        Assert.Equal(1, TaskFiles.PatternsBuiltOnThisThread - before);
    }
}
