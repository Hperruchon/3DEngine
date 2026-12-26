using Design.Mechanics;
using Design.Mechanics.Ground;

namespace Design.Core.Mechanics;

// Row S7.15 (TASK-0834; docs/design/sheets/sol-chocs-marche.md, sections 4 and 5): the motion of a machine on its floor as the calculation found it, for the window only. ResultText does not
// write it, so a kept answer has no motion. It is one run, with the middle of each value, and it gives no word.
public sealed record FloorMotion(Vector3D Normal, IReadOnlyList<Guid> Bodies, IReadOnlyList<FloorInstant> Instants)
{
    public double End => Instants[^1].Time;
}

// Places has one place for each body. Feet has the bodies that touched the floor before this time or at this time. The time is in s.
public sealed record FloorInstant(double Time, IReadOnlyList<BodyPlace> Places, IReadOnlyList<FloorFoot> Feet);

// A point of the body at its place in the project goes to Turn * point + Shift. In mm.
public readonly record struct BodyPlace(UnitQuaternion Turn, Vector3D Shift);

// Body   its place in the list of the bodies.
// At     the middle of its contact, on the floor, in mm. For a foot in the air: the place on the floor below its last contact.
// Slip   the length of its way along the floor since it came down, in mm. Slide is the same way from its start to its end.
public readonly record struct FloorFoot(int Body, Vector3D At, bool Touches, double Slip, Vector3D Slide);

// It sees each piece of each run. The motion and the numbers are those of the last run.
// centres  the mass centre of each body at the place of the project, in m.
// motors   for each motor, its place in the efforts of a state and its largest effort.
internal sealed class FloorLog(Vector3D point, Vector3D normal, IReadOnlyList<Vector3D> centres, double end, IReadOnlyList<(int Effort, double Largest)> motors)
{
    private const double Pause = 0.01;
    private const int MostInstants = 10_000;

    // A foot that was in the air for this time, in s, starts a new step. A shorter one is a contact that opens and closes again.
    private const double Lifted = 0.01;

    // The numbers of the last two runs agree to this, in m and as a part of the motor. If not, nobody reads them.
    private const double SameSlip = 1e-3;
    private const double SamePart = 0.05;

    private readonly double pause = Math.Max(Pause, end / MostInstants);
    private readonly Foot?[] feet = new Foot?[centres.Count];
    private readonly double[] parts = new double[motors.Count];
    private List<FloorInstant> instants = [];
    private double longest;
    private (double Longest, double[] Parts)? before;

    private sealed class Foot
    {
        public Vector3D Own { get; set; }
        public Vector3D Slide { get; set; }
        public double Slip { get; set; }
        public double Last { get; set; }
        public bool Touches { get; set; }
    }

    // In m. Null: the last two runs do not agree.
    public double? LongestStep => before is { } last && Math.Abs(last.Longest - longest) <= SameSlip ? Math.Max(last.Longest, longest) : null;

    public double? PartOf(int motor) => before is { } last && Math.Abs(last.Parts[motor] - parts[motor]) <= SamePart ? Math.Max(last.Parts[motor], parts[motor]) : null;

    public FloorMotion? Motion(IReadOnlyList<Guid> bodies) => instants.Count > 1 ? new(normal, bodies, instants) : null;

    // slips  how fast each body slides on the floor in this piece, in m/s. closed: the places where a body touches the floor.
    public void Read(GroundPiece piece, bool isNew, BodyMotion[] from, BodyMotion[] to, IReadOnlyList<(int Body, Vector3D Place)> closed, IReadOnlyList<double> slips)
    {
        var (start, now) = (piece.Start.Time, piece.End.Time);
        if (isNew)
        {
            before = instants.Count > 0 ? (longest, [.. parts]) : null;
            (instants, longest) = ([], 0);
            Array.Clear(feet);
            Array.Clear(parts);
        }

        for (var body = 0; body < feet.Length; body++)
        {
            var places = closed.Where(contact => contact.Body == body).Select(contact => contact.Place).ToList();
            if (places.Count == 0)
            {
                if (feet[body] is { } up)
                    up.Touches = false;
                continue;
            }

            var foot = feet[body] ??= new();
            if (!foot.Touches && now - foot.Last >= Lifted)
                (foot.Slip, foot.Slide) = (0, default);
            var at = places.Aggregate((one, two) => one + two) * (1.0 / places.Count);
            var speed = to[body].Velocity + to[body].TurnRate.Cross(at - to[body].Position);
            foot.Slip += slips[body] * (now - start);
            foot.Slide += (speed - normal * speed.Dot(normal)) * (now - start);
            (foot.Own, foot.Last, foot.Touches) = (to[body].Turn.Inverse() * (at - to[body].Position), now, true);
            longest = Math.Max(longest, foot.Slip);
        }

        for (var motor = 0; motor < motors.Count; motor++)
            parts[motor] = Math.Max(parts[motor], Math.Abs(piece.End.Efforts[motors[motor].Effort]) / motors[motor].Largest);

        if (instants.Count == 0)
            instants.Add(At(start, from));
        if (now >= instants.Count * pause - 1e-9 || now >= end - 1e-9 && now > instants[^1].Time)
            instants.Add(At(now, to));
    }

    private FloorInstant At(double time, BodyMotion[] places) => new(time,
        [.. places.Select((place, body) => new BodyPlace(place.Turn, (place.Position - place.Turn * centres[body]) * 1000))],
        [.. feet.Index().Where(foot => foot.Item is not null).Select(foot => new FloorFoot(foot.Index, OnFloor(places[foot.Index].Position + places[foot.Index].Turn * foot.Item!.Own) * 1000,
            foot.Item.Touches, foot.Item.Slip * 1000, foot.Item.Slide * 1000))]);

    private Vector3D OnFloor(Vector3D place) => place - normal * normal.Dot(place - point);
}
