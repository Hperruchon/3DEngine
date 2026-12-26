using Design.Core.Mechanics;
using Design.Values;
using Xunit;

namespace Design.Tests.Mechanics;

// Row S7.21 (TASK-1676, ADR-0839; docs/design/sheets/sol-chocs-marche.md, sections 6.7 to 6.9): each condition of "good" for a machine that stands. The good case: a machine of 35 mm that
// needs a friction of 0.1 on a floor of 0.3, with its load 5 mm inside the border and a body 5 mm above the floor. A start can be 0.1 mm higher.
//
// To turn over with its load d inside the border, it lifts its mass centre by sqrt(d² + 35²) - 35 mm: 0.355 mm for 5 mm, 0.129 mm for 3 mm, and 0.089 mm for 2.5 mm.
// With 5 mm, the start of 0.1 mm rocks it by 0.1 * 5 / 0.355 = 1.41 mm, so a body needs 1.51 mm above the floor.
public sealed class GroundStandTests
{
    private const ValueState Known = ValueState.Measured;
    private static readonly StandRun First = new(new(0.1, 5e-3, 5e-3, 1e-9), default);
    private static readonly StandCase Base = new(ValueState.Sheet, new(0.3, null, 0.3, Known), 2, 4, 1e-4, 35e-3, [First]);

    private static StandCase One(double friction = 0.1, double inside = 5e-3, double height = 5e-3, double move = 1e-9, StandNumbers changes = default)
        => Base with { Runs = [new(new(friction, inside, height, move), changes)] };

    // A value with a range: the friction that the machine needs at its two ends.
    private static StandCase Ends(double low, double high) => Base with { Runs = [First, First with { Numbers = First.Numbers with { Friction = low } }, First with { Numbers = First.Numbers with { Friction = high } }] };

    public static TheoryData<string> Good => [.. Goods.Keys];
    public static TheoryData<string> NotGood => [.. NotGoods.Keys];

    private static readonly Dictionary<string, StandCase> Goods = new()
    {
        ["the good case"] = Base,
        ["a published friction of 1.2 times the need"] = One(0.249) with { Friction = new(0.3, null, 0.4, ValueState.Published) },
        ["a measured friction needs no such margin"] = One(0.299),
        ["the need has more than ten errors of room"] = One(0.2, changes: new(0.0099, 0, 0, 0)),
        ["the load has room to the border"] = One(inside: 3e-3),
        ["the other body has room to the floor"] = One(height: 1.55e-3),
        ["the largest tested machine"] = Base with { MassRatio = 100, Points = 40, Friction = new(0.3, null, 1.5, Known) },
        ["both ends of a range have room"] = Ends(0.05, 0.19),
    };

    private static readonly Dictionary<string, (StandCase Case, Verdict Word, string Reason)> NotGoods = new()
    {
        ["an unknown friction"] = (Base with { Friction = new(0.3, null, 0.3, ValueState.Unknown) }, Verdict.NotVerified, MotionGround.UnknownFriction),
        ["an unconfirmed value"] = (Base with { State = ValueState.Unconfirmed }, Verdict.NotVerified, MotionGround.UnknownFriction),
        ["a supposed friction"] = (Base with { Friction = new(0.3, null, 0.3, ValueState.Supposed) }, Verdict.Depends, StandCase.IsSupposed),
        ["a supposed value"] = (Base with { State = ValueState.Supposed }, Verdict.Depends, StandCase.IsSupposed),
        ["a mass ratio above 100"] = (Base with { MassRatio = 100.1 }, Verdict.Depends, StandCase.OutsideTested),
        ["a mass ratio that is no number"] = (Base with { MassRatio = double.NaN }, Verdict.Depends, StandCase.OutsideTested),
        ["more than 40 contacts"] = (Base with { Points = 41 }, Verdict.Depends, StandCase.OutsideTested),
        ["a friction above 1.5"] = (Base with { Friction = new(0.3, null, 1.51, Known) }, Verdict.Depends, StandCase.OutsideTested),
        ["a friction with no low side"] = (Base with { Friction = new(null, 0.3, 0.4, Known) }, Verdict.Depends, StandCase.OutsideTested),
        ["a friction with no high side"] = (Base with { Friction = new(0.3, null, null, Known) }, Verdict.Depends, StandCase.OutsideTested),
        ["an end of a range that slips"] = (Base with { Runs = [First, First, null] }, Verdict.Depends, StandCase.RangeDecides),
        ["one end of a range was not calculated"] = (Base with { Runs = [First, First] }, Verdict.Depends, StandCase.RangeDecides),
        ["no run"] = (Base with { Runs = [] }, Verdict.Depends, StandCase.RangeDecides),
        ["a published friction that is too near"] = (One(0.251) with { Friction = new(0.3, null, 0.4, ValueState.Published) }, Verdict.Depends, StandCase.NearSlip),
        ["a friction from a sheet that is too near"] = (One(0.251) with { Friction = new(0.3, null, 0.4, ValueState.Sheet) }, Verdict.Depends, StandCase.NearSlip),
        ["less than ten errors of room"] = (One(0.2, changes: new(0.0101, 0, 0, 0)), Verdict.Depends, StandCase.NearSlip),
        ["two times the change of a range is too much"] = (Ends(0.05, 0.21), Verdict.Depends, StandCase.NearSlip),
        ["the changes of two ranges add up"] = (Base with { Runs = [First, .. Ends(0.1, 0.16).Runs.Skip(1), .. Ends(0.1, 0.16).Runs.Skip(1)] }, Verdict.Depends, StandCase.NearSlip),
        ["the load is near the border"] = (One(inside: 2.5e-3), Verdict.Depends, StandCase.NearBorder),
        ["the error of the load is too large"] = (One(inside: 3e-3, changes: new(0, 0.05e-3, 0, 0)), Verdict.Depends, StandCase.NearBorder),
        ["the load is on the border"] = (One(inside: 0), Verdict.Depends, StandCase.NearBorder),
        ["the other body can touch the floor"] = (One(height: 1.45e-3), Verdict.Depends, StandCase.NearFloor),
        ["a foot that creeps"] = (One(move: 1.1e-4), Verdict.Depends, StandCase.Moves),
        ["a number that is no number"] = (One(double.NaN), Verdict.Depends, StandCase.NearSlip),
    };

    [Theory]
    [MemberData(nameof(Good))]
    public void A_Machine_With_Room_Is_Good(string what) => Assert.Equal((Verdict.Good, StandCase.Stands), Goods[what].Judge());

    [Theory]
    [MemberData(nameof(NotGood))]
    public void One_Missing_Condition_Is_Not_Good(string what) => Assert.Equal((NotGoods[what].Word, NotGoods[what].Reason), NotGoods[what].Case.Judge());
}
