---
id: 0516
title: The class of a mesh pair from crossings
status: Done
phase: K27
opened: 2026-12-05
depends-on: [0493, 0514]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0182, 0188, 0191, 0192, 0194, 0200, 0206, 0210]
writes:
  create:
    - tasks/TASK-0516-the-class-of-a-mesh-pair-from-crossings.md
    - docs/adr/0210-the-class-of-a-mesh-pair-from-crossings.md
    - Engine.Core/Queries/MeshCrossings.cs
    - Engine.Tests/Queries/MeshCrossingsTests.cs
  modify:
    - tasks/TASK-0516-the-class-of-a-mesh-pair-from-crossings.md
    - Engine.Core/Queries/CheckInterferenceQuery.cs
    - Engine.Core/Queries/CheckInterferenceQueryHandler.cs
    - Engine.Tests/Commands/PlaceBodyTests.cs
    - docs/adr/0182-the-pair-check-at-one-position.md
    - docs/adr/README.md
    - docs/guides/agent-loop.md
    - docs/register.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
---

# TASK-0516 — The class of a mesh pair from crossings

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K27 of `docs/roadmap.md`: the class of a pair with a mesh body without the exact boolean. The measure of P0.209 (TASK-0514,
R-0091) found that one check of the 7 SIXpack files spent 179,307 tests and was refused after 83.4 s, because each test of an
overlap of two meshes in the exact intersection takes from 0.39 to 1.69 ms. A pair with no volume is a new meaning of the result
of `CheckInterference`, so the session stopped and asked two questions, and the four questions of R-0091 waited for an answer.
On 2026-12-04 and 2026-12-05 the owner took the recommended option for each one (ADR-0210, section Context).

## Goal

One check of the 7 SIXpack files gives a class for each pair, within the limit of work and in less than 12 s, with the same
answer on each platform.

## Scope (in)

1. ADR-0210: the basis `Crossings`, the evidence of a crossing, the test of a body inside the other, the exact path in the other
   cases, the counts of the work, and the amendments of ADR-0182 items 3, 4, 6, 8 and 10.
2. `MeshCrossings`: the walk of the evidence over the two trees of boxes, and the test of a point inside by the parity of a ray.
3. `CheckInterferenceQueryHandler`: the steps of ADR-0210 items 2 to 4 before the exact intersection for a pair with a mesh body.
4. The tests: each class compared with `PlanarBoolean.Intersect`, on `testdata/stl/bracket.stl` and on small closed meshes.
5. The agent guide, R-0091 closed with the answers of the owner, and the row of the message of `E-MESH-UNSUPPORTED` (R-0091 Q2 A).

## Scope (out)

- A volume of an overlap from crossings: the owner chose no volume (K27 Q1 A).
- The message of `E-MESH-UNSUPPORTED` for a triangle with no plane: a P0 row after K27 (R-0091 Q2 A).
- A new limit of the count of pieces (R-0091 Q3 A).
- A faster exact intersection in `Engine.Kernel`.

## Acceptance criteria

- [x] The tests of `MeshCrossingsTests` pass: crossings in a general turn, a flush offset, a contact on a face, a body inside
      the other, a pair apart in shared boxes, the exact path for a contact, a mesh and a native box, the class of each pair
      the same as the class from `PlanarBoolean.Intersect`, and the count of work.
- [x] One check of the 7 SIXpack files gives a class for each pair, within the limit of work and in less than 12 s, on the
      computer of the owner (R-0091 Q4 A).
- [x] An injection in each rule of the evidence, of the test of a point inside and of the nested body makes a test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes with the
      same determinism hash on each platform of the pipeline.

## Decisions

The owner made the decisions of ADR-0210 (K27 Q1 A and Q2 A, R-0091 Q1 A to Q4 A). The session chose the two kinds of evidence,
the test of the first vertex of the first polygon, the six directions of the ray, and the exact path for each case that the
evidence and the gap do not decide. The owner can change these choices.


## Outcome

Status: Done · commit (the merge of the branch k27-mesh-crossings) · v0.499

## Method

Mechanical: the walk of the evidence as the walk of the gap of K24; the tests of the check as `CheckInterferenceQueryTests`.
Judgement:  the two kinds of evidence; the test of the first vertex of the first polygon; the six directions of the ray; the
            walk of evidence before the gap; one count for the boxes of the polygons of a pair of leaves.
