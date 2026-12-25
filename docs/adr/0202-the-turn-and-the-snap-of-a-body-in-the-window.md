---
id: 0202
title: The turn of a body about the axis of the view and the snap of a body to a body by two faces, in the window
status: Amended
topic: Rendering, clients, assembly
date: 2026-11-29
supersedes: []
superseded-by: []
amends: []
amended-by: ['0212', '0261']
affects:
  - Client.App/BodyTurn.cs
  - Client.App/SnapArm.cs
  - Client.App/BodyActions.cs
  - Client.App/SessionScreen.cs
  - Client.App/WindowDispatch.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App/Ui/WindowUi.Ring.cs
  - Client.App/Window/WindowAction.cs
  - Client.App.Tests/BodyPlaceTests.cs
  - Client.App/Window/PlaceControls.cs
enforced-by: Client.App.Tests/BodyPlaceTests.cs
notes: Phase R27, TASK-0503. The owner told the window lane to start R27 on 2026-11-29; the choices of this ADR take the recommended option, as the standing order of 2026-11-28 did; no change of Design.Contracts or of Design.Core.
---

# ADR-0202 — The turn of a body about the axis of the view and the snap of a body to a body by two faces, in the window

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R27 asks for "a tool of the window that turns a body, and the snap of a body to a body by two connectors (ADR-0157 items 3
and 4)". The engine has the two commands. `PlaceBody` sets the placement of a body, a quaternion and an offset, and keeps its
handle (ADR-0191 item 3). `PlaceByConnectors` places a child body by a connector on each body one time, as a fixed joint places
it, and records no joint (ADR-0194 item 4). A connector is a face of a body or a datum (ADR-0157 item 4, ADR-0193 item 2).

The window has "Move", a pad of three offsets and the translate gizmo, which send a `Translate` (ADR-0032, ADR-0038). R23 gave the
child of a held pivot "Turn", a turn handle and the pad of its angle, and took "Move" from each body that a joint holds
(ADR-0199). The window had no tool that turns a body that no joint holds, and no tool for `PlaceByConnectors`.

The record changes no file of `Design.Contracts` and no file of `Design.Core`.

## Decision

1. **The bodies of the two tools.** The turn and the snap are for a body that is not a mesh and that no joint holds, the bodies
   that have "Move" (ADR-0083 item 4, ADR-0199 item 1). The command line of such a body has "Turn", and "Snap" when a face is
   selected (item 3). The ring has them where it has room: "Turn" after "Move", and "Snap" after the other tools. On each display,
   "Snap" and then "Turn" leave a ring with no room first, before "Rename" (ADR-0119 item 2): the ring with them must keep the
   inner radius of the ring without them, and its segments must stay in the span of four segments. So a small ring and the
   portrait ring of a phone keep the tools and the layout that they had before this record, and only the command line has the two
   tools there (the answer "Ring if room" of the owner of 2026-11-29). The child of a held pivot keeps the "Turn" of its joint
   (ADR-0199 item 2), and the child of another joint has no tool of a place.
2. **The pad "Turn" of a body.** A tap on "Turn" opens a pad of one field "angle" in degrees, which starts at 0. Its title names the
   axis, for example "Turn about z": the axis x, y or z of the Document nearest to the direction of the view, that is, the part of
   the forward direction of the camera with the largest size. The axis of the pad is the axis when the pad opens.
   - The turn is about the line of that axis through the centre of the box of the body, the point of the translate gizmo, so the
     body stays in its place on the screen. A positive angle turns the body counterclockwise about the positive direction of the
     axis.
   - An apply sends one `PlaceBody` with the new placement: for the turn T and the centre c, the new quaternion is the product T R
     with the length 1, and the new offset is T·(t − c) + c (ADR-0191 item 1). The window is presentation (ADR-0007), so it uses an
     angle; the command records the seven numbers only (`CLAUDE.md`, determinism rule 2).
   - A whole number of quarter turns gives exact numbers for the half angle: 1, 0, -1 and the square root of one half. Each other
     angle gives `Math.Cos` and `Math.Sin` of the half angle.
   - The pad gives a change, not a value: the apply turns the body from its placement at the time of the apply. So a change of the
     body by an agent or an undo while the pad is open is not lost. A whole number of turns, an angle that is not finite and a hidden
     body send nothing.
