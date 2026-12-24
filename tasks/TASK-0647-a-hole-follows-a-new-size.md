---
id: 0647
title: The triangles of a hole follow a new size of a box or of a cylinder
status: Active
phase: P0.295
opened: 2026-12-24
depends-on: [0646]
governed-by: [0004, 0054, 0055, 0059, 0076, 0083, 0089, 0112, 0181, 0188, 0190, 0191, 0193, 0198, 0227, 0245, 0246, 0262, 0263, 0265, 0275, 0279, 0286]
writes:
  create:
    - tasks/TASK-0647-a-hole-follows-a-new-size.md
  modify:
    - tasks/TASK-0647-a-hole-follows-a-new-size.md
    - Engine.Core/Features/FeatureList.cs
    - Engine.Core/Features/Regeneration.cs
    - Engine.Tests/Commands/HoleCommandTests.cs
    - Engine.Tests/Geometry/ManifoldTessellationTests.cs
    - docs/CURRENT-STATE.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/register.md
    - docs/roadmap.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
---

# TASK-0647 — The triangles of a hole follow a new size of a box or of a cylinder

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0198, item 6, says that a hole follows its face when an edit moves this face. After `SetBoxSize` or `SetCylinderSize`, the
code did not do it. The rebuild of a hole read the old size of the body. So the triangles kept the hole at its old height, with no
message. In a box of 20 mm × 20 mm × 10 mm with a blind hole, the height 20 mm gave a closed cavity in the box. The exact solid and
`GetMassProperties` gave the correct hole. The window and the STL file use the triangles.

An agent found this fault on 2026-12-24, while it wrote the small tests of P0.293.

The review of this task found a second fault in the same method. A box or a cylinder with a new size went back to its first size in
the triangles, when a later edit changed another part of the same body. ADR-0245, item 3, asks for the last size.

## Goal

The triangles, the exact solid and the volume agree after a new size.

## Scope

In: the graph that the rebuild of a hole reads, the size that each rebuild of a box or of a cylinder reads, and two tests.

Out: three other findings of these agents. They are the register entries R-0106, R-0107 and R-0108.

## Acceptance criteria

- [x] With a box, a cylinder and a hole in a hole, the bottom of the hole is 3 mm below the new top.
- [x] The volume of the triangles is the volume of the exact solid, and the body has no fault.
- [x] An undo puts the hole at its old height again.
- [x] A part with a new size keeps it when another part of the body changes, also after an undo and a redo.

## Outcome

See the ledger entry v0.631.

## Method

The tests came first. Without the correction, each shape failed: the box gave 7,894.14 mm³ in place of 7,915.31 mm³. In the second test
a box in a Union gave 5,080 mm³ in place of 8,682.36 mm³.
The correction gives the rebuild of a hole the graph of the edit, and it makes a box or a cylinder with a new size again in each rebuild that
reads it. The decisions were correct and the code was not, so ADR-0198 and ADR-0245 do not change.

An old project with one of these faults opens with the correct triangles. `docs/fr/choix-faits-sans-toi.md` tells it to the owner.

Self-review: the diff was read line by line. Another agent compared the triangles with the exact solid for about 15 kinds of edit. One
other reader of the old graph can run in a rebuild (`KernelProjection.OfRecord`), only for bodies that the edit does not change.

## Progress

- 2026-12-24: opened on the branch `p0295-hole-follows-the-size`.
- 2026-12-24: two reviews by another agent. The second one found no fault. Done at v0.631.
