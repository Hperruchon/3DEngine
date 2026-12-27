using System.Globalization;
using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;
using Design.Values;

namespace Design.Core.Sizes;

// ADR-0878 item 2: the numbers of a step that a formula can give. A line has the command that sets the numbers, its field with the id of
// the step, and the command that made the step. The fields come from the schema of the first command, so a new field needs no line here.
// SizeFieldsTests fails when a new command that sets a length or a count has no line (SIZE-13).
public static class SizeFields
{
    internal sealed record Line(ICommandHandler Set, string IdField, ICommandHandler Creator)
    {
        public IReadOnlyDictionary<string, SizeKind> Kinds { get; } = Set.Parameters
            .Where(field => field.Value.Unit is UnitKinds.Length or UnitKinds.Count)
            .ToDictionary(field => field.Key, field => field.Value.Unit == UnitKinds.Count ? SizeKind.Count : SizeKind.Length);
    }

    internal static readonly IReadOnlyList<Line> Lines =
    [
        new(new SetBoxSizeCommandHandler(), "boxId", new CreateBoxCommandHandler()),
        new(new SetCylinderSizeCommandHandler(), "cylinderId", new CreateCylinderCommandHandler()),
        new(new SetConeSizeCommandHandler(), "coneId", new CreateConeCommandHandler()),
        new(new SetSphereSizeCommandHandler(), "sphereId", new CreateSphereCommandHandler()),
        new(new SetExtrudeDistanceCommandHandler(), "extrudeId", new ExtrudeCommandHandler()),
        new(new SetChamferCommandHandler(), "chamferId", new ChamferEdgesCommandHandler()),
        new(new SetRoundCommandHandler(), "roundId", new RoundEdgesCommandHandler()),
        new(new SetHoleCommandHandler(), "holeId", new HoleCommandHandler()),
        new(new SetHollowCommandHandler(), "hollowId", new HollowBodyCommandHandler()),
        new(new SetTongueCommandHandler(), "tongueId", new AddTongueCommandHandler()),
        new(new SetLidCommandHandler(), "cutId", new CutForLidCommandHandler()),
        new(new SetRepeatCommandHandler(), "repeatId", new RepeatShapeCommandHandler()),
    ];

    // The value of a constraint has no fixed unit: only a distance and a radius are lengths.
    private const string ConstraintField = "value";

    // The step or the constraint that a command sets, or null for a command that sets no number of a step.
    internal static Guid? TargetOf(string command, IReadOnlyDictionary<string, object?> fields)
        => fields.GetValueOrDefault(command == "SetSketchConstraintValue"
            ? "constraintId"
            : Lines.FirstOrDefault(line => line.Set.CommandName == command)?.IdField ?? "") as Guid?;

    // The numbers that the step has now, by the name of their field. It is null when there is no such step or constraint, and a field
    // that the step does not use has no entry.
    public static IReadOnlyDictionary<string, (SizeKind Kind, double Value)>? Of(IDocumentView document, Guid target)
    {
        ArgumentNullException.ThrowIfNull(document);
        var list = FeatureList.Of(document);
        if (list.Creator(target) is RemovedFeature)
            return null;
        if (list.Extrude(target) is { } extrude)
            return new Dictionary<string, (SizeKind, double)> { ["distance"] = (SizeKind.Length, list.Distance(extrude)) };
        if (list.Creator(target) is { } creator)
        {
            if (Lines.FirstOrDefault(one => one.Creator.CommandName == creator.Name) is not { } line)
                return new Dictionary<string, (SizeKind, double)>();
            var now = ((ICommandEncoder)line.Creator).Encode(creator);
            return line.Kinds.Where(field => Number(now.GetValueOrDefault(field.Key)) is not null)
                .ToDictionary(field => field.Key, field => (field.Value, Number(now[field.Key])!.Value));
        }

        var constraint = document.Records<SketchRecord>().SelectMany(sketch => sketch.Constraints).FirstOrDefault(one => one.Id == target);
        return constraint switch
        {
            null => null,
            { Kind: "distance" or "radius", Values: [var value, ..] } => new Dictionary<string, (SizeKind, double)> { [ConstraintField] = (SizeKind.Length, value) },
            _ => new Dictionary<string, (SizeKind, double)>(),
        };
    }

    // The command that sets the numbers of the target, and its fields with the numbers of now: a caller gives the fields with a new number. The
    // target is one that Of accepts.
    internal static (ICommandHandler Set, Dictionary<string, object?> Fields) Setter(Document document, Guid target)
    {
        var list = FeatureList.Of(document);
        if (list.Extrude(target) is not null)
            return (Lines.First(one => one.IdField == "extrudeId").Set, new() { ["extrudeId"] = target });
        if (list.Creator(target) is { } creator)
        {
            var line = Lines.First(one => one.Creator.CommandName == creator.Name);
            var now = ((ICommandEncoder)line.Creator).Encode(creator);
            var fields = line.Set.Parameters.Keys.Where(field => now.GetValueOrDefault(field) is not null).ToDictionary(field => field, field => now[field]);
            fields[line.IdField] = target;
            return (line.Set, fields);
        }

        var owner = ((IDocumentView)document).Records<SketchRecord>().First(sketch => sketch.Constraints.Any(one => one.Id == target));
        return (new SetSketchConstraintValueCommandHandler(), new() { ["sketchId"] = owner.Id, ["constraintId"] = target });
    }

    internal static double? Number(object? value) => value is double or long or int ? Convert.ToDouble(value, CultureInfo.InvariantCulture) : null;
}
