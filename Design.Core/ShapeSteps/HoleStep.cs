using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0198 (phase K23, TASK-0496): a hole in one body. Its tool comes from the solid of the body, so the hole follows a face that a
// rebuild moves (item 6).
internal sealed class HoleStep(HoleCommand hole) : LaterStep(hole), IZoneStep
{
    public (Guid Id, double Diameter, double? Depth) Values => (hole.CommandId, hole.Diameter, hole.Depth);

    public override IReadOnlyList<Guid> Operands => [hole.BodyId];

    public override IReadOnlyList<Guid> Names => [hole.FeatureId];

    public override IReadOnlyDictionary<string, double>? Sizes => null;

    public override Command? Resized(Command size) => size is SetHoleCommand set ? hole with { Diameter = set.Diameter, Depth = set.Depth } : null;

    public override IEnumerable<Guid> Copies => [];

    public override Guid? Source => null;

    public override bool Freezes => false;

    // Item 5: the hole keeps the placement of its body, and cuts it in the frame of the body.
    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (hole.BodyId, BodyPlacement.Identity);

    public override ChainPart Chain => ChainPart.Cuts;

    public override StepMove? Move => null;

    public override bool Turns(Guid operand) => false;

    // Item 5: the hole subtracts its tool, which is the second solid.
    public override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => PlanarBoolean.Subtract;

    // Item 6: the tool comes from the solid of the body in the state after the edit, with no check of the point. The tool goes under a key of
    // the key of the step.
    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (source, changed, failure) = run.Evaluate(hole.BodyId);
        if (failure is not null)
            return (handle, false, failure);
        if (!changed && !run.HasNewSize(handle))
            return (handle, false, null);
        if (run.Backend.TryGet<IExtrudeOps>() is not { } extrude || run.Backend.TryGet<IBooleanOps>() is not { } boolean)
            return (handle, false, "the active backend does not implement IExtrudeOps and IBooleanOps");
        var (body, reason) = run.Kernel(hole.BodyId);
        if (body is null)
            return (handle, false, $"the Hole '{handle}': {reason}");
        var (shape, _, message) = HoleTool.Of(hole, body, run.PlacementAt(hole.BodyId, hole), check: false);
        if (shape is null)
            return (handle, false, $"the Hole '{handle}': {message}");
        return Regeneration.Solids.Call(handle, key, () =>
        {
            var tool = new BodyHandle(HoleTool.Key(key));
            extrude.Extrude(tool, HoleTool.Backend(shape));
            boolean.Subtract(new BodyHandle(key), new BodyHandle(source), tool);
        });
    }

    // Items 3 and 5: the tool from the solid of the body in the frame of the body, with the placement of the body at the step.
    private (KernelSolid? Body, HoleTool.Shape? Shape, string? Reason) Shape(KernelWalk walk)
    {
        var (body, reason) = KernelProjection.Solid(walk, hole.BodyId);
        if (body is null)
            return (null, null, reason);
        var (shape, _, message) = HoleTool.Of(hole, body, walk.Graph.Placement(hole.BodyId, walk.Graph.Order(hole.CommandId)), check: false);
        return shape is null ? (null, null, $"The Hole '{hole.CommandId}' has no tool: {message}") : (body, shape, null);
    }

    // Item 5: from the kept result of the step when the operands are the same.
    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (body, shape, reason) = Shape(walk);
        if (body is null || shape is null)
            return (null, reason);
        var result = KernelProjection.Boolean(walk.Document, hole, body, HoleTool.Kernel(hole.CommandId, shape));
        return result is null ? (null, $"The Hole '{hole.CommandId}' leaves no solid in the owned kernel.") : (result, null);
    }

    // Item 4: the curves of the body and the curve of the wall, in the frame of the body.
    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
    {
        var curves = KernelProjection.CurvesOf(walk, hole.BodyId);
        if (Shape(walk).Shape is { } shape)
            curves.TryAdd(new FaceTag(hole.CommandId, HoleTool.Wall), HoleTool.Curve(shape));
        return curves;
    }

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    public (KernelSolid? Tool, string? Reason) ToolOn(KernelWalk walk, KernelSolid before)
    {
        var (shape, _, message) = HoleTool.Of(hole, before, walk.Graph.Placement(hole.BodyId, walk.Graph.Order(hole.CommandId)), check: false);
        return shape is null ? (null, message) : (HoleTool.Kernel(hole.CommandId, shape), null);
    }

    // Item 7: the tool of a hole is a cylinder, so the hole always removes one.
    public override CutMass.Removal? Removal => new(_ => true, RemovedTool);

    // Item 7: the tool in the Document: the curve of the wall in the frame of the body, with the placement of the body at the step, or null
    // when the kernel gives no tool.
    private CutMass.Tool? RemovedTool(Document document, FeatureGraph graph)
    {
        var placement = graph.Placement(hole.BodyId, graph.Order(hole.CommandId));
        if (KernelProjection.Local(document, hole.BodyId).Solid is not { } body || HoleTool.Of(hole, body, placement, check: false).Shape is not { } shape)
            return null;
        var curve = HoleTool.Curve(shape);

        // Finding E263 of the codebase review of 2026-11-29 (TASK-0502), answer Q1 A of the owner: the axis of the measure is the
        // exact normal of the face, scaled to the height of the tool, not the unit of that normal in doubles. On a turned body the
        // doubles of the unit were not parallel to the face across the axis, and the measure took the facets (ADR-0198, History).
        var normal = body.Polygons.First(polygon => polygon.Tag == new FaceTag(hole.FeatureId, hole.Element, hole.ItemId)).Plane.Normal;
        var axis = normal * -Rational.FromDouble(shape.Height / Math.Sqrt(normal.Dot(normal).ToDouble()));
        return new CutMass.Tool(
            Placements.Point(placement, curve.Base), Placements.Direction(placement, axis), curve.Radius, CutMass.Kind.Cylinder, hole.CommandId, new FaceTag(hole.CommandId, HoleTool.Wall));
    }
}
