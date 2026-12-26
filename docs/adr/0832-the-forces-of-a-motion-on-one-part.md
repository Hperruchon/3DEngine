---
id: 0832
title: A strength check reads the forces of a motion at ten instants at most, and the mass of a free part holds it
status: Amended
topic: Calculation, strength
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: ['0837']
enforced-by: Design.Tests/Mechanics/PartForcesTests.cs
---

# ADR-0832 — A strength check reads the forces of a motion at ten instants at most, and the mass of a free part holds it

## Context

A motion gives the forces of its joints and contacts at hundreds of instants. One calculation of a whole part takes seconds. A part that moves has no
support: its own mass balances the forces (`docs/design/sheets/resistance.md`, section B4).

## Decision

1. `FreePart` adds the forces of the mass to a part that nothing holds. The acceleration and the turn come from the loads themselves, thus the sum is zero. Six
   springs at three corners stop the part from floating, and their force must stay below one millionth of the loads. If not, there is no number.
2. The weight is no load of a free part, because the part falls with it.
3. `PartForces` gives the forces in the frame of the part. It keeps the first instant with the largest value of each of ten measures: three
   components of the forces, three of the moments, the sum of the forces, the two that are left, and the turn. All forces count by their size.
4. One unknown force at one instant gives no answer, because this instant can be the worst one. A shock of a joint gives none too.
   The answer has the weakest state of the whole step, thus also of its springs, motors and frictions.
5. `CheckMotion` does not change. Row S8.10 connects the two, and it adds the weight of a part that is held.

## Consequences

**Good:** the instants are the same on each device, since only `+ - * /` and `sqrt` choose them.

**Bad:** the ten instants are a choice and not a proof: a mixed load at another instant can give more stress. The answer must say it.
The part is rigid in its motion: its own shaking is not in it.

**Next:** S8.10 reads both. Its word for a motion must name item 3.
