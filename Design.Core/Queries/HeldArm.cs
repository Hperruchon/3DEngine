using Design.Core.Drawing;
using Design.Kernel;
using Design.Mechanics.Bars;
using static Design.Core.Queries.BendingWords;

namespace Design.Core.Queries;

// ADR-0803 items 3 to 5 (row S4.1, TASK-1617): the bar between a force and the body that holds it, found in the exact solid. The search goes from
// the force toward the held face, station by station, so it sees each neck, hole, step and hollow. The bar ends where its cut becomes two times as
// large, or at the held face.
internal sealed record HeldArm(
    double LengthMm,
    double CornersMm,
    (double Least, double Most)? RadiusMm,
    bool OneCorner,
    bool HolderIsDrawn,
    double HolderBend,
    double CarriedMm4,
    IReadOnlyList<IReadOnlyList<Section>> Sections,
    (double X, double Y, double Z) Force,
    (double X, double Y, double Z) Held)
{
    private const double Near = SolidSlices.Near;

    // The bar changes its thickness by at most 1 for each 6 of its length (resistance.md, A7). It leans by at most one half of this, because the two
    // sides of a part that shifts keep their distance across the line, and its true thickness is smaller (ADR-0803 item 3).
    private const double Slope = 1.0 / 6 * (1 + 1e-9);

    // The planes of the sheet, A6: 41 from the force to the held end. One more plane between two of them looks for a neck.
    private const int Planes = 41;

    // A count of edges. One million took about 0.1 s.
    internal const long WorkLimit = 5_000_000;

    // Middle puts the force in the middle of the width of the bar, because a finger does not touch that place.
    public static (HeldArm? Arm, string? Reason) Find(
        KernelSolid solid, IReadOnlyDictionary<FaceTag, SideCurve> curves, FaceTag held, Vector3R force, (double X, double Y, double Z) push, bool middle, CancellationToken ct)
    {
        var brep = Brep.Of(solid);
        var faces = Enumerable.Range(0, brep.Faces.Count).Where(face => brep.Faces[face].Tag == held).ToList();
        var plane = brep.Faces[faces[0]].Plane;
        if (curves.ContainsKey(held) || held.Element == "surface" || faces.Any(face => brep.Faces[face].Plane != plane))
            return (null, BendingWords.RoundFace);
        if (!brep.Valid)
            return (null, TooComplex);

        // The line goes from the held face to the force.
        var side = (plane.Normal.Dot(force) - plane.Offset).Sign;
        if (side == 0)
            return (null, HeldBar.Short);
        var axis = side > 0 ? plane.Normal : -plane.Normal;
        var (nx, ny, nz) = axis.ToDoubles();
        var along = push.X * nx + push.Y * ny + push.Z * nz;
        if (along * along > 1e-6 * (nx * nx + ny * ny + nz * nz) * (push.X * push.X + push.Y * push.Y + push.Z * push.Z))
            return (null, AlongBar);

        // A tap gives a direction with a small error. A direction within 1/1000 of the normal of a face, seen across the line, takes this normal, so
        // the bar and the body behind it keep their sides together.
        push = brep.Faces.Select(face => NearNormal(face.Plane.Normal.ToDoubles(), (nx, ny, nz), push)).MaxBy(way => way.Same).Way ?? push;
        Search At(Vector3R place) => new(brep, new SolidSlices(brep, curves, place, axis, push), curves, place, axis, faces, ct);
        var search = At(force);
        return (middle && search.ToMiddle() is { } way ? At(force + Vector3R.FromDoubles(way.X, way.Y, way.Z)) : search).Run();
    }

    // The part of the normal across the line, on the side of the push, with the square of its cosine to the push. Null when the two are not near.
    private static (double Same, (double X, double Y, double Z)? Way) NearNormal(
        (double X, double Y, double Z) normal, (double X, double Y, double Z) axis, (double X, double Y, double Z) push)
    {
        static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        var along = Dot(normal, axis) / Dot(axis, axis);
        var part = (X: normal.X - along * axis.X, Y: normal.Y - along * axis.Y, Z: normal.Z - along * axis.Z);
        if (Dot(part, part) < 1e-6 * Dot(normal, normal))
            return (0, null);
        var dot = Dot(part, push);
        var same = dot * dot / (Dot(part, part) * Dot(push, push));
        var sign = dot < 0 ? -1 : 1;
        return same < 1 - 1e-6 ? (0, null) : (same, (sign * part.X, sign * part.Y, sign * part.Z));
    }

    private sealed class Search(Brep brep, SolidSlices slices, IReadOnlyDictionary<FaceTag, SideCurve> curves, Vector3R force, Vector3R axis, List<int> held, CancellationToken ct)
    {
        private readonly double _face = slices.On(held[0]).S;

        // The cut that the force touches.
        private (SolidSlices.Region Region, Section Cut)? Start()
        {
            var slab = slices.SlabBelow(0);
            var (region, cut) = slices.Regions(slab).Select(region => (Region: region, Cut: slices.Cut(region, Math.Min(0, slices.Stations[slab + 1])))).Where(item => item.Cut is not null)
                .OrderBy(item => item.Cut!.Away(new(0, 0))).FirstOrDefault();
            return cut is not null && cut.Away(new(0, 0)) <= 0.01 ? (region, cut) : null;
        }

        // The way across the force from its place to the middle of the bar.
        public (double X, double Y, double Z)? ToMiddle() => Start() is { } start ? slices.Way(0, start.Cut.Centre.U, 0) : null;

        public (HeldArm? Arm, string? Reason) Run()
        {
            if (Start() is not { Region: var region })
                return (null, OffPart);

            var regions = new List<SolidSlices.Region>();
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                if (slices.Work > WorkLimit)
                    return (null, TooComplex);
                if (Ends(region))
                    return regions.Count == 0 ? (null, region.Faces.Any(face => Round(face) is not null) ? Curved : Shifts(region) ? HeldBar.NotStraight : Shoulder) : End(regions, slices.Stations[region.Slab + 1]);
                regions.Add(region);
                var station = slices.Stations[region.Slab];
                if (slices.Cut(region, station) is not { } above || station < _face - (2 * Near))
                    return (null, NotOnFace);
                var next = slices.Regions(region.Slab - 1).FirstOrDefault(other => slices.Cut(other, station)?.Contains(above.Inside()) == true);
                if (next is null && Math.Abs(station - _face) <= 2 * Near)
                    return EndOfPart(regions, station);
                if (next is null)
                    return (null, slices.Regions(region.Slab - 1).Any(other => slices.Cut(other, station)?.Corners.Any(corner => above.Away(corner) <= 2 * Near) == true) ? HeldBar.Hole : NotOnFace);
                if (!IsSame(above, slices.Cut(next, station)!))
                    return End(regions, station);
                region = next;
            }
        }

        // A face that goes in or out too fast, or a round inner corner, is no part of the bar.
        private bool Ends(SolidSlices.Region region)
        {
            var faces = region.Faces.ToList();
            return faces.Any(face => Round(face) is { Inward: true })
                || (faces.Max(face => Math.Abs(slices.Growth(face))) > Slope / 2
                    && faces.Any(a => faces.Any(b => slices.Opposite(a, b) && (Math.Abs(slices.Growth(a) + slices.Growth(b)) > Slope || Leans(a, b)))));
        }

        // The middle between two faces goes to one side by more than 1 for each 12 of the length.
        // The two faces lean together, and the thickness stays nearly the same.
        private bool Shifts(SolidSlices.Region region) => region.Faces.Any(a => region.Faces.Any(b => Leans(a, b) && Math.Abs(slices.Growth(a) + slices.Growth(b)) <= Slope));

        private bool Leans(int a, int b) => slices.Opposite(a, b) && Math.Abs(slices.Growth(a) - slices.Growth(b)) > Slope;

        // A round whose line goes across the bar. Inward: the air is inside the round, as in an inner corner.
        private (SideCurve Curve, bool Inward)? Round(int face)
        {
            if (!curves.TryGetValue(brep.Faces[face].Tag, out var curve) || curve.Kind != SideCurveKind.Cylinder)
                return null;
            var (s, u, v) = slices.Direction(curve.Axis);
            if (Math.Abs(s) > 1e-6 * Math.Sqrt(s * s + u * u + v * v))
                return null;
            var (at, normal, centre) = (slices.On(face), slices.Normal(face), slices.Place(curve.Base, axis));
            var away = (at.S - centre.S) * normal.S + (at.U - centre.U) * normal.U + (at.V - centre.V) * normal.V;
            return (curve, away < 0);
        }

        private static bool IsSame(Section a, Section b)
        {
            var (size, all) = (a.WidthMm + a.ThicknessMm, a.SecondMomentMm4 + a.SideMomentMm4);
            return Math.Abs(a.AreaMm2 - b.AreaMm2) <= Near * a.AreaMm2 && Math.Abs(a.HoleAreaMm2 - b.HoleAreaMm2) <= Near * a.AreaMm2
                && Math.Abs(a.Centre.U - b.Centre.U) + Math.Abs(a.Centre.V - b.Centre.V) <= Near * size
                && Math.Abs(a.SecondMomentMm4 - b.SecondMomentMm4) + Math.Abs(a.SideMomentMm4 - b.SideMomentMm4) + Math.Abs(a.MixedMomentMm4 - b.MixedMomentMm4) <= 1e-5 * all
                // A square that turns by 45 degrees keeps each of these numbers.
                && a.Corners.All(corner => b.Away(corner) <= 2 * Near) && b.Corners.All(corner => a.Away(corner) <= 2 * Near);
        }

        // The held face is the end of the solid.
        private (HeldArm?, string?) EndOfPart(List<SolidSlices.Region> regions, double station)
        {
            var end = slices.Cut(regions[^1], station)!;
            var (least, most) = (new SectionPoint(end.Least.U - Near, end.Least.V - Near), new SectionPoint(end.Most.U + Near, end.Most.V + Near));
            return slices.AreaOn(held, least, most) >= slices.AreaOn(regions[^1], station, least, most) * (1 - 1e-5) ? Bar(regions, station, 0, null, false, null, end) : (null, NotOnFace);
        }

        // The bar stops at a station. From there the cut must become two times as large within one thickness: this is the held end with its
        // corners. A cut that does not hold the cut before it has a hole or a notch.
        private (HeldArm?, string?) End(List<SolidSlices.Region> regions, double station)
        {
            var bar = slices.Cut(regions[^1], station)!;
            var (place, limit) = (bar.Inside(), station - bar.ThicknessMm - (2 * Near));
            var (last, smooth, root) = (regions[^1], true, new List<SolidSlices.Region>());
            var lost = regions[^1].Faces.Any(face => Round(face) is { Inward: false }) ? Curved : Shoulder;
            for (var slab = last.Slab; ;)
            {
                var at = slices.Stations[slab];
                var above = slices.Cut(last, at)!;
                if (slices.Regions(slab - 1).FirstOrDefault(other => slices.Cut(other, at)?.Contains(place) == true) is not { } next)
                    return (null, lost);
                var below = slices.Cut(next, at)!;
                if (!Holds(below, above))
                    return (null, next.Faces.Any(face => Round(face) is { Inward: true }) || below.HoleAreaMm2 > above.HoleAreaMm2 ? HeldBar.Hole : lost);
                if (next.Faces.Any(face => Round(face) is { Inward: false }))
                    lost = Curved;
                if (!IsSame(above, below))
                {
                    if (below.AreaMm2 >= 2 * bar.AreaMm2 * (1 - 1e-9))
                        return Body(regions, station, at, bar, last, next, smooth ? Radius(regions[^1], root, at, below) : null);
                    smooth = false;
                }
                if (next.Faces.Any(face => slices.Growth(face) < Math.Min(0, regions[^1].Faces.Min(slices.Growth)) - 1e-9))
                    return (null, Shifts(next) ? HeldBar.NotStraight : HeldBar.Hole);

                // The solid can also grow with no step, as a cone. Then no law knows its corner.
                if (slices.Stations[slab - 1] < limit)
                    return slices.Cut(next, limit) is { } wide && wide.AreaMm2 >= 2 * bar.AreaMm2 ? Body(regions, station, limit, bar, next, next, null) : (null, lost);
                (last, slab) = (next, slab - 1);
                root.Add(next);
            }
        }

        private static bool Holds(Section wide, Section narrow)
            => wide.AreaMm2 >= narrow.AreaMm2 * (1 - Near) && narrow.Corners.All(corner => wide.Away(corner) <= 2 * Near);

        // The radius of the round corners between the bar and the body. In the cuts of the root, from the bar to the body, each face is a face of the bar
        // that goes on, or it is a good round. A good round touches a face of the bar, and it lies along the body where it ends. So nothing is in front
        // of it, and each other form has a sharp corner somewhere. A face of the bar that goes on is also a face of the body.
        private (double Least, double Most)? Radius(SolidSlices.Region bar, List<SolidSlices.Region> root, double station, Section body)
        {
            FaceTag Tag(int face) => brep.Faces[face].Tag;
            var rounds = new Dictionary<FaceTag, double>();
            foreach (var face in root.SelectMany(region => region.Faces))
            {
                if (rounds.ContainsKey(Tag(face)) || bar.Faces.Any(flat => brep.Faces[flat].Plane == brep.Faces[face].Plane || (Tag(flat) == Tag(face) && curves.ContainsKey(Tag(face)))))
                    continue;
                if (Round(face) is not { Inward: true, Curve: var curve } || !bar.Faces.Any(flat => Touches(flat, curve))
                    || Math.Abs(slices.Place(curve.Base, axis).S - station - curve.Radius.ToDouble()) > 2 * Near)
                    return null;
                rounds.Add(Tag(face), curve.Radius.ToDouble());
            }

            return rounds.Count > 0 && root[^1].Faces.Where(face => !rounds.ContainsKey(Tag(face)))
                    .All(face => slices.SidesOn(root[^1], face, station).All(side => body.HasOnSide(side.From, side.To, 2 * Near)))
                ? (rounds.Values.Min(), rounds.Values.Max()) : null;
        }

        private bool Touches(int flat, SideCurve curve)
        {
            var (normal, on, centre) = (slices.Normal(flat), slices.On(flat), slices.Place(curve.Base, axis));
            var direction = slices.Direction(curve.Axis);
            var size = Math.Sqrt(direction.S * direction.S + direction.U * direction.U + direction.V * direction.V);
            var away = (centre.S - on.S) * normal.S + (centre.U - on.U) * normal.U + (centre.V - on.V) * normal.V;
            return Math.Abs(direction.S * normal.S + direction.U * normal.U + direction.V * normal.V) <= 1e-6 * size && Math.Abs(away - curve.Radius.ToDouble()) <= 2 * Near;
        }

        // The material behind the bar, as one block: its size along the force, its length from the bar to the held face, and the distance from the force
        // to its start.
        private sealed record Block(double Thick, double Length, double Start);

        // The law of the held end needs a body that is two thicknesses deep behind the bar. The body also goes one thickness past the bar on its two
        // sides, or two thicknesses past one side (ADR-0803 item 5). This block goes on to the held face, and the held face covers its end. A held
        // face that the bar stands on covers the place around the bar.
        private (HeldArm?, string?) Body(List<SolidSlices.Region> regions, double start, double station, Section bar, SolidSlices.Region last, SolidSlices.Region body, (double, double)? radius)
        {
            var shell = brep.Shells.First(shell => shell.Contains(body.Faces.First()));
            if (!shell.Contains(held[0]))
                return (null, Pieces);
            var around = slices.Normal(held[0]).S > 0;
            if (_face > station + (2 * Near) || (around && _face < station - (2 * Near)))
                return (null, NotOnFace);

            var thick = bar.ThicknessMm;
            var deep = station - (2 * thick);
            SectionPoint Least(double under) => new(bar.Least.U, bar.Least.V - (under * thick));
            SectionPoint Most(double over) => new(bar.Most.U, bar.Most.V + (over * thick));
            bool Full(double under, double over)
                => slices.IsFull((Math.Min(_face, deep), Least(under).U, Least(under).V), (station, Most(over).U, Most(over).V));
            var rooms = new[] { (Under: 1.0, Over: 1.0), (0, 2), (2, 0) }.Where(room => Full(room.Item1, room.Item2)).ToList();
            if (rooms.Count == 0)
                return (null, ThinBody);
            var (under, over) = rooms[0];
            var (least, most, oneCorner) = (Least(under), Most(over), under == 0 || over == 0);
            // A side of the bar can go on along the body. When the body then grows on this side, within one thickness of the bar, there is a sharp corner.
            // A wall that faces the bar there makes a narrow gap, and the tip of the gap is a sharp corner too.
            var (low, high) = ((station - thick, bar.Least.U - thick, bar.Least.V - thick), (station, bar.Most.U + thick, bar.Most.V + thick));
            if (slices.Grows(Slope / 2, low, high) || slices.FacesWall(bar.Least, bar.Most, low, high))
                radius = null;
            var covered = slices.AreaOn(held, least, most) + (around ? slices.AreaOn(last, station, least, most) : 0);
            if (covered < (most.U - least.U) * (most.V - least.V) * (1 - 1e-5))
                return (null, NotOnFace);

            for (var more = 1.0; more < 100 && Full(under + more, over); more *= 2)
                under += more;
            for (var more = 1.0; more < 100 && Full(under, over + more); more *= 2)
                over += more;
            return Bar(regions, start, start - station, radius, oneCorner, new(thick * (1 + under + over), Math.Max(0, deep - _face), -deep), bar);
        }

        private (HeldArm?, string?) Bar(List<SolidSlices.Region> regions, double start, double corners, (double, double)? radius, bool oneCorner, Block? block, Section held)
        {
            var (area, volume, turn) = slices.Beyond(regions[^1]);
            var shown = slices.Cut(regions[^1], start, flat: true)!.AreaMm2;
            if (Math.Abs(area - shown) > 1e-5 * shown)
                return (null, HeldElsewhere);
            if (slices.Work > WorkLimit)
                return (null, TooComplex);

            var length = -start;
            IReadOnlyList<IReadOnlyList<Section>> sections = [[held], [held]];
            if (regions.Any(region => region.Faces.Any(face => Math.Abs(slices.Growth(face)) > 1e-9)))
            {
                // Each plane, a plane between two planes, and each station: the cut changes evenly between them.
                var step = length / (Planes - 1);
                var places = Enumerable.Range(0, (2 * Planes) - 1).Select(i => -step * i / 2)
                    .Concat(regions.Select(region => slices.Stations[region.Slab])).Where(place => place >= start && place <= 0).Append(start).Distinct().OrderDescending()
                    .Select(place => (Place: place, Cut: slices.Cut(regions.First(region => slices.Stations[region.Slab] <= place + Near), Math.Max(place, start)))).ToList();
                if (places.Any(place => place.Cut is null))
                    return (null, Shoulder);
                sections = [.. Enumerable.Range(0, Planes).Select(i => (IReadOnlyList<Section>)[.. places
                    .Where(place => Math.Abs(place.Place + (step * i)) <= step * (1 + 1e-9)).OrderBy(place => Math.Abs(place.Place + (step * i))).Select(place => place.Cut!)])];
            }

            // The block bends as a bar with the same force. It must bend much less than the bar, and stretch at most half as much (ADR-0803 item 5).
            var (gives, second) = (0.0, sections.Max(group => group[0].SecondMomentMm4));
            if (block is { Length: > 0 })
            {
                var (own, far) = (held.WidthMm * block.Thick * block.Thick * block.Thick / 12, block.Start + block.Length);
                gives = 3 * second / (length * length * length)
                    * (((far * far * far) - (block.Start * block.Start * block.Start)) / (3 * own) + (3.6 * block.Length / (held.WidthMm * block.Thick)));
                if (gives > 0.1 || far * block.Thick / (2 * own) > 0.5 * length * held.FarthestFibreMm / held.SecondMomentMm4)
                    return (null, ThinBody);
            }
            var (at, end) = (force.ToDoubles(), slices.Way(start, held.Centre.U, held.Centre.V));
            return (new HeldArm(length, corners, radius, oneCorner, block is not null, gives, turn + (volume * corners), sections, at, (at.X + end.X, at.Y + end.Y, at.Z + end.Z)), null);
        }
    }
}
