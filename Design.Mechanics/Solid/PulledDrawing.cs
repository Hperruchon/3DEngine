namespace Design.Mechanics.Solid;

// A closed drawing that is pulled along the direction across it, as a solid (docs/design/sheets/resistance.md, section B3). Its place in the part can have any
// turn. A point of the drawing is u along AlongU and v along AlongV, in mm. A loop inside another one is a hole. A round side is many straight sides.
public sealed class PulledDrawing
{
    private const double LargestTurnError = 1e-12;

    private readonly Vector3D origin;
    private readonly Vector3D alongU;
    private readonly Vector3D alongV;
    private readonly double length;
    private readonly List<(double U, double V)[]> loops;

    // The solid goes from the drawing to lengthMm along AlongU x AlongV. The two directions have the length 1 and a right angle.
    public PulledDrawing(IEnumerable<IEnumerable<(double U, double V)>> loops, double lengthMm, Vector3D origin, Vector3D alongU, Vector3D alongV)
    {
        (this.loops, length, this.origin, this.alongU, this.alongV) = ([.. loops.Select(loop => loop.ToArray())], lengthMm, origin, alongU, alongV);
        if (this.loops.Count == 0 || this.loops.Any(loop => loop.Length < 3 || !loop.All(point => double.IsFinite(point.U) && double.IsFinite(point.V))))
            throw new ArgumentException("A drawing has one loop or more, and each loop has three points or more.", nameof(loops));
        if (!(length > 0 && double.IsFinite(length)))
            throw new ArgumentOutOfRangeException(nameof(lengthMm), "The length of a solid is above 0.");
        if (!(Math.Abs(alongU.Length() - 1) <= LargestTurnError && Math.Abs(alongV.Length() - 1) <= LargestTurnError && Math.Abs(alongU.Dot(alongV)) <= LargestTurnError))
            throw new ArgumentException("The two directions of a drawing have the length 1 and a right angle.", nameof(alongU));
    }

