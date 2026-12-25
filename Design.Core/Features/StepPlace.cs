using Design.Contracts;
using Design.Contracts.Making;

namespace Design.Core.Features;

// The placement that a step gave a body. ADR-0617 item 3 (row B6.6, TASK-1227): the mirror of an instance too, null for none.
internal readonly record struct StepPlace(Guid Body, BodyPlacement Placement, BodyDirection? Mirror = null, bool FromLog = false);
