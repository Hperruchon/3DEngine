using System.Text.RegularExpressions;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Persistence;
using Design.Core.Queries;

namespace Client.App;

// ADR-0104 item 2 (phase R16q, TASK-0325): what a tap on a node of the history arc does. A node of a sketch opens the edit
// of that sketch; a node of a live body that is not consumed selects that body; another node does nothing.
internal enum HistoryTap
{
    None,
    EditSketch,
    SelectBody,
}

// ADR-0104 item 1: one step of the selected body. Id is the identifier of its feature, Kind the kind of the feature (the
// name of its command), Text the text beside its node, State the state of the feature (correct, failed, consumed or
// unresolved) and Code the code of a fault, or null. ADR-0123 item 1 (finding V168, TASK-0350): MadeFrom is true for the step
// of the sketch that made the body, which the row "Made from" and "Edit sketch" open.
internal sealed record HistoryStep(Guid Id, string Kind, string Text, string State, string? Code, HistoryTap Tap, bool MadeFrom = false)
{
    // Row B2.18 (TASK-0681): what a press on a step of the list « Histoire » opens, and its name.
    public Guid Target { get; init; } = Id;

    public string? Part { get; init; }

    // Row B6.4: a press on the step of a row of ribs opens its card too.
    public bool Row { get; init; }

    // Row B4.4: and the step of a hollow its own.
    public bool Hollow { get; init; }

    // Row B3.4: and the step of a round or a chamfer its own.
    public bool Cut { get; init; }

    // Row B5.12: and the step of a tongue its own.
    public bool Tongue { get; init; }

    public bool Failed => State is GetFeaturesQueryHandler.Failed or GetFeaturesQueryHandler.Unresolved;
}

// Row B2.18: a step in effect of the project: its command, the name of the command, and the things that the command names.
internal sealed record ProjectStep(Guid Command, string Name, IReadOnlyList<Guid> Names);

// ADR-0104 item 1 (phase R16q, TASK-0325): the steps that made the selected body, from the result of GetFeatures (ADR-0054),
// with no GPU and no Dear ImGui. The steps are the feature of the body and each feature that it reads through its inputs,
// again and again, in the order of the log, the newest first, and at most six. An origin plane is not a feature, so it
// gives no step; it gives only the plane in the text of a sketch.
internal static partial class HistorySteps
{
    // The most steps that the arc shows.
    public const int Most = 6;

    public static IReadOnlyList<HistoryStep> Of(FeaturesInfo? features, IReadOnlyList<LiveBody> bodies, IEnumerable<SketchInfo> sketches, Guid? selection)
    {
        ArgumentNullException.ThrowIfNull(bodies);
        ArgumentNullException.ThrowIfNull(sketches);
        if (features is null || selection is not { } selected)
            return [];

        var order = new Dictionary<Guid, int>();
        for (var i = 0; i < features.Features.Count; i++)
            order[features.Features[i].FeatureId] = i;
        if (!order.ContainsKey(selected))
            return [];

        // The chain: the feature of the body, and each feature that a feature of the chain reads.
        var chain = new HashSet<Guid> { selected };
        var open = new Stack<Guid>([selected]);
        while (open.TryPop(out var id))
        {
            foreach (var input in features.Features[order[id]].Inputs)
            {
                if (order.ContainsKey(input) && chain.Add(input))
                    open.Push(input);
            }
        }

        var names = sketches.ToDictionary(sketch => sketch.SketchId, sketch => sketch.Name);
        var madeFrom = MadeFrom(features, order, selected);
        var newest = chain.OrderByDescending(id => order[id]).Take(Most).ToList();
        // ADR-0123 item 1: the step of the sketch that made the body is marked; when it is not one of the six newest, it comes
        // after them, and the arc does not draw it. Until TASK-0350 the row "Made from" took the first step of the six that
        // opens a sketch, so a plate cut three times lost it, and a cut by an extrude of a newer sketch gave the sketch of the tool.
        if (madeFrom is { } sketch && !newest.Contains(sketch))
            newest.Add(sketch);
        return [.. newest.Select(id => Step(features.Features[order[id]], bodies, names) with { MadeFrom = id == madeFrom })];
    }

    // ADR-0123 item 1: the sketch that made a body, along the first input of each step from the body: an extrude reads its
    // sketch, a cut the body that it cuts, a move or a turn the body that it moves. Null for a body that no sketch made.
    private static Guid? MadeFrom(FeaturesInfo features, IReadOnlyDictionary<Guid, int> order, Guid selected)
    {
        var at = selected;
        for (var guard = 0; guard < features.Features.Count; guard++)
        {
            var feature = features.Features[order[at]];
            if (feature.Kind == "CreateSketch")
                return at;
            if (feature.Inputs.Count == 0 || !order.ContainsKey(feature.Inputs[0]))
                return null;
            at = feature.Inputs[0];
        }

        return null;
    }

