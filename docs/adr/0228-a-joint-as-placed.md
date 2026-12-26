---
id: 0228
title: A joint at the current place of the child, and a connector from numbers on each body
status: Amended
topic: Contracts, assembly
date: 2026-12-10
supersedes: []
superseded-by: []
amends: ['0193', '0209', '0212', '0227']
amended-by: ['0232', '0233']
affects:
  - Design.Core/CommandBus.cs
  - Design.Core/Commands/AddJointCommand.cs
  - Design.Core/Commands/AddJointCommandHandler.cs
  - Design.Core/Commands/JointTree.cs
  - Design.Core/Commands/JointResults.cs
  - Design.Core/Commands/JointFollow.cs
  - Design.Core/Determinism/CrossPlatformProbe.cs
  - Client.App/JointArm.cs
  - Client.App/BodyActions.cs
  - Client.App/SessionScreen.cs
  - Client.App/WindowDispatch.cs
  - Client.App/Ui/WindowUi.Ring.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Design.Tests/Commands/JointAsPlacedTests.cs
  - Design.Tests/ReplayDeterminism/CrossPlatformHashTests.cs
  - Design.Tests/Commands/MeshConnectorTests.cs
  - Client.App.Tests/MeshToolTests.cs
  - Client.App.Tests/RingToolsTests.cs
  - Client.App.Tests/ProposalPanelTests.cs
enforced-by: Design.Tests/Commands/JointAsPlacedTests.cs
notes: P11c1. Q2 A and C1 A of 2026-12-05, G5 A of 2026-12-06 and Q6 A of the review of the phone give the row; the owner took the recommended option of four questions on 2026-12-10.
---

# ADR-0228 — A joint at the current place of the child, and a connector from numbers on each body

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0193 item 3 gives the place of the child of a joint from the two connectors and the value:
child = parent · frame(parent connector) · motion(value) · flip · frame(child connector)⁻¹. So `AddJoint` moves the child
until its connector meets the connector of the parent. A person who placed the panels of a shelf by hand must name two faces
that already meet, or the panel moves. J1 (Q2 A of 2026-12-05, research report 998cc0be) asks for a joint that keeps the
child where it is. J2 (C1 A) asks that the frame from numbers of ADR-0209 takes each body, and not only a mesh body. Q6 A of
the review of the phone puts "Joint" on the ring of each body. K32 (ADR-0227) makes a joint follow a move of its bodies.

On 2026-12-10 the owner took the recommended option of four questions:

- **Q1 A:** `AddJoint` gets an optional field `asPlaced`, and the child side then names nothing.
- **Q2 A:** a joint as placed takes no value: its value is the zero of its kind.
- **Q3 A:** in the window, after "Joint", a tap on the other body gives the parent, and the kind follows.
- **Q4 A:** a frame from numbers goes through each `Translate` and `Rotate` of its body, so the joint stays at its place on
  the body.

## Decision

1. **The option (Q1 A, amends ADR-0193 items 3 and 6).** `AddJoint` takes the optional boolean `asPlaced`. With it, the child
   side names no face, no datum, no mode and no number, and the engine computes the child connector:
   frame(child connector) = child⁻¹ · parent · frame(parent connector) · motion(zero) · flip, in the frame of the child.
   The record holds it as a frame with no face and no datum. Item 3 of ADR-0193 then gives the placement of the child that it
   has now, so the step moves no body and gives no `body.changed`. A child side with a name is refused with
   `E-JOINT-CONNECTOR-INVALID`. The log writes `asPlaced` only when it is true, so an entry with no option keeps the bytes of an
   entry of before P11c1, and `SchemaVersion` stays 1. The option takes each kind.
2. **No value (Q2 A, amends ADR-0193 item 4).** A joint as placed takes no `cos`, no `sin` and no `distance`: its value is
   the zero of its kind (a turn of 0 for a pivot, a distance of 0 for a slider). A given value is refused with
   `E-JOINT-INVALID`. Limits are allowed, and they must hold the zero (`E-JOINT-LIMIT`). `SetJointValue` moves the child from
   there.
3. **Numbers on each body (J2, amends ADR-0209 item 2).** The modes "frame" and "rim" of ADR-0209 take each body, native or
   mesh. The numbers are in the frame of the body. The refusal "the body is not a mesh body" is gone.
4. **The tool "Joint" (Q3 A, amends ADR-0212 items 1 and 5).** Each body that no joint holds gets "Joint" on the ring and in
   the command line, native or mesh. On a ring with no room, "Joint" leaves first, as before. After "Joint":
   - a first tap on one other body makes a joint as placed. A tap on a face of a native body gives the parent connector, a
     plane face or the side of a cylinder by `GetFaceAt`. A tap on a mesh body is the first of three taps on the rim of a hole
     of that body (ADR-0212 item 6);
   - then the ring and the command line show "Fixed", "Pivot" and "Slider", and the line of the document says that the body
     stays where it is. A choice sends one `AddJoint` with `asPlaced`;
   - a first tap on the selected mesh body keeps the six taps of ADR-0212 item 5;
   - a tap on the native child, on no body, or on a part of a native body that names no face ends the arm, and so does a tap
     on a second body during the rim taps of a mesh parent.
   The kinds keep their three labels, so one word names one kind.
