---
id: 0835
title: The stress at one place has an error, and an uncertain place has a reason and no number
status: Accepted
topic: Calculation, strength
date: 2026-12-26
supersedes: []
superseded-by: []
amends: [0406]
amended-by: []
enforced-by: Design.Tests/Mechanics/Solids/CornerTests.cs
notes: Phase S8.6, TASK-1671. The long cases are in eng/long-cases/StressCases.cs.
---

# ADR-0835 — The stress at one place has an error, and an uncertain place has a reason and no number

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

In a cut brick, the stress of the brick itself was up to 10 % off at one point, and the three grids did not see it (ADR-0406). At a sharp inside corner the stress grows with each grid. It has no limit value.

## Decision

1. The stress of a place is a smooth curve of the second order through the brick and the bricks around it that its material reaches. A print with its layers has the stress of its layers (ADR-0831).
2. Its error has parts: the steps between the three grids, the distance from the curve to the stress of the brick itself, and two times the push on the surface that the stress does not hold. A groove narrower than a brick with nearly flat sides adds a fourth part: three times the turn of its sides, times the stress. A lip nearer than one brick shows such a groove.
3. The ratio of the two steps must be 1.4142 or more. The error uses at most 2.5. When both steps are below 5 % of the highest stress, the error takes the ratio 1.4142 and no order is necessary.
4. Two faces that see each other through the air, nearer than one brick, can be a form that no grid shows. Their distance over the difference of their directions gives its radius. Below 1.75 bricks, the place has no number.
   A difference above about 41 degrees with no face between gives the reason `SharpCorner`. Each other form gives `StressNotAccurate`, and nobody has to round it.
   A difference of 8 degrees or less is a flat piece of a round side. A round side thus needs 45 flat pieces or more.
5. A stress that grows by more than 20 % at the last step, or an error above one third of the highest stress, gives `StressNotAccurate`.
6. The highest stress of a part comes with the list `NotKnown`. While this list has a line, nobody says "good" from the number. A place where only the grids do not agree leaves the list when its largest error keeps it below the highest stress.
7. `StressAtOnePoint` leaves.

## Consequences

- The five long cases hold: `SOL-27`, `SOL-30` at each point of the inside face, `SOL-32`, `SOL-37` and `SOL-38`. At about 33000 places of four balls and two shafts, the true error was at most 0.36 of the error of the calculation.
- The error is an estimate and not a proof. The numbers 2.5, 5 %, 41 degrees, 1.75 bricks, 8 degrees and one third are choices.
- The first review found a groove inside one brick, with sides of 20 degrees: the three grids agreed on 14.9 MPa, and the true stress was 24.3 MPa. Rule 4 now takes its number away.
- The second look found the same at a turn of 8 to 10 degrees: 12.0 MPa given, and 14.5 MPa true. The fourth part of rule 2 holds it: no false number in 104 answers for turns of 6 to 14 degrees, against a calculation in two dimensions.
- A fold of 8 degrees or less with no lip near it counts as a flat piece of a round side.
- A place beside a support has no number (`BesideASupport`), thus each held part has a line in the list. Row S8.10 decides what the app does there.
- The movement chooses the three grids. A hole of 4 to 6 mm radius in a plate with bricks of 3.5 mm then has no stress. Row S8.10 can ask for smaller bricks.
- Section B6 has a law for printed PLA: the stress 1.2 mm inside a sharp corner, in a wall of 4.8 mm or more. No code does this. Such a part gets "round this corner".
- The law of the tongue, with its factor 1.7, is for row S8.13. The calculated factors are below it.

## Alternatives considered

- A number at a sharp corner with a wide error: refused. The value has no limit, thus no error holds it.
- The stress of the brick itself with a larger error: refused. The three grids can agree on a wrong stress in a cut brick.