3. **"Snap" and its arm.** The command line of the body, and the ring when it has room (item 1), have "Snap" when a face of the body
   is selected (ADR-0075 item 2). A tap on "Snap" arms the next tap of the mode Scene with the body, its selected face and its placement now, and the line of
   the document says "Tap a face of the other body." The key Escape ends the arm and sends nothing. With no selected face, the line
   says "Select a face of the body first."
4. **The tap of the snap.** The tap ends the arm. It sends nothing, with a message, in these conditions:
   - an agent or an undo changed the armed body since the arm: the body is not live, it is not the selection, its selected face is
     not the armed face, or its placement is not the armed placement ("The snap stopped: the body changed.");
   - the tap is on no body or on the armed body ("Tap a face of another body.");
   - `GetFaceAt` names no face under the tap ("This part of the body has no face name. Tap a different face.").

   Else the tap sends one `PlaceByConnectors`: the face under the tap is the connector of the parent, and the armed face is the
   connector of the child. The engine refuses a held child with `E-JOINT-PLACED` and a loop with `E-JOINT-LOOP` (ADR-0194 item 4),
   and the line shows the refusal. The body keeps its handle, so the selection stays.
5. **Out of scope.** A handle that turns a body that no joint holds: one handle shows at a time, and the translate gizmo shows on
   such a body. A datum as a connector of the snap, a preview of the snap, a snap that adds a joint, and the turn of a mesh body.

## Alternatives considered

- **"Turn" and "Snap" always on the ring (answer C).** On a small window and on a phone the ring then grows and covers the rows and
  the windows, and the rules of ADR-0119 and ADR-0122 for a small ring change.
- **"Turn" and "Snap" in the command line only (answer B).** The ring does not change, but a person does not find the tools.
- **A turn handle with three rings on a body that no joint holds.** The gizmo of the move shows on that body, and the intent layer
  of `Client.Core` has one handle at a time; the task changes the window only.
- **A pad with three angles x, y and z.** The order of three turns is not visible to a person, and two orders give two places.
- **A turn about the origin of the Document.** A body far from the origin leaves the view.
- **A pad that sets the angle of the body.** A body has no angle, only a quaternion, and a pad that shows an angle from a
  quaternion shows one of many angles.
- **A snap with two taps, the face of the child and then the face of the parent.** The selected face is already the tap of the
  child, and the path line shows it.
- **A snap that records a fixed joint (`AddJoint`).** The row asks for a place, and `PlaceByConnectors` is the command of a place
  (ADR-0194, the answer Q6 A).
- **`Rotate`.** It consumes the body and makes a new body (ADR-0191 item 6).

## Consequences

**Good:** a person turns a body by a whole number of degrees about an axis that they see, and puts a body on the face of another
body with two taps and no number. The log gets one `PlaceBody` or one `PlaceByConnectors`, with no angle.

**Bad:**
- On the portrait ring of a phone and on a small landscape ring, "Turn" and "Snap" are only in the command line.
- No person saw the window. The tests check the labels of the ring and of the command line, the pad, the actions, the arm, and
  the commands against the engine; the owner checks the window himself.
- The axis follows the view. A view at the same angle to two axes takes the first of x, y and z, and the title of the pad is the
  only sign of the axis; no picture of the axis shows.
- The number of the pad is the change of the turn, not the angle of the body, so a second "Turn" starts at 0 again.
- The snap has no preview, and the child goes to the parent in one step; an undo takes it back.
- A mesh body has no turn and no snap, though `PlaceBody` accepts a mesh body (ADR-0191 item 4).
- The pad drops a decimal comma, as each pad of the window does (finding V245 of the review of 2026-11-29).

## History

- 2026-11-29 · TASK-0503 · Accepted. The owner told the window lane to start R27; each choice takes the recommended option. The
  owner answered "Ring if room" for the place of the two tools on the ring (item 1).
- 2026-12-05 · TASK-0520 · Amended by ADR-0212: a mesh body that no joint holds gets "Turn", "Snap" with no selected face and
  "Joint" (items 1 and 5).
- 2026-12-13 · TASK-0551 · The code of this decision for the actions and the armed taps of the window moves from
  `SessionScreen.cs` to `WindowDispatch.cs` (ADR-0238), and the affects field names the new file. No decision changes.
- 2026-12-18 · TASK-0577 · Amended by ADR-0261 item 1: "Snap" and "Turn" that leave a small ring come back when the ring turns.
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
