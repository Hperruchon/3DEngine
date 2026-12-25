using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0301 (row B3.1, TASK-0662): the faces of the cut are flat, so the curves are those of the body.
internal sealed class ChamferStep(ChamferEdgesCommand chamfer) : EdgeStep(chamfer, chamfer.BodyId, chamfer.Edges, () => new FlatSection(chamfer.Size))
{
    public override IReadOnlyDictionary<string, double>? Sizes => new Dictionary<string, double> { ["size"] = chamfer.Size };

    // ADR-0609 item 1.
    public override Command? Resized(Command size) => size is SetChamferCommand set ? chamfer with { Edges = set.Edges, Size = set.Size } : null;

    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle) => KernelProjection.CurvesOf(walk, chamfer.BodyId);

    public override CutMass.Removal? Removal => null;
}
