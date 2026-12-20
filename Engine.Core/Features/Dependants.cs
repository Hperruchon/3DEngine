using Engine.Contracts;
using Engine.Contracts.Requirements;
using Engine.Core.Commands;
using Engine.Core.Drawing;

namespace Engine.Core.Features;

// ADR-0246 item 3 (phase P25, TASK-0559): one dependant of a body. Kind is one of the kinds below. Name is the name of the object,
// the kind of a joint, the text of a requirement, or null. BodyId is the body that it depends on. SheetId is the sheet of a
// dimension, else null.
public sealed record DependantEntry(string Kind, Guid Id, string? Name, Guid BodyId, Guid? SheetId = null)
{
    // ADR-0247 item 2 (phase R45, TASK-0560): for a joint, the live body at its other end and the name of that body, so a person
    // sees which body the joint holds or is held by; null for each other kind, and when no live body is at the other end.
    public Guid? OtherBodyId { get; init; }

    public string? OtherName { get; init; }
}

// ADR-0246 items 3 and 4: what uses a body. The chain of a body is the body and, for each step that made it, the bodies that the
// step consumed: a Translate, a Rotate, a boolean and a Hole keep the faces of their operands, so a reference to one of them is a
// reference to the body. The dependants are the joints, the groups, the requirements, the datums, the sketches and the
// dimensions of the sheets that name an item of the chain. The walk reads the Document only, so it is the same on each platform.
public static class Dependants
{
    public const string Joint = "joint";
    public const string Group = "group";
    public const string Requirement = "requirement";
    public const string Datum = "datum";
    public const string Sketch = "sketch";
    public const string SheetDimension = "sheetDimension";

    // The order of the kinds in a list.
    public static readonly IReadOnlyList<string> Kinds = [Joint, Group, Requirement, Datum, Sketch, SheetDimension];

    // Item 3: the body and each body that a step of its chain consumed.
    public static IReadOnlySet<Guid> Chain(FeatureList list, Guid body)
    {
        ArgumentNullException.ThrowIfNull(list);
        var chain = new HashSet<Guid>();
        var open = new Stack<Guid>([body]);
        while (open.TryPop(out var handle))
        {
            if (!chain.Add(handle))
                continue;
            if (list.Creator(handle) is { } creator)
            {
                foreach (var operand in FeatureList.Operands(creator))
                    open.Push(operand);
            }
        }

        return chain;
    }

    // Item 4: the body that a RemoveBody in effect removed at the end of the chain of consumers of the feature, or null.
    public static Guid? Removed(Func<Guid, Command?> consumerOf, Guid feature)
    {
        ArgumentNullException.ThrowIfNull(consumerOf);
        var handle = feature;
        var seen = new HashSet<Guid>();
        while (seen.Add(handle) && consumerOf(handle) is { } consumer)
        {
            if (consumer is RemoveBodyCommand)
                return handle;
            handle = consumer.CommandId;
        }

        return null;
    }

    // Item 4: the reason that a reference to a feature of the removed body does not resolve. The removal and each later rebuild
    // give the same text, so a fault that stays gives no new warning.
    public static string RemovedReason(Guid body, Guid feature)
        => $"the body '{body}' that holds the feature '{feature}' is removed (ADR-0246 item 4).";

    // Item 3: the dependants of the body, in the order of Kinds, and in each kind in the order of the log of the commands that
    // made them. The records of the Document are in no fixed order.
    public static IReadOnlyList<DependantEntry> Of(IDocumentView document, Guid body)
    {
        ArgumentNullException.ThrowIfNull(document);
        var list = FeatureList.Of(document);
        var chain = Chain(list, body);
        var result = new List<DependantEntry>();
        var at = new Dictionary<Guid, int>();
        for (var i = 0; i < document.Log.Count; i++)
            at.TryAdd(document.Log[i].Command.CommandId, i);
        int Place(Guid id) => at.GetValueOrDefault(id, int.MaxValue);

        var joints = document.Joints.Where(joint => chain.Contains(joint.ParentBodyId) || chain.Contains(joint.ChildBodyId)).OrderBy(joint => Place(joint.Id)).ToList();
        var jointIds = joints.Select(joint => joint.Id).ToHashSet();
        // ADR-0247 item 2: the other end of a joint is the end outside the chain. A joint follows its bodies through a Translate, a
        // Rotate or a boolean (row K32), so that end is a live body, or no body.
        result.AddRange(joints.Select(joint =>
        {
            var end = chain.Contains(joint.ParentBodyId) ? joint.ChildBodyId : joint.ParentBodyId;
            var other = document.Bodies.FirstOrDefault(live => live.Handle.Id == end);
            return new DependantEntry(Joint, joint.Id, joint.Kind, body) { OtherBodyId = other?.Handle.Id, OtherName = other?.Name };
        }));

        result.AddRange(document.Groups
            .Where(group => group.Members.Any(chain.Contains))
            .OrderBy(group => Place(group.Id))
            .Select(group => new DependantEntry(Group, group.Id, group.Name, body)));

        result.AddRange(document.Requirements
            .Where(requirement => requirement.References.Any(reference => reference.Kind == RequirementReference.Joint
                ? jointIds.Contains(reference.Id)
                : chain.Contains(reference.Id)))
            .OrderBy(requirement => Place(requirement.Id))
            .Select(requirement => new DependantEntry(Requirement, requirement.Id, requirement.Text, body)));

        var datums = document.Datums.Where(datum => chain.Contains(datum.Reference.FeatureId)).OrderBy(datum => Place(datum.Id)).ToList();
        var datumIds = datums.Select(datum => datum.Id).ToHashSet();
        result.AddRange(datums.Select(datum => new DependantEntry(Datum, datum.Id, datum.Name, body)));

        var sketches = document.Sketches
            .Where(sketch => datumIds.Contains(sketch.DatumId) || sketch.References.Any(reference => chain.Contains(reference.Target.FeatureId)))
            .OrderBy(sketch => Place(sketch.Id))
            .ToList();
        result.AddRange(sketches.Select(sketch => new DependantEntry(Sketch, sketch.Id, sketch.Name, body)));

        // A dimension of the distance of an extrude of the chain, or of a constraint of the sketch of such an extrude or of a
        // dependant sketch.
        var profiles = chain.Select(list.Creator).OfType<ExtrudeCommand>().Select(extrude => extrude.SketchId).Concat(sketches.Select(sketch => sketch.Id)).ToHashSet();
        var constraints = document.Sketches
            .Where(sketch => profiles.Contains(sketch.Id))
            .SelectMany(sketch => sketch.Constraints.Select(constraint => constraint.Id))
            .ToHashSet();
        foreach (var sheet in document.Sheets.OrderBy(sheet => Place(sheet.Id)))
        {
            result.AddRange(sheet.Dimensions
                .Where(dimension => dimension.SourceKind == SheetSources.Distance ? chain.Contains(dimension.Source) : constraints.Contains(dimension.Source))
                .Select(dimension => new DependantEntry(SheetDimension, dimension.Id, null, body, sheet.Id)));
        }

        return result;
    }
}
