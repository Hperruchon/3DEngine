using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Kernel;
using Design.Mechanics;
using Design.Mechanics.Solid;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0837 (row S8.10, TASK-1674): how far a whole part bends under its loads. Solid is at its place in the project. JointFaces: the face of the part for each joint, null when the project
// names none. The part reads no Document.
internal sealed record WholePart(
    KernelSolid Solid, CheckBendingQueryHandler.Matter Matter, IReadOnlyList<HeldFace> Held, IReadOnlyDictionary<string, FaceTag?> JointFaces)
{
    // Above this turn the forces and the arms change with the bend, and the calculation does not follow them (docs/design/sheets/resistance.md, section B6).
    private const double LargestTurn = 0.2;

    // A place is on a face when it is this near to it, as a part of the largest coordinate, and the area that is found is the one of the face up to SameArea (choices).
    private const double Near = 1e-8;
    private const double SameArea = 1e-6;
    private const double Balance = 1e-5;

    private sealed class FaceNotFoundException : Exception;

    // Fault is a fault that needs more memory than the caller gave: another device can have an answer.
    public sealed record Bend(ResultLine Line, SelfCheck? Check, SolidFault? NeedsMemory);

    // The line about the bend, at the worst of the loads. The mass is the one of the high density, or atLeastKg when that is more. tell: how many grids have an answer.
    public Bend Of(IReadOnlyList<PartLoad> loads, double? atLeastKg, long mostBytes, Action<int> tell, CancellationToken stop)
    {
        static Bend None(string reason, SolidFault? needsMemory = null) => new(new(StrengthWords.Bend, Verdict.NotVerified, reason, []), null, needsMemory);
        if (Soft() is not var (stiffness, contraction))
            return None(BendingWords.MissingValue);

        var (vertices, rings) = Brep.Rings(Solid);
        ClosedSolid solid;
        try
        {
            solid = new([.. vertices.Select(Place)], [.. rings.SelectMany(ring => Enumerable.Range(1, ring.Count - 2).Select(at => (ring[0], ring[at], ring[at + 1])))]);
        }
        catch (ArgumentException)
        {
            return None(StrengthWords.NotClosed);
        }

        var density = Math.Max(Matter.Density.High!.Value * 1e-9, (atLeastKg ?? 0) / solid.VolumeMm3);
        var faces = Held.Select(face => face.Face).Concat(loads.SelectMany(load => load.Forces).Select(FaceOf)).Distinct().ToDictionary(tag => tag, tag => new PartFace(Solid, tag));
        (GridStudy Study, PartLoad Load, double High)? worst = null;
        var isBalanced = true;
        for (var at = 0; at < loads.Count; at++)
        {
            var (load, before) = (loads[at], 3 * at);
            GridStudy? study;
            SolidFault? fault;
            try
            {
                study = GridStudy.Of(solid, Ask, mostBytes, Environment.ProcessorCount, out fault, stop, grids => tell(before + grids));
            }
            catch (FaceNotFoundException)
            {
                return None(StrengthWords.FaceNotFound);
            }

            if (study is null)
                return None(StrengthWords.Of(fault!.Value), fault is SolidFault.TooLarge or SolidFault.NotOrderly or SolidFault.TooThinForTheGrid or SolidFault.TooNearALine or SolidFault.TooRough or SolidFault.TooManyFaces ? fault : null);
            if (study.LargestTurn() >= LargestTurn)
                return None(StrengthWords.LargeBend);
            if (load.TurnRate is null)
            {
                Vector3D[] given = [.. load.Forces.Select(force => force.ForceN), load.WeightNPerKg * (density * solid.VolumeMm3)];
                var left = study.Finest.SupportsN.SelectMany(force => force).Aggregate(Sum(given), (sum, force) => sum + force);
                isBalanced = isBalanced && left.Length() <= Balance * given.Sum(force => force.Length());
            }
            if (study.LargestMm[2] + study.ErrorMm is var high && !(high <= worst?.High))
                worst = (study, load, high);

            SolidQuestion Ask(Grid grid) => new(grid, stiffness, contraction,
                [.. Held.Select(face => new SolidSupport(face.Kind, On(grid, faces[face.Face])))],
                [.. load.Forces.Select(force => new SpreadLoad(On(grid, faces[FaceOf(force)]), force.ForceN, force.MomentNmm, force.PlaceMm))])
            {
                Free = load.TurnRate is { } turn ? new(density, turn) : null,
                WeightNPerMm3 = load.WeightNPerKg * density,
            };
        }

        var (its, its_load, most) = worst!.Value;
        List<ResultNumber> numbers =
        [
            new(StrengthWords.Movement, its.LargestMm[2], "mm"), new(StrengthWords.GridError, its.ErrorMm, "mm"), new(StrengthWords.MovementHigh, most, "mm"),
            new(StrengthWords.Coarse, its.LargestMm[0], "mm"), new(StrengthWords.Middle, its.LargestMm[1], "mm"), new(StrengthWords.Fine, its.LargestMm[2], "mm"),
            new(StrengthWords.PlaceX, its.PlaceMm.X, "mm"), new(StrengthWords.PlaceY, its.PlaceMm.Y, "mm"), new(StrengthWords.PlaceZ, its.PlaceMm.Z, "mm"),
            new(StrengthWords.Force, its_load.Forces.Sum(force => force.ForceN.Length()), "N"), new(StrengthWords.Weight, its_load.WeightNPerKg.Length() * density * solid.VolumeMm3, "N"),
        ];
        if (its_load.Time is { } time)
            numbers.AddRange([new(StrengthWords.Instant, time, "s"), new(StrengthWords.Instants, loads.Count, "1")]);
        return new(new(StrengthWords.Bend, Verdict.NotVerified, StrengthWords.NoLimit, numbers), its_load.TurnRate is null ? new(StrengthWords.SupportsBalance, isBalanced) : null, null);
    }

    // The softest material that the sheet permits: the low side in shear and in volume. A part of another material in the ranges takes less work from the same forces.
    private (double StiffnessMPa, double SideContraction)? Soft()
    {
        var low = Matter.Stiffness.Low!.Value;
        var (shear, volume) = (low / (2 * (1 + Matter.SideContraction.High!.Value)), low / (3 * (1 - 2 * Matter.SideContraction.Low!.Value)));
        var (stiffness, contraction) = (9 * volume * shear / (3 * volume + shear), (3 * volume - 2 * shear) / (2 * (3 * volume + shear)));
        return stiffness > 0 && contraction is >= 0 and <= 0.49 ? (stiffness, contraction) : null;
    }

    // The source of a load that a person gave is the text of its face.
    private FaceTag FaceOf(PartForce force) => JointFaces[force.Source]!;

    private static SurfacePoint[] On(Grid grid, PartFace face)
    {
        var points = grid.Surface(face.Has);
        return Math.Abs(points.Sum(point => point.AreaMm2) - face.AreaMm2) <= SameArea * face.AreaMm2 ? points : throw new FaceNotFoundException();
    }

    private static Vector3D Sum(IEnumerable<Vector3D> all) => all.Aggregate(new Vector3D(0, 0, 0), (sum, one) => sum + one);

    private static Vector3D Place(Vector3R place) => place.ToDoubles() is var (x, y, z) ? new(x, y, z) : default;

    // One face of the solid: its flat pieces, each with its direction out of the material.
    public sealed class PartFace
    {
        private readonly List<(Vector3D[] Corners, Vector3D Outward)> pieces;
        private readonly double near;

        public double AreaMm2 { get; }

        public Vector3D MiddleMm { get; }

        public PartFace(KernelSolid solid, FaceTag tag)
        {
            var its = solid.Polygons.Where(polygon => polygon.Tag == tag).Select(polygon => (Corners: polygon.Vertices.Select(Place).ToArray(), Outward: Place(polygon.Plane.Normal).Unit())).ToList();
            var parts = its.SelectMany(piece => Enumerable.Range(1, piece.Corners.Length - 2).Select(at => (A: piece.Corners[0], B: piece.Corners[at], C: piece.Corners[at + 1])))
                .Select(one => (Area: (one.B - one.A).Cross(one.C - one.A).Length() / 2, Middle: (one.A + one.B + one.C) * (1.0 / 3))).ToList();
            (pieces, AreaMm2) = (its, parts.Sum(part => part.Area));
            MiddleMm = Sum(parts.Select(part => part.Middle * part.Area)) * (1 / AreaMm2);
            near = Near * its.SelectMany(piece => piece.Corners).Max(corner => Math.Max(1, corner.Length()));
        }

        // The corners of a piece go counterclockwise, seen from outside.
        public bool Has(Vector3D place, Vector3D outward) => pieces.Exists(piece => piece.Outward.Dot(outward) > 1 - Near && Math.Abs((place - piece.Corners[0]).Dot(piece.Outward)) <= near
            && piece.Corners.Zip([.. piece.Corners.Skip(1), piece.Corners[0]]).All(edge => (edge.Second - edge.First) is var along && along.Cross(place - edge.First).Dot(piece.Outward) >= -near * along.Length()));
    }
}
