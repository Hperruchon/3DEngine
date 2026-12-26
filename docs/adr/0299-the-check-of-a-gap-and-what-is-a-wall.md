---
id: 0299
title: The check of the gap of a function, and what is a wall
status: Amended
topic: Geometry, assembly, calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0250', '0252']
amended-by: ['0303', '0403']
enforced-by: Design.Tests/Fits/CheckFitsTests.cs
notes: Row B1.2, TASK-0660. WallCaseTests holds item 2, WallAndGapLimitsTests holds item 1, and RoundFitsTests holds item 8 (row B1.3, TASK-0661). Another agent reviewed it (ADR-0289).
---

# ADR-0299 — The check of the gap of a function, and what is a wall

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A project holds the function of a gap (ADR-0298), and no query says if the gap is good. The check of ADR-0252 item 4 skipped two bodies
that touch, so a lid of a wrong width that rests on a floor passed. The rule of a wall of ADR-0250 item 3 took the crest of a bump, 0.4 wide
between two flanks at 90 degrees, for a thin wall. So a good box failed.

## Decision

1. **A contact in the limit of a gap (amends ADR-0252 item 4).** The check has the item of the smallest gap and one item for each pair
   that touches or overlaps. An overlap fails. A touch, or an overlap that the Document declares (ADR-0254), is undecided:
   its function decides, and `CheckFits` reads it.
2. **What is a wall (amends ADR-0250 item 3).** Two faces are a wall in one of two cases:
   1. their normals are at least 120 degrees apart;
   2. the segment is at their nearest place. The shortest vector v between the two whole faces is reached at one point or along one segment.
      The corners of the other faces cut this segment, and the middle of each part is tested. Each face that touches one end must have its
      nearest point to the other end there. This pair never splits.

   One face does not count in case 2: a face whose plane holds the two ends, when the two faces open from it by at most 60 degrees. A
   hollow that leans is thinnest at the end of the body, and the end face is such a face. Two points at most 1e-9 mm apart are one point,
   because the corners of a turned body have the rounding of a double.
   When v is reached at one point, a face can refuse the place and make no nearer pair that the search tests. Two examples are the oblique end of a
   body behind which a hollow leans, and an end that holds the two ends of the wall and opens by more than 60 degrees. The test is then made again inside each edge at this point, at 1/1024 of its length. No face may be
   nearer than the edge itself, and the wall has the length of v. If this test also fails, the answer of the body is not complete, so no limit passes.
   `CheckPrintMeasures` is now `CheckWallsAndGaps`, because it also serves wood and metal. No saved project holds the name of a query.
3. **The query `CheckFits`.** It gives one line for each function and the word of the whole, which is the word of the worst line. A list with no
   line is "not verified". A face that no body has, or that two bodies have, is "not verified", and the line names a lost face.
   No other face takes its place.
4. **The gap.** The faces must look at each other on a common area. The size is the width of the slot. The total gap is this width less the
   width of the part, and the line also gives the gap of each side. A gap or a width that changes by more than 0.000001 mm on the common area
   is "faces not parallel". A function that needs four faces and has two is "not verified". The line then gives the only opposite face of
   each body with the two widths, or nothing when there is none or more than one.
5. **The word.** A side below -0.000001 mm is an overlap, and it is refused. A gap outside the range is refused, with the difference. For
   `rest` the range is 0 to 0. `touch` is true up to 0.01 mm, and it does not decide. For `never-touch` the smaller side decides. `press` in
   its range and `lock-turn` are "not verified". `center` needs the middle of the part and of the slot at most 0.000001 mm apart. The line names
   what the word does not count, for example "the travel".
