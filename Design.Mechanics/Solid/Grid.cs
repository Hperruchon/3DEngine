namespace Design.Mechanics.Solid;

// A small piece of the surface of a part: its brick or the copy of it, its place, the direction out of the material, of length 1, and its area. EndsOnLines: the place that it
// comes from covers each face of a brick fully or not at all, so a finer grid has the same place. False when nobody looked.
public readonly record struct SurfacePoint(int Brick, Vector3D PlaceMm, Vector3D Outward, double AreaMm2, bool EndsOnLines = false);

// A solid part as bricks between straight lines in its own frame (docs/design/sheets/resistance.md, section B3). A brick is full or empty, or a solid cuts it. Each
// brick has 27 nodes: its corners, the middles of its edges and faces, and its centre. A gap that goes through a brick gives one copy of the brick for each piece of the
// material. The first copy has the number of the brick, and the others come after the last brick. Two copies share their nodes when their material touches by an area, or
// when a row of such copies around the node goes from one to the other. So a node place can have more than one node, and two walls with a gap never pull on each other.
public sealed class Grid
{
    // Outside these lengths, the squares and the products of the solver can leave the range of the numbers.
    private const double ThinnestBrickMm = 1e-6;
    private const double FarthestLineMm = 1e6;

    // A point on the face of a brick can be outside it by the rounding of its place, as a part of the brick.
    private const double Outside = 1e-9;

    // How far inside a face its corners are looked at, as a part of the half of the face.
    private const double Inside = 1e-6;

    // A brick that is less full than this has no nodes of its own (choice, ADR-0405).
    private const double SmallBrick = 0.2;

    private readonly double[][] lines;

    // What cuts the bricks, or null. A piece for each copy, or null for a whole brick.
    private readonly ClosedSolid? solid;
    private readonly double smallBrick;
    private readonly Piece?[] pieces = [];

    // A calculation on this grid ends when somebody stops it: it then throws, and it leaves nothing half done.
    public CancellationToken Stop { get; init; }

    // The brick of each copy, or -1 for an empty brick. The copies that touch each copy by an area.
    private readonly int[] brickOf;
    private readonly ILookup<int, int> copiesOf;
    private readonly List<int>[] links;

    // The place of each node after the first ones, the 27 nodes of each copy, and the nodes with an own movement that give the movements of a copy.
    private readonly List<int> placesOfOthers = [];
    private readonly int[][] nodesOf;
    private readonly int[][] unknownsOf;

    // For each node, the copies that have it or that move with it.
    private readonly List<int>[] copiesWith;

    // Lengths in mm. The lines of each direction go up, by a millionth of a mm or more, and none is more than 1 km from 0. The part is full where isFull says so, for the numbers of a brick along x, y and z.
    public Grid(double[] x, double[] y, double[] z, Func<int, int, int, bool>? isFull = null)
    {
        lines = Lines(x, y, z);
        brickOf = [.. Enumerable.Range(0, checked(Bricks(0) * Bricks(1) * Bricks(2))).Select(brick => PlaceOfBrick(brick) is var (i, j, k) && (isFull?.Invoke(i, j, k) ?? true) ? brick : -1)];
        if (brickOf.All(brick => brick < 0))
            throw new ArgumentException("The grid has no full brick.", nameof(isFull));
        links = Array.ConvertAll(brickOf, brick => brick < 0 ? [] : BricksBeside(brick).Where(IsFull).ToList());
        copiesOf = Enumerable.Range(0, CopyCount).Where(IsFull).ToLookup(copy => brickOf[copy]);
        (nodesOf, unknownsOf, copiesWith) = Nodes(out _);
    }

    private static double[][] Lines(double[] x, double[] y, double[] z)
    {
        double[][] lines = [[.. x], [.. y], [.. z]];
        foreach (var direction in lines)
            if (direction.Length < 2 || !direction.All(line => Math.Abs(line) <= FarthestLineMm)
                || direction.Zip(direction.Skip(1)).Any(pair => !(pair.Second - pair.First >= ThinnestBrickMm)))
                throw new ArgumentException("The lines of a grid are two or more, they go up, and they are less than 1 km from 0.");
        return lines;
    }

