using Design.Values;

namespace Design.Tests.Values;

public class VerdictTests
{
    [Theory]
    [InlineData(new[] { Verdict.Good, Verdict.Good }, Verdict.Good)]
    [InlineData(new[] { Verdict.Good, Verdict.Depends }, Verdict.Depends)]
    [InlineData(new[] { Verdict.Depends, Verdict.NotVerified, Verdict.Good }, Verdict.NotVerified)]
    [InlineData(new[] { Verdict.NotVerified, Verdict.Refused, Verdict.Good }, Verdict.Refused)]
    [InlineData(new Verdict[0], Verdict.NotVerified)]
    public void The_Worst_Line_Gives_The_Word_Of_The_Whole(Verdict[] lines, Verdict expected)
        => Assert.Equal(expected, Verdicts.Worst(lines));
}
