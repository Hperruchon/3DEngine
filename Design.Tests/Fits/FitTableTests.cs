using System.Text.Json.Nodes;
using Design.Tests.Governance;
using Design.Values;

namespace Design.Tests.Fits;

// ADR-0298 item 5 (row B1.1, TASK-0659): the table of the ranges against the answers that were read in the standard before the code
// (Design.Tests/Fits/Cases/table.json). ADR-0298 names this file in enforced-by.
public class FitTableTests
{
    private static readonly string[] Classes = [FitTable.SlideFine, FitTable.TurnFine, FitTable.Center, FitTable.Press, FitTable.Wide];

    private static readonly JsonNode Table = JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Fits", "Cases", "table.json"))!;

    private static JsonNode Case(string id) => Table["cases"]!.AsArray().Single(item => (string)item!["id"]! == id)!;

    private static double[] Numbers(JsonNode node) => [.. node.AsArray().Select(number => (double)number!)];

    private static double[]? Range(string fitClass, double size) => FitTable.Range(fitClass, size) is { } range ? [range.Minimum, range.Maximum] : null;

    // FIT-101, FIT-102 and FIT-105: each class that a line gives, exact, and "not-verified" is no range.
    [Theory]
    [InlineData("FIT-101", 50)]
    [InlineData("FIT-102", 16)]
    [InlineData("FIT-105", 7)]
    public void The_Range_Of_Each_Size_Is_The_One_Of_The_Case(string id, int count)
    {
        var read = 0;
        foreach (var line in Case(id)["expected"]!.AsArray())
        {
            var size = (double)line!["size"]!;
            if (line["answer"] is not null)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => FitTable.Range(FitTable.Wide, size));
                continue;
            }

