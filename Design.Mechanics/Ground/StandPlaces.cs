using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Ground;

// One solid of the machine at its place over the floor. Friction, MostFriction and Status are as in StandPoint. A place of the shape is at Turn * place + Position, in m.
public sealed record StandSolid(SolidShape Shape, int Part, string Name, UnitQuaternion Turn, Vector3D Position, double Friction, double? MostFriction, ValueState Status);

// From the real shapes of a machine to the places where it stands, and what a small change of its slope does (ADR-0818, row S7.12). The floor is flat, and the machine
// is rigid. The places that touch are the feet. The places just above the floor must stay above it.
public sealed class StandPlaces
{
    // The same distance as MachineStand: a foot touches up to here, in m.
    public const double Touch = 1e-5;

    // The smallest margin that MachineStand can call good, in m. It gives the largest turn of a machine that rocks on the errors of its feet.
    private const double SmallestMargin = 1e-5;

    private readonly Vector3D up;
    private readonly List<(Vector3D Place, double Gap)> all = [];
    private readonly List<Vector3D> spots = [];

    // The outside of the places that touch, counterclockwise from above. Along has the length 1.
    private readonly List<(Vector3D From, Vector3D Along)> sides = [];

    // The round faces that touch: a ball has no axis.
    private readonly List<(Vector3D Centre, Vector3D? Axis)> rounds = [];
    private readonly List<(Vector3D From, Vector3D To)> edges = [];

    // others  places of parts that must not touch: the shape is not known, or a ball or a wheel touches in its place. They are over the floor, and the machine can rock onto them.
    public StandPlaces(IReadOnlyList<StandSolid> solids, IReadOnlyList<Vector3D> others, GroundPlane floor)
    {
        up = floor.Normal;
        double GapOf(Vector3D place) => up.Dot(place - floor.Point);
        all.AddRange(others.Select(place => (place, GapOf(place))));

        BodyMotion[][] still = [[.. Enumerable.Repeat(new BodyMotion(default, new(1, 0, 0, 0), default, default), solids.Select(solid => solid.Part + 1).DefaultIfEmpty(0).Max())]];
        var found = new List<(int Solid, GroundPoint Point, double Gap)>();
        for (var i = 0; i < solids.Count; i++)
        {
            var solid = solids[i];
            Vector3D At(Vector3D place) => solid.Turn * place + solid.Position;
            GroundPoint Point(string name, Vector3D centre, double radius, Vector3D? axis) => new(name, new(0, solid.Part), centre, radius, floor, solid.Friction, solid.Status, axis);

            Vector3D[] corners = [.. solid.Shape.Corners.Select(At)];
            for (var corner = 0; corner < corners.Length; corner++)
                if (!solid.Shape.OnCurve[corner])
                    found.Add((i, Point($"{solid.Name} corner {corner}", corners[corner], 0, null), GapOf(corners[corner])));
            foreach (var round in solid.Shape.Rounds)
            {
                var axis = round.Axis is { } own ? (solid.Turn * own).Unit() : (Vector3D?)null;
                var point = Point($"{solid.Name} {round.Name}", At(round.Centre), round.Radius, axis);
                var shapes = new GroundShapes([point]);
                found.Add((i, point, shapes.At(0, GroundShapes.Lowest, 0, still).Gap));
                all.AddRange(axis is null ? [(point.Centre - up * round.Radius, GapOf(point.Centre) - round.Radius)]
                    : Enumerable.Range(0, GroundShapes.SpotCount).Select(spot => shapes.At(0, spot, 0, still)).Select(at => (at.Place, at.Gap)));
            }

            // A drawing with small turns can stand on one of its flat faces, and the real round part does not.
            if (solid.Shape.AsksRound && solid.Shape.Edges.Any(edge => edge.LooksRound && Math.Max(GapOf(corners[edge.From]), GapOf(corners[edge.To])) <= 10 * Touch))
                LooksRound ??= i;
        }
        all.AddRange(found.Where(one => one.Point.Radius == 0).Select(one => (one.Point.Centre, one.Gap)));
        if (solids.Count > 0)
            found.AddRange(others.Select(place => (0, new GroundPoint("a place over the floor", new(0, solids[0].Part), place, 0, floor, solids[0].Friction, solids[0].Status), GapOf(place))));
        Lowest = all.Select(one => one.Gap).Concat(found.Select(one => one.Gap)).DefaultIfEmpty(double.PositiveInfinity).Min();

        var feet = found.Where(one => one.Gap <= Touch).ToList();
        if (feet.Count == 0)
            return;
        var reach = all.Max(one => (one.Place - feet[0].Point.Centre).Length());
        var near = 20 * Touch + 2 * feet.Max(one => Math.Abs(one.Gap)) * (1 + reach / SmallestMargin);

        // A place inside of the other places of its solid carries what they can carry together, so the outside of each solid is enough.
        var x = GroundShapes.Side(up);
        var y = up.Cross(x);
        (double X, double Y) Flat(Vector3D place) => ((place - floor.Point).Dot(x), (place - floor.Point).Dot(y));
        List<(int Solid, GroundPoint Point, double Gap)> kept = [.. feet.Where(one => one.Point.Radius > 0)];
        foreach (var solid in feet.Where(one => one.Point.Radius == 0).GroupBy(one => one.Solid).Select(group => group.ToList()))
            kept.AddRange(LoadDivision.Hull([.. solid.Select(one => Flat(one.Point.Centre))]).Select(at => solid[at]));
        Points = [.. kept.OrderBy(one => one.Solid).Select(one => new StandPoint(one.Point, solids[one.Solid].MostFriction, true)),
            .. found.Where(one => one.Gap > Touch && one.Gap <= near).Select(one => new StandPoint(one.Point, solids[one.Solid].MostFriction, false))];

        foreach (var (_, point, _) in kept)
        {
            var shapes = new GroundShapes([point]);
            if (point.Radius > 0)
                rounds.Add((point.Centre, point.Axis));
            if (point.Axis is not null && shapes.Spread(0, 0, still) <= Touch)
                spots.AddRange(Enumerable.Range(0, GroundShapes.SpotCount).Select(spot => shapes.At(0, spot, 0, still).Place));
            else
                spots.Add(shapes.At(0, GroundShapes.Lowest, 0, still).Place);
        }
        var around = LoadDivision.Hull([.. spots.Select(Flat)]);
        for (var i = 0; i < around.Length; i++)
        {
            var (from, to) = (spots[around[i]], spots[around[(i + 1) % around.Length]]);
            var along = to - from - up * up.Dot(to - from);
            if (along.Length() > PlaceError)
            {
                sides.Add((from, along.Unit()));
                edges.Add((from, from + along));
            }
        }
    }

