using Design.Values;

namespace Design.Mechanics.Ground;

// The same motion 60 times, each time with a small change of its start (docs/design/sheets/sol-chocs-marche.md, section 6.8). It is for a motion whose word changes with
// a small change of the start.
// Words        the word of each run, by its number, from 0.
// Seed         it gives the numbers of each run again.
// LowestRisk   the true part of the starts that fail is between the two, at 95 %. A run with no number can be good or refused, so it makes the range wider.
//              With a value that nobody knows, the range is from 0 to 1. With a supposed value, the range is only true if that value is.
public sealed record RepeatedRuns(Verdict Word, long Seed, IReadOnlyList<Verdict> Words, double LowestRisk, double HighestRisk)
{
    private const int Count = 60;
    private const long Modulus = 2147483647;

    // The two-sided 95 % point of the normal curve, and the part of the cases that the limit of 0 failed runs leaves out.
    private const double Normal = 1.959964;
    private const double LeftOut = 0.05;

    // The random numbers of each run, by its number.
    public IReadOnlyList<IReadOnlyList<double>> Starts { get; private init; } = [];

    // The numbers of the runs that are refused.
    public IReadOnlyList<int> Refused => Numbers(word => word == Verdict.Refused);

    // The numbers of the runs that have no answer: "not verified", or "it depends". None of them is left out without a word.
    public IReadOnlyList<int> WithoutAnswer => Numbers(word => word is not (Verdict.Good or Verdict.Refused));

    // numbers  how many random numbers from 0 to 1 a run needs. All of them come from one row before the first run, so each run has the same ones with each count of
    //          workers.
    // state    the weakest state of the values that each run uses.
    // run      gets the numbers of the run and gives its word.
    //
    // The runs are only some of the possible starts, so the word is never "good", also when each run is good. One run that is not verified gives "not verified".
    public static RepeatedRuns Of(long seed, int numbers, ValueState state, int workers, Func<IReadOnlyList<double>, Verdict> run)
    {
        if (seed is < 1 or >= Modulus || numbers < 1)
            throw new ArgumentException("A run has 1 number or more, and the seed is from 1 to 2147483646.");
        var row = seed;
        var starts = new double[Count][];
        for (var i = 0; i < Count; i++)
        {
            starts[i] = new double[numbers];
            for (var j = 0; j < numbers; j++)
                starts[i][j] = (row = 48271 * row % Modulus) / (double)Modulus;
        }

        var words = ParallelRuns.Of(Count, workers, number => run(starts[number]));
        var refused = words.Count(word => word == Verdict.Refused);
        if (state <= ValueState.Unconfirmed)
            return new(Verdict.NotVerified, seed, words, 0, 1) { Starts = starts };
        var word = FrictionRuns.Common(words, state == ValueState.Supposed, false);
        return new(word, seed, words, Risk(refused, Count).Low, Risk(Count - words.Count(one => one == Verdict.Good), Count).High) { Starts = starts };
    }

    // The true part that can be behind some failed runs of a count, at 95 %. The limits of Wilson are for the counts between the ends. At 0 they give too much, so
    // the limit is there the risk that shows no failed run in 5 % of the cases. The same is true for the good runs when each run fails.
    public static (double Low, double High) Risk(int failed, int count)
    {
        if (count < 1 || failed < 0 || failed > count)
            throw new ArgumentException("The failed runs are a part of the runs.");
        if (failed == 0)
            return (0, 1 - Root(count));
        if (failed == count)
            return (Root(count), 1);
        double n = count, part = failed / n, square = Normal * Normal;
        var middle = part + square / (2 * n);
        var half = Normal * Math.Sqrt(part * (1 - part) / n + square / (4 * n * n));
        return ((middle - half) / (1 + square / n), (middle + half) / (1 + square / n));
    }

    // The number whose power is 0.05. The steps of Newton start at 1 and come down to it, so the first step that does not go down is the end.
    private static double Root(int power)
    {
        for (var root = 1.0; ;)
        {
            var less = 1.0;
            for (var i = 1; i < power; i++)
                less *= root;
            var next = root - (less * root - LeftOut) / (power * less);
            if (!(next < root))
                return root;
            root = next;
        }
    }

    private IReadOnlyList<int> Numbers(Func<Verdict, bool> isOne) => [.. Enumerable.Range(0, Words.Count).Where(number => isOne(Words[number]))];
}
