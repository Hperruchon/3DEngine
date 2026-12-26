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

    // The three grids, and after them the work that reads the stress, as a part of one grid (choice).
    private const double GridsAndReading = 3.25;

    private sealed class FaceNotFoundException : Exception;

    // Fault is a fault that needs more memory than the caller gave: another device can have an answer.
    // Stress and AtInstant are null when no grid has an answer. AtInstant is also null when the load is no motion.
    public sealed record Bend(ResultLine Line, SelfCheck? Check, SolidFault? NeedsMemory, HighestStress? Stress = null, (double Seconds, int Compared)? AtInstant = null, BentPart? Picture = null);

    // The line about the bend, at the load that moves the part the most. A coarse grid finds this load, and three grids then study it. The mass is the one of the high density, or atLeastKg when
    // that is more. tell: the part of the work that is done, in %, and how many of the three grids have an answer.
    public Bend Of(IReadOnlyList<PartLoad> loads, double atLeastKg, long mostBytes, Action<double, int> tell, CancellationToken stop)
    {
        static Bend None(string reason, SolidFault? needsMemory = null) => new(new(StrengthWords.Bend, Verdict.NotVerified, reason, []), null, needsMemory);
        if (Soft() is not var (stiffness, contraction))
            return None(BendingWords.MissingValue);

        var (vertices, rings) = Brep.Rings(Solid, stop);
        ClosedSolid solid;
        try
        {
            solid = new([.. vertices.Select(Place)], [.. rings.SelectMany(ring => Enumerable.Range(1, ring.Count - 2).Select(at => (ring[0], ring[at], ring[at + 1])))]);
        }
        catch (ArgumentException)
        {
            return None(StrengthWords.NotClosed);
        }

        var density = Math.Max(Matter.Density.High!.Value * 1e-9, atLeastKg / solid.VolumeMm3);
        var faces = Held.Select(face => face.Face).Concat(loads.SelectMany(load => load.Forces).Select(FaceOf)).Distinct().ToDictionary(tag => tag, tag => new PartFace(Solid, tag));
        loads = Different(loads);
        var load = loads[0];
        var compared = loads.Count == 1 ? 0 : 50.0;
        GridStudy? study = null;
        SolidFault? fault = null;
        try
        {
            var coarse = loads.Count == 1 ? [0] : GridStudy.Compare(solid, [.. loads.Select(one => (Func<Grid, SolidQuestion>)(grid => Ask(one, grid)))], mostBytes, Environment.ProcessorCount, out fault, stop, done => tell(compared * done / loads.Count, 0));
            if (coarse is not null)
            {
                load = loads[Enumerable.Range(0, loads.Count).MaxBy(at => coarse[at])];
                study = GridStudy.Of(solid, grid => Ask(load, grid), mostBytes, Environment.ProcessorCount, out fault, stop, done => tell(compared + (100 - compared) * done / GridsAndReading, done));
            }
        }
        catch (FaceNotFoundException)
        {
            return None(StrengthWords.FaceNotFound);
        }

        if (study is null)
            return None(StrengthWords.Of(fault!.Value), fault is SolidFault.TooLarge or SolidFault.NotOrderly or SolidFault.TooThinForTheGrid or SolidFault.TooNearALine or SolidFault.TooRough or SolidFault.TooManyFaces ? fault : null);
        if (study.LargestTurn() >= LargestTurn)
            return None(StrengthWords.LargeBend);
        SelfCheck? check = null;
        if (load.TurnRate is null)
        {
            Vector3D[] given = [.. load.Forces.Select(force => force.ForceN), load.WeightNPerKg * (density * solid.VolumeMm3)];
            var left = study.Finest.SupportsN.SelectMany(force => force).Aggregate(Sum(given), (sum, force) => sum + force);
            check = new(StrengthWords.SupportsBalance, left.Length() <= Balance * given.Sum(force => force.Length()));
        }

        SolidQuestion Ask(PartLoad one, Grid grid) => new(grid, stiffness, contraction,
            [.. Held.Select(face => new SolidSupport(face.Kind, On(grid, faces[face.Face])))],
            [.. one.Forces.Select(force => new SpreadLoad(On(grid, faces[FaceOf(force)]), force.ForceN, force.MomentNmm, force.PlaceMm))])
        {
            Free = one.TurnRate is { } turn ? new(density, turn) : null,
            WeightNPerMm3 = one.WeightNPerKg * density,
        };

        List<ResultNumber> numbers =
        [
            new(StrengthWords.Movement, study.LargestMm[2], "mm"), new(StrengthWords.GridError, study.ErrorMm, "mm"), new(StrengthWords.MovementHigh, study.LargestMm[2] + study.ErrorMm, "mm"),
            new(StrengthWords.Coarse, study.LargestMm[0], "mm"), new(StrengthWords.Middle, study.LargestMm[1], "mm"), new(StrengthWords.Fine, study.LargestMm[2], "mm"),
            new(StrengthWords.PlaceX, study.PlaceMm.X, "mm"), new(StrengthWords.PlaceY, study.PlaceMm.Y, "mm"), new(StrengthWords.PlaceZ, study.PlaceMm.Z, "mm"),
            new(StrengthWords.Force, load.Forces.Sum(force => force.ForceN.Length()), "N"), new(StrengthWords.Weight, load.WeightNPerKg.Length() * density * solid.VolumeMm3, "N"),
        ];
        if (load.Time is { } time)
            numbers.AddRange([new(StrengthWords.Instant, time, "s"), new(StrengthWords.Instants, loads.Count, "1")]);
        return new(new(StrengthWords.Bend, Verdict.NotVerified, StrengthWords.NoLimit, numbers), check, null, study.Stress.HighestOfPart(stop), load.Time is { } at ? (at, loads.Count) : null, BentPart.Of(solid, study, stop));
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

    // An order that comes again gives the same loads again, up to the rounding. Each number counts here up to one part in 10^9 of the largest one of its kind.
    private static List<PartLoad> Different(IReadOnlyList<PartLoad> loads)
    {
        double Most(Func<PartLoad, IEnumerable<Vector3D>> of) => loads.SelectMany(of).Select(one => one.Length()).Append(double.Epsilon).Max();
        var (weight, turn, place) = (Most(its => [its.WeightNPerKg]), Most(its => its.TurnRate is { } rate ? [rate] : []), Most(its => its.Forces.Select(force => force.PlaceMm)));
        var (force, moment) = (Most(its => its.Forces.Select(one => one.ForceN)), Most(its => its.Forces.Select(one => one.MomentNmm)));
        return [.. loads.DistinctBy(its => string.Join(' ', its.Forces.Select(one => (one.Source, Whole(one.PlaceMm, place), Whole(one.ForceN, force), Whole(one.MomentNmm, moment)))
            .Prepend(("", Whole(its.WeightNPerKg, weight), Whole(its.TurnRate ?? default, turn), default))))];

        static (long, long, long) Whole(Vector3D its, double most) => ((long)Math.Round(its.X / most * 1e9), (long)Math.Round(its.Y / most * 1e9), (long)Math.Round(its.Z / most * 1e9));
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
