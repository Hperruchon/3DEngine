---
id: 0411
title: A motion starts again with no pause for its fuses, its wires and its battery, and only a proof is refused
status: Accepted
topic: Calculation, electricity
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0410']
amended-by: []
enforced-by: Design.Tests/Mechanics/CheckMotionSupplyTests.cs
notes: Row S6.10, TASK-0828. MotorSupplyTests compares the two ends of the currents with 400 random machines. Another agent reviews it, because it can say "good" (ADR-0824).
---

# ADR-0411 — A motion starts again with no pause for its fuses, its wires and its battery, and only a proof is refused

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckElectric` judges a fuse, a wire and a battery with motors that are blocked, so its word is often "depends". ADR-0410 gives the current of each motor at each instant of a motion. A motion does not
say how many times it runs, or how long the machine waits after it.

## Decision

1. **The lines.** `CheckMotion` gives the line `fuse` and the line `heat of the wire` for each fuse and each wire that gets the current of a motor. It gives the line `time of the battery` when the project
   wants a time (`WantedMinutes`).
2. **The cycle.** The motion starts again at once, for ever. The machine can also stay at its first place or at its last place for any time, before a motion or after it. So each instant of
   the cycle has at least the highest current of these two places. "Good" needs this cycle, which is above each case.
3. **The most.** Each conductor has the sum of the highest currents of its loads: weak motors with their whole currents, and an empty battery for a load of constant power. Between two instants, the
   larger current counts, with 1 % more.
4. **The fuse.** "Good": the constant current with the same heat is at most 75 % of the rating, and the peaks do not open the fuse (`FuseCheck.Peaks`). "Refused": the least current of one motion
   alone stays above a row of the table for longer than its longest time.
5. **The wire.** "Good": the highest temperature of the cycle is at most the one that the insulation and the plastic of a print permit. A hot wire is "depends", because a pause can cool it.
6. **The battery.** The highest mean current and an old battery give the least time. The lowest mean current and a new battery give the most time. The least time is supposed, so the best word is "depends".
   "Refused": the most time is shorter than the time that the project wants, also when the machine makes pauses at the place with the least current
   and when this time ends inside a motion.
7. **The least current** of a motor that can brake is 0. At rest, the friction can help to hold. When a motor sends current back, the least current of each conductor of the circuit is 0.
8. **One circuit, one word.** A motor that is late takes another current than the one of its order. So when one motor of a circuit is late or a fuse can open, no motor and no fuse of this circuit is
   "good". A hot wire and a battery change no other line.
9. **A number that nobody knows** gives "not verified", and a supposed number or a circuit with no order gives "depends", as in ADR-0410.

## Consequences

Good: a peak above the rating can be "good", and an agent sees why a fuse opens.

Bad: a real driver takes less than the whole current of its motor, so "depends" comes too early. The warm air of a closed box is not in the heat of a wire, and
`notCounted` says it.

The row of a motor of `Design.Mechanics` leaves, because `Design.Electric.MotorRow` has the same numbers and the app uses it.

## History

- 2026-12-26 · TASK-0828 · Written.