    // A solid that the lines cut. The lines go around the whole solid. A brick that is less full than smallBrick follows a fuller one.
    public Grid(double[] x, double[] y, double[] z, ClosedSolid solid, double smallBrick = SmallBrick, CancellationToken stop = default)
    {
        (lines, this.solid, this.smallBrick, Stop) = (Lines(x, y, z), solid, smallBrick, stop);
        var near = ClosedSolid.Near * lines.Max(along => Math.Max(Math.Abs(along[0]), Math.Abs(along[^1])));
        var cut = new SolidCut(solid, lines, near, stop);
        var all = Piece.Of(cut, lines, near);
        var linksOfPieces = Piece.Links(all, lines, near);
        // The first piece of each brick, then the others.
        var others = Enumerable.Range(0, all.Count).Where(piece => piece > 0 && all[piece - 1].Brick == all[piece].Brick).ToList();
        var bricks = BrickCount;
        var numbers = all.Select((piece, at) => others.BinarySearch(at) is >= 0 and var other ? bricks + other : piece.Brick).ToArray();
        pieces = new Piece?[bricks + others.Count];
        brickOf = [.. Enumerable.Repeat(-1, pieces.Length)];
        links = Array.ConvertAll(brickOf, _ => new List<int>());
        for (var piece = 0; piece < all.Count; piece++)
            (pieces[numbers[piece]], brickOf[numbers[piece]], links[numbers[piece]]) = (all[piece], all[piece].Brick, linksOfPieces[piece].ConvertAll(other => numbers[other]));
        copiesOf = Enumerable.Range(0, CopyCount).Where(IsFull).ToLookup(copy => brickOf[copy]);
        (nodesOf, unknownsOf, copiesWith) = Nodes(out var isTooThin);
        var ((volume, moment), length) = (Material(), (solid.Most - solid.Least).Length());
        var isLost = cut.IsLost || !(Math.Abs(volume - solid.VolumeMm3) <= SolidCut.LargestLoss * solid.VolumeMm3)
            || !((moment - solid.FirstMomentMm4 - solid.Least * (volume - solid.VolumeMm3)).Length() <= SolidCut.LargestLoss * solid.VolumeMm3 * length);
        Fault = cut.IsStopped ? SolidFault.TooManyFaces : solid.IsRough && (cut.IsCrossed || isLost) ? SolidFault.TooRough : cut.IsCrossed ? SolidFault.CrossesItself : isLost ? SolidFault.TooNearALine : isTooThin ? SolidFault.TooThinForTheGrid : null;
    }

    // The volume of the material in the bricks, and the integral of the place over it, about the point 0.
    public (double VolumeMm3, Vector3D FirstMomentMm4) Material()
    {
        var (volume, moment) = (0.0, new Vector3D(0, 0, 0));
        foreach (var copy in Enumerable.Range(0, CopyCount).Where(IsFull))
        {
            var (from, size, weights) = (FromMm(copy), SizeMm(copy), WeightsOf(copy));
            var (its, middle) = (0.0, new Vector3D(0, 0, 0));
            for (var point = 0; point < weights?.Length; point++)
            {
                var (i, j, k) = (point % CutCell.Along, point / CutCell.Along % CutCell.Along, point / CutCell.Along / CutCell.Along);
                its += weights[point];
                middle += new Vector3D(CutCell.Places[i] * size.X, CutCell.Places[j] * size.Y, CutCell.Places[k] * size.Z) * weights[point];
            }
            if (weights is null)
                (its, middle) = (size.X * size.Y * size.Z, size * (size.X * size.Y * size.Z / 2));
            volume += its;
            moment += from * its + middle;
        }
        return (volume, moment);
    }

    // Each line and each middle between two lines has a node: 2 n + 1 nodes for n bricks. The number of a node goes up along x first, then y, then z. A second
    // node at one place comes after them.
    public int NodeCount => checked(Nodes(0) * Nodes(1) * Nodes(2)) + placesOfOthers.Count;

    // A node that is only on bricks that a solid fills too little. Its movement is the one of the root, a fuller copy beside it, that goes on to this place.
    internal List<(int Node, int Root, double[] Parts)> Followers { get; } = [];

    // Why no number of these bricks is sure, or null: the surface goes through itself, a face is so near to a line of the grid that a piece of it is lost or
    // counted two times, or a brick that a solid fills too little has no fuller one beside it.
    internal SolidFault? Fault { get; }

    public int Nodes(int direction) => 2 * Bricks(direction) + 1;

    public int Node(int i, int j, int k) => i + Nodes(0) * (j + Nodes(1) * k);

    public Vector3D PlaceMm(int node)
    {
        var (i, j, k) = Along(node);
        return new(Coordinate(0, i), Coordinate(1, j), Coordinate(2, k));
    }

