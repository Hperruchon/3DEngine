---
id: 0859
title: A short and shallow overlap on the way is not verified
status: Accepted
topic: Geometry, assembly, checks
date: 2026-12-26
supersedes: []
superseded-by: []
amends: [0200, 0239]
amended-by: []
enforced-by: Design.Tests/Queries/ShallowPassageTests.cs, Design.Tests/Fits/CheckFitsTests.cs
notes: TASK-1705, R-0201. The owner can change item 1 later.
---

# ADR-0859 — A short and shallow overlap on the way is not verified

## Context
The checks know a catch only when the lid commands made it (ADR-0618, item 6). A good lid with a drawn catch was "refused" after 0.665 mm. A far
round face made the gap of the bits "not-verified" (R-0201).

## Decision
1. The app does not learn to understand a drawn catch. At a shallow passage, `CheckTravel` and `CheckAssemblyOrder` say "not-verified",
   never "good". They name the two parts and the tool "Held by a catch".
2. A shallow passage is an overlap of the moving body with a still body, with each of these conditions:
   a. The way is clear before it and clear after it.
   b. Its length along the way is at most 10 mm, and at most half of the shorter of the two bodies along the way.
   c. Each piece of it has one direction across the way, with all its faces on one side from one body and on the other side from the other.
   d. Its extent in that direction is at most 1.125 mm, the deepest catch that the lid tool makes.
   e. Two pieces that press one body from two opposite sides find air in that body, on the line between them, for the two extents together.
3. Each other overlap is a true obstacle: "refused". So is an overlap whose work passes its limit. The order keeps a stop that it knows when no sweep finds one as near.
4. After a passage the way goes on, so a later obstacle gives its own distance. The search starts one clear sample before the overlap.
5. Proof of 2c: a line across the way enters the overlap by one body and leaves it by the other, so a bend by the extent parts them.
   A pin that hits a wall, or a ring in a tight hole, has the two sides of one body: no bend helps. Proof of 2d: between two events of the
   exact sweep the corners of the overlap move in lines, and the extent is convex. The two ends of the interval give its maximum.
   Proof of 2e: a solid body between two pieces cannot leave both. Only the slits beside its arms can take the two bends.
6. Two bodies from one cut of a lid with a catch, and their copies, keep ADR-0618. The other bodies of a joint keep their samples.
7. In `CheckFits`, each facet of the other body counts the depth of its own round face only: the true surface is that near to a facet of its
   face. A near round face still counts. Not covered: a flat face in the plane of a facet, with a common edge. No tool makes one.

## Consequences
- A small true stop, such as a drawer lip of at most 1.125 mm, was "refused" and is now "not-verified". Two hooks that grip a solid box from outside stay "refused".
- Item 2 against a judge of cells: 1,100 random boxes. The order agrees with each one. `CheckTravel` said "good" at two overlaps of 0.75 and
  0.875 mm of way, between two samples of 1 mm: an old limit (`docs/limits.md`). The order finds them.
- Item 7 against the true circles: 660 random pockets, no false "good". 12 answers became "good", each with a far round face.
- Not taken: to understand a drawn catch (a wrong guess of its force gives a false "good"), and a limit of depth only.
