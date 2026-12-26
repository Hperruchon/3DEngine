using Client.Core.Models;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Queries;

namespace Client.App;

// Row B2.11 (TASK-0679; screens.md 2.2, « Un contour se colle »): the places of a face where the end of an outline sticks: each straight
// edge of the face that is parallel to an axis of the sketch, and the middle between the two outside edges. A place has the name of an
// edge of the part (ADR-0052), so the outline follows the part. An edge that has no name is not a place.
internal static class StickEdges
{
    // The distance on the screen within which the end takes a place.
    public const double Points = 12;

    private const double Same = 1e-6;

    // A place that fixes X (Axis 0) or Y (Axis 1) of the sketch. A and B are the ends of its line. Reference is the edge at this place,
    // or, for the middle, the edge that has the middle.
    public sealed record Place(int Axis, double At, DatumReference Reference, bool Middle, (double X, double Y) A, (double X, double Y) B);

    // The places of the face that holds the sketch. A sketch on a plane of the space, or on a face that the part no longer has, has none.
    public static IReadOnlyList<Place> Of(DocumentSession session, Guid sketch)
    {
        ArgumentNullException.ThrowIfNull(session);
        T? Ask<T>(Query query)
            where T : class
            => session.Query<T>(query).GetAwaiter().GetResult().Result;

        if (Ask<SketchInfo>(new GetSketchQuery { SketchId = sketch }) is not { Frame: { } frame } info
            || Ask<DatumRecord>(new GetDatumQuery { DatumId = info.DatumId }) is not { Fault: null, Reference: { } face })
            return [];
        var part = (Ask<BodiesInfo>(new GetBodiesQuery())?.Bodies ?? []).Select(body => Ask<FacesInfo>(new GetFacesQuery { BodyId = body.BodyId }))
            .FirstOrDefault(faces => faces?.Faces.Any(entry => entry.Reference == face && Math.Abs(Height(frame, entry.Point)) <= Same) == true);
        if (part is null)
            return [];

        var features = (Ask<FeaturesInfo>(new GetFeaturesQuery())?.Features ?? []).ToDictionary(feature => feature.FeatureId);
        // The sketch of an extrude, or null. A feature that uses this sketch follows it, so the sketch cannot follow the feature.
        SketchInfo? Profile(Guid feature)
            => features.GetValueOrDefault(feature)?.Inputs.Select(input => Ask<SketchInfo>(new GetSketchQuery { SketchId = input })).FirstOrDefault(found => found is not null);

        var edges = new List<Place>();
        foreach (var edge in part.Edges.Where(edge => edge.First == face || edge.Second == face))
        {
            var other = edge.First == face ? edge.Second : edge.First;
            if (features.GetValueOrDefault(other.FeatureId)?.Inputs.Contains(sketch) == true
                || Line([.. edge.Segments.SelectMany(part => new[] { part.Start, part.End })], frame) is not { } line
                || Name(face, other, frame.Normal, part, Profile) is not { } name)
                continue;
            if (!edges.Any(known => known.Axis == line.Axis && Math.Abs(known.At - line.At) <= Same))
                edges.Add(new Place(line.Axis, line.At, name, false, line.A, line.B));
        }

        return [.. edges, .. new[] { 0, 1 }.Select(axis => Middle(edges, axis)).OfType<Place>()];
    }

    // The place that a point of the screen takes on one axis: the nearest on the screen, at most 12 points away. Two places at the same
    // distance: an edge before the middle, then the order of the edges of the face. A place that the start of the outline has is not free.
    public static Place? Nearest(IReadOnlyList<Place> places, int axis, (double X, double Y) at, Place? taken, DatumFrame plane, Camera camera, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(places);
        Place? nearest = null;
        var least = Points + Same;
        foreach (var place in places.Where(place => place.Axis == axis && (taken is null || Math.Abs(place.At - taken.At) > Same)))
        {
            var there = axis == 0 ? (place.At, at.Y) : (at.X, place.At);
            if (OnScreen(plane, at, there, camera, width, height) is { } far && far < least - Same)
                (nearest, least) = (place, far);
        }

        return nearest;
    }