    // False for a node with only empty bricks around it. It has no movement.
    public bool HasMaterial(int node) => copiesWith[node].Count > 0;

    // The part of its brick that a copy fills, and its material beside others that it touches by an area. A small copy follows a fuller one.
    internal double Filled(int copy) => solid is null ? 1 : pieces[copy]!.Filled;

    internal List<int> CopiesBeside(int copy) => links[copy];

    internal bool HasOwnMovement(int copy) => !IsSmall(copy);

    internal Vector3D MiddleMm(int copy) => PlaceMm(NodesOf(copy)[13]);

    internal bool IsIn(int copy, Vector3D placeMm) => solid is null || pieces[copy]!.Weights is null
        || pieces[copy]!.Blocks.Exists(block => block.Faces.All(face => (placeMm - block.Corners[face.Corners[0]]).Dot(face.Outward) <= 0));

    // The copies whose material has this place.
    internal IEnumerable<int> CopiesAt(Vector3D placeMm)
    {
        return copiesOf[Brick(Along(0, placeMm.X), Along(1, placeMm.Y), Along(2, placeMm.Z))].Where(copy => IsIn(copy, placeMm));

        int Along(int direction, double at) => Array.BinarySearch(lines[direction], at) is var found && found >= 0 ? Math.Min(found, Bricks(direction) - 1) : Math.Clamp(~found - 1, 0, Bricks(direction) - 1);
    }

    internal int Bricks(int direction) => lines[direction].Length - 1;

    private int BrickCount => Bricks(0) * Bricks(1) * Bricks(2);

    // False when a solid cuts the bricks and some points of a face came alone. Each face of the cut solid gives the points of its triangles, and a place has all or none of them.
    internal bool HasWholeFaces(IReadOnlyList<SurfacePoint> points)
    {
        if (solid is null)
            return true;
        var its = points.Select(point => (point.Brick, point.PlaceMm, point.Outward, point.AreaMm2)).ToHashSet();
        var found = Surface((_, _) => true).Chunk(CutCell.Along * CutCell.Along)
            .Select(triangle => triangle.Count(point => its.Contains((point.Brick, point.PlaceMm, point.Outward, point.AreaMm2)))).ToList();
        return found.TrueForAll(count => count is 0 or CutCell.Along * CutCell.Along) && found.Sum() == its.Count;
    }

    internal bool IsCut => solid is not null;

    // The bricks, and then the other copies of those that a gap goes through.
    internal int CopyCount => brickOf.Length;

    internal bool IsFull(int copy) => brickOf[copy] >= 0;

    internal IEnumerable<int> CopiesOf(int brick) => copiesOf[brick];

    internal int Brick(int i, int j, int k) => i + Bricks(0) * (j + Bricks(1) * k);

    internal (int I, int J, int K) PlaceOfBrick(int brick) => (brick % Bricks(0), brick / Bricks(0) % Bricks(1), brick / Bricks(0) / Bricks(1));

    internal (int I, int J, int K) PlaceOfCopy(int copy) => PlaceOfBrick(brickOf[copy]);

    // The weights of the points of a copy that a solid cuts (CutCell), or null for a whole brick.
    internal double[]? WeightsOf(int copy) => solid is null ? null : pieces[copy]!.Weights;

    internal Vector3D SizeMm(int copy)
    {
        var (i, j, k) = PlaceOfBrick(brickOf[copy]);
        return new(lines[0][i + 1] - lines[0][i], lines[1][j + 1] - lines[1][j], lines[2][k + 1] - lines[2][k]);
    }

    private Vector3D FromMm(int copy) => PlaceOfBrick(brickOf[copy]) is var (i, j, k) ? new(lines[0][i], lines[1][j], lines[2][k]) : default;

    private double[][] HalvedLines() => Halved(lines);

    internal static double[][] Halved(double[][] lines)
        => [.. lines.Select(along => (double[])[.. along.Zip(along.Skip(1)).SelectMany(pair => new[] { pair.First, Middle(pair.First, pair.Second) }), along[^1]])];

    // The same part with each brick cut in two equal parts in each direction.
    public Grid Halved()
    {
        var halved = HalvedLines();
        return solid is not null ? new(halved[0], halved[1], halved[2], solid, smallBrick, Stop) : new(halved[0], halved[1], halved[2], (i, j, k) => IsFull(Brick(i / 2, j / 2, k / 2))) { Stop = Stop };
    }

