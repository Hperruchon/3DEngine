---
id: 0544
title: The constraints in the view - a tree of the joints, a mark of each kind, the free motions of a selected body, and a switch
status: Done
phase: R38a
opened: 2026-12-11
depends-on: [0543]
governed-by: [0004, 0006, 0007, 0008, 0012, 0013, 0015, 0016, 0019, 0020, 0021, 0025, 0027, 0028, 0029, 0030, 0031, 0032, 0033, 0034, 0037, 0045, 0060, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0123, 0124, 0125, 0127, 0129, 0130, 0131, 0137, 0138, 0140, 0145, 0153, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0179, 0184, 0187, 0188, 0190, 0191, 0193, 0194, 0197, 0199, 0202, 0204, 0209, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0226, 0227, 0228, 0229, 0231, 0232]
writes:
  create:
    - tasks/TASK-0544-the-constraints-in-the-view.md
    - docs/adr/0232-the-constraints-in-the-view.md
    - 3DEngine.App/ConstraintTree.cs
    - 3DEngine.App/ConstraintMarks.cs
    - 3DEngine.App/Ui/DesktopUi.Constraints.cs
    - 3DEngine.ImageTests/ConstraintViewTests.cs
  modify:
    - tasks/TASK-0544-the-constraints-in-the-view.md
    - docs/adr/0232-the-constraints-in-the-view.md
    - docs/adr/0138-the-controls-of-the-flat-views.md
    - docs/adr/0174-the-tools-of-the-part-on-the-ring-and-a-structure-view.md
    - docs/adr/0193-the-joints-of-a-part.md
    - docs/adr/0228-a-joint-as-placed.md
    - docs/adr/README.md
    - Engine.Contracts/Joints/JointRecord.cs
    - Engine.Core/CommandBus.cs
    - Engine.Core/Commands/AddJointCommandHandler.cs
    - Engine.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - 3DEngine.App/SessionJoints.cs
    - 3DEngine.App/ConstraintTree.cs
    - 3DEngine.App/ConstraintMarks.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - 3DEngine.App/Ui/DesktopUi.Constraints.cs
    - 3DEngine.App/Ui/DesktopUi.Panel.cs
    - 3DEngine.App/Ui/DesktopUi.Views.cs
    - 3DEngine.ImageTests/ConstraintViewTests.cs
    - docs/guides/agent-loop.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
---

# TASK-0544 — The constraints in the view - a tree of the joints, a mark of each kind, the free motions of a selected body, and a switch

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R38 of `docs/roadmap.md` (ADR-0213 item 13; the review of the owner on the PC, items 1 and 2; G12 item 4 A of 2026-12-06).
On 2026-12-11 the owner split R38 with R40 into three tasks (Q1 A): this task is R38a, the constraints in the view. R38c gives
"Fix here" and "Face on face" on the ring, and R40 gives the kind of each dimension.

## Goal

A person tells a board that rests on another board from a board that a constraint holds, by a look at the view.

## Scope (in)

1. The field `AsPlaced` of the record of a joint (ADR-0232 item 1).
2. The tree of the structure view and the words of each constraint (items 2 and 3).
3. The marks of the kinds, the outline of each parent connector, and the arrows of the free motions of a selected body (item 4).
4. The switch "Constraints" of the views net (item 5).
5. ADR-0232, which amends ADR-0138, ADR-0174, ADR-0193 and ADR-0228.

## Scope (out)

- "Fix here" and "Face on face" on the ring: R38c.
- The kind of each dimension: R40.
- A drag along the free motions, and the status of several parents: R38b.
- Components and subassemblies (the decision of 2026-11-08).

## Acceptance criteria

- [x] A joint as placed has `AsPlaced` in its record and in its events; another joint keeps the bytes of its record.
- [x] The structure view puts each body under the body that holds it, with an indent, the kind, "as placed" and the free motions.
- [x] Each held body gets the symbol of its kind at its child connector, hollow for a joint as placed; the parent face gets an
      outline, a frame connector three axes; a root and a hidden body get no mark.
- [x] A selected body shows an arrow for each free motion.
- [x] The switch "Constraints" fits the net of a phone and of a desktop in each orientation, and hides the marks.
- [x] An injection for each rule makes a named test fail (19 of 19).
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 48753055914).

## Decisions

The owner decided the row (ADR-0213 item 13) and took the recommended option of four questions on 2026-12-11 (ADR-0232,
"Context"). The session chose the size of each symbol, the indent of a level, the place of the switch in a landscape net, and
the read of the scene one time for each version. The owner can change these choices.

## Method

Mechanical: the index of the ADRs, the history lines of the amended ADRs, and the test floor.
Judgement:  the form of each mark, the tree order, the words of a constraint, and the place of the switch.
Weakest:    no image test looks at the marks on a picture: the tests check the layout in pixels and the drawn flag.
Self-review: I read the whole diff before the commit. The host reads the scene off the frame thread with a key of the
versions of the bodies and of the joints, so a frame never waits. The tree and the marks use `HolderOf`, so a loose joint
and a joint whose parent is not live hold nothing, as the drag does. A landscape phone of 360 pixels had no room for a fifth
row: three layout tests found it, and the switch went to a fifth column there.

## Progress

- 2026-12-11: opened. The owner took the recommended option of four questions.
- 2026-12-11: run 48753055914 of `17a7b016` passed each of its 7 jobs in attempt 1. Done at v0.528.
