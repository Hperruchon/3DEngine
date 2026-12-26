using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Mechanics.Ground;

// A place of a machine that can touch the floor. All of them are on one flat floor of the world.
//
// Point         its Friction is what the friction surely reaches. Its Status is the state of this friction.
// MostFriction  what the friction surely does not go over. Null: nobody knows. It is then null after the tap "My floor grips enough" too.
// IsFoot        the machine stands on it. Another place, as the belly, must stay over the floor.
public sealed record StandPoint(GroundPoint Point, double? MostFriction, bool IsFoot);

// The motor that holds a joint, and the effort that it can give all the time, in N.m or in N.
public readonly record struct StandMotor(int Joint, LowHigh Rated);

// What decides the word. Place is the number of a point for Unknown, Touches, Lifted and Slips, and the number of a joint for Unknown joints and for Motor.
public enum StandLimit { None, UnknownPoint, UnknownJoint, UnknownMass, Touches, Tips, Lifted, Slips, Motor }

// The answer. A number is null when the machine has no such number: it does not stand on this floor.
//
// Margin    from the middle of the load to the nearest side of the feet, in m. Below 0: it tips.
// Friction  what the machine needs so that it does not slip. Null: no number holds each division. FrictionToType is the number for the card: with the error of
//           the places, rounded up to 0.01.
// Tilt      the sine of the angle that the machine tilts by, until the lifted foot touches. Null: no such place was found.
// Feet      what each point can carry, in N, from the best to the worst division of the load. Efforts: what each joint can have to hold.
public sealed record StandAnswer(Verdict Word, StandLimit Limit, int? Place, double? Margin, double? Friction, double? FrictionToType, double? Tilt,
    IReadOnlyList<LowHigh> Feet, IReadOnlyList<LowHigh> Efforts)
{
    // The word of each thing that was looked at, also of the good ones.
    public IReadOnlyList<(Verdict Word, StandLimit Limit, int? Place)> Items { get; init; } = [];
}

// Does one free machine stand, with its joints held by motors (docs/design/sheets/sol-chocs-marche.md, sections 6.7 and 6.9)? It stands only when each possible
// division of the load is at rest: nobody knows how four feet, or a round foot, share it. The floor is one plane, and the parts are rigid.
public static class MachineStand
{
    // A foot touches the floor up to this distance, in m. A part that is not a foot needs ten times as much.
    private const double Touch = 1e-5;

    // The smallest error of a place, in m, and of a friction.
    private const double PlaceError = 1e-7;
    private const double SmallestFriction = 1e-9;

    // A margin is more than this number of errors (section 6.9). A friction that nobody typed or measured for this floor is this much larger than the need.
    private const double Safety = 10;
    private const double PublishedFriction = 1.2;

    // The highest friction of an unknown floor (section 6.7). The legs can push against each other with it, or with more: it gives a number, and not a "good" word.
    private const double UnknownFriction = 1.0;

    // A circle has 64 spots. This part of its radius is between two spots and outside of the line through them.
    private const double BetweenSpots = 0.0013;

    // Values has one number for each joint. A push acts all the time and does not change.
    public static StandAnswer Of(LinkedParts machine, IReadOnlyList<double> values, IReadOnlyList<StandPoint> points, IReadOnlyList<StandMotor> motors,
        IReadOnlyList<ForceRecord> pushes)
    {
        if (!points.All(one => one.Point.Of.Group == 0 && one.Point.Of.Part >= 0 && one.Point.Of.Part < machine.PartCount && one.Point.Radius >= 0
            && Math.Abs(one.Point.Plane.Normal.Length() - 1) < 1e-9 && (one.Point.Axis is not { } axis || one.Point.Radius > Touch && Math.Abs(axis.Length() - 1) < 1e-9)))
            throw new ArgumentException("A point names a part that is not in the list, or its shape is not possible.", nameof(points));
        if (!points.All(one => one.Point.Friction >= 0 && double.IsFinite(one.Point.Friction) && (one.MostFriction is not { } most || most >= one.Point.Friction && double.IsFinite(most))))
            throw new ArgumentException("A friction is a number from 0, and its highest value is not below its lowest one.", nameof(points));
        if (!motors.All(motor => motor.Joint >= 0 && motor.Joint < machine.Moves.Count && machine.Moves[motor.Joint])
            || motors.DistinctBy(motor => motor.Joint).Count() != motors.Count)
            throw new ArgumentException("A joint is not in the list, is fixed or has two motors.", nameof(motors));
        if (pushes.Any(push => push.Stiffness is not null || push.Damping is not null || push.TurnDamping is not null))
            throw new ArgumentException("A push does not change when the machine moves.", nameof(pushes));

        return new Pose(machine, values, points, motors, pushes).Answer();
    }

