---
id: 0853
title: The air of a motion has a high estimate, as four pushes on the joints
status: Accepted
topic: Calculation, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Mechanics/AirTests.cs
notes: Row S3.11, TASK-1697. Another agent reviews it (ADR-0289).
---

# ADR-0853 — The air of a motion has a high estimate, as four pushes on the joints

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckMotion` does not calculate the air. A light part that moves fast can need more effort than its motor has.
Section 15 of the sheet `autres-fabrications-et-air` gives a high estimate of the force on one part. It asks for the
calculation again with this force in six directions. A direction in space can miss the worst push on a joint that turns.

## Decision

1. The force on each part is the high estimate of the sheet, in the heaviest air of the sheet (103,000 Pa, 0 °C).
2. The force becomes an effort on each joint before the part. The effort is the force multiplied by its largest arm. It is
   at least the effort of the same force in each direction.
3. The calculation runs again with four pushes: against the motion, with the weight, all plus and all minus.
   The check of the supply runs one time, with the efforts of the four pushes together. The worst push of one motor can be
   different from the worst push of the next motor, and their source gives the sum.
4. If a good line is not good with one push, the line is "it depends" with the reason of the air. A refused line stays
   refused.
5. If a moving part has no known shape, there is no estimate, and its good lines are "it depends" with this reason.
6. The estimate is not a proof. The card names the air as not counted in each case. It adds "does not change the answer"
   only when each line is good and the four pushes changed no line.
7. The force has the largest speed and acceleration of the order. If a calculated run with a push has a larger speed or
   acceleration, the line is "it depends". With no result of the run, the line is not good.
   This is a second guard: a late motor has no "good" before it, so it changes no word today.
8. The push on a whole machine on a floor has no estimate. Its words stay, and the card names the air as not counted (R-0712).

## Alternatives considered

- Six directions in space, as the sheet says. Each has a smaller or equal effort on each joint, and it costs more runs.
- "It depends" for each motion. It takes the word "good" from each slow machine.

## Consequences

- `CheckMotion` runs more calculations for a good answer. The method number of its kept results is 7.
- A real calculation of the air enters later as an `IForceSource` (ADR-0801) and replaces the estimate.
