namespace Design.Mechanics.Solid;

// The material of one brick, or one piece of it when a gap goes through the brick. Each piece has its own copy of the brick. Filled: the part of the brick that
// it fills. Weights: see CutCell, or null for a whole brick. Faces: its part of the surface of the solid. OnSides: its material on the six sides of the brick, x low, x high, then y, then z.
internal sealed record Piece(int Brick, double Filled, double[]? Weights, List<(Vector3D[] Corners, Vector3D Outward)> Faces, List<Vector3D[]>[] OnSides)
{
    // A piece that fills all of its brick but this part is a whole brick: the rest is the rounding.
    private const double Whole = 1e-11;

    // Material that touches no other brick and that fills less than this part of its brick is left out. The rounding of a corner beside a line of the grid makes such pieces.
    private const double Dust = 1e-9;

    // The blocks of a solid, cut by each brick and put together where they touch by an area. Bricks go up, and the pieces of one brick follow each other.
    public static List<Piece> Of(IEnumerable<Block> blocks, double[][] lines, double near)
    {
        var directions = new Vector3D[] { new(1, 0, 0), new(0, 1, 0), new(0, 0, 1) };
        var cuts = new SortedDictionary<int, List<Block>>();
        foreach (var block in blocks)
        {
            if (directions.Zip(lines).Any(one => block.Corners.Any(corner => corner.Dot(one.First) < one.Second[0] - near || corner.Dot(one.First) > one.Second[^1] + near)))
                throw new ArgumentException("The lines of the grid go around the whole solid.");
            Cut(block, 2, 0);
        }
        // The walls that the blocks share, in each brick and on each of its sides.
        var walls = cuts.SelectMany(cut => cut.Value.SelectMany(block => WallsOf(cut.Key, block)).Select(wall => (Brick: cut.Key, wall.Wall, wall.Side))).ToLookup(wall => wall);
        return [.. cuts.SelectMany(cut => OfBrick(cut.Key, cut.Value))];

        // Side: the side of the brick that the wall lies on, or -1.
        IEnumerable<(int Wall, int Side)> WallsOf(int brick, Block block)
        {
            var (from, to) = Ends(brick);
            return block.Faces.Where(face => face.Wall >= 0 && block.CornersOf(face) is var corners && CutCell.Area(corners) > SmallestArea(to - from, near))
                .Select(face => (face.Wall, Enumerable.Range(0, 6).FirstOrDefault(side => IsOnSide(block.CornersOf(face), side, from, to), -1)));
        }

        // The block on the other side of a shared wall can be so thin in this brick that it left. The wall is then the surface of the solid.
        bool IsSurface(int brick, Block block, BlockFace face)
        {
            if (face.Wall < 0)
                return face.Wall == Block.Surface;
            var (from, to) = Ends(brick);
            var side = Enumerable.Range(0, 6).FirstOrDefault(side => IsOnSide(block.CornersOf(face), side, from, to), -1);
            int[] steps = [1, lines[0].Length - 1, (lines[0].Length - 1) * (lines[1].Length - 1)];
            return walls[(brick, face.Wall, side)].Count() < 2 && !(side >= 0 && walls[(brick + (side % 2 == 0 ? -1 : 1) * steps[side / 2], face.Wall, side ^ 1)].Any());
        }

        bool IsOnSide(Vector3D[] corners, int side, Vector3D from, Vector3D to)
            => (side % 2 == 0 ? from : to).Dot(directions[side / 2]) is var limit && corners.All(corner => Math.Abs(corner.Dot(directions[side / 2]) - limit) <= 2 * near);

        (Vector3D From, Vector3D To) Ends(int brick)
        {
            var (x, y) = (lines[0].Length - 1, lines[1].Length - 1);
            int[] place = [brick % x, brick / x % y, brick / x / y];
            return (new(lines[0][place[0]], lines[1][place[1]], lines[2][place[2]]), new(lines[0][place[0] + 1], lines[1][place[1] + 1], lines[2][place[2] + 1]));
        }

        // Between the lines of z first, then of y, then of x.
        void Cut(Block block, int direction, int brick)
        {
            var along = lines[direction];
            var (low, high) = (block.Corners.Min(corner => corner.Dot(directions[direction])), block.Corners.Max(corner => corner.Dot(directions[direction])));
            for (var strip = 0; strip + 1 < along.Length; strip++)
                if (along[strip] < high && along[strip + 1] > low
                    && block.Below(directions[direction], along[strip + 1], near)?.Below(-directions[direction], -along[strip], near) is { } inside)
                {
                    var number = brick * (along.Length - 1) + strip;
                    if (direction > 0)
                        Cut(inside, direction - 1, number);
                    else if (cuts.TryGetValue(number, out var its))
                        its.Add(inside);
                    else
                        cuts[number] = [inside];
                }
        }

        IEnumerable<Piece> OfBrick(int brick, List<Block> its)
        {
            var (from, to) = Ends(brick);
            var size = to - from;
            var smallest = SmallestArea(size, near);

            // Two blocks are one piece where they share a wall by an area.
            var shared = its.Select(block => WallsOf(brick, block).Select(wall => wall.Wall).ToHashSet()).ToList();
            foreach (var group in Groups(its.Count, (one, other) => shared[one].Overlaps(shared[other])))
            {
                var blocks = group.ConvertAll(block => its[block]);
                var filled = blocks.SelectMany(block => block.Pyramids()).Sum(pyramid => pyramid.SixVolumes) / 6 / (size.X * size.Y * size.Z);
                var faces = blocks.SelectMany(block => block.Faces.Where(face => IsSurface(brick, block, face)).Select(face => (Corners: block.CornersOf(face), face.Outward)))
                    .Where(face => CutCell.Area(face.Corners) > smallest).ToList();
                var onSides = Enumerable.Range(0, 6).Select(side => blocks.SelectMany(block => block.Faces.Select(block.CornersOf)).Where(corners => IsOnSide(corners, side, from, to)).ToList()).ToArray();
                yield return new(brick, filled, filled >= 1 - Whole ? null : CutCell.Weights(blocks, from, size), faces, onSides);
            }
        }
    }

