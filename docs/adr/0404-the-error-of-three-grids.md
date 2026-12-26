---
id: 0404
title: The error of three grids comes from the whole part and the slowest order
status: Accepted
topic: Calculation, strength
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Mechanics/Solid/FirstGrid.cs
  - Design.Mechanics/Solid/GridStudy.cs
  - docs/design/sheets/resistance.md
enforced-by: Design.Tests/Mechanics/Solids/GridStudyTests.cs
notes: Phase S8.3, TASK-0816. S8.5 added FirstGrid.cs to affects.
---

# ADR-0404 — The error of three grids comes from the whole part and the slowest order

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Section B6 of `docs/design/sheets/resistance.md` compares one number on three grids. With r, the ratio of the two steps, the error is
1.25 x last step / (r - 1), and r is 2.1287 at most (order 1.09). This cap is right for a free inside corner of 90 degrees. It is not right for the edge of a held
face: the order there is 0.55 to 1.0. One point can also have a last step that is small by accident.

A judge compared the rules on random plane parts with a held face, before the first commit. The truth came from two finer grids. On 200 random solid parts, `GridStudy` answered 126 and no error was too small. B6 was too small on 29 of these 126.

| Rule | Answers with 1 to 3 bricks at the start | Error too small | Answers with 2 to 6 bricks at the start | Error too small |
|---|---|---|---|---|
| B6 on the movement of the whole part | 2779 | 214 | 3251 | 206 |
| Items 2 to 4, with no limit on the error | 2779 | 7 | 3251 | 1 |
| This decision, with item 5 | 2402 | 5 | 3091 | 1 |

## Decision

1. **The three grids are one part.** Each grid cuts each brick of the one before in two, in each direction. Material, supports and loads are the same, on each face
   of a brick. A place that ends inside a face of a brick is refused, also when it ends near a line: three grids can round it in the same way, and their steps then
   look good around a wrong place. `Grid.Surface` looks at nine points of each face and writes what it saw on the points. Points that it did not make are refused too.
   Each of these faults has the reason `GridsDoNotMatch`.
2. **Two looks at each step.** One is the largest change of the movement over all the nodes of the part. The other one is the change of the work of the loads.
3. **The order is credible or there is no number.** The two ratios are between 1.4142 (order 0.5) and 16 (the order 4 of a smooth part).
4. **The error takes the slowest order that is accepted.** Error = 1.25 / (1.4142 - 1) x the last step, thus about three times the last step. The last step is not less than the
   first step divided by the smaller ratio.
5. **An error above one third of the largest movement is no number.** Such grids do not see the part yet. Items 3 and 5 have the reason `NotOrderly`.
6. **A support that only pushes must push at each of its points, on each grid.** If not, the reason is `LetsGoInPart`. The place that pushes changes with the bricks. The
   next step was then up to 1.04 times the error on random parts, with two good ratios. With this rule, 27 laid parts of 1105 random ones had an answer, and the next step was at most 0.27 times the error.
7. The error holds for each node and each direction of the finest grid. A step at or below 0.000001 of the largest movement is the rounding, and the error is then three times the rounding.

## Consequences

- On box 1, the movement is 0.2148 mm and the error 0.0223 mm. B6 gives 0.0070 mm. The movement with no grid error is 0.2194 mm, and both bars hold it.
- The error is an estimate and not a proof. With one or two long bricks at the start and a contraction of 0.45, some plane parts had a true error of up to three
  times the error given. ADR-0406 chooses a first grid with at least four bricks along the longest direction.
- A result near its limit is "ça dépend" more often. A finer first grid makes the error smaller.
- A part that lifts from a piece of its table has no error yet. The row that needs it must first find a rule with a judge.
- The first grid must have a line at each edge of a support and of a load. A round support or load on straight bricks has no error.
- `Grid.Surface` cannot see a place that holds none of the nine points of a face, or a gap in a place between these points. The review found areas that were wrong by up
  to 9 % of a face, and no error that was too small.
- The 20 % rule for a stress stays in B6, for row S8.6.

## Alternatives considered

- **B6 as it is**: one answer in thirteen had a true error above its error.
- **The cap of B6 only when the part has an inside corner**: the edge of a held face is as sharp, and nearly each part has one.
- **More than three grids**: each one more takes about ten times longer.
