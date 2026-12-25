using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0608 item 4 (row B4.2, TASK-1211): one of the two solids of a hollow: a body with sharp edges, and the rounds of its edges with the radius that
// they have on this side of the wall. Own is the identifier of the hollow for the side that the hollow makes, or null for the side of the body.
// Volume and Centre are the true values of the body with sharp edges. Curves has the arcs of a contour or the side of a cylinder.
internal sealed class HollowPart(
    KernelSolid sharp, IReadOnlyList<HollowPart.Round> rounds, Guid? own, double volume, Vector3R centre,
    IReadOnlyDictionary<FaceTag, SideCurve> curves, Func<IGeometryBackend, (Action<BodyHandle>? Make, string? Missing)> make)
{
    // The edges of one round step on the body with sharp edges, and the radius on this side.
    internal sealed record Round(Guid Step, IReadOnlyList<SquareEdge> Edges, double Radius);

    private readonly Lazy<KernelSolid?> _solid = new(() =>
    {
        var solid = rounds.Aggregate((KernelSolid?)sharp, (all, round) => all is null ? null : EdgeCut.Cut(round.Step, all, round.Edges, new RoundSection(round.Radius)));
        return own is { } hollow ? solid?.Retagged(tag => tag with { Feature = hollow }) : solid;
    });

    // The solid that the steps of the body give, for the side that is the body itself: the owned kernel keeps that solid.
    private Func<KernelSolid?>? _body;

    public HollowPart OfBody(Func<KernelSolid?> body)
    {
        _body = body;
        return this;
    }

    // Null when the owned kernel leaves nothing of it.
    public KernelSolid? Solid => _body is null ? _solid.Value : _body();

    // The true curves with the names of their faces.
    public IEnumerable<(FaceTag Tag, SideCurve Curve)> Curves()
    {
        FaceTag Named(FaceTag tag) => own is { } hollow ? tag with { Feature = hollow } : tag;
        foreach (var (tag, curve) in curves)
            yield return (Named(tag), curve);
        foreach (var round in rounds)
        {
            foreach (var (tag, curve) in RoundStep.Faces(round.Step, round.Edges, round.Radius))
                yield return (Named(tag), curve);
        }
    }

    // The true volume, and the volume times the centre.
    public (double Volume, Vector3R Moment) Mass()
    {
        var (all, moment) = (volume, centre * Rational.FromDouble(volume));
        foreach (var corner in rounds.SelectMany(round => RoundStep.Matter(round.Edges, round.Radius)))
        {
            all -= corner.Volume;
            moment -= corner.Centre * Rational.FromDouble(corner.Volume);
        }

        return (all, moment);
    }

    // The calls of the backend that make this solid under a key, or what the backend does not have.
    public (Action<Guid>? Run, string? Missing) Calls(IGeometryBackend backend)
    {
        var (first, missing) = make(backend);
        if (first is null)
            return (null, missing);
        var cuts = new List<(Guid Step, Action<Guid, Guid> Run)>();
        foreach (var round in rounds)
        {
            var (run, lacks) = EdgeCut.Calls(backend, round.Edges, new RoundSection(round.Radius));
            if (run is null)
                return (null, lacks);
            cuts.Add((round.Step, run));
        }

        return (result =>
        {
            Guid Key(int cut) => cut == cuts.Count ? result : GeometryKeys.Derive(result, cut == 0 ? result : cuts[cut - 1].Step);
            first(new BodyHandle(Key(0)));
            for (var i = 0; i < cuts.Count; i++)
                cuts[i].Run(Key(i), Key(i + 1));
        }, null);
    }
}
