using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;

namespace Design.Tests.Mechanics.Ground;

// A judge that knows nothing about corners on faces and edges on edges: it reads many places of the surface of each part, and it looks if they are in the other one.
public class SolidStepJudgeTests
{
    // A prism from its outlines, with many places on its surface.
    private sealed class Drawn
    {
        private readonly Vector3D[][] loops;
        private readonly double height;

        public Drawn(Vector3D[][] loops, double height, int count)
        {
            (this.loops, this.height) = (loops, height);
            var places = new List<Vector3D>();
            foreach (var loop in loops)
                for (var i = 0; i < loop.Length; i++)
                    for (var j = 0; j < count; j++)
                        for (var k = 0; k <= count / 2; k++)
                            places.Add(loop[i] + (loop[(i + 1) % loop.Length] - loop[i]) * ((double)j / count) + new Vector3D(0, 0, height * (2.0 * k / count - 0.5)));
            Places = [.. places];
        }

        public Vector3D[] Places { get; }

        public SolidShape Shape => SolidScenes.Prism(loops, height);

        // How deep a place is in the part, in m. Below 0: it is outside by this distance or by more.
        public double Depth(Vector3D at)
        {
            var (turned, nearest) = (0.0, double.PositiveInfinity);
            foreach (var loop in loops)
            {
                for (var i = 0; i < loop.Length; i++)
                {
                    var (one, two) = (loop[i] - new Vector3D(at.X, at.Y, 0), loop[(i + 1) % loop.Length] - new Vector3D(at.X, at.Y, 0));
                    turned += Math.Atan2(one.X * two.Y - one.Y * two.X, one.Dot(two));
                    var (side, along) = (two - one, 0.0);
                    along = Math.Clamp(-one.Dot(side) / side.Dot(side), 0, 1);
                    nearest = Math.Min(nearest, (one + side * along).Length());
                }
            }
            var over = height / 2 - Math.Abs(at.Z);
            return turned > Math.PI ? Math.Min(over, nearest) : -Math.Max(-over, nearest);
        }
    }

    private static Vector3D[] Rectangle(double x, double y, double along, double across) => [new(x, y, 0), new(x + along, y, 0), new(x + along, y + across, 0), new(x, y + across, 0)];

    private static Drawn Part(Random random)
    {
        double Of(double low, double high) => low + (high - low) * random.NextDouble();
        var (x, y, z) = (Of(0.03, 0.06), Of(0.03, 0.06), Of(0.01, 0.03));
        Vector3D[][] loops = random.Next(4) switch
        {
            0 => [Rectangle(-x / 2, -y / 2, x, y)],
            1 => [Rectangle(-x / 2, -y / 2, x, y), [.. Rectangle(-x / 4, -y / 4, x / 2, y / 2).Reverse()]],
            2 => [[new(-x / 2, -y / 2, 0), new(x / 2, -y / 2, 0), new(x / 2, -y / 6, 0), new(-x / 6, -y / 6, 0), new(-x / 6, y / 2, 0), new(-x / 2, y / 2, 0)]],
            _ => [[new(-x / 2, -y / 2, 0), new(x / 2, -y / 2, 0), new(0, y / 2, 0)]],
        };
        return new(loops, z, 12);
    }

    private static UnitQuaternion Turn(Random random)
    {
        var numbers = Enumerable.Range(0, 4).Select(_ => random.NextDouble() * 2 - 1).ToArray();
        var size = Math.Sqrt(numbers.Sum(number => number * number));
        return new(numbers[0] / size, numbers[1] / size, numbers[2] / size, numbers[3] / size);
    }

    private static Vector3D Way(UnitQuaternion turn, Vector3D world) => new UnitQuaternion(turn.W, -turn.X, -turn.Y, -turn.Z) * world;

    // A part falls on another one that is fixed, at a random place, with a random turn and a random speed. In the falls 8 and 146, a corner comes in from the
    // side of a face. More falls of this form (3000) went in by at most 1.6 um.
    [Theory]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(23)]
    [InlineData(31)]
    [InlineData(71)]
    [InlineData(134)]
    [InlineData(144)]
    [InlineData(146)]
    [InlineData(185)]
    public void A_Part_That_Falls_On_Another_One_Never_Goes_Into_It(int seed)
    {
        var random = new Random(seed);
        var (still, falls) = (Part(random), Part(random));
        var (one, two) = (Turn(random), Turn(random));
        var place = new Vector3D(random.NextDouble() * 0.03 - 0.015, random.NextDouble() * 0.03 - 0.015, 0);

        // It starts 2 mm over the other one, or higher.
        var up = still.Places.Max(at => (one * at).Z) - falls.Places.Min(at => (two * at).Z) + 0.002;
        var mass = Solid(0.1, new(0.05, 0.05, 0.02));
        var step = new SolidStep([new(Alone(mass, default, one), false), new(Alone(mass, place + new Vector3D(0, 0, up), two), true)],
            [new(new(0, 0), still.Shape), new(new(1, 0), falls.Shape)], [new(1, 0, 0.4, ValueState.Standard, 0)], []);
        double[] speeds = [random.NextDouble() - 0.5, random.NextDouble() - 0.5, -random.NextDouble(), .. Enumerable.Range(0, 3).Select(_ => random.NextDouble() * 10 - 5)];
        var (state, touches) = (step.Start([[], []], [[], speeds]), false);
        for (var i = 1; i <= 120; i++)
        {
            var pieces = step.Next(state, 0.001 * i, out var fault);
            Assert.True(pieces is not null, $"no motion after {state.Time} s: {fault}");
            state = pieces[^1].End;
            touches |= pieces.Any(piece => piece.IsFast);
            var body = state.Groups[1].Base;
            Assert.InRange(falls.Places.Max(at => still.Depth(Way(one, body.Position + body.Turn * at))), double.NegativeInfinity, 5e-6);
            Assert.InRange(still.Places.Max(at => falls.Depth(Way(body.Turn, one * at - body.Position))), double.NegativeInfinity, 5e-6);
        }
        Assert.True(touches);
    }
}
