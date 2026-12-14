---
id: 0237
title: Several parent joints of a body
status: Amended
topic: Assembly, joints
date: 2026-12-13
supersedes: []
superseded-by: []
amends: ['0157', '0193', '0235', '0236']
amended-by: ['0240']
affects:
  - Engine.Core/DiagnosticCodes.cs
  - Engine.Core/Commands/ParentPass.cs
  - Engine.Core/Commands/PlanarForms.cs
  - Engine.Core/Commands/JointTree.cs
  - Engine.Core/Commands/JointResults.cs
  - Engine.Core/Commands/JointFollow.cs
  - Engine.Core/Commands/AddJointCommandHandler.cs
  - Engine.Core/Commands/AddGroupCommandHandler.cs
  - Engine.Core/Commands/SetJointValueCommandHandler.cs
  - Engine.Core/Queries/GetFreeMotionsQuery.cs
  - Engine.Core/Queries/GetFreeMotionsQueryHandler.cs
  - Engine.Core/Queries/CheckTravelQueryHandler.cs
  - Engine.Core/Queries/CheckEnvelopeQueryHandler.cs
  - Engine.Core/Queries/CheckPosesQueryHandler.cs
  - Engine.Core/Export/UrdfExport.cs
  - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - 3DEngine.App/ConstraintTree.cs
  - Engine.Tests/Commands/SeveralParentsTests.cs
  - 3DEngine.ImageTests/ConstraintViewTests.cs
enforced-by: Engine.Tests/Commands/SeveralParentsTests.cs
notes: P11d2. The owner answered the four questions of the task on 2026-12-13 - Q1 B, Q2 A, Q3 B and Q4 A. Q1 and Q3 are not the recommended options.
---

# ADR-0237 — Several parent joints of a body

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0193 item 6 gives each body one parent joint and no loop of joints. ADR-0157 item 3 says the same for the assembly track.
ADR-0213 items 4 and 5 (the owner, 2026-12-05, C2 A, C3 A and C6 A) plan several parents for `planar` constraints: a shelf
board sits on a side, on the back and at a distance from the floor. ADR-0230 (P11d1) proves the closed forms that place a body
from several planar faces, and P11c2 (ADR-0231) adds the planar joint. Row P11d2 of the roadmap connects the two.

The owner answered four questions on 2026-12-13:

- Q1 B, "Any first, planar after": the first parent joint of a body, in the order of the log, has any kind. Each later parent
  joint is planar. The recommended option was "planar only".
- Q2 A, "First places": the free values come from the first parent joint, and the later joints take no value. A `PlaceBody` of
  the body is refused. A loose joint takes no part.
- Q3 B, "Query and tree now": `GetFreeMotions` gives the state of each body and of each parent joint, and the structure tree of
  the window shows the joints that fail, in this task. The recommended option was "query only".
- Q4 A, "One rule": `AddJoint`, a rigid `AddGroup` and the check of a boolean of ADR-0236 use one rule. A constraint names a
  body; a group takes part through the joints of its members (ADR-0235).

## Decision

1. **The one rule (Q1 B, Q4 A).** A body can have several parent joints. The first, in the order of the log
   (`JointTree.LogOrder`), has any kind. Each later parent joint is planar. No joint closes a loop: the walk of the loop test
   takes each parent joint of a body. The rule applies in three places:
   - `AddJoint` refuses a later parent joint that is not planar with `E-JOINT-PARENT-IN-USE`.
   - A rigid `AddGroup` refuses a held member with `E-GROUP-MEMBER-HELD`, because a joint of a group is fixed.
   - `Union`, `Intersect` and `Subtract` refuse a result whose later parent joint is not planar, or a loop, with
     `E-JOINT-FOLLOW-CONFLICT`. This amends ADR-0236 item 1: a later planar parent joint is taken.

   Each code keeps its meaning. Each code is now raised for fewer cases, and the message names the rule. This amends ADR-0193
   item 6, ADR-0157 item 3 and ADR-0235 item 3.

