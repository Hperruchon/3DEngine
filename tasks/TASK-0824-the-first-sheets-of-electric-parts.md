---
id: 0824
title: The library has the data sheets of the first electric parts, and two agents read each number
status: Active
phase: S5.7
opened: 2026-12-26
depends-on: [1634, 1635]
governed-by: [0004, 0013, 0015, 0016, 0018, 0019, 0028, 0033, 0037, 0060, 0083, 0114, 0153, 0155, 0158, 0166, 0179, 0188, 0193, 0195, 0197, 0198, 0200, 0201, 0211, 0215, 0220, 0223, 0226, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0247, 0252, 0254, 0255, 0259, 0262, 0265, 0275, 0288, 0289, 0290, 0291, 0298, 0301, 0604, 0614, 0807, 0812, 0813]
writes:
  create:
    - tasks/TASK-0824-the-first-sheets-of-electric-parts.md
    - Design.Values/Library/component/*.json
    - Design.Tests/Components/LibraryPartsTests.cs
    - Design.Tests/Components/SecondReading/*.json
  modify:
    - tasks/TASK-0824-the-first-sheets-of-electric-parts.md
    - Design.Core/Wiring/ElectricCheck.cs
    - Design.Core/Wiring/ElectricSheet.cs
    - Design.Core/Wiring/PowerCheck.cs
    - Design.Core/Wiring/PowerParts.cs
    - Design.Tests/Wiring/CheckElectricTests.cs
    - Design.Tests/Wiring/WiringProject.cs
    - Design.Values/Library/SheetLibrary.cs
    - Design.Values/Library/component/*.json
    - docs/CURRENT-STATE.md
    - docs/adr/0813-the-connections-and-the-check-of-the-electricity.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Electric/**
---

# TASK-0824 — The library has the data sheets of the first electric parts, and two agents read each number

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S5.7 of `docs/design/order.md` (EL-08 of `docs/design/sheets/electronique.md`). The check of the electricity exists (ADR-0813), but the library has two servos
only, and their sheets have no pins. A person cannot connect a part of the library.

## Goal

A person takes the first real parts from the library, with their pins. Each number comes from the document of its maker, and two agents read it.

## Scope (in)

- The sheets of the list of EL-08, each one for one exact model.
- The pins of the two STS3215 sheets that exist.
- Reader A fills the sheets. Reader B reads the same documents alone, and does not see the numbers of A. A test compares the two readings.
- A number that the two readers do not read in the same way has the state "unknown".

## Scope (out)

- The shape of a part (S5.11, S5.12), the parts of a board (S9.5) and the window (S5.8).

## Acceptance criteria

- [ ] Each sheet enters a project, and each number has its source and its date.
- [ ] The two readings have zero difference, or the value is "unknown".
- [ ] A small machine made only with parts of the library has the correct lines in `CheckElectric`.

## Progress

- 2026-12-26: The row is open.
- 2026-12-26: The first sheets show a fault of `CheckElectric`: it reads 420 mA as 420 A, and 85 % as 85. A sheet of a person with an efficiency in % can get a false
  "good". The repair is in this task, because no sheet of the library works without it. So `Design.Core/Wiring/ElectricSheet.cs` is in the write set.
