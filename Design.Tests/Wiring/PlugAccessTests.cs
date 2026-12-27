using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Electric;
using Design.Tests.Geometry;
using Design.Values;

namespace Design.Tests.Wiring;

// ADR-0828 items 1 to 5 (row S5.12, TASK-1661): the straight way of a mounted plug, and a round hole.
public sealed class PlugAccessTests
{
    private const string Pins = "a plus, b minus, c none";
    private const string Plug = "j a b c plugX=0 plugY=0 plugZ=0 plugOut=+x plugUp=+z plugLength=10 plugWidth=9.8 plugHeight=5.7";

    internal sealed class Bench
    {
        public WiringProject Project { get; } = WiringProject.WithRealBodies();
        public Guid Part { get; private set; }

        // A part of one box, with its body and its three wires. Turn puts each body at another place, all together.
        public static async Task<Bench> Of(string connector = Plug, double[]? centre = null, double[]? size = null, int wires = 3, string state = "published", Turn? turn = null)
        {
            Bench bench = new();
            (centre, size) = (centre ?? [-5, 0, 0], size ?? [10, 20, 10]);
            var shape = "\"shape\":[{\"form\":\"box\"," + string.Concat("xyz".Select((axis, i) => $"\"{axis}\":\"{centre[i]}\",\"size{char.ToUpperInvariant(axis)}\":\"{size[i]}\",")) + $"\"state\":\"{state}\",\"source\":\"test\"}}],";
            var sheet = await bench.Project.Sheet(WiringProject.Text("card", Pins, connectors: connector, state: state, more: shape).Replace("\"removable\":\"true\"", "\"removable\":true", StringComparison.Ordinal));
            bench.Part = await bench.Project.Applied(new AddComponentCommand { ComponentName = "Card", SheetId = sheet }, "componentId");
            await bench.Project.Applied(new SetComponentBodyCommand { ComponentId = bench.Part, BodyId = await bench.Box(centre, size, turn) });
            var wire = await bench.Project.Sheet(WiringProject.Text("wire", values: "outerDiameter 1.7 mm"));
            var other = await bench.Project.Part("card", Pins);
            foreach (var pin in new[] { "a", "b", "c" }.Take(wires))
                await bench.Project.Wire(bench.Part, pin, other, pin, wire);
            return bench;
        }

        public async Task<Guid> Box(double[] centre, double[] size, Turn? turn = null)
            => await Moved(await Project.Applied(new CreateBoxCommand { SizeX = size[0], SizeY = size[1], SizeZ = size[2] }, "bodyId"), centre, turn);

        public async Task<Guid> Moved(Guid body, double[] centre, Turn? turn = null)
        {
            body = await Project.Applied(new TranslateCommand { BodyId = body, Dx = centre[0], Dy = centre[1], Dz = centre[2] }, "bodyId");
            if (turn is not { } to)
                return body;
            body = await Project.Applied(new RotateCommand { BodyId = body, Qw = to.W, Qx = to.X, Qy = to.Y, Qz = to.Z }, "bodyId");
            return await Project.Applied(new TranslateCommand { BodyId = body, Dx = 7, Dy = -31, Dz = 12.5 }, "bodyId");
        }

        public async Task<Guid> Body() => (await Project.Session.Query<ComponentsInfo>(new GetComponentsQuery())).Result!.Components.Single(entry => entry.Component.Id == Part).LiveBodyId!.Value;

        public async Task<PlugAccessInfo> Ask(double? hole = null, string? away = null)
            => (await Project.Session.Query<PlugAccessInfo>(new CheckPlugAccessQuery { ComponentId = Part, ConnectorId = "j", HoleDiameter = hole, AwayBodyIds = away })).Result!;
    }

    internal readonly record struct Turn(double W, double X, double Y, double Z);

