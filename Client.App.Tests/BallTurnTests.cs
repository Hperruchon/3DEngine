using Client.App;
using Client.Core.Models;
using Design.Contracts.Joints;
using Xunit;

namespace Client.App.Tests;

// Row S11.3 (TASK-1769): the drag of a ball. The numbers come from docs/design/sheets/step-couleur-liaisons.md, section 3.3, and from the
// product of two rotations by hand, not from the code.
public sealed class BallTurnTests
{
    private static readonly TurnHandle.Axis Upright = new((0, 0, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1));

    [Theory]
    [InlineData(30, 0, 0, 0.965925826, 0, 0.258819045, 0)]
    [InlineData(30, 90, 0, 0.965925826, -0.258819045, 0, 0)]
    [InlineData(30, 90, 45, 0.892399101, -0.239117618, 0.099045761, 0.369643811)]
    // 30° about x and then 30° about y: the axis goes to (0.433013, -0.5, 0.75), so it leans acos 0.75 towards atan2(-0.5, 0.433013).
    [InlineData(41.409622, 310.893395, -8.213211, 0.933012702, 0.25, 0.25, -0.066987298)]
    public void The_Three_Angles_Give_The_Turn_And_Come_Back(double lean, double toward, double own, double w, double x, double y, double z)
    {
        var turn = BallTurn.From(new BallTurn.Parts(lean, toward, own))!.Turn!;
        var parts = BallTurn.Of(JointValue.None with { Turn = new JointTurn(w, x, y, z) });
        // A quaternion and its opposite are the same turn.
        Assert.Equal(1, Math.Abs((turn.W * w) + (turn.X * x) + (turn.Y * y) + (turn.Z * z)), 7);
        Assert.Equal(lean, parts.Lean, 4);
        Assert.Equal(toward, parts.Toward, 4);
        Assert.Equal(own, parts.Own, 4);
    }

    // The top of the part goes 40° towards x: the lean is 40°. A limit of 30° stops it there, and a drag across the limit slides along it.
    [Fact]
    public void A_Drag_Leans_By_The_Shortest_Way_And_Slides_Along_The_Limit()
    {
        var free = Of(BallTurn.Dragged(Upright, JointValue.None, (0, 0, 1), At(40, 0), null));
        Assert.Equal((40, 0, 0), free);
        var limits = new JointLimits(JointValue.None, JointValue.None) { TiltCos = Math.Sqrt(3) / 2, Free = JointLimits.FreeTurn };
        foreach (var toward in new[] { 0, 37, 90, 200 })
        {
            var stopped = BallTurn.Dragged(Upright, JointValue.None, (0, 0, 1), At(70, toward), limits)!;
            Assert.Equal((30, toward, 0), Of(stopped));
            Assert.Equal(30, BallTurn.AtLimit(stopped, limits)!.Value, 6);
        }

        Assert.Null(BallTurn.AtLimit(BallTurn.Dragged(Upright, JointValue.None, (0, 0, 1), At(29, 0), limits)!, limits));
        // Back to the start gives the start value itself, and the opposite direction names no way.
        Assert.Same(JointValue.None, BallTurn.Dragged(Upright, JointValue.None, (0, 0, 1), (0, 0, 1), limits));
        Assert.Null(BallTurn.Dragged(Upright, JointValue.None, (0, 0, 1), (0, 0, -1), null));
    }

    // The drag is after the turn that the part has: from 30° towards y, the point of the axis goes to 50° towards y.
    [Fact]
    public void A_Second_Drag_Adds_To_The_Turn_Of_The_Part()
    {
        var start = JointValue.None with { Turn = new JointTurn(Math.Cos(Math.PI / 12), -Math.Sin(Math.PI / 12), 0, 0) };
        Assert.Equal((50, 90, 0), Of(BallTurn.Dragged(Upright, start, At(30, 90), At(50, 90), null)));
        // The drawing turns by the same 20° about -x.
        var between = BallTurn.Between(Upright, start, BallTurn.From(new BallTurn.Parts(50, 90, 0))!);
        Assert.Equal((Math.Cos(Math.PI / 18), -Math.Sin(Math.PI / 18)), (between.W, between.X), (a, b) => Math.Abs(a.Item1 - b.Item1) < 1e-9 && Math.Abs(a.Item2 - b.Item2) < 1e-9);
    }

    // The point under the pointer: at the pixel of the press it is the pressed point again, on the near side and on the far side, and a
    // pointer far outside stays on the sphere.
    [Fact]
    public void The_Pressed_Point_Stays_Under_The_Pointer()
    {
        var camera = new Camera();
        var (width, height) = (800.0, 600.0);
        var ray = Client.Core.Picking.Picker.RayThrough(camera, 400, 300, width, height);
        (double X, double Y, double Z) On(double t) => (ray.Origin.X + (t * ray.Direction.X), ray.Origin.Y + (t * ray.Direction.Y), ray.Origin.Z + (t * ray.Direction.Z));
        var centre = On(5);
        foreach (var t in new[] { 4.0, 6.0 })
        {
            var grab = BallTurn.GrabOf(camera, width, height, centre, On(t), 400, 300)!.Value;
            Assert.Equal(t < 5, grab.Near);
            var under = BallTurn.Under(camera, width, height, centre, grab, 400, 300)!.Value;
            Assert.Equal(1, (under.X * grab.Direction.X) + (under.Y * grab.Direction.Y) + (under.Z * grab.Direction.Z), 6);
            var far = BallTurn.Under(camera, width, height, centre, grab, 799, 1)!.Value;
            Assert.Equal(1, (far.X * far.X) + (far.Y * far.Y) + (far.Z * far.Z), 9);
        }
    }

    private static (double X, double Y, double Z) At(double lean, double toward)
    {
        var (t, p) = (lean * Math.PI / 180, toward * Math.PI / 180);
        return (Math.Sin(t) * Math.Cos(p), Math.Sin(t) * Math.Sin(p), Math.Cos(t));
    }

    private static (double, double, double) Of(JointValue? value)
    {
        var parts = BallTurn.Of(value!);
        return (Math.Round(parts.Lean, 6), Math.Round(parts.Toward, 6), Math.Round(parts.Own, 6) + 0.0);
    }
}
