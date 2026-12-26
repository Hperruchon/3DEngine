---
id: 0316
title: A repeat makes grooves, holes and grids, and leaves copies out
status: Accepted
topic: Geometry, commands
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0606']
amended-by: []
enforced-by: Design.Tests/Repeat/GrooveHoleGridTests.cs
notes: Row B6.5, TASK-0694. New fields that can be absent, so no old project changes. No change of Design.Contracts.
---

# ADR-0316 — A repeat makes grooves, holes and grids, and leaves copies out

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`RepeatShape` and `SetRepeat` (ADR-0606) make ribs in a row. The answers of this row were written before the code (`Design.Tests/Repeat/Cases/repeat.json`:
REP-9, REP-17, REP-23, REP-30).

## Decision

1. **The shapes.** `rib` rises. `groove` sinks to the depth `height` and must keep a floor. `hole` goes through one flat wall behind the face: its end is outside
   the wall, and it stops before the next shape of the body. In a row, each copy is long, so a hole in a row is a long slot.
2. **The grid.** The new fields `pitch2` and `count2` make a grid of squares of `width`. The two directions have the same mode and the same margin. A grid refuses
   `marginLow` and `marginHigh`. A square that has not its whole place on the face is left out, and `W-REPEAT-CUT` names it. The limit of 1000 counts the squares.
3. **The copies left out.** The new field `skip` holds the copies in text: `2,5` in a row, `2:3,4:1` in a grid. The count starts at 0. All the copies left out
   give `E-REPEAT-VALUE-INVALID`. A number with no copy does nothing, and `W-REPEAT-CUT` names it, so a face that becomes smaller keeps the row.
   The numbers stay when the pitch or the count changes. The lines on the part then show the places, and « Remettre » puts them back.
4. **The names.** A face of a grid starts with `r<i>/<j>/`. A groove has `bottom` and no `top`. A hole has only its sides.
5. **The check.** The step uses the points of item 8 of ADR-0606, with the volume that leaves. A groove can be open on the whole of a side, as at a
   margin of 0. A groove that is open on a part of a side or that goes through, and a hole that is open at a side, give `E-REPEAT-NOT-WHOLE`.
6. **The wall.** The window gives the thinnest wall beside a groove from the query of the walls, and warns below the limit of the project. It does not say "good".

## Consequences

- An old project has none of the new fields, so it opens with the same design.
- A round hole, and the sections in a triangle, in a trapezoid and round, are not there: they need a new shape.
