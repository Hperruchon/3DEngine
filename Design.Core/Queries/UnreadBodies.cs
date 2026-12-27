using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0401 item 2 (P0.501, TASK-0807): the bodies that the check of a screw or of its tool cannot read. The check reads exact solids, and a
// body with a fault or an STL model has none. A check that passes over such a body and says "pass" gives a false answer.
internal static class UnreadBodies
{
    // The straight part of space that the check looks at: a cylinder about the line from A to B.
    public readonly record struct Zone((double X, double Y, double Z) A, (double X, double Y, double Z) B, double Radius)
    {
        // True when the box is beside the smallest box about the cylinder. Two boxes that only touch are apart.
        public bool IsApart(Aabb box)
        {
            var (x, y, z) = (B.X - A.X, B.Y - A.Y, B.Z - A.Z);
            var square = (x * x) + (y * y) + (z * z);
            var radius = Radius;
            bool Apart(double a, double b, double low, double high)
            {
                // The round end reaches less far along the axis than across it.
                var reach = radius * Math.Sqrt(Math.Max(0, 1 - ((b - a) * (b - a) / square))) - FitTable.OnLimit;
                return low >= Math.Max(a, b) + reach || high <= Math.Min(a, b) - reach;
            }

            return Apart(A.X, B.X, box.MinX, box.MaxX) || Apart(A.Y, B.Y, box.MinY, box.MaxY) || Apart(A.Z, B.Z, box.MinZ, box.MaxZ);
        }
    }

    // True when a body with no exact solid can have material in the zone. The triangles of an STL model give its true box. The triangles of
    // a body with a fault show an earlier state, so nobody knows where the body is.
    public static bool CanBeIn(Document document, IGeometryBackend backend, BodyRecord body, Zone zone)
        => Box(document, backend, body) is not { } box || !zone.IsApart(box);

    // The box that holds the body, or null when nobody knows where it is.
    public static Aabb? Box(Document document, IGeometryBackend backend, BodyRecord body)
    {
        // An instance of an STL model has the triangles of its source.
        var shape = document.Bodies.FirstOrDefault(source => source.Handle.Id == body.Source) ?? body;
        // ADR-0879: the mesh of a free form is near its skin, not on it, so a zone near it stays undecided.
        if (shape.HasExactSolid() || shape.Kind == ExactSolid.FreeKind || body.Fault is not null || backend.TryGet<IGeometryQuery>() is not { } query)
            return null;
        try
        {
            return Placements.Box(backend, query, body);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null;
        }
    }

    // The text for a person: each body that the check did not read, or null when there is none.
    public static string? Text(IReadOnlyCollection<Guid> bodies)
        => bodies.Count == 0 ? null
            : $"The check cannot read these bodies, because they are an STL model or a free form, or have a fault: {string.Join(", ", bodies.Select(id => $"'{id}'"))}.";
}