Weakest:    the margin of the SIXpack check is small (143,903 of 150,000 tests), and a contact of two meshes costs more work
            (R-0092); material of zero thickness can give Crossings where the exact path gives Touching.
Self-review: a review agent that did not write the change read the diff (Progress); this task corrected its findings or
            recorded them in ADR-0210 and R-0092, and measured the two that it did not change.

## Progress

- 2026-12-04: the owner answered K27 Q1 and Q2 and R-0091 Q1 to Q4 with the recommended option.
- 2026-12-05: the code. The existing tests of the pair check, the travel, the preview and the lamp pass with no change. One check
  of the 7 SIXpack files (`ENGINE_ROBOT_FILES` with the SIXpack files only) gives 10 pairs apart and 11 overlapping, with
  143,903 tests in 5,451 ms (before: refused after 179,307 tests and 83.4 s). Body × Lid takes 1,436 ms (before: 24,774 ms).
- 2026-12-05: ADR-0210 and 13 tests in `MeshCrossingsTests`. The class of each pair of the bracket and a mesh cube at 31 places is
  the class of the exact intersection of the kernel.
- 2026-12-05: 18 injections, each built and run, then the file restored from its saved text. Each one made a test fail with no
  compile error:
  - in `Pierces`, a point on an edge of the polygon counts: 2 tests;
  - the evidence with no edge of the second side, or of the first side: 1 test each;
  - the evidence with no shared area: 1 test;
  - `SameSide` accepts opposite normals: 1 test;
  - `Separates` with a vertex on the line that does not separate: 1 test;
  - `Inside` counts a hit behind the point: 3 tests;
  - `Inside` counts a hit on an edge as a crossing: 1 test;
  - `Inside` uses a ray in the plane of a polygon that it meets: 1 test;
  - the volume, or the box, of the outer body for a nested body: 2 tests, 1 test;
  - the test inside at a gap of zero: 1 test;
  - the test inside for a body of more shells: 1 test;
  - only A inside B: 2 tests;
  - the basis `Guaranteed` for a crossing: 4 tests;
  - no count of the work of a pair of pieces, or of a test inside: 1 test each;
  - `Within` always true: 1 test (the work of the two orders).
  The first run left four injections with no failed test: each direction of `Pierces` alone, the ray in a plane, and `Within`.
  Three tests now hold them: a bar through a cube, a triangle in the plane of the first ray, and the work of the two orders.
- 2026-12-05: the full test run found that this task changes one test on purpose. `PlaceBodyTests` read the shared volume of
  a placed mesh cube and a native box that crosses it. A crossing now gives no volume (ADR-0210 item 1). So the other body is
  now a mesh cube of 1 that is inside the cube only in its place, and the check gives the exact volume 1.
- 2026-12-05: a review agent that did not write the change read the diff. It found no false class for a closed surface, and no
  fault of determinism. Its findings, and what this task did:
  - Medium: ADR-0210 said that each pair with a native body keeps the exact path; a native body that crosses a mesh body gives
    `Crossings`. Corrected in items 4 and "Good".
  - Medium-low: material of zero thickness, which `Brep.Valid` accepts, can give `Crossings` where the exact path gives
    `Touching`. Recorded in "Bad" of ADR-0210.
  - Medium-low: a contact of two meshes now walks for evidence before the exact path. Measured: the bracket and a mesh box
    flush on it count 7,843 tests in about 233 ms, against 158 tests in about 178 ms. Recorded in ADR-0210 and in R-0092.
  - Low: the walk of evidence does not count the boxes of two polygons in two leaves. Measured: with each counted as 1, the
    SIXpack check counts 180,049 tests and is refused. Not changed: the test of a pair of leaves holds at most 4 × 4 such
    boxes, so the count stays a bound. ADR-0210 item 5 says so, and the owner can change it.
  - Low: the comments of two tests said more than their asserts prove; the native box inside the cube and the work of the two
    orders. Corrected.
  - Low: the K27 row, the comment of the steps in the handler, "a mesh with holes in its triangles", and three long sentences.
    Corrected.
- 2026-12-05: a test of the order with the gap first: Body × Lid counts 54,096 tests in place of 41,053, and the SIXpack check
  is refused. The walk of evidence stays first.
- 2026-12-05: the last run of the SIXpack check gives 10 pairs apart and 11 overlapping, with 143,903 tests in 3,320 ms.
- 2026-12-05: run 47547844528 of `d4250b02` passed on each job, with the same hash on each platform of the pipeline. Closed at v0.499.
