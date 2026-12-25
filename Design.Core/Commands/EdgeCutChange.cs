using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Core.Features;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0609 item 1 (row B3.5, TASK-1214): the apply of a SetChamfer and of a SetRound. The new edges and the new size obey the law of the first
// apply, on the solid before the step, so a value that cannot be is refused and the step keeps its edges and its size.
internal static class EdgeCutChange
{
    public static Task<CommandHandlerResult> Apply(
        Command command, Guid target, string text, (double Value, string Name) size, Func<double, CutSection> sectionOf, string kind, string output, Document document, IGeometryBackend backend)
    {
        if (!(double.IsFinite(size.Value) && size.Value >= CutSection.LeastSize))
            return Failure(DiagnosticCodes.GeomInvalidParam, $"{command.Name} requires a {size.Name} that is finite and at least 0.001 mm.");
        if (string.IsNullOrWhiteSpace(text))
            return Failure(DiagnosticCodes.GeomInvalidParam, $"{command.Name} requires one edge or more. To take each edge out, remove the step with RemoveFeature.");
        if (EdgeName.Read(text).Fault is { } fault)
            return Failure(DiagnosticCodes.GeomInvalidParam, fault);

        // An identifier that is not such a step goes to the refusal of Apply.
        if (FeatureList.Of(document).Step(target) is { } step && step.Edited(command) is not null)
        {
            var walk = KernelWalk.Of(document);
            var (before, reason) = KernelProjection.Solid(walk, step.Operands[0]);
            if (before is null)
                return Failure(DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body before the {kind} '{target}', so repair the earlier step first: {reason}");
            var section = sectionOf(size.Value);
            var (edges, code, message) = EdgeCut.Edges(text, section, before, EdgeCut.Curved(walk, step.Operands[0]));
            if (edges is null)
                return Failure(code!, message!);
            if (EdgeCut.Calls(backend, edges, section) is { Run: null, Missing: var missing })
                return Failure(DiagnosticCodes.GeomCapMissing, $"Cannot make the change of the {kind}: {missing}.");
            // ADR-0609 item 4: a record that names the face of an edge that leaves the list would point at nothing. A later step gets its fault. A name
            // that is no face of the step now does not count. When an edge of the step is gone from the body, each item can be such a face.
            var kept = Items(edges);
            var now = EdgeCut.Edges(step.EdgeText!, section, before, curved: null).Edges is { } present ? Items(present) : null;
            if (FaceReaders.Record(document, face => face.FeatureId == target && face.ItemId is { } item && !kept.Contains(item) && now?.Contains(item) != false) is { } reader)
                return Failure(DiagnosticCodes.FeatureNotRemovable, $"{reader} names a face of the {kind} '{target}' that the new list of edges takes out. Change it or remove it first.");
        }

        return Task.FromResult(PrimitiveSize.Apply(command, document, backend, target, kind, output, PrimitiveSize.Feature));
    }

    // The items of the faces that the step makes: one for each edge and one for each ball at a corner.
    private static HashSet<Guid> Items(IReadOnlyList<SquareEdge> edges) => [.. edges.Select(edge => edge.Name.Item), .. BallCorner.Of(edges).Select(corner => corner.Item)];

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
