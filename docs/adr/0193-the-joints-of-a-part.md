---
id: 0193
title: A joint connects two bodies of a part in a tree with no solver, and its commands place the child and each body under it
status: Amended
topic: Contracts, geometry, assembly
date: 2026-11-28
supersedes: []
superseded-by: []
amends: ['0157', '0191']
amended-by: ['0194', '0209', '0227', '0228', '0231', '0232', '0235', '0237', '0249', '0259', '0807']
affects:
  - Design.Contracts/Joints/JointRecord.cs
  - Design.Contracts/Document.cs
  - Design.Contracts/Handlers/ICommandHandler.cs
  - Design.Core/CommandBus.cs
  - Design.Core/Features/FeatureList.cs
  - Design.Core/Commands/AddJointCommand.cs
  - Design.Core/Commands/AddJointCommandHandler.cs
  - Design.Core/Commands/SetJointValueCommand.cs
  - Design.Core/Commands/SetJointValueCommandHandler.cs
  - Design.Core/Commands/RemoveJointCommand.cs
  - Design.Core/Commands/RemoveJointCommandHandler.cs
  - Design.Core/Commands/JointResults.cs
  - Design.Core/Commands/JointTree.cs
  - Design.Core/Commands/PlaceBodyCommandHandler.cs
  - Design.Core/Queries/GetJointsQuery.cs
  - Design.Core/Queries/GetJointsQueryHandler.cs
  - Design.Core/Queries/GetConnectorsQueryHandler.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Tests/Commands/JointTests.cs
  - Design.Tests/Persistence/DocumentFileTests.cs
  - Design.Core/Determinism/CrossPlatformProbe.cs
  - Design.Tests/ReplayDeterminism/CrossPlatformHashTests.cs
  - Design.Core/HistoryKinds/JointKind.cs
  - Design.Core/HistoryKinds/StepFollow.cs
enforced-by: Design.Tests/Commands/JointTests.cs
notes: Phase P11a, TASK-0479. The owner answered "Yes, all A" for Q1 to Q7 on 2026-11-28 (e4ded768:docs/proposals/2026-11-28-the-joints-of-p11.md).
---

# ADR-0193 — A joint connects two bodies of a part in a tree with no solver, and its commands place the child and each body under it

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0157 items 3 to 5 give the frame of the joints: a part has connectors, a joint connects two connectors, the joints make a
kinematic tree with one parent for each part, the engine computes each place from the tree with `+ - * /` only and has no
solver, a joint that closes a loop is refused, and the first kinds are fixed, revolute and slider. ADR-0191 (P11.0) gave each
body a placement and the absolute command `PlaceBody`. The joints are a new record of the Document, new commands and new
events, so they change the public shape of `Design.Contracts`. The proposal `e4ded768:docs/proposals/2026-11-28-the-joints-of-p11.md`
gave the facts and the questions Q1 to Q7, and the owner answered "Yes, all A" on 2026-11-28.

## Decision

1. **The record.** The Document of a part holds joints (`Document.Joints`, the record `JointRecord` of
   `Design.Contracts/Joints/JointRecord.cs`). A joint has the identifier of its command `AddJoint`, a kind (`fixed`, `pivot` or
   `slider`), a parent body and a child body, a connector on each, a value and optional limits. A record never changes: a new
   value gives a new record with the same identifier, as for a sheet (ADR-0153 item 1). An assembly holds no joint, because
   the commands of a joint apply in a part only (ADR-0071 item 2).
2. **A connector (Q1 A).** A connector names a face of its body as `GetConnectors` names it, with `featureId`, `element` and an
   optional `itemId`, or a datum in effect on the body, with `datumId`, and not both. A face is a plane or the side of a
   cylinder of the design; another curved face gives no frame. A datum is on the body when the chain of consumers of its
   feature ends at the body, as in `GetConnectors`, and a datum with a fault is refused. The record holds the frame of the
   connector in the frame of its body: the origin, a direction U at a right angle to the normal, V = normal × U, and the
   normal. `AddJoint` reads the frame one time, so the frame follows each later placement of the body:
   - a plane face gives the exact centre of its area and its outward normal from the shape of the body, with no placement, so
     the frame has the same bits at each placement of the body;
   - the side of a cylinder gives the centre of its base and its axis in the frame of the Document, and a datum gives its
     frame in the frame of the Document; the inverse of the placement of the body now takes each into the frame of the body,
     in doubles;
   - for a face, U is the axis of the Document with the smallest part of the normal (x first, then y, then z), less its part
     along the normal, divided by its length; for a datum, U is the U of the datum.
