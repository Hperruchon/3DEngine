---
id: 0876
title: A piece of hardware is a record of the project, with its sheet, its size and its place
status: Accepted
topic: Contracts, assembly
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0197']
amended-by: []
enforced-by: Design.Tests/Commands/HardwareTests.cs
notes: Row B11.4, TASK-1737. Information is only added to the saved files. An old project keeps its bytes and its answers.
---

# ADR-0876 — A piece of hardware is a record of the project, with its sheet, its size and its place

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A project holds screws only (ADR-0255), with the sizes of `ScrewTable`. Section 4.2 of `docs/design/sheets/vis-montage.md` asks for
the nut, the washer and the insert, with the sizes of the data sheets of ADR-0873. An old project must not change.

## Decision

1. A new record `HardwareRecord` holds the kind, the sheet, the size, the length of a screw, the body, the hole, the seat, the offset,
   the turn and the flip. The record `ScrewRecord` and its commands do not change, and no old screw becomes hardware.
2. The commands are `AddHardware`, `SetHardware` and `RemoveHardware`. `SetHardware` gives all the values again. The project must hold
   the sheet first (`AddDataSheet`). `RemoveHardware` keeps the sheet. The codes are `E-HARDWARE-ID-IN-USE`,
   `E-HARDWARE-NOT-FOUND` and `E-HARDWARE-INVALID`.
3. A command refuses these values:
   - a sheet that is not of the family `fastener`, or of a kind that is not the kind of the piece;
   - a size that the text of the sheet does not have;
   - a length that the sheet does not list, no length for a screw, or a length for another piece;
   - an offset that is not finite, or a turn along the axis of the hole;
   - a hole and a seat that give no place.
4. The place is the place of a screw (ADR-0255). The turn is in the frame of the body. `Rotate` and `Translate` put the placement of
   the body into its shape, so they also turn the turn of each piece of that body, in the same commit. A positive offset goes out of the body. A piece with no turn has an unknown corner:
   a later check that needs the corner must not say "good". `GetHardware` gives the hardware and the old screws, in the order of the
   log. A piece that has lost its body or its faces has no place and a fault, and it stays in the count.
5. A body has a fourth role, `bought`. The print export does not make it. The checks and the parts list keep it.
   `GetComponentBodySteps` still gives `context` to the body of a component: a later row changes it. The sheet of the print export does not name such a body: the list to
   buy is row B11.8.

## Consequences

- The project holds the text of its sheet. A newer sheet in the library does not change an old project.
- The size comes from the text of the sheet, and not from a value that a person changed.
- A pin and a bearing are refused until a sheet of that kind exists. A wood screw needs an optional hole (row B15.8).
- The checks of screws read the old screws only. Each later row gives its check to the hardware.
- A program from before this row does not open a project that has hardware. This is the rule of each new kind.
