---
id: 0225
title: One tolerance for the checks of an assembly, from the global length value of the charter
status: Amended
topic: Kernel, queries, assembly
date: 2026-12-08
supersedes: []
superseded-by: []
amends: ['0182']
amended-by: ['0226']
affects:
  - Engine.Core/Exact/LengthTolerance.cs
  - Engine.Core/Queries/CheckInterferenceQueryHandler.cs
  - Engine.Tests/Queries/LengthToleranceTests.cs
  - Engine.Tests/Http/PoseSequenceTests.cs
enforced-by: Engine.Tests/Queries/LengthToleranceTests.cs
notes: K33. ADR-0213 items 5 and 6 and G7 A of 2026-12-06 give the row; the owner chose the value and the rule of a mesh pair on 2026-12-08.
---

# ADR-0225 — One tolerance for the checks of an assembly, from the global length value of the charter

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The charter allows "one global length value and one chord value for tessellation", and anti-objective 13 refuses a
tolerance on an entity. The code had no global length value. The pair check `CheckInterference` decided each class on exact
rationals (ADR-0182 item 3): a gap of zero was `Touching`, and any volume above zero was `Overlapping`.

A joint joins two bodies at a contact. At a turned pose the placements of the two bodies round in doubles, so the two faces of
the contact are not exactly in one plane. Register entry R-0093 records the result in the pose sequence of K28: the pair got
`Overlapping` with a volume of 1.6e-13 mm³, `Apart` with a gap of 2.2e-15 mm, or `Touching`. Such a pair has `fault` false,
but the list of the changed pairs of a preview holds this noise, and an agent that reads the class is wrong.

The later rows need the same decision. P11d decides "parallel" and "redundant" for the constraints of several parents
(ADR-0213 item 5). P11e makes an overlap of a joint pair a fault again (ADR-0213 item 6), so the noise would become a fault.
P13a gives an intended contact a meaning, and K30a measures the smallest gap. G7 A of the review of 2026-12-06 puts one
function before all of them.

The session measured the joined pairs of the walk of the SIXpack, in a local run with the robot files and a probe that was
not committed. At pose 0, 22 joined pairs are meshes whose triangles cross, and the check gave them `Overlapping` with the
basis `Crossings` (ADR-0210). Their exact intersections have a mean thickness from 2.6e-8 mm to 0.0056 mm, for example
0.49 mm³ over 178 mm² for a bracket and its leg. These overlaps come from the STL files, with their coordinates of 32 bits and
the facets of their curves, and not from the rounding of a turn. The exact intersection of one pair took up to 37 s and
16,009 tests, and the 22 pairs took about 190 s. On 2026-12-08 the owner answered two questions:

| Question | Answer of the owner |
| --- | --- |
| The global length value | 0.01 mm. |
| A mesh pair whose triangles cross | The rule of K27 stays (ADR-0210 item 2, K27 Q2): the pair is `Overlapping` with the basis `Crossings`. The SIXpack part of the acceptance of K33 goes to a register entry for P11e. |

## Decision

1. **The global length value.** `LengthTolerance.Length` in `Engine.Core/Exact` is 0.01 mm (the owner, 2026-12-08). It is
   the default gap of a contact of `CheckTravel` (ADR-0195 item 1). The rounding of a placement moves a point by about
   1e-13 mm, and the joined overlaps of the SIXpack have a mean thickness of at most 0.0056 mm, so both are below the value.
   A 3D printer works to about 0.1 mm, so the value is below each gap that a print can make. `HoleTool.Tolerance`
   (ADR-0198 item 3, 1e-6 mm) is a test of the exactness of a command, not a check of an assembly, and does not change.
2. **The class of a gap.** A pair whose exact minimum distance is at most `Length` is `Touching`. The test compares the exact
   square of the gap with the square of `Length`. The gap keeps its value, so a contact can give a gap of 0.005.
3. **The class of an overlap.** An overlap whose mean thickness is at most `Length` is a contact, and its class comes from
   the gap, as in item 2. The mean thickness is twice the exact volume of the intersection divided by the area of its
   boundary. A layer of thickness t between two faces that touch has the mean thickness t. The area is the sum of the areas of
   the polygons, each the root of the exact square of half its Newell normal, in the order of the polygons. A thicker overlap
   stays `Overlapping`, with its volume and its box. A pair with a mesh body whose triangles cross stays `Overlapping` with the
   basis `Crossings` (ADR-0210 item 2, the owner, 2026-12-08): the crossings give no thickness, and the exact intersection of
   such a pair costs up to 37 s. A pair with a mesh body and no crossing takes the exact path of this item, and its gap takes
   item 2.
