using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Queries;
using Client.App.Ui;

namespace Client.App;

// Row B2.9 (TASK-0676): one size of a part that a command changes. Feature and Field name the size of a box, a cylinder or an extrude, and
// Sketch and Constraint the size of a sketch. Value keeps the sign of an extrude. Along is the axis that the size measures. Sure is true when
// the size is the one that its word names on the whole part. Known is true when the list holds each size of the part.
// Linked is true when an other size of the sketch can follow it.
// Thin is true when it is the smallest size of all: the thickness of a plate, and never the length of a bar.
internal sealed record PartSize(Guid Body, SizeWord Word, double Value, char? Along, Guid Feature, string Field, Guid? Sketch = null, Guid? Constraint = null, bool Sure = false, bool Known = false, bool Thin = false, bool Linked = false)
{
    public bool Round => Word == SizeWord.Radius;

    // The same size, at an other time.
    public bool Same(PartSize other) => (Body, Feature, Field, Constraint) == (other.Body, other.Feature, other.Field, other.Constraint);

    public bool Fits(SizeWord word) => word switch
    {
        SizeWord.Any => true,
        SizeWord.Length => !Round,
        SizeWord.Radius or SizeWord.Diameter => Round,
        SizeWord.Thickness => Thin,
        _ => Word == word,
    };
}

// The sizes of a part, from its faces: the face of a box or of a cylinder, the end of an extrude, and the values of the sketch of a side.
internal static class PartSizes
{
    // The commands that make a part with sizes, as the history names them.
    public const string Box = "CreateBox", Cylinder = "CreateCylinder", Cone = "CreateCone", Sphere = "CreateSphere";

    public const string Distance = "distance", Radius = "radius";

    // The steps and the sketches that shape a part now. A copy follows its source. A copy that became independent does not, so its steps end there.
    public static IReadOnlySet<Guid> MadeFrom(DocumentSession session, Guid body)
    {
        ArgumentNullException.ThrowIfNull(session);
        var rows = session.Query<FeaturesInfo>(new GetFeaturesQuery()).GetAwaiter().GetResult().Result?.Features.ToDictionary(row => row.FeatureId) ?? [];
        var (seen, next) = (new HashSet<Guid>(), new Stack<Guid>([body]));
        while (next.TryPop(out var id))
        {
            if (!seen.Add(id) || !rows.TryGetValue(id, out var row))
                continue;

            // A copy has the shape of the last step of its source.
            if (session.Query<BodyInfo>(new GetBodyInfoQuery { BodyId = id }).GetAwaiter().GetResult().Result?.Source is { } source)
            {
                while (rows.GetValueOrDefault(source)?.ConsumedBy is { } later)
                    source = later;
                next.Push(source);
            }

            foreach (var input in row.Inputs)
                next.Push(input);
        }

        return seen;
    }

