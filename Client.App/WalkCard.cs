using Client.App.Ui;
using Design.Core.Persistence;

namespace Client.App;

// Row S7.15 (TASK-0834; sol-chocs-marche.md, section 4): the numbers of a motion on the floor, for the card of the motion, and the runs that the person kept. A need is rounded up.
internal static class WalkCard
{
    // The names of the calculation.
    private const string Floor = "floor", Part = "part of the motor that the motion uses";

    // The numbers of one run. Null: the answer does not have this number.
    private sealed record Numbers(double? Distance, double? Slip, double? Step, double? Tilt, double? Motor, double? Runs, double? Falls, double? Lost, double? Risk);

    // True when the calculation gave a motion on the floor.
    public static bool Has(CalculationAnswer answer) => Of(answer).Slip is not null;

    public static IEnumerable<AnswerCard.Row> Rows(CalculationAnswer answer, IReadOnlyList<CalculationResult> kept, WindowTexts texts)
    {
        var own = Of(answer);
        List<string> says = [];
        if (own.Slip is null)
            yield break;
        if (own is { Distance: { } distance, Tilt: { } tilt })
            says.Add(BendingCard.With(texts.Get("walk.distance"), BendingCard.Number(distance, "0"), Up(tilt, 10)));
        if (own.Step is { } step)
            says.Add(BendingCard.With(texts.Get("walk.step"), Up(step, 10)));
        else
            says.Add(BendingCard.With(texts.Get("walk.slip"), Up(own.Slip.Value, 10)));
        if (own.Motor is { } motor)
            says.Add(BendingCard.With(texts.Get("walk.motor"), Up(motor * 100, 1)));
        if (own is { Runs: { } runs, Falls: { } falls, Risk: { } risk })
            says.Add(BendingCard.With(texts.Get(own.Lost > 0 ? "walk.runs-lost" : "walk.runs"), runs, falls, Up(risk, 1), own.Lost));
        yield return new(string.Join(' ', says), false);
        if (kept.Count > 0)
            yield return new(string.Join('\n', kept.Select((run, at) => BendingCard.With(texts.Get("walk.kept"), at + 1, Short(Of(run.Answer), texts)))), false);
    }

    private static string Short(Numbers run, WindowTexts texts) => string.Join(", ", new[]
    {
        run.Distance is { } distance ? BendingCard.With(texts.Get("walk.kept-distance"), BendingCard.Number(distance, "0")) : null,
        (run.Step ?? run.Slip) is { } slip ? BendingCard.With(texts.Get("walk.kept-slip"), Up(slip, 10)) : null,
        run.Tilt is { } tilt ? BendingCard.With(texts.Get("walk.kept-tilt"), Up(tilt, 10)) : null,
        run.Motor is { } motor ? BendingCard.With(texts.Get("walk.kept-motor"), Up(motor * 100, 1)) : null,
        run.Risk is { } risk ? BendingCard.With(texts.Get("walk.kept-risk"), Up(risk, 1)) : null,
    }.OfType<string>());

    // The friction that the motion needs, or null.
    public static string? Friction(ResultLine line) => Value(line, "lowest friction with which") is { } need ? Up(need, 100) : null;

    private static Numbers Of(CalculationAnswer answer)
    {
        var floor = answer.Lines.FirstOrDefault(line => line.Name == Floor);
        var motors = answer.Lines.Where(line => line.Name.StartsWith("motor ", StringComparison.Ordinal)).Select(line => Value(line, Part)).ToList();
        // One motor with no number hides the most loaded one.
        double? motor = motors.Count > 0 && motors.All(part => part is not null) ? motors.Max() : null;
        return floor is null ? new(null, null, null, null, null, null, null, null, null)
            : new(Value(floor, "distance of the body"), Value(floor, "longest slip of a body"), Value(floor, "largest slip of a body in one step"), Value(floor, "largest tilt"), motor, Value(floor, "runs"), Value(floor, "falls"), Value(floor, "runs with no answer"), Value(floor, "highest risk"));
    }

    // "runs" is a whole name, and "runs with no answer" is another number.
    private static double? Value(ResultLine line, string start)
        => (line.Numbers.FirstOrDefault(number => number.Name == start) ?? line.Numbers.FirstOrDefault(number => number.Name.StartsWith(start + " ", StringComparison.Ordinal)))?.Value;

    // The error of the last digit of a calculation does not add one.
    private static string Up(double value, int parts) => BendingCard.Number(Math.Max(0, Math.Ceiling((value * parts) - 1e-6)) / parts, "0.##");
}
