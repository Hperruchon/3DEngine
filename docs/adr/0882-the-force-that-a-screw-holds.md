---
id: 0882
title: The force that a screw holds is the weakest of its modes of failure, with a low and a high side
status: Accepted
topic: Queries, assembly
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0256', '0875']
amended-by: []
enforced-by: Design.Tests/Queries/ScrewHoldTests.cs
notes: Row B11.5, TASK-1744. No new record, no new code. Some old projects with screws get another answer.
---

# ADR-0882 — The force that a screw holds is the weakest of its modes of failure, with a low and a high side

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context
`CheckScrews` says if a screw fits. It does not say which force along the axis the joint holds.

## Decision
1. `ScrewHold` calculates each mode: the thread, the boss, the lid that is punched, the head or the washer that sinks, the nut that is punched or sinks, and the metal of the screw.
2. The low side is the smallest low side of all the modes. It exists only when each mode has one. The high side is the smallest one of the modes that free the screw.
3. The low side uses only values that are chosen or confirmed: the least strength of the two print directions x 0.66, and the shear factor 0.45. The high side uses the largest strength and 1/√3.
4. "Good" needs the high side of the load at or under the low side of the hold. Over the high side is "refused". A load for months is never "good".
5. Out of the rules of the makers (hole 0.70 to 0.85 d, boss 2 d, thread 2 d) the thread has no low side.
6. `CheckScrews` gives the hold only for a screw that passes with its thread in one body. Without the filling "full" it has no low side.
7. A thread in the wood C24, or less than 0.6 d free under the tip, is `undecided`. The material under the tip can be in any body, or it can be another screw. Only the sheet 6082-T6 of the library itself needs no room: each other sheet, also one with the same key, or no material, can be a plastic. This changes ADR-0875.

## Alternatives
- One number with a safety factor. It hides which value is a guess.
- The typical strength of a sheet. It gives a "good" that no source proves.

## Consequences
- The force is calculated and not measured, for a short load at room temperature.
- The factor 0.45 comes from one published study, and 0.66 comes from printed ABS. No source gives them for PLA or PETG.
- The width of the boss is two times the nearest face, for the low side only. A neck below the tip, a hidden void and the bending of the lid are not seen.
- With a crossing of another piece before the thread, also in a slot of the lid, the lid has no high side. A countersunk head has no low side. The print direction is not used.
- `pass` still speaks of the fit only. The asked force comes with B11.6, and the safe torque with B11.7.
- An old project keeps its design. A screw in wood or near the bottom of its hole becomes `undecided`, also in `CheckAssemblyOrder`.

## History
- 2026-12-27 · TASK-1744 · Accepted for row B11.5. A second look corrected item 7 (another screw, a sheet with the key of the metal) and the slot of the lid.
