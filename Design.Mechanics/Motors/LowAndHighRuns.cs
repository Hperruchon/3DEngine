using Design.Values;

namespace Design.Mechanics.Motors;

// One uncertain number of a motor: its strength, its friction, its rotor. LowIsBad says which side is bad for the motion.
public readonly record struct UncertainNumber(LowHigh Value, bool LowIsBad);

// What one run says. Worst is the number that goes to its limit, and a larger one is worse: a lag, a share of the motor.
public readonly record struct RunWord(Verdict Word, double Worst);

// The low and the high runs of a check (docs/design/sheets/pieces-reliees.md, sections 3.13 and 4).
//
// Word     see section 4: the order of its rules is the order of the lines below.
// Decides  the number that changes the result most when it changes alone. Null: no number changes it.
// Runs     the middle one, then each number alone at its low and at its high side, then all bad, then all good.
public sealed record LowAndHighRuns(Verdict Word, int? Decides, IReadOnlyList<RunWord> Runs)
{
    // The word of a check with uncertain numbers. The run receives one value for each number.
    public static LowAndHighRuns Of(IReadOnlyList<UncertainNumber> numbers, Func<double[], RunWord> run)
    {
        // With no number for a side, a run would have to invent it.
        if (numbers.Any(number => number.Value is not { Low: not null, Value: not null, High: not null, State: > ValueState.Unconfirmed }))
            return new(Verdict.NotVerified, null, []);

        double[] middle = [.. numbers.Select(number => number.Value.Value!.Value)];
        double[] All(bool bad) => [.. numbers.Select(number => (number.LowIsBad == bad ? number.Value.Low : number.Value.High)!.Value)];
        double[] Alone(int one, double? value) => [.. middle.Select((of, i) => i == one ? value!.Value : of)];
        var each = Enumerable.Range(0, numbers.Count);
        double[][] values = [middle, .. each.SelectMany(i => new[] { Alone(i, numbers[i].Value.Low), Alone(i, numbers[i].Value.High) }), All(bad: true), All(bad: false)];
        RunWord[] runs = [.. values.Select(run)];

        double Change(int i) => Math.Max(Math.Abs(runs[1 + 2 * i].Worst - runs[0].Worst), Math.Abs(runs[2 + 2 * i].Worst - runs[0].Worst));
        var largest = each.Select(Change).DefaultIfEmpty(0).Max();
        int? decides = largest > 0 ? each.First(i => Change(i) == largest) : null;
        var word = runs.Any(of => of.Word == Verdict.NotVerified || double.IsNaN(of.Worst)) ? Verdict.NotVerified
            : runs.All(of => of.Word == Verdict.Refused) ? Verdict.Refused
            : runs.Any(of => of.Word != Verdict.Good) || numbers.Any(number => number.Value.State <= ValueState.Supposed) ? Verdict.Depends
            : Verdict.Good;
        return new(word, decides, runs);
    }
}
