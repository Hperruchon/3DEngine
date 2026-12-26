using Design.Contracts;
using Design.Core.Analysis;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0605 item 2 (row S3.5, TASK-1631; docs/design/sheets/pieces-reliees.md, section 6): the plan of a calculation of motion, with the key of its result.
//
// The key holds each member of MachineReading: a value that the calculation reads and the key does not have gives an old "good" for a changed machine. It leaves out only the name
// of the motion, the text that says where a mass comes from, and the numbers of a shape, because the key of the geometry names them.
// An identifier is in the key: the lines of the answer name the bodies, the joints and the motors.
internal static class MotionInputs
{
    // Method is the number of the method of the calculation: another number makes each kept result out of date.
    public static CalculationPlan Plan(string query, int method, MachineReading reading, Func<Machine, CalculationProgress, CancellationToken, CalculationAnswer> work)
        => new(Of(query, method, reading), $"motion-{reading.Motion.Id:N}", (progress, ct) => work(reading.Machine(ct), progress, ct)) { NotSavedCode = DiagnosticCodes.MotionResultNotSaved };

    public static CalculationInputs Of(string query, int method, MachineReading reading)
    {
        var key = new CalculationInputs(query, method);
        var motion = reading.Motion;
        Add(motion.Id);
        key.Add(motion.Orders);
        List(motion.HeldBodyIds, Add);
        key.Add(motion.WeightX);
        key.Add(motion.WeightY);
        key.Add(motion.WeightZ);
        key.Add(motion.AcceptedDelay);
        key.Add(motion.AllowedGap);
        Text(motion.AllowedTurn);

        List(reading.Held, Add);
        List(reading.Bodies, body =>
        {
            Add(body.Id);
            Flag(body.HasFault);
            Flag(body.Moves);
            Maybe(body.Mass, Mass);
            Maybe(body.Air, air =>
            {
                key.Add(air!.Surface);
                List(air.Corners, Vector);
            });
        });
        List(reading.Joints, joint =>
        {
            Maybe(joint.JointId, id => Add(id!.Value));
            key.Add(joint.Link.Id);
            key.Add(joint.Link.Kind.ToString());
            key.Add(joint.Link.Parent);
            key.Add(joint.Link.Child);
            Frame(joint.Link.InParent);
            Frame(joint.Link.InChild);
            key.Add(joint.Now);
            Stop(joint.Low);
            Stop(joint.High);
        });
        Vector(reading.Gravity);
        List(reading.Motors, motor =>
        {
            Add(motor.Id);
            key.Add(motor.Joint);
            Flag(motor.Reverse);
            Flag(motor.IsStepper);
            List(motor.Points, point =>
            {
                key.Add(point.Volts);
                Range(point.StallTorque);
                Range(point.StallAmps);
                Range(point.FreeSpeed);
                Range(point.FreeAmps);
                Range(point.RatedTorque);
                Range(point.RotorInertia);
                Range(point.GearRatio);
                Range(point.HoldFriction);
                Range(point.SlideFriction);
                Maybe(point.Curve, curve => List(curve!.Points, at =>
                {
                    key.Add(at.Speed);
                    key.Add(at.Effort);
                }));
                List([.. point.Limits.OrderBy(limit => limit.Key, StringComparer.Ordinal)], limit =>
                {
                    key.Add(limit.Key);
                    Range(limit.Value);
                });
            });
        });
        List(reading.Springs, spring =>
        {
            Add(spring.Id);
            key.Add(spring.Joint);
            key.Add(spring.FreePlace);
            Range(spring.Stiffness);
            Range(spring.Damping);
            Range(spring.Largest);
        });
        List(reading.Transmissions, item =>
        {
            Add(item.Id);
            key.Add(item.Driver);
            key.Add(item.Driven);
            key.Add(item.Ratio);
            Range(item.Forward);
            Range(item.Back);
            Range(item.Play);
        });
        // ADR-0810 item 6 (row S7.5, TASK-1632): the floor, and the friction of each body on it.
        Maybe(reading.Floor, floor =>
        {
            foreach (var number in new[] { floor!.Height, floor.NormalX, floor.NormalY, floor.NormalZ })
                key.Add(number);
            key.Add(floor.Surface);
        });
        List(reading.Contacts, contact =>
        {
            Add(contact.BodyId);
            Maybe(contact.Shape, shape =>
            {
                Add(shape!.BodyId);
                key.Add(shape.Kind);
                Maybe(shape.Centre, centre => Vector(new(centre!.X, centre.Y, centre.Z)));
                Maybe(shape.Axis, axis => Vector(new(axis!.X, axis.Y, axis.Z)));
                key.Add(shape.Radius);
                key.Add(shape.Width);
                Text(shape.Surface);
                Maybe(shape.Geometry, id => Add(id!.Value));
            });
            Flag(contact.ShapeIsCurrent);
            Text(contact.Surface);
            Text(contact.Pair);
            Range(contact.Start);
            Range(contact.Slide);
            Range(contact.Bounce);
        });
        List(reading.Findings, finding =>
        {
            key.Add(finding.Kind);
            key.Add(finding.Best.ToString());
            List(finding.Ids, Add);
            List(finding.Reasons, key.Add);
        });
        // A motion that waits for no sensor keeps the key that it had before ADR-0855, so a result that a project holds stays the result.
        if (reading.Sensors.Count > 0)
        {
            List(reading.Sensors, sensor =>
            {
                Add(sensor.Id);
                Flag(sensor.IsConnected);
                Maybe(sensor.Joint, joint => Add(joint!.Value));
                Stop(sensor.From);
                Stop(sensor.To);
                Flag(sensor.WatchesBody);
                Maybe(sensor.Touches, touches => key.Add(touches));
                Maybe(sensor.Leaves, leaves => Stop(leaves!.Value));
            });
        }
        return key;

        void Add(Guid id) => key.Add(id.ToString("N"));

        void Flag(bool value) => key.Add(value ? "yes" : "no");

        void Text(string? value) => Maybe(value, text => key.Add(text!));

        // A value that is there has a mark before it, so an absent value is not the one after it.
        void Maybe<T>(T value, Action<T> add)
        {
            Flag(value is not null);
            if (value is not null)
                add(value);
        }

        void List<T>(IReadOnlyList<T> items, Action<T> add)
        {
            key.Add(items.Count);
            foreach (var item in items)
                add(item);
        }

        // Low and High are infinite with no stop.
        void Stop(double place) => key.Add(double.IsInfinity(place) ? null : place);

        void Range(LowHigh? range) => Maybe(range, known =>
        {
            key.Add(known!.Low);
            key.Add(known.Value);
            key.Add(known.High);
            key.Add(known.State.ToString());
        });

        void Vector(Vector3D vector)
        {
            key.Add(vector.X);
            key.Add(vector.Y);
            key.Add(vector.Z);
        }

        void Frame(JointFrame frame)
        {
            Vector(frame.Position);
            key.Add(frame.Turn.W);
            key.Add(frame.Turn.X);
            key.Add(frame.Turn.Y);
            key.Add(frame.Turn.Z);
        }

        void Mass(GetInertiaQueryHandler.Inputs? mass)
        {
            Add(mass!.GeometryKey);
            Flag(mass.Part is not null);
            Known(mass.Matter.Typed);
            Flag(mass.Matter.HasChanged);
            Flag(mass.Matter.HasMaterial);
            Known(mass.Matter.Density);
            Text(mass.Matter.Filling);
            key.Add(mass.Matter.Volume);
            foreach (var number in new[] { mass.Placement.Qw, mass.Placement.Qx, mass.Placement.Qy, mass.Placement.Qz, mass.Placement.Dx, mass.Placement.Dy, mass.Placement.Dz })
                key.Add(number);
        }

        void Known(GetInertiaQueryHandler.Known? value) => Maybe(value, known =>
        {
            Range(known!.Range);
            Flag(known.HasLow);
            key.Add(known.State);
        });
    }
}
