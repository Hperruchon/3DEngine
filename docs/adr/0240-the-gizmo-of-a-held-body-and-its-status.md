---
id: 0240
title: The gizmo of a held body and its status
status: Amended
topic: Assembly, window
date: 2026-12-14
supersedes: []
superseded-by: []
amends: ['0038', '0199', '0229', '0232', '0237']
amended-by: ['0241', '0601']
affects:
  - Client.Core/Gizmo/TranslateGizmo.cs
  - Client.Core/Input/Intents.cs
  - Client.App/JointGizmo.cs
  - Client.App/ConstraintCard.cs
  - Client.App/ShapeChanges.cs
  - Client.App/TurnHandle.cs
  - Client.App/SessionScreen.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App/Ui/WindowUi.Ring.cs
  - Design.Core/Commands/PlanarForms.cs
  - Design.Core/Queries/GetFreeMotionsQuery.cs
  - Design.Core/Queries/GetFreeMotionsQueryHandler.cs
  - docs/guides/agent-loop.md
  - Design.Tests/Commands/SeveralParentsTests.cs
  - Client.App.Tests/JointGizmoTests.cs
  - Client.App.Tests/JointTurnTests.cs
  - Client.App.Tests/ConstraintViewTests.cs
  - Client.App/Window/JointControls.cs
  - Client.App/Window/WindowAction.cs
enforced-by: Client.App.Tests/JointGizmoTests.cs
notes: R38b1. ADR-0213 item 4. The owner chose the drag of the body itself and the gizmo with locked axes, the unit rule, the card from the ring, the drag of a selected body only, and two tasks on 2026-12-14.
---

# ADR-0240 — The gizmo of a held body and its status

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R38b of the roadmap asks for a drag of a body along its free motions with `SetJointValue`, and the status of P11d2 on request:
each body free, partly fixed or fixed, and each constraint that fails, with its numbers (ADR-0213 item 4). Before this decision only
the child of a pivot had a drag, the turn handle of R23 (ADR-0199 item 3). A slider had no handle and no pad, because the pads of
the window are in the unit of the Document and `JointValue.Distance` is in millimetres (ADR-0199 item 7). `GetFreeMotions` gave the
state of each parent joint, but not how far a joint that fails is from its test (ADR-0237 item 4).

On 2026-12-14 the owner said "Start R38b" and answered these questions:

- **The drag.** The owner refused the first three options (a drag of the arrows of R38a, one handle for each kind, pads only) and
  chose two of the next three: "Drag the body itself" and "Gizmo with locked axes". The third, "Step buttons", was not chosen.
- **The unit.** "Show unit, send mm": a drag shows the unit of the Document, and `SetJointValue` records millimetres.
- **The status.** "Card from the ring": "Status" on the ring and in the command line opens a card with the state of the body and
  each parent constraint; a constraint that fails shows how far its face is and the angle between the faces.
- **The press on a body.** "Selected body only": a press on a held body that is selected moves it, and each other press orbits.
- **The split.** "Two tasks": R38b1 is the card, the gizmo with locked axes and the unit rule; R38b2 is the drag of the body itself,
  which uses the projection of the gizmo.

This decision is R38b1.

## Decision

1. **The gizmo of a held body (amends ADR-0038 item 7 and ADR-0199 item 1).** The selected body that a joint holds gets the joint
   gizmo where the turn handle shows (ADR-0199 item 3): the body is visible, the mode is `Scene`, and no pad, home screen or paper of
   the lines shows. A mesh body gets it too, because `SetJointValue` moves a mesh body and a `Translate` does not. The gizmo has the
   three arrows and the three squares of the translate gizmo in the frame of the free moves of the joint that holds the body
   (`TurnHandle.HolderOf`), from the free motions of the body (`GetFreeMotions`). Only the moves of that joint count, because
   `SetJointValue` of that joint moves the body:
   - with no free move, the axes are U, V and the normal of the parent connector of the joint, with the placement of its parent;
   - with one move, the first arrow goes along it, and the second arrow goes along the part of the normal across it, or of U when
     the move goes along the normal;
   - with two moves, the first two arrows go along them;
   - the third arrow completes the frame at right angles.
   The origin is the point of the free motions, or the origin of the parent connector with no motion. Before the first read of the
   free motions, each arrow is locked. A body that no joint holds keeps the translate gizmo.
2. **The locked handles.** A handle that a free move takes is free: the first arrow with one move; the first two arrows and the
   square between them with two. Each other arrow is locked: it is grey (`TranslateGizmo.Locked`) and takes no press, so a press on
   it orbits. A locked square does not show. So a fixed joint shows three grey arrows, a slider one free arrow along its normal, and
   a planar joint two free arrows and a free square in its face.
3. **The ring of a turn (amends ADR-0199 item 3).** A pivot keeps its turn handle. A planar joint whose turn is free gets the same
   ring, about the normal of its parent connector through the point that its value gives, about which `JointTree.Child` turns its
   child; it has no limits, so it has no arc and no travel. The press on the ring has its own handle, `GizmoHandle.Turn`. A free
   handle of the gizmo wins over the ring.
