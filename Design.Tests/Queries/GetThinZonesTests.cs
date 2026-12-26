using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Queries;

// ADR-0407 (row S4.2, TASK-0820): the list of the thin zones of a body, and the numbers of each zone.
public sealed class GetThinZonesTests
{
    // A solid of blocks. The question "is there material here" has its own answer, which does not use the faces of the solid.
    private sealed class Blocks
    {
        private readonly List<(int[] From, int[] To, bool Air)> _blocks = [];

        public Blocks With(int x0, int x1, int y0, int y1, int z0, int z1, bool air = false)
        {
            _blocks.Add(([x0, y0, z0], [x1, y1, z1], air));
            return this;
        }

        public override string ToString() => string.Join(" ", _blocks.Select(block => $"{(block.Air ? "-" : "+")}[{string.Join(",", block.From)};{string.Join(",", block.To)}]"));

        // The last block at a place decides.
        public bool Has(double[] at)
        {
            var has = false;
            foreach (var (from, to, air) in _blocks)
                if (Enumerable.Range(0, 3).All(k => at[k] > from[k] && at[k] < to[k]))
                    has = !air;
            return has;
        }

        // Null when two blocks touch at an edge only: that is no solid.
        public KernelSolid? Solid()
        {
            var stops = Enumerable.Range(0, 3).Select(k => _blocks.SelectMany(block => new[] { block.From[k], block.To[k] }).Distinct().Order().ToArray()).ToArray();
            bool Cell(int[] at) => Enumerable.Range(0, 3).All(k => at[k] >= 0 && at[k] < stops[k].Length - 1) && Has([.. Enumerable.Range(0, 3).Select(k => (stops[k][at[k]] + stops[k][at[k] + 1]) / 2.0)]);
            var faces = new List<(string, Guid?, IReadOnlyList<Vector3R>)>();
            int[] Step(int[] at, int k, int by) => [.. at.Select((place, axis) => axis == k ? place + by : place)];
            for (var x = 0; x < stops[0].Length; x++)
                for (var y = 0; y < stops[1].Length; y++)
                    for (var z = 0; z < stops[2].Length; z++)
                        for (var k = 0; k < 3; k++)
                        {
                            int[] at = [x, y, z];
                            var (u, v) = ((k + 1) % 3, (k + 2) % 3);
                            var (here, before) = (Cell(at), Cell(Step(at, k, -1)));
                            bool Diagonal(int other) => here == Cell(Step(Step(at, k, -1), other, -1)) && before == Cell(Step(at, other, -1)) && here != before;
                            if (Diagonal(u) || Diagonal(v))
                                return null;
                            if (here == before)
                                continue;
                            Vector3R Corner(int du, int dv)
                            {
                                var place = Step(Step(at, u, du), v, dv);
                                return new(stops[0][place[0]], stops[1][place[1]], stops[2][place[2]]);
                            }
                            Vector3R[] face = [Corner(0, 0), Corner(1, 0), Corner(1, 1), Corner(0, 1)];
                            faces.Add(($"{k}{here}{at[k]}", null, before ? face : [.. face.Reverse()]));
                        }
            return KernelSolid.Closed(Guid.Empty, faces);
        }
    }

    private static readonly IReadOnlyDictionary<FaceTag, Design.Core.Drawing.SideCurve> NoRound = new Dictionary<FaceTag, Design.Core.Drawing.SideCurve>();

    // Three turns with whole numbers: 3, 4, 5 and 1, 2, 2, 3.
    private static readonly double[][][] Turns =
    [
        [[1, 0, 0], [0, 1, 0], [0, 0, 1]],
        [[0.6, 0.8, 0], [-0.8, 0.6, 0], [0, 0, 1]],
        [[1 / 3.0, 2 / 3.0, 2 / 3.0], [2 / 3.0, 1 / 3.0, -2 / 3.0], [-2 / 3.0, 2 / 3.0, -1 / 3.0]],
    ];