    // The two ends of a line of the sketch that stick, when nothing but the two edges gives its length: the constraint of each end. Null
    // for each other line.
    public static (Guid Start, Guid End)? Held(SketchInfo sketch, Guid line)
    {
        ArgumentNullException.ThrowIfNull(sketch);
        if (sketch.Lines.FirstOrDefault(item => item.Id == line) is not { } own || sketch.References.Any(reference => reference.Line == line)
            || sketch.Constraints.Any(constraint => constraint.Kind == "distance" && constraint.Items.All(item => item == line || item == own.Start || item == own.End)))
            return null;
        var points = sketch.Points.ToDictionary(point => point.Id);
        var driven = sketch.References.Select(reference => reference.Line).OfType<Guid>().ToHashSet();
        (double X, double Y) Way(SketchLine item) => (points[item.End].X - points[item.Start].X, points[item.End].Y - points[item.Start].Y);
        bool Across(SketchLine item)
        {
            var (a, b) = (Way(own), Way(item));
            return Math.Abs((a.X * b.Y) - (a.Y * b.X)) > Same * Math.Sqrt(((a.X * a.X) + (a.Y * a.Y)) * ((b.X * b.X) + (b.Y * b.Y)));
        }

        Guid? Stick(Guid end) => sketch.Constraints.FirstOrDefault(constraint => constraint switch
        {
            { Kind: "pointOn", Items: [var point, var on] } => point == end && driven.Contains(on) && Across(sketch.Lines.First(item => item.Id == on)),
            { Kind: "symmetric", Items: [_, _, var on] } => on != line && sketch.Lines.FirstOrDefault(item => item.Id == on) is { } axis
                && (axis.Start == end || axis.End == end) && sketch.References.Any(reference => reference.Points.Contains(constraint.Items[0])),
            _ => false,
        })?.Id;

        return Stick(own.Start) is { } start && Stick(own.End) is { } last ? (start, last) : null;
    }

    // The item to remove so that one end is free: the reference of the edge, with its constraint, or the constraint alone when another
    // constraint uses the same edge.
    public static Guid Freed(SketchInfo sketch, Guid stick)
    {
        ArgumentNullException.ThrowIfNull(sketch);
        var items = sketch.Constraints.First(constraint => constraint.Id == stick).Items;
        var edge = sketch.References.First(reference => items.Any(item => item == reference.Line || reference.Points.Contains(item)));
        return sketch.Constraints.Count(constraint => constraint.Items.Any(item => item == edge.Line || edge.Points.Contains(item))) == 1 ? edge.Id : stick;
    }

    private static double Height(DatumFrame frame, DatumPoint p)
        => ((p.X - frame.Origin.X) * frame.Normal.X) + ((p.Y - frame.Origin.Y) * frame.Normal.Y) + ((p.Z - frame.Origin.Z) * frame.Normal.Z);

    // The line of an edge on the sketch, or null when it is not one line parallel to an axis.
    private static (int Axis, double At, (double X, double Y) A, (double X, double Y) B)? Line(IReadOnlyList<DatumPoint> ends, DatumFrame frame)
    {
        if (ends.Count == 0 || ends.Any(end => Math.Abs(Height(frame, end)) > Same))
            return null;
        var (o, u, v) = (frame.Origin, frame.U, frame.V);
        List<(double X, double Y)> flat = [.. ends.Select(p => (
            ((p.X - o.X) * u.X) + ((p.Y - o.Y) * u.Y) + ((p.Z - o.Z) * u.Z),
            ((p.X - o.X) * v.X) + ((p.Y - o.Y) * v.Y) + ((p.Z - o.Z) * v.Z)))];
        var (left, right, low, high) = (flat.Min(p => p.X), flat.Max(p => p.X), flat.Min(p => p.Y), flat.Max(p => p.Y));
        return (right - left <= Same, high - low <= Same) switch
        {
            (true, false) => (0, flat[0].X, (flat[0].X, low), (flat[0].X, high)),
            (false, true) => (1, flat[0].Y, (left, flat[0].Y), (right, flat[0].Y)),
            _ => null,
        };
    }

