---
id: 0199
title: A joint in the window, a turn handle on a pivot, the pad of the angle, and the first contact of the travel on the arc of the limits
status: Amended
topic: Rendering, clients, assembly
date: 2026-11-28
supersedes: []
superseded-by: []
amends: ['0038']
amended-by: ['0240', '0241']
affects:
  - Client.App/SessionJoints.cs
  - Client.App/TurnHandle.cs
  - Client.App/SessionScreen.cs
  - Client.App/WindowDispatch.cs
  - Client.App/SceneRenderer.cs
  - Client.App/SessionBodies.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App/Ui/WindowUi.Ring.cs
  - Client.App/Window/WindowAction.cs
  - Client.App.Tests/JointTurnTests.cs
  - Client.App.Tests/JointTurnImageTests.cs
  - Client.App/Window/JointControls.cs
enforced-by: Client.App.Tests/JointTurnTests.cs
notes: Phase R23, TASK-0497. The standing order of the owner of 2026-11-28 answers the choices of this ADR with the recommended option; no change of Design.Contracts or of Design.Core.
---

# ADR-0199 — A joint in the window, a turn handle on a pivot, the pad of the angle, and the first contact of the travel on the arc of the limits

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R23 asks for a joint in the window: a rotation handle on a pivot, a pad for the angle, and the contact and the envelope of the
checks in the view. The row was written before the joints, and it says "one `Rotate` at the end of a drag" (ADR-0126 item 3). Since
P11.0 a move is a placement (ADR-0191), and a pivot takes its value as a cosine and a sine with `SetJointValue` (ADR-0193 item 4), so
the log holds no angle (`CLAUDE.md`, determinism rule 2). P11b gave the states tight and loose (ADR-0194), and K12a gave
`CheckTravel`, the travel of a pivot from limit to limit with its first contact (ADR-0195). The envelope is row K13, which is not
done.

The window had no joint. It showed "Move" and the translate gizmo (ADR-0038) on each body that is not a mesh. A `Translate` consumes
its body and makes a new body with no joint (ADR-0193, "Bad"; R-0083), and the engine refuses a `PlaceBody` of the child of a tight
joint (`E-JOINT-PLACED`).

The standing order of the owner of 2026-11-28 answers the choices below with the recommended option. The record changes no file of
`Design.Contracts` and no file of `Design.Core`.

## Decision

1. **The joints in the window, and no move for a held body.** `SessionJoints` holds the joints of the Document from one read and
   from the events `joint.created`, `joint.changed` and `joint.removed`, which carry the whole record (ADR-0193 item 6), as
   `SessionSheets` holds the sheets. A joint holds its child when the joint is tight and its parent is live (ADR-0194 item 2). The
   ring and the command line of a held body have no "Move", and the translate gizmo does not show on it (amends ADR-0038 item 7). A
   body that a loose joint keeps, or a body that no joint holds, keeps "Move" and the gizmo.
2. **"Turn" and the pad of the angle.** The ring and the command line of the child of a held pivot have "Turn" in the place of
   "Move". The segment shows the angle now in degrees, as "30°". A tap opens the pad "Turn" with the field "angle" in degrees (the
   unit "°"), which starts with the angle now. An apply sends one `SetJointValue` with the cosine and the sine of the angle (item
   4). The engine refuses a value outside the limits with `E-JOINT-LIMIT`, and the pad keeps the text with the reason. The child of
   a fixed joint and of a slider has no tool of the joint (item 7).
3. **The turn handle.** The turn handle of the child of a held pivot takes the place of the translate gizmo, under the conditions of
   the gizmo: the body is visible, the mode is `Scene`, no pad is open, the home screen and the paper of the lines do not show. The
   handle is in the plane of the parent connector, with the placement of the parent body, and its axis is the normal of that
   connector (ADR-0193 items 2 and 3). It has:
   - a thin circle of 80 points of radius at the depth of the pivot, drawn as straight parts of 5 degrees;
   - for a joint with limits, the arc of the limits, wider, counterclockwise from the lower limit to the upper limit (ADR-0193 item
     5);
   - a line from the pivot to a knob at the value; the value (c, s) puts the knob in the direction c U + s V of the connector.
   A press within 14 points of the knob or within 8 points of the circle starts a drag. The drag uses the intent layer of the gizmo
   (ADR-0038 item 5); the handle of that intent is not read, because one handle shows at a time.
4. **The value of a drag and of the pad.** The window is presentation (ADR-0007), so it uses an angle; the command records the
   cosine and the sine only (`CLAUDE.md`, determinism rule 2).
   - The start of a drag keeps the direction of the press on the plane of the turn and the value of the joint. Each motion turns
     that value by the turn from the direction of the press to the direction of the pointer, a product of the two directions as
     complex numbers, to a whole degree.
   - An angle outside the limits gives the nearer limit, with the numbers of the limit itself, so the exact check of the limits
     (ADR-0193 item 5) takes it. An angle within 1e-9 degrees of a limit gives that limit too.
   - A whole number of quarter turns gives the exact numbers 1, 0 and -1, so 90 degrees gives (0, 1); each other angle gives
     `Math.Cos` and `Math.Sin` of the angle.
   - The end sends one `SetJointValue` when the value differs from the value of the joint. A cancel, a drag that ends at its start
     value, and a drag whose joint an agent or an undo changed send nothing. A ray parallel to the plane keeps the last value, as the
     gizmo keeps its last offset (ADR-0038 item 8). During a drag the angle shows beside the knob.