    private const double PlaceError = 1e-9;

    public IReadOnlyList<StandPoint> Points { get; } = [];

    // The lowest gap of all the places, in m.
    public double Lowest { get; }

    // The solid whose flat faces on the floor can be the drawing of a round face, or null.
    public int? LooksRound { get; }

    // False: the places that touch are on one line or at one point.
    public bool HasArea => sides.Count > 2;

    public int SideCount => sides.Count;

    // How far a place is inside of one side, seen along the weight, times the height. It is linear in the place, so the value for a mass centre is the mean of the
    // values of its parts.
    public double Inside(int side, Vector3D place, Vector3D weight) => weight.Dot(sides[side].Along.Cross(sides[side].From - place));

    // From the place of the load to the nearest side, in m, for a load inside of the sides. Below 0: outside.
    public double Margin(Vector3D centre, Vector3D weight) => HasArea ? Enumerable.Range(0, sides.Count).Min(side => Inside(side, centre, weight)) / -weight.Dot(up) : double.NegativeInfinity;

    // From a place to the line of one side, in m. Inside / Arm is the sine of the turn of the weight that makes the machine tip over this side.
    public double Arm(int side, Vector3D centre) => sides[side].Along.Cross(sides[side].From - centre).Length();

    // The tangent of the slope at which the machine tips when the floor turns more in the direction of its present slope. Null: the floor is level.
    public double? TipsAt(Vector3D centre, Vector3D weight)
    {
        var across = weight - up * up.Dot(weight);
        if (!HasArea || !(across.Length() > 1e-9))
            return null;
        var down = across.Unit();
        return Enumerable.Range(0, sides.Count).Select(side => sides[side].Along.Cross(sides[side].From - centre)).Where(normal => down.Dot(normal) < 0)
            .Min(normal => up.Dot(normal) / down.Dot(normal));
    }

    // The cosine of the angle to the axis of a wheel, nearer than which the machine falls to the side of the wheel and does not roll (about 25 degrees).
    private const double ToTheSide = 0.9;

    // True: the machine can roll on a round face until its mass centre is over the place that touches, because the mass centre is lower than the centre of this face.
    // height  the lowest height of the mass centre along the normal of the floor. A wheel rolls only across its axis.
    public bool CanRollBack(double height, Vector3D centre, Vector3D weight)
    {
        if (spots.Count == 0)
            return false;
        var middle = centre + weight * (up.Dot(spots[0] - centre) / up.Dot(weight));
        var nearest = edges.Select(edge => SolidShape.Nearest(edge.From, edge.To, middle)).Append(spots[0]).MinBy(place => (middle - place).Length());
        var away = middle - nearest;
        away -= up * up.Dot(away);
        return rounds.Any(round => height < up.Dot(round.Centre) - Touch
            && (round.Axis is not { } axis || !(away.Length() > PlaceError) || Math.Abs(axis.Dot(away.Unit())) < ToTheSide));
    }

    // The tangent of the angle by which a machine that tips turns, until another place touches the floor. Null: no other place stops it.
    public double? RocksBy(Vector3D centre, Vector3D weight)
    {
        if (spots.Count == 0)
            return null;
        var middle = centre + weight * (up.Dot(spots[0] - centre) / up.Dot(weight));
        var (from, away) = sides.Count == 0 ? (spots[0], middle - spots[0])
            : sides.Select(side => (side.From, Out: side.Along.Cross(up))).MaxBy(side => side.Out.Dot(middle - side.From));
        away -= up * up.Dot(away);
        if (!(away.Length() > 0))
            return null;
        away = away.Unit();
        return all.Where(one => one.Gap > Touch && away.Dot(one.Place - from) > Touch).Select(one => (double?)(one.Gap / away.Dot(one.Place - from))).Min();
    }
}
