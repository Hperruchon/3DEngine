using Design.Contracts.Fits;
using Design.Contracts.Making;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Making;
using Design.Tests.Queries.PlantedFaults;
using static Design.Tests.Lids.LidTests;

namespace Design.Tests.Lids;

// ADR-0869 (row B8.4, TASK-1723): the lip of the lid that slides, at 45 degrees. The numbers are the ones of the case M7-29.
public sealed class SlopedLipTests
{
    private static CutForLidCommand Sloped(CutForLidCommand flat) => flat with { GrooveHeight = 2.65, LipThickness = 1.4, LipRise = 1.7 };

    private static string Slopes(Guid box, Guid lid) => string.Join(",", Face(lid, "rib-y/slope"), Face(box, "grooveslope-y"), Face(lid, "rib+y/slope"), Face(box, "grooveslope+y"));

    [NativeManifoldFact]
    public async Task The_Numbers_Of_M7_29()
    {
        var test = MakingCase.Read("M7-29");
        using var objects = new PlantedObjects();
        var (box, lid) = await CheckCatchTests.Made(objects, Sloped);
        var heights = (await objects.Solid(box)).Polygons.SelectMany(piece => piece.Vertices).Select(corner => corner.Z.ToDouble()).ToList();
        Assert.Equal(38.15, heights.Max() - heights.Min(), 6);

        // The hold of the catch, with 14 g of things that are sure and 15 g that are not.
        foreach (var (filling, name) in ((string?, string)[])[(null, "filling not known"), ("full", "printed full")])
        {
            await CheckCatchTests.Printed(objects, lid, filling);
            await CheckCatchTests.Printed(objects, box, filling);
            var info = await Catch(objects, lid, box, null);
            var falls = info.Lines.Single(line => line.Name == CatchWords.Falls);
            test.Is($"lowest hold, {name}", falls.Numbers.Single(number => number.Name == CatchWords.Hold).Low);
            test.Is($"hold of the catch, {name}: answer", falls.Verdict);
            Assert.Equal(filling is null ? CatchWords.Filling : null, falls.Reason);
            if (filling is null) test.Is("weight of the lid with its two ribs", falls.Numbers.Single(number => number.Name == CatchWords.Weight).High);
            else Assert.Equal(14.1, info.Lines.Single(line => line.Name == CatchWords.Contents).Numbers.Single(number => number.Name == CatchWords.SureMass).Low!.Value, 0.2);
        }

        Assert.Equal("good", (await Catch(objects, lid, box, "14")).Lines.Single(line => line.Name == CatchWords.Contents).Verdict);
        Assert.NotEqual("good", (await Catch(objects, lid, box, "14.3")).Lines.Single(line => line.Name == CatchWords.Contents).Verdict);

        // The making of the gap. With a missing height of the layers the answer is not known, and a stair is a whole layer when the floor is between two layers.
        await CheckCatchTests.Sent(objects, new AddFitCommand { Function = FitRecord.SlideWide, Faces = Slopes(box, lid) });
        foreach (var (first, layer, grade) in ((double, double, int)[])[(0.08, 0.08, 11), (0.08, 0.08, 9), (0.24, 0.16, 11), (0.20, 0.08, 9), (0.08, 0, 9)])
        {
            string[] layers = [CheckMakingTests.Value("firstLayer", FormattableString.Invariant($"{first}")), .. layer == 0 ? Array.Empty<string>() : [CheckMakingTests.Value("layer", FormattableString.Invariant($"{layer}"))]];
            var process = await CheckMakingTests.Own(objects, [.. CheckMakingTests.Grade(grade), .. layers]);
            foreach (var body in new[] { box, lid })
                await CheckMakingTests.Way(objects, body, process, (0, 0, -1));
            var info = await objects.Asked<MakingCheckInfo>(new CheckMakingQuery { BodyIds = $"{box},{lid}" });
            var line = info.Lines.Single(line => line.FitId is not null);
            if (layer == 0)
            {
                Assert.Equal("not-verified", line.Verdict);
                continue;
            }

            if (first == 0.20)
            {
                Assert.Equal(("good", 0.1807 - 0.04), (line.Verdict, Math.Round(line.Worst!.Low, 4)));
                continue;
            }

            var name = FormattableString.Invariant($"layers of {layer:0.00}, IT{grade}");
            test.Is($"{name}, low", line.Worst!.Low);
            test.Is($"{name}, high", line.Worst.High);
            test.Is($"{name}: answer", line.Verdict);

            // The lips do not hang, and no line says "good" for them.
            Assert.DoesNotContain(info.Lines, other => other.SurfaceBodyId is not null);
            if (grade != 9) continue;
            test.Is("line of the drop of the lip", "absent");
            test.Is("surface in the air under the slanted lips", info.Parts.Single(part => part.BodyId == box).InAir!.Area);
        }

        // The start sheet of a printer goes from IT9 to IT14: the word stays "depends", and the line names the class and the layers to have.
        // With no thickness of the layers the line still names them, and with no first layer it names nothing.
        foreach (var (worst, layers, word, better) in ((int, string[], string, ClassChoice?)[])
            [(14, ["firstLayer", "layer"], "depends", new("IT9", 0.08)), (9, ["firstLayer", "layer"], "depends", null), (14, ["firstLayer"], "not-verified", new("IT9", 0.08)), (14, ["layer"], "not-verified", null)])
        {
            var process = await CheckMakingTests.Own(objects, [.. CheckMakingTests.Grades(9, worst, 9, worst), .. layers.Select(key => CheckMakingTests.Value(key, "0.2"))]);
            foreach (var body in new[] { box, lid })
                await CheckMakingTests.Way(objects, body, process, (0, 0, -1));
            var line = (await objects.Asked<MakingCheckInfo>(new CheckMakingQuery { BodyIds = $"{box},{lid}" })).Lines.Single(line => line.FitId is not null);
            Assert.Equal((word, better), (line.Verdict, line.Better));
        }

        foreach (var (shift, side) in ((double, string)[])[(0, "lid in the middle"), (0.1, "lid moved 0.10")])
        {
            if (shift > 0)
            {
                await CheckCatchTests.Sent(objects, new RemoveJointCommand { JointId = await objects.Session.Read((document, _) => document.Joints.First(joint => joint.ChildBodyId == lid).Id) });
                await CheckCatchTests.Sent(objects, new PlaceBodyCommand { BodyId = lid, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = shift, Dz = 0 });
            }

            var line = (await objects.Asked<FitsCheckInfo>(new CheckFitsQuery())).Lines.First(line => line.Function == FitRecord.SlideWide);
            Assert.Equal("good", line.Verdict);
            test.Is($"gap in height, {side}", line.TotalGap);
            if (shift == 0) test.Is("gap along the normal, each side, lid in the middle", line.SideGaps![0]);
            else test.Is($"{side}: far side", line.SideGaps![0]);
            if (shift > 0) test.Is($"{side}: near side", line.SideGaps![1]);
        }

        // The bend is a middle number: only the hold that it gives is in the answer.
        test.Whole("bend of each arm, printed full", "bend of each arm, filling not known");
    }

