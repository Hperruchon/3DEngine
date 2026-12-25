using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0305 item 5 (row B1.5, TASK-0667): the contacts of a body that slides along one axis of the Document past a body that stays, and the test
// "pinched": no small move to the side opens each contact at the same time. A lid that touches the two walls of its groove is pinched; a
// block that rests in a V is not, because it can go up. A pinched slide has no gap, and nobody knows from the shapes if it is possible. The
// view is the plane across the slide, in doubles with + - * / and sqrt only. The caller already knows that the slide enters no body.
internal static class PinchedSlide
{
    // Two places at this distance or less, in mm, touch. Two directions with this sine or less are parallel.
    private const double Rounding = 1e-6;

    // A contact opens when the move to the side goes along one of its directions, or along each of them when All is true.
    internal sealed record Contact(IReadOnlyList<(double U, double V)> Directions, bool All);

    // A point in the view: U and V across the slide, T along it.
    private readonly record struct Point(double U, double V, double T);

    // A border of a body in the view: a flat piece along the slide (Side), or an edge of another piece. N goes out of the body.
    private sealed record Border((double U, double V) N, double Offset, IReadOnlyList<Point> Points, bool Side)
    {
        public double Off(Point p) => (N.U * p.U) + (N.V * p.V) - Offset;

        public double Along(Point p) => (N.U * p.V) - (N.V * p.U);
    }

    // The pieces of one body in the view, its borders, and the pieces and the flat pieces along the slide at each corner.
    private sealed record View(IReadOnlyList<Point[]> Pieces, IReadOnlyList<Border> Borders, ILookup<Point, Point[]> At, ILookup<Point, Border> SidesAt);

    // The contacts of one pair. Whole holds the places in the view where a corner touches the inside of a flat piece. Corners holds the
    // places where it touches the end of one only, with the directions of the borders that keep the two bodies apart.
    private sealed class Found
    {
        public List<Contact> Contacts { get; } = [];
        public HashSet<(long U, long V)> Whole { get; } = [];
        public Dictionary<(long U, long V), (List<(double U, double V)> Directions, bool Inward)> Corners { get; } = [];
    }

    // The contacts of the body a, which moves along the axis in the sense of sign, with the body q.
    public static IReadOnlyList<Contact> Contacts(KernelSolid a, KernelSolid q, int axis, int sign, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(q);
        var found = new Found();

        // The body q moves against the slide, so its view has the opposite sense, and the direction that opens has the opposite sense too.
        Meet(ViewOf(a, axis, sign), ViewOf(q, axis, sign), 1, found, ct);
        Meet(ViewOf(q, axis, -sign), ViewOf(a, axis, -sign), -1, found, ct);

        // Corner on corner: one border that has the other body on its outer side is enough to open the contact, except in a corner that goes into
        // a body, where each border counts.
        return [.. found.Contacts, .. found.Corners.Where(corner => !found.Whole.Contains(corner.Key)).Select(corner => new Contact(corner.Value.Directions, corner.Value.Inward))];
    }

    // True when no direction to the side opens each contact.
    public static bool IsPinched(IReadOnlyList<Contact> contacts)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        if (contacts.Count == 0)
            return false;

        // A contact opens on one side of a line. Between two of these lines that follow each other, the same contacts open: the middle decides.
        var lines = contacts.SelectMany(contact => contact.Directions).SelectMany(n => new[] { (U: -n.V, V: n.U), (U: n.V, V: -n.U) }).ToList();
        lines.Sort((x, y) => Half(x) != Half(y) ? Half(x).CompareTo(Half(y)) : ((y.U * x.V) - (y.V * x.U)).CompareTo(0));
        for (var i = 0; i < lines.Count; i++)
        {
            var (x, y) = (lines[i], lines[(i + 1) % lines.Count]);
            var (u, v) = (x.U + y.U, x.V + y.V);
            var length = Math.Sqrt((u * u) + (v * v));
            if (length > Rounding && contacts.All(contact => Opens(contact, u / length, v / length)))
                return false;
        }

