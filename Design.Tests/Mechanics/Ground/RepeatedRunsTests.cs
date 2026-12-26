using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Tests.Governance;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;
using static Design.Tests.Mechanics.Ground.SolidScenes;

namespace Design.Tests.Mechanics.Ground;

// The repeated runs of a throw (docs/design/sheets/sol-chocs-marche.md, section 6.8; row S7.10).
public class RepeatedRunsTests
{
    private static JsonElement Answer(string name, string answer) => JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "Ground", name + ".json"))
        .RootElement.GetProperty("answers").EnumerateArray().Single(one => one.GetProperty("name").GetString() == answer);

    private static void Holds(string answer, double found)
    {
        var expected = Answer("GND-24", answer);
        Assert.Equal(expected.GetProperty("value").GetDouble(), 100 * found, expected.GetProperty("tolerance").GetDouble());
    }

    private static RepeatedRuns Words(Func<int, Verdict> word, ValueState state = ValueState.Measured)
    {
        // The first number of each run gives the number of the run.
        var next = Row(314159);
        var numbers = Enumerable.Range(0, 60).ToDictionary(_ => next());
        return RepeatedRuns.Of(314159, 1, state, 4, run => word(numbers[run[0]]));
    }

    [Fact]
    public void The_Counts_Give_The_Risk()
    {
        Holds("0 of 60: highest true risk", RepeatedRuns.Risk(0, 60).High);
        Holds("0 of 20: highest true risk", RepeatedRuns.Risk(0, 20).High);
        Holds("0 of 100: highest true risk", RepeatedRuns.Risk(0, 100).High);
        Holds("97 of 100: low end", RepeatedRuns.Risk(97, 100).Low);
        Holds("97 of 100: high end", RepeatedRuns.Risk(97, 100).High);
        Assert.Equal(Answer("GND-24", "0 falls of 60 runs: word").GetProperty("verdict").GetString(), Verdicts.Token(Words(_ => Verdict.Good).Word));
        Assert.Equal(Answer("GND-24", "60 falls of 60 runs: word").GetProperty("verdict").GetString(), Verdicts.Token(Words(_ => Verdict.Refused).Word));
    }

    // The second way starts from the limits. At each limit of Wilson, the count is 1.959964 times the spread of the true part away. At 0, no failed run comes in 5 % of
    // the cases.
    [Fact]
    public void Each_Limit_Gives_Its_Count_Back()
    {
        for (var count = 1; count <= 100; count++)
            for (var failed = 0; failed <= count; failed++)
            {
                var (low, high) = RepeatedRuns.Risk(failed, count);
                var part = (double)failed / count;
                Assert.True(0 <= low && low <= part && part <= high && high <= 1, $"{failed} of {count}");
                foreach (var limit in new[] { low, high }.Where(_ => failed > 0 && failed < count))
                    Assert.Equal(1.959964 * Math.Sqrt(limit * (1 - limit) / count), Math.Abs(part - limit), 1e-12);
                if (failed == 0)
                    Assert.Equal(0.05, Math.Pow(1 - high, count), 1e-12);
                if (failed == count)
                    Assert.Equal(0.05, Math.Pow(low, count), 1e-12);
            }
    }

    // A run with no answer has its number in the list and makes the risk wider. It never makes the word better.
    [Fact]
    public void A_Run_With_No_Answer_Is_Counted_And_Named()
    {
        var one = Words(run => run == 17 ? Verdict.NotVerified : Verdict.Good);
        Assert.Equal((Verdict.NotVerified, 0, RepeatedRuns.Risk(1, 60).High), (one.Word, one.LowestRisk, one.HighestRisk));
        Assert.Equal([17], one.WithoutAnswer);
        Assert.Empty(one.Refused);

        var two = Words(run => run switch { 3 => Verdict.Refused, 59 => Verdict.Depends, _ => Verdict.Good });
        Assert.Equal((Verdict.Depends, RepeatedRuns.Risk(1, 60).Low, RepeatedRuns.Risk(2, 60).High), (two.Word, two.LowestRisk, two.HighestRisk));
        Assert.Equal([59], two.WithoutAnswer);
        Assert.Equal([3], two.Refused);

        Assert.Equal(Verdict.NotVerified, Words(run => run == 0 ? Verdict.NotVerified : Verdict.Refused).Word);
        Assert.Equal(Verdict.Depends, Words(run => run == 0 ? Verdict.Depends : Verdict.Refused).Word);
        Assert.Equal(Verdict.Depends, Words(_ => Verdict.Refused, ValueState.Supposed).Word);
        var unconfirmed = Words(_ => Verdict.Good, ValueState.Unconfirmed);
        Assert.Equal((Verdict.NotVerified, 0.0, 1.0), (unconfirmed.Word, unconfirmed.LowestRisk, unconfirmed.HighestRisk));
        Assert.Throws<OperationCanceledException>(() => Words(run => run < 9 ? Verdict.Good : throw new OperationCanceledException()));
    }

    // The word against its rule in one line for each word, for random lists.
    [Fact]
    public void The_Word_Is_Never_Better_Than_Its_Runs()
    {
        var random = new Random(5);
        for (var i = 0; i < 400; i++)
        {
            Verdict[] choices = [.. new[] { Verdict.NotVerified, Verdict.Refused, Verdict.Depends, Verdict.Good }.Where(_ => random.Next(2) == 0).DefaultIfEmpty(Verdict.Good)];
            Verdict[] words = [.. Enumerable.Range(0, 60).Select(_ => choices[random.Next(choices.Length)])];
            var runs = Words(run => words[run]);
            var expected = words.Any(word => word == Verdict.NotVerified) ? Verdict.NotVerified : words.All(word => word == Verdict.Refused) ? Verdict.Refused : Verdict.Depends;
            Assert.Equal((expected, 60), (runs.Word, runs.Refused.Count + runs.WithoutAnswer.Count + words.Count(word => word == Verdict.Good)));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2147483647)]
    [InlineData(-5)]
    public void A_Seed_With_No_Row_Is_No_Seed(long seed) => Assert.Throws<ArgumentException>(() => RepeatedRuns.Of(seed, 1, ValueState.Measured, 1, _ => Verdict.Good));

    // The numbers of the 60 runs are one row, in the order of the runs, and they do not depend on the workers.
    [Fact]
    public void Each_Run_Has_Its_Own_Numbers_From_The_Seed()
    {
        var next = Row(77);
        double[][] row = [.. Enumerable.Range(0, 60).Select(_ => new[] { next(), next(), next() })];
        foreach (var workers in new[] { 1, 8 })
        {
            var seen = new System.Collections.Concurrent.ConcurrentBag<double[]>();
            RepeatedRuns.Of(77, 3, ValueState.Measured, workers, numbers =>
            {
                seen.Add([.. numbers]);
                return Verdict.Good;
            });
            Assert.Equal(row.OrderBy(run => run[0]), seen.OrderBy(run => run[0]));
        }
    }

    // GND-23. eng/long-cases runs the 300 throws and counts the sides.
    [Fact]
    public void A_Thrown_Cube_Comes_To_Rest_On_One_Side()
    {
        var thrown = Throws(10, false);
        foreach (var (side, gain, _) in ParallelRuns.Of(10, 4, number => Fall(thrown[number])))
        {
            Assert.InRange(side, 0, 5);
            Assert.InRange(gain, 0, Answer("GND-23", "largest gain of energy in a throw").GetProperty("atMost").GetDouble());
        }
    }

    // GND-48, run B. eng/long-cases runs the 60 throws. The first run ends last, so an order of the ends is not the order of the numbers.
    [Fact]
    public void Each_Count_Of_Workers_Gives_The_Same_Bytes()
    {
        var thrown = Throws(8, false);
        byte[][] Ends(int workers) => ParallelRuns.Of(thrown.Length, workers, number => InSlices(thrown[number], number == 0 ? 160 : 40, 1));
        var one = Ends(1);
        Assert.Equal(one, Ends(8));
        Assert.Equal(one, Ends(3));
        Assert.Equal(8, one.Select(Convert.ToHexString).Distinct().Count());
    }

    // GND-48, run A. eng/long-cases does the same with 40 throws. The planted error is here too: with no closed contacts, the bytes are other ones.
    [Fact]
    public void Each_Size_Of_Slice_Gives_The_Same_Bytes()
    {
        var thrown = Throws(1, false)[0];
        var whole = InSlices(thrown, 600, 1);
        Assert.Equal(whole, InSlices(thrown, 600, 4));
        Assert.Equal(whole, InSlices(thrown, 600, 40));
        Assert.NotEqual(whole, InSlices(thrown, 600, 40, state => state with { Contacts = [.. state.Contacts.Select(_ => default(ContactState))] }));
    }

    // GND-48: the time of a step comes from its number. A sum of 1,000 steps of 1 ms gives 1.0000000000000007 s.
    [Fact]
    public void The_Time_After_A_Thousand_Steps_Is_Exact()
    {
        var block = new GroundStep([new(Alone(Solid(0.1, BlockSize), default, NoTurn), true)], [], []);
        var last = 0.0;
        var run = GroundRun.Of(block, block.Start([[]]), 1, 1, [], (piece, _) => last = piece.End.Time);
        Assert.Null(run.Fault);
        Assert.Equal(Answer("GND-48", "time after 1,000 steps").GetProperty("value").GetDouble(), last);
    }
}