    private static async Task<CatchCheckInfo> Catch(PlantedObjects objects, Guid lid, Guid box, string? contents)
        => await objects.Asked<CatchCheckInfo>(new CheckCatchQuery { StrengthCheckId = await CheckCatchTests.Asked(objects, lid, box, contents) });

    // The option goes in a box that has a lid and out of it again, and a size that gives no slope is refused.
    [NativeManifoldFact]
    public async Task A_Lid_Gets_The_Slope_And_Loses_It()
    {
        using var objects = new PlantedObjects();
        var (_, hollow) = await Hollowed(objects);
        var flat = Cut(hollow);
        var cut = await objects.Made(flat);
        var lid = await objects.Made(new CreateLidCommand { CutId = cut });
        var (cutBefore, lidBefore) = (await Volume(objects.Session, cut), await Volume(objects.Session, lid));
        foreach (var bad in new[] { Sloped(flat) with { LipRise = 0 }, Sloped(flat) with { LipRise = double.NaN }, Sloped(flat) with { LipRise = -1.7 } })
            Assert.Equal(DiagnosticCodes.LidInvalid, (await objects.Session.Apply(Set(bad, cut))).Error?.Code);
        await CheckCatchTests.Sent(objects, Set(Sloped(flat), cut));
        Assert.True(await Volume(objects.Session, lid) > lidBefore + 100);
        await CheckCatchTests.Sent(objects, Set(flat, cut));
        Assert.Equal((cutBefore, lidBefore), (await Volume(objects.Session, cut), await Volume(objects.Session, lid)));
    }
}