5. **The preview of a drag.** During a drag the drawing of the child and of each body under it through a tight joint turns about the
   axis by the turn from the value of the joint to the value of the drag, as the engine places them (ADR-0193 items 3 and 6). The
   quaternion of the turn comes from the formula of the half angle of `JointTree.Turn`, with no angle. The engine does not change;
   the end of the drag gives each drawing back before the command. The boxes of the bodies do not move during the drag, so the
   dimensions stay at rest until the command.
6. **The travel in the view.** For a pivot with limits, the window reads `CheckTravel` off the frame thread, one time for each
   version of the Document and each joint; the frame does not wait. The last answer of the same joint stays until the new one comes,
   and the answer of another joint never shows. On the arc of the limits:
   - a free travel colours the whole arc in the colour of the state "correct" (ADR-0108 item 5);
   - a first contact colours the arc up to the contact in that colour and the rest in the colour of a contact (#ff6b6b), with a mark
     at the contact; the knob has the colour of a contact when the value is after the contact;
   - a note under the circle says "Free from limit to limit"; "A touches B at" with the names of the two bodies and the angle of
     the contact; "Checking the travel" before the first answer; or "Travel not checked: " and the code of a refusal, for example
     `E-CHECK-WORK-LIMIT`.
   A joint with no limits has no travel (ADR-0195 item 1), so it has no arc and no note.
7. **Out of scope.** The envelope waits for K13; it goes on the same view when K13 gives its query. A slider has no handle and no
   pad: `JointValue.Distance` is in millimetres, and the pads of the window are in the unit of the Document, so its pad needs a
   rule for the unit. A tool that sets the state tight or loose, or that adds a joint, is not in R23.

## Alternatives considered

- **One `Rotate` at the end of a drag (the row, ADR-0126 item 3).** ADR-0191 and ADR-0193 replaced it: a `Rotate` consumes the body
  and leaves the joint.
- **No snap to a whole degree.** A drag then gives fifteen digits, and the segment, the pad and the log show a number that the
  person did not choose.
- **A snap of 5 or 15 degrees.** It is too coarse for a mechanism, and a touch screen has no modifier key to change it.
- **A drag that stops at the limit it passed.** It needs the history of the drag; the nearer limit gives the same answer for the
  same pointer, as the gizmo does.
- **`CheckTravel` with the value of the drag at each frame.** The travel goes from limit to limit, so the value of the drag does not
  change it, and one travel of the lamp case can take seconds (P0.202).
- **A new handle in the intent layer of `Client.Core`.** The task changes the window only, and one handle shows at a time.

## Consequences

**Good:** a person turns a pivot by a drag or by the pad, sees the bodies turn before the command, and sees where the travel of the
joint meets another body. The log gets one `SetJointValue` for each drag, with no angle.

**Bad:**
- No person saw the window: the tests render the preview off screen and check the places and the items of the handle, and the owner
  checks the window himself.
- A drag past the middle of the arc outside the limits jumps from one limit to the other.
- Each new version of the Document starts a new travel, also a `SetJointValue` of the same joint, whose travel does not change.
- When the plane of the turn is seen edge on, the circle is a line, and a drag keeps its last value.
- During a drag the outline of a selected face and the values on the edges of an extrude stay at rest; they follow the drag of
  the translate gizmo only.
- A loose child keeps "Move", which sends a `Translate`; the `Translate` consumes the child and leaves the joint (R-0083).
- The command line and the ring give "Cut with" to a held body as before; a `Subtract` consumes it too (R-0083).

## History

- 2026-11-28 · TASK-0497 · Accepted under the standing order of the owner of 2026-11-28. Amends ADR-0038 item 7.
- 2026-11-29 · TASK-0502 · Findings V241, V243 and V244 of the codebase review of 2026-11-29: the end of a drag sends nothing
  when the record of the joint is not the record at the start of the drag (item 4); a turn of the drag that rounds to no whole
  degree keeps the start value (item 4); and a first contact within `LimitDegrees` below the lower limit is the lower limit on
  the arc.
- 2026-12-13 · TASK-0551 · The code of this decision for the actions and the armed taps of the window moves from
  `SessionScreen.cs` to `WindowDispatch.cs` (ADR-0238), and the affects field names the new file. No decision changes.
- 2026-12-14 · TASK-0553 · ADR-0240 amends item 1 (the joint gizmo on a held body), item 3 (the ring of a planar joint, and the
  handle Turn), item 6 (the travel is read again after a change of a shape, a place or a joint, V242) and item 7 (a slider and a
  planar joint get a drag, in millimetres).
- 2026-12-14 · TASK-0554 · ADR-0241 amends item 3: a press on the selected body of a pivot turns it as the ring does.
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
