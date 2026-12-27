using Design.Contracts.Fits;
using Design.Contracts.Strength;
using Design.Core.Commands;
using Design.Core.Exact;
using Design.Core.Features;
using Design.Core;
using Design.Core.Queries;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Lids;

// ADR-0864 (row B5.10, TASK-1715): the lid that only two clips hold. CatchTests holds the numbers of the law.
public sealed class ClipTests
{
    private static CutForLidCommand Clip(Guid body, double along = 2, double length = 34, double bump = 0.8, double window = 5) => new()
    {
        CommandId = Guid.NewGuid(), BodyId = body, Kind = CutForLidCommand.Clip, OpenFace = "+z", DirectionX = 1, DirectionY = 0, DirectionZ = 0, GapFunction = FitRecord.DropIn,
        LidThickness = 2.5 * along, RimDepth = 8, RimThickness = along, ArmLength = length, ArmWidth = 10, HookLength = 2.4, NotchLength = window, SlitWidth = 1.6, BumpHeight = bump, BumpCrest = 0.4,
    };

    private static async Task<(Guid Box, Guid Lid, CatchCheckInfo Info)> Made(PlantedObjects objects, Func<Guid, CutForLidCommand> cut, Func<Guid, Guid, Task<(Guid Box, Guid Lid)>>? then = null)
    {
        var (_, hollow) = await LidTests.Hollowed(objects);
        var box = await objects.Made(cut(hollow));
        var lid = await objects.Made(new CreateLidCommand { CutId = box, BodyName = "lid" });
        await CheckCatchTests.Printed(objects, box);
        await CheckCatchTests.Printed(objects, lid);
        if (then is not null)
            (box, lid) = await then(box, lid);
        return (box, lid, await objects.Asked<CatchCheckInfo>(new CheckCatchQuery { StrengthCheckId = await CheckCatchTests.Asked(objects, lid, box) }));
    }

    // The first clip is good. The two others have the sizes of STR-15: the force is too much for a hand, and with a higher bump it breaks also with each
    // error of the printer on the good side.
    [NativeManifoldTheory]
    [InlineData(2, 34, 0.8, 5, "good", 0.1227, 10.783, "good", 12.052)]
    [InlineData(2.4, 10, 2.0, 3, "refused", 69.396, null, "depends", null)]
    [InlineData(2.4, 10, 2.4, 3, "refused", null, null, "refused", null)]
    public async Task A_Clip_Gives_Its_Two_Forces_With_Their_Low_And_High_Sides(
        double along, double length, double bump, double window, string opens, double? low, double? high, string breaks, double? closing)
    {
        using var objects = new PlantedObjects();
        var (_, _, info) = await Made(objects, body => Clip(body, along, length, bump, window));
        CatchLine Line(string name) => info.Lines.Single(line => line.Name == name);
        CatchNumber Number(string name) => Line(CatchWords.Opens).Numbers.Single(number => number.Name == name);

        Assert.Equal((opens, breaks), (Line(CatchWords.Opens).Verdict, Line(CatchWords.Breaks).Verdict));
        Assert.True(low is null || Math.Abs(Number(CatchWords.OpeningForce).Low!.Value - low.Value) < 0.001);
        Assert.Equal((high, closing), (Round(Number(CatchWords.OpeningForce).High), Round(Number(CatchWords.ClosingForce).High)));
        static double? Round(double? value) => value is { } number ? Math.Round(number, 3) : null;
    }

    [NativeManifoldFact]
    public async Task The_Closed_Lid_Touches_Nothing_And_The_Bumps_Hold_It()
    {
        using var objects = new PlantedObjects();
        var (_, hollow) = await LidTests.Hollowed(objects);
        var clip = Clip(hollow);
        var box = await objects.Made(clip);
        var lid = await objects.Made(new CreateLidCommand { CutId = box, BodyName = "lid" });

        // Two bumps of a trapezoid of 1.8 x (1.8 + 0.4) mm, as wide as the window without its gap.
        using var plain = new PlantedObjects();
        var rim = await plain.Made(clip with
        {
            BodyId = (await LidTests.Hollowed(plain)).Hollow, Kind = CutForLidCommand.Rim,
            ArmLength = null, ArmWidth = null, HookLength = null, NotchLength = null, SlitWidth = null, BumpHeight = null, BumpCrest = null,
        });
        var bumps = await LidTests.Volume(objects.Session, box) - await LidTests.Volume(plain.Session, rim);
        Assert.Equal(2 * 1.8 * 2.2 * (5 - (2 * 0.345)), bumps, 0.001);
        foreach (var (x, z, touches) in ((double, double, bool)[])[(0, 0, false), (0.17, 0, false), (-0.34, 0, false), (0.17, 3, true)])
        {
            lid = await objects.Moved(lid, x, 0, z); // From the place before.
            Assert.Equal(touches, await objects.Session.Read((document, _) =>
            {
                var live = SectionView.Live(document);
                return PlanarBoolean.Intersect(KernelProjection.Of(live, box).Solid!, KernelProjection.Of(live, lid).Solid!) is { } shared && !LengthTolerance.IsRounding(shared);
            }));
        }
    }

    // A lid that the check cannot read gives no number.
    [NativeManifoldTheory]
    [InlineData("cut", CatchWords.ArmShape)]
    [InlineData("moved", CatchWords.NotInPlace)]
    [InlineData("flat", CatchWords.LayersAcross)]
    public async Task A_Clip_That_Is_Not_As_Drawn_Has_No_Word(string change, string reason)
    {
        using var objects = new PlantedObjects();
        var (_, _, info) = await Made(objects, body => Clip(body), async (box, lid) =>
        {
            lid = change switch
            {
                "cut" => await objects.Cut(lid, await objects.Block(40, 60, -2, 2, 0, 15)),
                "moved" => await objects.Moved(lid, 0, 0, 1),
                _ => lid,
            };
            if (change == "flat")
                await CheckCatchTests.Process(objects, lid);
            return (box, lid);
        });
        var falls = info.Lines.Single(line => line.Name == CatchWords.Falls);
        Assert.Equal(("not-verified", reason), (falls.Verdict, falls.Reason));
    }
}