    private static HistoryStep Step(FeatureInfo feature, IReadOnlyList<LiveBody> bodies, IReadOnlyDictionary<Guid, string?> names)
    {
        var code = feature.Fault?.Code;
        if (feature.Kind == "CreateSketch")
        {
            // The name of the sketch, or "Sketch", and its plane: an origin plane, or "a face" for a datum of the Document.
            var plane = feature.Inputs.Count > 0 && Datums.Find(feature.Inputs[0]) is { } datum ? datum.Name : WindowTexts.Say("step.face");
            var name = names.GetValueOrDefault(feature.FeatureId) ?? WindowTexts.Say("step.kind-sketch");
            return new HistoryStep(feature.FeatureId, feature.Kind, WindowTexts.Say("step.on", name, plane), feature.State, code, HistoryTap.EditSketch);
        }

        // A body step: the name of the live body, or the word of its kind. Only a live body that is not consumed takes a tap.
        var live = feature.ConsumedBy is null ? bodies.FirstOrDefault(body => body.Id == feature.FeatureId) : null;
        var tap = live is not null ? HistoryTap.SelectBody : HistoryTap.None;
        return new HistoryStep(feature.FeatureId, feature.Kind, live?.Name ?? KindText(feature.Kind), feature.State, code, tap);
    }

    // Row B2.18 (TASK-0681): each step in effect of the project, the oldest first, from the log and the commands that StepTexts counts.
    public static Task<IReadOnlyList<ProjectStep>> Project(DocumentSession session, IReadOnlyList<Guid> done)
    {
        ArgumentNullException.ThrowIfNull(session);
        return session.Read<IReadOnlyList<ProjectStep>>((document, _) =>
        {
            var log = new Dictionary<Guid, Design.Contracts.Command>();
            foreach (var entry in document.Log)
                log[entry.Command.CommandId] = entry.Command;
            return [.. done.Where(log.ContainsKey).Select(id => new ProjectStep(id, log[id].Name, NamesOf(session, log[id])))];
        });
    }

    // The part of a joint that the joint holds comes first, then the parts that an order of a motion moves, then the others in their order.
    internal static IReadOnlyList<Guid> NamesOf(DocumentSession session, Design.Contracts.Command command)
    {
        if (!session.CommandRegistry.TryFind(command.Name, command.SchemaVersion, out var handler) || handler is not ICommandEncoder encoder)
            return [];
        return [.. encoder.Encode(command).OrderBy(pair => pair.Key switch { "childBodyId" => 0, "orders" => 1, _ => 2 }).SelectMany(pair => pair.Value switch
        {
            Guid id => [id],
            string text => IdPattern().Matches(text).Select(match => Guid.Parse(match.Value)),
            _ => Enumerable.Empty<Guid>(),
        }).Distinct()];
    }

    [GeneratedRegex("[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}")]
    private static partial Regex IdPattern();

    // Row B2.18: one line for each step, the last one first. A press on a line opens the sketch of the step, or it selects the live part that
    // the step made or changed. A step with no such thing takes no press.
    public static IReadOnlyList<HistoryStep> OfProject(IReadOnlyList<ProjectStep> done, FeaturesInfo? features, IReadOnlyList<LiveBody> bodies, IEnumerable<SketchInfo> sketches)
    {
        ArgumentNullException.ThrowIfNull(done);
        ArgumentNullException.ThrowIfNull(bodies);
        ArgumentNullException.ThrowIfNull(sketches);
        var made = new Dictionary<Guid, FeatureInfo>();
        foreach (var feature in features?.Features ?? [])
            made[feature.FeatureId] = feature;
        var live = bodies.ToDictionary(body => body.Id);
        var drawn = sketches.ToDictionary(sketch => sketch.SketchId, sketch => sketch.Name ?? WindowTexts.Say("step.kind-sketch"));
        var steps = new Dictionary<Guid, ProjectStep>();
        foreach (var step in done)
            steps[step.Command] = step;

        (HistoryTap Tap, Guid Id, string? Part) Find(Guid id, HashSet<Guid> seen)
        {
            if (!seen.Add(id))
                return default;
            if (drawn.TryGetValue(id, out var sketch))
                return (HistoryTap.EditSketch, id, sketch);
            var at = id;
            for (var guard = 0; guard <= made.Count && made.TryGetValue(at, out var feature) && feature.ConsumedBy is { } next; guard++)
                at = next;
            if (live.TryGetValue(at, out var body))
                return (HistoryTap.SelectBody, at, body.Label);
            // The sketch of an extrude whose part is gone is not that part.
            if (!steps.TryGetValue(id, out var step) || step.Name == "Extrude")
                return default;
            foreach (var name in step.Names)
            {
                if (Find(name, seen) is { Tap: not HistoryTap.None } found)
                    return found;
            }

            return default;
        }

        return [.. done.Reverse().Select(step =>
        {
            var (tap, target, part) = Find(step.Command, []);
            var feature = made.GetValueOrDefault(step.Command);
            return new HistoryStep(step.Command, step.Name, StepTexts.StepName(step.Name), feature?.State ?? GetFeaturesQueryHandler.Correct, feature?.Fault?.Code, tap) { Target = target, Part = part, Row = RepeatPlace.IsRow(feature), Hollow = HollowPlace.IsHollow(feature), Cut = RoundArm.IsCut(feature), Tongue = TongueArm.IsTongue(feature) };
        })];
    }