    [NativeManifoldFact]
    public async Task Cases_29_And_30_Have_Their_Answers()
    {
        var bench = await Bench.Of(Plug + " removable=true");
        var (twelve, ten, four) = ((await bench.Ask(12)).Hole!, (await bench.Ask(10)).Hole!, (await bench.Ask(4)).Hole!);
        ElectricCase.Check("ELE-29", new()
        {
            ["diagonal of the housing"] = twelve.PlugDiagonal!.Value,
            ["hole of 12 mm: plug"] = Verdicts.Of(twelve.PlugVerdict),
            ["hole of 10 mm: plug"] = Verdicts.Of(ten.PlugVerdict),
            ["diameter of the three wires together"] = twelve.WiresDiameter!.Value,
            ["hole of 4 mm: wires with no plug"] = Verdicts.Of(four.WiresVerdict),
        });
        Assert.Equal(("good", null, "refused", "wire-then-plug"), (twelve.Verdict, twelve.WayOut, ten.Verdict, ten.WayOut));

        var free = await bench.Ask();
        var wall = await bench.Box([16, 0, 0], [2, 40, 40]);
        var blocked = await bench.Ask();
        ElectricCase.Check("ELE-30", new()
        {
            ["variant A: travel until the plug touches the wall"] = blocked.Way.Travel!.Value,
            ["variant A: word"] = Verdicts.Of(blocked.Verdict),
            ["variant B: word"] = Verdicts.Of(free.Verdict),
        });
        Assert.Equal(("free", "blocked", wall, "good"), (free.Way.Reason, blocked.Way.Reason, Assert.Single(blocked.Way.BodyIds), (await bench.Ask(away: $"{wall}")).Verdict));
    }

    // The judge of the straight way: boxes along the axes, with intervals of numbers and no solid. The sides of an obstacle are never on a limit. One half of the projects is turned.
    [NativeManifoldFact]
    public async Task Random_Boxes_Have_The_Answer_Of_The_Intervals()
    {
        Random random = new(512);
        Dictionary<string, int> seen = [];
        for (var i = 0; i < 60; i++)
        {
            double[] Numbers(int from, int to) => [.. Enumerable.Range(0, 3).Select(_ => (double)random.Next(from, to))];
            var (partCentre, partSize, start, plug) = (Numbers(-3, 4), Numbers(2, 12), Numbers(-6, 7), Numbers(2, 8));
            var (way, sign) = (random.Next(3), random.Next(2) == 0 ? 1 : -1);
            var up = (way + random.Next(1, 3)) % 3;
            var across = 3 - way - up;
            Turn? turn = i % 2 == 0 ? null : new(random.Next(1, 5), random.Next(-3, 4), random.Next(-3, 4), random.Next(-3, 4));
            var text = $"j a plugX={start[0]} plugY={start[1]} plugZ={start[2]} plugOut={(sign > 0 ? '+' : '-')}{"xyz"[way]} plugUp=-{"xyz"[up]} plugLength={plug[way]} plugWidth={plug[across]} plugHeight={plug[up]}";
            var bench = await Bench.Of(text, partCentre, partSize, 0, turn: turn);
            // How far material goes into the way: from one distance to another one, along the way out. Null: beside it.
            (double From, double To)? In(double[] centre, double[] size)
            {
                if (new[] { up, across }.Any(axis => Math.Abs(centre[axis] - start[axis]) >= (size[axis] + plug[axis]) / 2))
                    return null;
                var middle = sign * (centre[way] - start[way]);
                return (middle - size[way] / 2, middle + size[way] / 2);
            }

            var length = plug[way];
            double? least = null;
            for (var k = random.Next(4); k > 0; k--)
            {
                double[] centre = [.. Numbers(-10, 11).Select(number => number + 0.25)], size = [.. Numbers(2, 13)];
                await bench.Box(centre, size, turn);
                if (In(centre, size) is var (from, to) && to > 0 && from < 2 * length)
                    least = Math.Min(least ?? double.MaxValue, Math.Max(0, from - length));
            }

            var own = In(partCentre, partSize) is var (low, high) && high > length && low < 2 * length;
            var expected = least is not null ? "blocked" : own ? "own-shape" : "free";
            var answer = (await bench.Ask()).Way;
            Assert.True(expected == answer.Reason && Math.Abs((least ?? 0) - (answer.Travel ?? 0)) < 1e-6, $"{i}: {expected} {least}, {answer}");
            seen[expected] = seen.GetValueOrDefault(expected) + 1;
        }

        Assert.True(seen.Count == 3 && seen.Values.All(count => count >= 5), string.Join(", ", seen));
    }