    private readonly record struct Spot(int Point, Vector3D Place, double Gap);

    private sealed class Pose
    {
        private readonly LinkedParts machine;
        private readonly IReadOnlyList<StandPoint> points;
        private readonly IReadOnlyList<StandMotor> motors;
        private readonly List<(Verdict Word, StandLimit Limit, int? Place)> items = [];

        private readonly BodyMotion[] bodies;
        private readonly double[] efforts;
        private readonly Vector3D force, moment, centre;
        private readonly double scale, reach;
        private readonly ValueState state;

        private double? margin, friction, card, tilt;
        private LowHigh[] feet = [], held = [];
        private readonly Spot[] belly;

        public Pose(LinkedParts machine, IReadOnlyList<double> values, IReadOnlyList<StandPoint> points, IReadOnlyList<StandMotor> motors, IReadOnlyList<ForceRecord> pushes)
        {
            (this.machine, this.points, this.motors, belly) = (machine, points, motors, new Spot[points.Count]);
            var root = new BodyMotion(machine.Place.Position, machine.Place.Turn, default, default);
            JointMotion[] still = [.. values.Select(value => new JointMotion(value, 0, 0))];
            bodies = machine.Bodies(still, root);
            (var joints, force, moment) = machine.Forces(still, root, pushes);
            efforts = [.. joints.Select(joint => joint.Effort)];
            Vector3D[] centres = [.. Enumerable.Range(0, machine.PartCount).Select(part => bodies[part].Position + bodies[part].Turn * machine.MassOf(part).Centre)];
            var mass = Enumerable.Range(0, machine.PartCount).Sum(part => machine.MassOf(part).Mass);
            for (var part = 0; part < centres.Length; part++)
                centre += centres[part] * (mass > 0 ? machine.MassOf(part).Mass / mass : 0);
            scale = machine.WholeWeight.Length() + pushes.Sum(push => push.Force.Length());
            reach = centres.Concat(pushes.Select(push => bodies[push.Body].Position + bodies[push.Body].Turn * push.Point))
                .Concat(points.Select(one => bodies[one.Point.Of.Part].Position + bodies[one.Point.Of.Part].Turn * one.Point.Centre)).Max(place => (place - centre).Length());
            state = pushes.Select(push => push.Status).Append(machine.Status).Min();
        }

        // The worst item gives the word, and the first one of them is what the person reads.
        public StandAnswer Answer()
        {
            Look();
            var word = Verdict.Good;
            var (limit, place) = (StandLimit.None, default(int?));
            foreach (var item in items)
                if (Verdicts.Worst([word, item.Word]) != word)
                    (word, limit, place) = item;
            return new(word, limit, place, margin, friction, card, tilt, feet, held) { Items = items };
        }

        private void Add(Verdict word, StandLimit limit, int? place = null) => items.Add((word, limit, place));

        // A supposed number does not give "good", and it does not refuse. An unknown one gives nothing.
        private static Verdict Stated(Verdict word, ValueState state) =>
            state <= ValueState.Unconfirmed ? Verdict.NotVerified : state == ValueState.Supposed && word != Verdict.NotVerified ? Verdict.Depends : word;

        private void Look()
        {
            if (state <= ValueState.Unconfirmed || !double.IsFinite(force.Dot(force) + moment.Dot(moment)))
            {
                Add(Verdict.NotVerified, StandLimit.UnknownMass);
                return;
            }

            // A joint that nothing holds can fall, also when it needs no effort now.
            for (var joint = 0; joint < machine.Moves.Count; joint++)
                if (machine.Moves[joint] && !motors.Any(motor => motor.Joint == joint))
                    Add(Verdict.NotVerified, StandLimit.UnknownJoint, joint);

            // Two floors, or a floor that moves, divide the load in another way: the load on one of them changes with its friction.
            for (var i = 0; i < points.Count; i++)
                if (points[i].Point.Plane is var plane && points[0].Point.Plane is var first && (plane.On is not null || plane.Motion is not null
                    || !((plane.Normal - first.Normal).Length() < 1e-9) || !(Math.Abs(first.Normal.Dot(plane.Point - first.Point)) < 1e-9)))
                {
                    Add(Verdict.NotVerified, StandLimit.UnknownPoint, i);
                    return;
                }
            if (Touching() is { } spots)
                Stands(spots);
        }

