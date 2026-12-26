using System.Diagnostics.CodeAnalysis;
using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App;

// Row B3.4 (TASK-0691, C27): the round or the chamfer in the hand, a state of the client (ADR-0007). Each tap is a command, so the arm reads its step
// from the document. Its edges are the ones of the part before the step, from a copy.
internal sealed class RoundArm : IDisposable
{
    private sealed record Answer(PartEdges? Edges, string? Wall);

    private readonly CopyTrial<(Guid Body, Guid Step), Answer> _trial = new();
    private long? _log;
    private DatumReference? _face;
    private PartEdges? _edges;
    private string? _fault;

    public Guid? Body { get; private set; }

    public Guid? Step { get; private set; }

    // The edges of the step, as its text has them.
    public IReadOnlyList<string> Chosen { get; private set; } = [];

    public bool StepBevel { get; private set; }

    public double StepValue { get; private set; }

    // The choice for the next tap.
    public bool Bevel { get; set; }

    public double Value { get; private set; } = 3;

    // The words about the last tap, or null.
    public string? Note { get; set; }

    public bool Settled => Step is null || _trial.Settled;

    public bool Extends => Step is not null && Bevel == StepBevel && Value == StepValue;

    // Null while the copy has no answer.
    public PartEdges? Edges => _edges;

    public IReadOnlyList<FaceSegment> Lines => _edges?.Lines(Chosen) ?? [];

    // The outline of the side that the person had in the hand at the start.
    public IReadOnlyList<string> Outline => _face is { } face ? _edges?.Outline(face) ?? [] : [];

    public static bool IsCut(FeatureInfo? step) => step?.Edges is not null;

    // Without a step from the list, the last step of the part is in the hand when it is a round or a chamfer.
    public void Open(DocumentSession session, Guid body, Guid? step, DatumReference? face)
    {
        End();
        var chain = LidPlan.Chain(LidPlan.Rows(session), body);
        (Body, _face, Step) = (body, face, (step is { } id ? chain.FirstOrDefault(row => row.FeatureId == id && IsCut(row)) : chain.FirstOrDefault() is { } last && IsCut(last) ? last : null)?.FeatureId);
        if (Step is not null && Read(chain))
            (Bevel, Value) = (StepBevel, StepValue);
    }

    // The part and the step after a command of the card.
    public void Take(Guid body, Guid? step) => (Body, Step) = (body, step);

    public bool Give(double value)
    {
        if (!(value > 0))
            return false;
        Value = value;
        return true;
    }

    public void End()
    {
        _trial.End();
        (Body, Step, Chosen, _log, _face, _edges, _fault, Note, Bevel, Value) = (null, null, [], null, null, null, null, null, false, 3);
    }

    public void Dispose() => _trial.Dispose();

    // One time for each frame.
    public void Follow(ISessionHost host, long? log)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (Body is not { } body)
            return;
        if (log != _log)
        {
            _log = log;
            var chain = LidPlan.Chain(LidPlan.Rows(host.Session), body);
            if (chain.Count == 0)
            {
                End();
                return;
            }

            // An undo takes the step away, and the tool stays.
            if (!Read(chain))
            {
                (Step, Chosen, _fault) = (null, [], null);
                _trial.End();
                _edges = host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = body }).GetAwaiter().GetResult().Result is { } info ? new PartEdges(info) : null;
            }
        }

        if (Step is not { } step)
            return;
        _trial.Follow(host, log, (body, step), (copy, stop) => Before(copy, body, step, stop));
        // The edges before the step stay while the next answer comes, so a quick second tap finds its edge. The engine checks each one again.
        if (_trial.Settled)
            _edges = _trial.Answer?.Edges;
    }

    private bool Read(List<FeatureInfo> chain)
    {
        if (chain.FirstOrDefault(row => row.FeatureId == Step) is not { Edges: { } edges } step)
            return false;
        StepBevel = step.Values!.TryGetValue("size", out var size);
        (StepValue, Chosen, _fault) = (StepBevel ? size : step.Values["radius"], PartEdges.List(edges), step.Fault?.Code);
        return true;
    }

    [SuppressMessage("Reliability", "CA2007", Justification = "The work runs on a thread of the pool.")]
    private static async Task<Answer> Before(DocumentSession copy, Guid body, Guid step, CancellationToken stop)
    {
        var wall = (await HollowWall.Of(copy, body, stop))?.Line(copy.LengthUnit);
        var result = await copy.Apply(new RemoveFeatureCommand { FeatureId = step }, stop);
        var info = result.Status == CommandStatus.Applied ? (await copy.Query<FacesInfo>(new GetFacesQuery { BodyId = body }, stop)).Result : null;
        return new Answer(info is null ? null : new PartEdges(info), wall);
    }

    public FunctionTool.Sheet Sheet(string unit)
    {
        string Size(double value) => WindowTexts.Say("lid.size", LidPlan.Shown(value), unit);
        List<FunctionTool.Row> rows =
        [
            new(null, [
                new(WindowTexts.Say("round.round"), new RoundKindAction(false), !Bevel), new(WindowTexts.Say("round.bevel"), new RoundKindAction(true), Bevel),
                new($"{WindowTexts.Say(Bevel ? "round.size" : "round.radius")}\n{Size(Value)}", new RoundButtonAction(RoundButton.Number))]),
        ];
        List<FunctionTool.Choice> groups = [];
        foreach (var (edges, text, button) in new[] { (Outline, "round.outline", RoundButton.Outline), (_edges?.Corners() ?? [], "round.corners", RoundButton.Corners) })
        {
            if (edges.Count > 0 && edges.Any(edge => !PartEdges.Has(Chosen, edge)))
                groups.Add(new(WindowTexts.Say(text), new RoundButtonAction(button)));
        }

        if (groups.Count > 0)
            rows.Add(new(null, groups));

        List<string> lines = [Step is null ? WindowTexts.Say("round.touch")
            : _fault is { } code ? WindowTexts.Say("hollow.fault", HollowTrial.Reason(code))
            : WindowTexts.Say((StepBevel, Chosen.Count) switch { (false, 1) => "round.one", (false, _) => "round.many", (true, 1) => "round.one-bevel", _ => "round.many-bevel" }, Size(StepValue), Chosen.Count)];
        if (Note is { } note)
            lines.Add(note);
        if (Step is not null && _edges is null)
            lines.Add(WindowTexts.Say(_trial.Settled ? "round.no-edges" : "repeat.calculating"));
        if (Step is not null && _trial is { Settled: true, Answer.Wall: { } wall })
            lines.Add(wall);

        List<FunctionTool.Choice> last = [];
        if (Step is not null)
        {
            last.Add(new(WindowTexts.Say("round.remove"), new RoundButtonAction(RoundButton.Remove)));
            if (Bevel == StepBevel && Value != StepValue)
                last.Add(new($"{WindowTexts.Say("round.all")}\n{Size(Value)}", new RoundButtonAction(RoundButton.All)));
        }

        last.Add(new(WindowTexts.Say("round.done"), new RoundButtonAction(RoundButton.Done), true));
        return new(WindowTexts.Say("tool.round"), lines, last) { Cross = new RoundButtonAction(RoundButton.Done), Rows = rows };
    }
}