2. **The pass.** The parent joints that place a body are its tight joints whose parent is live, in the order of the log
   (`ParentPass.Parents`). The joints make a directed graph with no loop. A move of a body places each body under it after each
   of its parents under that body (`JointTree.Subtree`); a parent that is not under the moved body keeps its placement. A body
   takes its turn when its last parent under the moved body has its place. The children of a body come in the order of the log
   of their joints, so a tree keeps the order of the walk of ADR-0193 item 6. A body with several parent joints is held by the
   first one (`JointTree.HolderOf`). `AddJoint`, `SetJointValue`, `SetJointState` and `PlaceByConnectors` place the child from
   each of its parent joints (`JointResults.Moved`).

3. **The place.** One parent joint places the body as before (ADR-0193 item 3). With several:
   - When the first parent joint is planar, the closed forms of ADR-0230 place the body. They start from the place that the
     first joint gives with its stored value, and take the face of each planar parent joint, in the order of the log. A later
     face can fix the turn and the moves that are still free, so a free value of the first joint is projected onto the set that
     the other faces allow. The state of each joint is "places", "holds" or "fails".
   - When the first parent joint is not planar, it places the body. Each later joint is a check: it "holds" when its face is on
     the face of its parent at its distance, and it "fails" when it is not (`PlanarForms.Holds`).

   A later joint uses its distance and its alignment only. A failed check refuses no edit. The pass uses `+ - * /` and `sqrt`
   only, in the order of the log, so a replay gives the same places on each platform (CLAUDE.md, determinism rules 1 to 4).

4. **The status (Q3 B).** `GetFreeMotions` gives, for each body:
   - its state: "free" with no parent joint, "partly fixed" with a free motion, and "fixed" with none;
   - the state of each of its parent joints, in the order of the log (`ConstraintState`, with the words of `ConstraintStates`).

   A body with a planar first parent joint and a later one has the motions that the closed forms leave. A move goes along the
   face of the first joint with two free moves, and across the normals of two placing faces with one. A turn goes about the
   normal of the first face. With a first joint of another kind, the body has the motions of its first joint. The walk up to
   the root stops at a body with several parent joints, because a motion above it does not move it as one rigid part. The
   structure tree of the window adds the count of the parent joints and the count of the joints that fail to the words of the
   body, as "planar, 3 constraints, 1 fails · no free motion".

5. **The moves (Q2 A).** `SetJointValue` of the first parent joint sets its value, and the pass places the body. `SetJointValue`
   of a later parent joint is refused with the new code `E-JOINT-LATER-PARENT`. A `PlaceBody`, a `PlaceByConnectors`, a
   `Translate` and a `Rotate` of a body that a joint holds are refused with `E-JOINT-PLACED`, as before.

6. **The consumers of one parent.** `CheckTravel`, `CheckEnvelope` and `CheckPoses` move the bodies under a joint, and a link of
   the URDF export has one parent joint. Each refuses a body with several parent joints with the new code
   `E-JOINT-PARENTS-UNSUPPORTED`. The message names the body and the consumer.

7. **The loose state.** A loose joint places nothing (ADR-0194 item 2). A `SetJointState` to loose leaves the child where it
   is, also when other parent joints hold it. The next move of a parent places the child from its tight parent joints. A loose
   joint has no state in `GetFreeMotions`.

## Consequences

- The shelf board is fixed by three planar faces, and a move of the back, of the side or of the floor moves it.
- A loop of joints and a later parent joint that is not planar stay refused in each command that makes a joint.
- The travel checks and the URDF export do not take a body with several parent joints. A later task can add them.
- The window takes the first parent joint of a body as its holder when that joint is tight (`TurnHandle.HolderOf`). A body
  whose first parent joint is loose and whose later joint is tight shows as a root in the window, and the engine holds it by
  the later joint. This task does not change `TurnHandle.cs`, because finding V242 of that file is open.
- `GetFreeMotions` has two new fields. A client that reads the old fields reads the same values for a body with one parent.

## History

- 2026-12-13 · TASK-0550 · Accepted: the answers Q1 B, Q2 A, Q3 B and Q4 A of the owner of 2026-12-13. Amends ADR-0157
  item 3, ADR-0193 item 6, ADR-0235 item 3 and ADR-0236 item 1.
- 2026-12-14 · TASK-0553 · ADR-0240 amends item 4: the state of a planar joint that fails gives Miss, how far its face is, and
  the window shows it on the card "Status".
