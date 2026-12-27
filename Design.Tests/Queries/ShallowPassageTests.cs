using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Queries;

// P0.536 (TASK-1705, ADR-0859): a part that passes over another part, as a drawn catch does, is "not verified". Each other overlap stays "refused".
// A plate of 20 slides along x in a closed channel. Its hook at x 4 to 6 goes down to z 1. A bump of the floor stands in the way of the hook only,
// so each distance is the start of the bump less 6, and the depth is its height less 1.
public sealed class ShallowPassageTests
{
    [NativeManifoldTheory]
    [InlineData("none", 0, 0, 0, 0, 30, "free", "pass", 0, 0)]
    [InlineData("shallow", 20, 2, 2, 2, 30, "over", "undecided", 14, 1)]
    [InlineData("as deep and as long as permitted", 20, 8, 2, 2.125, 30, "over", "undecided", 14, 1.125)]
    [InlineData("too deep", 20, 2, 2, 2.1875, 30, "stop", "fail", 14, 0)]
    [InlineData("too long", 20, 8.125, 2, 1.5, 30, "stop", "fail", 14, 0)]
    [InlineData("tight along the whole way", 7, 53, 2, 1.0625, 30, "stop", "fail", 1, 0)]
    [InlineData("a thin post has its two sides", 20, 1, 0.5, 3.5, 30, "stop", "fail", 14, 0)]
    [InlineData("not free again at the end", 20, 2, 2, 2, 16, "stop", "undecided", 14, 0)]
    [InlineData("a wall after it", 20, 2, 2, 2, 30, "stop", "fail", 20, 0)]
    [InlineData("squeezed between two", 20, 2, 2, 2, 30, "stop", "fail", 14, 0)]
    [InlineData("squeezed, with a narrow slit", 20, 2, 2, 2, 30, "stop", "fail", 14, 0)]
    [InlineData("squeezed, with a slit", 20, 2, 2, 2, 30, "over", "undecided", 14, 1)]
    public async Task A_Short_And_Shallow_Overlap_Is_Not_Verified_And_Each_Other_One_Is_Refused(string what, double at, double length, double half, double height, double way, string word, string outcome, double distance, double depth)
    {
        using var objects = new PlantedObjects();
        var foot = await objects.Made(new CreateBoxCommand { SizeX = 10, SizeY = 16, SizeZ = 14 });
        var ground = await objects.Moved(foot, -5, 0, 3);
        List<(double X0, double X1, double Y0, double Y1, double Z0, double Z1)> added = [(0, 60, -8, 8, -4, 0), (0, 60, -8, -5.5, 0, 10), (0, 60, 5.5, 8, 0, 10), (0, 60, -8, 8, 8.5, 10)];
        if (length > 0)
            added.Add((at, at + length, -half, half, -1, height));
        if (what.StartsWith("a wall", StringComparison.Ordinal))
            added.Add((40, 42, -6, 6, -1, 9));
        foreach (var b in added)
            ground = await objects.Joined(ground, await objects.Block(b.X0, b.X1, b.Y0, b.Y1, b.Z0, b.Z1));
        if (what.StartsWith("squeezed", StringComparison.Ordinal))
            ground = await objects.Joined(ground, await objects.Block(at, at + length, -half, half, 8.1, 9));
        var plate = await objects.Joined(await objects.Block(0, 20, -5, 5, 4, 8), await objects.Block(4, 6, -2, 2, 1, 4));
        if (what.StartsWith("squeezed", StringComparison.Ordinal))
            plate = await objects.Joined(plate, await objects.Block(4, 6, -2, 2, 7, 8.4));
        if (what.Contains("slit", StringComparison.Ordinal))
            plate = await objects.Cut(plate, await objects.Block(2, 21, -6, 6, 5, what.Contains("narrow", StringComparison.Ordinal) ? 6.25 : 6.5));

        var order = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery { BodyIds = $"{ground},{plate}" });
        var joint = await objects.Made(new AddJointCommand { Kind = "slider", ParentBodyId = ground, ParentFeatureId = foot, ParentElement = "+x", ChildBodyId = plate, AsPlaced = true, LowerDistance = 0, UpperDistance = way }, "jointId");
        var travel = await objects.Asked<TravelInfo>(new CheckTravelQuery { JointId = joint });

        Assert.Equal((word, outcome), (travel.Free switch { true => "free", null => "over", _ => "stop" }, order.Outcome));
        Assert.Equal(outcome == "undecided", order.Fault?.Contains("'Held by a catch'", StringComparison.Ordinal) ?? false);
        if (word == "over")
            Assert.Equal((plate, distance, depth), (Assert.Single(travel.Shallow!).MovingBodyId, Math.Round(travel.Shallow![0].From, 3), Math.Round(travel.Shallow[0].Depth, 3)));
        if (word == "stop")
            Assert.Equal(distance, travel.Contact!.Distance, 0.02);
    }

    // The rule of the prisms knows these stops at 0 with no sweep. A sweep that passes its limit, or that has no work left, opens no way.
    [NativeManifoldTheory]
    [InlineData(false, 200_000, 100_000)]
    [InlineData(false, 200_000, 1)]
    [InlineData(false, 1, 100_000)]
    [InlineData(true, 200_000, 100_000)]
    [InlineData(true, 200_000, 1)]
    [InlineData(true, 0, 0)]
    public async Task A_Limit_Of_The_Sweeps_Never_Opens_A_Way(bool pin, long sweeps, long shares)
    {
        using var objects = new PlantedObjects();
        var first = await objects.Block(0, 20, 0, 20, 0, 20);
        if (pin)
            await objects.Cut(first, await objects.Bar(6, 10, 10, -1, 21));
        await (pin ? objects.Bar(6.004, 10, 10, 0, 20) : objects.Block(5, 25, 5, 25, 5, 25));
        var handler = new CheckAssemblyOrderQueryHandler { Limits = (100_000, sweeps, shares) };
        var result = await objects.Session.Read((document, _) => handler.Handle(new CheckAssemblyOrderQuery(), SectionView.Live(document), null!, CancellationToken.None)).Unwrap();
        Assert.Equal("fail", ((AssemblyOrderInfo)result.Result!).Outcome);
    }
}
