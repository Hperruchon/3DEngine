---
id: 0843
title: A machine on several feet with motors can be "good", and a motion that slips gives the friction that it needs
status: Accepted
topic: Calculation, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0839']
amended-by: []
enforced-by: Design.Tests/Mechanics/GroundFrictionsTests.cs, Design.Tests/Mechanics/CheckMotionGroundTests.cs
notes: Row S7.22, TASK-1683. Another agent reviews it, because it makes a "good" possible (ADR-0824).
---

# ADR-0843 — A machine on several feet with motors can be "good", and a motion that slips gives the friction that it needs

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A machine was "good" on the floor only when all its feet were one piece with its first body (ADR-0839). The feet of rigid bodies share the load in a way that nobody knows: only the sum of the
forces is known (sheet `sol-chocs-marche.md`, section 6.8). An unknown friction gave no number, and a motion that slips had one friction only.

## Decision

1. **Feet with motors.** A motor can be between the first body and a foot. Each condition of ADR-0839 stays. The motor of a leg must also hold 1.2 times this effort: its share of the load of the held check, plus the whole push of
   the floor at its largest, on its one leg, at the farthest contact, with the force leaning by the friction 1.5.
   It must do so with no end, and also at the top speed of its order, after its losses. If not, the word is "it depends".
2. **The play of the joints** of the legs can turn and move the machine. It makes the border nearer and the start of ADR-0839 more leaning.
3. **What is not counted:** forces between two feet that push against each other. A slip that is too small to see takes them away. The supply of these motors is "not verified", because the wires do not know
   the push of the floor. A leg behind a transmission has no "good".
4. **The friction that a motion needs.** When something slips or lands, the motion runs with the lowest friction, then with 12 others at equal steps up to the highest one, then at most 6 times in the middle of the place where the answer changes.
   Only the bodies that touch the floor count. A friction that is unknown or supposed goes from 0 to 1. The need is the lowest friction from which each higher one that ran holds: the machine does not fall, and its slip stays
   in the gap of the motion if the motion has one.
5. **The word of a motion that slips or lands** stays "it depends", and "not verified" with an unknown friction. These runs give numbers, not a "good".
6. **A held machine that presses on the floor** stays "it depends". A floor that is 0.1 mm higher changes the effort by the stiffness of the control of the motor, and no sheet gives it.

## Alternatives considered

- **The share of each foot from the solver.** Refused: with four contacts this share is not unique, so it can hide the leg that carries all.
- **"Good" when each friction gives the same word.** Refused for now: the bounce, the order of the shocks and a small change of the start can also change a landing. The new row S7.23 does it.

## Consequences

Good: a robot with several feet can stand with "good", and an unknown floor gives the friction to look for.
Bad: a motor that holds only its true share is "it depends". Up to 18 more runs make the check of a sliding motion longer.

## History

- 2026-12-26 · TASK-1683 · Written.
