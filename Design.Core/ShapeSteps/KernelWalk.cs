using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Sketch;

namespace Design.Core.ShapeSteps;

// One state of a Document that the walk of the owned kernel reads: the identifier under which a boolean keeps its result (TASK-0454), the
// steps in effect, the sketch and the distance of an extrude, and the frame of a datum. It is one object, so the frame of the recursive
// walk stays small: a chain of 150 turns of the bookcase (K10a) overflowed the stack with a larger one.
internal sealed record KernelWalk(
    Guid Document, FeatureGraph Graph, Func<ExtrudeCommand, DatumResolver.ExtrudeState> State, Func<Guid, DatumFrame?> FrameOf)
{
    // The state of the committed Document.
    public static KernelWalk Of(Document document) => new(
        document.DocumentId,
        FeatureGraph.Of(document),
        extrude => new DatumResolver.ExtrudeState(
            SketchModel.Find(document, extrude.SketchId),
            SketchRebuild.DistanceInEffect(document, extrude.CommandId) ?? extrude.Distance),
        id => DatumResolver.Frame(document, id));
}
