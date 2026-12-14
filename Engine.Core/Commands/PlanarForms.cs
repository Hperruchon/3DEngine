using Engine.Contracts;
using Engine.Contracts.Sketch;
using Engine.Core.Exact;

namespace Engine.Core.Commands;

// ADR-0230 (phase P11d1, TASK-0542): the closed forms that place a body from several `planar` constraints, a
// face of the body on a face of each parent. ADR-0237 (phase P11d2, TASK-0550): ParentPass calls it for a body with several
// parent joints.
// Each step uses + - * / and Math.Sqrt only, in a fixed order (CLAUDE.md, determinism rules 1 to 4).
internal static class PlanarForms
{
    // Item 1: one `planar` constraint, in the order of the log. The point and the normal of the face of the child are in the
    // frame of the child; the point and the normal of the face of the parent are in the Document, with the parent placed. Same
    // is true when the two normals point the same way, false for the default "opposite". Offset is the distance of the face of
    // the child from the face of the parent, along the normal of the parent.
    internal sealed record Face(
        (double X, double Y, double Z) ChildPoint,
        (double X, double Y, double Z) ChildNormal,
        (double X, double Y, double Z) ParentPoint,
        (double X, double Y, double Z) ParentNormal,
        bool Same,
        double Offset);

    // Item 4: the state of each constraint. Places: it fixes a degree of freedom that was free, and it holds. Holds: each of its
    // degrees of freedom was fixed before it, and it holds. Fails: it does not hold within the global length value (item 4).
    internal enum Role
    {
        Places,
        Holds,
        Fails,
    }

    // Items 2 to 4: the placement of the child, the state of each constraint in the order of the log, and the count of the free
    // turns (0 or 1, about the normal of the first face) and of the free moves (0 to 2).
    internal sealed record Result(BodyPlacement Placement, IReadOnlyList<Role> Roles, int FreeTurns, int FreeMoves);

    // Items 2 and 3: the place of the child from the constraints, the first constraint first. First is the placement that the
    // first constraint gives with its stored free values (item 1). Each degree of freedom that the others fix takes the
    // closed form; each other degree of freedom keeps the value of First, so the result is the projection of First onto the set
    // that the constraints allow.
    public static Result Place(BodyPlacement first, IReadOnlyList<Face> faces)
    {
        ArgumentNullException.ThrowIfNull(faces);
        if (faces.Count == 0)
            throw new ArgumentException("A place needs one constraint at least.", nameof(faces));

        var targets = faces.Select(face => Unit(face.Same ? face.ParentNormal : Neg(face.ParentNormal))).ToArray();
        var normals = faces.Select(face => Unit(face.ParentNormal)).ToArray();
        var childNormals = faces.Select(face => Unit(face.ChildNormal)).ToArray();
        var roles = new Role[faces.Count];
        var placed = new bool[faces.Count];
        placed[0] = true;

        // Item 2: the turn. The first constraint turns the normal of its child face onto its target. The first later constraint
        // whose two normals are each not parallel to the first ones fixes the turn about that normal: the turn that brings its
        // child normal nearest to its target (Q2 A). With no such constraint, the turn of First stays.
        var turn = Matrix(first);
        var freeTurns = 1;
        for (var k = 1; k < faces.Count; k++)
        {
            if (LengthTolerance.Parallel(targets[k], targets[0]) != LengthTolerance.Direction.NotParallel
                || LengthTolerance.Parallel(childNormals[k], childNormals[0]) != LengthTolerance.Direction.NotParallel)
                continue;
            turn = Product(Basis(targets[0], targets[k]), Transposed(Basis(childNormals[0], childNormals[k])));
            placed[k] = true;
            freeTurns = 0;
            break;
        }

        // Item 3: the move. The point of the first child face stays where First puts it, with the new turn. Each constraint whose
        // parent normal is not in the span of the normals before it fixes one move, in the order of the log; the move is the
        // nearest one that puts each such face at its offset.
        var anchor = Apply(Matrix(first), faces[0].ChildPoint, Offset(first));
        var start = Sub(anchor, Times(turn, faces[0].ChildPoint));
        var distances = faces.Select((face, i) => face.Offset + Dot(normals[i], face.ParentPoint) - Dot(normals[i], Times(turn, face.ChildPoint))).ToArray();
        var moves = new List<int> { 0 };
        for (var i = 1; i < faces.Count && moves.Count < 3; i++)
        {
            if (Independent(normals[i], moves.Select(j => normals[j]).ToList()))
            {
                moves.Add(i);
                placed[i] = true;
            }
        }

        var offset = Nearest(start, moves.Select(j => (normals[j], distances[j])).ToList());

        // Item 4: the state of each constraint. Each normal must meet its target within the sine of the parallel test, and each face
        // must be at its offset within the global length value.
        for (var i = 0; i < faces.Count; i++)
        {
            var holds = LengthTolerance.Parallel(Times(turn, childNormals[i]), targets[i]) == LengthTolerance.Direction.Same
                && LengthTolerance.SameLength(Dot(normals[i], offset), distances[i]);
            roles[i] = !holds ? Role.Fails : placed[i] ? Role.Places : Role.Holds;
        }

        return new Result(Placement(turn, offset), roles, freeTurns, 3 - moves.Count);
    }

