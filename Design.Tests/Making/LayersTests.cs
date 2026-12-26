using Design.Contracts;
using Design.Contracts.Fits;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Making;
using Design.Tests.Geometry;
using Design.Tests.Lids;
using Design.Tests.Fits;
using Design.Tests.Queries.PlantedFaults;
using Design.Values;
using static Design.Tests.Making.CheckMakingTests;

namespace Design.Tests.Making;

// Row B7.3 (TASK-1644, ADR-0816): the heights of the layers, the gap along them, the face on the plate, the lip in the air and the catch.
public sealed class LayersTests
{
    private static readonly (double, double, double) Up = (0, 0, 1), Down = (0, 0, -1);

    private static readonly FitRange Wide = new(0.06, 0.18);

    private static string[] Layers(double layer, params string[] more) => [Value("firstLayer", "0.2"), Value("layer", FormattableString.Invariant($"{layer}")), .. more];

    // Box 1 and its lid in the middle of the groove, with the function of the gap in height.
    private static async Task<(Guid Box, Guid Lid)> Closed(PlantedObjects objects)
    {
        var box = await objects.Box1();
        var lid = await objects.Moved(await objects.Lid1(62.87), 0, 0, 0.06);
        await CheckFitsTests.Fit(objects, FitRecord.SlideWide, await CheckFitsTests.Face(objects, lid, 'z', -1, 32.46), await CheckFitsTests.Face(objects, box, 'z', 1, 32.4),
            await CheckFitsTests.Face(objects, lid, 'z', 1, 34.86), await CheckFitsTests.Face(objects, box, 'z', -1, 34.92));
        await Material(objects, box, lid);
        return (box, lid);
    }

    private static Task<MakingCheckInfo> Check(PlantedObjects objects, Guid? process = null) => objects.Asked<MakingCheckInfo>(new CheckMakingQuery { ProcessId = process });

    [Fact]
    public void The_Heights_Of_DAT_116_And_M7_9()
    {
        foreach (var (file, heights) in new[] { ("DAT-116", new[] { 0.5, 2.1 }), ("M7-9", [20.1, 2.1]) })
        {
            var test = MakingCase.Read(file);
            var layers = LayerHeight.Of(0.2, 0.2)!;
            for (var i = 0; i < 2; i++)
            {
                var printed = layers.Printed(heights[i], heights[i]);
                test.Is($"height {i + 1}, low value", (double)printed[0]);
                test.Is($"height {i + 1}, high value", (double)printed[^1]);
            }

            test.Whole();
        }

        Assert.All(new[] { 0, -1, double.NaN, double.PositiveInfinity }, wrong => Assert.Null(LayerHeight.Of(0.2, wrong)));
    }

    [NativeManifoldFact]
    public async Task The_Gap_In_Height_Of_Box_1_Has_The_Word_Of_M7_8_For_Each_Thickness()
    {
        using var objects = new PlantedObjects();
        await Closed(objects);
        var test = MakingCase.Read("M7-8");
        foreach (var layer in new[] { 0.08, 0.12, 0.16, 0.20, 0.24, 0.28 })
        {
            var line = (await Check(objects, await Own(objects, [.. Grade(11), .. Layers(layer)]))).Lines[0];
            var name = FormattableString.Invariant($"layers of {layer:0.00}");
            for (var gap = 0; gap < line.PrintedGaps.Count; gap++)
                test.Is(line.PrintedGaps.Count == 1 ? $"{name}: gap" : $"{name}: gap {gap + 1}", line.PrintedGaps[gap]);
            test.Is($"{name}, with IT11, low", line.Worst!.Low);
            test.Is($"{name}, with IT11, high", line.Worst.High);
            test.Is($"{name}: answer", line.Verdict);
            Assert.Equal((MakingReason.FixedLayers, layer == 0.16 ? null : MakingReason.LayersDecide), (line.Supposes, line.Reason));
        }

        test.Whole();

        // With no thickness the line has no word, and it gives the answer for each usual one. A guess is not good.
        var open = (await Check(objects, await Own(objects, [.. Grade(11), Value("firstLayer", "0.2")]))).Lines[0];
        Assert.Equal(("not-verified", MakingReason.ValueMissing), (open.Verdict, open.Reason));
        Assert.All(open.Missing, missing => Assert.Equal("layer", missing.Key));
        Assert.Equal(["depends", "refused", "good", "refused", "refused", "refused"], open.Layers.Select(choice => choice.Verdict));
        var guess = (await Check(objects, await Own(objects, [.. Grade(11), Value("firstLayer", "0.2", "mm", "supposed"), Value("layer", "0.16")]))).Lines[0];
        Assert.Equal(("depends", MakingReason.Guessed), (guess.Verdict, guess.Reason));
        var waits = (await Check(objects, await Own(objects, [.. Grade(11), Value("firstLayer", "0.2"), Value("layer", "0.16", "mm", "unconfirmed")]))).Lines[0];
        Assert.Equal(("not-verified", MakingReason.NotConfirmed), (waits.Verdict, waits.Reason));
    }

