using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Kernel;
using Design.Mechanics.Bars;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Queries;

// ADR-0803 (row S4.1, TASK-1617): the bar in a solid, and the answer of CheckBending.
public sealed class CheckBendingTests
{
    private static readonly string Pla = RepositoryFiles.Read("Design.Values", "Library", "material", "pla-basic.json");

    private sealed record Force(double X, double Y, double Z, double Dx, double Dy, double Dz, double Low = 0, double High = 1);

    // One corner of an outline. Round is the centre of the arc to the next corner, and Inner says that the air is inside the arc.
    private sealed record Corner(double X, double Y, (double X, double Y)? Round = null, bool Inner = true)
    {
        public static implicit operator Corner((double X, double Y) place) => new(place.X, place.Y);
    }

    private static async Task<Guid> Outline(PlantedObjects objects, double height, params Corner[] corners)
    {
        var sketch = await objects.Made(new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        Task<Guid> Point(double x, double y) => objects.Made(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId");
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = await Point(corners[i].X, corners[i].Y);
        for (var i = 0; i < points.Length; i++)
        {
            var (from, to) = (points[i], points[(i + 1) % points.Length]);
            if (corners[i].Round is { } centre)
                await objects.Made(new AddSketchArcCommand { SketchId = sketch, CenterPointId = await Point(centre.X, centre.Y), StartPointId = corners[i].Inner ? to : from, EndPointId = corners[i].Inner ? from : to }, "arcId");
            else
                await objects.Made(new AddSketchLineCommand { SketchId = sketch, StartPointId = from, EndPointId = to }, "lineId");
        }
        return await objects.Made(new ExtrudeCommand { SketchId = sketch, Distance = height });
    }

    // A clip of 3 thick and 10 wide that stands on a body, with round corners of 2: 30 from the force to the first corner.
    internal static Task<Guid> Clip(PlantedObjects objects, double depth = 12, double thick = 3, double radius = 2, double width = 10, double top = 46)
        => Outline(objects, width, (0, 12 - depth), (40, 12 - depth), (40, 12), new Corner(18 + thick + radius, 12, (18 + thick + radius, 12 + radius)), (18 + thick, 12 + radius),
            (18 + thick, top), (18, top), new Corner(18, 12 + radius, (18 - radius, 12 + radius)), (18 - radius, 12), (0, 12));

    private static readonly Force Push = new(18, 44, 5, 1, 0, 0);

    internal static async Task Printed(PlantedObjects objects, Guid body, string? filling = "full", string? text = null)
    {
        var sheets = (await objects.Asked<DataSheetsInfo>(new GetDataSheetsQuery())).Sheets;
        var sheet = sheets.Count > 0 ? sheets[0].Sheet.Id : await objects.Made(new AddDataSheetCommand { Sheet = text ?? Pla }, "sheetId");
        Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = filling })).Status);
    }

    // The face of a body at a place, with its normal.
    private static async Task<DatumReference> Face(PlantedObjects objects, Guid body, double x, double y, double z, double nx, double ny, double nz)
        => (await objects.Asked<FaceInfo>(new GetFaceAtQuery { BodyId = body, X = x, Y = y, Z = z, Nx = nx, Ny = ny, Nz = nz })).Reference;

    private static Task<BendingInfo> Check(PlantedObjects objects, Guid body, DatumReference held, Force force)
        => objects.Asked<BendingInfo>(new CheckBendingQuery
        {
            BodyId = body, HeldFeatureId = held.FeatureId, HeldElement = held.Element, HeldItemId = held.ItemId,
            X = force.X, Y = force.Y, Z = force.Z, Dx = force.Dx, Dy = force.Dy, Dz = force.Dz, ForceLow = force.Low, ForceHigh = force.High,
        });

    // From along z to along y.
    private static Task<Guid> Turned(PlantedObjects objects, Guid body) => objects.Made(new RotateCommand { BodyId = body, Qw = 1, Qx = -1, Qy = 0, Qz = 0 });

    // The answer for a body that is held at a place of its lowest side along y.
    private static async Task<BendingInfo> Held(PlantedObjects objects, Guid body, Force force, double x = 5, double y = 0, double z = 5)
        => await Check(objects, body, await Face(objects, body, x, y, z, 0, -1, 0), force);

    // The lid of box 1 with one of its two arms (docs/design/objects.md, section 3.2). The end of the lid holds it.
    private static async Task<BendingInfo> LidArm(PlantedObjects objects, string? filling, double high = 1)
    {
        var lid = await objects.Cut(await objects.Block(1.6, 106.4, 1.765, 64.635, 32.4, 34.8), await objects.Block(0, 58.6, 7.365, 8.965, 30, 40), await objects.Bar(5.6, 58.6, 10.165, 30, 40));
        await Printed(objects, lid, filling);
        return await Check(objects, lid, await Face(objects, lid, 106.4, 40, 33.6, 1, 0, 0), new(3.6, 1.765, 33.6, 0, 1, 0, 0, high));
    }

    // S25 of docs/design/sheets/resistance.md: a tapered bar, a T, a tube and one arm of the lid of box 1. The answers come from the formulas.
    [NativeManifoldFact]
    public async Task The_Four_Bars_Of_The_Sheet_Have_Their_Numbers_On_Each_System()
    {
        using var objects = new PlantedObjects();
        Task<Guid> Base() => objects.Block(-20, 20, -30, 0, -20, 20);
        var tapered = await objects.Joined(await objects.Block(0, 40, 0, 12, 0, 8), await Outline(objects, 8, (17, 12), (23, 12), (21, 42), (19, 42)));
        var tee = await objects.Joined(await Turned(objects, await objects.Profile(90, (-1, 0), (1, 0), (1, 6), (4, 6), (4, 8), (-4, 8), (-4, 6), (-1, 6))), await Base());
        var tube = await objects.Joined(await Turned(objects, await objects.Cut(await objects.Bar(12, 0, 0, 0, 140), await objects.Bar(8, 0, 0, -1, 141))), await Base());

        var centre = ((12 * 3) + (16 * 7)) / 28.0;
        var teeMoment = (2 * 216 / 12.0) + (12 * (centre - 3) * (centre - 3)) + (8 * 8 / 12.0) + (16 * (7 - centre) * (7 - centre));
        var hash = new StringBuilder();
        foreach (var (info, length, width, thick, area, second) in new[]
            {
                (await Held(objects, tapered, new(19.13, 40, 4, 1, 0, 0)), 28.0, 8.0, 6.0, 48.0, 144.0),
                (await Held(objects, tee, new(0, 88, 0, 0, 0, -1), 0, -30, 0), 88, 8, 8, 28, teeMoment),
                (await Held(objects, tube, new(-6, 136, 0, 1, 0, 0), 0, -30, 0), 136, 12, 12, Math.PI * (36 - 16), Math.PI / 4 * (1296 - 256)),
                (await LidArm(objects, "full"), 55, 2.4, 5.6, 13.44, 2.4 * 5.6 * 5.6 * 5.6 / 12),
            })
        {
            foreach (var (found, right) in new[] { (info.Bar!.Length, length), (info.Bar.Width, width), (info.Bar.Thickness, thick), (info.Bar.Area, area), (info.Bar.SecondMoment, second) })
                Assert.InRange(found / right, 1 - 1e-4, 1 + 1e-4);
            double?[] numbers = [info.Bar.Length, info.Bar.Width, info.Bar.Thickness, info.Bar.Area, info.Bar.SecondMoment, info.Bar.Held.X, info.Bar.Held.Y, info.Bar.Held.Z, info.BendLow, info.BendHigh, info.StrainLow, info.StrainHigh];
            hash.Append(info.Verdict).AppendJoin(' ', numbers.Select(number => number?.ToString("R", CultureInfo.InvariantCulture) ?? "-"));
        }
        Assert.Equal("A86776669F3C90484DA2A6B6DB0F0AB7", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hash.ToString())))[..32]);
    }

    // The made radius of the arm of the lid can be below half of its thickness, so no answer is "good" (resistance.md, A5).
    [NativeManifoldFact]
    public async Task The_Arm_Of_The_Lid_Depends_On_Its_Corner_Or_On_Its_Filling()
    {
        using var objects = new PlantedObjects();
        var full = await LidArm(objects, "full", 0.8);
        Assert.Equal((Token(Design.Values.Verdict.Depends), HeldBar.Corner), (full.Verdict, full.Decides));
        Assert.True(full.StrainHigh is null && full.BendHigh > full.BendLow);
        Assert.Equal((58.6, 4.565, 33.6), (Math.Round(full.Bar!.Held.X, 9), Math.Round(full.Bar.Held.Y, 9), Math.Round(full.Bar.Held.Z, 9)));

        using var others = new PlantedObjects();
        var unknown = await LidArm(others, null);
        Assert.Equal((Token(Design.Values.Verdict.Depends), HeldBar.Filling), (unknown.Verdict, unknown.Decides));
    }

    private static string Token(Design.Values.Verdict verdict) => Design.Values.Verdicts.Token(verdict);

    private static readonly string Good = Token(Design.Values.Verdict.Good), Depends = Token(Design.Values.Verdict.Depends), NotVerified = Token(Design.Values.Verdict.NotVerified);

    [NativeManifoldFact]
    public async Task A_Clip_Is_Good_Only_With_Its_Material_And_Its_Filling()
    {
        using var objects = new PlantedObjects();
        var clip = await Clip(objects);
        var nothing = await Held(objects, clip, Push);
        Assert.Equal((NotVerified, null, BendingWords.NoMaterial), (nothing.Verdict, nothing.Decides, Assert.Single(nothing.Reasons)));
        Assert.True(nothing.BendHigh is null && nothing.StrainHigh is null && nothing.Bar!.Length == 30);

        foreach (var (filling, verdict, decides, reason) in new (string?, string, string?, string?)[]
            {
                ("full", Good, null, null), ("25", Good, null, null), (null, Depends, HeldBar.Filling, null), ("24", NotVerified, null, BendingWords.LowFilling),
            })
        {
            await Printed(objects, clip, filling);
            var info = await Held(objects, clip, Push);
            Assert.Equal((verdict, decides, reason), (info.Verdict, info.Decides, info.Reasons.SingleOrDefault()));
            Assert.Equal(BendingWords.NotCounted, info.NotCounted);
        }

        // Two closed skins of 1.2 have no filling between them.
        var thin = await Clip(objects, thick: 2.4, radius: 1.8);
        await Printed(objects, thin, null);
        Assert.Equal((Good, null), ((await Held(objects, thin, Push with { High = 0.4 })).Verdict, (await Held(objects, thin, Push with { High = 0.4 })).Decides));

        // The bend is linear with the force, and a larger force takes the word away.
        await Printed(objects, clip);
        var one = await Held(objects, clip, Push with { Low = 1 });
        Assert.InRange(1.0 * 32 * 32 * 32 / (3 * 2750 * 22.5), one.BendLow!.Value, one.BendHigh!.Value);
        var strong = await Held(objects, clip, Push with { High = 3 });
        Assert.Equal((Depends, HeldBar.Force), (strong.Verdict, strong.Decides));
        Assert.Equal(Good, (await Held(objects, clip, Push with { High = strong.GoodForce!.Value })).Verdict);
        Assert.Equal((NotVerified, true), ((await Held(objects, clip, Push with { High = 50 })).Verdict, (await Held(objects, clip, Push with { High = 50 })).GoodForce > 1));
    }

    // The clip with the outline of its bar from the foot at y = 14 to the free end, and back.
    private static Task<Guid> ClipWith(PlantedObjects objects, params Corner[] bar)
        => Outline(objects, 10, [(0, 0), (40, 0), (40, 12), new Corner(23, 12, (23, 14)), .. bar, new Corner(18, 14, (16, 14)), (16, 12), (0, 12)]);

    // Each corner at the foot is a good round, or the word is never "good".
    [NativeManifoldTheory]
    [InlineData("round", null)]
    [InlineData("one side of the body", null)]
    [InlineData("round that meets the body at an angle", HeldBar.Corner)]
    [InlineData("round that nearly lies on the body", HeldBar.Corner)]
    [InlineData("chamfer in front of the round", HeldBar.Corner)]
    [InlineData("one sharp corner", HeldBar.Corner)]
    [InlineData("chamfer", HeldBar.Corner)]
    [InlineData("body that is wider", HeldBar.Corner)]
    [InlineData("body that is wider under its top", HeldBar.Corner)]
    [InlineData("step 0.01 under the top", HeldBar.Corner)]
    [InlineData("step 2.9 under the top", HeldBar.Corner)]
    [InlineData("step 3.1 under the top", null)]
    [InlineData("slope under the top", HeldBar.Corner)]
    [InlineData("gap beside a wall that leans away", HeldBar.Corner)]
    [InlineData("gap beside a straight wall", HeldBar.Corner)]
    [InlineData("gap whose tip goes down along the width", HeldBar.Corner)]
    [InlineData("side that leans out", null)]
    [InlineData("wide and deep gap", null)]
    [InlineData("small round", HeldBar.Corner)]
    [InlineData("large round", HeldBar.Corner)]
    public async Task Only_A_Good_Round_On_Each_Side_Gives_The_Word_Good(string shape, string? decides)
    {
        using var objects = new PlantedObjects();
        // The arc of the radius 2 touches the bar, and its centre is above the body by less than its radius.
        Task<Guid> Angle(double up)
        {
            var out1 = Math.Sqrt(4 - (up * up));
            return Outline(objects, 10, (0, 0), (40, 0), (40, 12), new Corner(23 - out1, 12, (23, 12 + up)), (21, 12 + up), (21, 46), (18, 46), new Corner(18, 12 + up, (16, 12 + up)), (16 + out1, 12), (0, 12));
        }
        // The left side has a good round. The right side goes on straight, and the body starts there below its top.
        Task<Guid> Step(double down, double far) => Outline(objects, 10, (0, 0), (40, 0), (40, far), (21, 12 - down), (21, 46), (18, 46), new Corner(18, 14, (16, 14)), (16, 12), (0, 12));
        // On the right side, a wall and the side of the bar make a gap with a sharp tip under the top of the body.
        Task<Guid> Gap(params Corner[] right) => Outline(objects, 10, [(0, 0), .. right, (21, 46), (18, 46), new Corner(18, 14, (16, 14)), (16, 12), (0, 12)]);
        // The tip goes from 0.1 mm to 5.1 mm under the top, so the lowest place of the wall is far under the corner.
        async Task<Guid> SlopedGap()
        {
            var tip = 11.9 / Math.Sqrt(1.25);
            var wall = await objects.Moved(await objects.Profile(60, (21 + ((8 - tip) / 13), 8), (40, 8), (40, 20), (21 + ((20 - tip) / 13), 20)), 0, 0, -30);
            wall = await objects.Made(new RotateCommand { BodyId = wall, Qw = 1, Qx = Math.Sqrt(5) - 2, Qy = 0, Qz = 0 });
            wall = await objects.Cut(wall, await objects.Block(0, 60, -60, 60, -60, 0), await objects.Block(0, 60, -60, 60, 10, 80));
            return await objects.Joined(await Step(10, 2), wall);
        }
        var body = shape switch
        {
            "round" => await Clip(objects),
            "step 0.01 under the top" => await Step(0.01, 11.99),
            "step 2.9 under the top" => await Step(2.9, 9.1),
            "step 3.1 under the top" => await Step(3.1, 8.9),
            "slope under the top" => await Step(1, 2),
            "gap beside a wall that leans away" => await Gap((40, 0), (40, 30), (21 + (18.1 / 13), 30), (21, 11.9)),
            "gap beside a straight wall" => await Gap((40, 0), (40, 30), (21 + (1.0 / 13), 30), (21 + (1.0 / 13), 11), (21, 12)),
            "gap whose tip goes down along the width" => await SlopedGap(),
            "side that leans out" => await Gap((21 + (11.0 / 13), 0), (21, 11)),
            "wide and deep gap" => await Gap((40, 0), (40, 30), (26, 30), (26, 8), (21, 8)),
            "body that is wider under its top" => await objects.Joined(await Clip(objects), await objects.Block(0, 40, 0, 11, -10, 20)),
            "one side of the body" => await Outline(objects, 10, (18, 0), (40, 0), (40, 12), new Corner(23, 12, (23, 14)), (21, 14), (21, 46), (18, 46)),
            "round that meets the body at an angle" => await Angle(1),
            "round that nearly lies on the body" => await Angle(1.99),
            // The chamfer covers the top of the arc, from 45 degrees up.
            "chamfer in front of the round" => await Outline(objects, 10, (0, 0), (40, 0), (40, 12), new Corner(23, 12, (23, 14)), (23 - Math.Sqrt(2), 14 - Math.Sqrt(2)), (21, 14.5), (21, 46), (18, 46),
                new Corner(18, 14, (16, 14)), (16, 12), (0, 12)),
            "one sharp corner" => await Outline(objects, 10, (0, 0), (40, 0), (40, 12), new Corner(23, 12, (23, 14)), (21, 14), (21, 46), (18, 46), (18, 12), (0, 12)),
            "chamfer" => await Outline(objects, 10, (0, 0), (40, 0), (40, 12), (23, 12), (21, 14), (21, 46), (18, 46), (18, 14), (16, 12), (0, 12)),
            "body that is wider" => await objects.Joined(await Clip(objects), await objects.Block(0, 40, 0, 12, -10, 20)),
            "small round" => await Clip(objects, radius: 1.6),
            _ => await Clip(objects, radius: 2.9),
        };
        await Printed(objects, body);

        var info = await Held(objects, body, Push, shape == "one side of the body" ? 30 : 5);

        Assert.Empty(info.Reasons);
        Assert.Equal((decides is null ? Good : Depends, decides), (info.Verdict, info.Decides));
        Assert.Equal((1.625, 2.875, decides is null), (info.CornerFrom, info.CornerTo, info.StrainHigh is not null));

        // With one corner only, the stretch there is larger (ADR-0803 item 7).
        if (shape is "one side of the body" or "step 3.1 under the top" or "side that leans out" or "wide and deep gap")
            Assert.Equal(1.4 / 1.3, info.StrainHigh!.Value / (await Clipped()).StrainHigh!.Value, 1e-6);
        async Task<BendingInfo> Clipped()
        {
            var clip = await Clip(objects);
            await Printed(objects, clip);
            return await Held(objects, clip, Push);
        }
    }

    // One flat face goes from the end of the bar to the bottom of the body, and it leans out. It is not a wall beside the bar.
    [NativeManifoldTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_Side_That_Leans_Out_From_The_End_Of_The_Bar_Has_No_Sharp_Corner(bool right)
    {
        using var objects = new PlantedObjects();
        var body = right ? await Outline(objects, 10, (0, 0), (21.3, 0), (20.15, 46), (18, 46), new Corner(18, 14, (16, 14)), (16, 12), (0, 12))
            : await Outline(objects, 10, (17.7, 0), (40, 0), (40, 12), new Corner(23, 12, (23, 14)), (21, 14), (21, 46), (18.85, 46));
        await Printed(objects, body);

        var info = right ? await Held(objects, body, Push) : await Held(objects, body, new(21, 44, 5, -1, 0, 0), 30);

        Assert.Empty(info.Reasons);
        Assert.Equal(Good, info.Verdict);
    }

    // A value of the material that has no side for the calculation is never a "good".
    [NativeManifoldTheory]
    [InlineData("stiffnessAcross", "\"low\":\"1890\",")]
    [InlineData("stiffnessAcross", "\"low\":\"1890\",\"value\":\"2060\",")]
    [InlineData("stiffnessAcross", null)]
    [InlineData("stiffnessBending", "\"low\":\"2360\",")]
    [InlineData("stiffnessBending", ",\"high\":\"2910\"")]
    [InlineData("density", ",\"high\":\"1240\"")]
    [InlineData("sideContraction", ",\"high\":\"0.43\"")]
    [InlineData("strainMany", null)]
    [InlineData("stiffnessAcross", "\"low\":\"1890\",", "25")]
    public async Task A_Missing_Side_Of_A_Value_Is_Not_Verified(string key, string? part, string filling = "full")
    {
        using var objects = new PlantedObjects();
        var clip = await Clip(objects);
        var lines = Pla.Split('\n').ToList();
        var at = lines.FindIndex(line => line.Contains($"\"{key}\"", StringComparison.Ordinal) && line.Contains("\"condition\":\"full\"", StringComparison.Ordinal));
        // The sheet of the PLA has no line across the layers for a part of the filling. A sheet that has one must also have its low side.
        if (filling != "full")
            lines[at] = lines[at].Replace("\"condition\":\"full\"", "\"condition\":\"part\"", StringComparison.Ordinal);
        if (part is null)
            lines.RemoveAt(at);
        else
        {
            Assert.Contains(part, lines[at]);
            lines[at] = lines[at].Replace(part, string.Empty, StringComparison.Ordinal);
        }
        await Printed(objects, clip, filling, string.Join('\n', lines));

        var info = await Held(objects, clip, Push);

        Assert.Equal((NotVerified, BendingWords.MissingValue), (info.Verdict, Assert.Single(info.Reasons)));
    }

    // The neck of an hourglass is between two of the 41 planes. The bar holds its exact cut, and the stretch is not below the formula there.
    [NativeManifoldFact]
    public async Task A_Neck_Between_Two_Planes_Is_Seen()
    {
        using var objects = new PlantedObjects();
        // Each side goes in by 1 for each 14 and out again. The neck of 1.8 is 81.5625 from the force, which is 36.25 of the 40 steps of 2.25. So it is
        // also between two places of the 81.
        var glass = await ClipWith(objects, (21, 14), (21, 14.0375), (20.4, 22.4375), (21, 30.8375), (21, 106), (18, 106), (18, 30.8375), (18.6, 22.4375), (18, 14.0375));
        await Printed(objects, glass);
        var held = await Face(objects, glass, 5, 0, 5, 0, -1, 0);
        var info = await Check(objects, glass, held, Push with { Y = 104, High = 0.1 });

        // The formula at the neck, with the made sizes and the soft stiffness, and the factor of the corner.
        var neck = 1.3 * 0.1 * (81.5625 + 2 + 0.435) * (1.925 / 2) / (1890 * 9.82 * 1.675 * 1.675 * 1.675 / 12);
        Assert.Empty(info.Reasons);
        Assert.True(info.StrainHigh >= neck, $"{info.StrainHigh} is below {neck}.");
        var arm = await objects.Session.Read((document, _) => HeldArm.Find(MeasureTarget.SolidOf(SectionView.Live(document), glass).Solid!, KernelProjection.Curves(SectionView.Live(document), glass),
            new FaceTag(held.FeatureId, held.Element, held.ItemId), Vector3R.FromDoubles(18, 104, 5), (1, 0, 0), false, CancellationToken.None).Arm!);
        Assert.Equal(1.8, arm.Sections.SelectMany(group => group).Min(section => section.ThicknessMm), 1e-9);
    }

    // A solid that is turned has the same answer: no step of the search reads an axis of the drawing.
    [NativeManifoldFact]
    public async Task A_Turned_Solid_Has_The_Same_Answer()
    {
        using var objects = new PlantedObjects();
        var clip = await Clip(objects);
        await Printed(objects, clip);
        var straight = await Held(objects, clip, Push);

        // The turn of the quaternion (0.8, 0.36, 0.48, 0).
        (double X, double Y, double Z) To(double x, double y, double z) => (
            (0.5392 * x) + (0.3456 * y) + (0.768 * z), (0.3456 * x) + (0.7408 * y) - (0.576 * z), (-0.768 * x) + (0.576 * y) + (0.28 * z));
        clip = await objects.Made(new RotateCommand { BodyId = clip, Qw = 0.8, Qx = 0.36, Qy = 0.48, Qz = 0 });
        var (point, push, place, normal) = (To(18, 44, 5), To(1, 0, 0), To(5, 0, 5), To(0, -1, 0));
        var turned = await Check(objects, clip, await Face(objects, clip, place.X, place.Y, place.Z, normal.X, normal.Y, normal.Z), new(point.X, point.Y, point.Z, push.X, push.Y, push.Z));

        Assert.Equal(Good, turned.Verdict);
        foreach (var (a, b) in new[] { (straight.BendHigh, turned.BendHigh), (straight.StrainHigh, turned.StrainHigh), (straight.Bar!.Length, turned.Bar!.Length), (straight.Bar.SecondMoment, turned.Bar.SecondMoment) })
            Assert.InRange(b!.Value / a!.Value, 1 - 1e-9, 1 + 1e-9);
        var held = To(19.5, 14, 5);
        Assert.InRange(Math.Abs(turned.Bar.Held.X - held.X) + Math.Abs(turned.Bar.Held.Y - held.Y) + Math.Abs(turned.Bar.Held.Z - held.Z), 0, 1e-9);
    }

    // A finger touches the clip beside its middle. A body that a joint placed has the same answer too.
    [NativeManifoldFact]
    public async Task The_Middle_And_The_Place_Of_The_Body_Do_Not_Change_The_Answer()
    {
        using var objects = new PlantedObjects();
        var clip = await Clip(objects);
        await Printed(objects, clip);
        var straight = await Held(objects, clip, Push);
        Assert.Contains(HeldBar.Beside, (await Held(objects, clip, Push with { Z = 8.3 })).Reasons);

        await objects.Session.Apply(new PlaceBodyCommand { BodyId = clip, Qw = 0.6, Qx = 0, Qy = 0, Qz = 0.8, Dx = 7, Dy = -4, Dz = 11 });
        (double X, double Y) To(double x, double y) => ((-0.28 * x) - (0.96 * y), (0.96 * x) - (0.28 * y));
        var (point, push, place, normal) = (To(18, 44), To(1, 0), To(5, 0), To(0, -1));
        var held = await Face(objects, clip, place.X + 7, place.Y - 4, 16, normal.X, normal.Y, 0);
        var info = await objects.Asked<BendingInfo>(new CheckBendingQuery
        {
            BodyId = clip, HeldFeatureId = held.FeatureId, HeldElement = held.Element, HeldItemId = held.ItemId,
            X = point.X + 7, Y = point.Y - 4, Z = 19.3, Dx = push.X, Dy = push.Y, Dz = 0.0001, ForceLow = 0, ForceHigh = 1, Middle = true,
        });

        Assert.Empty(info.Reasons);
        Assert.Equal((Good, 16.0), (info.Verdict, Math.Round(info.Bar!.Force.Z, 6)));
        Assert.InRange(info.BendHigh!.Value / straight.BendHigh!.Value, 1 - 1e-6, 1 + 1e-6);
    }

    // Each shape has the material and a small force. Only its shape takes the word away.
    [NativeManifoldTheory]
    [InlineData("curved", BendingWords.Curved)]
    [InlineData("large hole", HeldBar.Hole)]
    [InlineData("shallow body", BendingWords.ThinBody)]
    [InlineData("hole behind", BendingWords.ThinBody)]
    [InlineData("weak body", BendingWords.ThinBody)]
    [InlineData("short", HeldBar.Short)]
    [InlineData("small hole", HeldBar.Hole)]
    [InlineData("neck", BendingWords.Shoulder)]
    [InlineData("rib", BendingWords.Shoulder)]
    [InlineData("arch", BendingWords.HeldElsewhere)]
    [InlineData("leaning", HeldBar.NotStraight)]
    [InlineData("shift", HeldBar.NotStraight)]
    [InlineData("small shift", HeldBar.NotStraight)]
    [InlineData("zigzag", HeldBar.NotStraight)]
    [InlineData("square that turns", BendingWords.Shoulder)]
    [InlineData("hollow", HeldBar.Hole)]
    [InlineData("hole at the foot", HeldBar.Hole)]
    [InlineData("tooth", BendingWords.Shoulder)]
    [InlineData("other foot", BendingWords.ThinBody)]
    [InlineData("one side", BendingWords.NotOnFace)]
    [InlineData("two pieces", BendingWords.Pieces)]
    [InlineData("beside", HeldBar.Beside)]
    [InlineData("in the air", BendingWords.OffPart)]
    [InlineData("along", BendingWords.AlongBar)]
    public async Task A_Shape_Outside_The_Law_Is_Not_Verified(string shape, string reason)
    {
        using var objects = new PlantedObjects();
        async Task<Guid> With(bool on, double x0, double x1, double y0, double y1)
        {
            var (clip, other) = (await Clip(objects), await objects.Block(x0, x1, y0, y1, on ? 0 : -1, on ? 10 : 11));
            return on ? await objects.Joined(clip, other) : await objects.Cut(clip, other);
        }
        var (body, force) = shape switch
        {
            "curved" => (await Outline(objects, 8, (0, 0), (40, 0), (40, 12), new Corner(13, 12, (43, 12)), (43, 42), new Corner(43, 45, (43, 12), false), (10, 12), (0, 12)), new Force(43, 43.5, 4, -1, 0, 0)),
            "large hole" => (await objects.Cut(await Clip(objects), await objects.Bar(2, 19.5, 30, -1, 11)), Push),
            "small hole" => (await objects.Cut(await Clip(objects), await objects.Bar(0.5, 19.5, 30, -1, 11)), Push),
            "shallow body" => (await Clip(objects, depth: 5.9), Push),
            "hole behind" => (await objects.Cut(await Clip(objects), await objects.Bar(2, 20, 8, -1, 11)), Push),
            "weak body" => (await objects.Cut(await Clip(objects, depth: 100), await objects.Block(-1, 15, -90, 13, -1, 11), await objects.Block(24, 41, -90, 13, -1, 11)), Push),
            "short" => (await Clip(objects, top: 23), Push with { Y = 20 }),
            "neck" => (await With(false, 20.9, 25, 30, 30.1), Push),
            "rib" => (await With(true, 20.5, 22, 30, 31), Push),
            "arch" => (await objects.Joined(await With(true, 18, 40, 42, 46), await objects.Block(37, 40, 10, 46, 0, 10)), Push with { Y = 38 }),
            "leaning" => (await Outline(objects, 8, (0, 0), (40, 0), (40, 12), (23, 12), (33, 42), (30, 42), (20, 12), (0, 12)), new(26.67, 32, 4, 1, 0, 0)),
            // The two sides go to one side together, so each cut stays 3 thick. The true part is thinner there.
            "shift" => (await ClipWith(objects, (21, 14), (21, 30), (22.5, 31.5), (22.5, 46), (19.5, 46), (19.5, 31.5), (18, 30)), Push with { X = 19.5 }),
            "small shift" => (await ClipWith(objects, (21, 14), (21, 30), (21.5, 35), (21.5, 46), (18.5, 46), (18.5, 35), (18, 30)), Push with { X = 18.5 }),
            "zigzag" => (await ClipWith(objects, (21, 14), (21, 30), (22, 31), (21, 32), (22, 33), (21, 34), (21, 46), (18, 46), (18, 34), (19, 33), (18, 32), (19, 31), (18, 30)), Push),
            // The same square, turned by 45 degrees around its middle: the area, the centre and the second moments stay.
            "square that turns" => (await objects.Joined(await Outline(objects, 6, (0, 0), (42, 0), (42, 12), new Corner(28, 12, (28, 16)), (24, 16), (24, 17), (18, 17), new Corner(18, 16, (14, 16)), (14, 12), (0, 12)),
                await objects.Moved(await Turned(objects, await objects.Profile(63, (18 / Math.Sqrt(18), 0), (0, 18 / Math.Sqrt(18)), (-18 / Math.Sqrt(18), 0), (0, -18 / Math.Sqrt(18)))), 21, 17, 3)),
                new(24, 78, 3, 1, 0, 0)),
            "hollow" => (await objects.Cut(await Clip(objects), await objects.Block(19, 20, 28, 32, 4, 6)), Push),
            "hole at the foot" => (await objects.Cut(await Clip(objects), await objects.Bar(0.5, 19.5, 13, -1, 11)), Push),
            "tooth" => (await ClipWith(objects, (21, 14), (21, 40), (23, 40), (21, 46), (18, 46)), Push),
            "other foot" => (await With(false, 10, 41, -1, 3), Push),
            "two pieces" => (await With(false, -1, 41, 1, 2), Push),
            "one side" => (await Clip(objects), Push),
            "beside" => (await Clip(objects), Push with { Z = 5.6 }),
            "in the air" => (await Clip(objects), Push with { X = 17 }),
            _ => (await Clip(objects), Push with { Dy = 0.01 }),
        };
        await Printed(objects, body);

        // The face beside the foot of the clip holds one of its two sides only.
        var info = shape == "one side" ? await Check(objects, body, await Face(objects, body, 5, 12, 5, 0, 1, 0), force)
            : await Held(objects, body, force, shape == "weak body" ? 20 : 5, shape switch { "weak body" => -88, "shallow body" => 6.1, _ => 0 }, shape == "square that turns" ? 3 : 5);

        Assert.Equal((NotVerified, null), (info.Verdict, info.Decides));
        Assert.Contains(reason, info.Reasons);
        Assert.True(info.BendHigh is null && info.StrainHigh is null);
        Assert.All(info.Reasons, word => Assert.Contains(word, BendingWords.Reasons));
    }

    [NativeManifoldFact]
    public async Task A_Force_Or_A_Face_That_Is_Not_Valid_Has_Its_Code()
    {
        using var objects = new PlantedObjects();
        var clip = await Clip(objects);
        var held = await Face(objects, clip, 5, 0, 5, 0, -1, 0);
        async Task Is(string code, Guid body, DatumReference face, Force force)
            => Assert.Equal(code, (await objects.Session.Query<BendingInfo>(new CheckBendingQuery
            {
                BodyId = body, HeldFeatureId = face.FeatureId, HeldElement = face.Element, X = force.X, Y = force.Y, Z = force.Z, Dx = force.Dx, Dy = force.Dy, Dz = force.Dz, ForceLow = force.Low, ForceHigh = force.High,
            })).Error?.Code);
        foreach (var force in new[] { Push with { Dx = 0 }, Push with { Low = -1 }, Push with { Low = 2 }, Push with { High = 0 }, Push with { X = double.NaN }, Push with { High = double.PositiveInfinity } })
            await Is(DiagnosticCodes.CheckForceInvalid, clip, held, force);
        await Is(DiagnosticCodes.MeasureNameNotFound, clip, held with { Element = "nothing" }, Push);
        await Is(DiagnosticCodes.GeomBodyNotFound, Guid.NewGuid(), held, Push);

        // A round face has no plane that can hold a bar.
        var bar = await objects.Bar(10, 0, 0, 0, 40);
        await Printed(objects, bar);
        var side = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = bar })).Faces.Single(face => face.Normal is null).Reference;
        Assert.Equal(BendingWords.RoundFace, Assert.Single((await Check(objects, bar, side, new(5, 0, 38, -1, 0, 0))).Reasons));
    }
}
