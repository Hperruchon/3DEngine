---
id: 0405
title: A brick that a solid cuts has one copy for each piece of its material
status: Accepted
topic: Calculation, strength
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Mechanics/Solid/CutCell.cs
  - Design.Mechanics/Solid/Grid.cs
  - Design.Mechanics/Solid/Pieces.cs
  - Design.Mechanics/Solid/PulledDrawing.cs
  - docs/design/sheets/resistance.md
enforced-by: Design.Tests/Mechanics/Solids/CutBricksTests.cs
notes: Phase S8.4, TASK-0818.
---

# ADR-0405 — A brick that a solid cuts has one copy for each piece of its material

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Section B3 of `docs/design/sheets/resistance.md` gives the method for slanted and round faces: exact weights, pieces, links, node groups and one owner for each node.
It leaves four points open: how the solid is given, which bricks count as linked for a small brick, how small is "small", and which size is only the rounding.

A judge compared the limits of a small brick, before the first commit. The bars are 10 x 10 x 30 mm on bricks of 5 mm, with 60 random turns, against bricks of 1.25 mm. The tubes have 40 random grids.

| A brick is small below | Loss of the movement of a bar, median and largest | Worst error of the stress inside a tube, 95 % of the grids and largest |
|---|---|---|
| 0.05 | 0.61 % and 1.03 % | 7.3 and 10.2 MPa of 100 |
| 0.1 | 0.74 % and 1.37 % | 4.6 and 6.1 MPa |
| 0.2 | 0.86 % and 1.71 % | 4.1 and 4.2 MPa |
| 0.3 (the sheet) | 1.06 % and 1.82 % | 4.1 and 4.3 MPa |
| 0.4 | 1.22 % and 1.82 % | 4.6 and 5.1 MPa |

## Decision

1. **The solid is a closed drawing that is pulled along the direction across it.** It can have any turn in the grid, holes, and more than one part. `PulledDrawing` cuts it into blocks with
   no hollow, and each brick cuts these blocks. The integrals over the material are exact, up to the rounding.
2. **Material that shares an area is one material.** Two pieces that touch at an edge or a corner only do not hold each other. So `TouchesAtAnEdgeOnly` is not a fault any more, also for whole bricks.
3. **A brick is small below 0.2 of its volume.** The sheet has 0.3. The limit 0.2 is not worse in any column of the table, and the cases give the same answer with 0.4.
4. **The root of a small brick is beside it.** It is the nearest one by the count of links, then the fullest one, then the one with the lowest number. Each brick on the way touches the small brick, at least at a corner.
   A corner of a turned part needs more than one link. A longer way lets the polynomial of a thick region decide the bend of a thin wall far from it.
5. **No root gives no number.** The reason is `TooThinForTheGrid`. Smaller bricks can give an answer. This rule does not find each thin wall: see item 7.
6. **Two places that are nearer than 1e-12 of the largest coordinate are one place.** A piece that touches nothing and fills less than 1e-9 of a brick is left out.
7. **A cut that loses a face gives no number.** A face that is some 1e-12 of the part away from a line of the grid can be lost, or a wall inside the solid can count as surface. The
   surface in each direction and the volume are added up before and after the cuts. A difference above 1e-6 of the whole gives the reason `TooNearALine`. Other lines can give an answer.
8. **The movement on one grid is not an answer for a person.** A detail that is thinner than a brick can be hidden in it, and the movement is then far too small, with no reason. No program shows the
   movement of a cut solid before row S8.5 finds these details. `GridStudy` refuses each cut solid until then.

## Consequences

- The review measured item 8 on bricks of 5 mm. A fin of 0.5 mm that is 5 mm long moves 85 times too little. A bar with a neck of 0.1 mm between two thin notches moves 6800 times too little.
  Three grids alone cannot find a neck that is thinner than the smallest brick. Row S8.5 must look at the thickness of the material in each brick too.
- An even stress is exact to 1e-11 in random solids, also with places that are almost on a line of the grid. The few others are too thin for their bricks.
- Two walls with a gap of 1e-9 mm to 1 mm move as each one does alone, in 149 of 150 random pairs. The last pair is too thin for its bricks.
- A round side is many straight sides. The person who makes the drawing chooses their count.
- `GridStudy` refuses a cut solid with `GridsDoNotMatch`. Nobody looked yet if ADR-0404 holds there. Row S8.5 does it, and it chooses the first grid.
- A solid that is not one pulled drawing waits for row S8.5.

## Alternatives considered

- **The limit 0.3 of the sheet**: one corner of the bar of case 29 fills 0.27 of its brick. With 0.3 the bar was 0.23 % stiffer, and the case permits 0.2 %.
- **The nearest root by distance**: the median of the same bars did not change, and case 29 became worse.
- **A brick for the small pieces with no owner**: each small brick then follows its own root, and an even stress is wrong. A planted fault shows it.