            foreach (var fitClass in Classes.Where(name => line[name] is not null))
            {
                Assert.Equal(line[fitClass] is JsonArray range ? Numbers(range) : null, Range(fitClass, size));
                read++;
            }
        }

        Assert.Equal(count, read);
    }

    // Each cell and each range of the file, at the upper size and just above the lower one, so no row and no edge is left out.
    [Fact]
    public void Each_Cell_Is_The_One_Of_The_Standard()
    {
        Assert.Empty(WrongCells(Limits));
        foreach (var row in Table["gaps"]!["upTo250"]!.AsArray().Concat(Table["gaps"]!["wide"]!.AsArray()))
        {
            foreach (var fitClass in Classes.Where(name => row![name] is not null))
            {
                Assert.Equal(Numbers(row![fitClass]!), Range(fitClass, (double)row["upTo"]!));
                Assert.Equal(Numbers(row[fitClass]!), Range(fitClass, (double)row["above"]! + 0.001));
            }
        }
    }

    // FIT-103: a table with the wrong cell of a public copy. The smallest gap does not change, and the comparison still names the cell.
    [Fact]
    public void A_Wrong_Cell_Is_Found_And_Named()
    {
        var (given, expected) = (Case("FIT-103")["given"]!, Case("FIT-103")["expected"]!);
        var size = (double)given["upTo"]!;
        var wrong = Numbers(given["c11"]!);
        Assert.Equal((string)expected["named"]!,
            Assert.Single(WrongCells((part, at) => part == "c11" && at == size ? ((int)wrong[0], (int)wrong[1]) : Limits(part, at))));

        var right = Limits("c11", size)!.Value;
        Assert.Equal(Numbers(expected["c11"]!), new double[] { right.Lower, right.Upper });
        Assert.Equal(Numbers(expected["H11/c11"]!), Range(FitTable.Wide, size));
    }

    // FIT-107: the hole and the pin with the limits of the catalogue, in the range of the size of the hole.
    [Theory]
    [InlineData("h8", Verdict.Good)]
    [InlineData("m6", Verdict.Depends)]
    public void A_Bought_Pin_Gives_The_Word_Of_Its_Two_Limits(string pin, Verdict word)
    {
        var (given, expected) = (Case("FIT-107")["given"]!, Case("FIT-107")["expected"]!);
        LowHigh Part(string size, string limits)
        {
            var (middle, sides) = ((double)given[size]!, Numbers(given[limits]!));
            return new LowHigh(middle + sides[0], null, middle + sides[1], ValueState.Standard);
        }

        var range = FitTable.Range(FitTable.Wide, (double)given["hole"]!)!;
        Assert.Equal(Numbers(expected["range"]!), new[] { range.Minimum, range.Maximum });
        var gap = Part("hole", "holeLimits").Minus(Part("shaft", pin));
        var sides = Numbers(expected[pin]!["gap"]!);
        Assert.InRange(gap.Low!.Value, sides[0] - 1e-6, sides[0] + 1e-6);
        Assert.InRange(gap.High!.Value, sides[1] - 1e-6, sides[1] + 1e-6);
        Assert.Equal((string)expected[pin]!["verdict"]!, word.ToString().ToLowerInvariant());
        Assert.Equal(word, range.VerdictOf(gap));
    }

    // Registry, sections 3.2 and 11: a gap on a limit is inside, a missing side and an unconfirmed value decide nothing, and a guess never proves.
    [Theory]
    [InlineData(0.07, 0.07, ValueState.Standard, Verdict.Good)]
    [InlineData(0.0699995, 0.2200005, ValueState.Standard, Verdict.Good)]
    [InlineData(0.069998, 0.069998, ValueState.Standard, Verdict.Refused)]
    [InlineData(0.220002, 0.220002, ValueState.Typed, Verdict.Refused)]
    [InlineData(0.1, 0.23, ValueState.Standard, Verdict.Depends)]
    [InlineData(0.06, 0.23, ValueState.Standard, Verdict.Refused)]
    [InlineData(0.1, null, ValueState.Standard, Verdict.NotVerified)]
    [InlineData(null, 0.1, ValueState.Standard, Verdict.NotVerified)]
    [InlineData(0.1, 0.1, ValueState.Unconfirmed, Verdict.NotVerified)]
    [InlineData(0.1, 0.1, ValueState.Unknown, Verdict.NotVerified)]
    [InlineData(0.1, 0.1, ValueState.Supposed, Verdict.Depends)]
    public void The_Word_Of_A_Gap(double? low, double? high, ValueState state, Verdict word)
        => Assert.Equal(word, new FitRange(0.07, 0.22).VerdictOf(new LowHigh(low, null, high, state)));

    // ADR-0298 item 5: a size past the edge of a range by 0.000001 mm or less is on the edge.
    [Theory]
    [InlineData(10.0000005, 0.024, 0.08)]
    [InlineData(10.000002, 0.029, 0.095)]
    public void A_Size_On_An_Edge_Is_In_The_Lower_Range(double size, double center, double wide)
        => Assert.Equal((center, wide), (FitTable.Range(FitTable.Center, size)!.Maximum, FitTable.Range(FitTable.Wide, size)!.Minimum));

    [Theory]
    [InlineData("H7")]
    [InlineData("H7/x6")]
    public void A_Class_That_Is_Not_In_The_Table_Is_Refused(string fitClass)
        => Assert.Throws<ArgumentException>(() => FitTable.Range(fitClass, 10));

    [Fact]
    public void A_Size_That_Is_No_Number_Is_Refused()
        => Assert.Throws<ArgumentOutOfRangeException>(() => FitTable.Range(FitTable.Wide, double.NaN));

    private static (int Lower, int Upper)? Limits(string part, double size) => FitTable.Limits(part, size);

    // The cells that differ from the file, each with its name and its range. The two limits of a part count.
    private static List<string> WrongCells(Func<string, double, (int Lower, int Upper)?> limits)
    {
        var cells = Table["cells"]!;
        var wide = cells["c"]!.AsArray();
        var wrong = new List<string>();
        foreach (var row in cells["grades"]!.AsArray().Concat(cells["gradesAbove250"]!.AsArray()))
        {
            var size = (double)row!["upTo"]!;
            void Check(string part, int? deviation, string grade, bool above = false)
            {
                (int, int)? expected = deviation is { } end && row[grade] is { } cell ? above ? (end, end + (int)cell) : (end - (int)cell, end) : null;
                if (limits(part, size) != expected)
                    wrong.Add($"{part}, {row["above"]} to {size}");
            }

            Check("H7", 0, "IT7", above: true);
            Check("H8", 0, "IT8", above: true);
            Check("H11", 0, "IT11", above: true);
            Check("h6", 0, "IT6");
            Check("g6", (int?)row["g"], "IT6");
            Check("f7", (int?)row["f"], "IT7");
            Check("p6", (int?)row["p"], "IT6", above: true);
            Check("c11", (int)wide.Single(cell => (double)cell!["upTo"]! == size)!["c"]!, "IT11");
        }

        return wrong;
    }
}
