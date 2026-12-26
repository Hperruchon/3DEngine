---
id: 0824
title: The library has the data sheets of the first electric parts, and two agents read each number
status: Done
phase: S5.7
opened: 2026-12-26
depends-on: [1634, 1635]
governed-by: [0004, 0275, 0289, 0290, 0291, 0295, 0604, 0610, 0813]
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
    - docs/limits.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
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

- [x] Each sheet enters a project, and each number has its source and its date.
- [x] The two readings have zero difference, or the value is "unknown".
- [x] A small machine made only with parts of the library has the correct lines in `CheckElectric`.

## Progress

- 2026-12-26: The row is open.
- 2026-12-26: The first sheets show a fault of `CheckElectric`: it reads 420 mA as 420 A, and 85 % as 85. A sheet of a person with an efficiency in % can get a false
  "good". The repair is in this task, because no sheet of the library works without it. So `Design.Core/Wiring/ElectricSheet.cs` is in the write set.
- 2026-12-26: Two agents read 21 parts alone. Each printed number agrees. AWG 22 has no printed resistance, AWG 28 has no document, and the cable of the servo has no
  printed wire, so these three sheets are not in the library. The limit of the row is "fewer sheets".
- 2026-12-26: The review found two false "good" (a servo with no exact model, and two servos that share the 5 A of the adapter). They are corrected with a test each.

## Outcome

Status: Done · the commit that closes this task · v0.772

## Method

- Mechanical: the test that compares the two readings, and the quick check.
- Judgement: the role of each pin, and which number is only typical. A typical number has the state "supposed", so it never gives "good".
- Weakest: the same program made the two lists from the two readings. A wrong role in this program is in the two lists. The review read the roles.
- Planted faults: the unit of the sheet in place of the unit of the key, one digit of a pin, two pins of a plug exchanged, and a limit of a link. A test catches each one.

Self-review: another agent read the row. Its first look found two false "good", one contradiction of a maker that was hidden, a contact that wears and two weak tests.
It also withdrew one finding: the spread of the current of a motor was already there. Its second look found no critical or high finding, and it accepts the rules of ADR-0813. Its two
last points are corrected: a connector with the state "unconfirmed" or "supposed", and the lowest voltage of the C046, which is now "unknown".
