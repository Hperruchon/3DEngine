---
id: 0818
title: A machine stands only when no small change of its place, of its masses or of its floor makes it fall
status: Accepted
topic: Calculation, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Mechanics/MotionCheck.cs
  - Design.Core/Mechanics/StanceCheck.cs
  - Design.Core/Mechanics/StanceReader.cs
  - Design.Core/Queries/CheckStanceQuery.cs
  - Design.Core/Queries/CheckStanceQueryHandler.cs
  - Design.Mechanics/Ground/StandPlaces.cs
enforced-by: Design.Tests/Mechanics/CheckStanceTests.cs
notes: Row S7.12, TASK-1648. Another agent reviews it, because it changes a calculation (ADR-0614).
---

# ADR-0818 — A machine stands only when no small change of its place, of its masses or of its floor makes it fall

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The blocks of the ground (S7.5 to S7.10) calculate the balance, the friction and the contacts of a machine. No program used them. A person asks one question first:
"does it stand?". `docs/design/sheets/sol-chocs-marche.md`, sections 5 and 6, gives the words. This decision says how the query gives them.

## Decision

1. **The query.** `CheckStance` takes one body. The machine is this body and all that joints hold to it, at its present place. The joints are held by their motors.
   Each body of the machine gives the same answer. The check has a short form only, because it takes less than one second.
2. **The first line has the answer.** It says "It stands", "It falls", "It slides", "It does not hold", "It depends" or "Not known". The limit follows: how much
   more the floor can lean, and the push at the mass centre that moves it. The reason follows. The other lines have the numbers.
3. **It stands** when the mass centre is inside of the places that touch, for each mass in its range, with 0.1 mm and 0.1 degree of change along two directions. **It
   falls** when it is outside with the same changes. Between the two, 60 runs with another start give the range of the risk (`RepeatedRuns`, section 6.8 of the
   sheet), and the word is "depends". The word is also "depends" when the machine touches on one line or at one point, or rocks by less than 5 degrees onto
   another place, or can roll back on a round face because its mass centre is lower than the centre of this face.
4. **The angle and the push are the worst of the ranges.** The turn that tips the machine is the smallest at a corner of the ranges of the masses. With more than six
   masses that are not exact, a lower bound replaces it.
5. **The floor.** A friction that nobody knows or that is only supposed gives "it stands if the floor grips at X or more", and never "good" (K46).
6. **A thing that is not known is never forgotten.** A body near the machine that no joint holds, a shape that is not known, a spring, a joint with no motor and a mass
   that is absent give "not verified". This is also true when the numbers say that the machine falls, or that a motor is too weak, because this thing can hold it.
   A joined body whose role is not "print" gives "depends", because its mass does not count. A body beside the machine with the role "excluded" is named in `notCounted`.
7. **The motors.** Each joint needs its effort at rest, for each mass in its range. The limit is the effort that the motor gives with no end, as in ADR-0815. The effort
   can be the highest between two corners of the ranges. The bound is two times the value at the middle, less the lowest value at a corner.

## Alternatives considered

- **The ground in `CheckMotion` in the same row.** Later: row S7.18. The shocks, two parts that touch, the slices and the parallel runs need their own review.
- **Only the 60 runs, with no proof.** Refused: 60 good runs still permit a risk of 4.9 %.
- **The margin in mm as the first number.** Refused: a person cannot read it without the height. The angle says the same for each size.

## Consequences

Good: an agent answers "does it stand?" with one query, and the first sentence is for a person.

Bad: the push is at the mass centre. A push at the top tips the machine sooner. A machine that stands on small feet of rubber gets the answer of a rigid machine. The
boxes of two bodies can be near when the bodies are not, and then the word is "not known".

Next: S7.13 shows the answer in the window. S7.18 puts the floor in `CheckMotion`.

## History

- 2026-12-26 · TASK-1648 · Written.
