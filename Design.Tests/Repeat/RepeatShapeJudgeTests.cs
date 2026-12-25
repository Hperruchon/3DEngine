using Design.Core;
using Design.Core.Commands;
using Design.Core.ShapeSteps;
using Design.Kernel;

namespace Design.Tests.Repeat;

// ADR-0606 (row B6.2, TASK-1209): a second calculation judges the ribs on random plates. A plate gets random blocks: one that crosses the face is an
// opening of the face, and one above the face is a bridge. The judge knows the numbers of the blocks only, so it calculates each piece, the volume
// and the refusal with no polygon. It also compares each face that the row does not touch.
public sealed class RepeatShapeJudgeTests
{
    private sealed record Block(Rational X0, Rational X1, Rational Y0, Rational Y1, Rational Z0, Rational Z1)
    {
        public Rational Volume => (X1 - X0) * (Y1 - Y0) * (Z1 - Z0);

        public KernelSolid Solid(Guid feature)
            => KernelSolid.Box(feature, X1 - X0, Y1 - Y0, Z1 - Z0).Translate(new((X0 + X1) / 2, (Y0 + Y1) / 2, (Z0 + Z1) / 2));
    }

    [Theory]
    [InlineData(5, 9)]
    public void The_Ribs_Agree_With_A_Second_Calculation(int seed, int count)
    {
        var random = new Random(seed);
        var words = new Dictionary<string, int>();
        for (var i = 0; i < count; i++)
        {
            var word = Judged(random, $"seed {seed}, case {i}");
            words[word] = words.GetValueOrDefault(word) + 1;
        }

        // Each kind of answer occurs, so the agreement says something about each of them.
        Assert.Equal(["cut", "none", "not whole", "whole"], words.Keys.Order(StringComparer.Ordinal));
    }

