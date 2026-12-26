// The conditions of the motions, applied to the reading of a machine (ADR-0854 item 1, S6.1, TASK-1700).
// - The gravity replaces 9.81 m/s2. The motion keeps its direction.
// - The two factors make the ranges of the friction wider: on the floor, in the motors and between two bodies (MotionGround asks for Widened).
// - The accepted delay is for a motion that has none.
// All of them are in the reading, so each of them is a part of the key of the result.

using Design.Contracts;
using Design.Contracts.Mechanics;
using Design.Mechanics;
using Design.Values;

namespace Design.Core.Mechanics;

internal static class MotionConditions
{
    public static MotionConditionsRecord? Of(IDocumentView document)
        => document.Records<MotionConditionsRecord>().SingleOrDefault();

    public static MachineReading On(MachineReading reading, MotionConditionsRecord? conditions)
    {
        if (conditions is null)
            return reading;
        reading = reading with
        {
            Motion = reading.Motion with { AcceptedDelay = reading.Motion.AcceptedDelay ?? conditions.AcceptedDelay },
            Gravity = reading.Gravity * (conditions.Gravity / FreeFall.Gravity),
        };
        return reading with
        {
            Contacts = [.. reading.Contacts.Select(contact => contact with { Start = Widened(contact.Start, conditions), Slide = Widened(contact.Slide, conditions) })],
            Motors = [.. reading.Motors.Select(motor => motor with
            {
                Points = [.. motor.Points.Select(point => point with { HoldFriction = Wider(point.HoldFriction), SlideFriction = Wider(point.SlideFriction) })],
            })],
        };

        LowHigh? Wider(LowHigh? friction) => friction is null ? null : Widened(friction, conditions);
    }

    // Two factors of 1 change nothing, and the state of the value also stays.
    public static LowHigh Widened(LowHigh friction, MotionConditionsRecord? conditions)
        => conditions is null or { FrictionLow: 1, FrictionHigh: 1 } ? friction
            : friction.Times(new LowHigh(conditions.FrictionLow, 1, conditions.FrictionHigh, ValueState.Standard));
}
