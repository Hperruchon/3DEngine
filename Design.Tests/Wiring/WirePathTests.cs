using Design.Contracts;
using Design.Contracts.Wiring;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Tests.Electric;
using Design.Tests.Geometry;

namespace Design.Tests.Wiring;

// ADR-0834 (row S5.13, TASK-1669): the drawn path of a wire.
public sealed class WirePathTests
{
    private sealed record Bench(WiringProject Project, Guid Left, Guid Right, Guid Wire)
    {
        // Two parts, a wire of 1.7 mm between them, and two boxes of 10 mm.
        public static async Task<(Bench Bench, Guid A, Guid B)> Of(string? file = null)
        {
            var project = WiringProject.WithRealBodies();
            if (file is not null)
                DocumentFile.Create(project.Session, file);
            var (left, right) = (await project.Part("sensor", "p plus, m minus", "", "c p m"), await project.Part("sensor", "p plus, m minus", "", "c p m"));
            var sheet = await project.Sheet(WiringProject.Text("wire", values: "outerDiameter 1.7 mm"));
            Bench bench = new(project, left, right, await project.Wire(left, "p", right, "p", sheet));
            return (bench, await bench.Box(), await bench.Box());
        }

        public Task<Guid> Box() => Project.Applied(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }, "bodyId");

        public Task<Guid> Draw(string points, string? radius = null, string? slack = null, string? wires = null)
            => Project.Applied(new SetWirePathCommand { ConnectionIds = wires ?? $"{Wire}", Points = points, BendRadius = radius, Slack = slack }, "wirePathId");

        public async Task<IReadOnlyList<WirePathInfo>> Paths() => (await Project.Session.Query<WirePathsInfo>(new GetWirePathsQuery())).Result!.Paths;

        public async Task<WirePathInfo> Path() => Assert.Single(await Paths());