    private static string Judged(Random random, string name)
    {
        // The judge has each number as a fraction of ten. The command has the double next to it, so each exact limit also has its rounding.
        Rational Tenths(int from, int to) => new(random.Next(from, to), 10);
        var (length, across) = (Tenths(40, 500), Tenths(40, 250));
        var (w, top, wish, m) = (Tenths(5, 20), Tenths(2, 20), Tenths(21, 90), Tenths(0, 30));
        var (low, high, free) = (Tenths(0, 2) * 7, Tenths(0, 2) * 13, random.Next(4) == 0 ? 0 : Tenths(0, 20));
        var plate = new Block(0, length, 0, across, -(random.Next(8) == 0 ? top / 10 : Tenths(3, 40)), 0);
        List<Block> openings = [], bridges = [];
        for (var k = random.Next(4); k > 0; k--)
        {
            // A bridge is at the height of the ribs, or it is higher or lower. An opening can go over one edge of the plate. It takes no corner of
            // the plate, because the face then has a sloped edge in its hull, and RepeatLayoutTests judges these.
            var (x, y) = (Tenths(-20, 480), Tenths(-20, 230));
            var bridge = random.Next(3) == 0;
            var under = bridge ? random.Next(3) switch { 0 => top, 1 => top + Tenths(1, 5), _ => top / 2 } : -Tenths(1, 60);
            var block = new Block(x, x + Tenths(5, 80), y, y + Tenths(5, 80), under, top + Tenths(6, 30));
            var corner = new[] { block.X0 <= 0, block.X1 >= length, block.Y0 <= 0, block.Y1 >= across }.Count(edge => edge) > 1;
            var beside = block.X0 == length || block.X1 == Rational.Zero || block.Y0 == across || block.Y1 == Rational.Zero;
            if ((bridge || !corner) && !beside && openings.Concat(bridges).All(other => block.X1 < other.X0 || other.X1 < block.X0 || block.Y1 < other.Y0 || other.Y1 < block.Y0))
                (bridge ? bridges : openings).Add(block);
        }

        // The second calculation: the starts of the ribs, the free pieces between the openings, and the bridges that a piece meets.
        var room = length - (2 * m) - w;
        if (room.Sign < 0)
            return "none";
        var steps = 0;
        while ((steps + new Rational(1, 2)) * wish <= room)
            steps++;
        if (steps > 0 && room / steps <= w)
            steps--;
        List<Block> pieces = [];
        for (var k = 0; k <= steps; k++)
        {
            var start = steps == 0 ? (length - w) / 2 : m + (room * k / steps);
            var from = low;
            foreach (var hole in openings.Where(hole => hole.X0 < length && hole.X1 > 0 && hole.Y0 < across && hole.Y1 > 0 && hole.X0 - free < start + w && start < hole.X1 + free).OrderBy(hole => hole.Y0))
            {
                Keep(start, from, hole.Y0 - free);
                from = from > hole.Y1 + free ? from : hole.Y1 + free;
            }

            Keep(start, from, across - high);
        }

        void Keep(Rational start, Rational from, Rational to)
        {
            to = to < across - high ? to : across - high;
            if (to - from >= 2 * w)
                pieces.Add(new(start, start + w, from, to, 0, top));
        }

        var meets = bridges.Any(bridge => bridge.Z0 <= top && pieces.Any(piece => piece.X0 < bridge.X1 && bridge.X0 < piece.X1 && piece.Y0 < bridge.Y1 && bridge.Y0 < piece.Y1));

        // A block touches a piece when no gap is between them. Without a common surface, they touch at an edge or a corner only.
        var contacts = openings.Concat(bridges).SelectMany(block => pieces.Select(piece => (
            X: Least(block.X1, piece.X1) - Most(block.X0, piece.X0), Y: Least(block.Y1, piece.Y1) - Most(block.Y0, piece.Y0), Z: top - Most(block.Z0, 0))))
            .Where(common => common.X.Sign >= 0 && common.Y.Sign >= 0 && common.Z.Sign >= 0).ToList();
        var pinched = contacts.Any(common => common.X.Sign + common.Y.Sign + common.Z.Sign < 2);
        var expected = pieces.Count == 0 ? DiagnosticCodes.RepeatNoRoom : meets || pinched || -plate.Z0 <= Least(top / 8, new(1, 10)) ? DiagnosticCodes.RepeatNotWhole : null;
        static Rational Least(Rational a, Rational b) => a < b ? a : b;
        static Rational Most(Rational a, Rational b) => a > b ? a : b;

        // The ribs of the engine, on the plate as it is or turned with rounded axes.
        var (feature, turned) = (Guid.NewGuid(), random.Next(3) == 0);
        var body = openings.Concat(bridges).Aggregate(plate.Solid(feature), (solid, block) => PlanarBoolean.Union(solid, block.Solid(Guid.NewGuid()))!);
        if (turned)
            body = body.Rotate(Vector3R.FromDoubles(-20 / 30.0, 20 / 30.0, 10 / 30.0), Vector3R.FromDoubles(4 / 30.0, -10 / 30.0, 28 / 30.0), Vector3R.FromDoubles(22 / 30.0, 20 / 30.0, 4 / 30.0));
        var command = new RepeatShapeCommand
        {
            CommandId = Guid.NewGuid(), BodyId = feature, FeatureId = feature, Element = "+z", Shape = "rib", Width = w.ToDouble(), Height = top.ToDouble(),
            DirectionX = turned ? -2 : 1, DirectionY = turned ? 2 : 0, DirectionZ = turned ? 1 : 0, Pitch = wish.ToDouble(), Margin = m.ToDouble(), MarginLow = low.ToDouble(), MarginHigh = high.ToDouble(), Clearance = free.ToDouble(),
        };
        var (ribs, code, _) = RaisedRibs.Of(command, body);
        var result = ribs is null ? null : PlanarBoolean.Union(body, ribs.Kernel);
        code ??= ribs!.Fault(body, result)?.Code;
        Assert.True(expected == code, $"{name}: the judge says {expected ?? "accepted"}, and the engine says {code ?? "accepted"}");
        if (code is not null)
            return code == DiagnosticCodes.RepeatNoRoom ? "none" : "not whole";

        Assert.True(pieces.Count == ribs!.Copies.Sum(copy => copy.Pieces.Count), $"{name}: the judge has {pieces.Count} pieces, and the engine has not");
        var volume = pieces.Aggregate(Rational.Zero, (sum, piece) => sum + piece.Volume);
        var added = result!.Volume() - body.Volume();
        Same(volume.ToDouble(), added.ToDouble(), "volume");

        // Each face of the body keeps its area, and the face of the row loses the feet of the ribs. A rib that touches a block covers
        // a part of its side, and that side is not compared.
        var (before, after) = (Areas(body), Areas(result));
        foreach (var (tag, area) in before.Where(face => contacts.Count == 0 || face.Key.Feature == feature))
        {
            var ribbed = tag == new FaceTag(feature, "+z");
            Same(ribbed ? area - (volume / top).ToDouble() : area, after.GetValueOrDefault(tag), $"{tag}");
        }

        // The four sides of each piece are new, and a common surface goes away two times. A slit beside a wall would keep it.
        var sides = pieces.Aggregate(Rational.Zero, (sum, piece) => sum + (2 * top * (w + piece.Y1 - piece.Y0)));
        var common = contacts.Aggregate(Rational.Zero, (sum, side) => sum + (2 * side.Z * (side.X + side.Y)));
        Same(before.Values.Sum() + (sides - common).ToDouble(), after.Values.Sum(), "area");
        return ribs.CutWarning(feature) is null ? "whole" : "cut";

        void Same(double wanted, double found, string what)
            => Assert.True(Math.Abs(wanted - found) < 1e-6, $"{name}: {what} {wanted} and {found}");
    }

    private static Dictionary<FaceTag, double> Areas(KernelSolid solid)
        => solid.Polygons.GroupBy(piece => piece.Tag).ToDictionary(face => face.Key, face => face.Sum(piece =>
        {
            var sum = piece.Vertices.Select((a, i) => a.Cross(piece.Vertices[(i + 1) % piece.Vertices.Count])).Aggregate((a, b) => a + b);
            return Math.Sqrt(sum.Dot(sum).ToDouble()) / 2;
        }));
}
