// The conditions of the motions, applied to the reading of a machine (ADR-0854 item 1, S6.1, TASK-1700).
// - The gravity replaces 9.81 m/s2. The motion keeps its direction.
// - The two factors make the ranges of the friction wider: on the floor and in the motors.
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
        // Two factors of 1 change nothing, and the state of the values also stays.
        if (conditions is { FrictionLow: 1, FrictionHigh: 1 })
            return reading;
        var factor = new LowHigh(conditions.FrictionLow, 1, conditions.FrictionHigh, ValueState.Standard);
        return reading with
        {
            Contacts = [.. reading.Contacts.Select(contact => contact with { Start = contact.Start.Times(factor), Slide = contact.Slide.Times(factor) })],
            Motors = [.. reading.Motors.Select(motor => motor with
            {
                Points = [.. motor.Points.Select(point => point with { HoldFriction = point.HoldFriction?.Times(factor), SlideFriction = point.SlideFriction?.Times(factor) })],
            })],
        };
    }
}