4. **Parallel.** Two directions are parallel when the sine of their angle is at most `Sine`, 1e-6:
   |a × b|² ≤ Sine² |a|² |b|². `Sine` is `Length` divided by the reference length of 10,000 mm. So two lines along parallel
   directions that start at one point are at most `Length` apart after 10 m, which is larger than each model of the charter.
   The dot product gives the sense: the same or the opposite.
5. **Redundant.** Two lengths are the same when they differ by at most `Length`. Two planes n · x = c are redundant when
   their normals are parallel and the places c / |n| are the same, with the sign of the sense. With parallel normals and two
   places they conflict.
6. **An intended contact.** An intended contact holds when the class of its pair is `Touching`. P13a stores the intended
   contacts; this item gives their meaning.
7. **One place.** Each check of an assembly that decides a contact, "parallel" or "redundant" calls `LengthTolerance`. P11c2,
   P11d1, P11d2, P11e, P13a and K30a cite this record.
8. **Determinism.** The test of item 2 is exact. The mean thickness, items 4 and 5 use `+`, `-`, `*`, `/` and `Math.Sqrt` on
   doubles in a fixed order, so each platform gives the same answer (CLAUDE.md, determinism rules 1 to 4). No class enters
   the log: a check is a query.

This record amends ADR-0182 item 3: the classes `Touching` and `Apart` and the class `Overlapping` read the global length
value. ADR-0182 items 4 to 10 do not change.

## Alternatives considered

- **Accept the noise (G7 C).** Refused by the owner: P11e would then report a fault for each joined contact at a turned pose.
- **1e-6 mm.** Refused by the owner: it removes the rounding of a turn, but each joined pair of the SIXpack stays an overlap.
- **The exact intersection of a mesh pair whose triangles cross, for a joint pair or for each pair.** Refused by the owner: it
  costs up to 37 s for one pair of the SIXpack, and for each pair it breaks the acceptance of K27 (7 SIXpack files in less
  than 12 s).
- **A crossing only when the two ends of the edge are more than `Length` from the plane.** Tried and refused: a long edge of
  a box that enters a mesh through a side face has its two ends far from that face, so a layer of 0.005 mm stays a crossing.
- **A tolerance for each joint or each body.** Refused: anti-objective 13 refuses a tolerance on an entity.
- **The smallest side of the box of the overlap.** Refused: the box of a thin layer on a turned face is large on each axis.
- **The volume alone.** Refused: a volume has no length, so a limit on it depends on the size of the contact.
- **The overlap in parts that do not touch, each with its own mean thickness.** Not done: a real overlap that touches the
  layer of a contact is one part with it, so the parts do not remove the weakness in "Bad", and they add code.
- **The contact at the lower limit of a slider in `CheckTravel`.** It stays exact. A layer of noise there gives a first contact
  at 0, and a gap of noise gives a first contact at that gap, so the answer changes by at most the noise. P11e changes
  `CheckTravel`.
- **A reference length from the size of the bodies.** Refused: the limit of "parallel" would then change with an edit of an
  unrelated body.

## Consequences

**Good:** a joined contact of two exact solids at a turned pose is `Touching` at each pose, so the changed pairs of a
preview hold no noise. Each later check reads one value, as the charter says.

**Bad:** a real overlap that touches the layer of a contact is measured with it. The mean thickness of the two is about the
volume of the real overlap divided by the area of the layer, so a real overlap of a volume below about `Length` × the area of
the layer is a contact. For a contact of 100 mm by 100 mm that is 100 mm³. A gap of at most 0.01 mm is a contact, so a check
does not report a gap that small as apart; K30a measures the gap itself. The joined pairs of the SIXpack stay overlaps from
crossings (R-0098), so P11e must decide them before an overlap of a joint pair becomes a fault.

**Next:** P11c2, P11d1 and P11d2 use items 4 and 5; P11e and R49 use items 2 and 3; P13a uses item 6; K30a uses item 1.

## History

- 2026-12-08 · TASK-0537 · The record: the global length value, the classes of a contact and of an overlap, "parallel",
  "redundant" and an intended contact (row K33, G7 A of 2026-12-06, the answers of the owner of 2026-12-08).
- 2026-12-08 · TASK-0537 · Shipped at v0.521.
- 2026-12-09 · TASK-0538 · ADR-0226 item 9 amends item 6: P13b, not P13a, stores the intended contacts that no joint declares.