        public async Task Has(params (double X, double Y, double Z)[] places)
        {
            var points = (await Path()).Points;
            Assert.Equal(places.Length, points.Count);
            Assert.All(places.Zip(points), pair => Assert.Equal([pair.First.X, pair.First.Y, pair.First.Z], new[] { pair.Second.X!.Value, pair.Second.Y!.Value, pair.Second.Z!.Value }.Select(number => Math.Round(number, 9) + 0.0)));
        }
    }

    private static string At(Guid body, FormattableString place, bool clamp = false) => FormattableString.Invariant($"{body}:{FormattableString.Invariant(place)}:{(clamp ? "true" : "false")}");

    [NativeManifoldFact]
    public async Task Cases_32_And_33_Have_Their_Lengths()
    {
        var (bench, a, _) = await Bench.Of();
        await bench.Draw($"{At(a, $"0:0:0")}|{At(a, $"100:0:0")}|{At(a, $"100:50:0", true)}", "10");
        var right = await bench.Path();
        await bench.Draw($"{At(a, $"0:0:0")}|{At(a, $"130:0:0")}", "10");
        ElectricCase.Check("ELE-32", new()
        {
            ["distance from the corner to the start of the arc"] = right.Bends[0].ArcStart, ["length of the path"] = right.Length!.Value,
            ["length to cut"] = right.LengthToCut!.Value, ["length to cut of a straight path of 130 mm"] = (await bench.Path()).LengthToCut!.Value,
        });
        await bench.Draw($"{At(a, $"0:0:0")}|{At(a, $"80:0:0")}|{At(a, $"110:{30 * Math.Sqrt(3)}:0")}", "15");
        var sixty = await bench.Path();
        ElectricCase.Check("ELE-33", new()
        {
            ["distance from the corner to the start of the arc"] = sixty.Bends[0].ArcStart, ["length of the arc"] = sixty.Bends[0].ArcLength,
            ["length of the path"] = sixty.Length!.Value, ["length to cut"] = sixty.LengthToCut!.Value,
        });

        // With no typed radius, a wire of 1.7 mm turns with 17 mm.
        await bench.Draw($"{At(a, $"0:0:0")}|{At(a, $"80:0:0")}|{At(a, $"80:80:0")}", slack: "0");
        Assert.Equal((17d, "diameter", 0d), ((await bench.Path()).BendRadius, (await bench.Path()).BendRadiusFrom, (await bench.Path()).Slack));
    }

    // Each step moves the shape of the first box, and its point moves with the matter. The point of the other box stays. Undo reverses the step and the path together.
    [NativeManifoldFact]
    public async Task A_Path_Follows_Its_Parts()
    {
        var (bench, a, b) = await Bench.Of();
        var project = bench.Project;
        await bench.Draw($"{At(a, $"5:0:0")}|{At(b, $"0:0:40", true)}");
        var half = Math.Sqrt(0.5);
        await project.Applied(new PlaceBodyCommand { BodyId = a, Qw = half, Qx = 0, Qy = 0, Qz = half, Dx = 100, Dy = 0, Dz = 0 });
        await bench.Has((100, 5, 0), (0, 0, 40));
        a = await project.Applied(new TranslateCommand { BodyId = a, Dx = 0, Dy = 0, Dz = 7 }, "bodyId");
        await bench.Has((100, 5, 7), (0, 0, 40));
        a = await project.Applied(new RotateCommand { BodyId = a, Qw = half, Qx = 0, Qy = 0, Qz = half }, "bodyId");
        var turned = (await bench.Path()).Points[0];
        await bench.Has((-5, 100, 7), (0, 0, 40));
        var other = await project.Applied(new TranslateCommand { BodyId = await bench.Box(), Dx = 0, Dy = 90, Dz = 7 }, "bodyId");
        await project.Applied(new UnionCommand { FirstBodyId = other, SecondBodyId = a }, "bodyId");
        await bench.Has((-5, 100, 7), (0, 0, 40));
        Assert.NotEqual(turned.BodyId, (await bench.Path()).Points[0].BodyId);
        foreach (var place in new[] { (-5d, 100d, 7d), (-5, 100, 7), (-5, 100, 7), (100, 5, 7), (100, 5, 0), (5, 0, 0) })
        {
            await project.Applied(new UndoCommand());
            await bench.Has(place, (0, 0, 40));
        }

        // A body that leaves keeps its point, and nobody knows the length.
        await project.Applied(new RemoveBodyCommand { BodyId = b });
        var path = await bench.Path();
        Assert.Equal(("body-missing", 1, (double?)null, true), (path.State, path.PointIndex, path.LengthToCut, path.Points[1].BodyMissing));
    }

    // The mirrored copy and the plain copy have points of their own, and they follow the source.
    [NativeManifoldFact]
    public async Task A_Point_On_A_Copy_Follows_The_Source()
    {
        var (bench, a, _) = await Bench.Of();
        var copy = await bench.Project.Applied(new AddInstanceCommand { SourceId = a, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 50, Dz = 0 }, "bodyId");
        var mirror = await bench.Project.Applied(new MirrorBodyCommand { BodyId = a, FeatureId = a, Element = "+x", Mode = "new" }, "bodyId");
        await bench.Draw($"{At(copy, $"5:0:0")}|{At(mirror, $"0:0:5")}|{At(mirror, $"5:60:60")}", "1");
        var before = await bench.Path();
        await bench.Project.Applied(new TranslateCommand { BodyId = a, Dx = 0, Dy = 0, Dz = 7 }, "bodyId");
        var after = await bench.Path();
        // A move step moves the shape in the body, so each copy shows it at its own place.
        Assert.All(before.Points.Zip(after.Points), pair => Assert.Equal((pair.First.X, pair.First.Y, pair.First.Z + 7), (pair.Second.X, pair.Second.Y, pair.Second.Z)));
    }

    [Fact]
    public async Task The_Electric_Check_Takes_The_Drawn_Length()
    {
        const string Awg22 = "ohmPerMetre20 0.053 ohm/m, coreMm2 0.33 mm2, coreDiameter 0.76 mm, outerDiameter 1.7 mm, insulationCelsius 80 C";
        WiringProject project = new();
        var battery = await project.Part("battery", "p plus, m minus", "voltsFull 5 V, voltsEmpty 5 V, ohmLow 0.1 ohm, ohmHigh 0.1 ohm");
        var load = await project.Part("sensor", "p plus voltsMin=4 voltsMax=6, m minus", "amps 1 A");
        var body = await project.Applied(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }, "bodyId");
        var sheet = await project.Sheet(WiringProject.Text("wire", values: Awg22));
        var there = await project.Wire(battery, "p", load, "p", sheet, "150");
        await project.Join(battery, "m", load, "m");
        var typed = await project.Words();
        await project.Applied(new SetConnectionCommand { ConnectionId = there, Carrier = "wire", WireSheetId = sheet, LengthMillimetres = "9000" });
        Assert.NotEqual(typed, await project.Words());
        await project.Applied(new SetWirePathCommand { ConnectionIds = $"{there}", Points = $"{At(body, $"0:0:0")}|{At(body, $"130:0:0")}" }, "wirePathId");
        Assert.Equal(typed, await project.Words());

        // A path with no known length gives no length, also when a length is typed.
        await project.Applied(new RemoveBodyCommand { BodyId = body });
        Assert.Contains("length", await project.Words(), StringComparison.Ordinal);
    }

    [NativeManifoldFact]
    public async Task A_Path_Leaves_With_Its_Last_Wire_And_The_File_Keeps_It()
    {
        var file = Path.Combine(Path.GetTempPath(), $"wire-path-{Guid.NewGuid():N}.3de");
        var project = WiringProject.WithRealBodies();
        try
        {
            var (bench, a, b) = await Bench.Of(file);
            var second = await bench.Project.Wire(bench.Left, "m", bench.Right, "m");
            await bench.Draw($"{At(a, $"5:0:0")}|{At(b, $"0:0:40", true)}", "20", "15", $"{bench.Wire},{second}");
            var before = System.Text.Json.JsonSerializer.Serialize(await bench.Path());
            bench.Project.Session.Close();
            Assert.Empty(await DocumentFile.Open(project.Session, file));
            bench = bench with { Project = project };
            Assert.Equal(before, System.Text.Json.JsonSerializer.Serialize(await bench.Path()));

            await project.Applied(new DisconnectPinsCommand { ConnectionId = second });
            Assert.Equal([bench.Wire], (await bench.Path()).ConnectionIds);
            await project.Applied(new RemoveComponentCommand { ComponentId = bench.Left }, "componentId");
            Assert.Empty(await bench.Paths());
            await project.Applied(new UndoCommand());
            await project.Applied(new RemoveWirePathCommand { WirePathId = (await bench.Path()).WirePathId });
            Assert.Empty(await bench.Paths());
        }
        finally
        {
            project.Session.Close();
            File.Delete(file);
        }
    }

    [NativeManifoldFact]
    public async Task A_Path_That_No_Person_Can_Lay_Is_Refused()
    {
        var (bench, a, _) = await Bench.Of();
        var project = bench.Project;
        var plug = await project.Plug(bench.Left, "m", bench.Right, "m");
        var third = await project.Part("sensor", "p plus, m minus", "", "c p m");
        var elsewhere = await project.Wire(bench.Left, "m", third, "m");
        var straight = $"{At(a, $"0:0:0")}|{At(a, $"30:0:0")}";
        foreach (var (reason, wires, points, radius, slack) in new (string, string, string, string?, string?)[]
        {
            ("no wire", $"{plug}", straight, null, null),
            ("same two components", $"{bench.Wire},{elsewhere}", straight, null, null),
            ("two times", $"{bench.Wire},{bench.Wire}", straight, null, null),
            ("from 2 to", $"{bench.Wire}", At(a, $"0:0:0"), null, null),
            ("has not the form", $"{bench.Wire}", $"{a}:0:0:false|{a}:1:0:0:false", null, null),
            ("is not in the project", $"{bench.Wire}", $"{At(Guid.NewGuid(), $"0:0:0")}|{At(a, $"30:0:0")}", null, null),
            ("point 2 has no room", $"{bench.Wire}", $"{straight}|{At(a, $"30:30:0")}", "31", null),
            ("point 2 has no room", $"{bench.Wire}", $"{At(a, $"0:0:0")}|{At(a, $"0:0:0")}", null, null),
            ("bend radius", $"{bench.Wire}", straight, "0", null),
            ("slack", $"{bench.Wire}", straight, null, "-1"),
        })
            await project.Refused("E-WIRING-PATH-INVALID", reason, new SetWirePathCommand { ConnectionIds = wires, Points = points, BendRadius = radius, Slack = slack });
        await bench.Project.Applied(new DisconnectPinsCommand { ConnectionId = plug });
        var second = await project.Wire(bench.Left, "m", bench.Right, "m");
        var both = await bench.Draw(straight, wires: $"{bench.Wire},{second}");
        await project.Refused("E-WIRING-PATH-INVALID", "has other wires too", new SetWirePathCommand { ConnectionIds = $"{bench.Wire}", Points = straight });
        await project.Applied(new RemoveWirePathCommand { WirePathId = both });
        await bench.Draw(straight);
        await project.Refused("E-WIRING-PATH-INVALID", "changes nothing", new SetWirePathCommand { ConnectionIds = $"{bench.Wire}", Points = straight });
        await project.Refused("E-WIRING-CARRIER", "path", new SetConnectionCommand { ConnectionId = bench.Wire, Carrier = ConnectionRecord.Plug });
    }
}