    // ADR-0237 item 3 (phase P11d2, TASK-0550): the test of item 4 for one constraint that places nothing: true when the face of
    // the child, with the child at the placement, is at its offset from the face of the parent, and its normal is on its target.
    public static bool Holds(BodyPlacement placement, Face face)
    {
        ArgumentNullException.ThrowIfNull(face);
        var target = Unit(face.Same ? face.ParentNormal : Neg(face.ParentNormal));
        var normal = Unit(face.ParentNormal);
        var turn = Matrix(placement);
        var point = Apply(turn, face.ChildPoint, Offset(placement));
        return LengthTolerance.Parallel(Times(turn, Unit(face.ChildNormal)), target) == LengthTolerance.Direction.Same
            && LengthTolerance.SameLength(Dot(normal, point), face.Offset + Dot(normal, face.ParentPoint));
    }

    // ADR-0240 item 5 (phase R38b1, TASK-0553): how far one planar constraint is from its test (Holds): the distance of the face of
    // the child from its place, along the normal of the parent face, and the cosine and the sine of the angle between the normal of
    // the child face and its target. The window shows the angle in degrees; this code uses + - * / and sqrt only.
    public static (double Gap, double Cos, double Sin) Miss(BodyPlacement placement, Face face)
    {
        ArgumentNullException.ThrowIfNull(face);
        var target = Unit(face.Same ? face.ParentNormal : Neg(face.ParentNormal));
        var normal = Unit(face.ParentNormal);
        var turn = Matrix(placement);
        var point = Apply(turn, face.ChildPoint, Offset(placement));
        var child = Unit(Times(turn, Unit(face.ChildNormal)));
        var across = Cross(child, target);
        return (Dot(normal, point) - face.Offset - Dot(normal, face.ParentPoint), Dot(child, target), Math.Sqrt(Dot(across, across)));
    }

    // Item 3: true when the normal is not in the span of the normals of the moves before it. With no normal each normal counts;
    // with one, a normal that is not parallel to it; with two, a normal that is not parallel to its own part in their plane.
    private static bool Independent((double X, double Y, double Z) n, List<(double X, double Y, double Z)> span)
    {
        switch (span.Count)
        {
            case 0:
                return true;
            case 1:
                return LengthTolerance.Parallel(n, span[0]) == LengthTolerance.Direction.NotParallel;
            default:
                var w = Cross(span[0], span[1]);
                var inPlane = Sub(n, Scale(w, Dot(n, w) / Dot(w, w)));
                return LengthTolerance.Parallel(n, inPlane) == LengthTolerance.Direction.NotParallel;
        }
    }