        // The places where the feet touch the floor.
        private List<Spot>? Touching()
        {
            var shapes = new GroundShapes([.. points.Select(one => one.Point)]);
            var (spots, lowest) = (new List<Spot>(), new Spot[points.Count]);
            for (var i = 0; i < points.Count; i++)
            {
                var spread = shapes.IsRim(i) ? shapes.Spread(i, 0, [bodies]) : 0;
                var low = shapes.At(i, GroundShapes.Lowest, 0, [bodies]);
                lowest[i] = new(i, low.Place, low.Gap);
                if (!points[i].IsFoot)
                {
                    belly[i] = lowest[i];
                    if (!(low.Gap > Safety * Touch))
                        Add(low.Gap > Touch ? Verdict.Depends : Verdict.Refused, StandLimit.Touches, i);
                    continue;
                }

                // A foot in the floor is an error of the drawing. A round foot that is almost flat has no clear place for its load.
                if (!(low.Gap >= -Touch))
                    Add(Verdict.NotVerified, StandLimit.UnknownPoint, i);
                if (low.Gap > Touch)
                    continue;
                if (shapes.IsRim(i) && spread <= Touch)
                    spots.AddRange(Enumerable.Range(0, GroundShapes.SpotCount).Select(spot => shapes.At(i, spot, 0, [bodies])).Select(at => new Spot(i, at.Place, at.Gap)));
                else
                    spots.Add(lowest[i]);
                if (spread > Touch && spread < 100 * Touch)
                    Add(Verdict.Depends, StandLimit.Lifted, i);
            }
            if (spots.Count == 0)
            {
                Add(Verdict.NotVerified, StandLimit.UnknownPoint);
                return null;
            }

            Spot[] lifted = [.. lowest.Where(low => points[low.Point].IsFoot && low.Gap > Touch)];
            if (lifted.Length > 0)
            {
                Add(Verdict.Depends, StandLimit.Lifted, lifted.MaxBy(low => low.Gap).Point);
                Tilt(lowest);
            }
            return spots;
        }

        // The machine rests on three feet, and each other foot is over their plane. The feet are taken as their lowest places, so the tilt is a small angle.
        private void Tilt(Spot[] lowest)
        {
            var normal = points[0].Point.Plane.Normal;
            Vector3D[] at = [.. lowest.Where(low => points[low.Point].IsFoot).Select(low => low.Place)];
            var own = moment - (centre - bodies[machine.Held].Position).Cross(force);
            for (var i = 0; i < at.Length; i++)
                for (var j = i + 1; j < at.Length; j++)
                    for (var k = j + 1; k < at.Length; k++)
                    {
                        var across = (at[j] - at[i]).Cross(at[k] - at[i]);
                        if (!(across.Length() > 0))
                            continue;
                        var up = across.Unit() * (across.Dot(normal) < 0 ? -1 : 1);
                        if (!(up.Dot(normal) > 0.5) || at.Any(foot => up.Dot(foot - at[i]) < -PlaceError))
                            continue;

                        // For an eye on the machine, the floor turns to this plane, and the load turns with it.
                        var (whole, side) = (1 + up.Dot(normal), normal.Cross(up));
                        var length = Math.Sqrt(whole * whole + side.Dot(side));
                        var turned = new UnitQuaternion(whole / length, side.X / length, side.Y / length, side.Z / length);
                        var push = turned * force;
                        if (!(up.Dot(push) > 0))
                            continue;
                        var place = at[i] + up.Cross(turned * own + (centre - at[i]).Cross(push)) * (1 / up.Dot(push));
                        double Part(int from, int to) => (at[to] - at[from]).Cross(place - at[from]).Dot(across) / across.Dot(across);
                        if (Part(i, j) > -0.01 && Part(j, k) > -0.01 && Part(k, i) > -0.01 && !(side.Length() >= tilt))
                            tilt = side.Length();
                    }
        }