6. **What must also be true for "good".** Three tests of the two bodies:
   1. They overlap in no place out of the layer between two faces of a function that are in each other, over their common area. That layer is
      the fault of that function only.
   2. No round face that turns outward can be nearer than what decides: the largest side gap, or the minimum of `never-touch`. Its facets
      are inside its true surface, so the test adds their depth (ADR-0403 item 1). The design says which face is round, because a cut
      can leave one flat facet. Between two flat faces, the gap of each side counts along its own direction only, as in item 6.3. The true
      surface over a facet stays within the depth of the facet, and it stops at a flat face that meets a whole edge of the facet and turns away
      from it. Beside the direction, this surface must not go into the true surface of the other body: the largest depth of its
      round faces is added. For `never-touch`, the minimum counts in each direction too.
   3. No other place in the direction of the function has a smaller gap. A place with its own function counts too, because it also stops the
      movement. For `never-touch`, no place of the two bodies is nearer than the minimum.

   A limit of the work is "not verified".
7. **A pair with no function** has a line when the two bodies overlap, touch or are near. ADR-0303 gives the rule. No such line is "good". An
   excluded body has none.
8. **A hole and its shaft.** The function names two cylinders, one that turns toward its axis and one that turns away. The size is the
   diameter of the hole, and the total gap is this diameter less the diameter of the shaft. Each side has the half.
   1. The radius is the radius of the step that made the face. The facets only prove that the whole face is on this curve. If they do not, or
      if the face is a cone, a ball or a torus, the answer is "no known radius".
   2. The two axes are at most 0.000001 mm apart at each end of the common length, else "axes not in line".
   3. At one height at least, each face goes all the way round, else "not a whole turn". A hole that is open on one side along its whole
      length does not hold the shaft on that side.
   4. For "good", no other place of the two bodies has a smaller gap away from the axis. A face on the same axis has its true radius, but the
      wall of a hole has it only when it is clean (point 6). For `never-touch` each direction counts. Two other faces whose own function has
      a gap of this length or more do not count.
   5. Between the facets of a clean wall and its true circle, at the heights where the wall exists, the body of the hole has no material. A
      drawn overlap there is no overlap. An overlap between the two circles of a `press` is the fault of this function only.
   6. A wall is clean when no step can hide a part behind its facets. Two steps can do it: a step joins a part to the body of the hole, or a
      step takes a part away from the tool. The wall is not clean when this part comes inside the true circle, or when `MakeIndependent` froze
      the step. The answer is then "a part can be hidden by the facets of the hole".
   7. The test of item 6.2 leaves out a round face on the axis of a hole with its shaft, when point 4 holds for the length of that test. For a
      flat function other than `rest`, point 4 then counts each direction.

## Alternatives considered

- **Split a pair of case 2 as a pair of case 1.** The good lid then reaches the limit of the work (`docs/design/notes/wall-rule-trial.md`).
- **Test one end of the nearest segment only.** A hollow with a groove across it is then lost, and the answer is a false pass.
- **`rest` is good up to 0.01 mm.** The annex keeps this value for the word "touch". The stricter choice gives fewer words "good".
- **The smallest distance of the two bodies as the gap.** A good lid against one side then has the gap 0.

## Consequences

**Good:** the ten lids of the annex have their answers. The good box, the good lid and a pin have a complete answer.

**Bad:** a hole with a slot along its whole length is "not a whole turn", also when it holds the shaft. A round face that is near in the direction of the function,
and not on the axis of a hole with its shaft, stops the word "good", also when it has room. A part that a step puts inside the true circle of a hole stops the word "good" too, also when a later step takes it away.

## History

- 2026-12-25 · TASK-0660 · Written.
- 2026-12-25 · TASK-0661 · Item 8 is new: the gap of a hole and its shaft. Its point 7 changes the test of item 6.2.
- 2026-12-25 · TASK-0663 · `GetWallRange` asks the rule of item 2 too (ADR-0302). No change of a decision.
- 2026-12-25 · TASK-0664 · Amended by ADR-0303: item 7.
- 2026-12-25 · TASK-0811 · Amended by ADR-0403: the two depths of item 6.2.
- 2026-12-26 · TASK-1650 · Item 6.2: between flat faces, a round face counts along the direction of the function, and its true surface stops at the flat faces beside it (R-0200).