    // How thick is the material behind a place of the surface of a cut solid, straight in? It is a wall when the surface on the other side is not too much aslant.
    internal (double Mm, bool IsWall) WallBehind(Vector3D placeMm, Vector3D outward, double straight)
    {
        var (nearest, isWall) = (double.PositiveInfinity, false);
        for (var triangle = 0; triangle < solid!.Triangles.Count; triangle++)
        {
            var (corners, other) = (solid.Triangles[triangle], solid.Faces[solid.FaceOf[triangle]].Outward);
            var way = -other.Dot(outward);
            if (way <= 0)
                continue;
            var length = (placeMm - corners[0]).Dot(other) / -way;
            var place = placeMm - outward * length;
            if (length > 0 && length < nearest && Enumerable.Range(0, 3).All(at => (corners[(at + 1) % 3] - corners[at]).Cross(place - corners[at]).Dot(other) >= 0))
                (nearest, isWall) = (length, way > straight);
        }
        return (nearest, isWall);
    }

    internal double ThinnestBrick() => lines.Min(along => along.Zip(along.Skip(1), (from, to) => to - from).Min());

    internal double SmallestSide() => lines.Min(along => along[^1] - along[0]);

    // The copy of the grid before Halved() that holds the material of this copy, or -1. Where a gap goes through the coarse brick, it is the one with a block around the middle
    // of the largest block here.
    internal int CopyBefore(int copy, Grid coarse)
    {
        var copies = PlaceOfCopy(copy) is var (i, j, k) ? coarse.CopiesOf(coarse.Brick(i / 2, j / 2, k / 2)).ToList() : [];
        if (copies.Count < 2)
            return copies.Count == 0 ? -1 : copies[0];
        var largest = pieces[copy]!.Blocks.MaxBy(block => block.VolumeMm3())!.Corners;
        var middle = largest.Aggregate(new Vector3D(0, 0, 0), (sum, corner) => sum + corner) * (1.0 / largest.Length);
        return copies.MinBy(one => coarse.pieces[one]!.Blocks.Min(block => block.Faces.Max(face => (middle - block.Corners[face.Corners[0]]).Dot(face.Outward))));
    }

    internal bool IsHalfOf(Grid coarse) => solid == coarse.solid && smallBrick == coarse.smallBrick && coarse.HalvedLines() is var halved && lines.Zip(halved).All(pair => pair.First.SequenceEqual(pair.Second))
        && (solid is not null || Enumerable.Range(0, BrickCount).All(brick => PlaceOfBrick(brick) is var (i, j, k) && IsFull(brick) == coarse.IsFull(coarse.Brick(i / 2, j / 2, k / 2))));

    // The corners of the material of a copy.
    internal IEnumerable<Vector3D> CornersOf(int copy) => solid is null || pieces[copy]!.Weights is null
        ? NodesOf(copy).Where((_, node) => (node % 3 | node / 3 % 3 | node / 9) % 2 == 0).Select(PlaceMm) : pieces[copy]!.Blocks.SelectMany(block => block.Corners);

    // The 27 nodes of a brick or of its copy, along x first, then y, then z.
    public int[] NodesOf(int copy) => nodesOf[copy];

    // The nodes whose movements give each movement of the copy. Their numbers go up.
    internal int[] UnknownsOf(int copy) => unknownsOf[copy];

    internal List<int> CopiesWith(int node) => copiesWith[node];

