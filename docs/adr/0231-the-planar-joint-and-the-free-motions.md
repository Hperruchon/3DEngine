---
id: 0231
title: The planar joint puts a face of the child on a face of the parent, and a query gives the free motions of each body
status: Accepted
topic: Contracts, assembly
date: 2026-12-10
supersedes: []
superseded-by: []
amends: ['0193']
amended-by: []
affects:
  - Design.Contracts/Joints/JointRecord.cs
  - Design.Core/CommandBus.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Commands/AddJointCommand.cs
  - Design.Core/Commands/AddJointCommandHandler.cs
  - Design.Core/Commands/SetJointValueCommand.cs
  - Design.Core/Commands/SetJointValueCommandHandler.cs
  - Design.Core/Commands/JointResults.cs
  - Design.Core/Commands/JointTree.cs
  - Design.Core/Export/UrdfExport.cs
  - Design.Core/Queries/CheckTravelQueryHandler.cs
  - Design.Core/Queries/CheckEnvelopeQueryHandler.cs
  - Design.Core/Queries/CheckPosesQueryHandler.cs
  - Design.Core/Queries/GetFreeMotionsQuery.cs
  - Design.Core/Queries/GetFreeMotionsQueryHandler.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Determinism/CrossPlatformProbe.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Client.App/SessionJoints.cs
  - Design.Tests/Commands/PlanarJointTests.cs
  - Design.Tests/ReplayDeterminism/CrossPlatformHashTests.cs
  - Design.Core/HistoryKinds/JointKind.cs
enforced-by: Design.Tests/Commands/PlanarJointTests.cs
notes: P11c2. C1 A of 2026-12-05, G5 A and G6 A of 2026-12-06 and ADR-0213 item 3 give the row; the owner took the recommended option of four questions on 2026-12-10.
---

# ADR-0231 — The planar joint puts a face of the child on a face of the parent, and a query gives the free motions of each body

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0193 gives three kinds of a joint: `fixed`, `pivot` and `slider`. ADR-0213 item 3 (C1 A) adds the kind `planar`: a face
of the child on a face of the parent, with one parent. It fixes the distance along the normal and two tilts, and it leaves two
moves along the face and one turn about the normal. The record stores the three free values in the frame of the parent
connector (two distances, and a turn as a cosine and a sine), an offset along the normal, and the alignment, "opposite" by
default. ADR-0230 item 6 proves that these fields are enough for several parents later (P11d2). ADR-0213 item 3 also asks for a
query of the free motions of each body, and for a decision on `planar` at each switch on the kind of a joint. Before this ADR,
`UrdfExport` wrote an unknown kind as `fixed`, and `JointTree.Motion` gave it no motion.

On 2026-12-10 the owner took the recommended option of four questions:

- **Q1 A:** `JointValue` gets the two distances `U` and `V`, 0 by default and not written when 0. For `planar`, `Cos` and
  `Sin` hold the turn and `Distance` holds the offset. `JointRecord` gets `Alignment`.
- **Q2 A:** `AddJoint` of a `planar` joint with a child face moves the child onto the face. The tilt and the offset come from
  the joint; the two distances and the turn come from the current place.
- **Q3 A:** one shared code, `E-JOINT-KIND-UNSUPPORTED`, whose message names the consumer and the kind.
- **Q4 A:** the query gives each motion with its joint, its sort ("turn" or "move") and its axis in the Document.

## Decision

1. **The record (Q1 A).** `JointRecord.Kinds` gets `planar`. `JointValue` gets `U` and `V`, the two distances along the U and
   the V of the parent connector; each is 0 for each other kind and is not written when 0, so the value of each earlier joint
   keeps its bytes. For `planar`, `Cos` and `Sin` are the turn about the normal, and `Distance` is the offset along the normal.
   `JointRecord` gets `Alignment`: "opposite" (the flip of ADR-0193 item 3, the default) or "same" (no flip). Only `planar`
   takes "same", and `AddJoint` writes the field `alignment` only when the command gives it. The events `joint.created` and
   `joint.changed` carry the field `alignment`.