        private void Stands(List<Spot> spots)
        {
            var plane = points[0].Point.Plane;
            var x = GroundShapes.Side(plane.Normal);
            var y = plane.Normal.Cross(x);
            var root = bodies[machine.Held].Position;
            var height = plane.Normal.Dot(root - plane.Point);
            var origin = root - plane.Normal * height;
            var load = plane.Normal.Dot(force);
            if (!(load > SmallestFriction * scale))
            {
                Add(Stated(load < -SmallestFriction * scale ? Verdict.Refused : Verdict.Depends, state), StandLimit.Tips);
                return;
            }

            // The middle of the load: the point of the floor where the push of the floor has no moment along the floor.
            var turning = moment + (root - origin).Cross(force);
            var middle = (X: -turning.Dot(y) / load, Y: turning.Dot(x) / load);
            var along = (X: force.Dot(x), Y: force.Dot(y));
            var twist = Math.Abs(turning.Dot(plane.Normal) - middle.X * along.Y + middle.Y * along.X);
            var rounding = 1e-12 * scale * (reach + (root - centre).Length() + Math.Abs(height)) / load;

            (double X, double Y)[] places = [.. spots.Select(spot => ((spot.Place - origin).Dot(x), (spot.Place - origin).Dot(y)))];
            var division = new LoadDivision(places, middle);
            margin = division.Margin;
            var size = Math.Abs(division.Margin);
            var gap = spots.Max(spot => Math.Abs(spot.Gap));
            var round = spots.Where(spot => points[spot.Point].Point.Axis is not null).Select(spot => BetweenSpots * points[spot.Point].Point.Radius).DefaultIfEmpty(0).Max();
            var error = rounding + (PlaceError + gap) * (1 + reach / size);
            var inside = size > Safety * error;
            var isKnown = items.All(item => item.Limit != StandLimit.Lifted);
            Add(Stated(inside && division.Margin > 0 ? Verdict.Good
                : inside && size > round && division.Margin < 0 && (isKnown || tilt is null && points.All(one => one.Point.Axis is null)) ? Verdict.Refused : Verdict.Depends, state), StandLimit.Tips);

            // When the machine rocks on its feet, a place that is far from the middle of the load goes down more than a foot.
            var under = origin + x * middle.X + y * middle.Y;
            for (var i = 0; i < points.Count; i++)
                if (gap > 0 && !points[i].IsFoot && !(belly[i].Gap > Safety * Touch + 2 * gap * (1 + (belly[i].Place - under).Length() / size)))
                    Add(Verdict.Depends, StandLimit.Touches, i);

            var needs = Math.Sqrt(along.X * along.X + along.Y * along.Y) / load;

            // A flat face or an edge can also touch at its middle, where it has no arm and holds no twist. A twist that an error of a place gives is nothing for it.
            var isFace = spots.Any(spot => points[spot.Point].Point.Axis is not null)
                || spots.Where(spot => points[spot.Point].Point.Radius == 0).GroupBy(spot => points[spot.Point].Point.Of).Any(face => face.Count() > 1);
            var isTwisted = twist > Math.Max(rounding, isFace ? PlaceError : 0) * load;
            var ignored = !isTwisted && twist > rounding * load ? PlaceError : 0;
            (double X, double Y)[] away = [.. places.Select(place => (place.X - middle.X, place.Y - middle.Y))];
            double[] arms = [.. away.Select(one => Math.Sqrt(one.X * one.X + one.Y * one.Y))];
            if (isTwisted)
            {
                // One part of the friction is the same at each place, and the other part grows with the arm: this holds each division that has enough arm.
                var least = inside && division.Margin > 0 && !isFace ? -division.Largest([.. arms.Select(arm => -arm * arm)]) : 0;
                friction = least > 1e-9 * reach * reach ? needs + twist / load * arms.Max() / least : null;
            }
            else
                friction = needs;
            Slips(spots, needs, isTwisted ? twist / load / arms.Max() : 0, SmallestFriction + (rounding + gap + ignored) / size);
            if (inside && division.Margin > 0)
                Carry(spots, places, division, load, x, y, along, load * (round + error), load * (rounding / reach + gap / size));
        }

