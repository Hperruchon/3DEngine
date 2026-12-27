using System.Globalization;
using Design.Contracts;
using Design.Core.Queries;
using Design.Kernel;
using Design.Mechanics;

namespace Design.Core.FreeForm;

/// <summary>
/// Says if a skin is the border of a solid: its volume is positive and it does not cross itself (sheet forme-libre, section
/// 3.11). A pair of triangles passes only when a plane separates it by more than the rounding of a double, or when the
/// exact test of a triangle file accepts it. Thus a doubt refuses the skin.
/// </summary>
internal static class SkinCheck
{
    // The rounding of the sums below is less than 1e-14 of the product of the lengths.
    private const double Rounding = 1e-12;
    private const int MostExactTests = 100_000;

    public static ErrorDetail? Fault(FreeSkin skin, CancellationToken ct)
    {
        var points = skin.Points;
        var pieces = new int[skin.Triangles.Count / 3][];
        var volume = 0.0;
        for (var i = 0; i < pieces.Length; i++)
        {
            int[] t = [skin.Triangles[3 * i], skin.Triangles[3 * i + 1], skin.Triangles[3 * i + 2]];
            var (a, b, c) = (points[t[0]], points[t[1]], points[t[2]]);
            if (Length((b - a).Cross(c - a)) <= Rounding * Length(b - a) * Length(c - a))
                return new(DiagnosticCodes.CageInvalid, "The cage makes a part of the skin with no area" + At(a));
            volume += a.Dot(b.Cross(c));
            pieces[i] = t;
        }
        if (!(volume > 0))
            return new(DiagnosticCodes.CageInvalid, "The cage points inward: its skin holds no volume.");

        var exact = 0;
        var stack = new Stack<(Node, Node)>();
        var root = new Node(points, pieces);
        stack.Push((root, root));
        while (stack.TryPop(out var pair))
        {
            ct.ThrowIfCancellationRequested();
            var (p, q) = pair;
            if (!p.Near(q))
                continue;
            if (p.Children is { } parts && (p == q || q.Children is null || p.Pieces.Length >= q.Pieces.Length))
            {
                if (p == q)
                {
                    stack.Push((parts[0], parts[0]));
                    stack.Push((parts[1], parts[1]));
                    stack.Push((parts[0], parts[1]));
                }
                else
                {
                    stack.Push((parts[0], q));
                    stack.Push((parts[1], q));
                }
                continue;
            }
            if (q.Children is { } others)
            {
                stack.Push((p, others[0]));
                stack.Push((p, others[1]));
                continue;
            }
            if (p == q)
                continue;
            var (first, second) = (p.Pieces[0], q.Pieces[0]);
            var shared = first.Where(second.Contains).ToArray();
            if (Apart(points, first, second, shared))
                continue;
            if (shared.Length == 0 || MeshSolidCheck.Meet(Exact(points, first), Exact(points, second)))
                return new(DiagnosticCodes.CageInvalid, "The skin of the cage crosses or touches itself" + At(points[first[0]]));
            if (++exact > MostExactTests)
                return new(DiagnosticCodes.CageLimit, "The test that the skin does not cross itself reached its limit of work: not verified.");
        }
        return null;
    }

    private static string At(Vector3D place) => string.Create(CultureInfo.InvariantCulture,
        $", near ({place.X:0.##}, {place.Y:0.##}, {place.Z:0.##}) mm from the middle of the body.");

    private static NearestPoints.Piece Exact(IReadOnlyList<Vector3D> points, int[] triangle) =>
        new([.. triangle.Select(index => points[index]).Select(p => Vector3R.FromDoubles(p.X, p.Y, p.Z))]);

    private static double Length(Vector3D v) => Math.Sqrt(v.Dot(v));

