---
id: 0587
title: A whole ring of a cylinder of the design is one cylindrical face in the STEP file
status: Done
phase: K6e
opened: 2026-12-19
depends-on: [0586]
governed-by: [0004, 0048, 0070, 0083, 0269, 0270]
writes:
  create:
    - tasks/TASK-0587-exact-cylinders-in-the-step-file.md
    - docs/adr/0270-exact-cylinders-in-the-step-file.md
    - Engine.Core/Export/StepRings.cs
    - Engine.Tests/Export/StepCylinderTests.cs
  modify:
    - tasks/TASK-0587-exact-cylinders-in-the-step-file.md
    - tasks/TASK-0586-the-name-of-a-body-in-the-step-file.md
    - docs/adr/0270-exact-cylinders-in-the-step-file.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Core/Export/StepExport.cs
    - Engine.Core/Export/StepRings.cs
    - Engine.Tests/Export/StepCylinderTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - 3DEngine.App/**
---

# TASK-0587 — A whole ring of a cylinder of the design is one cylindrical face in the STEP file

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K6 is "STEP export for the analytic subset". ADR-0070 keeps the surfaces of K5 for a later slice. The kernel holds a
cylinder as 64 plane facets, so a reader shows 64 faces for one hole. On 2026-12-18 the coordinator named this row as the next
row of the autonomous work.

## Goal

A program that reads a STEP file of the engine shows a whole hole or a whole shaft as one cylindrical face with its radius.

## Scope (in)

1. The search of the rings, with their conditions (ADR-0270 items 1 and 2).
2. The circles, the cylindrical face and the planes that the circles bound (item 3).
3. The description of the file (item 4).

## Scope (out)

- A cylinder that a cut opens, the cone, the sphere and the torus.
- The colour of a body.

## Acceptance criteria

- [x] A cylinder is two planes and one cylindrical face with two circles at the radius; a hole through a plate is a
      cylindrical face of the sense `.F.` with the circles as inner bounds; a moved cylinder has its circles at the new place
      (`StepCylinderTests`).
- [x] A cylinder that a box cuts on one side, a cylinder that a slab cuts in two, and a box over the rim keep plane facets.
- [x] A curve that the facets do not follow gives no ring.
- [x] In each file each edge is used twice, once in each direction, and each circle turns with its plane.
- [x] A file with no cylinder keeps its bytes: the hash of ADR-0070 item 1 does not change.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.571

## Method

Mechanical: the circles and the face from the curve of `KernelProjection.Curves`, through the writer of ADR-0070.
Judgement:  the conditions of a ring, and the fallback to planes for each other set of facets (ADR-0270 item 2).
Weakest:    no program of another vendor read a file with a cylindrical face; the tests read the text and check the topology.
            Two conditions (a partial loop and a vertex of another face) have no test that only they catch.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after K6d. The rings, the circles, the description, seven new tests, thirteen injections, ADR-0270 and
  ledger entry v0.571. Records the green run of TASK-0586. Closed at v0.571.
- 2026-12-19: run 50410245028 of the branch (`ffb65999`) passed on each job at attempt 1, and run 50411166350 of the merge
  `abf77d28` on `main`. Entry v0.572 records them.