    [NativeManifoldFact]
    public async Task Box_1_Of_M7_20_Waits_For_The_Drop_Of_Its_Lip()
    {
        using var objects = new PlantedObjects();
        var (box, _) = await Closed(objects);
        var test = MakingCase.Read("M7-20");
        async Task<MakingCheckInfo> With(params string[] drop) => await Check(objects, await Own(objects, [.. Grade(11), .. Layers(0.16), Value("minWall", "1.2"), .. drop]));

        var info = await With();
        test.Is("box 1: gap in height, low", info.Lines[0].Worst!.Low);
        test.Is("box 1: gap in height, high", info.Lines[0].Worst!.High);
        test.Is("box 1: line of the gap in height", info.Lines[0].Verdict);
        test.Is("box 1: line of the lip, no typed drop", info.Lines[1].Verdict);
        test.Is("box 1: drop that is permitted before the lid rubs", info.Lines[1].PermittedDrop);
        test.Is("box 1: the whole, no typed drop", info.Verdict);
        Assert.Equal((box, new MissingValue(box, "lipDrop")), (info.Lines[1].SurfaceBodyId, Assert.Single(info.Lines[1].Missing)));
        foreach (var (drop, rubs) in new[] { ("0", false), ("0.05", false), ("0.07", true), ("0.12", true), ("0.13", true) })
        {
            var lip = (await With(Value("lipDrop", drop))).Lines[1];
            test.Is($"box 1: line of the lip, typed drop {drop}", lip.Verdict);
            Assert.Equal(rubs, lip.CanRub);
        }

        test.Whole([.. test.Names.Where(name => !name.StartsWith("box 1", StringComparison.Ordinal))]);

        // The side on the plate that nobody typed. The lips of the box hang over the lid, and no other side is better.
        var plates = (await With()).Parts.ToDictionary(part => part.BodyId, part => part.PlateFace!);
        Assert.Equal(("-z", true, null), (plates[box].Face!.Element, plates[box].Calculated, plates[box].Reason));
        Assert.Equal(106.4 * 66.4, plates[box].Area, 6);
        var supposed = (await With(Value("lipDrop", "0", "mm", "supposed"))).Lines[1];
        Assert.Equal(("depends", MakingReason.Guessed), (supposed.Verdict, supposed.Reason));
            }

    [NativeManifoldFact]
    public async Task The_Lid_Of_M7_25_Names_The_Face_That_Lies_On_The_Plate()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await Closed(objects);
        var test = MakingCase.Read("M7-25");
        var print = await Own(objects, [.. Grade(11), .. Layers(0.16)]);
        await Way(objects, box, print, Down);
        foreach (var (name, down) in new[] { ("lower", Down), ("top", Up) })
        {
            await Way(objects, lid, print, down);
            var line = (await Check(objects)).Lines[0];
            var plate = line.PlateFaces.Single(face => face.BodyId == lid);
            var layers = LayerHeight.Of(0.2, 0.16)!;
            test.Is($"lid on its {name} face: thickness", (double)layers.Printed(2.4, 2.4).Single());
            test.Is($"lid on its {name} face: gap", Assert.Single(line.PrintedGaps));
            test.Is($"lid on its {name} face: face that the answer names", plate.Face!.Element == "-z" ? "lower face of the lid" : plate.Face.Element == "+z" ? "top face of the lid" : null);
            Assert.False(plate.Calculated);
        }

