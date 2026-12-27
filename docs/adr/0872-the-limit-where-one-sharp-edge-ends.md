---
id: 0872
title: The limit place of a point where one sharp edge ends is calculated on its ring
status: Accepted
topic: Geometry, free form
date: 2026-12-27
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/FreeForm/FreeSkinTests.cs
notes: TASK-1730. Rule R1 does not change after the first saved log, so this choice comes before it.
---

# ADR-0872 — The limit place of a point where one sharp edge ends is calculated on its ring

## Context
The sheet `forme-libre`, section 3.1, gives three limit masks: smooth, 2 creases and corner. It names no mask for a point with one sharp
edge. The smooth mask is false there: on a cube of 40 mm the place of the point moved by 0.28 mm between level 2 and level 7.

## Decision
1. The code follows the point and its ring (the ends of its edges and the opposite corners of its faces) with the refinement rules of the
   sheet, 100 times. The ring at one step gives the ring at the next step, so no other point is necessary.
2. The ring is held as steps from the point. It becomes at least a third smaller each time (measured: factor 0.462 for 3 edges, 0.654 for 1,000 edges),
   so after 100 times the rest is below the last bit.
3. A crease from 1 to 4 does not need this, because the limit is taken where these creases are used up.
4. The factor c of rule R1 keeps the table of the sheet for faces with more than 4 corners. The distance to a finer mesh was at most 1.20 times
   the deviation, and the smallest factor is 1.5.

## Consequences
- The place is the same at each level. The number of repeats is a part of rule R1 and does not change after the first saved log.
- The cases C1 to C6 have no such point, so their numbers do not change.
- Not taken: to refuse one sharp edge alone (a person can want a fold that fades out), and to keep the smooth mask with a written limit.
