using Engine.Contracts;
using Engine.Core;
using Engine.Core.Commands;
using static Engine.Core.Commands.PlanarForms;

namespace Engine.Tests.Commands;

// ADR-0230 (phase P11d1, TASK-0542): the proof of the closed forms of several `planar` parents, with tests only.
// The scene is a shelf board of 400 x 300 x 18 with its centre at its origin: its left end (-x) goes on a side, its back (-y)
// on a back panel, and its bottom (-z) at a distance from the floor. Each test builds the parents from a known answer, so the
// expected place is exact. ADR-0230 names this file in its enforced-by field.
public sealed class PlanarFormsTests
{
    private const double Close = 1e-9;

    private static readonly (double X, double Y, double Z) LeftEnd = (-200, 0, 0);
    private static readonly (double X, double Y, double Z) Back = (0, -150, 0);
    private static readonly (double X, double Y, double Z) Bottom = (0, 0, -9);

    // The faces of the shelf: the side at x = 18, the back panel at y = 0, the floor at z = 0 with the board 150 above it.
    private static readonly Face Side = new(LeftEnd, (-1, 0, 0), (18, 0, 0), (1, 0, 0), false, 0);
    private static readonly Face Panel = new(Back, (0, -1, 0), (0, 0, 0), (0, 1, 0), false, 0);
    private static readonly Face Floor = new(Bottom, (0, 0, -1), (0, 0, 0), (0, 0, 1), false, 150);

    // The answer: no turn, and the centre of the board at (218, 150, 159).
    private static readonly BodyPlacement Answer = new(1, 0, 0, 0, 218, 150, 159);

    // The place that the first constraint gives with its stored free values: a turn about the normal of the side and a slide
    // along it, so the left end is on the side, but the board is not at its answer.
    private static readonly BodyPlacement First = new(1, 0.1, 0, 0, 218, 40, 70);

    private static void Same(BodyPlacement expected, BodyPlacement actual)
    {
        foreach (var (x, y, z) in new[] { (0.0, 0.0, 0.0), (100.0, 0.0, 0.0), (0.0, 100.0, 0.0), (0.0, 0.0, 100.0) })
        {
            var (a, b) = (Placements.Apply(expected, x, y, z), Placements.Apply(actual, x, y, z));
            Assert.True(Math.Abs(a.X - b.X) < Close && Math.Abs(a.Y - b.Y) < Close && Math.Abs(a.Z - b.Z) < Close, $"expected {a}, got {b}.");
        }
    }

    // A turn of the Document by a quaternion with rational parts, so a test needs no angle.
    private static readonly BodyPlacement World = new(3, 1, -2, 0.5, 40, -25, 7);

    private static (double X, double Y, double Z) Turned((double X, double Y, double Z) v) => Placements.Direction(World, v.X, v.Y, v.Z);

    private static Face InWorld(Face face)
    {
        var p = Placements.Apply(World, face.ParentPoint.X, face.ParentPoint.Y, face.ParentPoint.Z);
        return face with { ParentPoint = p, ParentNormal = Turned(face.ParentNormal) };
    }

    // Item 2: one constraint fixes two tilts and one move. The turn about its normal and the two moves along it stay free, and
    // the place is the place of the first constraint.
    [Fact]
    public void One_Constraint_Keeps_The_Place_Of_The_First()
    {
        var result = PlanarForms.Place(First, [Side]);

        Same(First, result.Placement);
        Assert.Equal([Role.Places], result.Roles);
        Assert.Equal((1, 2), (result.FreeTurns, result.FreeMoves));
    }

    // Items 2 and 3: the side and the floor fix the turn and two moves. The move along the line of the two faces keeps the value
    // of the first constraint: the projection of its place onto the set that the floor allows.
    [Fact]
    public void Two_Constraints_Fix_The_Turn_And_Keep_The_Free_Move()
    {
        var result = PlanarForms.Place(First, [Side, Floor]);

        Same(new BodyPlacement(1, 0, 0, 0, 218, 40, 159), result.Placement);
        Assert.Equal([Role.Places, Role.Places], result.Roles);
        Assert.Equal((0, 1), (result.FreeTurns, result.FreeMoves));
    }

    // The acceptance of P11d2 as a proof: a board on the left side, on the back and at a distance from the floor is fixed.
    [Fact]
    public void Three_Constraints_Fix_The_Board()
    {
        var result = PlanarForms.Place(First, [Side, Panel, Floor]);

        Same(Answer, result.Placement);
        Assert.Equal([Role.Places, Role.Places, Role.Places], result.Roles);
        Assert.Equal((0, 0), (result.FreeTurns, result.FreeMoves));
    }