    // The solid as blocks with no hollow. The drawing is cut along v at each of its points: between two cuts, its sides go in pairs, and each pair is a block with
    // four sides or three. Two blocks that touch share walls of the same size and the same number. Two places nearer than `near` are one place.
    internal List<Block> Blocks(double near)
    {
        var cuts = Merged(loops.SelectMany(loop => loop).Select(point => point.U), near);
        double Cut(double u) => cuts[Nearest(cuts, u)];
        var sides = loops.SelectMany(loop => loop.Select((point, at) => (From: point, To: loop[(at + 1) % loop.Length])))
            .Select(side => side.From.U <= side.To.U ? side : (From: side.To, To: side.From))
            .Select(side => (From: (U: Cut(side.From.U), side.From.V), To: (U: Cut(side.To.U), side.To.V))).Where(side => side.From.U < side.To.U).ToList();

        // Left and Right: the two sides of the block at the cut before it and after it.
        var pairs = new List<(int Strip, (double Low, double High) Left, (double Low, double High) Right, Vector3D Down, Vector3D Up)>();
        for (var strip = 0; strip + 1 < cuts.Count; strip++)
        {
            var (from, to) = (cuts[strip], cuts[strip + 1]);
            var its = sides.Where(side => side.From.U <= from && side.To.U >= to).Select(side => (Left: At(side, from), Right: At(side, to), Outward: Across(side)))
                .OrderBy(side => side.Left + side.Right).ToList();
            // Two sides at one place hold no material between them, and they let the material on their two sides be one.
            for (var side = 0; side + 1 < its.Count;)
                if (Math.Abs(its[side].Left - its[side + 1].Left) <= near && Math.Abs(its[side].Right - its[side + 1].Right) <= near)
                {
                    its.RemoveRange(side, 2);
                    side = Math.Max(0, side - 1);
                }
                else
                    side++;
            if (its.Zip(its.Skip(1)).Any(pair => pair.Second.Left < pair.First.Left - near || pair.Second.Right < pair.First.Right - near))
                throw new ArgumentException("Two sides of the drawing cross.");
            for (var side = 0; side < its.Count; side += 2)
                pairs.Add((strip, (its[side].Left, its[side + 1].Left), (its[side].Right, its[side + 1].Right), -its[side].Outward, its[side + 1].Outward));
        }
        if (pairs.Count == 0)
            throw new ArgumentException("The drawing holds no material.");

        // On each cut, the ends of the blocks of its two sides cut the walls in pieces. A piece with a block on each side is a shared wall.
        var walls = cuts.Select((_, cut) =>
        {
            var before = pairs.Where(pair => pair.Strip == cut - 1).Select(pair => pair.Right).ToList();
            var after = pairs.Where(pair => pair.Strip == cut).Select(pair => pair.Left).ToList();
            var ends = Merged(before.Concat(after).SelectMany(wall => new[] { wall.Low, wall.High }), near);
            return (Ends: ends, IsShared: Enumerable.Range(0, Math.Max(0, ends.Count - 1)).Select(piece => (ends[piece] + ends[piece + 1]) / 2)
                .Select(middle => before.Exists(wall => wall.Low < middle && middle < wall.High) && after.Exists(wall => wall.Low < middle && middle < wall.High)).ToList());
        }).ToList();
        var first = new int[cuts.Count + 1];
        for (var cut = 0; cut < cuts.Count; cut++)
            first[cut + 1] = first[cut] + walls[cut].Ends.Count;

        return [.. pairs.Select(pair =>
        {
            // The corners go round the block from the lower left one, with u to the right and v up. Wall: the shared wall of the side after the corner.
            var corners = new List<(double U, double V, Vector3D Outward, int Wall)>();
            var (low, high) = Wall(pair.Strip, pair.Left);
            var (lowRight, highRight) = Wall(pair.Strip + 1, pair.Right);
            corners.Add((cuts[pair.Strip], walls[pair.Strip].Ends[low], pair.Down, Block.Surface));
            for (var end = lowRight; end < highRight; end++)
                corners.Add((cuts[pair.Strip + 1], walls[pair.Strip + 1].Ends[end], alongU, SharedWall(pair.Strip + 1, end)));
            corners.Add((cuts[pair.Strip + 1], walls[pair.Strip + 1].Ends[highRight], pair.Up, Block.Surface));
            for (var end = high; end > low; end--)
                corners.Add((cuts[pair.Strip], walls[pair.Strip].Ends[end], -alongU, SharedWall(pair.Strip, end - 1)));
            return Pull(corners);
        })];

        (int Low, int High) Wall(int cut, (double Low, double High) wall) => (Nearest(walls[cut].Ends, wall.Low), Nearest(walls[cut].Ends, wall.High));
        int SharedWall(int cut, int piece) => walls[cut].IsShared[piece] ? first[cut] + piece : Block.Surface;
    }

    private Block Pull(List<(double U, double V, Vector3D Outward, int Wall)> corners)
    {
        var count = corners.Count;
        var along = alongU.Cross(alongV);
        var places = corners.Select(corner => origin + alongU * corner.U + alongV * corner.V).ToArray();
        var faces = corners.Select((corner, at) => new BlockFace([at, (at + 1) % count, count + (at + 1) % count, count + at], corner.Outward, corner.Wall))
            .Append(new([.. Enumerable.Range(0, count).Reverse()], -along, Block.Surface)).Append(new([.. Enumerable.Range(count, count)], along, Block.Surface));
        return new([.. places, .. places.Select(place => place + along * length)], [.. faces]);
    }

    private static double At(((double U, double V) From, (double U, double V) To) side, double u)
        => u == side.From.U ? side.From.V : u == side.To.U ? side.To.V : side.From.V + (side.To.V - side.From.V) * ((u - side.From.U) / (side.To.U - side.From.U));

    // The direction across a side, up along v, of length 1.
    private Vector3D Across(((double U, double V) From, (double U, double V) To) side) => (alongV * (side.To.U - side.From.U) - alongU * (side.To.V - side.From.V)).Unit();

    // The numbers from low to high, with one number for those that are nearer than `near` to the first one of their group.
    private static List<double> Merged(IEnumerable<double> numbers, double near)
    {
        var merged = new List<double>();
        foreach (var number in numbers.Order())
            if (merged.Count == 0 || number - merged[^1] > near)
                merged.Add(number);
        return merged;
    }

    private static int Nearest(List<double> numbers, double number)
    {
        var at = numbers.BinarySearch(number) is var found && found >= 0 ? found : ~found;
        return at == numbers.Count || at > 0 && number - numbers[at - 1] <= numbers[at] - number ? at - 1 : at;
    }
}