        // One contact direction alone gives two opposite lines, and their middle is that direction or its opposite.
        return !contacts.SelectMany(contact => contact.Directions).Any(n => contacts.All(contact => Opens(contact, n.U, n.V)));
    }

    private static bool Opens(Contact contact, double u, double v)
        => contact.All
            ? contact.Directions.Count > 0 && contact.Directions.All(n => (n.U * u) + (n.V * v) > Rounding)
            : contact.Directions.Any(n => (n.U * u) + (n.V * v) > Rounding);

    private static int Half((double U, double V) n) => n.V > 0 || (n.V == 0 && n.U > 0) ? 0 : 1;

    // The contacts that a corner, an edge or a flat piece of the body that moves gives on the borders of the body that stays.
    private static void Meet(View moving, View still, double sense, Found found, CancellationToken ct)
    {
        var corners = new Dictionary<Point, List<(Border Border, bool Low, bool High)>>();
        var grazes = new HashSet<Point>();
        foreach (var border in still.Borders)
        {
            ct.ThrowIfCancellationRequested();
            var (from, to) = (border.Points.Min(border.Along), border.Points.Max(border.Along));
            foreach (var piece in moving.Pieces)
            {
                // The part of the piece on the plane of the border: a corner, an edge or the whole piece.
                var touch = Array.FindAll(piece, p => Math.Abs(border.Off(p)) <= Rounding);
                if (touch.Length == 0)
                    continue;
                var (low, high) = (touch.Min(border.Along), touch.Max(border.Along));
                if (border.Side && Math.Min(high, to) - Math.Max(low, from) > Rounding)
                {
                    var (first, last) = (Math.Max(low, from), Math.Min(high, to));
                    var places = touch.Concat(border.Points).Select(border.Along).Where(at => at > first && at < last).Concat([first, last]);
                    if (places.Any(at => Last(border.Points, border.Along, at) > First(touch, border.Along, at) + Rounding))
                        found.Contacts.Add(new Contact([Turned(border.N, sense)], All: true));
                }

                foreach (var p in touch)
                {
                    var at = border.Along(p);
                    if (at < from - Rounding || at > to + Rounding || Last(border.Points, border.Along, Math.Clamp(at, from, to)) <= p.T + Rounding)
                        continue;
                    if (!border.Side)
                    {
                        // The other role reads the contact when the corner is on a flat piece of its own body in the same plane.
                        if (!moving.SidesAt[p].Any(own => (own.N.U * border.N.U) + (own.N.V * border.N.V) < Rounding - 1))
                            grazes.Add(p);
                        continue;
                    }

                    if (!corners.TryGetValue(p, out var list))
                        corners[p] = list = [];
                    list.Add((border, at > from + Rounding, at < to - Rounding));
                }
            }
        }

        // Two edges that meet for one moment of the slide, with no flat piece along it: the check does not judge this contact.
        if (grazes.Any(p => !corners.ContainsKey(p)))
            found.Contacts.Add(new Contact([], All: true));

        foreach (var (p, met) in corners)
        {
            var place = Key((p.U, p.V));
            var whole = met.GroupBy(item => Key(item.Border.N)).Where(side => side.Any(item => item.Low) && side.Any(item => item.High)).ToList();
            if (whole.Count > 0)
            {
                found.Whole.Add(place);
                found.Contacts.AddRange(whole.Select(side => new Contact([Turned(side.First().Border.N, sense)], All: true)));
                continue;
            }

            var borders = met.Select(item => item.Border).ToList();
            var inward = borders.Exists(x => borders.Exists(y => y.Points.Any(at => x.Off(at) > Rounding)));
            var valid = borders.Where(border => moving.At[p].All(piece => piece.All(at => border.Off(at) >= -Rounding))).Select(border => Turned(border.N, sense));
            var known = found.Corners.GetValueOrDefault(place, ([], false));
            found.Corners[place] = ([.. known.Directions.Concat(valid).Distinct()], known.Inward || inward);
        }
    }

    private static (double U, double V) Turned((double U, double V) n, double sense) => (sense * n.U, sense * n.V);

    private static (long U, long V) Key((double U, double V) n) => ((long)Math.Round(n.U / Rounding), (long)Math.Round(n.V / Rounding));

    // The smallest and the largest place along the slide of the convex piece at one place of its width.
    private static double First(IReadOnlyList<Point> piece, Func<Point, double> along, double at) => Heights(piece, along, at).DefaultIfEmpty(double.PositiveInfinity).Min();

    private static double Last(IReadOnlyList<Point> piece, Func<Point, double> along, double at) => Heights(piece, along, at).DefaultIfEmpty(double.NegativeInfinity).Max();

    private static IEnumerable<double> Heights(IReadOnlyList<Point> piece, Func<Point, double> along, double at)
    {
        for (var i = 0; i < piece.Count; i++)
        {
            var (a, b) = (piece[i], piece[(i + 1) % piece.Count]);
            var (x, y) = (along(a), along(b));
            if (Math.Abs(x - at) <= Rounding)
                yield return a.T;
            if ((x < at && at < y) || (y < at && at < x))
                yield return a.T + ((at - x) / (y - x) * (b.T - a.T));
        }
    }

    private static View ViewOf(KernelSolid solid, int axis, int sign)
    {
        var (pieces, borders) = (new List<Point[]>(), new List<Border>());
        foreach (var polygon in solid.Polygons)
        {
            var points = polygon.Vertices.Select(vertex => Seen(vertex.ToDoubles(), axis, sign)).ToArray();
            pieces.Add(points);
            var normal = Seen(polygon.Plane.Normal.ToDoubles(), axis, sign);
            var across = Math.Sqrt((normal.U * normal.U) + (normal.V * normal.V));
            if (Math.Abs(normal.T) <= Rounding * across)
            {
                Add(borders, (normal.U / across, normal.V / across), points, true);
                continue;
            }

            // The border of a piece that is not along the slide: each edge, with the direction out of the piece in the view.
            var (cu, cv) = (points.Average(p => p.U), points.Average(p => p.V));
            for (var i = 0; i < points.Length; i++)
            {
                var (a, b) = (points[i], points[(i + 1) % points.Length]);
                var (u, v) = (b.V - a.V, a.U - b.U);
                var length = Math.Sqrt((u * u) + (v * v));
                if (length <= Rounding)
                    continue;
                var side = (u * (a.U - cu)) + (v * (a.V - cv)) >= 0 ? 1 / length : -1 / length;
                Add(borders, (u * side, v * side), [a, b], false);
            }
        }

        return new View(
            pieces,
            borders,
            pieces.SelectMany(piece => piece, (piece, p) => (piece, p)).ToLookup(item => item.p, item => item.piece),
            borders.Where(border => border.Side).SelectMany(border => border.Points, (border, p) => (border, p)).ToLookup(item => item.p, item => item.border));
    }

    private static void Add(List<Border> borders, (double U, double V) n, IReadOnlyList<Point> points, bool side)
        => borders.Add(new Border(n, (n.U * points[0].U) + (n.V * points[0].V), points, side));

    private static Point Seen((double X, double Y, double Z) p, int axis, int sign)
        => axis switch { 0 => new(p.Y, p.Z, sign * p.X), 1 => new(p.Z, p.X, sign * p.Y), _ => new(p.X, p.Y, sign * p.Z) };
}
