using Design.Contracts.Fits;
using Design.Core.Queries;
using Design.Tests.Fits;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Queries;

// ADR-0620 items 1 and 2 (row B5.8, TASK-1645): the pin of 3.000 of the hinge box in a knuckle of 7, 8 long, with its hole of 2.989
// (docs/design/objects.md, section 5.2). The tightening of 0.011 is in the range of the function "press", from 0.002 to 0.012.
public sealed class PressedPinTests
{
    // The hole of 2.984 has a tightening of 0.016, which is out of the range.
    [NativeManifoldTheory]
    [InlineData(2.989, FitRecord.Press, true)]
    [InlineData(2.989, null, false)]
    [InlineData(2.984, FitRecord.Press, false)]
    [InlineData(2.989, FitRecord.TurnFine, false)]
    public async Task Only_A_Pin_With_The_Function_And_Its_Tightening_Leaves(double hole, string? function, bool complete)
    {
        using var objects = new PlantedObjects();
        await Pressed(objects, await Knuckle(objects, hole), await objects.Bar(3, 0, 0, -8, 22), function);

        var info = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());

        Assert.Equal(complete, info.Complete);
        // It leaves along its axis only, and with no function it is stuck at once in each direction.
        Assert.All(info.Steps.Where(step => step.Direction is not null), step => Assert.EndsWith("z", step.Direction, StringComparison.Ordinal));
        Assert.All(info.Stuck.SelectMany(part => part.Blocks), block => Assert.Equal(0, block.Distance));
    }

    // The material that stops the pin at each side keeps its size: the ends of a hole that is closed, and a small bar at each end of an open hole.
    [NativeManifoldTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_Pin_That_Is_Enclosed_Does_Not_Leave(bool closed)
    {
        using var objects = new PlantedObjects();
        var knuckle = await objects.Bar(7, 0, 0, 0, 12);
        if (closed)
            knuckle = await objects.Cut(knuckle, await objects.Bar(2.989, 0, 0, 1, 11));
        else
            knuckle = await objects.Joined(await objects.Cut(knuckle, await objects.Bar(2.989, 0, 0, -1, 13)), await objects.Block(-3, 3, -0.5, 0.5, -1, 0.5), await objects.Block(-3, 3, -0.5, 0.5, 11.5, 13));
        await Pressed(objects, knuckle, await objects.Bar(3, 0, 0, 1, 11), FitRecord.Press);

        Assert.False((await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery())).Complete);
    }

    // A head of 3.1, a little larger than the pin, stops it on its own side only.
    [NativeManifoldTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_Head_Keeps_Its_Size(bool atEachEnd)
    {
        using var objects = new PlantedObjects();
        var knuckle = await Knuckle(objects, 2.989);
        var pin = await objects.Joined(await objects.Bar(3, 0, 0, -8, 22), await objects.Bar(3.1, 0, 0, 20, 22));
        if (atEachEnd)
            pin = await objects.Joined(pin, await objects.Bar(3.1, 0, 0, -8, -6));
        await Pressed(objects, knuckle, pin, FitRecord.Press);

        Assert.Equal(!atEachEnd, (await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery())).Complete);
    }

    // The heads that are a little larger than the pin, as the review of the row found them: the ring for the pin must not let them pass.
    [NativeManifoldTheory]
    [InlineData(3, 2.989, 3.002)]
    [InlineData(3, 2.989, 3.014)]
    [InlineData(60, 59.96, 60.07)]
    [InlineData(60, 59.96, 60.2)]
    [InlineData(60, 59.96, 60.4)]
    public async Task A_Head_A_Little_Larger_Than_The_Pin_Does_Not_Go_Through(double pin, double hole, double head)
    {
        using var objects = new PlantedObjects();
        var knuckle = await objects.Cut(await objects.Bar(pin * 2, 0, 0, 0, 8), await objects.Bar(hole, 0, 0, -1, 9));
        var bar = await objects.Joined(await objects.Bar(pin, 0, 0, -8, 22), await objects.Bar(head, 0, 0, 20, 22), await objects.Bar(head, 0, 0, -8, -6));
        await CheckFitsTests.Fit(objects, FitRecord.Press, await Round(objects, knuckle, hole / 2, 0.001), await Round(objects, bar, pin / 2, 0.0005));

        Assert.False((await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery())).Complete);
    }

    private static async Task<Guid> Knuckle(PlantedObjects objects, double hole)
        => await objects.Cut(await objects.Bar(7, 0, 0, 0, 8), await objects.Bar(hole, 0, 0, -1, 9));

    private static async Task Pressed(PlantedObjects objects, Guid knuckle, Guid pin, string? function)
    {
        if (function is not null)
            await CheckFitsTests.Fit(objects, function, await Round(objects, knuckle, 1.49), await Round(objects, pin, 1.5));
    }

    // The name of the face around the z axis with a radius.
    private static async Task<string> Round(PlantedObjects objects, Guid body, double radius, double within = 0.02)
    {
        var tag = (await objects.Solid(body)).Polygons.First(polygon => polygon.Plane.Normal.Z.IsZero
            && polygon.Vertices.All(point => Math.Abs(Math.Sqrt((point.X.ToDouble() * point.X.ToDouble()) + (point.Y.ToDouble() * point.Y.ToDouble())) - radius) < within)).Tag;
        return $"face:{tag.Feature}:{tag.Element}";
    }
}