        test.Whole();
    }

    [Fact]
    public void No_Height_Of_The_Groove_Of_M7_28_Works_With_Layers_Of_020()
    {
        var test = MakingCase.Read("M7-28");
        var exact = PartError.OfClass(0, 0, ValueState.Typed);
        LayeredGap Of(double layer, double height)
        {
            var layers = LayerHeight.Of(0.2, layer)!;
            return new(Math.Round(height - 2.4, 9), Wide, (exact, exact), new((32.4, 32.4), (Math.Round(32.4 + height, 9), Math.Round(32.4 + height, 9)), layers), new((0, 0), (2.4, 2.4), layers));
        }

        var all = Enumerable.Range(0, 41).Select(step => Of(0.2, 2.4 + (0.01 * step))).ToList();
        test.Is("layers of 0.20, groove heights of 2.40 to 2.80: gaps", all.SelectMany(gap => gap.Gaps).Distinct().Order().SequenceEqual([0, 0.2, 0.4]) ? "0, 0.20 and 0.40 only" : null);
        test.Is("layers of 0.20: answer for each height", Verdicts.Token(Assert.Single(all.Select(gap => gap.Word()).Distinct())));
        test.Is("layers of 0.20: what the app says", all.TrueForAll(gap => gap.NoHeightWorks()) ? "no height of the groove works" : null);
        test.Is("layers of 0.16, groove 2.45: gap", Assert.Single(Of(0.16, 2.45).Gaps));
        test.Is("layers of 0.16, groove 2.59: gap", Assert.Single(Of(0.16, 2.59).Gaps));
        var middle = Of(0.16, 2.44);
        test.Is("layers of 0.16, groove 2.44: low gap", middle.Gaps[0]);
        test.Is("layers of 0.16, groove 2.44: high gap", middle.Gaps[^1]);
        test.Is("layers of 0.16, groove 2.44: answer", Verdicts.Token(middle.Word()));
        test.Whole();
        Assert.False(middle.NoHeightWorks());
    }

    public static TheoryData<string, int, bool> Processes => new() { { "IT9", 9, false }, { "IT11", 11, false }, { "IT11 with layers of 0.16", 11, true }, { "IT14", 14, false } };

    // M7-23 in the app: the catch of box 1 with each process, and the line of CheckMaking that gives its word.
    [NativeManifoldTheory]
    [MemberData(nameof(Processes))]
    public async Task The_Catch_Of_M7_23_With_Each_Process(string name, int grade, bool hasLayers)
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await CheckCatchTests.Made(objects);
        var question = await CheckCatchTests.Asked(objects, lid, box);
        await CheckCatchTests.Printed(objects, box);
        var test = MakingCase.Read("M7-23");

        // A sheet with a wall of the print has layers, so its parts have a side on the plate.
        var process = await Own(objects, [.. Grade(grade), .. hasLayers ? Layers(0.16) : [], Value("minWall", "1.2")]);
        await Way(objects, box, process, Down);
        await Way(objects, lid, process, Down);
        foreach (var (filling, words) in new[] { (null, "filling not known"), ("full", "printed full") })
        {
            await CheckCatchTests.Printed(objects, lid, filling);
            var info = await objects.Asked<CatchCheckInfo>(new CheckCatchQuery { StrengthCheckId = question });
            double? Number(string line, string number, bool low) => info.Lines.Single(l => l.Name == line).Numbers.Single(n => n.Name == number) is var found && low ? found.Low : found.High;
            test.Is($"{name}: lowest hold, {words}", Number(CatchWords.Falls, CatchWords.Hold, true));
            string Worst(IEnumerable<string> lines) => Verdicts.Token(Verdicts.Worst([.. lines.Select(Verdicts.Of)]));
            var others = info.Lines.Where(line => line.Name is not (CatchWords.Contents or CatchWords.Falls)).Select(line => line.Verdict).ToList();
            var falls = info.Lines.Single(line => line.Name == CatchWords.Falls);

            // The case gives the word of the law for each filling. CheckCatch asks for the filling before it says more than "depends" (ADR-0814), so the word of
            // the law comes here from its numbers.
            if (filling is null)
            {
                Assert.Equal(("depends", name == "IT14" ? falls.Reason : CatchWords.Filling), (falls.Verdict, falls.Reason));
                var holds = Number(CatchWords.Falls, CatchWords.Hold, true) >= 1.2 * Number(CatchWords.Falls, CatchWords.Weight, false);
                test.Is($"{name}: line of the catch, {words}", Worst([holds ? "good" : "depends", .. others]));
                continue;
            }

            var word = Worst([falls.Verdict, .. others]);
            test.Is($"{name}: line of the catch, {words}", word);
            test.Is($"{name}: highest opening force", Number(CatchWords.Opens, CatchWords.OpeningForce, false));
            test.Is($"{name}: highest stretch", 100 * Number(CatchWords.Breaks, CatchWords.Stretch, false));

            // How the arm lies in its layers is known only with their thickness.
            if (grade != 11)
                continue;
            var made = Assert.Single((await Check(objects)).Catches);
            Assert.Equal((question, hasLayers ? word : "not-verified"), (made.StrengthCheckId, made.Verdict));
            Assert.Equal(hasLayers ? [] : [new MissingValue(lid, "layer"), new MissingValue(lid, "firstLayer")], made.Missing.OrderByDescending(missing => missing.Key));
        }

        test.Whole([.. test.Names.Where(answer => !answer.StartsWith(name + ":", StringComparison.Ordinal))]);
    }

    [NativeManifoldFact]
    public async Task The_Weight_Of_The_Lid_Of_M7_23_In_Its_Layers()
    {
        using var objects = new PlantedObjects();
        var test = MakingCase.Read("M7-23");

        // The weight of the drawn lid, with its two arms and its finger notch, and of the same lid in layers.
        var drawn = await objects.Solid(await objects.Catches(await objects.Lid1(62.87)));
        double Weight(double volume) => volume * 1.24e-6 * 9.81;
        test.Is("weight of the lid", Weight(drawn.Volume().ToDouble()));
        var layered = LayerHeight.Of(0.2, 0.16)!.Volume(PlateFaces.PiecesOf(drawn), Down);
        test.Is("weight of the lid, 2.44 thick", Weight(layered.Low!.Value));
        Assert.Equal(layered.Low.Value, layered.High!.Value, 6);
        test.Whole([.. test.Names.Where(answer => Processes.Any(process => answer.StartsWith(process[0] + ":", StringComparison.Ordinal)))]);
    }

    // Second way: whole micrometres, and a printed height is one of those that are the nearest in the list of all heights.
    [Fact]
    public void The_Word_Of_The_Layers_Agrees_With_Whole_Numbers()
    {
        var random = new Random(73);
        var seen = new Dictionary<(string, bool), int>();
        for (var round = 0; round < 4000; round++)
        {
            int first = random.Next(4, 16) * 20, layer = random.Next(2, 15) * 20, low = random.Next(0, 60) * 10, slot = random.Next(5, 90) * 10;
            int tongue = Math.Max(10, slot + (random.Next(-20, 6) * 10)), min = random.Next(-5, 20) * 10, max = min + (random.Next(0, 40) * 10), best = random.Next(0, 4) * 10, worst = best + (random.Next(0, 5) * 10);
            var (insideLayers, outsideLayers) = (random.Next(4) > 0, random.Next(4) > 0);
            var all = Enumerable.Range(0, 200).Select(n => first + (n * layer)).Prepend(0).ToList();
            List<int> Near(int z)
            {
                var near = all.Min(h => Math.Abs(h - z));
                return [.. all.Where(h => Math.Abs(h - z) == near)];
            }

            var slots = insideLayers ? Near(low).SelectMany(a => Near(low + slot).Select(b => b - a)).ToList() : [slot];
            var tongues = outsideLayers ? Near(tongue).ToList() : [tongue];
            int Of(int gap) => gap - (2 * worst) >= min && gap + (2 * worst) <= max ? 0 : gap - (2 * best) >= min && gap + (2 * best) <= max ? 1 : 2;
            var words = slots.SelectMany(a => tongues.Select(b => Of(a - b))).Distinct().ToList();
            var expected = slots.Concat(tongues).Any(size => size <= 0) ? Verdict.NotVerified
                : words.Count > 1 || words[0] == 1 ? Verdict.Depends : words[0] == 0 ? Verdict.Good : Verdict.Refused;
            var none = insideLayers && Near(low).All(a => all.Where(b => b > a).All(b => tongues.TrueForAll(c => Of(b - a - c) == 2)));

            var layers = LayerHeight.Of(first / 1000.0, layer / 1000.0);
            var error = PartError.OfClass(best / 1000.0, worst / 1000.0, ValueState.Typed);
            (double, double) At(int z) => (z / 1000.0, z / 1000.0);
            var mine = new LayeredGap((slot - tongue) / 1000.0, new FitRange(min / 1000.0, max / 1000.0), (error, error),
                new(At(low), At(low + slot), insideLayers ? layers : null), new(At(0), At(tongue), outsideLayers ? layers : null));

            Assert.True((expected, none) == (mine.Word(), mine.NoHeightWorks()), $"{first} {layer} {low} {slot} {tongue} {min} {max} {best} {worst}: {mine.Word()} {mine.NoHeightWorks()}, not {expected} {none}");
            Assert.Equal(slots.SelectMany(a => tongues.Select(b => a - b)).Distinct().Order(), mine.Gaps.Select(gap => (int)Math.Round(gap * 1000)));
            var key = (Verdicts.Token(expected), none);
            seen[key] = seen.GetValueOrDefault(key) + 1;
        }

        Assert.True(seen.Count >= 6 && seen.Values.Min() >= 20, string.Join(' ', seen));
    }

    // Second way: a part of cubes. Each side is tried, and the cubes count what hangs and what lies on the plate.
    [Fact]
    public void The_Start_Face_Is_The_Best_Of_All_Sides_Of_Small_Parts()
    {
        var random = new Random(7);
        (int X, int Y, int Z)[] ways = [(0, 0, -1), (-1, 0, 0), (0, -1, 0), (0, 1, 0), (1, 0, 0), (0, 0, 1)];
        var chosen = new HashSet<(int, int, int)>();
        for (var round = 0; round < 1500; round++)
        {
            var cubes = Enumerable.Range(0, 27).Where(_ => random.Next(5) < 2).Select(n => (X: n % 3, Y: n / 3 % 3, Z: n / 9)).DefaultIfEmpty((X: 0, Y: 0, Z: 0)).ToHashSet();
            var pieces = new List<SurfacePiece>();
            foreach (var cube in cubes)
            {
                foreach (var way in ways.Where(way => !cubes.Contains((cube.X + way.X, cube.Y + way.Y, cube.Z + way.Z))))
                    pieces.Add(Square(cube, way));
            }

            // From the best side to the worst: what hangs, what lies on the plate, then the order of the list, which is the order of the rule for equal sides.
            int Level((int X, int Y, int Z) cube, (int X, int Y, int Z) way) => (cube.X * way.X) + (cube.Y * way.Y) + (cube.Z * way.Z);
            var best = ways.Select((way, order) => (Way: way, Order: order, Plate: cubes.Max(cube => Level(cube, way)))).Select(side => (side.Way, side.Order,
                    Hanging: cubes.Count(cube => Level(cube, side.Way) < side.Plate && !cubes.Contains((cube.X + side.Way.X, cube.Y + side.Way.Y, cube.Z + side.Way.Z))),
                    Area: cubes.Count(cube => Level(cube, side.Way) == side.Plate)))
                .OrderBy(side => side.Hanging).ThenByDescending(side => side.Area).ThenBy(side => side.Order).First();

            var mine = StartFace.Of(pieces, (_, _, _) => 0)!;
            Assert.Equal((((double)best.Way.X, (double)best.Way.Y, (double)best.Way.Z), (double)best.Hanging, (double)best.Area), (mine.Down, mine.Hanging, mine.Area));
            chosen.Add(best.Way);
        }

        Assert.Equal(6, chosen.Count);
    }

    private static SurfacePiece Square((int X, int Y, int Z) cube, (int X, int Y, int Z) way)
    {
        double[] low = [cube.X, cube.Y, cube.Z], normal = [way.X, way.Y, way.Z];
        var axis = Array.FindIndex(normal, part => part != 0);
        low[axis] += normal[axis] > 0 ? 1 : 0;
        (double, double, double) Corner(int a, int b)
        {
            double[] at = [.. low];
            (at[(axis + 1) % 3], at[(axis + 2) % 3]) = (at[(axis + 1) % 3] + a, at[(axis + 2) % 3] + b);
            return (at[0], at[1], at[2]);
        }

        return new([Corner(0, 0), Corner(1, 0), Corner(1, 1), Corner(0, 1)], (way.X, way.Y, way.Z), (axis * 10) + (int)low[axis] + (normal[axis] > 0 ? 100 : 0), true);
    }

    // Second way for slopes: a bar with a convex section of whole numbers, and the test of 45 degrees is exact.
    [Fact]
    public void The_Start_Face_Of_A_Slanted_Bar_Is_The_Best_Of_All()
    {
        var random = new Random(45);
        var sides = 0;
        for (var round = 0; round < 1500; round++)
        {
            var section = Hull([.. Enumerable.Range(0, random.Next(3, 9)).Select(_ => (random.Next(0, 7), random.Next(0, 7)))]);
            if (section.Count < 3)
                continue;
            var length = random.Next(1, 12);
            var edges = section.Select((from, i) => (From: from, To: section[(i + 1) % section.Count])).Select(e => (e.From, e.To, N: (X: e.To.Y - e.From.Y, Y: e.From.X - e.To.X))).ToList();
            double Long((int X, int Y) v) => Math.Sqrt((v.X * v.X) + (v.Y * v.Y));
            var pieces = new List<SurfacePiece>
            {
                new([.. section.Select(p => ((double)p.X, (double)p.Y, 0.0)).Reverse()], (0, 0, -1), 0, true),
                new([.. section.Select(p => ((double)p.X, (double)p.Y, (double)length))], (0, 0, 1), 1, true),
            };
            pieces.AddRange(edges.Select((e, i) => new SurfacePiece([(e.From.X, e.From.Y, 0), (e.To.X, e.To.Y, 0), (e.To.X, e.To.Y, length), (e.From.X, e.From.Y, length)], (e.N.X / Long(e.N), e.N.Y / Long(e.N), 0), i + 2, true)));
            var cap = 0.5 * edges.Sum(e => (e.From.X * e.To.Y) - (e.To.X * e.From.Y));
            var found = edges.Select(e => (Hanging: edges.Where(o => o != e && (o.N.X * e.N.X) + (o.N.Y * e.N.Y) is > 0 and var dot && 2 * dot * dot > ((o.N.X * o.N.X) + (o.N.Y * o.N.Y)) * ((e.N.X * e.N.X) + (e.N.Y * e.N.Y)))
                .Sum(o => Long(o.N) * length), Area: Long(e.N) * length)).Append((Hanging: 0, Area: cap)).ToList();
            var best = found.Where(side => side.Hanging == 0).Max(side => side.Area);

            var mine = StartFace.Of(pieces, (_, _, _) => 0)!;
            Assert.Equal((0.0, best), (mine.Hanging, Math.Round(mine.Area, 9) == Math.Round(best, 9) ? best : mine.Area));
            sides += mine.Face > 1 ? 1 : 0;
            for (var i = 0; i < edges.Count; i++)
                Assert.Equal(found[i].Hanging, StartFace.On(pieces, pieces[i + 2].Normal, (_, _, _) => 0)!.Hanging, 6);
        }

        Assert.True(sides > 200, $"{sides}");
    }

    private static List<(int X, int Y)> Hull(List<(int X, int Y)> points)
    {
        var sorted = points.Distinct().Order().ToList();
        List<(int X, int Y)> Half(IEnumerable<(int X, int Y)> way)
        {
            var line = new List<(int X, int Y)>();
            foreach (var p in way)
            {
                while (line.Count > 1 && ((line[^1].X - line[^2].X) * (p.Y - line[^2].Y)) - ((line[^1].Y - line[^2].Y) * (p.X - line[^2].X)) <= 0)
                    line.RemoveAt(line.Count - 1);
                line.Add(p);
            }

            return line[..^1];
        }

        return sorted.Count < 3 ? sorted : [.. Half(sorted), .. Half(Enumerable.Reverse(sorted))];
    }

    // A round face can come under the plate that the flat faces give. Then no face is sure, and no height has a word.
    [NativeManifoldFact]
    public async Task A_Face_That_The_Method_Does_Not_Know_Gives_No_Word_And_Its_Name()
    {
        using var objects = new PlantedObjects();
        var print = await Own(objects, [.. Grade(11), .. Layers(0.16)]);
        async Task<PartCheck> Of(Guid body, (double, double, double)? down = null)
        {
            await Way(objects, body, print, down);
            return Assert.Single((await objects.Asked<MakingCheckInfo>(new CheckMakingQuery { BodyIds = $"{body}" })).Parts);
        }

        // A round bar stands on its flat end, and a round face of a plate goes only to its side.
        var bar = (await Of(await objects.Bar(20, 0, 0, 0, 30))).PlateFace!;
        Assert.Equal((null, true, true), (bar.Reason, bar.Calculated, bar.Area > 300));

        // The round side of a bar has no flat face.
        var side = (await Of(await objects.Bar(20, 100, 0, 0, 30), (1, 0, 0))).PlateFace!;
        Assert.Equal((MakingReason.NoPlateFace, null), (side.Reason, side.Face));

        // A bar that lies in a block and comes under its lower face by less than its facets show: a flat face is there, and the round one is named.
        SurfacePiece Flat((double X, double Y, double Z) normal, int face, bool isFlat, params (double, double, double)[] points) => new(points, normal, face, isFlat);
        SurfacePiece[] pieces = [Flat((0, 0, -1), 4, true, (0, 0, 0), (0, 1, 0), (1, 1, 0), (1, 0, 0)), Flat((0, 0, -1), 9, false, (2, 0, 0.001), (2, 1, 0.001), (3, 1, 0.001))];
        Assert.Equal((4, (int?)9), (StartFace.On(pieces, (0, 0, -1), (_, _, _) => 0.0005) is { } known ? known.Face : -1, StartFace.On(pieces, (0, 0, -1), (_, _, _) => 0.0005)!.Unknown));
        Assert.Null(StartFace.On(pieces, (0, 0, -1), (_, _, _) => -0.0005)!.Unknown);
    }

    // The same gap in height has a word on the floor of the box, and none when a round bar comes out of this floor.
    [NativeManifoldFact]
    public async Task A_Round_Face_Under_The_Floor_Takes_The_Word_Of_The_Height_Away()
    {
        using var objects = new PlantedObjects();
        var print = await Own(objects, [.. Grade(11), .. Layers(0.16)]);
        var (box, lid) = await Closed(objects);
        await Way(objects, lid, print, Down);
        await Way(objects, box, print, Down);
        Assert.Equal("good", (await Check(objects)).Lines[0].Verdict);

        // The bar lies on one flat of its drawing. The floor is in the middle between this flat and the true round face,
        // so no facet comes out of the floor.
        var bar = await objects.Bar(5, 0, 0, 0, 20);
        var step = Math.PI / (await objects.Solid(bar)).Polygons.SelectMany(polygon => polygon.Vertices).Select(FlatGap.Point.Of).Where(point => point.Z < 1).Distinct().Count();
        var (cos, sin) = (Math.Sqrt(0.5) * Math.Cos(step / 2), Math.Sqrt(0.5) * Math.Sin(step / 2));
        var lying = await objects.Made(new RotateCommand { BodyId = bar, Qw = cos, Qx = sin, Qy = cos, Qz = sin });
        box = await objects.Joined(box, await objects.Moved(lying, 40, 30, (2.5 * (1 + Math.Cos(step)) / 2)));
        await Material(objects, box);
        await Way(objects, box, print, Down);
        var line = (await Check(objects)).Lines.First(line => line.FitId is not null);
        var plate = Assert.Single(line.PlateFaces, plate => plate.BodyId == box);
        Assert.Equal((MakingReason.NoPlateFace, true, true), (plate.Reason, plate.Face is not null, plate.UnknownFace is not null));
        Assert.Equal(("not-verified", MakingReason.NoPlateFace, 0), (line.Verdict, line.Reason, line.PrintedGaps.Count));
    }

    // The bar has no facet on the block: all of them are inside, and its true face comes 0.021 mm under the floor.
    [NativeManifoldTheory]
    [InlineData(0.9, true)]
    [InlineData(0.0, false)]
    public async Task A_Round_Face_With_No_Facet_Can_Come_Under_The_Floor(double part, bool isUnder)
    {
        using var objects = new PlantedObjects();
        var print = await Own(objects, [.. Grade(11), .. Layers(0.16)]);
        var bar = await objects.Bar(39, 0, 0, 0, 60);
        var step = Math.PI / (await objects.Solid(bar)).Polygons.SelectMany(polygon => polygon.Vertices).Select(FlatGap.Point.Of).Where(point => point.Z < 1).Distinct().Count();
        var (cos, sin) = (Math.Sqrt(0.5) * Math.Cos(step / 2), Math.Sqrt(0.5) * Math.Sin(step / 2));
        var lying = await objects.Made(new RotateCommand { BodyId = bar, Qw = cos, Qx = sin, Qy = cos, Qz = sin });
        var under = 19.5 * (1 - Math.Cos(step)) * part;
        var body = await objects.Joined(await objects.Block(0, 100, 0, 100, 0, 60), await objects.Moved(lying, 20, 50, 19.5 - under));
        await Way(objects, body, print, Down);
        var plate = Assert.Single((await Check(objects)).Parts, made => made.BodyId == body).PlateFace!;
        Assert.Equal((isUnder ? MakingReason.NoPlateFace : null, isUnder), (plate.Reason, plate.UnknownFace is not null));
    }

    // A cut took the low end of a tilted bar away, and the rest comes 0.021 mm under the floor with no facet there. The whole bar goes 4 mm under it or more.
    [NativeManifoldTheory]
    [InlineData(20.0)]
    [InlineData(-20.0)]
    public async Task A_Cut_Round_Face_Can_Come_Under_The_Floor(double start)
    {
        using var objects = new PlantedObjects();
        var print = await Own(objects, [.. Grade(11), .. Layers(0.16)]);
        var bar = await objects.Bar(39, 0, 0, 0, 160);
        var step = Math.PI / (await objects.Solid(bar)).Polygons.SelectMany(polygon => polygon.Vertices).Select(FlatGap.Point.Of).Where(point => point.Z < 1).Distinct().Count();
        var under = 19.5 * (1 - Math.Cos(step)) * 0.9;
        var angle = Math.Atan(0.05);
        var (cos, sin) = (Math.Sqrt(0.5) * Math.Cos(step / 2), Math.Sqrt(0.5) * Math.Sin(step / 2));
        var (c, t) = (Math.Cos(angle / 2), Math.Sin(angle / 2));
        var tilted = await objects.Made(new RotateCommand { BodyId = bar, Qw = (c - t) * cos, Qx = (c + t) * sin, Qy = (c + t) * cos, Qz = (c - t) * sin });
        var placed = await objects.Moved(tilted, start, 50, (19.5 / Math.Cos(angle)) - under + ((80 - start) * 0.05));
        var rest = await objects.Cut(placed, await objects.Block(80, 300, -50, 150, -100, 100));
        var body = await objects.Joined(await objects.Block(0, 100, 0, 100, 0, 60), rest);
        Assert.InRange((await objects.Solid(body)).Polygons.Min(polygon => polygon.Vertices.Min(vertex => FlatGap.Point.Of(vertex).Z)), -1e-9, 1e-9);
        await Way(objects, body, print, Down);
        var plate = Assert.Single((await Check(objects)).Parts, made => made.BodyId == body).PlateFace!;
        Assert.Equal((MakingReason.NoPlateFace, true), (plate.Reason, plate.UnknownFace is not null));
    }

    // A hole through the plate, a round pin whose low end is cut away, a round edge with a radius of 8 mm on a plate of 10 mm: they do not come under the floor.
    [NativeManifoldFact]
    public async Task Round_Faces_That_Stay_Above_The_Floor_Keep_The_Face()
    {
        using var objects = new PlantedObjects();
        var print = await Own(objects, [.. Grade(11), .. Layers(0.16)]);
        var pin = await objects.Cut(await objects.Bar(10, 20, 20, -30, 60), await objects.Block(-50, 100, -50, 100, -50, 0));
        var block = await objects.Made(new CreateBoxCommand { SizeX = 100, SizeY = 100, SizeZ = 10 });
        var rounded = await objects.Made(new RoundEdgesCommand { BodyId = block, Edges = $"face:{block}:+x,face:{block}:+z", Radius = 8 });
        var body = await objects.Joined(await objects.Moved(rounded, 50, 50, 5), pin);
        body = await objects.Cut(body, await objects.Bar(6, 60, 60, -20, 40));
        await Way(objects, body, print, Down);
        var plate = Assert.Single((await Check(objects)).Parts, made => made.BodyId == body).PlateFace!;
        Assert.Null(plate.Reason);
    }

    [NativeManifoldFact]
    public async Task A_Printed_Lid_With_No_Layer_In_Its_Process_Has_No_Good_Catch()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await CheckCatchTests.Made(objects);
        var question = await CheckCatchTests.Asked(objects, lid, box, "0");
        await CheckCatchTests.Printed(objects, box);
        await CheckCatchTests.Printed(objects, lid);
        var process = await Own(objects, Grade(9));
        await Way(objects, box, process, Down);
        await Way(objects, lid, process, Down);
        Assert.Contains(CatchWords.LayerHeight, (await objects.Asked<CatchCheckInfo>(new CheckCatchQuery { StrengthCheckId = question })).Unverified);
        var made = Assert.Single((await Check(objects)).Catches);
        Assert.Equal(("not-verified", "firstLayer, layer"), (made.Verdict, string.Join(", ", made.Missing.Select(value => value.Key))));
    }

    [NativeManifoldFact]
    public async Task No_Layer_Is_Good_While_The_Material_Is_Missing()
    {
        using var objects = new PlantedObjects();
        var print = await Own(objects, [.. Grade(11), Value("firstLayer", "0.2")]);
        var (box, lid) = await Closed(objects);
        foreach (var body in new[] { box, lid })
            await Way(objects, body, print, Down);
        Assert.NotEmpty((await Check(objects)).Lines[0].Layers);
        Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(new SetBodyMaterialCommand { BodyId = lid })).Status);
        Assert.Empty((await Check(objects)).Lines[0].Layers);
    }
}