2. **The motion.** The motion of a `planar` joint in the frame of the parent connector is the move (U, V, Distance) with the
   turn (Cos, Sin) about the normal at that point. Each kind has its own branch in `JointTree.Motion`, and an unknown kind is
   an error of the engine, so no kind falls into the motion of another. The place of the child is ADR-0193 item 3 with the flip
   of the alignment. A move of the parent carries the child, as for each kind.
3. **The place at the creation (Q2 A).** `AddJoint` of a `planar` joint with a child connector takes no cosine and no sine.
   The engine computes the motion that keeps the child where it is: frame(parent connector)⁻¹ · parent⁻¹ · child · frame(child
   connector) · flip⁻¹. Its move along U and V gives the two distances. The cosine and the sine are in the ratio
   (m00 + m11) : (m10 − m01) of its matrix, which is the turn about the normal nearest to its turn. `Distance` of the command is
   the offset, 0 when the command gives none. So the child moves onto the face, square to it, and keeps its place along it.
   When the normal of the motion is opposite to the normal of the parent connector, by the test "parallel" of ADR-0225 item 4
   (`LengthTolerance.Parallel`, K33), the face of the child looks the other way of the alignment, the turn has no nearest
   value, and the command is refused with `E-JOINT-CONNECTOR-INVALID`. With `asPlaced` (ADR-0228), a `planar` joint takes the
   zero value and the current place, and nothing moves.
4. **The values.** A `planar` joint takes no limits (`E-JOINT-INVALID`). `SetJointValue` gets the optional numbers `u` and `v`.
   For a `planar` joint, each part that the command gives replaces its part of the value, and each other part stays, so a drag
   along the face gives `u` and `v` only. The cosine and the sine come together and give a turn, each number is finite, and the
   command gives one part at least. Another kind with `u` or `v` is refused with `E-JOINT-INVALID`.
5. **The consumers (Q3 A).** The URDF export, `CheckTravel`, `CheckEnvelope` and `CheckPoses` cannot use a `planar` joint: the
   file has no type for it, a travel and an envelope move a pivot or a slider between limits, and a pose gives one turn or one
   distance. Each refuses it with `E-JOINT-KIND-UNSUPPORTED`, and the message names the consumer and the kind. The type of the
   URDF export has a branch for each kind that it writes, and no default branch. The window offers no `planar` kind in this
   phase, and its turn handle stays for a pivot only.
6. **The free motions (Q4 A).** The query `GetFreeMotions` gives each live body in the order of the log, with the motions of
   each joint on its path to its root, the nearest joint first. The path goes through the joints that hold a body
   (`JointTree.HolderOf`), so a loose joint and a joint whose parent is not live end it. Each motion has the joint, the sort
   "turn" or "move", a point of its axis and the unit direction of its axis, in the Document now. A pivot gives a turn about the
   normal of its parent connector; a slider gives a move along it; a `planar` joint gives a move along U, a move along V and a
   turn about the normal through the point of its value; a fixed joint gives none. A root body has none.
7. **The probe.** The probe of the determinism hash gets a step: a board placed by hand with a general quaternion and put on a
   side by a `planar` joint, a value of five parts, a box on the board with the alignment "same", and a `Translate` of the side.

## Alternatives considered

- **A new record for the planar value.** A second value type would make each consumer read two forms. The two optional
  numbers keep one type, and the bytes of each earlier value.
- **The current place with no move.** The child would keep a tilt and a distance that the joint does not allow, so the
  first `SetJointValue` would make it jump. `asPlaced` gives that case when a person wants it.
- **A code for each consumer.** Four codes would say one thing. One code with the consumer in the message is enough for
  an agent.
- **A count of the free degrees of freedom.** A count tells an agent that a body can move, but not how. The axes let it
  send a `SetJointValue` with no other query.

## Consequences

**Good:** a person or an agent puts a board on a side and slides it along the side with `SetJointValue`; a move of the side
carries the board. No consumer treats `planar` as another kind. An agent reads how each body can move.

**Bad:** a `planar` joint has no limits, so nothing keeps a board on the area of its side. The URDF export and the checks of a
travel refuse a Document with a `planar` joint until a later row gives them a meaning. The window does not show the kind yet
(row R38).

## History

- 2026-12-10 · TASK-0543 · Accepted.
- 2026-12-25 · TASK-0657 · No change of a decision. The code moved from the command bus to `Design.Core/HistoryKinds`, so `affects` names it.
