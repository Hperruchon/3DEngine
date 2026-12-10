---
id: 0230
title: The closed forms that place a body from several planar parents, proved by tests before the record of planar
status: Accepted
topic: Geometry, assembly
date: 2026-12-10
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Engine.Core/Commands/PlanarForms.cs
  - Engine.Tests/Commands/PlanarFormsTests.cs
enforced-by: Engine.Tests/Commands/PlanarFormsTests.cs
notes: P11d1. G6 A of 2026-12-06 and ADR-0213 item 4 give the row; the owner took the recommended option of two questions on 2026-12-10.
---

# ADR-0230 — The closed forms that place a body from several planar parents, proved by tests before the record of planar

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0213 item 3 gives the kind `planar`: a face of the child on a face of the parent. It fixes the distance along the normal
and two tilts, and it leaves two moves along the face and one turn about the normal. Its record stores the three free values
(two distances, and a turn as a cosine and a sine), an offset along the normal, and the alignment. ADR-0213 item 4 lets a body
take `planar` constraints from several parents. One pass places each body with closed forms: a constraint that fixes a free
degree of freedom places, the others are checks, and each degree of freedom that stays free takes its value from the first
constraint, projected onto the set that the other constraints allow. G6 A of 2026-12-06 asks for a proof of these closed forms
with tests, before row P11c2 fixes the record of `planar`. ADR-0225 gives the global length value of 0.01 mm, the test
"parallel" (a sine of at most 1e-6) and the test of the same length.

On 2026-12-10 the owner took the recommended option of two questions:

- **Q1 A:** the code goes into `Engine.Core` as an internal class with no caller until P11d2, so the determinism gate scans it.
- **Q2 A:** when the second face fixes the turn but cannot hold, the turn brings it nearest to its target, and the constraint
  gets the state "fails". The edit is not refused.

## Decision

1. **The input (Q1 A).** `PlanarForms.Place` takes the place that the first constraint gives and the list of the constraints in
   the order of the log. Each constraint gives the point and the normal of the face of the child, in the frame of the child; the
   point and the normal of the face of the parent, in the Document with the parent placed; the alignment; and the offset along
   the normal of the parent. The class is internal in `Engine.Core/Commands`, and no command calls it before P11d2.
2. **The turn.** The first constraint turns the normal of its child face onto its target: the normal of the parent, negative for
   the alignment "opposite". The first later constraint whose child normal and target are each not parallel to the first ones
   fixes the turn about that target. The turn maps an orthonormal basis of the two child normals onto the basis of the two
   targets: the first vector exact, the second the part across the first. So the first constraint holds exactly, and the second
   normal is as near to its target as a turn about the first target can make it (Q2 A). With no such constraint, the turn of the
   first place stays, and one turn is free.
3. **The move.** The point of the first child face stays where the first place puts it, with the turn of item 2; that gives the
   start. In the order of the log, a constraint whose parent normal is not in the span of the normals before it fixes one move,
   up to three. A normal is in the span of one normal when the two are parallel, and in the span of two normals when it is
   parallel to its own part in their plane. The move is the point nearest to the start where each such face is at its offset:
   - one plane: the foot of the perpendicular from the start;
   - two planes: the start plus a part of each normal, from the 2 by 2 system of the dot products of the two normals;
   - three planes: their common point, by Cramer's rule.
   Each move that no constraint fixes keeps the value of the first place. The forms read no axis of the Document.
4. **The states.** Each constraint places, holds or fails. It fails when its child normal, turned, is not parallel to its target
   in the same sense, or when its face is not at its offset within the global length value (ADR-0225 items 4 and 5). Else it
   places when it fixed the turn or a move, and holds when it did not. A failed constraint does not change the place, and no
   edit is refused (ADR-0213 item 4). The result gives the count of the free turns (0 or 1) and of the free moves (0 to 2).
5. **Determinism.** Each step uses `+`, `-`, `*`, `/` and `Math.Sqrt` on doubles, in a fixed order. The quaternion of the
   result comes from the matrix of the turn through `JointTree.Placement`. The determinism gate scans the file (Q1 A).
6. **The fields of the record.** The forms read, for each constraint, its two connectors, its alignment and its offset; they read
   the free values of the first constraint only, through its place. So the fields of ADR-0213 item 3 are enough for several
   parents, and P11c2 adds no field for them. The free values of a later constraint are not read: they do not fix a degree of
   freedom (ADR-0213 item 4).

## Alternatives considered

- **The code in the test project (Q1 B).** P11d2 would move it into `Engine.Core`, and the gate would scan it only after the move.
- **A refusal for a turn that cannot hold (Q2 B).** A later command would refuse the edit with a new code. ADR-0213 item 4
  refuses no edit for a failed check, and a board that is not square would then have no place.
- **The body origin as the start of the move.** The start would then depend on where the shape of the child puts its origin. The
  point of the first face is a place that the person chose.

## Consequences

**Good:** P11d2 gets closed forms that a test proves, and P11c2 knows that its record needs no field for several parents. The
place of a body that three faces fix does not depend on the place of the first constraint.

**Bad:** the code has no caller until P11d2. A turn that two faces fix comes from the first two such faces in the order of the
log, so a third face that is not square to them fails, even if it fits the other two better.

**Next:** P11c2 adds the kind `planar` and its record, and P11d2 calls these forms in its pass.

## History

- 2026-12-10 · TASK-0542 · Accepted: the answers Q1 A and Q2 A of the owner of 2026-12-10. Shipped at v0.526.
