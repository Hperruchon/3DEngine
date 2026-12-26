using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Fits;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Lids;

// ADR-0318 (row B5.13, TASK-0696): the lid that is put on box 1. A second agent calculated each number of the first table before the code.
public sealed class RimTests
{
    private static CutForLidCommand Rim(Guid body) => new()
    {
        CommandId = Guid.NewGuid(), BodyId = body, Kind = CutForLidCommand.Rim, OpenFace = "+z", DirectionX = 1, DirectionY = 0, DirectionZ = 0, GapFunction = FitRecord.DropIn,
        LidThickness = 2.4, RimDepth = 5, RimThickness = 1.6,
    };

    private static async Task<(double Low, double High)> Heights(PlantedObjects objects, Guid body)
    {
        var heights = (await objects.Asked<Tessellation>(new GetTessellationQuery { BodyId = body })).Positions.Where((_, i) => i % 3 == 2).ToList();
        return (heights.Min(), heights.Max());
    }

    // The box is 100 mm long at first, so the row of 140 mm is also the lid that follows its box.
    [NativeManifoldTheory]
    [InlineData(100, null, 0, 0, 43984.896, 18796.256, 0.345, "good")]
    [InlineData(100, 0.35, 0, 0, 43984.896, 18796.096, 0.35, "good")]
    [InlineData(100, 0.0, 0, 0, 43984.896, 18807.296, 0, "refused")]
    [InlineData(140, 0.35, 1, 2, 56925.696, 26512.256, 0.35, "good")]
    public async Task The_Rim_Goes_Into_The_Opening(double length, double? gap, double longer, double wider, double boxVolume, double lidVolume, double measured, string word)
    {
        using var objects = new PlantedObjects();
        var (space, hollow) = await LidTests.Hollowed(objects);
        var wanted = Rim(hollow) with { Gap = gap, LidLengthExtra = longer, LidWidthExtra = wider };
        var cut = await objects.Made(wanted with { RimDepth = 8, RimThickness = 2, Gap = 0.2 });
        var lid = await objects.Made(new CreateLidCommand { CutId = cut, BodyName = "lid" });
        foreach (var axis in "xy")
        {
            await CheckFitsTests.Fit(objects, FitRecord.DropIn, LidTests.Face(lid, $"rim-{axis}"), LidTests.Face(space, $"-{axis}"),
                LidTests.Face(lid, $"rim+{axis}"), LidTests.Face(space, $"+{axis}"));
        }

        var joint = await objects.Made(new AddJointCommand
        {
            Kind = "slider", ParentBodyId = cut, ParentFeatureId = hollow, ParentElement = "+z", ChildBodyId = lid, ChildFeatureId = lid, ChildElement = "-z",
            Distance = 0, LowerDistance = 0, UpperDistance = 20,
        }, "jointId");
        // A change of the sizes, then of the box, gives the same lid as a lid made in one time.
        await objects.Made(LidTests.Set(wanted, cut), "cutId");
        await objects.Made(new SetBoxSizeCommand { BoxId = space, SizeX = length, SizeY = 60, SizeZ = 30 }, "boxId");

        Assert.Equal(boxVolume, await LidTests.Volume(objects.Session, cut), 1e-6);
        Assert.Equal(lidVolume, await LidTests.Volume(objects.Session, lid), 1e-6);
        // The third line is the plate on the walls, which has no function here.
        var lines = (await CheckFitsTests.Check(objects)).Lines.Where(line => line.FitId is not null).ToList();
        Assert.Equal(2, lines.Count);
        Assert.All(lines, line =>
        {
            Assert.Equal(word, line.Verdict);
            Assert.Equal(measured, line.TotalGap!.Value, 1e-9);
        });
        Assert.True((await objects.Asked<TravelInfo>(new CheckTravelQuery { JointId = joint })).Free);

        // The outside grows by the rim: the 30 mm between the floor of 2.4 and the rim do not change.
        var (floor, top) = await Heights(objects, cut);
        Assert.Equal(37.4, top - floor, 1e-5);
        Assert.Equal(30, (await Heights(objects, lid)).Low - floor - 2.4, 1e-5);
    }

    [NativeManifoldFact]
    public async Task A_Rim_With_No_Good_Lid_Is_Refused_With_Its_Reason()
    {
        using var objects = new PlantedObjects();
        var (_, hollow) = await LidTests.Hollowed(objects);
        var large = await objects.Made(LidTests.Hollow(await objects.Made(new CreateBoxCommand { SizeX = 501, SizeY = 60, SizeZ = 30 })));
        var good = Rim(hollow);
        foreach (var (command, code) in new (CutForLidCommand, string)[]
        {
            (good with { BodyId = await objects.Made(new CreateBoxCommand { SizeX = 80, SizeY = 36, SizeZ = 15 }) }, DiagnosticCodes.LidInvalid),
            (good with { OpenFace = "-z" }, DiagnosticCodes.LidInvalid),
            (good with { DirectionX = 0, DirectionZ = 1 }, DiagnosticCodes.LidInvalid),
            (good with { GapFunction = FitRecord.SlideWide }, DiagnosticCodes.LidInvalid),
            (good with { Catch = "magnet" }, DiagnosticCodes.LidInvalid),
            (good with { ArmLength = 55 }, DiagnosticCodes.LidInvalid),
            (good with { WallSide = 3.2 }, DiagnosticCodes.LidInvalid),
            (good with { Wall = 2.4 }, DiagnosticCodes.LidInvalid),
            (good with { RimDepth = null }, DiagnosticCodes.LidInvalid),
            (good with { RimThickness = 0 }, DiagnosticCodes.LidInvalid),
            (good with { Gap = -0.1 }, DiagnosticCodes.LidInvalid),
            (LidTests.Cut(hollow) with { Gap = 0.35 }, DiagnosticCodes.LidInvalid),
            // The rim is 59.655 wide, so two walls of 29.8275 leave nothing.
            (good with { RimThickness = 29.8275 }, DiagnosticCodes.LidNoRoom),
            // The opening is 60 and its gap 0.345: a rim that moves to one side takes a plate of 60.1 or 60.01 off the other wall.
            (good with { LidWidthExtra = -4.7 }, DiagnosticCodes.LidNoRoom),
            (good with { LidWidthExtra = -4.79 }, DiagnosticCodes.LidNoRoom),
            (good with { LidWidthExtra = -4.8 }, DiagnosticCodes.LidNoRoom),
            // The table of the gaps ends at 500.
            (good with { BodyId = large }, DiagnosticCodes.LidNoRoom),
        })
        {
            var result = await objects.Session.Apply(command with { CommandId = Guid.NewGuid() });
            Assert.True(result.Error?.Code == code, $"{command}: {result.Error?.Code} {result.Error?.Message}");
        }

        Assert.Null((await objects.Session.Apply(good with { RimThickness = 29.8, LidWidthExtra = -4.4, Catch = CutForLidCommand.Arms })).Error);
    }
}
