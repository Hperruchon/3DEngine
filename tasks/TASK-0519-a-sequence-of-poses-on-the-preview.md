---
id: 0519
title: A sequence of poses on the preview
status: Done
phase: K28
opened: 2026-12-05
depends-on: [0518]
governed-by: []
writes:
  create:
    - tasks/TASK-0519-a-sequence-of-poses-on-the-preview.md
    - Engine.Tests/Http/PoseSequenceTests.cs
  modify:
    - tasks/TASK-0519-a-sequence-of-poses-on-the-preview.md
    - docs/guides/agent-loop.md
    - docs/register.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
---

# TASK-0519 — A sequence of poses on the preview

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K28 of `docs/roadmap.md`, step 1. The owner answered Q5 A of the proposal of 2026-12-04 (ADR-0207 item 6): an agent sends
one proposal of `SetJointValue` commands for each pose to the fork preview (ADR-0185), with no new engine code, and the guide
records the time of one pose and of 20 poses. Step 2 adds a query `CheckPoses` only if that measure shows that step 1 is too
slow.

## Goal

An agent knows how to check a sequence of poses with the routes of today, and the guide gives the time.

## Scope (in)

1. A test that walks 20 poses through the HTTP surface: post, preview, withdraw. It finds the one pose with a fault and
   writes the times.
2. The section "A sequence of poses" in `docs/guides/agent-loop.md`, with the steps, the reading of `fault`, the limit of a
   check of poses and the time.
3. The register entry of the finding of the measure.

## Scope (out)

- The query `CheckPoses` (step 2).
- The measure of the SIXpack: R37.
- A tolerance of the check for a joined contact (R-0093).

## Acceptance criteria

- [x] The test walks 20 poses through the routes of the surface, finds the fault at the one pose that has it, and leaves the
      Document unchanged.
- [x] The guide gives the steps, the time of one pose and of 20 poses, and says that the check is of the poses and not of
      the path between them.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner decided step 1 (ADR-0207 item 6). The session chose the scene, the gait and the free obstacle. The session judged
that 1.0 s for one pose and 10.3 s for 20 poses do not make step 2 necessary for bodies of the engine, and that R37 measures
the mesh bodies of the SIXpack. The owner can change this judgement.


## Outcome

Status: Done · commit (the merge of the branch k28-pose-sequence) · v0.502

## Method

Mechanical: the host and the routes as ProposalPreviewTests; the commands of a joint as JointTests.
Judgement:  the scene, the gait and the free obstacle; that the times do not make step 2 necessary for bodies of the engine.
Weakest:    one local run on Windows with the managed backend; no mesh body and no SIXpack.
Self-review: the session read its own staged diff (Progress); the host is now a using variable, so a failed assertion frees it.

## Progress

- 2026-12-05: the first scene slid the probe into the root, to which a slider joins it. The preview gave contacts of joined
  bodies the class `Overlapping` with a volume of 1.6e-13 mm³ or `Apart` with a gap of 2.2e-15 mm after a turn, with `fault`
  false. The test now reads `fault`, the probe meets a free obstacle, and register entry R-0093 records the noise.
- 2026-12-05: the measure on Windows with the managed backend: one pose of 9 commands on a log of 21 entries took 1045 ms,
  and 20 poses took 10252 ms.
- 2026-12-05: an injection that keeps the probe at 5 mm at pose 7 made the test fail (no pose with a fault); the file was
  restored from its saved text. An earlier run showed that a test that reads the class and not `fault` fails on the joined
  contacts.
- 2026-12-05: the session read its own staged diff. The host was freed only at the end of the test, so a failed assertion
  left it; it is now a `using` variable.
- 2026-12-05: run 47557626922 of `520b9e5e` failed in the job "Gate on windows-latest" only:
  `EventsEndpointWireShapeTests.Subscription_Reset_Snapshot_Matches_ADR_0010_Shape` got the close 1007 with
  `E-API-WS-INVALID-SUBSCRIBE`, as main run 46113600404 did before TASK-0484 raised the wait to 30 s. The other six jobs
  passed, and the test passes locally. This commit starts a new run; a second failure of the same kind makes the session look
  for a cause in `PoseSequenceTests`.
- 2026-12-05: run 47558513373 of `380fd60e` passed on each job. Closed at v0.502.