    // The middle between the two outside edges. It needs an edge that goes from one to the other, because this edge has the middle.
    private static Place? Middle(IReadOnlyList<Place> edges, int axis)
    {
        double Along((double X, double Y) p) => axis == 0 ? p.X : p.Y;
        double Beside((double X, double Y) p) => axis == 0 ? p.Y : p.X;
        List<Place> across = [.. edges.Where(edge => edge.Axis == axis)];
        if (across.Count < 2)
            return null;
        var (least, most) = (across.Min(edge => edge.At), across.Max(edge => edge.At));
        if (edges.FirstOrDefault(edge => edge.Axis != axis && Math.Abs(Along(edge.A) - least) <= Same && Math.Abs(Along(edge.B) - most) <= Same) is not { } whole)
            return null;
        var middle = (least + most) / 2;
        var (from, to) = (across.Min(edge => Beside(edge.A)), across.Max(edge => Beside(edge.B)));
        return new Place(axis, middle, whole.Reference, true, axis == 0 ? (middle, from) : (from, middle), axis == 0 ? (middle, to) : (to, middle));
    }

    // The name of the edge between two faces (ADR-0052 item 1), or null when the edge has no name.
    private static DatumReference? Name(DatumReference face, DatumReference other, DatumAxis normal, FacesInfo part, Func<Guid, SketchInfo?> profile)
    {
        static bool Side(DatumReference item) => item is { Element: "side", ItemId: not null };
        static bool Cap(DatumReference item) => item.Element is "start" or "end";
        if (face.FeatureId == other.FeatureId)
        {
            if (OfBox(face) && OfBox(other))
                return new DatumReference(face.FeatureId, string.Concat(new[] { face.Element, other.Element }.OrderBy(element => element[1])), null);
            if ((Cap(face) && Side(other)) || (Side(face) && Cap(other)))
            {
                var (cap, side) = Cap(face) ? (face, other) : (other, face);
                return new DatumReference(face.FeatureId, cap.Element + "Edge", side.ItemId);
            }

            if (Side(face) && Side(other) && profile(face.FeatureId) is { } drawn
                && drawn.Lines.FirstOrDefault(line => line.Id == face.ItemId) is { } a && drawn.Lines.FirstOrDefault(line => line.Id == other.ItemId) is { } b)
            {
                Guid[] common = [.. new[] { a.Start, a.End }.Intersect([b.Start, b.End])];
                return common is [var point] ? new DatumReference(face.FeatureId, "sideEdge", point) : null;
            }

            return null;
        }

        // The other face comes from another feature, as the wall of a hollow. An edge of this feature that is square to the face gives the
        // same line, because a reference is the shadow of the edge on the sketch.
        if (Side(other) && profile(other.FeatureId) is { Frame.Normal: { } way } cut && cut.Lines.Any(line => line.Id == other.ItemId) && Parallel(way, normal))
            return new DatumReference(other.FeatureId, "startEdge", other.ItemId);
        if (OfBox(other) && part.Faces.FirstOrDefault(entry => entry.Reference == other)?.Normal is { } wall)
        {
            var own = other.Element[1];
            // A box that turned has other axes, and then its edges have no sure name here.
            if (!Parallel(wall, Axis(own)) || "xyz".FirstOrDefault(axis => axis != own && Parallel(Axis(axis), normal)) is not (var deep and not default(char)))
                return null;
            return new DatumReference(other.FeatureId, string.Concat(new[] { other.Element, $"-{deep}" }.OrderBy(element => element[1])), null);
        }

        return null;
    }

    private static DatumAxis Axis(char name) => new(name == 'x' ? 1 : 0, name == 'y' ? 1 : 0, name == 'z' ? 1 : 0);

    private static bool Parallel(DatumAxis a, DatumAxis b) => Math.Abs(Math.Abs((a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z)) - 1) <= Same * Same;

    private static double? OnScreen(DatumFrame plane, (double X, double Y) a, (double X, double Y) b, Camera camera, double width, double height)
        => SketchOverlay.Pixel(plane, camera, width, height, a) is { } from && SketchOverlay.Pixel(plane, camera, width, height, b) is { } to
            ? System.Numerics.Vector2.Distance(from, to)
            : null;

    // The name of a face of a box: a sign and an axis.
    private static bool OfBox(DatumReference face) => face.Element is ['+' or '-', 'x' or 'y' or 'z'];
}