4. **The drag of a move (amends ADR-0199 item 7).** A drag of a free arrow or of the free square projects the pointer on the axis or
   on the plane, as the translate gizmo does (ADR-0038 item 8). The value of the drag:
   - a slider takes the part of the offset along the normal of its parent connector, and a planar joint the parts along U and V;
   - each part is a whole tenth of the unit of the Document, so a drag back to its start gives the start value;
   - a distance of a slider outside its limits gives the nearer limit, with the numbers of the limit itself.
   During the drag the child and each body under it through a tight joint move by the change of the value, the gizmo moves with
   them, and the value shows beside the origin of the gizmo, as "12.5 mm" or "U 12.5 mm, V -3 mm". The end sends one `SetJointValue`:
   `Distance` for a slider, `U` and `V` for a planar joint. A cancel, a drag that ends at the start value, and a drag whose joint
   an agent or an undo changed send nothing (finding V241). The Document has one unit, the millimetre (ADR-0015 item 7), so the
   number that the window shows is the number that the command records, and the window converts nothing. For a body with several
   parent joints the value of the first joint changes, and the pass places the body (ADR-0237 item 5); the arrows go along the
   moves that the faces leave, so the drag stays in the set that they allow.
5. **The card "Status" (amends ADR-0237 item 4).** The ring and the command line of a body that a joint holds get "Status", after
   "Turn". It has no icon, so it keeps the plate of a wide label. A tap opens the card of the body, and a second tap closes it; a
   change of the selection, and a body that no joint holds, close it. The card holds:
   - the line "Status of" and the name of the body;
   - the state of the body: "free", "fixed", or "partly fixed" with the count of its moves and of its turns, as "partly fixed: 1
     move";
   - one line for each parent joint in the order of `GetFreeMotions`: the kind, the parent and the state, as "slider on Left:
     places";
   - for a planar joint that fails, how far its face is: "planar on Right: fails, -3 mm from its face, 0° off", in the colour of a
     contact.
   `ConstraintState` gets `Miss`, null for each other constraint: the distance in millimetres of the face of the child from its place
   along the normal of the parent face (negative into the parent), and the cosine and the sine of the angle between the normal of the
   child face and its target (`PlanarForms.Miss`). The engine gives no angle (`CLAUDE.md`, determinism rule 2); the card computes the
   degrees. An agent reads the same numbers. On a landscape display the card is above the status line at the right, as the list of
   the hidden bodies. On a portrait display the ring of the thumb is at the bottom, so the card is under the path line.
6. **The reads of the window (finding V242; amends ADR-0199 item 6, ADR-0229 item 3 and ADR-0232 item 4).** The read of the travel,
   the read of the marks and the check of the overlaps hold the serial section of the session. They now start again only after an
   event that can change a shape, a place or a joint (`ShapeChanges`): an event of a sheet, of a requirement or of a group does not
   count (a group sends an event of each joint that it adds or removes), and a `body.changed` counts only when a part other than its
   name and its visibility changed. Each other event counts, so a new kind of event starts the reads again. The lines of a flat view
   keep their own count, because a hide changes them.
7. **Out of scope.** The drag of the body itself is R38b2. The step buttons were not chosen. A turn that the faces of several
   planar parents leave goes about the normal of the first face (ADR-0237 item 4); its ring is the ring of the first joint.

## Consequences

- A person moves a slider and a planar joint with the mouse or a finger, and sees which motions are locked.
- The status and its numbers are on request, so the view keeps its marks only (ADR-0232).
- A hide, a rename, a sheet, a requirement and a group no longer start a check that a command of the window waits for. A read can
  still hold the session while it runs, so V242 is fixed in part.
- The new choices of the host are functions of `JointGizmo` and `ConstraintCard` that a test drives (finding V246). The host keeps
  one call for each of them, with no test of its own.

## Alternatives considered

- **Drag the arrows of R38a, one handle for each kind, or pads only.** The owner refused them on 2026-12-14.
- **The gizmo in the axes of the Document, with the free arrows only.** A slider along a tilted normal then has no free arrow.
- **A conversion of the unit in the window.** ADR-0015 item 7 permits one unit, so a conversion has no case to serve.
- **The status in the rows of the tree.** The owner chose the card. The tree keeps its counts (ADR-0237 item 4).
- **A token that a new command cancels, for V242.** It needs a change of `DocumentSession`, which this task does not change.

## History

- 2026-12-14 · TASK-0553 · Accepted.
- 2026-12-14 · TASK-0554 · ADR-0241 amends items 1, 4 and 7: a press on the selected held body moves it along its free moves,
  through the point under the press.
- 2026-12-25 · TASK-1202 · ADR-0601 amends item 5: "Status" opens the answer card, near the body or docked. `WindowUi.Card.cs` is gone.
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
