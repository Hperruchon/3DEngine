using System.Diagnostics.CodeAnalysis;
using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Fits;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Core.ShapeSteps;

namespace Client.App;

using Place = (double X, double Y, double Z);

// Row B5.12 (TASK-0693, ADR-0315): the choice of the card « Languette », a state of the client (ADR-0007). A copy of the document tries each choice, so
// the card shows the tongue, or the reason and the place of the engine, before « Créer ».
internal sealed class TongueArm : IDisposable
{
    internal readonly record struct Choice(Guid Body, Guid? Step, string Edges, double Thickness, double Height, Guid? Other, string Function);

    private sealed record Answer(string? Code, string? Fault, Place? Mark, IReadOnlyList<FaceSegment> Lines, IReadOnlyList<string> Outline, bool Unjudged = false);

    // The gap that the card proposes first.
    private const string First = FitRecord.DropIn;

    private readonly CopyTrial<Choice, Answer> _trial = new();
    private long? _log;
    private (double Thickness, double Height) _start;

    public Guid? Body { get; private set; }

    // The tongue of the list of steps. Only its two sizes change.
    public Guid? Step { get; private set; }

    public IReadOnlyList<string> Chosen { get; private set; } = [];

    // The part that gets the groove, or null for a tongue alone.
    public Guid? Other { get; private set; }

    public string Function { get; set; } = First;

    public double Thickness { get; private set; } = 1;

    public double Height { get; private set; } = 2;

    // The words about the last tap, or null.
    public string? Note { get; set; }

    // The edges of the part, for the taps.
    public PartEdges? Edges { get; private set; }

    public bool Settled => !Tries || _trial.Settled;

    public IReadOnlyList<FaceSegment> Lines => Tries ? _trial.Answer?.Lines ?? [] : [];

    public Place? Mark => Tries ? _trial.Answer?.Mark : null;

    // All the edges of the rim that the tongue stands on.
    public IReadOnlyList<string> Outline => Tries && Step is null ? _trial.Answer?.Outline ?? [] : [];

    private bool Tries => Body is not null && (Step is not null || Chosen.Count > 0);

    private Choice Now => new(Body!.Value, Step, string.Join('|', Chosen), Thickness, Height, Other, Function);

    public static bool IsTongue(FeatureInfo? step) => step?.Kind == LidPlan.TongueKind;

    public void Open(DocumentSession session, Guid body, Guid? step)
    {
        End();
        Body = body;
        if (step is { } id && LidPlan.Rows(session).GetValueOrDefault(id) is { Values: { } values } row && IsTongue(row))
            (Step, _start, Thickness, Height) = (id, (values["thickness"], values["height"]), values["thickness"], values["height"]);
    }

    public void Turn(string edge) => Choose(PartEdges.Has(Chosen, edge) ? [.. Chosen.Where(other => PartEdges.Key(other) != PartEdges.Key(edge))] : [.. Chosen, edge]);

    public void Choose(IReadOnlyList<string> edges) => (Chosen, Note) = (edges, null);

    public void Turn(Guid other) => (Other, Note) = (Other == other ? null : other, null);

    public bool Give(bool height, double value)
    {
        if (!(value > 0))
            return false;
        (Thickness, Height) = height ? (Thickness, value) : (value, Height);
        Note = null;
        return true;
    }

    public void Stop() => _trial.Stop();

