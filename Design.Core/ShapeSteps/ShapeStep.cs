using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.FreeForm;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// What a chain of consumers does at a step: the step moves the body, it cuts the body or joins it to another one, or the chain ends.
internal enum ChainPart
{
    Moves,
    Cuts,
    Ends,
}

// ADR-0602 (P0.288, TASK-1203): one step that makes a shape, with each thing that the engine asks of it: its line in the list, its
// rebuild, its shape, its planes and its volume. Each member is abstract, so a step with a missing part does not compile. A step has one
// class in this folder and one line in ShapeStepList. No file outside this folder asks for the type of a step.
internal abstract class ShapeStep(Command command)
{
    public Command Command { get; } = command;

    // ------ Its line in the list ------

    // ADR-0021 item 3: the bodies that the step consumes, in the order of the fields of its command.
    public abstract IReadOnlyList<Guid> Operands { get; }

    // ADR-0609 item 4: the features whose faces the command of the step names. RemoveFeature refuses to take one of them out.
    public abstract IReadOnlyList<Guid> Names { get; }

    // ADR-0314 item 3: each face that the command of the step names, with its element. A copy of a mirror names one with no body consumed.
    public IEnumerable<FaceTag> NamedFaces => (this, Command) switch
    {
        (EdgeStep or TongueStep, _) => EdgeName.Read(EdgeText ?? Tongue!.Edges).Edges.SelectMany(edge => new[] { edge.First, edge.Second }),
        (_, HoleCommand hole) => [new FaceTag(hole.FeatureId, hole.Element, hole.ItemId)],
        (_, RepeatShapeCommand repeat) => [new FaceTag(repeat.FeatureId, repeat.Element, repeat.ItemId)],
        (_, MirrorBodyCommand { FeatureId: { } face, Element: { } element } mirror) => [new FaceTag(face, element, mirror.ItemId)],
        _ => [],
    };

    // ADR-0314 item 4: true when the step names an edge. The edge of a side that opens stays on the rim, and the rebuild judges it.
    public bool OnEdges => this is EdgeStep or TongueStep;

    // The extrude whose sketch and distance give the shape, or null for a step that reads no sketch.
    public abstract ExtrudeCommand? Profile { get; }

    // ADR-0263 item 3: the identifiers of the bodies that the step makes beside the one with the identifier of its command.
    public abstract IEnumerable<Guid> Copies { get; }

    // ADR-0616 item 5: the step whose numbers the result reads with no body of it consumed, or null. A change of that step makes the result again.
    public Guid? Reads => (this as LidStep)?.Cut ?? (this as GrooveStep)?.TongueId;

    // ADR-0262 item 1: the body whose shape the result shows without consuming it, or null.
    public abstract Guid? Source { get; }

    // R-0103 (ADR-0286): true when the step keeps the shape of its body as it is before the step, with the sketches and the planes of then.
    public abstract bool Freezes { get; }

    // ADR-0191 items 3 and 6: the placement that the step gives to the body: the placement of another body at the step, or, when Body
    // is null, the placement itself.
    public abstract (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle);

    // ADR-0245 item 6: the numbers that a command can change, with the names of its parameters in their order, or null.
    public abstract IReadOnlyDictionary<string, double>? Sizes { get; }

    // ADR-0245 item 3: the command of the step with the size of the size command, or null when that command does not change this step.
    public abstract Command? Resized(Command size);

    // ADR-0609 item 3: true for a step that changes one body in its place, as a hole or a round does. The body stands without the step.
    public bool Removable => Operands.Count == 1 && Chain == ChainPart.Cuts && !Freezes && Skips is null;

    // ADR-0609 item 3: the body that a removed step gives with no change, or null for each other step.
    public Guid? Skips => (this as RemovedStep)?.Body;

    // ADR-0609 item 2: the edges in effect of a chamfer or a round, or null for each other step.
    public string? EdgeText => (this as EdgeStep)?.EdgeNames;

    // ADR-0606 item 12 and ADR-0616 item 6: the words in effect of a row, of a cut for a lid, of a hollow (ADR-0314) or of a mirror (ADR-0617 item 9), or null for each other step.
    public IReadOnlyDictionary<string, string>? Choices => (this as RepeatStep)?.Words ?? (this as LidCutStep)?.Words ?? (this as HollowStep)?.Words
        ?? (Command is MirrorBodyCommand mirror ? MirrorCopyStep.Words(mirror) : null);

    // ADR-0616 item 4: the values in effect of a cut for a lid, or null for each other step.
    public CutForLidCommand? LidCut => (this as LidCutStep)?.Values;

    // ADR-0315 (row B5.12): the tongue in effect, or null for each other step.
    public AddTongueCommand? Tongue => (this as TongueStep)?.Values;

    // Row B5.3 (TASK-0685): the command of a hollow, or null for each other step.
    public HollowBodyCommand? Hollow => (this as HollowStep)?.Values;

    // ADR-0881 item 5: the sizes in effect of a hole, or null for each other step. GetFeatures does not give them, so its old answers stay.
    public (Guid Id, double Diameter, double? Depth)? Hole => (this as HoleStep)?.Values;

    // ADR-0618 item 6: the cut that a lid closes, or null for each other step.
    public Guid? CutOfLid => (this as LidStep)?.Cut;

    // ADR-0618 item 6: the map of a body with this move after it, or null for a step that is no move.
    public KernelProjection.Placement? Moved(FeatureGraph graph, KernelProjection.Placement? before) => (this as MoveStep)?.After(graph, before);

