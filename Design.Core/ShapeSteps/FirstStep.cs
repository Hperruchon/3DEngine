using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0602 item 3: a step that makes a body from its own numbers, from a sketch or from a file, and from no other body. This class gives the
// answers that follow from that; the class of the step gives each other answer.
internal abstract class FirstStep(Command command) : ShapeStep(command)
{
    public sealed override IReadOnlyList<Guid> Operands => [];

    public sealed override IReadOnlyList<Guid> Names => [];

    public sealed override IEnumerable<Guid> Copies => [];

    public sealed override Guid? Source => null;

    public sealed override bool Freezes => false;

    public sealed override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (null, BodyPlacement.Identity);

    public sealed override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => null;

    public sealed override ChainPart Chain => ChainPart.Ends;

    public sealed override StepMove? Move => null;

    public sealed override bool Turns(Guid operand) => false;

    public sealed override CutMass.Removal? Removal => null;

    // ADR-0083 item 1 (TASK-0258): no edit changes the solid of a step that has no sketch and no new size.
    protected static (Guid Key, bool Changed, string? Failure) Kept(Guid handle) => (handle, false, null);

    // ADR-0313 item 2: the solid of a mesh of the handler with its new size. The kernel makes it again, as the create does.
    protected (Guid Key, bool Changed, string? Failure) Again(Regeneration.Solids run, Guid handle, Guid key, double[] positions, int[] triangles)
        => run.Backend.TryGet<ISolidMeshOps>() is { } ops
            ? Regeneration.Solids.Call(handle, key, () => ops.CreateSolid(new BodyHandle(key), positions, triangles))
            : (handle, false, $"the active backend cannot make the {Command.Name} '{handle}' again");

    protected static Vector3R Origin => new(Rational.Zero, Rational.Zero, Rational.Zero);
}
