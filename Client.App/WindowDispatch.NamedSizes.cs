using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Core.Sizes;
using Design.Values;

namespace Client.App;

// B17.15 (TASK-1746): the named sizes for the page « Cotes », and a change on a copy of the project before the person accepts it.
internal sealed partial class WindowDispatch
{
    private readonly CopyTrial<NamedSizes.Work, SizesFound> _sizesTrial = new();
    private (object Session, long Version, bool Open)? _sizesKey;
    private Task<NamedSizes.Facts>? _sizes;
    private NamedSizes.Work? _sizesWork;

    private sealed record SizesFound(NamedSizes.Plan Plan, IReadOnlyList<CommandStep> Steps);

    // The links are read with the page closed too, for the sign of a value in the scene.
    public void ShowNamedSizes(long version)
    {
        var (tool, session) = (_ui.Pieces.NamedSizes, _host.Session);
        if (_sizesKey != (session, version, tool.Open) && _sizes is not { IsCompleted: false })
        {
            var (bodies, open) = (_scene.LiveBodies.ToList(), tool.Open);
            (_sizesKey, _sizes) = ((session, version, tool.Open), Task.Run(() => ReadSizes(session, bodies, open)));
        }

        if (_sizes is { IsCompletedSuccessfully: true } read)
            tool.Show(read.Result);

        if (tool.Asked is not { } work)
        {
            if (_sizesWork is not null)
                _sizesTrial.End();
            _sizesWork = null;
            return;
        }

        _sizesWork = work;
        var live = _scene.LiveBodies.ToList();
        _sizesTrial.Follow(_host, version, work, (copy, stop) => TrySizes(copy, work, live, stop));
        var waits = _sizesTrial.Waits(work, "sizes.no-copy");
        tool.ShowPlan(waits, waits is null ? _sizesTrial.Answer?.Plan : null);
    }

    private void SendNamedSize(NamedSizes.Work work)
    {
        EndArms();
        IReadOnlyList<CommandStep> steps = [];
        if (work.Verb is NamedSizes.Verb.Recompute or NamedSizes.Verb.Set or NamedSizes.Verb.Link)
        {
            // Only what the person saw goes to the project.
            if (!_sizesTrial.Settled || !_sizesTrial.Fresh(work) || _sizesTrial.Answer is not { Plan.Refusal: null } found)
                return;
            steps = found.Steps;
        }

        List<Command> commands = [.. First(work), .. steps.Select(Made)];
        var refusal = commands.Count == 0 ? null : SendSizes(commands);
        _line.Text = refusal;
        _ui.Pieces.NamedSizes.Sent(refusal);
    }

    private string? SendSizes(IReadOnlyList<Command> commands)
    {
        var group = Guid.NewGuid();
        List<Command> sent = [.. commands.Select(command => command with { GroupId = group })];
        _steps.ExpectGroup([.. sent.Select(command => command.CommandId)], group, StepTexts.StepName(sent[0].Name));
        return Refused(_host.Session, sent, default).GetAwaiter().GetResult();
    }

    // The command of the work itself. The commands of the parts come after it.
    private static Command[] First(NamedSizes.Work work) => work.Verb switch
    {
        NamedSizes.Verb.Set => [new SetNamedSizeCommand { CommandId = Guid.NewGuid(), NamedSizeId = work.Size!.Value, SizeName = work.Name!, Formula = work.Formula! }],
        NamedSizes.Verb.Link => [new SetSizeFormulaCommand { CommandId = Guid.NewGuid(), TargetId = work.Target!.Value, Field = work.Field!, Formula = work.Formula! }],
        NamedSizes.Verb.Detach => [new SetSizeFormulaCommand { CommandId = Guid.NewGuid(), TargetId = work.Target!.Value, Field = work.Field!, Formula = "" }],
        NamedSizes.Verb.Add => [new AddNamedSizeCommand { CommandId = Guid.NewGuid(), SizeName = work.Name!, Kind = work.Length ? "length" : "number", Formula = work.Formula! }],
        NamedSizes.Verb.Remove => [new RemoveNamedSizeCommand { CommandId = Guid.NewGuid(), NamedSizeId = work.Size!.Value }],
        _ => [],
    };

    private static Command Made(CommandStep step) => HandlerCatalog.CommandHandlers()
        .First(handler => handler.CommandName == step.Name && handler.SchemaVersion == step.SchemaVersion)
        .Create(new CommandInput(step.Parameters, Guid.NewGuid(), null));