    // An area below this one is the rounding of an edge that only touches. A layer that is as thick as `near` and as wide as a hundredth of the brick is above it.
    private static double SmallestArea(Vector3D size, double near) => near * Math.Min(size.X, Math.Min(size.Y, size.Z)) / 100;

    // Two pieces of two bricks that touch by a side are one material where they share an area of this side. side: the one of the first piece, 1, 3 or 5.
    private bool Touches(Piece other, int side, double smallest)
    {
        var direction = side == 1 ? new Vector3D(1, 0, 0) : side == 3 ? new Vector3D(0, 1, 0) : new Vector3D(0, 0, 1);
        return OnSides[side].Exists(one => other.OnSides[side - 1].Exists(another => CutCell.SharedArea(one, another, direction) > smallest));
    }

    // For each piece, the pieces of the other bricks that it touches by an area. Pieces that fill almost nothing and touch nothing else leave the list.
    public static List<int>[] Links(List<Piece> pieces, double[][] lines, double near)
    {
        for (; ; )
        {
            var ofBrick = Enumerable.Range(0, pieces.Count).ToLookup(piece => pieces[piece].Brick);
            var links = Array.ConvertAll([.. pieces], _ => new List<int>());
            int[] bricks = [.. lines.Select(line => line.Length - 1)], steps = [1, bricks[0], bricks[0] * bricks[1]];
            for (var piece = 0; piece < pieces.Count; piece++)
            {
                var brick = pieces[piece].Brick;
                int[] place = [brick % bricks[0], brick / bricks[0] % bricks[1], brick / steps[2]];
                var smallest = SmallestArea(new(Size(0), Size(1), Size(2)), near);
                for (var direction = 0; direction < 3; direction++)
                    foreach (var other in place[direction] + 1 < bricks[direction] ? ofBrick[brick + steps[direction]] : [])
                        if (pieces[piece].Touches(pieces[other], 2 * direction + 1, smallest))
                        {
                            links[piece].Add(other);
                            links[other].Add(piece);
                        }
                double Size(int direction) => lines[direction][place[direction] + 1] - lines[direction][place[direction]];
            }
            var dust = Groups(pieces.Count, links).Where(group => group.Sum(piece => pieces[piece].Filled) < Dust).SelectMany(group => group).ToHashSet();
            if (dust.Count == 0)
                return links;
            if (dust.Count == pieces.Count)
                throw new ArgumentException("The solid is too small for the bricks of the grid.");
            var kept = pieces.Where((_, piece) => !dust.Contains(piece)).ToList();
            pieces.Clear();
            pieces.AddRange(kept);
        }
    }

    // The numbers from 0 to count - 1 in groups. A row of pairs goes from each number of a group to each other one. The first number of each group goes up.
    private static List<List<int>> Groups(int count, Func<int, int, bool> isPair)
        => Groups(count, [.. Enumerable.Range(0, count).Select(one => Enumerable.Range(0, count).Where(other => other != one && isPair(one, other)).ToList())]);

    private static List<List<int>> Groups(int count, List<int>[] links) => Groups(Enumerable.Range(0, count), links);

    public static List<List<int>> Groups(IEnumerable<int> numbers, List<int>[] links)
    {
        var left = numbers.ToHashSet();
        var groups = new List<List<int>>();
        foreach (var number in numbers)
        {
            if (!left.Remove(number))
                continue;
            var group = new List<int> { number };
            for (var next = 0; next < group.Count; next++)
                group.AddRange(links[group[next]].Where(left.Remove));
            groups.Add(group);
        }
        return groups;
    }
}
