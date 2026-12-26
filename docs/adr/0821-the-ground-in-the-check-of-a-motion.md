---
id: 0821
title: One run of a machine on its floor gives its numbers, and never the word "good"
status: Amended
topic: Calculation, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: ['0829']
enforced-by: Design.Tests/Mechanics/CheckMotionGroundTests.cs
notes: Row S7.18, TASK-1652. Another agent reviews it, because it changes a calculation (ADR-0614).
---

# ADR-0821 — One run of a machine on its floor gives its numbers, and never the word "good"

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckMotion` said "not verified" for each project with a floor (ADR-0815). The blocks of the ground calculate the contacts, the shocks and the real faces.
`docs/design/sheets/sol-chocs-marche.md`, sections 5 and 6, wants 60 runs with small changes before the word "good". The plan permits one run first.

## Decision

1. **A free machine.** A motion that holds no body, in a project with a floor, is the motion of a free machine. Its orders say which machine it is. The ground solver moves
   each body with the weight, the motors, the shocks, the floor, and the contact of its parts that no joint holds together.
2. **A held machine** has no ground in its calculation. Its moving bodies must stay above the floor by 1 mm and the gap or the delay that the motion permits. If not, the line
   "floor" is "not verified". The faces of the body count, and also the ball or the wheel that a person gave: each one can touch first. The bodies that stand still are named in `notCounted`.
3. **The numbers.** The line "floor" has the largest tilt of the first body, its distance from the start at the end, and the longest slip of a body on the floor. It names the first body. The line of a motor has
   its largest gap to the order. Each number settles to 0.5 degree or to 1 mm, or there is no number.
4. **The word is at most "depends".** One run uses the middle of each value. So no line of the ground is "good" before the runs with other starts, frictions and bounces (S7.19).
   No line is "refused": no rule says yet which tilt or which gap is a fault. Below them, each other line of the free machine is also at most "depends".
5. **What is not known gives "not verified", with its reason and no number.** These are: a motor with a fault, a spring, a transmission with losses or on a joint with no motor, a body with no mass, a shape that is not known,
   a start below the floor, a joint that passes its stop, a contact with an unknown friction, a hit with an unknown bounce, and another body less than 1 mm from the way of the machine.
6. **The order of the shocks.** When the order of two contacts changes the motion, the word is "depends" and there is no number. Item 5 wins: a near body or an unknown friction gives
   "not verified" also then. `notCounted` names each other body, because the way after the shock is not calculated.
7. **The slices.** The progress and the cancel come after each 250 steps. The size of a slice changes no byte of the answer (GND-48).

## Alternatives considered

- **The 60 runs in the same row.** Later: S7.19. They need a definition of a fall, and their own review.
- **The word "good" when the one run has a small tilt.** Refused: another friction can make the same machine fall.
- **The ground for a held machine too.** Later: S7.19. A held body that touches the floor has two supports, and the force between them is not known.

## Consequences

Good: an agent sees how far a machine moves, slips and tilts on its floor, with its real shapes and its shocks.

Bad: a box that lands flat on its face can have no number, because its corners can hit in each order. A bounce must be in the sheet of the two materials.
The two bodies of one joint do not touch in this calculation, and `notCounted` says it. It says also
that the rated effort of a motor is not judged on the floor, and that a body with a given ball or wheel touches only with it.

Next: S7.19 adds the 60 runs, the stops, the losses, the springs and the words "good" and "refused". S7.13 shows the answer in the window.

## History

- 2026-12-26 · TASK-1652 · Written.
- 2026-12-26 · TASK-1662 · Items 2 and 4: a held machine can touch the floor, and 60 runs can refuse a machine that falls (ADR-0829).