3. **The place of the child (Q2 A).** A joint gives the placement of its child:
   child = parent · frame(parent connector) · motion(value) · flip · frame(child connector)⁻¹. `flip` is a half turn about U,
   so the normal of the child connector is opposite to the normal of the parent connector, as two faces that meet. The motion
   is the identity for a fixed joint, a turn about the normal for a pivot, and a move along the normal for a slider. The
   quaternion of a frame comes from the matrix of U, V and the normal by the method of Shepperd with no root, and
   `Placements.Compose` and `Placements.Inverse` (ADR-0191 item 6) give the products. Each step uses `+ - * /` and `sqrt` only.
   The probe of the determinism hash (`CrossPlatformProbe`) places a root with a pivot and a slider under it, and then sets
   the pivot to a turn with a negative cosine, so the four platforms compare the bits of the joints.
4. **The value (Q3 A).** A pivot takes `cos` and `sin`, a direction of a length greater than zero that gives the turn; the log
   holds the two numbers and no angle (`CLAUDE.md`, determinism rule 2). With r the length of (cos, sin), the quaternion of the
   turn is (r + cos, 0, 0, sin), or (sin, 0, 0, r − cos) when cos < 0, so no sum cancels; each is the quaternion of the half
   angle times a number. A slider takes `distance`, a finite length in millimetres. A fixed joint takes no value, and its
   record has the value (1, 0, 0). A number of the wrong kind, a number that is not finite, or a pair that gives no turn is
   refused.
5. **The limits.** A pivot takes `lowerCos`, `lowerSin`, `upperCos` and `upperSin`, all four or none; the turns of the joint go
   counterclockwise about the normal of the parent connector from the lower to the upper limit. A slider takes `lowerDistance`
   and `upperDistance`, both or none, and the lower is not above the upper. A fixed joint has no limits. A value outside the
   limits is refused, and nothing moves. The check of a pivot turns the value and the upper limit back by the lower limit in exact
   rational numbers, and orders the two by their half turn and the sign of their cross product, so the answer has no rounding
   (TASK-0488, finding E253). Row K12 reads the limits.
6. **The commands and the tree (Q4 A).** `AddJoint` (the kind, the two bodies, the two connectors, the value, the limits),
   `SetJointValue` (the joint and the value) and `RemoveJoint` (the joint). A body has one parent joint at most, and a joint
   whose child is above its parent in the tree closes a loop; each joint of the Document counts, also a joint of a body that a
   later command consumed, because an Undo can make that body live again. `AddJoint` and `SetJointValue` place the child and
   each body under it in the same step; `RemoveJoint` moves nothing, and the child keeps its placement. A `PlaceBody` of the
   child of a joint is refused; a `PlaceBody` of another body places each body under it in the same step (amends ADR-0191
   item 3). The walk takes the children of a body in the order of the log of their joints, so the events of a step have one
   order. `Undo` and `Redo` move the joint and the bodies as one step. The commit emits `joint.created`, `joint.changed` and
   `joint.removed` after the sheet events, each with the whole record but `joint.removed`; the body events of the step come
   first, so a subscriber has the placement of each child. A joint whose parent or child is not live places nothing.
   A joint that waits (`waiting`) counts for neither rule (ADR-0807 item 5).
7. **The query.** `GetJoints` gives each joint of the Document with its whole record in the order of the log of its
   `AddJoint`, as `GetSheets` does for the sheets (ADR-0189 item 3). The snapshot of `/events` gives no joint, as it gives no
   sheet; a client reads `GetJoints` after a reset. ADR-0259 item 1 amends this item: since TASK-0575 the result also names
   each joint whose parent or child is not a live body in the field `unresolved`.
8. **The diagnostic codes.** `E-JOINT-ID-IN-USE` (the identifier of a command of the log), `E-JOINT-NOT-FOUND` (no such
   joint), `E-JOINT-INVALID` (a kind, a pair of bodies, a value or limits that are not valid), `E-JOINT-CONNECTOR-INVALID` (a
   connector that names no face and no datum, both, a face that the body does not have or that gives no frame, or a datum that
   is not on the body or has a fault), `E-JOINT-PARENT-IN-USE`, `E-JOINT-LOOP`, `E-JOINT-LIMIT` and `E-JOINT-PLACED` (a
   `PlaceBody` of the child of a joint). An unknown body gives `E-GEOM-BODY-NOT-FOUND`.
9. **The placements of a step (amends ADR-0191 item 5).** A joint places bodies that its command does not name, so the walks of
   the steps cannot read each placement from the `PlaceBody` commands of the log only. The command bus records, for each step,
   each body whose placement the step changes and its new placement, before the log holds the command, under the place of the
   entry in the log, because a log can hold one command identifier two times; the feature list keeps the placements of each step
   beside the step, for an `Undo` and a `Redo` (TASK-0488, finding E251). The feature list reads
   these placements as steps of placement of the bodies, as it reads a `PlaceBody`, and a log with no Document reads the
   `PlaceBody` commands only. So the solid of a body, a regeneration, a boolean and the chain of a datum take the placement that
   a joint gave. A replay, an open and a fork apply each command through a bus, so they make the same table.