    // The same commands as the project will get, on the copy: the shapes are made, so a part that does not build says so here.
    private static async Task<SizesFound> TrySizes(DocumentSession copy, NamedSizes.Work work, IReadOnlyList<LiveBody> bodies, CancellationToken stop)
    {
        var values = Values(copy, bodies);
        var (rows, before) = (LidPlan.Rows(copy), Parts(copy));
        if (First(work) is { Length: > 0 } first && await Refused(copy, first, stop).ConfigureAwait(false) is { } refused)
            return No(refused);
        var proposed = await copy.Query<NamedSizeChangeInfo>(new ProposeNamedSizeChangeQuery(), stop).ConfigureAwait(false);
        if (proposed.Result is not { } info)
            return No(HollowTrial.Reason(proposed.Error?.Code ?? ""));
        if (info.Steps.Count > 0 && await Refused(copy, [.. info.Steps.Select(Made)], stop).ConfigureAwait(false) is { } later)
            return No(later);

        var (now, after) = (LidPlan.Rows(copy), Parts(copy));
        string Label(Guid id) => bodies.FirstOrDefault(body => body.Id == id)?.Label ?? after.GetValueOrDefault(id)?.Name ?? "?";
        var moved = before.Keys.Union(after.Keys).Where(id => !Equals(before.GetValueOrDefault(id), after.GetValueOrDefault(id))).Select(id => (id, Label(id))).ToList();
        var faults = now.Values.Where(step => step.Fault is not null && rows.GetValueOrDefault(step.FeatureId)?.Fault is null)
            .Select(step => LidPlan.End(now, step.FeatureId)).Distinct()
            .Select(end => ((Guid?)end, Label(end))).ToList();
        var changes = info.Changes.Select(change => new NamedSizes.Change(
            values.FirstOrDefault(value => value.Target == change.TargetId && value.Field == change.Field), change.Field, change.Old, change.New)).ToList();
        return new(new(null, changes, moved, faults), info.Steps);

        static SizesFound No(string refusal) => new(new(refusal, [], [], []), []);
    }

    private static Dictionary<Guid, BodyRecord> Parts(DocumentSession session) => session.Read((document, _) => document.Records<BodyRecord>().ToDictionary(body => body.Handle.Id)).GetAwaiter().GetResult();

    // One group, on the copy or on the project: null when it applied, or its reason in words.
    private static async Task<string?> Refused(DocumentSession session, IReadOnlyList<Command> commands, CancellationToken stop)
    {
        var group = Guid.NewGuid();
        var outcome = await session.ApplyGroup([.. commands.Select(command => command with { GroupId = group })], null, stop).ConfigureAwait(false);
        return outcome.Results.FirstOrDefault(result => result.Status != CommandStatus.Applied) is { } failed ? HollowTrial.Reason(failed.Error?.Code ?? "")
            : outcome.FailedIndex is not null || outcome.Stale ? WindowTexts.Say("sizes.no-copy") : null;
    }

    private static async Task<NamedSizes.Facts> ReadSizes(DocumentSession session, IReadOnlyList<LiveBody> bodies, bool open)
    {
        var info = (await session.Query<NamedSizesInfo>(new GetNamedSizesQuery()).ConfigureAwait(false)).Result ?? new([], []);
        return new(info, open ? Values(session, bodies) : []);
    }

    // Each number that can follow a formula, with the part that shows it now.
    private static List<NamedSizes.Value> Values(DocumentSession session, IReadOnlyList<LiveBody> bodies)
    {
        var rows = LidPlan.Rows(session);
        return session.Read((document, _) => rows.Values.SelectMany(row => Of(document, row.FeatureId, row.FeatureId, row.Kind))
            .Concat(document.Records<SketchRecord>().SelectMany(sketch => sketch.Constraints.SelectMany(one => Of(document, one.Id,
                rows.Values.FirstOrDefault(row => row.Inputs.Contains(sketch.Id))?.FeatureId, "")))).ToList()).GetAwaiter().GetResult();

        IEnumerable<NamedSizes.Value> Of(IDocumentView document, Guid target, Guid? step, string kind)
        {
            var part = step is { } id ? bodies.FirstOrDefault(body => body.Id == LidPlan.End(rows, id)) : null;
            return (SizeFields.Of(document, target) ?? new Dictionary<string, (SizeKind, double)>())
                .Select(field => new NamedSizes.Value(target, field.Key, field.Value.Kind, field.Value.Value, part?.Id,
                    part?.Label ?? WindowTexts.Say("sizes.sketch"), kind.Length == 0 ? WindowTexts.Say("sizes.sketch") : HistorySteps.KindText(kind)));
        }
    }
}
