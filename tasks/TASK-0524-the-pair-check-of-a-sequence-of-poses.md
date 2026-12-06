---
id: 0524
title: The pair check of a sequence of poses
status: Done
phase: K28
opened: 2026-12-06
depends-on: [0519]
governed-by: [0004, 0013, 0016, 0018, 0019, 0028, 0033, 0037, 0060, 0083, 0089, 0112, 0114, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0182, 0188, 0191, 0192, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0206, 0210, 0211, 0215]
writes:
  create:
    - tasks/TASK-0524-the-pair-check-of-a-sequence-of-poses.md
    - docs/adr/0215-the-pair-check-of-a-sequence-of-poses.md
    - Engine.Core/Queries/CheckPosesQuery.cs
    - Engine.Core/Queries/CheckPosesQueryHandler.cs
    - Engine.Tests/Queries/CheckPosesTests.cs
  modify:
    - tasks/TASK-0524-the-pair-check-of-a-sequence-of-poses.md
    - docs/adr/0215-the-pair-check-of-a-sequence-of-poses.md
    - Engine.Core/Queries/MeasureTarget.cs
    - Engine.Core/Queries/CheckInterferenceQueryHandler.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Tests/Hosting/DocumentWriteGateTests.cs
    - docs/diagnostics.md
    - docs/adr/0214-the-interaction-of-the-person-and-the-agent.md
    - docs/adr/README.md
    - docs/guides/agent-loop.md
    - docs/register.md
    - docs/roadmap.md
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0524 — The pair check of a sequence of poses

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K28 of `docs/roadmap.md`, step 2. Step 1 (TASK-0519) checks each pose of a gait with one proposal and its preview on a
fork. ADR-0207 item 6 adds a query `CheckPoses` only if a measure shows that step 1 is too slow. The measure of the SIXpack of
R37 shows more: the preview of one pose took about 20 s, and it gave no answer, because each pair that it gave was at the bound
of work of the preview before the pose.

On 2026-12-06 the owner answered "Finish now" to the question "Should I finish K28 step 2 and R37 now, or should R37 wait as
ADR-0214 says?".

## Goal

An agent checks the pairs of a sequence of poses in one query that changes nothing, and gets an answer for each pair of each
pose of the SIXpack.

## Scope (in)

1. The query `CheckPoses` (ADR-0215 items 1 to 5) and its code `E-CHECK-POSE-INVALID`.
2. The solid of a body at a placement that is not the placement of the Document (ADR-0215 item 2).
3. The tests: the answer of each pose is the answer of `SetJointValue` and `CheckInterference`, for bodies of the engine and
   for a mesh body.
4. ADR-0215, with item 6 that amends ADR-0214 item 6, and the order of the roadmap.
5. The guide, the register entry R-0095 and the ledger.

## Scope (out)

- R37 (TASK-0525).
- A faster pose check, or a query outside the lock of the session (R-0095).
- The path between two poses.

## Acceptance criteria

- [x] Each pose gives the faults and the near pairs of `SetJointValue` and `CheckInterference` at that pose, for bodies of the
      engine and for a mesh body, and the Document does not change.
- [x] The order of the values of a pose does not change the answer.
- [x] The margin clears a far pair, and an intended pair is not checked.
- [x] A pair above the limit of work has no answer, and the pose goes on.
- [x] A text of poses that is not valid is refused with its code.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner decided step 2 by the condition of ADR-0207 item 6, and the order by "Finish now" (ADR-0215 item 6). The session
chose items 1 to 5 of ADR-0215: the form of the text of the poses, the placements in memory, the margin of 1 mm, a limit of work
for each pair, and the shape of the answer. The owner can change them.

## Outcome

Status: Done · commit (the merge of the branch k28-check-poses) · v0.507

## Method

Mechanical: the pair check of `CheckInterference` (ADR-0206, ADR-0210); the placements of `JointTree` (ADR-0193).
Judgement:  a limit of work for each pair and not for each pose; the margin of 1 mm; the form of the text of the poses.
Weakest:    the time on the SIXpack is one local run on Windows, with the old order of the legs.
Self-review: the session read its own diff (Progress); two comments gave times that were no longer true, and the code cited
             ADRs whose affects field does not name it.

## Progress

- 2026-12-06: the measure of the SIXpack (28 bodies, 12 joints, a log of 68 entries, the native backend, one local run on
  Windows). One `CheckInterference` of the 28 bodies at rest stops at the limit after 7 s to 9 s. The preview of one pose of the
  walk took 18.6 s to 23.2 s, and each of the 48 pairs that it gave was in the state `limit` before the pose. The 378 pairs, each
  in its own check, took 238 s, and the most work of one pair was 51,727 tests.
- 2026-12-06: the first `CheckPoses` gave the answer of the rest pose for each pose. `KernelProjection.OfRecord` keeps a solid
  under a key with the placement of the record, but on a miss it builds the solid at the placement of the Document.
  `MeasureTarget.SolidOf` now places the shape of the body at the placement of the pose.
- 2026-12-06: with one limit of work for each pose, each pose of the SIXpack stopped after 8 to 13 pairs. Each pair now has
  its own limit. 5 poses of the walk took 205 s with the margin of 1 mm and 260 s with 5 mm, with no limited pair. Each pose
  gave two faults: each cap overlaps its front hip servo. The preview gave no fault.
- 2026-12-06: the branch `constraints-record-b` holds TASK-0523, ADR-0213 and v0.506, so this task takes TASK-0524, ADR-0215
  and v0.507.
- 2026-12-06: the full suite found four gates: the code was not in the schema of the diagnostics, the code cited ADR-0191,
  ADR-0193 and ADR-0206, governed-by was short, and the table of the write gate had no value for `poses`. Each is corrected; the
  write gate now runs `CheckPoses` with a turned pose.
- 2026-12-06: three injections, each restored from its saved text, made a test fail: the solid of a pose at the placement of the
  Document (two tests), a kept solid used after its body moved (three tests), and the state "limit" in the result of the example
  of the guide (the guide test).
- 2026-12-06: the session read its own diff. Two comments of the handler gave times that the measure no longer supports; the
  comment of `MeasureTarget` did not say what the error of `OfRecord` is; the comment of the mesh test named 45 degrees only.
  Each is corrected.
- 2026-12-06: run 47655980212 of `09f6d1c7` passed each of its 7 jobs in attempt 1, with the comparison of the determinism
  hashes. Closed at v0.507.