    private (int[][] NodesOf, int[][] UnknownsOf, List<int>[] CopiesWith) Nodes(out bool isTooThin)
    {
        var places = Nodes(0) * Nodes(1) * Nodes(2);
        var nodes = Array.ConvertAll(brickOf, brick => brick < 0 ? [] : new int[Element27.Nodes]);
        var copies = new List<List<int>>(places);
        copies.AddRange(Enumerable.Range(0, places).Select(_ => new List<int>()));
        for (var place = 0; place < places; place++)
        {
            // The copies around a place that a row of touching ones ties together have one node.
            var groups = Piece.Groups([.. BricksAround(place).SelectMany(CopiesOf).Order()], links);
            for (var group = 0; group < groups.Count; group++)
            {
                var node = group == 0 ? place : copies.Count;
                if (group == 0)
                    copies[place] = groups[0];
                else
                {
                    copies.Add(groups[group]);
                    placesOfOthers.Add(place);
                }
                var (i, j, k) = Along(place);
                foreach (var copy in groups[group])
                    if (PlaceOfBrick(brickOf[copy]) is var (a, b, c))
                        nodes[copy][i - 2 * a + 3 * (j - 2 * b + 3 * (k - 2 * c))] = node;
            }
        }

        // One owner for each node that has no full copy, so all the copies with this node agree about it: the one with the most material, and the lowest number of two equal ones.
        var roots = new Dictionary<int, int>();
        isTooThin = false;
        for (var node = 0; node < copies.Count; node++)
            if (copies[node].Count > 0 && copies[node].All(IsSmall))
            {
                var root = RootOf(copies[node].MaxBy(copy => SizeMm(copy) is var size ? pieces[copy]!.Filled * (size.X * size.Y * size.Z) : 0));
                isTooThin |= root is null;
                if (root is null)
                    continue;
                Followers.Add((node, root.Value, Element27.Parts(PartOf(root.Value, PlaceMm(node)))));
                roots[node] = root.Value;
            }
        var unknowns = Array.ConvertAll(nodes, its => its.Any(roots.ContainsKey) ? its.SelectMany(node => roots.TryGetValue(node, out var root) ? nodes[root] : [node]).Distinct().Order().ToArray() : its);
        for (var copy = 0; copy < unknowns.Length; copy++)
            if (unknowns[copy] != nodes[copy])
                foreach (var node in unknowns[copy].Except(nodes[copy]))
                    copies[node].Add(copy);
        return (nodes, unknowns, [.. copies]);
    }

    private bool IsSmall(int copy) => solid is not null && pieces[copy]!.Filled < smallBrick;

    // The fuller copy that a small one follows: the nearest by the count of links, then the fullest, then the one with the lowest number. Its brick, and each brick on the way,
    // touches the brick of the small one, at least at a corner. A polynomial that goes on farther than one brick says nothing about a thin wall.
    private int? RootOf(int copy)
    {
        var (seen, now) = (new HashSet<int> { copy }, new List<int> { copy });
        while (now.Count > 0)
        {
            var full = now.Where(one => !IsSmall(one)).Order().ToList();
            if (full.Count > 0)
                return full.MaxBy(one => pieces[one]!.Filled);
            now = [.. now.SelectMany(one => links[one]).Where(one => IsBeside(brickOf[one], brickOf[copy]) && seen.Add(one))];
        }
        return null;
    }

    private bool IsBeside(int one, int other)
        => (PlaceOfBrick(one), PlaceOfBrick(other)) is var ((i, j, k), (a, b, c)) && Math.Abs(i - a) <= 1 && Math.Abs(j - b) <= 1 && Math.Abs(k - c) <= 1;

    // The points of each face of the solid, or of each face of a full brick that no other full brick covers, where isThere says so for the middle of the face and its direction out of
    // the material. The other eight points of the face, a little inside it, say if the place ends between two lines. So the whole place must be in isThere: a
    // caller that removes points later hides an end from this look. A face of a full brick has nine points with 1, 4 and 1 sixths each way, thus the sums of a load that
    // changes evenly over the face are exact.
    public SurfacePoint[] Surface(Func<Vector3D, Vector3D, bool> isThere)
    {
        var (points, endsOnLines) = (new List<SurfacePoint>(), true);
        foreach (var copy in Enumerable.Range(0, pieces.Length).Where(IsFull))
            foreach (var (corners, outward) in pieces[copy]!.Faces)
            {
                var middle = corners.Aggregate(new Vector3D(0, 0, 0), (sum, corner) => sum + corner) * (1.0 / corners.Length);
                var isIn = isThere(middle, outward);
                endsOnLines = endsOnLines && corners.All(corner => isThere(corner + (middle - corner) * Inside, outward) == isIn);
                if (isIn)
                    points.AddRange(CutCell.FacePoints(corners).Select(point => new SurfacePoint(copy, point.Place, outward, point.AreaMm2)));
            }
        foreach (var brick in Enumerable.Range(0, solid is null ? BrickCount : 0).Where(IsFull))
            for (var face = 0; face < 6; face++)
            {
                var (direction, side) = (face / 2, face % 2);
                int[] next = [.. Along(PlaceOfBrick(brick))];
                next[direction] += 2 * side - 1;
                var isCovered = next[direction] >= 0 && next[direction] < Bricks(direction) && IsFull(Brick(next[0], next[1], next[2]));
                double[] axis = [0, 0, 0];
                axis[direction] = 2 * side - 1;
                var outward = new Vector3D(axis[0], axis[1], axis[2]);
                var nodes = NodesOf(brick).Where((_, node) => Along((node % 3, node / 3 % 3, node / 9))[direction] == 2 * side).ToArray();
                if (isCovered)
                    continue;
                var middle = PlaceMm(nodes[4]);
                var isIn = isThere(middle, outward);
                endsOnLines = endsOnLines && nodes.All(node => isThere(PlaceMm(node) + (middle - PlaceMm(node)) * Inside, outward) == isIn);
                if (!isIn)
                    continue;
                var (first, last) = (PlaceMm(nodes[0]), PlaceMm(nodes[8]));
                double[] sizes = [last.X - first.X, last.Y - first.Y, last.Z - first.Z];
                var area = sizes[(direction + 1) % 3] * sizes[(direction + 2) % 3];
                for (var node = 0; node < nodes.Length; node++)
                    points.Add(new(brick, PlaceMm(nodes[node]), outward, area * (node % 2 == 1 ? 4 : node == 4 ? 16 : 1) / 36));
            }
        return [.. points.Select(point => point with { EndsOnLines = endsOnLines })];
    }

