---
id: 1661
title: The way of a plug, its hole, and the heat of a closed box
status: Done
phase: S5.12
opened: 2026-12-26
depends-on: [0825]
governed-by: [0289, 0409, 0614, 0812, 0824, 0828]
writes:
  create:
    - tasks/TASK-1661-plug-access-and-heat-of-a-closed-box.md
    - docs/adr/0828-the-way-of-a-plug-and-the-air-in-a-box.md
    - Design.Core/Exact/BoxWalls.cs
    - Design.Core/Queries/CheckBoxHeatQuery.cs
    - Design.Core/Queries/CheckBoxHeatQueryHandler.cs
    - Design.Core/Queries/CheckPlugAccessQuery.cs
    - Design.Core/Queries/CheckPlugAccessQueryHandler.cs
    - Design.Core/Wiring/PlugPlace.cs
    - Design.Core/Wiring/PlugTravel.cs
    - Design.Electric/ClosedBoxHeat.cs
    - Design.Electric/RoundHole.cs
    - Design.Tests/Wiring/BoxHeatTests.cs
    - Design.Tests/Wiring/PlugAccessTests.cs
  modify:
    - tasks/TASK-1661-plug-access-and-heat-of-a-closed-box.md
    - Design.Core/Data/ComponentParts.cs
    - Design.Core/Data/SheetParts.cs
    - Design.Core/Exact/LengthTolerance.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Wiring/ElectricSheet.cs
    - Design.Core/Wiring/PowerCheck.cs
    - Design.Electric/WireHeat.cs
    - Design.Tests/Components/ComponentBodyTests.cs
    - Design.Tests/Electric/Cases/ELE-31.json
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - Design.Tests/Wiring/WiringProject.cs
    - docs/**
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Electric/Cases/ELE-29.json
    - Design.Tests/Electric/Cases/ELE-30.json
---

# TASK-1661 — The way of a plug, its hole, and the heat of a closed box

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S5.12 of `docs/design/order.md` (EL-13). Two queries say if the plug of a part can leave, if it passes in a hole, and if a closed box is too warm for PLA. ADR-0828 gives the rules.

## Scope (out)

- The window (S5.8). The space for the hand. The openings of a box.

## Acceptance criteria

- [x] Cases 29, 30 and 31 have their answers, from real bodies.
- [x] What nobody knows never gives "good".

## Progress

- 2026-12-26: The code and its tests are written. The random judges agree with the code.
- 2026-12-26: The review found one false "good" (a divided box) and three medium faults. Each one is corrected, and its input is a test.
- 2026-12-26: The second look found a pocket in a thick floor and a round part of the own body. Both are corrected and are tests. The formula of section 4.9 stays: it is too low for thick walls.
- 2026-12-26: The quick check found numbers with no unit, and the two queries were not in the test of a body with a fault. Both are corrected.
- 2026-12-26: The coordinator asked for the correction of section 4.9 and permitted the change of case 31. The high side takes the area of the space. The case keeps each old value.

## Outcome

Status: Done · the commit that closes this task · v0.790

## Method

- Mechanical: the three cases, and two judges on random boxes. One judge has intervals of numbers and no solid, and one half of its projects is turned. The other one adds the heat of each side.
- Planted faults: two. A way that is too short, and an area that counts the side against the table. The cases and the judges failed for each one.
- Weakest: item 7 of ADR-0828, because the limits that say what a box is are a choice.

Self-review: the diff has no code that only a test uses, and no contract changed.