    // Items 2 and 3 in a turned Document: the forms read no axis of the Document, so a turn of each parent turns the answer.
    [Fact]
    public void A_Turn_Of_The_Parents_Turns_The_Answer()
    {
        var result = PlanarForms.Place(Placements.Compose(World, First), [InWorld(Side), InWorld(Panel), InWorld(Floor)]);

        Same(Placements.Compose(World, Answer), result.Placement);
        Assert.Equal([Role.Places, Role.Places, Role.Places], result.Roles);
    }

    // Item 3, the system of two planes: a side at an angle of about 53 degrees to the floor (normal (3, 4, 0) / 5) and a board
    // made for that angle. The move along the line of the two planes keeps the value of the first constraint, and the result
    // is the nearest place: its move from the start is across that line.
    [Fact]
    public void Two_Planes_At_An_Angle_Give_The_Nearest_Place()
    {
        var answer = new BodyPlacement(2, 0, 1, -1, 30, 60, -20);
        Face Made((double X, double Y, double Z) point, (double X, double Y, double Z) normal, double offset)
        {
            var n = Placements.Direction(answer, normal.X, normal.Y, normal.Z);
            var p = Placements.Apply(answer, point.X, point.Y, point.Z);
            return new Face(point, normal, (p.X + (n.X * offset), p.Y + (n.Y * offset), p.Z + (n.Z * offset)), (-n.X, -n.Y, -n.Z), false, offset);
        }

        // A point of the end that is not on the line of its normal, so a turn about that normal moves it.
        var end = (X: -200.0, Y: 50.0, Z: 3.0);
        var faces = new[] { Made(end, (-1, 0, 0), 0), Made((0, 0, -9), (0.6, 0, -0.8), 2.5) };
        // A slide of the answer along the first face (across its normal) and a turn about that normal through its point.
        var n0 = Placements.Direction(answer, -1, 0, 0);
        var anchor = Placements.Apply(answer, end.X, end.Y, end.Z);
        var spin = new BodyPlacement(5, n0.X, n0.Y, n0.Z, 0, 0, 0);
        var turned = Placements.Apply(spin, anchor.X, anchor.Y, anchor.Z);
        var first = Placements.Compose(new BodyPlacement(1, 0, 0, 0, anchor.X - turned.X, anchor.Y - turned.Y + 7, anchor.Z - turned.Z - (7 * n0.Y / n0.Z)), Placements.Compose(spin, answer));

        var result = PlanarForms.Place(first, faces);

        Assert.Equal([Role.Places, Role.Places], result.Roles);
        Assert.Equal((0, 1), (result.FreeTurns, result.FreeMoves));
        // Each face is at its offset, and the turn is the turn of the answer.
        foreach (var (x, y, z) in new[] { (1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0) })
        {
            var (a, b) = (Placements.Direction(answer, x, y, z), Placements.Direction(result.Placement, x, y, z));
            var (la, lb) = (Math.Sqrt((a.X * a.X) + (a.Y * a.Y) + (a.Z * a.Z)), Math.Sqrt((b.X * b.X) + (b.Y * b.Y) + (b.Z * b.Z)));
            Assert.True(Math.Abs((a.X / la) - (b.X / lb)) < Close && Math.Abs((a.Y / la) - (b.Y / lb)) < Close && Math.Abs((a.Z / la) - (b.Z / lb)) < Close);
        }

        // The result differs from the answer only along the line of the two planes, and that part is the part of the start.
        var line = Cross(faces[0].ParentNormal, faces[1].ParentNormal);
        var (r, s) = (Placements.Apply(result.Placement, end.X, end.Y, end.Z), Placements.Apply(first, end.X, end.Y, end.Z));
        var away = (r.X - anchor.X, r.Y - anchor.Y, r.Z - anchor.Z);
        Assert.True(Dot(Cross(away, line), Cross(away, line)) < Close * Dot(line, line), "the move from the answer is along the line");
        var moved = (r.X - s.X, r.Y - s.Y, r.Z - s.Z);
        Assert.True(Math.Abs(Dot(moved, line)) < Close, "the move from the start is across the line");
    }