    public static IReadOnlyList<PartSize> Of(DocumentSession session, Guid body)
    {
        ArgumentNullException.ThrowIfNull(session);
        T? Ask<T>(Query query)
            where T : class => session.Query<T>(query).GetAwaiter().GetResult().Result;

        if (Ask<FacesInfo>(new GetFacesQuery { BodyId = body }) is not { } shape || Ask<FeaturesInfo>(new GetFeaturesQuery()) is not { } steps
            || Ask<object>(new GetBoundingBoxQuery { BodyId = body }) is not Aabb box)
            return [];
        var features = steps.Features.ToDictionary(step => step.FeatureId);
        var sizes = new List<PartSize>();
        // True when a face, or an item of a sketch, has a size that this list cannot give.
        var unread = false;
        var made = MadeFrom(session, body);
        void Add(PartSize size)
        {
            if (!sizes.Any(size.Same))
                sizes.Add(size);
        }

        var items = new HashSet<(Guid Feature, Guid Item)>();
        foreach (var face in shape.Faces)
        {
            var (feature, element) = (face.Reference.FeatureId, face.Reference.Element);
            var axis = face.Normal is { } normal ? AxisOf(normal.X, normal.Y, normal.Z) : null;
            var row = features.GetValueOrDefault(feature);
            if (!made.Contains(feature))
                unread = true;
            else if (row is { Kind: Box, Values: { } sides } && element.Length == 2)
                Add(new PartSize(body, WordOf(axis), sides["size" + char.ToUpperInvariant(element[1])], axis, feature, "size" + char.ToUpperInvariant(element[1])));
            else if (row is { Kind: Cylinder or Cone or Sphere, Values: { } round })
                Add(element.Length == 2 ? new PartSize(body, WordOf(axis), round["height"], axis, feature, "height") : new PartSize(body, SizeWord.Radius, round[Radius], null, feature, Radius));
            else if (row?.Kind == "Extrude" && element == "end" && feature == body && Ask<BodyInfo>(new GetBodyInfoQuery { BodyId = body })?.Distance is { } distance)
                Add(new PartSize(body, WordOf(axis), distance, axis, feature, Distance));
            else if (row?.Kind == "Extrude" && element == "side" && face.Reference.ItemId is { } item)
                items.Add((feature, item));
            else if (row?.Kind != "Extrude" || element != "start")
                unread = true;
        }

        foreach (var (feature, of) in items.GroupBy(pair => pair.Feature).Select(group => (group.Key, group.Select(pair => pair.Item).ToHashSet())))
        {
            var sketch = features[feature].Inputs.Select(input => Ask<SketchInfo>(new GetSketchQuery { SketchId = input })).FirstOrDefault(found => found is not null);
            if (sketch is null)
            {
                unread = true;
                continue;
            }

            // A corner and a level line hold no other length. Each other link can: two equal sides, an angle.
            var linked = sketch.Constraints.Any(one => one.Kind is not ("coincident" or "horizontal" or "vertical" or "distance" or "fixed" or "radius"));
            var held = new HashSet<Guid>();
            foreach (var constraint in sketch.Constraints.Where(one => one.Values.Count > 0))
            {
                var measured = constraint.Kind == "radius" && constraint.Items.Count == 1 ? constraint.Items[0] : constraint.Kind == "distance" ? EdgeValues.LineOf(sketch, constraint.Items) : null;
                if (measured is not { } line)
                {
                    unread = true;
                    continue;
                }

                if (!of.Contains(line))
                    continue;
                held.Add(line);
                if (constraint.Kind == "radius")
                {
                    Add(new PartSize(body, SizeWord.Radius, constraint.Values[0], null, feature, Radius, sketch.SketchId, constraint.Id, Linked: linked));
                    continue;
                }

                var edge = shape.Edges.FirstOrDefault(candidate => candidate.Segments.Count > 0 && EdgeValues.Pair(candidate, feature, line));
                var along = edge is null ? null : EdgeValues.Direction(edge) switch { "Width" => 'x', "Depth" => 'y', "Height" => 'z', _ => (char?)null };
                Add(new PartSize(body, WordOf(along), constraint.Values[0], along, feature, "length", sketch.SketchId, constraint.Id, Linked: linked));
            }

            unread |= !of.IsSubsetOf(held);
        }

        double? Whole(char? axis) => axis switch { 'x' => box.MaxX - box.MinX, 'y' => box.MaxY - box.MinY, 'z' => box.MaxZ - box.MinZ, _ => null };
        return [.. sizes.Select(size => size with
        {
            // A width is sure when it is the width of the whole part. A radius is sure when the list holds each size of the part.
            Sure = size.Round ? !unread : Whole(size.Along) is { } whole && Math.Abs(whole - Math.Abs(size.Value)) <= 1e-6 * whole,
            Known = !unread,
            Thin = !unread && Whole(size.Along) == Math.Min(Math.Min(box.MaxX - box.MinX, box.MaxY - box.MinY), box.MaxZ - box.MinZ)
                && sizes.All(other => other.Same(size) || Math.Abs(other.Value) > Math.Abs(size.Value)),
        })];
    }

    private static char? AxisOf(double x, double y, double z)
    {
        const double along = 0.999;
        return Math.Abs(x) >= along ? 'x' : Math.Abs(y) >= along ? 'y' : Math.Abs(z) >= along ? 'z' : null;
    }

    private static SizeWord WordOf(char? axis) => axis switch { 'x' => SizeWord.Width, 'y' => SizeWord.Depth, 'z' => SizeWord.Height, _ => SizeWord.Length };
}
