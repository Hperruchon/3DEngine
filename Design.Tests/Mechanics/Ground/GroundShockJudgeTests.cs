using Design.Mechanics.Ground;
using static Design.Tests.Mechanics.Ground.GroundScenes;
using Design.Values;

namespace Design.Tests.Mechanics.Ground;

// Shocks of random machines with joints, friction and bounces, against a second way (row S7.9): free bodies, a line for each speed that a joint holds, and
// ShockLaw. It shares only GroundShock with the step, and ShockLaw judges GroundShock.
public class GroundShockJudgeTests(Xunit.Abstractions.ITestOutputHelper output)
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void No_Shock_Of_A_Machine_Gives_Energy(int seed)
    {
        const int many = 40;
        var machines = new RandomMachines(seed);
        var (shocks, open, linked, order, worst, doubt, most) = (0, 0, 0, 0, 0.0, 0.0, double.NegativeInfinity);
        for (var i = 0; i < many; i++)
        {
            var (step, start, second, masses) = machines.Next();
            var fault = second.ShockFault(out var isSolved, out _);
            Assert.True(fault is null, $"{i}: {fault}");
            var (answers, speeds, pushes) = second.Rows();
            if (!Enumerable.Range(0, second.Places.Count).Any(place => speeds[3 * place] < -1e-9))
                continue;

            double Energy(GroundState state) => masses.Zip(step.Bodies(state), (own, bodies) => GroundStepTests.Momentum(own, bodies).Energy).Sum();
            var before = Energy(start);
            foreach (var way in new[] { ShockOrder.Together, ShockOrder.FirstToLast, ShockOrder.LastToFirst })
            {
                var pieces = step.InOrder(way).Next(start, 1e-7, out var why);
                if (pieces is null)
                {
                    Assert.True(way != ShockOrder.Together || !isSolved, $"{i}: {why}");
                    open++;
                    continue;
                }
                var landing = pieces[0];
                Assert.True(landing.IsLanding, $"{i}: no landing");
                var gain = Energy(landing.End) - before;
                Assert.True(gain <= 1e-9 * before, $"{i} {way}: it gives {gain} J of {before} J");
                Assert.Equal(gain, landing.Work.Landings, 1e-9 * before);
                most = Math.Max(most, gain / before);
                if (way != ShockOrder.Together)
                    continue;

                (shocks, linked, order) = (shocks + 1, linked + (second.Held.Count > 0 ? 1 : 0), order + (landing.DependsOnOrder ? 1 : 0));
                var expected = second.After(GroundShock.Of(answers, speeds, pushes, [.. second.Places.Select(place => place.Bounce)], ValueState.Typed)!.All);
                var found = masses.Zip(step.Bodies(landing.End)).SelectMany(group => group.First.Zip(group.Second,
                    (mass, body) => (Velocity: body.Velocity + body.TurnRate.Cross(body.Turn * mass.Centre), body.TurnRate)));
                var far = expected.Zip(found, (one, two) => Math.Max((one.Velocity - two.Velocity).Length(), 0.05 * (one.TurnRate - two.TurnRate).Length())).Max();

                // Three contacts that stick can push against each other in many ways, and each way has its own return. The orders show this doubt.
                if (landing.DependsOnOrder)
                    doubt = Math.Max(doubt, far);
                else
                    worst = Math.Max(worst, far);
            }
        }
        output.WriteLine($"{shocks} shocks, {linked} with joints, {order} depend on the order, {open} with no number, {worst} m/s, {doubt} m/s with a doubt, {most}");

        // The solver has an error of 1e-7 m/s at a contact, and a light part that feels little of the contact moves more.
        Assert.True(worst < 5e-5, $"{worst} m/s");
    }
}