    // Item 4: a fourth constraint on the floor at the same distance holds and changes nothing; at another distance it fails, and
    // the place of the others stays (a failed check refuses no edit, item 4).
    [Fact]
    public void A_Redundant_Constraint_Holds_And_A_Conflict_Fails()
    {
        var leg = Floor with { ChildPoint = (150, 100, -9), ParentPoint = (500, -80, 0) };

        var holds = PlanarForms.Place(First, [Side, Panel, Floor, leg]);
        Same(Answer, holds.Placement);
        Assert.Equal([Role.Places, Role.Places, Role.Places, Role.Holds], holds.Roles);

        var fails = PlanarForms.Place(First, [Side, Panel, Floor, leg with { Offset = 150.02 }]);
        Same(Answer, fails.Placement);
        Assert.Equal([Role.Places, Role.Places, Role.Places, Role.Fails], fails.Roles);

        // A difference at the global length value holds (item 4).
        Assert.Equal(Role.Holds, PlanarForms.Place(First, [Side, Panel, Floor, leg with { Offset = 150.005 }]).Roles[3]);
    }

    // Item 3: a face parallel to an earlier face fixes no move, even before a third face that does. The leg holds, and the back
    // panel after it fixes the last move.
    [Fact]
    public void A_Parallel_Face_Before_The_Third_Fixes_No_Move()
    {
        var leg = Floor with { ChildPoint = (150, 100, -9), ParentPoint = (500, -80, 0) };

        var two = PlanarForms.Place(First, [Side, Floor, leg]);
        Same(new BodyPlacement(1, 0, 0, 0, 218, 40, 159), two.Placement);
        Assert.Equal([Role.Places, Role.Places, Role.Holds], two.Roles);
        Assert.Equal(1, two.FreeMoves);

        var three = PlanarForms.Place(First, [Side, Floor, leg, Panel]);
        Same(Answer, three.Placement);
        Assert.Equal([Role.Places, Role.Places, Role.Holds, Role.Places], three.Roles);
        Assert.Equal(0, three.FreeMoves);
    }

    // Q2 A of 2026-12-10: a board whose end is not square to its bottom. The first constraint holds exactly, the turn brings the
    // bottom nearest to the floor, and the floor fails; the forms still give a place.
    [Fact]
    public void A_Turn_That_Cannot_Hold_Is_The_Nearest_And_Fails()
    {
        // The bottom tilts by about 1 degree toward the end: (0.0175, 0, -1) is not square to (-1, 0, 0).
        var floor = Floor with { ChildNormal = (0.0175, 0, -1) };

        var result = PlanarForms.Place(First, [Side, floor, Panel]);

        Assert.Equal([Role.Places, Role.Fails, Role.Places], result.Roles);
        var end = Placements.Direction(result.Placement, -1, 0, 0);
        var bottom = Placements.Direction(result.Placement, 0.0175, 0, -1);
        var length = Math.Sqrt(Dot(end, end));
        Assert.True(Math.Abs((end.X / length) + 1) < Close && Math.Abs(end.Y / length) < Close && Math.Abs(end.Z / length) < Close, "the end is on the side");
        // Nearest: the bottom normal is in the plane of the normals of the side and the floor, on the side of the floor.
        Assert.True(Math.Abs(bottom.Y) < Close * Math.Sqrt(Dot(bottom, bottom)), "the bottom has no part out of the plane");
        Assert.True(bottom.Z < 0, "the bottom faces the floor");
    }

    // Item 2: a later face whose child normal is parallel to the first child normal, but whose parent normal is not, cannot fix
    // the turn; it fails, and the turn stays free.
    [Fact]
    public void A_Face_That_Cannot_Fix_The_Turn_Fails()
    {
        var other = Floor with { ChildNormal = (-1, 0, 0), ChildPoint = (200, 0, 0) };

        var result = PlanarForms.Place(First, [Side, other]);

        Assert.Equal(Role.Fails, result.Roles[1]);
        Assert.Equal(1, result.FreeTurns);
    }

    // Item 1: the alignment "same" turns the child normal onto the parent normal, and "opposite" onto its negative.
    [Fact]
    public void The_Alignment_Gives_The_Sense_Of_The_Normal()
    {
        var flush = Side with { ChildNormal = (1, 0, 0), Same = true };
        Assert.Equal([Role.Places], PlanarForms.Place(First, [flush]).Roles);
        Assert.Equal([Role.Fails], PlanarForms.Place(First, [flush with { Same = false }]).Roles);
    }

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));
}
