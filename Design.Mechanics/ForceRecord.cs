using Design.Values;

namespace Design.Mechanics;

// The one form of a force and of a turning effort (ADR-0801 items 3 to 5), in N, N.m and m. The weight, a spring, a motor, the ground and
// the air all use it.
//
// Body        the number of the body that receives the force.
// Against     the body that pushes. It receives the opposite force and the opposite moment, at the same place of the world. Null: the earth,
//             the floor or the air.
// Point       where the force acts, in the frame of Body.
// Force       in the world.
// Moment      a turning effort of its own, in the world. The effect of Force with its arm is not in it.
// Stiffness   minus the change of Force for each metre that the point moves relative to Against. Null: the step does not use it.
// Damping     minus the change of Force for each m/s of the point relative to Against. Null: the step does not use it.
// TurnDamping minus the change of Moment for each rad/s of Body relative to Against. Null: the step does not use it.
// Source      the identifier of the load, spring, motor, joint or contact. A result names the cause with it.
// Status      the weakest state of the numbers of this force. Unknown: the source cannot give the force, and the answer is "not verified".
//
// The three matrices only keep the step stable. Force and Moment are complete without them, so nobody adds a spring a second time.
public readonly record struct ForceRecord(
    int Body,
    int? Against,
    Vector3D Point,
    Vector3D Force,
    Vector3D Moment,
    SymmetricMatrix? Stiffness,
    SymmetricMatrix? Damping,
    SymmetricMatrix? TurnDamping,
    string Source,
    ValueState Status);
