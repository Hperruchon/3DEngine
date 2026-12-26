---
id: 0829
title: Sixty runs say if a machine falls, and a held machine can touch the floor
status: Amended
topic: Calculation, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0821']
amended-by: ['0830', '0839']
enforced-by: Design.Tests/Mechanics/CheckMotionGroundTests.cs
notes: Row S7.19, TASK-1662. Another agent reviews it, because it changes a calculation (ADR-0614).
---

# ADR-0829 — Sixty runs say if a machine falls, and a held machine can touch the floor

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckMotion` made one run of a machine on its floor, so it had no word for a fall (ADR-0821). `docs/design/sheets/sol-chocs-marche.md`, section 6.8, wants 60 runs. It does not say what a fall is.

## Decision

1. **A fall.** A body that does not stand on the floor at the start comes down to it. A body stands when it is at most 0.1 mm high, and does not stand above 2 mm. A body between the two,
   a foot that lands on another of its sides, and a limb that the orders bring down to the floor, give no answer.
2. **When.** The 60 runs start when a free machine has a body that stands and one that does not. Another machine keeps the one run.
3. **What changes.** The start is up to 0.1 mm higher and turns up to 0.1 degree around each of two axes. The friction and the bounce of each pair go through their range. A bounce that nobody
   knows goes from 0 to 0.9, and counts as supposed. The masses, the places and the motors keep their middle, and `notCounted` says it.
4. **The words.** Each of 60 runs falls, with values that are more sure than "supposed", and no mass and no motor has a range: "refused". The end of a range can give a machine that does not fall, so its middle refuses nothing. A run with no numbers that a person can use: "not verified". All else: "depends", with the count, the
   95 % range of the risk, the seed and the start of the first run that falls. No line of the floor is "good".
5. **A shock with an unknown order.** The run has no answer. It is a fall only when a body is 0.1 mm or less above the floor, and so fast that a stop of ten times its weight would not keep it away.
6. **A held machine** uses the ground when a moving body comes to the floor. The line "floor" has the slip, and the motors have their gap. A motor that is too weak above the floor stays "refused", when the orders do not
   touch the floor. If the ground has no numbers, the line gives the reason, and the motors keep their check with no floor, "depends" at most. This replaces item 2 of ADR-0821. The runs use each processor, and the count of workers changes no byte.

## Alternatives considered

- **"Good" after 60 runs with no fall.** Refused: the true risk can still be 4.87 %, and case K24 says "depends".
- **A fall is a tilt above a limit.** Refused: nothing gives the limit, and a machine can lean on purpose.

## Consequences

Good: a machine that falls is refused, with a start that shows it. A leg of a held machine can push on the floor.
Bad: a printed part has a range of mass, so most real machines get "depends" until S7.20 puts the masses and the motors in the runs.
A flat foot that starts turned lands on one corner after the other, and nobody knows that shock. So the runs of a flat foot that do not fall have no answer, and the risk goes up to 100 %.
A long motion with 60 runs can take some minutes; it can be stopped.
Next: S7.20 adds the ranges of the masses and of the motors, the stops, the losses, the springs, the rotors, the force of a shock and the word "good". S7.15 shows the runs in the window.

## History

- 2026-12-26 · TASK-1662 · Written.
- 2026-12-26 · TASK-1664 · Items 3 and 4: the runs take the ranges of the masses and the motors, so a range does not stop "refused" (ADR-0830).
- 2026-12-26 · TASK-1676 · Item 3 and the runs with no answer: a machine that stands can be "good" by another proof than the 60 runs (ADR-0839).
