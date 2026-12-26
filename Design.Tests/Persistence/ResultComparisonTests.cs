using Design.Core.Persistence;
using Design.Values;

namespace Design.Tests.Persistence;

// ADR-0408 item 4 (row S4.3, TASK-0823): what changed between two results.
public sealed class ResultComparisonTests
{
    private static ResultLine Line(string name, Verdict word, params (string Name, double Value, string Unit)[] numbers)
        => new(name, word, null, [.. numbers.Select(number => new ResultNumber(number.Name, number.Value, number.Unit))]);

    [Fact]
    public void Each_Line_And_Each_Number_Goes_With_The_One_Of_Its_Name()
    {
        CalculationAnswer before = new([Line("motor A", Verdict.Refused, ("effort", 1.8, "N.m"), ("lag", 9, "deg")), Line("motor B", Verdict.Depends, ("effort", 0.5, "N.m"))]) { NotCounted = ["air", "heat"] };
        CalculationAnswer after = new([Line("motor B", Verdict.Good, ("effort", 0.4, "N.m")), Line("motor A", Verdict.Good, ("effort", 1.2, "N.m"))]) { NotCounted = ["heat", "floor"] };
        var changes = ResultComparison.Of(before, after);

        Assert.Equal((Verdict.Refused, Verdict.Good), (changes.Before, changes.After));
        Assert.Equal(["motor B", "motor A"], changes.Lines.Select(line => line.Name));
        Assert.Equal((Verdict.Refused, Verdict.Good), (changes.Lines[1].Before!.Verdict, changes.Lines[1].After!.Verdict));
        Assert.Equal(-0.1, changes.Lines[0].Numbers[0].Change!.Value, 1e-12);
        Assert.Equal(-0.6, changes.Lines[1].Numbers[0].Change!.Value, 1e-12);
        // The lag is absent after the change. It is not 0.
        Assert.Equal((9.0, null, null), (changes.Lines[1].Numbers[1].Before?.Value, changes.Lines[1].Numbers[1].After, changes.Lines[1].Numbers[1].Change));
        Assert.Equal("floor", Assert.Single(changes.NotCounted.Now));
        Assert.Equal("air", Assert.Single(changes.NotCounted.Before));
    }

    [Fact]
    public void What_Only_One_Result_Has_Stays_Visible()
    {
        // The same name with another unit is another number, and two lines with one name go in their order.
        CalculationAnswer before = new([Line("joint", Verdict.Good, ("effort", 1, "N")), Line("joint", Verdict.Refused), Line("gone", Verdict.Refused)]);
        CalculationAnswer after = new([Line("joint", Verdict.Depends, ("effort", 1, "N.m")), Line("joint", Verdict.Good), Line("new", Verdict.Good)]);
        var lines = ResultComparison.Of(before, after).Lines;

        Assert.Equal([("joint", Verdict.Good, Verdict.Depends), ("joint", Verdict.Refused, Verdict.Good), ("new", (Verdict?)null, Verdict.Good), ("gone", Verdict.Refused, null)],
            lines.Select(line => (line.Name, line.Before?.Verdict, line.After?.Verdict)));
        Assert.Equal([("N.m", null), ("N", (double?)null)], lines[0].Numbers.Select(number => ((number.After ?? number.Before)!.Unit, number.Change)));
    }
}
