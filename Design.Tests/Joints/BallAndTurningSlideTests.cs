using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;

namespace Design.Tests.Joints;

// ADR-0893 (row S11.2, TASK-1762): the ball and the turning slide. CaseFileTests runs the cases JNT-01 to JNT-10 and JNT-24 of the folder
// Cases. Here are the sweep of JNT-07, the bytes of JNT-24, and random turns that the product of three matrices judges: it has no quaternion.
public sealed class BallAndTurningSlideTests
{
    private const double Degree = Math.PI / 180;

    // The turn that leans by lean towards the direction towards and turns by own about its own axis (sheet step-couleur-liaisons, part 3).
    private static JointTurn Lean(double lean, double towards, double own = 0)
    {
        var (t, p, s) = (lean * Degree / 2, towards * Degree, own * Degree / 2);
        return new(Math.Cos(t) * Math.Cos(s), -Math.Sin(t) * Math.Sin(p - s), Math.Sin(t) * Math.Cos(p - s), Math.Cos(t) * Math.Sin(s));
    }

    private static JointValue Turned(JointTurn turn) => JointValue.None with { Turn = turn };

    private static JointValue Angle(double degrees) => new(Math.Cos(degrees * Degree), Math.Sin(degrees * Degree), 0);

    private static (double X, double Y, double Z) At(BodyPlacement place, double x, double y, double z)
    {
        var (px, py, pz) = Placements.Apply(place, x, y, z);
        return (px, py, pz);
    }

    private static void Near((double X, double Y, double Z) expected, (double X, double Y, double Z) actual)
        => Assert.True(Math.Max(Math.Abs(expected.X - actual.X), Math.Max(Math.Abs(expected.Y - actual.Y), Math.Abs(expected.Z - actual.Z))) <= 1e-9, $"{expected} and {actual}");

    private static JointLimits LeanLimit(double degrees) => new(JointValue.None, JointValue.None) { TiltCos = Math.Cos(degrees * Degree), Free = JointLimits.FreeTurn };

    private static JointLimits OwnLimits(double lean, double lower, double upper) => new(Angle(lower), Angle(upper)) { TiltCos = Math.Cos(lean * Degree) };

    private static bool Inside(JointTurn turn, JointLimits limits) => JointTree.InLimits(JointRecord.Ball, Turned(turn), limits);

    [Fact]
    public void JNT_07_Each_Lean_On_Its_Limit_Is_Inside()
    {
        foreach (var towards in new double[] { 0, 37, 90, 213 })
            for (var lean = 1; lean < 180; lean++)
                Assert.True(Inside(Lean(lean, towards), LeanLimit(lean)), $"{lean} towards {towards}");
    }

    // The judge: M = Rz(towards) · Ry(lean) · Rz(−towards) · Rz(own), and the limits compared as angles.
    [Fact]
    public void A_Random_Turn_Agrees_With_The_Matrices_And_With_The_Angles()
    {
        var random = new Random(1762);
        var (inside, outside) = (0, 0);
        for (var i = 0; i < 2000; i++)
        {
            var (lean, towards, own, size) = (random.NextDouble() * 179, random.NextDouble() * 360, (random.NextDouble() * 358) - 179, 0.01 + (random.NextDouble() * 100));
            var unit = Lean(lean, towards, own);
            var turn = new JointTurn(unit.W * size, unit.X * size, unit.Y * size, unit.Z * size);
            var (x, y, z) = (random.NextDouble() * 50, random.NextDouble() * 50, random.NextDouble() * 50);
            static (double, double, double) AboutZ((double X, double Y, double Z) p, double a) => ((p.X * Math.Cos(a)) - (p.Y * Math.Sin(a)), (p.X * Math.Sin(a)) + (p.Y * Math.Cos(a)), p.Z);
            (double X, double Y, double Z) q = AboutZ(AboutZ((x, y, z), own * Degree), -towards * Degree);
            var (c, s) = (Math.Cos(lean * Degree), Math.Sin(lean * Degree));
            Near(AboutZ(((c * q.X) + (s * q.Z), q.Y, (c * q.Z) - (s * q.X)), towards * Degree), At(JointTree.Motion(JointRecord.Ball, Turned(turn)), x, y, z));

            var (limit, lower, width) = (random.NextDouble() * 180, (random.NextDouble() * 360) - 180, random.NextDouble() * 359);
            var after = (((own - lower) % 360) + 360) % 360;
            if (Math.Abs(lean - limit) < 1e-3 || Math.Abs(after - width) < 1e-3 || after < 1e-3 || after > 359.999)
                continue;
            var expected = lean < limit && after < width;
            Assert.Equal(expected, Inside(turn, OwnLimits(limit, lower, lower + width)));
            Assert.Equal(lean < limit, Inside(turn, LeanLimit(limit)));
            _ = expected ? inside++ : outside++;
        }

        Assert.True(inside > 200 && outside > 200, $"{inside} inside, {outside} outside");
    }

    // JNT-24: the new members are not written when a joint does not use them, so an old record keeps its bytes.
    [Fact]
    public void JNT_24_An_Old_Joint_Is_Written_With_No_New_Member()
        => Assert.Equal("""{"Lower":{"Cos":1,"Sin":0,"Distance":2},"Upper":{"Cos":1,"Sin":0,"Distance":9}}""", JsonSerializer.Serialize(new JointLimits(new(1, 0, 2), new(1, 0, 9))));
}
