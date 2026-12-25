using Design.Values;

namespace Design.Mechanics.Motors;

// What one run says. Worst is the number that goes to its limit, and a larger one is worse: a lag, a share of the motor.
public readonly record struct RunWord(Verdict Word, double Worst);

// The low and the high runs of a check (docs/design/sheets/pieces-reliees.md, sections 3.13 and 4).
//
// Word     see section 4: the order of its rules is the order of the lines below.
// Decides  the number that changes the result most when it changes alone. Null: no number changes it.
// Runs     the middle one, then each number alone at its low and at its high side, then each corner: bit i of its place says that number i is high.
public sealed record LowAndHighRuns(Verdict Word, int? Decides, IReadOnlyList<RunWord> Runs)
{
    // Each number more doubles the corners. A caller with more numbers puts together those that go together.
    private const int MostNumbers = 10;

    // The word of a check with uncertain numbers. The run receives one value for each number.
    //
    // Nobody says which side of a number is bad: a low friction is bad for a motor that brakes a load, and the bad side can change when another number does. So
    // each corner has its run. With no number, or with one that has the same value at its two sides, nobody tried the uncertainty, and the word is never "good".
    public static LowAndHighRuns Of(IReadOnlyList<LowHigh> numbers, Func<double[], RunWord> run)
    {
        // With no number for a side, a run would have to invent it.
        if (numbers.Count > MostNumbers || numbers.Any(number => number is not { Low: not null, Value: not null, High: not null, State: > ValueState.Unconfirmed }))
            return new(Verdict.NotVerified, null, []);

        double[] middle = [.. numbers.Select(number => number.Value!.Value)];
        double[] Alone(int one, double? value) => [.. middle.Select((of, i) => i == one ? value!.Value : of)];
        double[] Corner(int corner) => [.. numbers.Select((number, i) => ((corner >> i & 1) == 0 ? number.Low : number.High)!.Value)];
        var each = Enumerable.Range(0, numbers.Count);
        double[][] values = [middle, .. each.SelectMany(i => new[] { Alone(i, numbers[i].Low), Alone(i, numbers[i].High) }), .. Enumerable.Range(0, 1 << numbers.Count).Select(Corner)];
        RunWord[] runs = [.. values.Select(run)];

        double Change(int i) => Math.Max(Math.Abs(runs[1 + 2 * i].Worst - runs[0].Worst), Math.Abs(runs[2 + 2 * i].Worst - runs[0].Worst));
        var largest = each.Select(Change).DefaultIfEmpty(0).Max();
        int? decides = largest > 0 ? each.First(i => Change(i) == largest) : null;
        var tried = numbers.Count > 0 && numbers.All(number => number.Low < number.High && number.State > ValueState.Supposed);
        var word = runs.Any(of => of.Word == Verdict.NotVerified || double.IsNaN(of.Worst)) ? Verdict.NotVerified
            : runs.All(of => of.Word == Verdict.Refused) ? Verdict.Refused
            : tried && runs.All(of => of.Word == Verdict.Good) ? Verdict.Good
            : Verdict.Depends;
        return new(word, decides, runs);
    }
}
