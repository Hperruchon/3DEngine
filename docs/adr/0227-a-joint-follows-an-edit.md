---
id: 0227
title: A joint follows an edit, and a body keeps its shown name and its place through its origin
status: Amended
topic: Contracts, assembly
date: 2026-12-10
supersedes: []
superseded-by: []
amends: ['0193', '0194']
amended-by: ['0228', '0236', '0274']
affects:
  - Design.Contracts/BodyRecord.cs
  - Design.Core/CommandBus.cs
  - Design.Core/Commands/JointFollow.cs
  - Design.Core/Commands/TranslateCommandHandler.cs
  - Design.Core/Commands/RotateCommandHandler.cs
  - Design.Core/Features/FeatureList.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Client.App/SessionBodies.cs
  - Design.Tests/Commands/JointFollowTests.cs
  - Design.Tests/Commands/JointFindingsTests.cs
  - Design.Tests/Commands/RotateCommandTests.cs
  - Client.App.Tests/BodyOriginTests.cs
  - Design.Core/HistoryKinds/BodyKind.cs
  - Design.Core/HistoryKinds/StepFollow.cs
enforced-by: Design.Tests/Commands/JointFollowTests.cs
notes: K32. G1 A of 2026-12-06 gives the row; Q4 A of the review of the phone (B6) adds the name and the place; the owner took the recommended option of three questions on 2026-12-10.
---

# ADR-0227 — A joint follows an edit, and a body keeps its shown name and its place through its origin

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0193 item 2 says that `AddJoint` reads the frame of each connector one time. A later change of the shape of a body, for
example a new distance of an extrude, does not move the child. A `Translate`, a `Rotate` or a boolean consumes its body
(ADR-0021) and makes a new body, so the joint keeps the identifier of a body that is not live and places nothing (ADR-0194,
finding E254). R-0083 holds the two cases. Row K32 (G1 A of 2026-12-06) asks that a joint names its two bodies through the
chain of consumers, as a datum names its part (ADR-0157 item 1), and that each rebuild reads the connector frames again.

Item B6 of the review of the phone of 2026-12-06 found a second effect of the same consumption: after a move, "Box c2b7adc3"
became "Solid 344af537" and went to the end of the list of the bodies. Q4 A of that review adds the name and the place to K32.

On 2026-12-10 the owner took the recommended option of three questions:

- **Q1 A:** a step of the bus after each command makes the joints follow, so each command is covered, also a later one.
- **Q2 A:** a `Translate` or a `Rotate` of the tight child of a joint is refused, as a `PlaceBody` is.
- **Q3 A:** the body record and `body.created` get an optional origin, and a client shows and orders an unnamed body by it.

## Decision

1. **A joint names the end of the chain (Q1 A).** After the changes of the handler of each command, the bus gives each joint
   the live body at the end of the chain of consumers of each of its two bodies (`KernelProjection.End`, ADR-0059 item 3). A
   consumer that is not a `Translate`, a `Rotate`, a `Subtract`, a `Union`, an `Intersect` or a `Hole` ends no chain, and the
   joint keeps its body. A joint whose two bodies end at one body, for example after a `Union` of the parent and the child,
   keeps its record and places nothing (the rule of ADR-0194 item 2 for a parent that is not live).
2. **The connectors are read again (amends ADR-0193 item 2).** The bus reads the frame of a connector again, as `AddJoint`
   reads it, when the body of its side is a new body, when the step changed the geometry key of that body (a regeneration of
   P8d2, ADR-0055), or when the step changed the datum of the connector. A connector whose face or datum is gone, and a frame
   of a mesh body (ADR-0209), keep their frames. The joint keeps its identifier, its kind, its value, its limits and its state.
3. **The tree places its children again.** For each changed joint, the bus walks up the tight joints to the root of its tree
   and places each body under the root, as `AddJoint` does (ADR-0193 item 6). The follow is a part of the step of the
   command: its `joint.changed` and `body.changed` events come after the events of the handler, with the next sequences, and
   one Undo reverses the command and the follow together. The feature list takes the placements of the follow for the entry
   of the command, so the faces of each moved body are where its record is.
