using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0828 item 6 (row S5.12, TASK-1661): the air in a closed box of PLA. BodyIds is a list of ids with commas: each body that makes the box. Watts is the heat of all that is in it.
public sealed record CheckBoxHeatQuery : Query
{
    public override string Name => "CheckBoxHeat";
    public override int SchemaVersion => 1;

    public required string BodyIds { get; init; }

    public double? Watts { get; init; }
}

// Reason is "calculated", "no-watts", "not-closed" (an outside side has an opening, a round edge or no wall, so the box can be open and colder), "walls-unknown", "bodies-apart" or "too-much-work". Temperatures in °C,
// walls in mm, areas in m2. GoodWatts is the largest heat that is good, and RefusedWatts is the heat above which the box bends.
public sealed record BoxHeatInfo(string Verdict, string Reason, double RoomCelsius, bool RoomIsDefault)
{
    public double? AirLow { get; init; }

    public double? AirHigh { get; init; }

    public double? GoodWatts { get; init; }

    public double? RefusedWatts { get; init; }

    public double? ThinnestWall { get; init; }

    public double? ThickestWall { get; init; }

    public BoxHeatAreas? Areas { get; init; }
}

// The areas that give the heat away: Small without the side on the table, and Large with it.
public sealed record BoxHeatAreas(double Small, double Large);
