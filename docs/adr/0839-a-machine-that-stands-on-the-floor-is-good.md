---
id: 0839
title: A machine that stands on the floor can be "good", and the force of a shock is a range
status: Amended
topic: Calculation, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0829', '0830']
amended-by: ['0843']
enforced-by: Design.Tests/Mechanics/GroundStandTests.cs
notes: Row S7.21, TASK-1676. Another agent reviews it, because it makes a "good" possible (ADR-0824).
---

# ADR-0839 — A machine that stands on the floor can be "good", and the force of a shock is a range

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckMotion` never said "good" on a floor (ADR-0830). The sheet `sol-chocs-marche.md`, sections 6.7 to 6.9, gives the conditions. 60 runs cannot prove "good": a flat foot that starts
turned lands on one corner after the other, and nobody knows such a shock, so most of these runs have no answer.

## Decision

1. **Which machine.** Nobody holds it, a motor holds each joint that moves, and all that stands on the floor is one piece with its first body. A walk, a held machine and other feet stay "it depends":
   row S7.22.
2. **The friction.** The run uses the lowest friction of the floor. If nothing slips, lands or leaves the floor in the whole run, the same motion is valid for each higher friction, up to 1.5. The
   friction that the machine needs comes from the resultant of the contacts. A friction that is not typed or measured must be 1.2 times this need. A supposed value is never "good".
3. **The other start.** It is at most 0.1 mm higher and turned by 0.1 degrees about two axes: its lean is 0.1 mm + sqrt(2) · 0.1° · s. To turn over, a machine must lift its mass centre by
   sqrt(w² + s²) - s. Here s is the size of the box around all the places of the machine in the whole motion. w is the distance from the load to the border of the contacts, divided by
   sqrt(1 + friction²), because the load can lean. This lift must be more than 2 · G · lean / load, where load is the lowest force of the floor over the weight. The arms can add energy
   at each swing: G is the product, step by step, of the most that the force of the floor, its place and the turning of the machine can change this energy. A G of 20 or more is never "good".
   The factor 2 is a choice, for all that this simple picture leaves out. Each other body needs its room to the floor during this rocking.
   The start can also slide, by E / (friction - need) + 4 · need · E / (1 - bounce²), where E is all the energy with what the arms add. This must be less than s. The distance to another
   object must be more than the slide of the far end of a machine that also turns.
4. **The ranges.** Two runs for each value with a range, at its ends. The changes of all the values add up two times.
5. **The error.** The room to each limit is more than ten errors. The mass ratio is at most 100, and there are at most 40 contacts.
6. **The motors** of such a machine have the check of a held machine, because its first body stands still. Each other line that is not "good" takes the "good" from the floor.
7. **A shock** has a force from a lowest one (the softest leg, with the mass that this body has at least) to a highest one (only the ball bends, with the whole mass). The highest one needs a
   free machine, a given ball and a known stiffness. The lowest one is 0 when another place can carry a part of the shock, or when the body can turn. It is known only for one free body with a ball around its mass centre. The word is "it depends".

## Alternatives considered

- **"Good" when 60 runs stand.** Refused: 60 runs without a fall still permit a risk of 5 %, and the runs of a flat foot have no answer.
- **The largest ratio of one contact as the friction.** Refused: the forces of four contacts of one rigid piece are not unique, so this number does not settle.

## Consequences

Good: a machine that stands and moves its arms can have a "good" for its whole motion.
Bad: a narrow machine is "it depends" also when it stands well, because the limit takes the largest size of the machine. A small machine that moves a heavy arm far is "it depends" too, because G becomes large.

## History

- 2026-12-26 · TASK-1676 · Written.
