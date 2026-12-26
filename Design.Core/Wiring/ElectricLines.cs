using Design.Core.Queries;
using Design.Values;

namespace Design.Core.Wiring;

// The lines of the check, in the order in which it finds them.
internal sealed class ElectricLines
{
    private const string Component = "component";
    private const string Connection = "connection";

    private readonly List<(ElectricLine Line, Verdict Word)> _lines = [];

    public IReadOnlyList<ElectricLine> Lines => [.. _lines.Select(one => one.Line)];

    public Verdict Word => Verdicts.Worst([.. _lines.Select(one => one.Word)]);

    public void OfPart(string kind, Verdict word, ElectricPart part, PartPin? pin = null, LineNumbers numbers = default, IEnumerable<ElectricInput>? inputs = null)
        => Add(kind, word, part.Id, Component, pin?.Pin.Id, numbers, inputs);

    public void OfWire(string kind, Verdict word, Guid connection, LineNumbers numbers = default, IEnumerable<ElectricInput>? inputs = null, string? pin = null)
        => Add(kind, word, connection, Connection, pin, numbers, inputs);

    public void OfCable(string kind, Verdict word, Guid cable, IEnumerable<ElectricInput> inputs) => Add(kind, word, cable, "cable", null, default, inputs);

    private void Add(string kind, Verdict word, Guid subject, string subjectKind, string? pin, LineNumbers numbers, IEnumerable<ElectricInput>? inputs)
        => _lines.Add((new(kind, Verdicts.Token(word), subject, subjectKind, pin, numbers.Situation, numbers.Value, numbers.Low, numbers.High, numbers.Limit, numbers.LimitOf, numbers.Unit,
            [.. (inputs ?? []).Distinct()]), word));
}

// The numbers of one line: ElectricLine says what each one is.
internal readonly record struct LineNumbers(string? Unit, double? Value = null, double? Low = null, double? High = null, string? Situation = null)
{
    public double? Limit { get; init; }
    public ElectricInput? LimitOf { get; init; }
}

// A word on its way to a line: what limits it, and the limit of the one number that nobody knows.
internal sealed record Judged(Verdict Word, IReadOnlyList<ElectricInput> Inputs, double? Limit = null, ElectricInput? LimitOf = null)
{
    // The word is at most this one, for these reasons. A word that is not better keeps its own reasons.
    public Judged AtMost(Verdict most, IEnumerable<ElectricInput> reasons)
    {
        ElectricInput[] names = [.. reasons];
        var isBetter = most == Verdict.NotVerified ? Word is Verdict.Good or Verdict.Depends : Word == Verdict.Good;
        return names.Length == 0 || !isBetter ? this : new(most, [.. Inputs, .. names]);
    }
}