5. **A frame follows a move of its body (Q4 A, amends ADR-0227 item 2).** A connector frame is in the frame of its body. When
   a step consumes the body of a connector and makes the new body at the end of the chain, the bus takes the frame into the
   frame of the new body: new⁻¹ · move · old, where old and new are the placements of the two bodies, and move is the
   translation of a `Translate`, the turn of a `Rotate` about the origin of the Document, and the identity for a boolean or a
   `Hole`, whose result keeps the shape in the frame of the body. So a frame from numbers, and the computed child connector of
   item 1, stay at the same place on the body. ADR-0227 item 2 kept a frame from numbers with no change.
6. **A face frame keeps its direction U.** A frame that the bus reads again from a face or a datum (ADR-0227 item 2) keeps
   the direction U of the frame of item 5, less its part along the new normal, and V = normal × U. ADR-0193 item 2 picks U
   from the axes of the Document, so before this item a `Rotate` of a parent could turn the child about the normal. A datum
   on a face takes its U by the same kind of rule (`DatumResolver`), so a datum connector keeps its U too: at a new read the
   datum gives the origin and the normal, and the joint keeps U (amends ADR-0193 item 2 for a new read). When the old U is on
   the line of the new normal, with a sine of at most 1e-6, the frame that was read stays.
7. **Replay and the probe.** Items 1, 5 and 6 use `+`, `-`, `*`, `/` and `sqrt` only, through `Placements.Compose`,
   `Placements.Inverse` and the frame code of ADR-0193. The probe of the determinism hash (`CrossPlatformProbe`) gets a step: a
   board placed by hand with a general quaternion and joined as placed by a pivot to a face of a side, then turned; a box on
   a frame from numbers on the side and a rim from numbers on the box; then a `Translate` and a `Rotate` of the side. The hash
   of the desktop runners changes, and step 10 of `docs/android-test-sheet.md` gives the new one. The run of the phone is the
   step of the owner (R-0090). A log of K32 (v0.523) whose `Rotate` turned a parent with a joint can give another turn of the
   child about the normal (item 6), and a log whose `Translate` or `Rotate` moved the body of a frame from numbers gives
   another frame (item 5). After a new read with no turn, U goes through a projection and a division by its length, so the
   last bits of a frame can differ from the frame of K32. The session found no such log in the samples and the tests.

## Alternatives considered

- **The client computes the child connector (Q1 B).** The window would send the nine numbers of item 1 as a frame from numbers.
  No new field, but each client must hold the formula, and the log does not say that the person wanted the current place.
  The owner chose the field.
- **A joint as placed takes a value (Q2 B).** The person could give the turn of the pivot now, and the engine would subtract
  it. The record would then not show the place of the person as the zero. The owner chose the zero.
- **The window picks two faces (Q3 B).** The person would select the face of the child and the face of the parent, as for
  "Snap". The child side then names a face that the option does not use. The owner chose the tap on the parent.
- **A frame from numbers stays in the numbers of the body (Q4 B).** A `Translate` of a parent would then move the joint
  away from the place on the body where the person put it. The owner chose the move of the numbers.

## Consequences

**Good:** a person fixes the panels of a shelf that the person placed by hand, and nothing moves. A move of the side carries
the panels. A native body takes a connector from numbers, so the window, an agent and the URDF export see one kind of
connector on each body.

**Bad:** the computed child connector names no face, so a later edit of the shape of the child does not move its connector
(ADR-0227 item 2 reads only a face or a datum). The ring of a native body on a large display gets one more segment, so each
segment is narrower. The hash of the probe changes, and the proof on the phone waits for the owner (R-0090).

**Next:** P11c2 adds the kind `planar`, and P18 uses a fixed joint as placed for the rigidity of a group.

## History

- 2026-12-10 · TASK-0540 · Accepted: the answers Q1 A, Q2 A, Q3 A and Q4 A of the owner of 2026-12-10. Amends ADR-0193 items 3,
  4 and 6, ADR-0209 item 2, ADR-0212 items 1 and 5, and ADR-0227 item 2. Shipped at v0.524.
- 2026-12-11 · TASK-0544 · Amended by ADR-0232 item 1: the record of a joint as placed has `AsPlaced` true.
- 2026-12-11 · TASK-0545 · Amended by ADR-0233 items 1 and 2: "Fix here" arms a joint as placed of the kind "fixed" with no
  choice of the kind.
- 2026-12-13 · TASK-0551 · The code of this decision for the actions and the armed taps of the window moves from
  `SessionScreen.cs` to `WindowDispatch.cs` (ADR-0238), and the affects field names the new file. No decision changes.
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
- 2026-12-26 · TASK-0680 · No decision changes. The affects field follows the pieces of ADR-0310.
