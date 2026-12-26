using Design.Contracts;
using Design.Contracts.Fits;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Exact;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0620 items 1 and 2 (row B5.8, TASK-1645): the pins that a person pushes into their hole. A pair of round faces with the function "press" and a
// tightening in its range does not stop a move along its axis. For this move the hole of the pair gets the size of the pin, on the length of its
// wall only. This is the pin at the size of the hole, and the head of a pin, a closed end and each other hole keep their size.
internal static class PressedPins
{
    // The facets of a full turn are at 0.9988 of the radius, so a ring to this part of the radius of the pin holds the whole pin with a gap.
    private const double Past = 1.005;

    // Two lengths that differ by less are one length.
    private const double Same = 1e-6;

    // The rule of a direct angle, as for the way of a lid.
    private const double Turned = 1e-9;

    private static readonly Guid RingKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c901");

    // For each pair and each axis of the Document: the solid of the body with the hole, open for the pin.
    public static Dictionary<(Guid Hole, Guid Pin, int Axis), KernelSolid> Of(Document document, Func<Guid, KernelSolid?> solidOf, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(solidOf);
        var open = new Dictionary<(Guid, Guid, int), KernelSolid>();
        foreach (var (holeId, pinId, gap) in CheckFitsQueryHandler.Pressed(document, solidOf))
        {
            ct.ThrowIfCancellationRequested();
            var axis = gap.Hole.View.Normal;
            double[] along = [axis.X, axis.Y, axis.Z];
            var index = Array.FindIndex(along, part => Math.Abs(part) > 0.5);
            if (index < 0 || along.Where((_, i) => i != index).Any(part => Math.Abs(part) > Turned))
                continue;
            var key = (holeId, pinId, index);
            if (HasAStopInTheRing(gap, index, solidOf(holeId)!, solidOf(pinId)!))
                continue;
            var solid = open.GetValueOrDefault(key) ?? solidOf(holeId)!;
            foreach (var ring in Rings(gap, index))
                solid = PlanarBoolean.Subtract(solid, ring, ct) ?? solid;
            open[key] = solid;
        }

        return open;
    }

    // A ring from the facets of the hole to a little past the pin, one for each wall of the hole. A chamfer at the end of the wall is also in it.
    private static IEnumerable<KernelSolid> Rings(RoundGap gap, int index)
    {
        var (inner, outer) = Limits(gap);
        var past = Rational.FromDouble(outer - inner);
        double[] centre = [gap.Hole.Curve.Base.X.ToDouble(), gap.Hole.Curve.Base.Y.ToDouble(), gap.Hole.Curve.Base.Z.ToDouble()];
        var frame = new LidFrame(((index + 1) % 3, 1), (index, 1));
        KernelSolid Bar(double radius, (Rational, Rational) heights) => frame.Prism(RingKey, [.. CreateCylinderCommandHandler.Circle(radius).Select(corner
            => (Rational.FromDouble(corner.X) + Rational.FromDouble(centre[frame.Way.Index]), Rational.FromDouble(corner.Y) + Rational.FromDouble(centre[frame.Side])))], heights, _ => "side");
        foreach (var (low, high) in Walls(gap.Hole, index))
        {
            var (from, to) = (Rational.FromDouble(low) - past, Rational.FromDouble(high) + past);
            if (PlanarBoolean.Subtract(Bar(outer, (from, to)), Bar(inner, (from - 1, to + 1))) is { } ring)
                yield return ring;
        }
    }

    private static (double Inner, double Outer) Limits(RoundGap gap) => (gap.Hole.Facet * 0.9999, Math.Max(gap.Shaft.Radius, gap.Hole.Radius) * Past);

    // The ring is a little larger than the pin. A head that is only so much larger than the pin, or a smaller edge just after the hole, would go through
    // with it. Then the hole stays closed and the pin is stuck. A face of the pin counts by its largest radius: a cut of the kernel puts points in the
    // middle of the face of a large head, and no edge is there.
    private static bool HasAStopInTheRing(RoundGap gap, int index, KernelSolid hole, KernelSolid pin)
    {
        var (inner, outer) = Limits(gap);
        IEnumerable<(FaceTag Face, double Along, double Radius)> Of(KernelSolid solid, RoundFace round)
        {
            double[] centre = [round.Curve.Base.X.ToDouble(), round.Curve.Base.Y.ToDouble(), round.Curve.Base.Z.ToDouble()];
            return solid.Polygons.SelectMany(polygon => polygon.Vertices, (polygon, point) =>
            {
                double[] at = [point.X.ToDouble(), point.Y.ToDouble(), point.Z.ToDouble()];
                var (one, two) = (at[(index + 1) % 3] - centre[(index + 1) % 3], at[(index + 2) % 3] - centre[(index + 2) % 3]);
                return (polygon.Tag, at[index], Math.Sqrt((one * one) + (two * two)));
            });
        }

        var walls = Walls(gap.Hole, index);
        var past = outer - inner + Same;
        bool After(double at) => walls.Exists(wall => (at > wall.High + Same && at < wall.High + past) || (at < wall.Low - Same && at > wall.Low - past));
        return Of(pin, gap.Shaft).GroupBy(point => point.Face, point => point.Radius).Select(face => face.Max()).Any(radius => radius > gap.Shaft.Radius + Same && radius < outer * Past)
            || Of(hole, gap.Hole).Any(point => point.Radius > inner * 0.999 && point.Radius < gap.Hole.Radius - Same && After(point.Along));
    }

    // The lengths of the wall along the axis. One hole through two knuckles has two walls, and the material between them stays.
    private static List<(double Low, double High)> Walls(RoundFace hole, int index)
    {
        var walls = new List<(double Low, double High)>();
        foreach (var (low, high) in hole.Pieces.Select(piece => piece.Select(point => index == 0 ? point.X : index == 1 ? point.Y : point.Z).ToList()).Select(at => (at.Min(), at.Max())).Order())
        {
            if (walls.Count > 0 && low <= walls[^1].High)
                walls[^1] = (walls[^1].Low, Math.Max(walls[^1].High, high));
            else
                walls.Add((low, high));
        }

        return walls;
    }
}
