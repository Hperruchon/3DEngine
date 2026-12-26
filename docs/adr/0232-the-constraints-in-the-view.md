---
id: 0232
title: The constraints in the view - a tree of the joints, a mark of each kind, the free motions of a selected body, and a switch
status: Amended
topic: Window, assembly, contracts
date: 2026-12-11
supersedes: []
superseded-by: []
amends: ['0138', '0174', '0193', '0228']
amended-by: ['0235', '0240']
affects:
  - Design.Contracts/Joints/JointRecord.cs
  - Design.Core/CommandBus.cs
  - Design.Core/Commands/AddJointCommandHandler.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Client.App/SessionJoints.cs
  - Client.App/ConstraintTree.cs
  - Client.App/ConstraintMarks.cs
  - Client.App/SessionScreen.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/Window/AssemblyMarks.cs
  - Client.App/Window/PartsList.cs
  - Client.App/Ui/WindowUi.Panel.cs
  - Client.App/Ui/WindowUi.Views.cs
  - Client.App.Tests/ConstraintViewTests.cs
  - Design.Core/HistoryKinds/JointKind.cs
enforced-by: Client.App.Tests/ConstraintViewTests.cs
notes: R38a. ADR-0213 item 13, the review of the owner on the PC (items 1 and 2) and G12 item 4 A of 2026-12-06 give the row; the owner took the recommended option of four questions on 2026-12-11.
---

# ADR-0232 — The constraints in the view - a tree of the joints, a mark of each kind, the free motions of a selected body, and a switch

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0213 item 13 asks that a person sees which body a constraint holds, with no selection: a body that only rests on another
body must look different from a body that a constraint holds. The view draws a mark of the kind of each constraint on the
connector of its child and outlines its parent connector; a body that no constraint holds has no mark; a selected body shows
its free motions as arrows; a switch of the view hides the marks. The marks are presentation. Row R38 also asks that the
structure view lists the constraints: each child under its parent, the kind with the words "as placed" for a joint at the
current place (ADR-0228), and the free motions of the body. Before this ADR the structure view was a flat list (ADR-0174 item
3), and the record of a joint could not tell a joint as placed from a joint whose child connector is numbers (ADR-0209): each
has a child connector with no face and no datum.

On 2026-12-11 the owner took the recommended option of four questions:

- **Q1 A:** row R38 with R40 becomes three tasks: R38a (the tree, the marks, the arrows and the switch), R38c ("Fix here" and
  "Face on face" on the ring), and R40 (the kind of each dimension). Each has its own ADR.
- **Q2 A:** the record of a joint gets the field `AsPlaced`.
- **Q3 A:** the marks are a symbol of each kind and an outline of the parent face, as item 4 gives them.
- **Q4 A:** R38c gives the two shortcuts on the ring. This ADR does not decide them.

## Decision

1. **The record (Q2 A, amends ADR-0193 item 1 and ADR-0228 item 1).** `JointRecord` gets `AsPlaced`, true for a joint that
   `AddJoint` made with the option `asPlaced`. It is false by default and not written when false, so each earlier record keeps
   its bytes; a log replays to the same records, because the option is in the entry of `AddJoint`. The events `joint.created`
   and `joint.changed` carry `asPlaced`.
2. **The tree (amends ADR-0174 item 3).** The body rows of the structure view follow the tree of the joints: a body comes under
   the body that holds it, with one step of indent (the size of the font) for each level, and the roots keep the order of the
   bodies. A joint holds its child when it is tight and its parent is live, as `JointTree.HolderOf` gives it, so a loose joint
   holds nothing. The key of a row and the tap on it do not change.
3. **The words of a constraint.** After the name of a held body, in the quiet colour: its kind, ", as placed" for a joint as
   placed, and its free motions from the joints on its path to its root, as `GetFreeMotions` counts them (ADR-0231 item 6): "no
   free motion", or the count of the moves and of the turns, as "2 moves, 1 turn". A body that no joint holds has no words.
4. **The marks (Q3 A).** For each visible body that a joint holds, the view draws a symbol of the kind at the connector of the
   child: a filled square for `fixed`, a filled circle for `pivot`, a double arrow along the normal for `slider`, and a flat
   square in the plane of the face for `planar`. The symbol of a joint as placed is hollow. The parent connector gets a thin
   outline of its face (the outline of `GetFaces`), or three short axes for a frame of a datum or of numbers. A selected body
   gets an arrow for each of its free motions (`GetFreeMotions`): a line with a head at each end for a move, and three quarters
   of a circle with a head for a turn. A body that no joint holds has no mark. The host reads the outlines and the free motions
   off the frame thread, one time for each version of the bodies and of the joints, as the check of the overlaps does
   (ADR-0229 item 3). The marks are presentation (ADR-0007): they never enter the Document, a command or the log.
5. **The switch (amends ADR-0138).** The views net gets the switch "Constraints", in a fifth row at the left of a portrait net
   and in a fifth column at the right of "Lines" in a landscape net, whose height is short on a phone. It has the colour of a
   tool in use while it is on, and a tap changes it and closes the net, as "Lines" does. It is on at the start, so the marks
   show as soon as the Document has a joint. It hides the marks and the arrows, and not the tree.

## Alternatives considered

- **"As placed" from the connector in the window.** A child connector with no face and no datum would say "as placed", and so
  would a joint of a mesh body from numbers.
- **One mark for each kind of a constraint.** A dot of one colour with the kind beside it gives more text on the model, and a
  person must read it to tell a fixed joint from a joint that moves.
- **The switch on the ring of the part.** The ring holds the tools of the part. The views net holds what the view shows, as
  "Lines" and "Dimensions".
- **A fifth row in each net.** On a landscape phone of 360 pixels the net reached the path line.

## Consequences

**Good:** a person tells a board that a constraint holds from a board that only rests on another, by a look at the view, and
reads the tree of the joints in the structure view. An agent reads "as placed" in the record.

**Bad:** each version of the bodies and of the joints costs one `GetFreeMotions` and one `GetFaces` for each parent body. The
marks of many joints can cover small bodies until the person turns them off.

## History

- 2026-12-11 · TASK-0544 · Accepted: the answers Q1 A to Q4 A of the owner of 2026-12-11. Amends ADR-0138, ADR-0174 item 3,
  ADR-0193 item 1 and ADR-0228 item 1.
- 2026-12-12 · TASK-0547 · Amended by ADR-0235 item 9: a group of bodies is a row of the tree with its members under it.
- 2026-12-14 · TASK-0553 · ADR-0240 amends item 4: the marks are read again after a change of a shape, a place or a joint
  (V242).
- 2026-12-25 · TASK-0657 · No change of a decision. The code moved from the command bus to `Design.Core/HistoryKinds`, so `affects` names it.
- 2026-12-26 · TASK-0681 · No decision changes. The marks and the tree are in `Client.App/Window`, so `affects` names their files.
