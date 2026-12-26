---
id: 0406
title: Any closed solid cuts the bricks, and the calculation chooses its grids
status: Accepted
topic: Calculation, strength
date: 2026-12-26
supersedes: []
superseded-by: []
amends: [0405]
amended-by: []
affects:
  - Design.Mechanics/Solid/ClosedSolid.cs
  - Design.Mechanics/Solid/FlatSides.cs
  - Design.Mechanics/Solid/SolidCut.cs
  - Design.Mechanics/Solid/FirstGrid.cs
  - Design.Mechanics/Solid/ThinMaterial.cs
  - Design.Mechanics/Solid/GridStudy.cs
  - docs/design/sheets/resistance.md
enforced-by: Design.Tests/Mechanics/Solids/SolidStudyTests.cs
notes: Phase S8.5, TASK-0819.
---

# ADR-0406 — Any closed solid cuts the bricks, and the calculation chooses its grids

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0405 cuts the bricks with a drawing that is pulled along one direction. It gives no error for such a part, because a fin or a neck that is thinner than a brick hides in
it. The movement is then up to 6800 times too small, and three grids agree on it.

## Decision

1. **The solid is a closed surface of triangles.** It has flat faces, any turn, holes, cavities and more than one part. `PulledDrawing` left: a pulled drawing is such a surface.
   An open surface, a surface that crosses itself, and two pieces that touch at a face or at a corner give a reason and no number.
2. **The first grid has few bricks.** A line goes through each flat face that is parallel to the lines, and through each place where the surface turns back. Between them, a brick is at most as
   long as the side of a cube with 1/12 of the volume, and as 1/4 of the longest direction. Two lines are never nearer than 0.01 of this length.
3. **Each wall and neck is as thick as one brick of the finest grid, along its thickness.** `ThinMaterial` finds two sides that look away from each other, up to 15 degrees. It also finds
   the edges and the corners of notches, because a neck between them has no such sides.
   This search does not see each neck. A pin or a neck with 3 or 5 sides has no two sides that look away from each other. The cut bricks or the three grids
   refused each such pin that was tried (12 pins), but this is no proof.
4. **When a wall is too thin, or when three grids are not orderly, each brick is cut in two again.** The first orderly study is the answer. At the limit of memory the reason stays, and there is no number.
5. **The limit of memory is checked before the solver starts.** The caller gives it. One brick of the box takes 1500 bytes. The solver takes 8 bytes for each kept number, plus four times the
   largest block. A coarse grid already says that the third one is too large: each halving takes at least 3 times the memory (measured on 63 parts: 3.9 and more). The reason is `TooLarge`, or the reason that a finer grid could remove.
6. **The error of ADR-0404 holds for cut solids too.** A support or a load must have the same area and the same middle in each brick on the three grids. If not, there is no error.
7. **Rounded corners make one flat side again.** An imported part has corners of 7 digits, thus the triangles of a turned flat side are not on one plane. `FlatSides` joins neighbour triangles
   whose corners are nearer to one plane than the rounding: 1/2^23 of the largest coordinate, more for a corner far from a small triangle. Then each corner moves onto the planes of
   its faces, by at most 8 roundings (1e-4 mm at 100 mm from the point 0). The surface stays closed, and the volume changes by less than 0.1 %. If a corner finds no such place, or if
   the volume changes more, the corners of the caller stay. When such a solid then loses material or crosses itself in a cut, the reason is `TooRough`. The look for thin walls always
   uses the corners of the caller, thus a wall as thin as the rounding has a reason. Corners that are exact to 1e-12 keep their planes.
8. **One brick has at most 300 cuts, one in the other.** Each cut takes one flat face from the brick, thus the cuts end. A brick with more faces than that needs a longer stack than a
   program has. The reason is `TooManyFaces`, and the calculation tries smaller bricks (measured: 300 cuts need less than 768 KB, and a program has 1.5 MB).

## Consequences

- A judge made 200 random solids: turned boxes, L shapes, notches, tubes, plates with a hole, and stars. They started from only 3 bricks in place of 12. 129 had an error, and the step to
  the next grid was never above it: the median is 0.14 of the error and the largest is 0.62. The others had a reason. The error stays an estimate.
- With 12 bricks and 2 GB, 30 of 41 random solids have an answer, in 1 to 15 seconds. The other 11 are not orderly at the limit of memory. No one was called thin.
  With 40 bricks nearly each turned solid is above 2 GB.
- The turned fin of 0.5 mm has the reason `TooThinForTheGrid`. The turned neck of 0.1 mm has no number at each turn from 0 to 25 degrees: the reason is
  `TooThinForTheGrid`, `NotOrderly` or `NotAccurate`. The straight fin has a number, because its faces are lines of the grid.
- A sharp edge below 15 degrees is a thin wall for this rule, thus such a part has no answer. Small letters or ribs in relief can be refused although they carry no force.
- **The stress at one point is not known.** In the thick ball `SOL-30` with bricks of 4 to 5 mm, the growth of the two radii and the mean stress of the inside face hold the 2 % of the
  case. The stress at one point does not: it is up to 5.1 times this tolerance in a cut brick, and up to 3.8 times in a whole one. About one point in eight is above the
  tolerance in a cut brick, and one in three in a whole one. The three grids do not see it. The result `StressFault` thus gives `StressAtOnePoint` in each brick of a cut
  solid. Row S8.6 must solve this before the app shows a highest stress.
- A support or a load that ends inside a face, between two lines of the grid, has no error.
- With no limit for the heap, the .NET runtime can hold 2.4 times the estimate before it collects. The program that uses this calculation gives the limit to the runtime (S8.9, S8.10).

- **Rounded parts.** Of 12 turned parts, these were good on all three grids before and after item 7. Corners of float32: box 11 and 12, L shape 8 and 12, tube of 16 sides 1 and 12, bar of 8 sides 4 and 12.
  Corners of 9 digits: 12 of 12 for box, L shape and tube. Corners of 6 digits: box 11, L shape 11, tube 5, bar 7; the others have the reason `TooRough`.
  Round parts with 7 decimal digits have this reason too: of 12, a tube of 60 sides 7, a ball 11, a cone 2 and a tube of 16 sides 1. With float32 these four have it 0, 1, 0 and 0 times. A step on a flat side that is lower than
  the rounding becomes flat.
- **A corner that is cut off by less than the rounding.** Of 1092 bars with such a corner, 15 had the reason `TooRough` or `TooNearALine`, and the others were cut to the right volume.
- The rounding can also give `CrossesItself` in place of `TooRough`, in two rare inputs: a box with corners of 4 digits, and a float32 part at 10,000 mm with a step of 1e-4 mm. There is no number.
- The judge compares each error with one finer grid only. These shapes had no judge: crossed notches, holes near a face, curved walls of many triangles, walls that are 10 to 20 degrees aslant, and
  fins that are a wedge.
- The search for thin walls grows with the square of the number of triangles: 1.6 seconds for 39,600 triangles and 11.7 seconds for 159,200. It starts only after the first look at the memory.

## Alternatives considered

- **Keep the pulled drawing as a second way**: it gives the same bricks as the general cut, thus it has no use.
- **Look for a thin place in each brick of the grid**: the filled part of a brick does not tell a thin neck from an edge. The surface tells it.
- **Refuse each solid with a thin place**: smaller bricks often see it.
