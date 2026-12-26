using Design.Core.Mechanics;
using Design.Values;
using Xunit;

namespace Design.Tests.Mechanics;

// Row S7.21 (TASK-1676, ADR-0839; docs/design/sheets/sol-chocs-marche.md, sections 6.7 to 6.9): each condition of "good" for a machine that stands. The good case: a machine of 35 mm that
// needs a friction of 0.1 on a floor of 0.3, with its load 8 mm inside the border and a body 5 mm above the floor. A start can lift a place by 0.1 mm + 35 mm * sqrt(2) * 0.1 degrees = 0.186 mm, and its energy counts two times: 0.373 mm.
//
// To turn over with its load d inside the border, it lifts its mass centre by sqrt(w² + 35²) - 35 mm, with w = d / sqrt(1 + friction²): 0.894 mm for 8 mm. The limit of 0.373 mm is at 5.15 mm.
// With 8 mm, the start rocks it by 0.373 * 7.96 / 0.894 = 3.32 mm, so a body needs 3.51 mm above the floor. With 0.417 of the weight on the floor, or arms that make the energy 2.40 times larger, the load comes to its limit.
// The start slides 0.373 * (1 / (0.3 - 0.1) + 4 * 0.1 / (1 - 0.5²)) = 2.06 mm, and a far end goes (1 + 2 * 35 / 7.96) times further: another object needs 20.2 + 3.51 = 23.7 mm.
public sealed class GroundStandTests
{
    private const ValueState Known = ValueState.Measured;
    private static readonly StandRun First = new(new(0.1, 8e-3, 5e-3, 1e-9, 1, 35e-3, 1, 1, 1), default);
    private static readonly StandCase Base = new(ValueState.Sheet, new(0.3, null, 0.3, Known), 0.5, 2, 4, [First]);

    private static StandCase One(double friction = 0.1, double inside = 8e-3, double height = 5e-3, double move = 1e-9, double load = 1, double size = 35e-3, double growth = 1, double distance = 1, double push = 1, StandNumbers changes = default)
        => Base with { Runs = [new(new(friction, inside, height, move, load, size, growth, distance, push), changes)] };

    // A value with a range: the friction that the machine needs at its two ends.
    private static StandCase Ends(double low, double high) => Base with { Runs = [First, First with { Numbers = First.Numbers with { Friction = low } }, First with { Numbers = First.Numbers with { Friction = high } }] };

    public static TheoryData<string> Good => [.. Goods.Keys];
    public static TheoryData<string> NotGood => [.. NotGoods.Keys];

    private static readonly Dictionary<string, StandCase> Goods = new()
    {
        ["the good case"] = Base,
        ["a published friction of 1.2 times the need"] = One(0.249) with { Friction = new(0.3, null, 0.4, ValueState.Published) },
        ["a measured friction needs no such margin"] = One(0.28),
        ["the need has more than ten errors of room"] = One(0.2, changes: default(StandNumbers) with { Friction = 0.0085 }),
        ["the load has room to the border"] = One(inside: 5.2e-3, height: 8e-3),
        ["the other body has room to the floor"] = One(height: 3.55e-3),
        ["enough weight stays on the floor"] = One(height: 8e-3, load: 0.43),
        ["arms that add energy"] = One(height: 8e-3, growth: 2.3),
        ["a wide machine with arms that add much energy"] = One(inside: 0.1, height: 0.1, growth: 3),
        ["legs with a small play"] = One(height: 8e-3) with { Play = (1.4e-3, 0.05e-3) },
        ["another object is far"] = One(distance: 24e-3),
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
        ["a start that slides away"] = (One(0.291), Verdict.Depends, StandCase.NearSlip),
        ["a floor that gives each push back"] = (Base with { Bounce = 1 }, Verdict.Depends, StandCase.NearSlip),
        ["arms that add too much energy"] = (One(height: 8e-3, growth: 2.45), Verdict.Depends, StandCase.NearBorder),
        ["arms that add more energy than the calculation counts"] = (One(inside: 0.1, height: 0.1, growth: 20), Verdict.Depends, StandCase.NearBorder),
        ["a play that turns the machine"] = (One(height: 8e-3) with { Play = (8.6e-3, 0) }, Verdict.Depends, StandCase.NearBorder),
        ["a play that moves the machine"] = (One(height: 8e-3) with { Play = (0, 0.3e-3) }, Verdict.Depends, StandCase.NearBorder),
        ["the machine can slide to another object"] = (One(distance: 23e-3), Verdict.Depends, StandCase.NearFloor),
        ["a published friction that is too near"] = (One(0.251) with { Friction = new(0.3, null, 0.4, ValueState.Published) }, Verdict.Depends, StandCase.NearSlip),
        ["a friction from a sheet that is too near"] = (One(0.251) with { Friction = new(0.3, null, 0.4, ValueState.Sheet) }, Verdict.Depends, StandCase.NearSlip),
        ["less than ten errors of room"] = (One(0.2, changes: default(StandNumbers) with { Friction = 0.0101 }), Verdict.Depends, StandCase.NearSlip),
        ["two times the change of a range is too much"] = (Ends(0.05, 0.21), Verdict.Depends, StandCase.NearSlip),
        ["the changes of two ranges add up"] = (Base with { Runs = [First, .. Ends(0.1, 0.16).Runs.Skip(1), .. Ends(0.1, 0.16).Runs.Skip(1)] }, Verdict.Depends, StandCase.NearSlip),
        ["the load is near the border"] = (One(inside: 5.1e-3, height: 8e-3), Verdict.Depends, StandCase.NearBorder),
        ["the error of the load is too large"] = (One(inside: 5.3e-3, height: 8e-3, changes: default(StandNumbers) with { Inside = 0.02e-3 }), Verdict.Depends, StandCase.NearBorder),
        ["the load is on the border"] = (One(inside: 0), Verdict.Depends, StandCase.NearBorder),
        ["the other body can touch the floor"] = (One(height: 3.45e-3), Verdict.Depends, StandCase.NearFloor),
        ["the weight leans to the border"] = (One(1.4) with { Friction = new(1.5, null, 1.5, Known) }, Verdict.Depends, StandCase.NearBorder),
        ["the machine becomes high"] = (One(size: 160e-3), Verdict.Depends, StandCase.NearBorder),
        ["arms that go down take the weight from the floor"] = (One(height: 8e-3, load: 0.41), Verdict.Depends, StandCase.NearBorder),
        ["no weight on the floor"] = (One(load: 0), Verdict.Depends, StandCase.NearBorder),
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
