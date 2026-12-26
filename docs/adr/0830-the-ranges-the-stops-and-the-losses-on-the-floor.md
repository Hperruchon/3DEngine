---
id: 0830
title: The runs on the floor take the ranges, the stops, the springs and the losses
status: Amended
topic: Calculation, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0829']
amended-by: ['0839']
enforced-by: Design.Tests/Mechanics/Ground/GroundJointTests.cs
notes: Row S7.20, TASK-1664. Another agent reviews it, because it changes a calculation (ADR-0614).
---

# ADR-0830 — The runs on the floor take the ranges, the stops, the springs and the losses

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The run on the floor gave no word for a spring, for a gear with losses and for a joint that passes its stop. Each of the 60 runs had the middle of each mass and each motor, so a range stopped "refused" (ADR-0829).

## Decision

1. **The joints.** The step on the floor uses the same rules as the calculation in the air: the spring, the friction, the losses that change with the direction of the power, the rotor and the
   largest acceleration of the motor. A joint at its stop only pushes back, with no bounce.
2. **The runs.** Each run takes its own value of each mass, stiffness, damping, stall effort, free speed, friction, loss and rotor, from the full range. The places and the mass
   centres keep their middle, and `notCounted` says it.
3. **"Refused".** Each of the 60 runs falls, and each value is more sure than "supposed". A range no longer stops this word, because the runs go through it. The runs draw inside
   the range: a machine with a value at the end of its range can stand. The answer says so.
4. **A shock** has no loss of the gears. A hit at a stop, or a jump of a motor, on a machine that stands on more than one point has more than one answer, so it gives no number (ADR-0829, item 5).
5. **"Good"** stays impossible. It needs the conditions of the sheet 6.7 to 6.9, and a different method than 60 runs: row S7.21.

## Alternatives considered

- **Keep the middle and refuse nothing.** Refused: each printed part has a range of mass, so no real machine got "refused".
- **Losses in the shock too.** Refused: the direction of the power changes in a shock, and no source gives a rule.

## Consequences

Good: a real machine with motors, gears and springs gets numbers on its floor.
Bad: a transmission that holds its load alone still has no word on the floor.

## History

- 2026-12-26 · TASK-1664 · Written.
- 2026-12-26 · TASK-1676 · Item 5: "good" is possible for a machine that stands (ADR-0839).
