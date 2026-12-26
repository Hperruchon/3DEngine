---
id: 0825
title: The sheet of an electric part has its shape, and one undo group makes its body
status: Done
phase: S5.11
opened: 2026-12-26
depends-on: [0824, 1634]
governed-by: [0197, 0220, 0289, 0290, 0409, 0604, 0614, 0812, 0824]
writes:
  create:
    - tasks/TASK-0825-the-body-of-an-electric-part.md
    - docs/adr/0409-the-body-of-an-electric-part.md
    - Design.Core/Queries/GetComponentBodyStepsQuery.cs
    - Design.Core/Queries/GetComponentBodyStepsQueryHandler.cs
    - Design.Tests/Components/ComponentBodyTests.cs
  modify:
    - tasks/TASK-0825-the-body-of-an-electric-part.md
    - Design.Core/Data/ComponentParts.cs
    - Design.Core/Data/SheetParts.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Tests/Components/ComponentSheetTests.cs
    - Design.Tests/Components/LibraryPartsTests.cs
    - Design.Tests/Components/SecondReading/numbers.json
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - Design.Values/Library/component/*.json
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0812-the-electric-part-and-its-sheet.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Electric/**
---

# TASK-0825 — The sheet of an electric part has its shape, and one undo group makes its body

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S5.11 of `docs/design/order.md` (EL-12 of `docs/design/sheets/electronique.md`). An electric part can have a body, but its sheet has no shape. A person must
thus draw each battery by hand, and the print export writes this body as a part to print.

## Goal

The app gives the body of an electric part from its sheet, in one step of undo. The print export never holds this body. A real shape can take its place, and
the pins and the wires stay.

## Scope (in)

- The list `shape` of a sheet: boxes, cylinders and holes.
- The query `GetComponentBodySteps`, which gives the commands of one undo group.
- The sizes of the parts of the library, when the maker prints them and two agents read the same numbers.

## Scope (out)

- The place of a plug and its room: S5.12. The button in the window: S5.8. The role `bought`: B11.4.

## Acceptance criteria

- [x] The steps of a sheet with a shape make one body with the role `context`, and one Undo removes it.
- [x] The print export has no electric part.
- [x] The electric part follows its body, and a real shape replaces it with each wire in its place.
- [x] A sheet with a wrong shape is refused with the line and the reason.

## Progress

- 2026-12-26: The row is open. Two agents read the sizes in the documents of the makers, each one alone.
- 2026-12-26: The two readers agree on the outside size of eight parts. The Pico H, the board TB6612 and the switch D2F have no printed height that two readers found, so they have no shape.
- 2026-12-26: The gate that no query changes the project needs a `componentId` in its scene, so its file is in the write set. No other open branch changes it.
- 2026-12-26: `main` at v0.777 is in the branch. One conflict in `docs/adr/README.md`: the two lists of lines stay.

## Outcome

Status: Done · the commit that closes this task · v0.778

## Method

- Mechanical: the tests of the shape and of the steps, the test that compares the two readings, and the quick check.
- Judgement: which printed size is the outside block. For the three STS3215 it is the drawing (45.23 x 24.73 x 36.5), because the table (45.2 x 24.7 x 35) leaves out the spline and the boss.
- Weakest: the size of the drawing of the STS3215 was read by the two readers, and the reviewer could not display it.
- Planted faults: six, before ADR-0824 changed the limit to two. The first one, a cylinder in the wrong direction, passed: the shape of the test was too weak. It is corrected, and the test now fails.

Self-review: another agent read the row one time and accepts ADR-0409. It found that `AddComponent` with a body leaves this body as a part to print, and that a replaced body can still
be printed. The guide, the decision and the French page now say it. It also asked for a word on the mass, on a hole that misses the part and on the second reader of the battery: each one is written.