    // The part of the movement of each node of the brick in the movement of the point.
    public double[] Parts(SurfacePoint point)
    {
        if (point.Brick < 0 || point.Brick >= CopyCount || !IsFull(point.Brick))
            throw new ArgumentException("The point is in no full brick.", nameof(point));
        var place = PartOf(point.Brick, point.PlaceMm);
        if (!(place.X >= -Outside && place.X <= 1 + Outside && place.Y >= -Outside && place.Y <= 1 + Outside && place.Z >= -Outside && place.Z <= 1 + Outside))
            throw new ArgumentException("The point is outside its brick.", nameof(point));
        return Element27.Parts(place);
    }

    // The movement at a place of the material of a copy.
    internal Vector3D MovementAt(double[] movements, int copy, Vector3D placeMm) => NodesOf(copy).Zip(Element27.Parts(PartOf(copy, placeMm)))
        .Aggregate(new Vector3D(0, 0, 0), (sum, node) => sum + new Vector3D(movements[3 * node.First], movements[3 * node.First + 1], movements[3 * node.First + 2]) * node.Second);

    // A place as parts of the lengths of the brick.
    internal Vector3D PartOf(int copy, Vector3D placeMm)
        => (placeMm - FromMm(copy), SizeMm(copy)) is var (at, size) ? new(at.X / size.X, at.Y / size.Y, at.Z / size.Z) : default;

    // The bricks around a place of a node: one to eight.
    private IEnumerable<int> BricksAround(int place)
    {
        var (i, j, k) = Along(place);
        for (var c = Math.Max(0, (k - 1) / 2); c <= Math.Min(k / 2, Bricks(2) - 1); c++)
            for (var b = Math.Max(0, (j - 1) / 2); b <= Math.Min(j / 2, Bricks(1) - 1); b++)
                for (var a = Math.Max(0, (i - 1) / 2); a <= Math.Min(i / 2, Bricks(0) - 1); a++)
                    yield return Brick(a, b, c);
    }

    // The bricks that share a face with this one.
    private IEnumerable<int> BricksBeside(int brick)
    {
        var (i, j, k) = PlaceOfBrick(brick);
        foreach (var (a, b, c) in new[] { (i - 1, j, k), (i + 1, j, k), (i, j - 1, k), (i, j + 1, k), (i, j, k - 1), (i, j, k + 1) })
            if (a >= 0 && a < Bricks(0) && b >= 0 && b < Bricks(1) && c >= 0 && c < Bricks(2))
                yield return Brick(a, b, c);
    }

    // The material in pieces. In one piece, a row of copies that touch by an area goes from each copy to each other one.
    internal List<List<int>> Pieces() => Piece.Groups([.. Enumerable.Range(0, CopyCount).Where(IsFull)], links);

    private static int[] Along((int I, int J, int K) place) => [place.I, place.J, place.K];

    private (int I, int J, int K) Along(int node) => node >= Nodes(0) * Nodes(1) * Nodes(2) ? Along(placesOfOthers[node - Nodes(0) * Nodes(1) * Nodes(2)]) : (node % Nodes(0), node / Nodes(0) % Nodes(1), node / Nodes(0) / Nodes(1));

    private double Coordinate(int direction, int node)
    {
        var from = lines[direction][node / 2];
        return node % 2 == 0 ? from : Middle(from, lines[direction][node / 2 + 1]);
    }

    private static double Middle(double from, double to) => from + (to - from) / 2;
}