    // Item 3: the point nearest to start where n · x = d for each pair, with unit normals that are independent. One plane: the
    // foot of the perpendicular. Two: start plus a part of each normal, from the 2 by 2 system of their dot products. Three: the
    // one common point, by Cramer's rule.
    private static (double X, double Y, double Z) Nearest((double X, double Y, double Z) start, List<((double X, double Y, double Z) N, double D)> planes)
    {
        switch (planes.Count)
        {
            case 1:
            {
                var (n, d) = planes[0];
                return Add(start, Scale(n, d - Dot(n, start)));
            }

            case 2:
            {
                var ((n0, d0), (n1, d1)) = (planes[0], planes[1]);
                var c = Dot(n0, n1);
                var (r0, r1) = (d0 - Dot(n0, start), d1 - Dot(n1, start));
                var det = 1 - (c * c);
                var (a, b) = (((r0 - (c * r1)) / det), ((r1 - (c * r0)) / det));
                return Add(start, Add(Scale(n0, a), Scale(n1, b)));
            }

            default:
            {
                var ((n0, d0), (n1, d1), (n2, d2)) = (planes[0], planes[1], planes[2]);
                var (c12, c20, c01) = (Cross(n1, n2), Cross(n2, n0), Cross(n0, n1));
                var det = Dot(n0, c12);
                return Scale(Add(Add(Scale(c12, d0), Scale(c20, d1)), Scale(c01, d2)), 1 / det);
            }
        }
    }

    // Item 2: the matrix whose columns are a, the part of b across a, and their cross product, each of length 1.
    private static double[,] Basis((double X, double Y, double Z) a, (double X, double Y, double Z) b)
    {
        var across = Unit(Sub(b, Scale(a, Dot(a, b))));
        var c = Cross(a, across);
        return new[,] { { a.X, across.X, c.X }, { a.Y, across.Y, c.Y }, { a.Z, across.Z, c.Z } };
    }

    // The turn of a placement as a matrix: the images of the three axes as columns.
    private static double[,] Matrix(BodyPlacement placement)
    {
        var (x, y, z) = (Placements.Direction(placement, 1, 0, 0), Placements.Direction(placement, 0, 1, 0), Placements.Direction(placement, 0, 0, 1));
        return new[,] { { x.X, y.X, z.X }, { x.Y, y.Y, z.Y }, { x.Z, y.Z, z.Z } };
    }

    // The placement of a turn and an offset, through the quaternion of a frame (JointTree.Placement).
    private static BodyPlacement Placement(double[,] m, (double X, double Y, double Z) offset)
        => JointTree.Placement(new DatumFrame(
            new DatumPoint(offset.X, offset.Y, offset.Z),
            new DatumAxis(m[0, 0], m[1, 0], m[2, 0]),
            new DatumAxis(m[0, 1], m[1, 1], m[2, 1]),
            new DatumAxis(m[0, 2], m[1, 2], m[2, 2])));

    private static double[,] Product(double[,] a, double[,] b)
    {
        var p = new double[3, 3];
        for (var i = 0; i < 3; i++)
        {
            for (var j = 0; j < 3; j++)
                p[i, j] = (a[i, 0] * b[0, j]) + (a[i, 1] * b[1, j]) + (a[i, 2] * b[2, j]);
        }

        return p;
    }

    private static double[,] Transposed(double[,] m)
        => new[,] { { m[0, 0], m[1, 0], m[2, 0] }, { m[0, 1], m[1, 1], m[2, 1] }, { m[0, 2], m[1, 2], m[2, 2] } };

    private static (double X, double Y, double Z) Times(double[,] m, (double X, double Y, double Z) v)
        => ((m[0, 0] * v.X) + (m[0, 1] * v.Y) + (m[0, 2] * v.Z), (m[1, 0] * v.X) + (m[1, 1] * v.Y) + (m[1, 2] * v.Z), (m[2, 0] * v.X) + (m[2, 1] * v.Y) + (m[2, 2] * v.Z));

    private static (double X, double Y, double Z) Apply(double[,] m, (double X, double Y, double Z) v, (double X, double Y, double Z) offset)
        => Add(Times(m, v), offset);

    private static (double X, double Y, double Z) Offset(BodyPlacement placement) => (placement.Dx, placement.Dy, placement.Dz);

    private static (double X, double Y, double Z) Unit((double X, double Y, double Z) v) => Scale(v, 1 / Math.Sqrt(Dot(v, v)));

    private static (double X, double Y, double Z) Neg((double X, double Y, double Z) v) => (-v.X, -v.Y, -v.Z);

    private static (double X, double Y, double Z) Add((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    private static (double X, double Y, double Z) Sub((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    private static (double X, double Y, double Z) Scale((double X, double Y, double Z) v, double s) => (v.X * s, v.Y * s, v.Z * s);

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));
}