4. **Replay.** The follow uses `+`, `-`, `*`, `/` and `sqrt` only, through the code of `AddJoint`, and depends only on the
   Document after the handler. A replay of a log gives the same records. A log of before K32 gives other placements in two
   cases: a joint whose parent or child a later `Translate`, `Rotate` or boolean consumed now follows the new body, and a
   joint on a body whose shape a later edit changed now places its child from the new frame. Item 6 adds a third case.
5. **The origin of a body (Q3 A).** `BodyRecord` gets the optional field `Origin`, a `BodyOrigin` with the identifier and the
   kind of the first body of the chain of consumers, and `body.created` gets the member `origin`, an object with `id` and
   `kind`, or null. When a step consumes bodies, the bus gives each created body with no origin the origin of the first
   consumed body, or that body itself. A body that no command made from another body has no origin. A client shows an
   unnamed body as the kind and the identifier of its origin, and gives a created body the place of the live body with the
   same origin. The first read of a client orders the bodies by the place in the log of their origins. A name that the
   person gave stays on the body, as each consuming handler copies it (ADR-0197 item 2).
6. **A move of a tight child is refused (Q2 A, amends ADR-0193 item 6).** The joint gives the place of its tight child, and
   after item 1 a `Translate` or a `Rotate` of the child would change nothing that a person sees. Each is refused with
   `E-JOINT-PLACED`, as a `PlaceBody` is. The person makes the joint loose first, or moves the parent. A log of before K32 that
   moves a tight child no longer opens; the session found no such log in the samples and the tests.
7. **ADR-0194 (amends the consequence of finding E254).** A tight joint whose parent a `Translate`, a `Rotate` or a boolean
   consumed now names the new body and holds its child. `JointTree.HolderOf` still gives no holder for a parent that is not
   live, which item 1 leaves only for a joint whose two bodies end at one body.

## Alternatives considered

- **Each command makes the joints follow (Q1 B).** `Translate`, `Rotate`, `Subtract`, `Union`, `Intersect`, `Hole` and each
  edit would call one shared function. A new command that forgets the call breaks the rule, so a gate must list the commands.
  The owner chose the step of the bus.
- **A move of a tight child moves the joint (Q2 B).** The engine would change the child connector so that the child stays
  where the person moved it. The joint then no longer joins the faces that the person chose. The owner chose the refusal.
- **The engine copies the shown name (Q3 B).** A consuming command would give an unnamed new body the text "Box c2b7adc3" as
  a real name. No new field, but the place in the list still changes, and a cleared name shows "Solid ..." again. The owner
  chose the origin.
- **The joint keeps its first identifiers and each reader resolves them.** The record would not change, but each reader of a
  joint (the tree, the checks, the clients) must walk the chain, and a client that reads the event stream cannot. The record
  holds the live identifiers.

## Consequences

**Good:** a shelf keeps its joint after a `Translate` of its side and after a new thickness of the side, and the board
follows. A person sees one name and one place for each body through each move. K32 closes R-0083.

**Bad:** a log of before K32 can give other placements, or no longer open (items 4 and 6). Each command with a joint whose
body changed reads the faces of that body again, which costs one read of the solid for each such side. A connector whose face
a cut removes keeps its old frame, and no check reports it before P25.

**Next:** P11c1 and the rows after it read the joints of an edited part.

## History

- 2026-12-10 · TASK-0539 · The record, Accepted: the answers Q1 A, Q2 A and Q3 A of the owner of 2026-12-10. Amends ADR-0193
  items 2 and 6 and the consequence of finding E254 in ADR-0194. Closes R-0083.
- 2026-12-10 · TASK-0539 · Shipped at v0.523.
- 2026-12-10 · TASK-0540 · Amended by ADR-0228: item 2, a frame goes through the move of the step that consumed its body, and a
  frame that the bus reads again keeps its direction U.
- 2026-12-13 · TASK-0549 · Amended by ADR-0236: item 1, a `Union`, an `Intersect` or a `Subtract` whose follow would give the
  result two parent joints or close a loop is refused with `E-JOINT-FOLLOW-CONFLICT` (finding E271 of the codebase review of
  2026-12-13).
- 2026-12-19 · TASK-0607 · Amended by ADR-0274: item 5, `GetBodyInfo`, `GetBodies` and the snapshot of a subscription give
  the origin too.
- 2026-12-25 · TASK-0657 · No change of a decision. The code moved from the command bus to `Design.Core/HistoryKinds`, so `affects` names it.
