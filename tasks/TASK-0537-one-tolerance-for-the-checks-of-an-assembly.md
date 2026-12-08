---
id: 0537
title: One tolerance for the checks of an assembly, from the global length value
status: Done
phase: K33
opened: 2026-12-08
depends-on: [0536]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0050, 0060, 0182, 0188, 0191, 0192, 0194, 0200, 0206, 0210, 0215, 0225]
writes:
  create:
    - tasks/TASK-0537-one-tolerance-for-the-checks-of-an-assembly.md
    - docs/adr/0225-one-tolerance-for-the-checks-of-an-assembly.md
    - Engine.Core/Exact/LengthTolerance.cs
    - Engine.Tests/Queries/LengthToleranceTests.cs
  modify:
    - tasks/TASK-0537-one-tolerance-for-the-checks-of-an-assembly.md
    - docs/adr/0225-one-tolerance-for-the-checks-of-an-assembly.md
    - docs/adr/0182-the-pair-check-at-one-position.md
    - docs/adr/README.md
    - Engine.Core/Queries/CheckInterferenceQueryHandler.cs
    - Engine.Tests/Http/PoseSequenceTests.cs
    - docs/guides/agent-loop.md
    - docs/register.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0537 — One tolerance for the checks of an assembly, from the global length value

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K33 of `docs/roadmap.md`. G7 A of the review of 2026-12-06 (ADR-0213 items 5 and 6): one function computes, from the
global length value of the charter, the class of a contact, "parallel", "redundant" and the meaning of an intended contact.
Register entry R-0093: at a turned pose the rounding of the placements gave a joined contact the class `Overlapping` with a
volume near 1e-13 mm³, or `Apart` with a gap near 1e-15 mm. P11c2, P11d1, P11d2, P11e, P13a and K30a use the function.

## Goal

A joined contact at a turned pose is `Touching`, an overlap above the tolerance stays `Overlapping`, and each later check of
an assembly reads one tolerance.

## Scope (in)

1. `LengthTolerance` in `Engine.Core/Exact`: the global length value, the contact of a gap, the contact of an overlap,
   "parallel", "redundant" for two planes, and the meaning of an intended contact.
2. `CheckInterference` gives its class through the function, so `CheckPoses`, the preview and the travel checks that read the
   class follow it.
3. ADR-0225, which amends ADR-0182 item 3.
4. The tests of the function, and the test of the pose sequence: no joined pair changes its state.
5. The guide of the agent loop, section 9, and the close of R-0093.

## Scope (out)

- The use of "parallel" and "redundant" in a placement: P11c2 and P11d2 do it.
- The fault of an overlap of a joint pair: P11e.
- The contact at the lower limit of `CheckTravel` for a slider: it stays exact (ADR-0225, "Alternatives considered").
- A tolerance on an entity (anti-objective 13 of the charter).

## Acceptance criteria

- [x] The joined contacts of the pose sequence of `PoseSequenceTests` keep their state at each of the 20 poses.
- [x] The joined pairs of the walk of the SIXpack are measured (a local run with the robot files), and the result goes to
      the owner. The owner moved the SIXpack part of the acceptance to R-0098 on 2026-12-08.
- [x] A gap and a layer of 0.005 mm are a contact; a gap and a layer of 0.02 mm are not; a mesh pair whose triangles cross
      stays an overlap.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes.

## Decisions

The owner decided the row (G7 A of 2026-12-06). On 2026-12-08 the owner chose the value 0.01 mm and kept the rule of K27 for a
mesh pair whose triangles cross (ADR-0225, "Context"). The session chose the reference length of 10,000 mm and the mean
thickness of an overlap, as the recommended options. The owner can change these choices.

## Outcome

Status: Done · commit (the merge of the branch k33-one-tolerance) · v0.521

## Method

Mechanical: the constants, the two calls in `CheckInterference`, the record of the joined pairs in `PoseSequenceTests`,
            the index of the ADRs and the floor of the tests.
Judgement:  the mean thickness as the length of an overlap; the reference length of 10,000 mm; the measure of the SIXpack
            and the two questions to the owner; the rule of a crossing that was tried and removed.
Weakest:    a real overlap that touches the layer of a contact is measured with it ("Bad" of ADR-0225). The SIXpack was
            measured with a probe that is not in the repository, on one computer; the robot files are not in the repository.
Self-review: the session read its own staged diff before the commit: the function, the two calls in the check, the class of
            an overlap of a contact from the gap, the mesh path, the tests and the documents. It found the citations of
            ADR-0195 and ADR-0213 in the new code, which the gate refused, and removed them. It read ADR-0182, ADR-0210 and
            ADR-0213 items 5 and 6, not each ADR of the field `governed-by`, which the gate computes from the write set.

## Progress

- 2026-12-08: opened. `LengthTolerance`, the change of `CheckInterference`, and the tests. An injection of the exact rule
  (a gap of zero, a volume of zero) made the test of the pose sequence fail at pose 0: a joined pair changed its state.
- 2026-12-08: the SIXpack, in a local run with the robot files and a probe that was not committed: at each of the 5 poses of
  the walk, 22 joined pairs gave `Overlapping` from crossings and 6 gave `Apart` (3.5 mm). The exact intersections at pose 0
  have a mean thickness from 2.6e-8 mm to 0.0056 mm and took up to 37 s for one pair. A rule that ignored an end of an edge
  within the tolerance of the plane changed none of them, and the test of a box in a mesh cube showed why. The session asked
  the owner; the owner took 0.01 mm and the rule of K27, and the session removed that rule.
- 2026-12-08: two injections, each restored from its saved text and followed by a build: a gap of zero only made the tests
  of a gap, of a mesh gap and of the pose sequence fail; a volume of zero only made the tests of an overlap and of the pose
  sequence fail. A clean build has 0 warnings; `dotnet build 3DEngine.Android` passes; the tests give 2245, 399, 3 and 1107.
- 2026-12-08: run 48164875053 of `1bb16f35` passed each of its 7 jobs in attempt 2, after attempt 1 lost the gate on macOS. Closed at v0.521.
