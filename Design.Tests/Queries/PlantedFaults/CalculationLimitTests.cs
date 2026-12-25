using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Geometry;

namespace Design.Tests.Queries.PlantedFaults;

// Row P0.275 (TASK-0801): one fault for each fixed limit of a calculation. Above its limit a check gives no answer, and its message
// names the limit. It never says that the object is good.
public sealed class CalculationLimitTests
{
    private static async Task NotChecked<T>(PlantedObjects objects, Query query, string code, string limit) where T : class
    {
        var result = await objects.Session.Query<T>(query);
        Assert.Null(result.Result);
        Assert.Equal(code, result.Error?.Code);
        Assert.Contains(limit, result.Error!.Message, StringComparison.Ordinal);
    }

    // Poses: the last of 21 poses puts the slider 3 into a block. The query takes 20 poses.
    [NativeManifoldFact]
    public async Task A_Fault_In_The_Pose_Above_The_Limit_Is_Not_Checked()
    {
        using var objects = new PlantedObjects();
        var parent = await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 });
        var child = await objects.Made(new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 6 });
        var joint = await objects.Made(new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x",
            ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z", Distance = 0, LowerDistance = 0, UpperDistance = 20,
        }, "jointId");
        await objects.Block(35, 40, -5, 5, -3, 3);
        var bad = $"{joint}:12";
        Assert.Single(Assert.Single((await objects.Asked<PosesInfo>(new CheckPosesQuery { Poses = bad })).Poses).Faults);

        var poses = string.Join("|", Enumerable.Repeat($"{joint}:0", 20).Append(bad));

        await NotChecked<PosesInfo>(objects, new CheckPosesQuery { Poses = poses }, DiagnosticCodes.CheckPoseInvalid, "limit of 20 ");
    }

    // Sweep: a pin in a knuckle that is closed at its two ends (fault 2-F) can never leave. It was above the limit before ADR-0611. OrderSweepTests has
    // the limits of the order.
    [NativeManifoldFact]
    public async Task A_Closed_Pin_Is_Stuck()
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Bar(7, 0, 0, -1, 31), await objects.Bar(3.113, 0, 0, 0, 30));
        await objects.Bar(3, 0, 0, 0.1, 29.9);

        await Stuck(objects);
    }

    // Contact: a block touches a wall, so its gap is closed. The limit of a check is 150,000 tests. This case gives a limit of one test,
    // because a case above 150,000 tests needs some seconds.
    [NativeManifoldFact]
    public async Task A_Closed_Gap_Above_The_Limit_Of_The_Contact_Is_Not_Checked()
    {
        using var objects = new PlantedObjects();
        await objects.Block(0, 10, 0, 1.625, 0, 10);
        await objects.Block(0, 10, 1.625, 64.875, 0, 10);

        await NotChecked<InterferenceInfo>(objects, new CheckInterferenceQuery { WorkLimit = 1 }, DiagnosticCodes.CheckWorkLimit, "limit of 1 tests ");
    }

    // Triangles: 40,001 loose triangles are no solid.
    [NativeManifoldFact]
    public async Task Loose_Triangles_Above_The_Limit_Of_The_Pieces_Are_Not_Checked()
    {
        using var objects = new PlantedObjects();
        await objects.Mesh([.. Enumerable.Range(0, 40_001).Select(k => (float[])[0, 0, k, 10, 0, k, 0, 10, k])]);

        await NotChecked<WallsAndGapsInfo>(objects, new CheckWallsAndGapsQuery(), DiagnosticCodes.CheckWorkLimit, "40001 pieces of their bodies, above the limit of 40000 ");
    }

    // Exact cuts: a block in a closed void can never leave. A good pin in its hole, before it in the list, took all the cuts before ADR-0611.
    [NativeManifoldFact]
    public async Task A_Closed_Block_Is_Stuck()
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Bar(7, 0, 0, 0, 13.795), await objects.Bar(3.113, 0, 0, -1, 15));
        await objects.Bar(3, 0, 0, -8, 22);
        await objects.Cut(await objects.Block(10, 20, 0, 10, 0, 10), await objects.Block(12, 18, 2, 8, 2, 8));
        await objects.Block(13, 17, 3, 7, 3, 7);

        await Stuck(objects);
    }

    // The last two bodies close each other in, and all the others leave.
    private static async Task Stuck(PlantedObjects objects)
    {
        var info = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());
        Assert.False(info.Complete);
        Assert.Equal(2, info.Stuck.Count);
        Assert.All(info.Stuck, part => Assert.Equal(6, part.Blocks.Select(block => block.Direction).Distinct().Count()));
    }
}
