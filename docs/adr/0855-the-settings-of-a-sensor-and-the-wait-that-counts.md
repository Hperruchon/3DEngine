---
id: 0855
title: A sensor is a component with settings, and only an instant that the person gives can end a wait with "good"
status: Accepted
topic: Contracts, calculation
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0854']
amended-by: []
enforced-by: Design.Tests/Mechanics/MotionSensorTests.cs
notes: Row S6.2, TASK-1701. No new record and no new form of the saved file. Another agent reviews it (ADR-0289).
---

# ADR-0855 — A sensor is a component with settings, and only an instant that the person gives can end a wait with "good"

## Context

ADR-0854 lets an order wait for a component with a maximum, but the calculation did not count it. The row names three
settings: `watchJoint`, `watchBody` and `activeWhen`. It permits a sensor on a fixed instant as the smaller scope.

## Decision

1. A sensor is a component that is not a switch. The texts of its `Settings` are read when they are set, and a wrong one is
   refused. An older `watchJoint` that cannot be read counts as a contact that is not calculated.
2. A fourth setting, `touchAt`, gives the instant of the trial: "0.8" touches at 0.8 s and stays, "0.2 to 0.3" touches between.
3. The wait ends at the touch. With no touch before the maximum, the word is "refused" and the whole list stops at the
   maximum. A touch in the last microsecond does not count. A sensor with a signal pin that goes nowhere is "refused".
4. Only `touchAt` can give "good", and the answer says that the person gave the instant. `watchJoint` uses the asked motion
   and not the calculated one, so it is "it depends", and it comes before `touchAt`. The contact of a body is not
   calculated, so `watchBody` is "it depends", also with an instant.
5. `activeWhen` is kept and changes no word of a motion.
6. In a group « ensemble », the lines with no wait are read first, so a sensor can watch a joint that moves at the same time.
7. The window sets only `touchAt`. The agent sets the four settings.

## Alternatives considered

- "Good" for a sensor on a joint. Rejected: the calculated motion lags behind the asked one, so the touch is later.
- The instant in the order of the wait. Rejected: two waits for one sensor could give it two different instants.
- Continue the list after the maximum. Rejected: a real program stops, and the later orders would have an invented start.

## Consequences

- The key of a result has the settings of the sensors that a motion waits for. A motion with no wait keeps its key.
- The word of a wait can be "good" only for an instant that somebody must measure on the real machine.

## History

- 2026-12-26 · TASK-1701 · Written.