    // The word of the kind of a feature, as the person knows it from the controls of the desktop.
    internal static string KindText(string kind) => kind switch
    {
        "CreateBox" => WindowTexts.Say("step.kind-box"),
        "CreateCylinder" => WindowTexts.Say("step.kind-cylinder"),
        "CreateCone" => WindowTexts.Say("step.kind-cone"),
        "CreateSphere" => WindowTexts.Say("step.kind-sphere"),
        "CreateTorus" => WindowTexts.Say("step.kind-torus"),
        "Extrude" => WindowTexts.Say("step.kind-extrude"),
        "ImportStl" => WindowTexts.Say("step.kind-mesh"),
        "Translate" => WindowTexts.Say("step.kind-move"),
        "Subtract" => WindowTexts.Say("step.kind-cut"),
        "CreateDatum" => WindowTexts.Say("step.kind-datum"),
        "CreateSketch" => WindowTexts.Say("step.kind-sketch"),
        "PlaceImage" => WindowTexts.Say("step.kind-image"),
        "Solid" => WindowTexts.Say("step.kind-solid"),
        "Instance" => WindowTexts.Say("step.kind-copy"),
        // Row B2.18: another kind has the text of its step.
        _ => StepTexts.StepName(kind),
    };
}

// ADR-0104 item 1: the host reads GetFeatures again only when the version of the Document or the selection changes. The
// host reads the version before it applies the events of the frame to its live bodies and sketches, so a commit between
// the two reads gives a new version in the next frame, and the steps come again.
//
// Finding V161 of the codebase review of 2026-11-09 (b) (TASK-0331): a query waits for the serial lock of the session, so
// the read runs off the thread of the frame, and the frame takes its steps when the read is complete. Until then the frame
// keeps the steps of the last read of the same selection, or none for a new selection. With no selection there is no read.
// Until TASK-0331 the frame ran the query and waited for it, also with no selection, so a long command stopped the window.
internal sealed class HistoryCache
{
    // ADR-0120 item 2 (phase R18f, TASK-0347): the live bodies that a sketch makes: each Extrude that reads the sketch, and,
    // when a later feature consumed that body, the feature that consumed it, again and again, to a live body. Each body is a
    // step that selects it, with its name or its kind.
    public static IReadOnlyList<HistoryStep> Makes(FeaturesInfo? features, IReadOnlyList<LiveBody> bodies, Guid? sketch)
    {
        ArgumentNullException.ThrowIfNull(bodies);
        if (features is null || sketch is not { } id)
            return [];
        var byId = features.Features.ToDictionary(feature => feature.FeatureId);
        var made = new List<HistoryStep>();
        foreach (var feature in features.Features.Where(feature => feature.Kind == "Extrude" && feature.Inputs.Contains(id)))
        {
            var at = feature;
            for (var guard = 0; at.ConsumedBy is { } next && byId.TryGetValue(next, out var consumer) && guard < byId.Count; guard++)
                at = consumer;
            if (bodies.FirstOrDefault(body => body.Id == at.FeatureId) is { } live && made.All(step => step.Id != live.Id))
                made.Add(new HistoryStep(live.Id, at.Kind, live.Label, at.State, at.Fault?.Code, HistoryTap.SelectBody));
        }

        return made;
    }

    private (long Version, Guid? Selection)? _key;
    private Task<IReadOnlyList<HistoryStep>>? _reading;
    private IReadOnlyList<HistoryStep> _steps = [];

    // True while a read runs.
    public bool Waits => _reading is not null;

    // The number of reads that started, for a test.
    public int Computed { get; private set; }

    // The read gives a task that the cache does not wait for; the host starts the query on the thread pool.
    public IReadOnlyList<HistoryStep> Steps(long version, Guid? selection, Func<Task<IReadOnlyList<HistoryStep>>> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        if (selection is null)
        {
            (_key, _reading, _steps) = ((version, null), null, []);
            return _steps;
        }

        if (_key != (version, selection))
        {
            if (_key?.Selection != selection)
                _steps = [];
            _key = (version, selection);
            _reading = read();
            Computed++;
        }

        if (_reading is { IsCompleted: true } done)
        {
            // A failed read, for example of a session that closes, gives no steps.
            _steps = done.IsCompletedSuccessfully ? done.Result : [];
            _ = done.Exception;
            _reading = null;
        }

        return _steps;
    }
}