    // True when the two triangles surely have no common place except their common corners.
    private static bool Apart(IReadOnlyList<Vector3D> points, int[] first, int[] second, int[] shared)
    {
        if (shared.Length > 2)
            return false;
        var origin = points[shared.Length > 0 ? shared[0] : first[0]];
        Vector3D[] a = [.. first.Where(index => !shared.Contains(index)).Select(index => points[index] - origin)];
        Vector3D[] b = [.. second.Where(index => !shared.Contains(index)).Select(index => points[index] - origin)];
        if (shared.Length == 2)
        {
            // A fold is the only fault of two triangles with a common edge: one plane, and both on one side of the edge.
            var edge = points[shared[1]] - origin;
            var (p, q) = (edge.Cross(a[0]), edge.Cross(b[0]));
            var size = Rounding * Length(a[0]) * Length(b[0]) * Length(edge);
            return Math.Abs(b[0].Dot(p)) > size || p.Dot(q) < -size * Length(edge);
        }
        if (shared.Length == 1)
        {
            var (p, q) = (a[0].Cross(a[1]), b[0].Cross(b[1]));
            if (OneSide(b, p, Length(a[0]) * Length(a[1])) || OneSide(a, q, Length(b[0]) * Length(b[1]))
                || Splits(Unit(b[0]) + Unit(b[1]) - Unit(a[0]) - Unit(a[1]), a, b, 1))
                return true;
            for (var i = 0; i < 2; i++)
                for (var j = 0; j < 2; j++)
                    if (Splits(a[i].Cross(b[j]), [a[1 - i]], [b[1 - j]], Length(a[i]) * Length(b[j])))
                        return true;
            return false;
        }

        Vector3D[] e = [a[1] - a[0], a[2] - a[1], a[0] - a[2]], f = [b[1] - b[0], b[2] - b[1], b[0] - b[2]];
        var (n, m) = (e[0].Cross(e[1]), f[0].Cross(f[1]));
        var (low, far) = (a.Concat(b).Max(Length), b[0] + b[1] + b[2] - a[0] - a[1] - a[2]);
        if (Gap(far, a, b, low) || Gap(n, a, b, low) || Gap(m, a, b, low))
            return true;
        for (var i = 0; i < 3; i++)
        {
            if (Gap(n.Cross(e[i]), a, b, low) || Gap(m.Cross(f[i]), a, b, low))
                return true;
            for (var j = 0; j < 3; j++)
                if (Gap(e[i].Cross(f[j]), a, b, low))
                    return true;
        }
        return false;
    }

    private static Vector3D Unit(Vector3D v) => v * (1 / Length(v));

    private static bool OneSide(Vector3D[] places, Vector3D normal, double size) =>
        places.All(p => p.Dot(normal) > Rounding * size * Length(p)) || places.All(p => p.Dot(normal) < -Rounding * size * Length(p));

    // The plane through the common corner has the places of a on one side and the places of b on the other side.
    private static bool Splits(Vector3D normal, Vector3D[] a, Vector3D[] b, double size) =>
        (OneSide(a, normal, size) && OneSide(b, normal, size)) && a[0].Dot(normal) > 0 != b[0].Dot(normal) > 0;

    private static bool Gap(Vector3D axis, Vector3D[] a, Vector3D[] b, double extent)
    {
        var limit = 8 * Rounding * extent * Length(axis);
        return b.Min(axis.Dot) - a.Max(axis.Dot) > limit || a.Min(axis.Dot) - b.Max(axis.Dot) > limit;
    }

    // A box around some triangles, with two halves. A leaf holds one triangle.
    private sealed class Node
    {
        private readonly Vector3D _low;
        private readonly Vector3D _high;

        public Node(IReadOnlyList<Vector3D> points, int[][] pieces)
        {
            Pieces = pieces;
            _low = _high = points[pieces[0][0]];
            foreach (var piece in pieces)
                foreach (var index in piece)
                {
                    var p = points[index];
                    _low = new(Math.Min(_low.X, p.X), Math.Min(_low.Y, p.Y), Math.Min(_low.Z, p.Z));
                    _high = new(Math.Max(_high.X, p.X), Math.Max(_high.Y, p.Y), Math.Max(_high.Z, p.Z));
                }
            if (pieces.Length == 1)
                return;
            var size = _high - _low;
            Func<Vector3D, double> along = size.X >= size.Y && size.X >= size.Z ? p => p.X : size.Y >= size.Z ? p => p.Y : p => p.Z;
            var keys = pieces.Select(t => along(points[t[0]]) + along(points[t[1]]) + along(points[t[2]])).ToArray();
            var sorted = (int[][])pieces.Clone();
            Array.Sort(keys, sorted);
            var half = pieces.Length / 2;
            Children = [new(points, sorted[..half]), new(points, sorted[half..])];
        }

        public int[][] Pieces { get; }

        public Node[]? Children { get; }

        public bool Near(Node other) =>
            _low.X <= other._high.X && other._low.X <= _high.X && _low.Y <= other._high.Y && other._low.Y <= _high.Y
            && _low.Z <= other._high.Z && other._low.Z <= _high.Z;
    }
}