    private static Vector3R[] Exact(int turn) => turn switch
    {
        0 => [new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)],
        1 => [new(new Rational(3, 5), new Rational(4, 5), 0), new(new Rational(-4, 5), new Rational(3, 5), 0), new(0, 0, 1)],
        _ => [new(new Rational(1, 3), new Rational(2, 3), new Rational(2, 3)), new(new Rational(2, 3), new Rational(1, 3), new Rational(-2, 3)), new(new Rational(-2, 3), new Rational(2, 3), new Rational(-1, 3))],
    };

    private static (IReadOnlyList<ThinZones.Zone> Zones, Func<double[], double[]> Back) Listed(KernelSolid solid, int turn)
    {
        var to = Exact(turn);
        var (zones, complete) = ThinZones.Find(turn == 0 ? solid : solid.Rotate(to[0], to[1], to[2]), NoRound, default);
        Assert.True(complete);
        return (zones, at => [.. Turns[turn].Select(way => (way[0] * at[0]) + (way[1] * at[1]) + (way[2] * at[2]))]);
    }

    // What the blocks say of a rectangle: the held sides in the two directions, or null when it is not a clean zone.
    private static (int Long, int Wide)? Truth(Blocks blocks, double[] middle, int w, int l, double length, double width, double thick, Random random)
    {
        var v = 3 - w - l;
        double[] At(double along, double across, double up)
        {
            var at = (double[])middle.Clone();
            (at[l], at[v], at[w]) = (at[l] + along, at[v] + across, at[w] + up);
            return at;
        }
        const double Off = 1e-3;
        for (var i = 0; i < 60; i++)
        {
            var (a, b) = ((random.NextDouble() - 0.5) * (length - Off), (random.NextDouble() - 0.5) * (width - Off));
            if (!blocks.Has(At(a, b, (random.NextDouble() - 0.5) * (thick - Off))) || blocks.Has(At(a, b, (thick / 2) + Off)) || blocks.Has(At(a, b, -(thick / 2) - Off)))
                return null;
        }
        int? Side(bool atLength, int sign)
        {
            var (there, thickEnough) = (0, 0);
            for (var i = 0; i < 40; i++)
            {
                var along = (random.NextDouble() - 0.5) * ((atLength ? width : length) - Off);
                double[] Next(double up) => atLength ? At(sign * ((length / 2) + Off), along, up) : At(along, sign * ((width / 2) + Off), up);
                // The material that touches the side, from its middle height or from another height of the side.
                var start = Enumerable.Range(0, 40).Select(k => ((k / 39.0) - 0.5) * (thick - Off)).Where(up => blocks.Has(Next(up))).Cast<double?>().FirstOrDefault();
                if (start is not { } from)
                    continue;
                there++;
                var (low, high) = (from, from);
                while (high - low < 3 * thick && blocks.Has(Next(low - 0.05)))
                    low -= 0.05;
                while (high - low < 3 * thick && blocks.Has(Next(high + 0.05)))
                    high += 0.05;
                if (high - low >= (2 * thick) - 0.2)
                    thickEnough++;
            }
            return there == 0 ? 0 : there == 40 && thickEnough == 40 ? 1 : null;
        }
        return Side(true, 1) is { } a1 && Side(true, -1) is { } a2 && Side(false, 1) is { } b1 && Side(false, -1) is { } b2 ? (a1 + a2, b1 + b2) : null;
    }

    private static readonly Dictionary<string, (int, int)[]> Kinds = new()
    {
        [ThinZoneWords.Plate] = [(0, 0)], [ThinZoneWords.Tongue] = [(1, 0)], [ThinZoneWords.Bridge] = [(2, 0)], [ThinZoneWords.Corner] = [(1, 1)],
        [ThinZoneWords.Wall] = [(2, 1), (1, 2)], [ThinZoneWords.Panel] = [(2, 2)],
    };

    private static void Judge(Blocks blocks, KernelSolid solid, int turn, Random random, string name)
    {
        var (zones, back) = Listed(solid, turn);
        foreach (var zone in zones.Where(zone => zone.Shape.Count == 0))
        {
            var middle = back(zone.Middle);
            var w = zone.Face.Element[0] - '0';
            var says = Enumerable.Range(0, 3).Where(l => l != w).Select(l => Truth(blocks, middle, w, l, zone.Length, zone.Width, zone.Thickness, random)).ToList();
            Assert.True(says.Any(say => say is { } known && Kinds[zone.Kind].Contains(known)), $"{name}: {zone.Kind} {zone.Length} x {zone.Width} x {zone.Thickness} at {string.Join(' ', middle)}: {string.Join(", ", says)}; {blocks}");
        }
        Assert.Equal(zones.Count, zones.Select(zone => string.Join(' ', zone.Middle.Select(place => Math.Round(place, 6)).Append(zone.Thickness))).Distinct().Count());
    }

    // Plates that we know: a rectangle with one thickness, and a block at some of its sides. The list must have it, with its sides.
    [Fact]
    public void A_Plate_With_Known_Holders_Is_In_The_List_In_Each_Turn()
    {
        var random = new Random(820);
        for (var i = 0; i < 60; i++)
        {
            var thick = random.Next(1, 4);
            var (length, width) = (random.Next(3 * thick, 40), random.Next(3 * thick, 40));
            var held = Enumerable.Range(0, 4).Select(_ => random.Next(2) == 1).ToArray();
            var blocks = new Blocks().With(0, length, 0, width, 0, thick);
            (int, int) Tall()
            {
                var (down, up) = (random.Next(0, 3 * thick), random.Next(0, 3 * thick));
                return down + up < thick ? (-thick, thick) : (-down, thick + up);
            }
            int Out() => random.Next(2 * thick, 8 * thick);
            foreach (var side in Enumerable.Range(0, 4).Where(side => held[side]))
            {
                var (low, high) = Tall();
                var far = Out();
                _ = side switch
                {
                    0 => blocks.With(-far, 0, 0, width, low, high),
                    1 => blocks.With(length, length + far, 0, width, low, high),
                    2 => blocks.With(0, length, -far, 0, low, high),
                    _ => blocks.With(0, length, width, width + far, low, high),
                };
            }
            if (blocks.Solid() is not { } solid)
                continue;
            var name = $"{i}: {length} x {width} x {thick}, {string.Join(' ', held)}";
            Judge(blocks, solid, i % 3, random, name);
            var (zones, back) = Listed(solid, i % 3);
            var (byLength, byWidth) = ((held[0] ? 1 : 0) + (held[1] ? 1 : 0), (held[2] ? 1 : 0) + (held[3] ? 1 : 0));
            var zone = zones.SingleOrDefault(zone => Math.Abs(zone.Thickness - thick) < 1e-9 && back(zone.Middle).Zip(new[] { length / 2.0, width / 2.0, thick / 2.0 }).All(pair => Math.Abs(pair.First - pair.Second) < 1e-9));
            Assert.True(zone is not null, name + ": " + string.Join("; ", zones));
            Assert.True(zone.HeldEdges == byLength + byWidth && Kinds[zone.Kind].Any(kind => kind == (byLength, byWidth) || kind == (byWidth, byLength)), name + ": " + zone);
            Assert.True(zone.Shape.Count == 0, name + ": " + zone.Shape.FirstOrDefault());
            double[] sizes = byLength != byWidth && byLength + byWidth != 3 ? byLength > byWidth ? [length, width] : [width, length] : [zone.Length, zone.Width];
            Assert.True(Math.Abs(zone.Length - sizes[0]) < 1e-9 && Math.Abs(zone.Width - sizes[1]) < 1e-9 && Math.Abs((zone.Length * zone.Width) - (length * width)) < 1e-6, name + ": " + zone);
            Assert.Equal((double)thick, zone.Thinnest!.Value, 9);
        }
    }

    // Any heap of blocks and slots. Each zone with no remark must be what the blocks say.
    [Fact]
    public void No_Zone_Of_A_Heap_Of_Blocks_Has_A_False_Held_Edge()
    {
        var random = new Random(26);
        var clean = 0;
        for (var i = 0; i < 20; i++)
        {
            var blocks = new Blocks();
            for (var k = random.Next(1, 6); k >= 0; k--)
            {
                int[] sizes = [random.Next(8, 40), random.Next(4, 40), random.Next(1, 5)];
                random.Shuffle(sizes);
                var from = sizes.Select(size => random.Next(0, 24)).ToArray();
                blocks.With(from[0], from[0] + sizes[0], from[1], from[1] + sizes[1], from[2], from[2] + sizes[2], k > 0 && random.Next(3) == 0);
            }
            if (blocks.Solid() is not { Polygons.Count: > 0 } solid)
                continue;
            Judge(blocks, solid, i % 3, random, $"{i}");
            clean += Listed(solid, i % 3).Zones.Count(zone => zone.Shape.Count == 0);
        }
        Assert.True(clean > 15, $"{clean}");
    }

    private static async Task Printed(PlantedObjects objects, Guid body, string? filling = "full")
    {
        var sheet = await objects.Made(new AddDataSheetCommand { Sheet = RepositoryFiles.Read("Design.Values", "Library", "material", "pla-basic.json") }, "sheetId");
        Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = filling })).Status);
    }

    private static Task<ThinZonesInfo> Asked(PlantedObjects objects, Guid body, double? force = null) => objects.Asked<ThinZonesInfo>(new GetThinZonesQuery { BodyId = body, Force = force });

    // The row asks for this list: four walls, the floor, the lid and its two arms, each with its held edges.
    [NativeManifoldFact]
    public async Task Box_1_Has_Four_Walls_And_A_Floor()
    {
        using var objects = new PlantedObjects();
        var body = await objects.Bumps(await objects.Box1());
        await Printed(objects, body);
        var box = await Asked(objects, body, 5);
        Assert.True(box.Complete);
        Assert.Equal(["panel 4: 100 x 60 x 2.4", "wall 3: 100 x 34.92 x 3.2", "wall 3: 100 x 34.92 x 3.2", "wall 3: 60 x 34.92 x 3.2", "wall 3: 60 x 30 x 3.2"], box.Zones.Select(Says));
        var floor = box.Zones[0];
        Assert.True(floor.BendLow > 0 && floor.BendHigh > floor.BendLow && floor.BendHigh < 0.1 && floor.BendReasons.Count == 0);

        // The other check gives one number, the thinnest wall of the box. It is behind the groove of the lid.
        var walls = await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = body.ToString() });
        Assert.Equal(walls.Walls.Single().Thickness!.Value, box.Zones.Min(zone => zone.Thinnest)!.Value, 6);
    }

    [NativeManifoldFact]
    public async Task The_Lid_Of_Box_1_Is_One_Plate_With_Two_Arms()
    {
        using var objects = new PlantedObjects();
        var body = await objects.Catches(await objects.Lid1(62.87));
        await Printed(objects, body);
        var lid = await Asked(objects, body, 5);
        // A facet at the round end of a slit can make an arm a little longer.
        Assert.Equal(["plate 0: 104.8 x 48.47 x 2.4", "tongue 1: 57 x 5.6 x 2.4", "tongue 1: 57 x 5.6 x 2.4"], lid.Zones.Select(zone => Says(zone.Kind == ThinZoneWords.Tongue ? zone with { Length = Math.Round(zone.Length) } : zone)));
        // The lid holds its arms with its own thickness, so they have no number here. CheckBending has their law.
        Assert.All(lid.Zones, zone => Assert.True(zone is { BendLow: null, BendHigh: null, BuckleLow: null, BuckleHigh: null, BendReasons.Count: > 0, BuckleReasons.Count: > 0 }));
        Assert.All(lid.Zones.Skip(1), zone => Assert.True(zone.BendReasons.Single() == ThinZoneWords.CheckBending && zone.BuckleReasons.Contains(ThinZoneWords.ThinHolder)));
    }

    private static string Says(ThinZone zone) => FormattableString.Invariant($"{zone.Kind} {zone.HeldEdges}: {zone.Length:0.###} x {zone.Width:0.###} x {zone.Thickness:0.###}");

    // A tray with a floor of 60 x 60. Its sides are 10 thick.
    private static async Task<Guid> Tray(PlantedObjects objects, double floor = 2) => await objects.Cut(await objects.Block(0, 80, 0, 80, 0, 20), await objects.Block(10, 70, 10, 70, floor, 30));

    private static async Task<ThinZone> Floor(PlantedObjects objects, Guid body, double? force) => (await Asked(objects, body, force)).Zones.First(zone => Math.Abs(zone.Middle.Z) < 5);

    // By hand: q = 10 / 3600, D = E 2^3 / (12 (1 - 0.4^2)), and the factors 0.00406 and 0.00126 of a square plate (Timoshenko). For the bridge F L^3 / (E I) by 384.
    // The least bend of a floor is one fifth of the resting one, and a held square plate bends by a third of it: the low side is wide. For the
    // column the Euler force of STR-22, for a length of 200 and not 150.
    [NativeManifoldFact]
    public async Task The_Numbers_Hold_The_Ones_By_Hand()
    {
        using var objects = new PlantedObjects();
        var tray = await Tray(objects);
        await Printed(objects, tray);
        var floor = await Floor(objects, tray, 10);
        var each = 10 / 3600.0 * Math.Pow(60, 4) * 12 * 0.84 / 8;
        Assert.InRange(floor.BendLow!.Value, 0.45 * 0.00126 * each / 2910, 0.00126 * each / 2910);
        Assert.InRange(floor.BendHigh!.Value, 0.00406 * each / 1890, 1.5 * 0.00406 * each / 1890);

        using var others = new PlantedObjects();
        // The floor of the tunnel joins the two holders of the bridge.
        var bridge = await others.Cut(await others.Block(0, 140, 0, 20, 0, 40), await others.Block(10, 130, -1, 21, 2, 12));
        await Printed(others, bridge);
        var zone = Assert.Single((await Asked(others, bridge, 0.5)).Zones, one => one.Thickness < 3);
        Assert.Equal(("bridge 2: 120 x 20 x 2", 0, 0), (Says(zone), zone.BendReasons.Count, zone.BuckleReasons.Count));
        var bar = 0.5 * Math.Pow(120, 3) / (20 * 8 / 12.0) / 384;
        Assert.InRange(zone.BendLow!.Value, 0.6 * bar / 2910, bar * 0.84 / 2910);
        Assert.InRange(zone.BendHigh!.Value, 5 * bar / 1890, 7 * bar / 1890);
        var across = Math.PI * Math.PI * 20 * 8 / 12 / (120 * 120);
        Assert.InRange(zone.BuckleLow!.Value, 0.7 * across * 1890 / 4, across * 1890 / 4);
        Assert.InRange(zone.BuckleHigh!.Value, 4 * across * 2910, 1.6 * 4 * across * 2910);

        using var third = new PlantedObjects();
        var column = await third.Joined(await third.Block(-20, 20, -20, 20, -20, 0), await third.Block(-5, 5, -2, 2, 0, 200));
        await Printed(third, column);
        var tongue = Assert.Single((await Asked(third, column)).Zones);
        Assert.Equal("tongue 1: 200 x 10 x 4", Says(tongue));
        var hinged = 75.3014261713 / 2060 * 0.64 * 0.75 * 0.75;
        Assert.InRange(tongue.BuckleLow!.Value, 0.7 * hinged * 1890 / 4, hinged * 1890 / 4);
        Assert.InRange(tongue.BuckleHigh!.Value, 4 * hinged * 2910, 1.5 * 4 * hinged * 2910);
        Assert.Equal([ThinZoneWords.CheckBending], tongue.BendReasons);
    }

    [NativeManifoldFact]
    public async Task A_Zone_Outside_The_Laws_Has_A_Reason_And_No_Number()
    {
        async Task No(string reason, Func<PlantedObjects, Task<Guid>> made, double? force = 10, string? filling = "full")
        {
            using var objects = new PlantedObjects();
            var body = await made(objects);
            if (filling != "none")
                await Printed(objects, body, filling);
            var zone = await Floor(objects, body, force);
            Assert.True(zone.BendLow is null && zone.BendHigh is null && zone.BendReasons.Contains(reason), $"{reason}: {string.Join(' ', zone.BendReasons)}");
        }

        await No(ThinZoneWords.NoForce, objects => Tray(objects), null);
        await No(BendingWords.NoMaterial, objects => Tray(objects), filling: "none");
        await No(ThinZoneWords.NoFilling, objects => Tray(objects), filling: null);
        await No(ThinZoneWords.LargeBend, objects => Tray(objects), 1000);
        await No(ThinZoneWords.Thickness, objects => Tray(objects, 7));
        // A hole, a step, a side that is open on a part of its length, and a thin side.
        await No(ThinZoneWords.NotRectangle, async objects => await objects.Cut(await Tray(objects), await objects.Block(30, 40, 30, 40, -5, 5)));
        await No(ThinZoneWords.Steps, async objects => await objects.Cut(await Tray(objects), await objects.Block(30, 40, 10, 70, 1.5, 5)));
        await No(ThinZoneWords.PartlyHeld, async objects => await objects.Cut(await Tray(objects), await objects.Block(-5, 10, 30, 40, -5, 30)));
        await No(ThinZoneWords.Sloped, async objects => await objects.Cut(await Tray(objects), await objects.Bar(8, 40, 40, 1, 5)));
        await No(ThinZoneWords.TooLarge, async objects => await objects.Cut(await objects.Block(0, 900, 0, 900, 0, 60), await objects.Block(50, 850, 50, 850, 8, 70)));
    }

    // A holder that nothing holds is no support: a free head on a column, a free head on an arm, and two blocks at the ends of a bar.
    [NativeManifoldFact]
    public async Task A_Free_Block_At_The_End_Of_A_Bar_Is_No_Support()
    {
        async Task No(string kind, int thickness, Func<PlantedObjects, Task<Guid>> made)
        {
            using var objects = new PlantedObjects();
            var body = await made(objects);
            await Printed(objects, body);
            var zone = Assert.Single((await Asked(objects, body, 1)).Zones, one => one.Thickness == thickness);
            Assert.StartsWith(kind, Says(zone));
            Assert.True(zone is { BendLow: null, BendHigh: null, BuckleLow: null, BuckleHigh: null } && zone.BendReasons.Contains(ThinZoneWords.LooseHolder) && zone.BuckleReasons.Contains(ThinZoneWords.LooseHolder));
        }

        await No("bridge 2: 200 x 10 x 4", 4, async objects => await objects.Joined(await objects.Joined(await objects.Block(-20, 20, -20, 20, -20, 0), await objects.Block(-5, 5, -2, 2, 0, 200)), await objects.Block(-10, 10, -10, 10, 200, 210)));
        await No("bridge 2: 40 x 10 x 2", 2, async objects => await objects.Joined(await objects.Joined(await objects.Block(-20, 0, -10, 20, -10, 10), await objects.Block(0, 40, 0, 10, 0, 2)), await objects.Block(40, 46, 0, 10, -2, 2.5)));
        await No("bridge 2: 120 x 20 x 2", 2, async objects => await objects.Cut(await objects.Block(0, 140, 0, 20, 0, 20), await objects.Block(10, 130, -1, 21, 2, 30)));
    }

    // Holders that touch the zone on 0.002 mm of its height hold nothing for sure.
    [NativeManifoldFact]
    public async Task A_Holder_With_A_Small_Contact_Is_Not_Sure()
    {
        using var objects = new PlantedObjects();
        var body = await objects.Joined(await objects.Block(0, 60, 0, 20, 0, 2), await objects.Joined(await objects.Block(-10, 0, 0, 20, 1.998, 12), await objects.Block(60, 70, 0, 20, 1.998, 12)));
        await Printed(objects, body);
        Assert.All((await Asked(objects, body, 1)).Zones, zone => Assert.True(zone is { BendHigh: null, BuckleHigh: null }));
    }

    [NativeManifoldFact]
    public async Task A_Column_That_The_Material_Stops_First_And_A_Bad_Force_Have_No_Number()
    {
        using var objects = new PlantedObjects();
        var column = await objects.Joined(await objects.Block(-20, 20, -20, 20, -20, 0), await objects.Block(-5, 5, -2, 2, 0, 60));
        await Printed(objects, column);
        var zone = Assert.Single((await Asked(objects, column)).Zones);
        Assert.True(zone is { BuckleLow: null, BuckleHigh: null } && zone.BuckleReasons.Single() == ThinZoneWords.MaterialFirst);
        foreach (var force in new[] { 0, -1, double.NaN, 1e12 })
        {
            var answer = await objects.Session.Query<ThinZonesInfo>(new GetThinZonesQuery { BodyId = column, Force = force });
            Assert.Equal(DiagnosticCodes.CheckForceInvalid, answer.Error?.Code);
        }
    }
}