    // ADR-0606 item 11: the values in effect of a row, or null for each other step.
    public RepeatShapeCommand? Row => (this as RepeatStep)?.Values;

    /// <summary>True for the first shapes that have a cage (ADR-0879).</summary>
    public bool CanBeFree => this is IFreeableStep;

    /// <summary>The free form after the edit, or the reason of a refusal. Null when the step is no free form.</summary>
    public (Command? Free, ErrorDetail? Fault)? FreeEdit(Command edit) => (this as FreedStep)?.Change(edit);

    // ADR-0609 item 1: the command of the step after the edit, or null when that edit does not change this step.
    public Command? Edited(Command edit)
        => edit is not RemoveFeatureCommand ? Resized(edit) : Removable ? new RemovedFeature(Command, Operands[0]) : null;

    // ADR-0617 item 7: the mirror with the plane of a SetMirror, or null for each other step.
    public MirrorBodyCommand? Mirror(SetMirrorCommand set) => Edited(set) as MirrorBodyCommand;

    // ------ Its rebuild ------

    // ADR-0039 item 3: the key of the solid of the handle after an edit, with true when the step ran again, or the reason of a failure.
    public abstract (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key);

    // ------ Its shape ------

    // ADR-0058 item 1: the solid of the handle in the owned kernel, in the frame of the body, or the reason that it has none.
    public abstract (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle);

    // ADR-0143 item 1: the curve of the design of each curved side, under the tag of its faces.
    public abstract Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle);

    // ADR-0180 item 10: the first command of the body and the exact map of the moves after it, or null after another step.
    public abstract KernelProjection.Placement? Placed(FeatureGraph graph);

    // ADR-0617 item 4: the same for one body of the step. The copies of a step can have a mirror.
    public KernelProjection.Placement? Placed(FeatureGraph graph, Guid handle) => this is SharedShapeStep shared ? shared.PlacedCopy(graph, handle) : Placed(graph);

    // ADR-0617 item 6: the solid and the curves that a step with one body joins to it, in the frame of the body, or null when the step cannot say it.
    public (KernelSolid Solid, IReadOnlyDictionary<FaceTag, SideCurve> Curves)? Other(KernelWalk walk) => (this as JoinedMirrorStep)?.Joined(walk);

    // ADR-0181 item 5: the boolean of the step on its two solids in the owned kernel, or null for a step with no boolean.
    public abstract Func<KernelSolid, KernelSolid, KernelSolid?>? Combine { get; }

    // ------ Its planes ------

    public abstract ChainPart Chain { get; }

    // The map that the step gives to the points of its body, or null when the step does not move it.
    public abstract StepMove? Move { get; }

    // ADR-0059 item 4: true when the faces of the operand become the walls of a hole, so their normals turn.
    public abstract bool Turns(Guid operand);

    // ADR-0051 item 7: the reason that the reference to a face has the wrong form for this step, or null.
    public abstract string? FaceForm(DatumReference reference);

    // ADR-0051 item 3: the frame of a face whose form is right, before the moves of the chain, or the reason that it does not resolve.
    public abstract (DatumFrame? Frame, string? Reason) Face(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf);

    // Finding E200 (TASK-0338): the frame of the same face in exact numbers, as the kernel builds the solid of that face. The face is the
    // frame that Face gives.
    public abstract (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal)? ExactFace(KernelWalk walk, DatumReference reference, DatumFrame face);

    // ADR-0052 item 7: the reason that the reference to an edge or a vertex has the wrong form for this step, or null.
    public abstract string? PointForm(DatumReference reference);

    // ADR-0052 item 1: the points of an edge or a vertex whose form is right, before the moves of the chain, or the reason.
    public abstract (IReadOnlyList<DatumPoint>? Points, string? Reason) Points(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf);

    // ------ Its volume ------

    // ADR-0180 item 10: the volume and the centre of the curve of the design, before the moves, or null when the solid of the kernel is exact.
    public abstract (double Volume, Vector3R Centre)? Mass(Document document);

    // ADR-0180 items 11 and 17: for a curved face, the arc when the face is a part of a turn, or the reason that it has no whole curve.
    public abstract (MeasureCurve.Sector? Arc, string? Reason) CurvedFace(Document document, FaceTag tag, bool arcs, KernelProjection.Placement placed);

    // ADR-0180 item 14: the body of the step as a solid of revolution that a cut takes away, or null. The tag and the curve are those of
    // its one curved side, with the moves of the body.
    public abstract CutMass.Tool? Tool(KernelProjection.Placement placed, Document document, FaceTag? tag, SideCurve? curve);

    // ADR-0180 item 14: the solid of revolution that the step takes away from its first body, or null for a step that takes none.
    public abstract CutMass.Removal? Removal { get; }
}

/// <summary>A step whose body can become free: it knows the start grid of its cage (B9.3, ADR-0879).</summary>
internal interface IFreeableStep
{
    /// <summary>The kind of the body that this step makes.</summary>
    string BodyKind { get; }

    /// <summary>The start grid of the cage with these counts, or the reason why there is none.</summary>
    (StartGrid? Grid, ErrorDetail? Fault) Grid(long x, long y, long z);
}

/// <summary>
/// A step that can work on a free form (B9.4, sheet forme-libre.md, 3.5). A step without this answer is refused there: the exact parts never take
/// a step that nobody checked.
/// </summary>
internal interface IZoneStep
{
    /// <summary>The solid that the step puts into the exact parts, in the frame of the first body, or the reason why there is none.</summary>
    (KernelSolid? Tool, string? Reason) ToolOn(KernelWalk walk, KernelSolid before);
}
