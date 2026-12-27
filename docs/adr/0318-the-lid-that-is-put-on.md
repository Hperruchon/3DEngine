---
id: 0318
title: A lid can be put on, with a rim that goes into the opening with one gap on its four sides
status: Amended
topic: Contracts, geometry, assembly
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: [0864]
enforced-by: Design.Tests/Lids/RimTests.cs
notes: Row B5.13, TASK-0696. It adds three optional fields to CutForLid and SetLid. No new kind of record and no new code.
---

# ADR-0318 — A lid can be put on, with a rim that goes into the opening with one gap on its four sides

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CutForLid` made a lid that slides and a lid that turns. `docs/design/screens.md`, section 2.2, also asks for a lid that is put on: a plate, and a rim that goes
into the opening. `docs/design/registry.md` gives its sizes and the field `gap`.

## Decision

1. **The kind `rim`.** `CutForLid` and `SetLid` take `rimDepth`, `rimThickness` and `gap`. The body is a hollow box with one open face, which can be moved, and no other
   step. The function is `drop-in`. A size of another kind is refused, and the other kinds refuse the three fields.
2. **The walls are higher by the depth of the rim.** So the space under the rim is the space of the box before. The outside of the box is larger only to the open side.
3. **One gap on the four sides.** Each of the two directions has its range, because the range depends on the size. The opening of 100 x 60 has 0.17 to 0.52 in common. An
   absent `gap` is the exact middle of the common range, and it follows the size of the box. A typed `gap` stays. The command accepts a gap out of the range, also 0,
   and `CheckFits` gives its word. A gap below 0 is `E-LID-INVALID`. Two ranges with nothing in common and no typed gap are `E-LID-NO-ROOM`.
4. **The plate is as large as the outside of the box**, plus `lidLengthExtra` and `lidWidthExtra`, in the middle. The two fields do not change the rim. The plate must be
   larger than the opening and the gap together, because the rim can move to one side. Then it rests on each wall. A rim with no space in its middle is refused.
5. **The catch is a choice with no shape yet.** `catch: "arms"` is stored. No hook is made, a size of a hook is refused, and the card says that the force is not verified.
   The force comes with row B5.10.

## Consequences

- An old project has none of the three fields, and it opens with the same design.
- The step uses only extrusions, unions and cuts of `docs/limits.md`.
- A lid with a catch falls out like a free lid until its hooks exist. The card must say it.

## Options that were not taken

- A gap for each direction. Two numbers for one rim are more to print, to measure and to read. The common range is the smaller promise.
- A rim that goes into the space of the box. The parts in the box then have less height, and no check says it.
- A refusal of the gap 0. The person then does not see why. The word of the check says how much is missing.
