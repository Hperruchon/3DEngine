---
id: 0844
title: How far the loads can grow before a part goes out to the side
status: Accepted
topic: Calculation, strength
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Mechanics/Solids/BucklingTests.cs
notes: Phase S8.12, TASK-1685.
---

# ADR-0844 — How far the loads can grow before a part goes out to the side

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A thin pressed part goes out to the side long before its material breaks. The calculation of the stress does not see it. Level 8 of `resistance`, section B2, asks for this number.

## Decision

1. The number is the smallest number of times the loads at which the stiffness of the part, less the effect of its stresses, is no longer positive. The three grids of the study give it.
2. The search can miss a way out. The finest grid must thus still hold at 0.999 of the answer. If not, there is no number.
3. `Factor` is the answer of the finest grid. `AtLeast` is the smallest of three numbers:
   - the answer less its error from the three grids, and at least 2 % less;
   - the number at which a pressed wall of thickness t can go out in a wave as short as four bricks. A grid does not see shorter waves well. Each flat piece of the surface counts;
   - the number at which the part moves by a quarter of its thinnest wall. The form of the part at rest is not right above it. Behind an aslant face, the wall is the largest thickness in a brick of the first grid.
   A pressure turns with its wall, and the calculation keeps its direction. A ring then goes out at 3 / 4 of the calculated number, so a pressure leaves 3 / 4 of the smallest number.
4. A real part is not straight, and a curved wall goes out at about half of the calculated number. The user of the number takes half of `AtLeast`: f. `StressGrowth` multiplies the stresses by f / (f - 1). With f of 1 or less there is no number, and the part is "pas vérifié".
5. A part that nothing holds in its calculation gets `EndsNotKnown`. The holds of its ends decide the answer, and the calculation does not know them.
6. A cut brick has its mean stress at each of its points. The weights of its points can be below 0, and with the stress of each point they gave ways out that do not exist.
7. The largest number is 1000, for example for a part that is pulled.

## Consequences

- Case 22 holds at 1.1 %. Five forms agree with the buckling step of CalculiX at 1 %: a column, two walls and two square tubes. An angle with large bricks agrees at 5 %.
- The number of the part has each of its thin walls in it. No list of walls is necessary.
- A part of a machine is free between its joints, so it gets no number from this. Row S8.10 decides what the app says then.
- The half covers a round wall with a radius up to about 170 times its thickness. A thinner one can go out earlier. `docs/limits.md` says so.
- A push on a flat end does not turn a wall, but it loses the quarter too. A user who needs it can give the push as a force.
- The calculation takes two to three times the time of the three grids.

## Alternatives considered

- The law of a column with the lowest hold, for a free part: refused. A neck between two long arms goes out at a smaller load than each fixed rule says.
- The law of a flat plate for each thin wall: refused. It needs the hold of each side of the wall.