        // Friction holds each division up to `friction`. No division holds below `needs`, or with less than what the twist needs at its longest arm.
        private void Slips(List<Spot> spots, double needs, double twist, double error)
        {
            if (friction + error is { } sure && double.IsFinite(sure))
                card = Math.Ceiling(100 * sure) / 100 is var one && one < sure ? one + 0.01 : one;
            int[] touching = [.. spots.Select(spot => spot.Point).Distinct()];
            var most = touching.Max(i => points[i].MostFriction ?? double.PositiveInfinity);
            foreach (var i in touching.OrderBy(i => points[i].Point.Friction))
            {
                var (point, status) = (points[i].Point, points[i].Point.Status);
                var word = Math.Max(needs, twist) - error > most ? Verdict.Refused
                    : (friction + error) * (status is ValueState.Typed or ValueState.Measured ? 1 : PublishedFriction) <= point.Friction ? Verdict.Good : Verdict.Depends;
                Add(Stated(word, status < state ? status : state), StandLimit.Slips, i);
            }
        }

        // What each foot and each motor can get, for each division.
        private void Carry(List<Spot> spots, (double X, double Y)[] places, LoadDivision division, double load, Vector3D x, Vector3D y, (double X, double Y) along,
            double turnError, double pushError)
        {
            LowHigh Between(double low, double high) => new(Math.Min(low, high), null, Math.Max(low, high), state);
            feet = [.. points.Select((_, i) => i).Select(i => Between(
                Math.Max(0, -load * division.Largest([.. spots.Select(spot => spot.Point == i ? -1.0 : 0)])),
                Math.Max(0, load * division.Largest([.. spots.Select(spot => spot.Point == i ? 1.0 : 0)]))))];

            var normal = points[0].Point.Plane.Normal;
            var columns = spots.Select(spot => machine.Columns(bodies, points[spot.Point].Point.Of.Part, spot.Place)).ToArray();
            var pivots = machine.IsPivot.ToArray();
            held = [.. efforts.Select(_ => new LowHigh(0, null, 0, state))];
            foreach (var (joint, rated) in motors)
            {
                // Only their differences count, so the mean speed of the spots of each point is tried as the one same speed.
                (double X, double Y)[] sides = [.. columns.Select(column => (column[joint].Velocity.Dot(x), column[joint].Velocity.Dot(y)))];

                (double X, double Y)[] same = [(0, 0), .. sides.Select((side, i) => (side, spots[i].Point)).GroupBy(one => one.Point, one => one.side)
                    .Select(one => (one.Average(side => side.X), one.Average(side => side.Y))).Distinct()];
                var isFree = spots.Any(spot => points[spot.Point].MostFriction is null)
                    && sides.Any(side => Math.Abs(side.X - sides[0].X) + Math.Abs(side.Y - sides[0].Y) > 1e-12 * (1 + reach));

                // The effort is what the machine needs without the floor, less what the push of the floor gives. The parts of the push along the floor are not
                // known either: the feet can push against each other, up to the friction. Only their sum is known, so one same speed of the feet can be taken off.
                double Most(int sign)
                {
                    var least = double.PositiveInfinity;
                    foreach (var off in same)
                    {
                        var each = new double[spots.Count];
                        for (var i = 0; i < each.Length; i++)
                        {
                            var (moreX, moreY, one) = (sides[i].X - off.X, sides[i].Y - off.Y, points[spots[i].Point]);
                            each[i] = -sign * columns[i][joint].Velocity.Dot(normal)
                                + (one.MostFriction ?? Math.Max(UnknownFriction, one.Point.Friction)) * Math.Sqrt(moreX * moreX + moreY * moreY);
                        }
                        least = Math.Min(least, load * division.Largest(each) - sign * (off.X * along.X + off.Y * along.Y));
                    }
                    return least + sign * efforts[joint];
                }

                var (high, low) = (Most(1), -Most(-1));
                held[joint] = Between(low, high);
                var error = pivots[joint] ? turnError : pushError;
                var word = TimedLimit.WordOf(Math.Max(Math.Abs(low), Math.Abs(high)) + error, rated);
                if (word == Verdict.Refused && TimedLimit.WordOf(Math.Max(0, Math.Max(low, -high) - error), rated) != Verdict.Refused)
                    word = Verdict.Depends;
                if (word == Verdict.Good && isFree)
                    word = Verdict.Depends;
                Add(Stated(word, state < rated.State ? state : rated.State), StandLimit.Motor, joint);
            }
        }
    }
}
