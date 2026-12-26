namespace Design.Mechanics.Solid;

// The material of one brick, or one piece of it when a gap goes through the brick. Each piece has its own copy of the brick. Filled: the part of the brick that
// it fills. Weights: see CutCell, or null for a whole brick. Faces: its part of the surface of the solid. OnSides: its material on the six sides of the brick, x low, x high, then y, then z.
// Blocks: its material.
internal sealed record Piece(int Brick, double Filled, double[]? Weights, List<(Vector3D[] Corners, Vector3D Outward)> Faces, List<Vector3D[]>[] OnSides,
    List<Block> Blocks)
{
    private static readonly Vector3D[] Directions = [new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)];

    // A piece that fills all of its brick but this part is a whole brick: the rest is the rounding.
    private const double Whole = 1e-11;

    // Material that touches no other brick and that fills less than this part of its brick is left out. The rounding of a corner beside a line of the grid makes such pieces.
    private const double Dust = 1e-9;

    // The blocks of a cut solid, put together where they touch by an area. Bricks go up, and the pieces of one brick follow each other.
    public static List<Piece> Of(SolidCut cut, double[][] lines, double near) => [.. cut.Bricks.SelectMany(brick => OfBrick(brick.Key, brick.Value, lines, near))];

    private static IEnumerable<Piece> OfBrick(int brick, List<SolidCut.Full> its, double[][] lines, double near)
    {
        var (x, y) = (lines[0].Length - 1, lines[1].Length - 1);
        int[] place = [brick % x, brick / x % y, brick / x / y];
        var from = new Vector3D(lines[0][place[0]], lines[1][place[1]], lines[2][place[2]]);
        var to = new Vector3D(lines[0][place[0] + 1], lines[1][place[1] + 1], lines[2][place[2] + 1]);
        var size = to - from;
        var smallest = SmallestArea(size, near);
        foreach (var group in Groups(its.Count, SharedWalls(its, smallest)))
        {
            var blocks = group.ConvertAll(block => its[block].Block);
            var filled = blocks.Sum(block => block.VolumeMm3()) / (size.X * size.Y * size.Z);
            var onSides = Enumerable.Range(0, 6).Select(side => blocks.SelectMany(block => block.OnSide(Directions[side / 2], (side % 2 == 0 ? from : to).Dot(Directions[side / 2]), near)).ToList()).ToArray();
            yield return new(brick, filled, filled >= 1 - Whole ? null : CutCell.Weights(blocks, from, size), [.. group.SelectMany(block => its[block].Surface)], onSides, blocks);
        }
    }

    // Two blocks are one piece where they share a wall by an area.
    private static List<int>[] SharedWalls(List<SolidCut.Full> its, double smallest)
    {
        var links = Array.ConvertAll([.. its], _ => new List<int>());
        var walls = its.SelectMany((one, block) => one.Block.Faces.Where(face => face.Wall != Block.Cut).Select(face => (Block: block, Face: face))).GroupBy(one => one.Face.Wall);
        foreach (var wall in its.Count == 1 ? [] : walls.Select(faces => faces.ToList()))
            for (var one = 0; one < wall.Count; one++)
                for (var other = one + 1; other < wall.Count; other++)
                    if (wall[one].Face.Outward.Dot(wall[other].Face.Outward) < 0
                        && CutCell.SharedArea(its[wall[one].Block].Block.CornersOf(wall[one].Face), its[wall[other].Block].Block.CornersOf(wall[other].Face), wall[one].Face.Outward) > smallest)
                    {
                        links[wall[one].Block].Add(wall[other].Block);
                        links[wall[other].Block].Add(wall[one].Block);
                    }
        return links;
    }

    // An area below this one is the rounding of an edge that only touches. A layer that is as thick as `near` and as wide as a hundredth of the brick is above it.
    private static double SmallestArea(Vector3D size, double near) => near * Math.Min(size.X, Math.Min(size.Y, size.Z)) / 100;

    // Two pieces of two bricks that touch by a side are one material where they share an area of this side. side: the one of the first piece, 1, 3 or 5.
    private bool Touches(Piece other, int side, double smallest)
    {
        return OnSides[side].Exists(one => other.OnSides[side - 1].Exists(another => CutCell.SharedArea(one, another, Directions[side / 2]) > smallest));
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

    // The numbers in groups. A row of links goes from each number of a group to each other one. The first number of each group goes up.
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
