namespace Design.Mechanics;

// Where a body is and how it moves, in the world, in m, m/s and rad/s (ADR-0801 item 6). Its number is its place in the list of bodies.
// Position and Velocity are those of the origin of the frame of the body. The caller chooses this frame. So a point does not move in the
// frame when the mass changes between two runs. The speed of a point r of the body, with r turned into the world: Velocity + TurnRate x r.
public readonly record struct BodyMotion(Vector3D Position, UnitQuaternion Turn, Vector3D Velocity, Vector3D TurnRate);
