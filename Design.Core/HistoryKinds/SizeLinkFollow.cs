using Design.Contracts;
using Design.Contracts.Sizes;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Features;

namespace Design.Core.HistoryKinds;

// ADR-0878 item 8 (SIZE-12): the link of a step, or of a constraint of a sketch, goes with it. The changes are a part of the step, so
// one Undo gives both back.
internal static class SizeLinkFollow
{
    public static IReadOnlyList<RecordEdit> With(Document document, RecordKinds kinds, Command command, IReadOnlyList<RecordEdit> edits)
    {
        var links = ((IDocumentView)document).Records<SizeLinkRecord>().OrderBy(link => link.Id).ToList();
        if (links.Count == 0)
            return edits;

        var gone = new HashSet<Guid>();
        foreach (var edit in edits)
            if (edit.Before is SketchRecord before)
                gone.UnionWith(before.Constraints.Select(one => one.Id).Except(((edit.After as SketchRecord)?.Constraints ?? []).Select(one => one.Id)));
        if (command is RemoveFeatureCommand remove)
            gone.Add(remove.FeatureId);

        // A step that uses a body keeps its chain. Only a command that takes a body away, and makes none, removes the chain. A step
        // that another body also has in its chain stays.
        var bodies = edits.Where(edit => edit.After is null).Select(edit => edit.Before).OfType<BodyRecord>().Select(body => body.Handle.Id).ToHashSet();
        if (bodies.Count > 0 && !edits.Any(edit => edit is { Before: null, After: BodyRecord }))
        {
            var list = FeatureList.Of(document);
            var stays = document.Bodies.Select(body => body.Handle.Id).Where(id => !bodies.Contains(id)).SelectMany(id => Dependants.Chain(list, id)).ToHashSet();
            gone.UnionWith(bodies.SelectMany(id => Dependants.Chain(list, id)).Where(id => !stays.Contains(id)));
        }

        return [.. edits, .. links.Where(link => gone.Contains(link.TargetId))
            .Select(link => new RecordEdit(kinds.Of(typeof(SizeLinkRecord)), link.Id, link, null))];
    }
}
