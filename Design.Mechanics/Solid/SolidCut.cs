namespace Design.Mechanics.Solid;

// The material of a closed solid in each brick of a grid, as blocks with no hollow (docs/design/sheets/resistance.md, section B3). The planes of the triangles in a brick cut the
// brick, one after the other, until no triangle is inside a block. The material is behind the triangle that cut last, thus such a block is full or empty. A brick with no triangle
// is full or empty like the brick beside it.
internal sealed class SolidCut
{
    // Of the surface of each flat face and of the volume, the cuts can lose or add this part of all the surface or volume (choice). The rounding is far below it.
    public const double LargestLoss = 1e-6;

    // Each cut in a cut takes one flat face from the brick, so a brick has at most as many of them as faces. This many keep the program inside its stack (choice, ADR-0406).
    private const int MostCuts = 300;

    private static readonly Vector3D[] Directions = [new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)];

    private readonly ClosedSolid solid;
    private readonly double[][] lines;
    private readonly double near;

    // The area of each flat face that the blocks have, and the area of the triangles with material on their two sides, or with none.
    private readonly double[] areas;
    private double wrongArea;
    private bool isLost;

    // A flat piece of the surface: its corners in their order, and its flat face.
    private readonly record struct Flat(Vector3D[] Corners, int Face);

    // A flat piece of the surface on a side of a block. IsBehind: the block is on the side of the material.
    private readonly record struct Skin(Vector3D[] Corners, int Face, bool IsBehind);

    // One full block, and the surface on it.
    internal sealed record Full(Block Block, List<(Vector3D[] Corners, Vector3D Outward)> Surface);

    // For each brick with material, its blocks. A brick that the surface does not touch has one block.
    public SortedDictionary<int, List<Full>> Bricks { get; } = [];

    // A face is so near to a line of the grid that the cuts lose it, or add a piece.
    public bool IsLost { get; }

    // One brick has so many flat faces, one after the other, that the cuts stop. The blocks then say nothing.
    public bool IsStopped { get; private set; }

    // The surface goes through itself, or two pieces of it are on each other, thus nobody knows where the material is.
    public bool IsCrossed { get; }

    public SolidCut(ClosedSolid solid, double[][] lines, double near, CancellationToken stop)
    {
        (this.solid, this.lines, this.near, areas) = (solid, lines, near, new double[solid.Faces.Count]);
        for (var direction = 0; direction < 3; direction++)
            if (solid.Least.Dot(Directions[direction]) < lines[direction][0] - near || solid.Most.Dot(Directions[direction]) > lines[direction][^1] + near)
                throw new ArgumentException("The lines of the grid go around the whole solid.");

        var flats = new SortedDictionary<int, List<Flat>>();
        for (var triangle = 0; triangle < solid.Triangles.Count; triangle++)
        {
            stop.ThrowIfCancellationRequested();
            Share(new(solid.Triangles[triangle], solid.FaceOf[triangle]), 2, 0, flats);
        }
        var isKnown = new bool[lines.Aggregate(1, (count, along) => count * (along.Length - 1))];
        foreach (var (brick, its) in flats)
        {
            stop.ThrowIfCancellationRequested();
            var (from, to) = SidesOf(brick);
            var blocks = new List<Full>();
            var walls = 0;
            isKnown[brick] = Cut(Box(from, to), its, [], null, SmallestArea(to - from), 0, blocks, ref walls);
            if (blocks.Count > 0)
                Bricks[brick] = blocks;
        }
        Fill(isKnown);

        var all = solid.Triangles.Sum(CutCell.Area);
        var ofFaces = new double[solid.Faces.Count];
        for (var triangle = 0; triangle < solid.Triangles.Count; triangle++)
            ofFaces[solid.FaceOf[triangle]] += CutCell.Area(solid.Triangles[triangle]);
        IsCrossed = wrongArea > LargestLoss * all;
        IsLost = isLost || ofFaces.Zip(areas).Any(pair => !(Math.Abs(pair.First - pair.Second) <= LargestLoss * all));
    }

    private (Vector3D From, Vector3D To) SidesOf(int brick)
    {
        var (x, y) = (lines[0].Length - 1, lines[1].Length - 1);
        var (i, j, k) = (brick % x, brick / x % y, brick / x / y);
        return (new(lines[0][i], lines[1][j], lines[2][k]), new(lines[0][i + 1], lines[1][j + 1], lines[2][k + 1]));
    }

    // A piece of the surface with less area than this is the rounding of an edge that a plane only touches.
    private double SmallestArea(Vector3D size) => 10 * near * Math.Min(size.X, Math.Min(size.Y, size.Z));

    // Gives the pieces of a triangle to the bricks, between the lines of z first, then of y, then of x. A piece on a line goes to the bricks on the two sides.
    private void Share(Flat flat, int direction, int brick, SortedDictionary<int, List<Flat>> flats)
    {
        var along = lines[direction];
        var (low, high) = (flat.Corners.Min(corner => corner.Dot(Directions[direction])), flat.Corners.Max(corner => corner.Dot(Directions[direction])));
        for (var strip = 0; strip + 1 < along.Length; strip++)
            if (along[strip] <= high + near && along[strip + 1] >= low - near
                && PartBelow(flat.Corners, Directions[direction], along[strip + 1]) is { } below && PartBelow(below, -Directions[direction], -along[strip]) is { } inside)
            {
                var number = brick * (along.Length - 1) + strip;
                if (direction > 0)
                    Share(flat with { Corners = inside }, direction - 1, number, flats);
                else if (flats.TryGetValue(number, out var its))
                    its.Add(flat with { Corners = inside });
                else
                    flats[number] = [flat with { Corners = inside }];
            }
    }

    // The part of a flat piece where the direction gives less than the limit, the whole piece when it is on this plane, or null.
    private Vector3D[]? PartBelow(Vector3D[] corners, Vector3D direction, double limit)
    {
        var over = Array.ConvertAll(corners, corner => corner.Dot(direction) - limit);
        if (over.All(distance => distance <= near))
            return corners.Length > 0 && (over.Any(distance => distance < -near) || over.All(distance => distance >= -near)) ? corners : null;
        if (over.All(distance => distance >= -near))
            return null;
        var part = new List<Vector3D>();
        for (var at = 0; at < corners.Length; at++)
        {
            var after = (at + 1) % corners.Length;
            if (over[at] <= near)
                part.Add(corners[at]);
            if (over[at] > near && over[after] < -near || over[at] < -near && over[after] > near)
                // The same edge from its two ends gives the same corner.
                part.Add(IsBefore(corners[at], corners[after]) ? corners[at] + (corners[after] - corners[at]) * (over[at] / (over[at] - over[after]))
                    : corners[after] + (corners[at] - corners[after]) * (over[after] / (over[after] - over[at])));
        }
        return part.Count < 3 ? null : [.. part];
    }

    private static bool IsBefore(Vector3D one, Vector3D other) => (one.X, one.Y, one.Z).CompareTo((other.X, other.Y, other.Z)) < 0;

    private static Block Box(Vector3D from, Vector3D to)
    {
        Vector3D[] corners = [.. Enumerable.Range(0, 8).Select(corner => new Vector3D((corner & 1) == 0 ? from.X : to.X, (corner & 2) == 0 ? from.Y : to.Y, (corner & 4) == 0 ? from.Z : to.Z))];
        return new(corners, [new([0, 4, 6, 2], -Directions[0], Block.Cut), new([1, 3, 7, 5], Directions[0], Block.Cut), new([0, 1, 5, 4], -Directions[1], Block.Cut),
            new([2, 6, 7, 3], Directions[1], Block.Cut), new([0, 2, 3, 1], -Directions[2], Block.Cut), new([4, 5, 7, 6], Directions[2], Block.Cut)]);
    }

    // The largest piece of the surface cuts the block with its plane, and each half has the pieces on its side. isFull: what the last cut says about this block, or null
    // when nothing cut. False when no piece is large enough to say it.
    private bool Cut(Block block, List<Flat> flats, List<Skin> skins, bool? isFull, double smallest, int cuts, List<Full> blocks, ref int walls)
    {
        IsStopped |= cuts > MostCuts;
        if (IsStopped)
            return true;
        var largest = -1;
        var area = smallest;
        for (var flat = 0; flat < flats.Count; flat++)
            if (CutCell.Area(flats[flat].Corners) is var its && its > area)
                (largest, area) = (flat, its);
        if (largest < 0)
        {
            // A piece of the surface that is too small to cut is still here, so the last cut can speak for that small part only. The larger skins then say which side this is.
            if (flats.Count > 0 && skins.Sum(skin => skin.IsBehind ? CutCell.Area(skin.Corners) : -CutCell.Area(skin.Corners)) is not 0 and var side)
                isFull = side > 0;
            foreach (var skin in skins)
                if (skin.IsBehind == isFull)
                    areas[skin.Face] += skin.IsBehind ? CutCell.Area(skin.Corners) : 0;
                else
                    wrongArea += CutCell.Area(skin.Corners);
            if (isFull == true)
                blocks.Add(new(block, [.. skins.Where(skin => skin.IsBehind && CutCell.Area(skin.Corners) > smallest / 1000).Select(skin => (skin.Corners, solid.Faces[skin.Face].Outward))]));
            return isFull is not null;
        }

        var (outward, limit) = solid.Faces[flats[largest].Face];
        var wall = walls++;
        var behind = block.Below(outward, limit, near, wall, ref isLost);
        var before = block.Below(-outward, -limit, near, wall, ref isLost);
        var (flatsBehind, flatsBefore, skinsBehind, skinsBefore) = (new List<Flat>(), new List<Flat>(), new List<Skin>(), new List<Skin>());
        foreach (var flat in flats)
            // A corner of a small triangle can be farther than near from the plane of its own face. The face is cut now, thus it leaves the pieces in each case.
            if (flat.Face == flats[largest].Face || flat.Corners.All(corner => Math.Abs(corner.Dot(outward) - limit) <= near))
            {
                var isSame = solid.Faces[flat.Face].Outward.Dot(outward) > 0;
                skinsBehind.Add(new(flat.Corners, flat.Face, isSame));
                skinsBefore.Add(new(flat.Corners, flat.Face, !isSame));
            }
            else
            {
                if (PartBelow(flat.Corners, outward, limit) is { } low)
                    flatsBehind.Add(flat with { Corners = low });
                if (PartBelow(flat.Corners, -outward, -limit) is { } high)
                    flatsBefore.Add(flat with { Corners = high });
            }
        foreach (var skin in skins)
            if (behind is null || before is null)
                (behind is null ? skinsBefore : skinsBehind).Add(skin);
            else if (skin.Corners.Any(corner => Math.Abs(corner.Dot(outward) - limit) > near))
            {
                if (PartBelow(skin.Corners, outward, limit) is { } low)
                    skinsBehind.Add(skin with { Corners = low });
                if (PartBelow(skin.Corners, -outward, -limit) is { } high)
                    skinsBefore.Add(skin with { Corners = high });
            }
        if (behind is not null)
            Cut(behind, flatsBehind, skinsBehind, true, smallest, cuts + 1, blocks, ref walls);
        if (before is not null)
            Cut(before, flatsBefore, skinsBefore, false, smallest, cuts + 1, blocks, ref walls);
        return true;
    }

    // Goes from each brick that the surface touches to the bricks beside it that it does not touch, and on from there.
    private void Fill(bool[] isKnown)
    {
        int[] counts = [.. lines.Select(along => along.Length - 1)], steps = [1, counts[0], counts[0] * counts[1]];
        var next = new Queue<int>(Enumerable.Range(0, isKnown.Length).Where(brick => isKnown[brick]));
        while (next.TryDequeue(out var brick))
        {
            int[] place = [brick % counts[0], brick / counts[0] % counts[1], brick / steps[2]];
            var (from, to) = SidesOf(brick);
            double[] size = [to.X - from.X, to.Y - from.Y, to.Z - from.Z];
            for (var side = 0; side < 6; side++)
            {
                var direction = side / 2;
                var beside = brick + (side % 2 == 0 ? -steps[direction] : steps[direction]);
                if (side % 2 == 0 ? place[direction] == 0 : place[direction] == counts[direction] - 1)
                    continue;
                if (isKnown[beside])
                    continue;
                isKnown[beside] = true;
                next.Enqueue(beside);
                if (!Bricks.TryGetValue(brick, out var blocks))
                    continue;
                // No piece of the surface is on this side, thus the material covers all of it or nothing.
                var part = blocks.Sum(block => block.Block.OnSide(Directions[direction], (side % 2 == 0 ? from : to).Dot(Directions[direction]), near).Sum(CutCell.Area))
                    / (size[(direction + 1) % 3] * size[(direction + 2) % 3]);
                isLost |= part > LargestLoss && part < 1 - LargestLoss;
                if (part > 0.5)
                    Bricks[beside] = [new(SidesOf(beside) is var (a, b) ? Box(a, b) : null!, [])];
            }
        }
    }
}
