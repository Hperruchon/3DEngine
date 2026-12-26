---
id: 0854
title: A project keeps the conditions and the trials of its motions, and an order can wait for a part
status: Amended
topic: Contracts, calculation
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0808']
amended-by: ['0855']
enforced-by: Design.Tests/Mechanics/MotionConditionsTests.cs
notes: Row S6.1, TASK-1700. Two new records and two new order forms, all optional. Another agent reviews the saved form (ADR-0289).
---

# ADR-0854 — A project keeps the conditions and the trials of its motions, and an order can wait for a part

## Context

The column « Programmer » has the lines Conditions and Essais, and orders that wait for a sensor or switch an output.
ADR-0808 keeps the orders of a motion. S7.15 keeps two results of a walk in files. Nothing in the project keeps the rest.

## Decision

1. `MotionConditionsRecord` is one for each document. Gravity is in m/s2, more than 0 and at most 100. FrictionLow is more
   than 0 and at most 1. FrictionHigh is at least 1 and at most 10. The two factors can only widen a range of friction (floor,
   motors, two bodies), so they never add a "good". The accepted delay serves a motion that has none. With no record, each result stays the same.
2. The reading of the machine applies the conditions, so the calculation counts them and the key of the result has them.
3. An order can wait for a component with a maximum, and can switch a component on or off. The component must exist when the
   command runs. The order holds the identifier, not the name. While the calculation does not count such an order, the word
   is "it depends".
4. `MotionTrialRecord` keeps a name, the motion and the key of its result. The file of S7.15 keeps the numbers. A trial with
   no file of its key is out of date. « Garder l'essai » writes both. To remove a motion also removes its trials.

## Alternatives considered

- Numbers in the trial record. Rejected: two places keep the same numbers, and the project becomes large.
- Conditions in each motion. Rejected: the person writes the same gravity many times, and forgets one.
- A factor on the friction below 1 for both. Rejected: it can remove a slip and give a false "good".

## Consequences

- An old project has none of these records, and it opens with the same bytes. A new kept project holds each new form.
- An older version of the app does not know these records.
- A trial is out of date on another computer, because the result files do not travel.

## History

- 2026-12-26 · TASK-1700 · Written.
- 2026-12-26 · TASK-1701 · Amended by ADR-0855: the calculation counts a wait for a sensor.
