---
id: 1616
title: A shape has its volume, its centre and its inertia
status: Done
phase: S2.2
opened: 2026-12-25
depends-on: [1610, 1612, 1615]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0275, 0289, 0290, 0291, 0292, 0801]
writes:
  create:
    - tasks/TASK-1616-the-inertia-of-a-shape.md
    - Design.Core/Queries/MeshSolidCheck.cs
    - Design.Core/Queries/ShapeMoments.cs
    - Design.Mechanics/BodyMass.cs
    - Design.Tests/Mechanics/InertiaTests.cs
  modify:
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/SmallMathsTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/diagnostics.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/Determinism/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1616 — A shape has its volume, its centre and its inertia

## Context

The row S2.2 of `docs/design/order.md`. The row S2.3 waits for it: the effort of a joint needs the mass, the centre and the inertia of each part.

## Goal

`Design.Core` calculates the volume, the centre and the inertia of a body with exact sums, and `Design.Mechanics` turns, moves and adds masses.

## Scope (in)

- The sums of `docs/design/sheets/pieces-reliees.md`, section 3.4, for a solid of the kernel and for a closed STL file.
- The reason when a body has no inertia: an open mesh, a mesh that is closed and is not one solid, or too many triangles.
- The mass in kg, given by the caller: it scales the inertia.
- In the module: another frame, another point, and two bodies as one.
- One fixed hash of the results in a unit test.
- The closed files of his robots, when `ENGINE_ROBOT_FILES` names their folder. It names none on this PC: pas essayé sur son robot.

## Scope (out)

- The query `GetInertia`, the typed mass, the density, and the low and the high value: S3.1.
- The tree and the needed effort: S2.3. The numbers of a whole project: S3.4.
- The pair check: it still takes a mesh whose shell crosses itself (ADR-0182, "Bad").
- A good file with a corner in the middle of an edge, and two good bodies that share an edge: they are refused, and the reason names this.

## Acceptance criteria

- [x] MOT-15 and MOT-15b have each answer, and no planted number.
- [x] A tetrahedron has its exact numbers, near the origin and far from it.
- [x] The bracket without its first triangle has no inertia, with the reason.
- [x] A closed mesh that counts a volume two times, or takes a volume away from nothing, has no inertia, with the reason.
- [x] The mass of a shape that moved is the mass of the shape, moved by the module.
- [x] One fixed hash holds the bits.
- [x] Each planted error makes a test fail.

## Progress

- 2026-12-25: the sums, the module part and their tests exist. Left: the planted errors, the review, the lists, the checks.
- 2026-12-25: the review found closed STL files with a false inertia and no reason. `MeshSolidCheck` now refuses them. The numbers are those of the
  shape before its placement. Of 68 faults planted in the code, 67 made a test fail. The other one changes only the time.
  Left: the second look at this correction, the lists, the checks.
- 2026-12-25: the second look found no false number. A round hollow no longer needs the slow intersection, and each reason is true. Of 83 planted
  faults, 81 made a test fail. The two others change only the time. Left: the close.
- 2026-12-25: the task is done.

## Outcome
Status: Done · commits b64ec701, 0c5091cc, 8dd8e1c2 and the commit that closes this task · v0.678

## Method
Mechanical: the sums, the units, the lists, the roadmap, the ledger.
Judgement:  what a closed mesh must prove before it gets a number. The sheet names the open mesh only. The proof has three parts: each edge has its partner,
no shell crosses itself, and an equation of volumes says that no point is inside two times or less than zero times. The moments are those of the shape
before its placement, because a placement rounds the points of a mesh, and then an edge can lose its partner.
Weakest:    the time. A file of 39,600 triangles needs about 19 s in a debug build. `GetInertia` (S3.1) must keep the numbers of a shape, or run as a long
calculation. S3.1 must also choose what it says about a round body, whose facets give 0.16 % less volume for a cylinder of 64 sides.
Four low findings stay. A disc of 1,000 sides whose flat faces are fans from the rim passes the limit of the tests. The instance of a closed STL file is
refused with `E-GEOM-FACES-FAILED`. Sizes near 1e-110 mm or 1e70 mm give no finite number. No test holds the values of the two limits.
Self-review: a fresh agent reviewed the diff and calculated MOT-15 and MOT-15b again with whole numbers: its numbers agree. It found 1 critical, 1 high,
3 medium and 6 low findings. The critical one: a cube with a turned-over cube beside it gave a volume of 875 and a negative inertia. Its second look, at
the correction only, tried 74,000 random meshes and found no false number. It found 4 medium and 5 low findings, and they are corrected or named here.
Nobody else read this last correction. A judge of 6,000 random groups of boxes, counted cell by cell, found no false number after it: 791 of 1,009 good
groups got their number, and the checks of the edges refused the others. The judge is not in the repository.