10. **The order (Q5 A, Q6 A and Q7 A).** P11a is this ADR with the record, the three kinds, the values, the limits, the tree,
    the refusals and a test of each rule (`Design.Tests/Commands/JointTests.cs`). P11b adds the loose state of a joint (Q5 A),
    the intended pair of each joint in `CheckInterference` (ADR-0157 item 5), and the command `PlaceByConnectors`, which places a
    child by two connectors one time and records no joint (Q6 A).

## Alternatives considered

- **Only a named datum as a connector, in the frame of the Document (Q1 B).** A joint then needs a new datum after each move.
- **The same normals (Q2 B).** Each client must turn one connector itself for the usual case of two faces that meet.
- **A quaternion as the value of a pivot (Q3 B).** A limit and a check of K12 are then a comparison of two quaternions.
- **A placement that each reader computes from the tree (Q4 B).** Each reader of ADR-0191 item 7 must then walk the tree, and a
  reader that forgets it is wrong for each child.
- **The connector frames of each step from the shape at that step.** A change of the shape of a parent then moves its child. It
  needs the solid of a body at each place of the log in the feature list, which is a fold of the log with no geometry
  (ADR-0054). A later task can add it with no change of the log.

## Consequences

**Good:** a part has joints in its Document, and one command moves a child with each body under it, with `Undo`, an open and a
replay bit for bit. The placements of the joints are placements of ADR-0191, so each reader of the geometry, the window and the
preview need no change.

**Bad:**
- `AddJoint` reads the frame of each connector one time. A later change of the shape of the parent or of the child, for
  example a new distance of an extrude, does not move the child; the next command of the joint or of its tree uses the old
  frame. Register entry R-0083 holds it.
- A `Rotate`, a `Translate` or a boolean consumes its body and makes a new body with no joint. A joint of a consumed body stays
  in the Document and places nothing; R-0083 holds it.
- A datum does not follow a `PlaceBody` of its body (ADR-0191 item 5), so a datum connector reads the datum where it is now, in
  the frame of the body now. The frame of a datum and of the side of a cylinder has the rounding of the inverse placement.
- The table of item 9 is state of the command bus that the log gives. A walk of a log with no Document does not see the
  placements of the joints; no code walks such a log today.
- A version of the app before P11a refuses a file that holds a command of a joint, because it does not know the command.

## History

- 2026-11-28 · TASK-0479 · The record, Accepted: the answers "Yes, all A" of the owner for Q1 to Q7 of the proposal. Amends
  ADR-0157 items 3 and 4 and ADR-0191 items 3 and 5.
- 2026-11-28 · TASK-0488 · Items 5 and 9: the check of the limits of a pivot is exact (finding E253), and the table of the
  placements of a step is keyed by the place of the entry in the log (finding E251). No change of the log or of a record.
- 2026-11-28 · TASK-0489 · Amended by ADR-0194: item 6, a `PlaceBody` of the child of a loose joint applies, and a loose joint
  places nothing; the state, the intended pairs and `PlaceByConnectors` of item 10.
- 2026-12-04 · TASK-0515 · Amended by ADR-0209: item 2, a connector on a mesh body is a frame from a mode and nine numbers in
  the frame of the body, with no face and no datum; the place of item 3 does not change.
- 2026-12-10 · TASK-0539 · Amended by ADR-0227: item 2, the bus reads a connector again when its body is new or changed its
  shape, and a joint names the end of the chain of consumers of each body; item 6, a `Translate` or a `Rotate` of the tight
  child of a joint is refused.
- 2026-12-10 · TASK-0540 · Amended by ADR-0228: items 3 and 6, `AddJoint` with `asPlaced` computes the child connector so that
  nothing moves; item 4, a joint as placed takes no value.
- 2026-12-10 · TASK-0543 · Amended by ADR-0231: items 1, 3, 4 and 5, the kind `planar` with two distances along the face, the
  alignment and no limits; item 7, the query of the free motions of each body; item 8, the code `E-JOINT-KIND-UNSUPPORTED`.
- 2026-12-11 · TASK-0544 · Amended by ADR-0232 item 1: the record gets `AsPlaced`, true for a joint as placed.
- 2026-12-12 · TASK-0547 · Amended by ADR-0235: item 1, a joint of a group has a name-based identifier of the command
  `AddGroup` and of its child; item 7, a joint of a group has the place of its group in the order of the log.
- 2026-12-13 · TASK-0550 · Amended by ADR-0237 item 1: a body can have several parent joints, the first of any kind and each
  later one planar, and one pass places each body after each of its parents.
- 2026-12-17 · TASK-0564 · Amended by ADR-0249: item 6, the command `SetJointLimits` sets or removes the limits of a pivot or of
  a slider and keeps the joint, its identifier and its value.
- 2026-12-18 · TASK-0575 · Amended by ADR-0259 item 1: `GetJoints` names each joint at a body that is not live in `unresolved`.
- 2026-12-25 · TASK-0657 · No change of a decision. The code moved from the command bus to `Design.Core/HistoryKinds`, so `affects` names it.
- 2026-12-25 · TASK-1626 · Amended by ADR-0807: the state `waiting`, and the motor, the springs and the transmissions leave with their joint.