    [NativeManifoldFact]
    public async Task What_Nobody_Knows_Is_Never_Good()
    {
        async Task<(string, string, string)> Answer(Bench bench, double? hole = null)
        {
            var info = await bench.Ask(hole);
            return (info.Verdict, info.Way.Reason, string.Join(' ', info.Inputs.Select(input => input.Key)));
        }

        Assert.Equal(("not-verified", "place-unknown", "connector j plugLength"), await Answer(await Bench.Of(Plug.Replace(" plugLength=10", "", StringComparison.Ordinal))));
        Assert.Equal(("depends", "free", "connector j shape"), await Answer(await Bench.Of(state: "supposed")));
        // The body of the part itself is never away. A second part with a supposed size is 0.1 mm behind the way.
        var bench = await Bench.Of();
        var own = await bench.Project.Session.Query<PlugAccessInfo>(new CheckPlugAccessQuery { ComponentId = bench.Part, ConnectorId = "j", AwayBodyIds = $"{await bench.Body()}" });
        Assert.Equal("E-COMPONENT-INVALID", own.Error?.Code);
        var near = await bench.Box([21.1, 0, 0], [2, 9, 9]);
        Assert.Equal(("good", "free", ""), await Answer(bench));
        var shape = "\"shape\":[{\"form\":\"box\",\"x\":\"0\",\"y\":\"0\",\"z\":\"0\",\"sizeX\":\"2\",\"sizeY\":\"9\",\"sizeZ\":\"9\",\"state\":\"supposed\",\"source\":\"test\"}],";
        var second = await bench.Project.Applied(new AddComponentCommand { ComponentName = "Second", SheetId = await bench.Project.Sheet(WiringProject.Text("card", Pins, more: shape)) }, "componentId");
        await bench.Project.Applied(new SetComponentBodyCommand { ComponentId = second, BodyId = near });
        Assert.Equal(("depends", "free", "shape"), await Answer(bench));
        Assert.Equal("good", (await bench.Ask(away: $"{near}")).Verdict);
        // Another box than the one of the sheet does not say how the part is turned.
        bench = await Bench.Of();
        await bench.Project.Applied(new SetComponentBodyCommand { ComponentId = bench.Part, BodyId = await bench.Box([-5, 0, 0], [20, 10, 10]) });
        Assert.Equal(("not-verified", "place-unknown", ""), await Answer(bench));
        // One wire of three, and no wire.
        Assert.Equal(("depends", "free", ""), await Answer(await Bench.Of(Plug.Replace("9.8", "1", StringComparison.Ordinal).Replace("5.7", "1", StringComparison.Ordinal), wires: 1), 2));
        Assert.Equal(("not-verified", "free", ""), await Answer(await Bench.Of(wires: 0), 12));
        // A round body: its facets are inside the true surface, so a place between the two depends.
        bench = await Bench.Of();
        await bench.Moved(await bench.Project.Applied(new CreateCylinderCommand { Radius = 20, Height = 40 }, "bodyId"), [15, 24.90001, 0]);
        Assert.Equal(("depends", "near", ""), await Answer(bench));
        // The same, when the round body is a part of the electric part.
        bench = await Bench.Of(size: [10, 60, 10]);
        var round = await bench.Moved(await bench.Project.Applied(new CreateCylinderCommand { Radius = 20, Height = 40 }, "bodyId"), [15, 24.90001, 0]);
        await bench.Project.Applied(new UnionCommand { FirstBodyId = await bench.Body(), SecondBodyId = round }, "bodyId");
        Assert.Equal(("depends", "own-shape", ""), await Answer(bench));
    }

    [NativeManifoldFact]
    public async Task A_Wrong_Place_Is_Refused()
    {
        WiringProject project = new();
        foreach (var (wrong, reason) in new[] { ("plugOut=x", "'x' is not in the list"), ("plugOut=+x plugUp=-x", "along one axis"), ("plugLength=0", "plugLength") })
            await project.Refused(DiagnosticCodeOfSheet, reason, new AddDataSheetCommand { Sheet = WiringProject.Text("card", Pins, connectors: "j a " + wrong) });
    }

    private const string DiagnosticCodeOfSheet = "E-DATA-SHEET-INVALID";

    // Each upper limit is good, and one step above it is not. From 8 wires the circle has two sides.
    [Theory]
    [InlineData(1, 1.7, 1.7, Verdict.Good)]
    [InlineData(1, 1.7, 1.69, Verdict.Refused)]
    [InlineData(3, 1.7, 3.6635, Verdict.Depends)]
    [InlineData(8, 1, 4, Verdict.Depends)]
    [InlineData(8, 1, 2.9, Verdict.Refused)]
    [InlineData(20, 1, 100, Verdict.NotVerified)]
    public void Wires_Pass_Together(int count, double wire, double hole, Verdict word) => Assert.Equal(word, Design.Electric.RoundHole.Wires(count, wire, wire, hole));
}
