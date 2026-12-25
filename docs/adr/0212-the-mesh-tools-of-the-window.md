---
id: 0212
title: The mesh tools of the window - Turn, Snap on the tapped triangle and a Joint tool from three taps on each rim
status: Amended
topic: Window, assembly
date: 2026-12-05
supersedes: []
superseded-by: []
amends: ['0202']
amended-by: ['0228', '0233']
affects:
  - Client.Core/Picking/Picker.cs
  - Client.App/MeshTap.cs
  - Client.App/SnapArm.cs
  - Client.App/JointArm.cs
  - Client.App/BodyActions.cs
  - Client.App/SessionScreen.cs
  - Client.App/WindowDispatch.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App/Ui/WindowUi.Ring.cs
  - Client.App/Window/WindowAction.cs
  - Client.App/Window/PlaceControls.cs
enforced-by: Client.App.Tests/MeshToolTests.cs
notes: Phase R36, TASK-0520. The owner answered the two questions of R36 with the recommended option on 2026-12-05. Items 3, 5 and 6 hold choices of the session that the owner can change. No change of Design.Contracts or of Design.Core.
---

# ADR-0212 — The mesh tools of the window: Turn, Snap on the tapped triangle and a Joint tool from three taps on each rim

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0202 gave "Turn" and "Snap" to a body that is not a mesh and that no joint holds. Its item 5 put the turn of a mesh body out
of scope. ADR-0209 (K26) gave a connector to a mesh body: a frame from a mode, "frame" or "rim", and nine numbers in the frame of
the body. An agent can give these numbers, but a person in the window cannot: the window has no tool that picks them, and it has
no tool that adds a joint.

Row R36 of `docs/roadmap.md` asks for "Turn" and "Snap" on a mesh body that no joint holds, a pick of three points on the
triangles that sends a connector of K26, and the turn handle of R23 on a joint whose child is a mesh body. The row and the
proposal did not agree on what the pick of three points makes: the row said "sends one connector", and the proposal said "a
datum". A mesh body has no face, so "Snap" had no face to take.

The session asked two questions on 2026-12-05, and the owner took the recommended option for each one:

| Question | Answer of the owner |
| --- | --- |
| Q1 The pick of three points | A new ring tool "Joint": three taps on the rim of a hole of the child, three on the parent, then a choice of the kind (fixed, pivot or slider). It sends one `AddJoint` with two connectors of the mode "rim". No change of the contracts. |
| Q2 The face of a mesh for "Snap" | The plane of the tapped triangle. The origin is the tap point, and U goes to the first corner of the triangle: a connector of the mode "frame". The two tap points meet. No face is fitted (anti-objective 9). |

## Decision

1. **The tools of a mesh body (amends ADR-0202 items 1 and 5).** A mesh body that no joint holds gets "Turn", "Snap" and "Joint"
   on the ring and in the command line. It gets no "Move", because a `Translate` refuses a mesh body (ADR-0083 item 4). "Snap"
   shows with no selected face, because a mesh body has no face to select. On a ring with no room, "Joint", then "Snap", then
   "Turn" leave the ring first, as the rule of ADR-0202 item 1 says; the command line keeps them. A body that a joint holds keeps
   the tools of ADR-0199.
2. **"Turn" of a mesh body.** It is the pad of ADR-0202 item 2 with no change: one `PlaceBody` about the centre of the box of
   the body. `PlaceBody` takes a mesh body (ADR-0191 item 4).
3. **The connector of a tap on a mesh (Q2 A).** A tap on a mesh body gives a connector of the mode "frame" (ADR-0209 item 3):
   - the first point is the tap point;
   - the second point is the normal of the tapped triangle, turned to the eye, so it points out of the side that the person sees;
   - the third point is the first corner of the triangle, in the order of the vertices of its tessellation.

   The three are in the frame of the body: the window applies the inverse of the placement of the body to the point of the scene,
   with `+ - * /` and sqrt only. A tap on the first corner gives no direction U, and the engine refuses it with
   `E-JOINT-CONNECTOR-INVALID`; the line shows the refusal.