    public void End()
    {
        _trial.End();
        (Body, Step, Chosen, Other, Function, Thickness, Height, Note, Edges, _log) = (null, null, [], null, First, 1, 2, null, null, null);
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
            var rows = LidPlan.Rows(host.Session);
            if (LidPlan.Chain(rows, body).Count == 0 || (Step is { } step && !rows.ContainsKey(step)))
            {
                End();
                return;
            }

            Edges = Step is null && host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = body }).GetAwaiter().GetResult().Result is { } info ? new PartEdges(info) : null;
        }

        if (!Tries)
        {
            _trial.End();
            return;
        }

        var now = Now;
        _trial.Follow(host, log, now, (copy, stop) => Run(copy, now, stop));
    }

    // One group: one undo takes the tongue and its groove back.
    public static (IReadOnlyList<Command> Commands, Guid Tongue) Commands(Choice choice)
    {
        var (group, id) = (Guid.NewGuid(), Guid.NewGuid());
        if (choice.Step is { } step)
            return ([new SetTongueCommand { GroupId = group, TongueId = step, Thickness = choice.Thickness, Height = choice.Height }], step);
        List<Command> commands = [new AddTongueCommand { CommandId = id, GroupId = group, BodyId = choice.Body, Edges = choice.Edges, Thickness = choice.Thickness, Height = choice.Height }];
        if (choice.Other is { } other)
            commands.Add(new CutTongueGrooveCommand { GroupId = group, TongueId = id, BodyId = other, GapFunction = choice.Function });
        return (commands, id);
    }

    // The choice that « Créer » sends, or null while it is not complete.
    public Choice? Made => Tries && !Same ? Now : null;

    private bool Same => Step is not null && (Thickness, Height) == _start;

    [SuppressMessage("Reliability", "CA2007", Justification = "The work runs on a thread of the pool.")]
    private static async Task<Answer> Run(DocumentSession copy, Choice choice, CancellationToken stop)
    {
        async Task<FacesInfo?> Faces(Guid body) => (await copy.Query<FacesInfo>(new GetFacesQuery { BodyId = body }, stop)).Result;
        var (before, sharp) = (LidPlan.Rows(copy), await Faces(choice.Body));
        var (commands, tongue) = Commands(choice);
        var results = (await copy.ApplyGroup(commands, null, stop)).Results;
        if (results.FirstOrDefault(result => result.Status != CommandStatus.Applied) is { } refused)
            return new(refused.Error?.Code ?? "", null, TonguePlace.Of(refused.Error?.Message ?? ""), [], []);
        var rows = LidPlan.Rows(copy);
        if (rows.Values.FirstOrDefault(step => step.Fault is not null && before.GetValueOrDefault(step.FeatureId)?.Fault is null)?.Fault is { } fault)
            return new(null, fault.Code, TonguePlace.Of(fault.Message), [], []);
        var lines = new List<FaceSegment>();
        // The sides of the groove have the names of the tongue, so the two show.
        foreach (var part in commands.Select(command => LidPlan.End(rows, command is SetTongueCommand ? tongue : command.CommandId)))
        {
            foreach (var edge in (await Faces(part))?.Edges ?? [])
            {
                if (edge.First.FeatureId == tongue || edge.Second.FeatureId == tongue)
                    lines.AddRange(edge.Segments);
            }
        }

        return new(null, null, null, lines, sharp is null || choice.Step is not null ? [] : new PartEdges(sharp).Rim(PartEdges.List(choice.Edges)[0], lines), results.Any(result => result.Diagnostics.Any(diagnostic => diagnostic.Code == DiagnosticCodes.TongueNotJudged)));
    }

    public FunctionTool.Sheet Sheet(string unit)
    {
        string Size(string name, double value) => $"{WindowTexts.Say(name)}\n{WindowTexts.Say("lid.size", LidPlan.Shown(value), unit)}";
        FunctionTool.Choice Gap(string function, string label) => new(label, new TongueFunctionAction(function), function == Function);
        List<FunctionTool.Row> rows =
        [
            new(null, [new(Size("tongue.thickness", Thickness), new TongueButtonAction(TongueButton.Thickness)), new(Size("tongue.height", Height), new TongueButtonAction(TongueButton.Height))]),
        ];
        if (Outline.Any(edge => !PartEdges.Has(Chosen, edge)))
            rows.Add(new(null, [new(WindowTexts.Say("round.outline"), new TongueButtonAction(TongueButton.Outline))]));
        if (Other is not null)
            rows.Add(new(WindowTexts.Say("tongue.gap"), [Gap(FitRecord.DropIn, WindowTexts.Say("fit.drop-in")), Gap(FitRecord.SlideWide, WindowTexts.Say("fit.slide-wide")), Gap(FitRecord.SlideFine, WindowTexts.Say("fit.slide-fine"))]));

        var answer = Tries ? _trial.Answer : null;
        var waits = Tries ? _trial.Waits(Now, "hollow.no-trial") : null;
        List<string> lines = [];
        if (!Tries)
            lines.Add(WindowTexts.Say("tongue.touch"));
        else if (waits is not null)
            lines.Add(waits);
        else if (answer is { Code: null, Fault: null })
            lines.Add(answer.Unjudged ? HollowTrial.Reason(DiagnosticCodes.TongueNotJudged) : WindowTexts.Say(Step is not null ? "tongue.good" : Other is null ? "tongue.other" : "tongue.pair"));
        else
            lines.Add(answer!.Code is { } code ? HollowTrial.Reason(code) : WindowTexts.Say("hollow.fault", HollowTrial.Reason(answer.Fault!)));
        if (waits is null && Mark is not null)
            lines.Add(WindowTexts.Say("tongue.mark"));
        if (Note is { } note)
            lines.Add(note);

        List<FunctionTool.Choice> last = [];
        if (Tries && _trial.Stops)
            last.Add(new(WindowTexts.Say("repeat.stop"), new TongueButtonAction(TongueButton.Stop)));
        else if (Made is not null)
            last.Add(new(WindowTexts.Say(Step is null ? "repeat.create" : "repeat.change"), new TongueButtonAction(TongueButton.Make), answer is { Code: null, Fault: null }));
        else
            last.Add(new(WindowTexts.Say("round.done"), new TongueButtonAction(TongueButton.Close)));
        return new(WindowTexts.Say("tool.tongue"), lines, last) { Cross = new TongueButtonAction(TongueButton.Close), Rows = rows };
    }
}