4. **"Snap" with a mesh.**
   - The child is a mesh body: a tap on "Snap" arms a first tap on the child itself ("Tap the place of this body that meets
     the other body."). That tap gives the connector of the child (item 3), and the line says "Tap the other body.". A tap on
     another body ends the arm and sends nothing.
   - The parent is a mesh body: the tap on the parent gives the connector of the parent (item 3), in place of `GetFaceAt`.
   - The tap on the parent sends one `PlaceByConnectors`, as ADR-0202 item 4 says. The two tap points meet, and the two
     visible sides face each other.

   A child with a selected face and a mesh parent, and a mesh child and a parent with faces, both work. The refusals of
   ADR-0202 item 4 apply with no change.
5. **The tool "Joint" (Q1 A).** "Joint" arms six taps of the mode Scene, and the line of the document gives the next step:
   - taps 1 to 3 are on the rim of a hole of the selected body, the child; a tap on another body or on no body ends the arm;
   - taps 4 to 6 are on the rim of a hole of one other mesh body, the parent; a tap on the child, on a body that is not a mesh,
     or on a second parent body ends the arm;
   - then the ring of the child and the command line show "Fixed", "Pivot" and "Slider". A tap on one sends one `AddJoint` of
     that kind with two connectors of the mode "rim" (ADR-0209 item 3). A pivot starts at the angle 0 (cosine 1, sine 0) and a
     slider at the distance 0, with no limits.

   Each tap point goes into the frame of its body at the time of the tap (item 3). The key Escape ends the arm at each step, and
   a tap of the scene after the sixth tap ends it too. Each end sends nothing.
6. **The direction of a rim.** The order of the three points gives the normal of a rim by the right-hand rule (ADR-0209 item 4),
   and the joint puts the two normals opposite. A person does not see that order. So the window puts the points of each rim in
   the order whose normal points to the eye: when the normal of the order of the taps points away from the sum of the three
   directions to the eye (each ray of a tap, reversed, in the frame of the body), the window exchanges the second and the third
   point. The two visible sides then face each other, as for "Snap". The normals of the tapped triangles do not give the side: a
   tap on the wall of a hole has a normal at a right angle to the rim. A pin that goes through a hole needs the other side; an undo and three taps
   from that side give it.
7. **The turn handle on a mesh child.** The turn handle of ADR-0199 reads the frame of the parent connector in the joint record,
   and a mesh connector has that frame. So the handle, the pad "Turn" of a pivot and the travel work on a mesh child with no
   change; a test proves it.

## Alternatives considered

- **The pick of three points makes a datum.** A mesh body takes no datum (ADR-0083 item 4, ADR-0209 item 6).
- **A face fitted to the triangles near the tap.** Anti-objective 9 forbids it, and the fit has a tolerance that the person
  does not see.
- **The rim points in the order of the taps.** The person must then know the right-hand rule, and two rims that are tapped in
  the same turn give a child turned over.
- **The kind before the taps.** The person then chooses before they see the result of the taps; the owner chose the kind
  after the taps.
- **A rim tool for a body with faces.** The engine refuses the mode "rim" on a body that is not a mesh (ADR-0209 item 2).

## Consequences

**Good:** a person turns a mesh body, puts it on another body with two or three taps, and joins two mesh parts at their holes
with six taps and one choice. The log gets one `PlaceBody`, one `PlaceByConnectors` or one `AddJoint`, with no angle.

**Bad:**
- No person saw the window. The tests check the labels, the arms, the connectors and the commands against the engine; the owner
  checks the window.
- A tap point is where the ray meets the triangle, so the rim points are as good as the taps of the person. The engine does not
  check that they are on a circle.
- The parent of "Joint" must be a mesh body. A joint from a mesh child to a body with faces needs an agent.
- The first corner of a triangle depends on the tessellation, so the zero of the angle of "Snap" on a mesh is not visible.
- An arm of "Snap" or of "Joint" does not end when the selection changes through the rows or when a sketch starts; the next tap
  of the scene ends it and selects nothing. No wrong command can come from it.

## History

- 2026-12-05 · TASK-0520 · Accepted: the two answers of the owner, the tools of a mesh body, the connector of a tap, the Joint tool
  and the direction of a rim. A review agent found that the normals of the tapped triangles gave no side for a tap on the wall of
  a hole; item 6 now takes the directions to the eye.
- 2026-12-10 · TASK-0540 · Amended by ADR-0228: items 1 and 5, each body that no joint holds gets "Joint", and a first tap on one
  other body makes a joint as placed.
- 2026-12-11 · TASK-0545 · Amended by ADR-0233 item 1: "Face on face" and then "Fix here" leave a small ring before "Joint".
- 2026-12-13 · TASK-0551 · The code of this decision for the actions and the armed taps of the window moves from
  `SessionScreen.cs` to `WindowDispatch.cs` (ADR-0238), and the affects field names the new file. No decision changes.
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
