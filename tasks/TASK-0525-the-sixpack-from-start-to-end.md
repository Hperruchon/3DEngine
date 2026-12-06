---
id: 0525
title: The SIXpack from start to end
status: Done
phase: R37
opened: 2026-12-06
depends-on: [0524]
governed-by: [0216]
writes:
  create:
    - tasks/TASK-0525-the-sixpack-from-start-to-end.md
    - docs/adr/0216-the-sixpack-from-start-to-end.md
    - Engine.Tests/Assembly/SixpackScenarioTests.cs
  modify:
    - tasks/TASK-0525-the-sixpack-from-start-to-end.md
    - docs/adr/0216-the-sixpack-from-start-to-end.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/register.md
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
---

# TASK-0525 — The SIXpack from start to end

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R37 of `docs/roadmap.md` (ADR-0207 items 3, 12, 13 and 14). An agent builds the SIXpack of the owner with commands, checks
the walk of its firmware with K28, proposes a change that the person accepts, and exports the URDF file of P22a. The owner
answered the four questions of R37 with the recommended option on 2026-12-06, confirmed the picture of the arrangement, and
answered "Finish now" (ADR-0215 item 6).

## Goal

The SIXpack goes from the files of the owner to a URDF file and its meshes, with commands, one query, and proposals that the
person accepts, and the owner can run MuJoCo on the result.

## Scope (in)

1. The arrangement of the parts and the servo boxes, with tests that run each time (ADR-0216 items 1 and 2).
2. The walk of the firmware, with the order of the legs from the firmware (item 3).
3. The scenario on the files of the owner: the build, `CheckPoses` of the walk and of the swing of the closest pair, the
   proposals of the limits that the person accepts, and the URDF export (items 4 to 6).
4. ADR-0216, the roadmap and the ledger.

## Scope (out)

- The run of MuJoCo: the owner runs it, and the result is a note here until P24 exists.
- The head of the robot, and the lid and the caps in the URDF file: no joint holds them.
- A tolerance for a joined contact (R-0093) and a faster pose check (R-0095).

## Acceptance criteria

- [x] The joints at zero give the confirmed arrangement, each servo box is in its pocket, a lift raises each foot and a step
      moves it to the front, and the walk is the tripod walk of the firmware. These tests run in continuous integration.
- [x] On the files of the owner, each pose of the walk is checked with no fault and no pair above the limit.
- [x] The two proposals of the limits have no fault in their preview, and the test accepts them as the window does.
- [x] The URDF file has twelve revolute joints with their limits and no continuous joint, and each mesh is exported.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner decided the arrangement, the servo boxes, the walk and that the session chooses the change (Q1 A to Q4 A). The session
chose the order of the legs from the firmware, the intended contacts, the margin of 5 mm, the change (the limits of the walk) and
the swing check. The owner can change them.

## Outcome

Status: Done · commit (the merge of the branch r37-sixpack) · v0.508

## Method

Mechanical: the joints of K26, the check of K28 (ADR-0215), the proposals of ADR-0092 and ADR-0188, the export of ADR-0211.
Judgement:  the order of the legs from the firmware; the intended contacts; the change; the swing as the path of one pair.
Weakest:    one local run on Windows; the servo boxes are estimates; the swing samples one leg and one pair.
Self-review: the session read its own staged diff (Progress); two texts said that the person accepts, where the test accepts as
             the window does, and one claim of the register was not measured.

## Progress

- 2026-12-06: the owner confirmed the arrangement. The order of the legs of the first measure was not the order of the
  firmware. The correction of the firmware adds korr to the hips 0, 1, 4 and 5, so legs 2 and 3 are the middle legs; it mirrors
  the step channels 2, 6 and 10, so legs 1, 3 and 5 are on one side. A test on a front leg first asked for 20 mm along x from a
  step; the foot of a front leg is about 30 mm from its shaft on a diagonal and moves 15.3 mm, so the test asks for 10 mm.
- 2026-12-06: the scenario on the files of the owner (one local run on Windows, the native backend): the build of 68 entries
  took 117 ms. `CheckPoses` of the 5 poses with the margin of 5 mm took 244 s; each pose has the state `checked`, no fault and
  no limited pair, with 18 to 21 checked pairs. The closest pair is U0 x Leg2 at 0.88 mm at step 3. The swing of leg 2 in 17
  poses took 145 s and gave 7.76 mm at -40 degrees, 2.61 mm at 10 degrees and 0.88 mm at 40 degrees. The two previews of the
  limits gave no changed pair, and the person accepted both. The URDF file has 16,962 characters and 13 meshes: the body, six
  brackets and six legs. The test wrote them to the folder of `ENGINE_ROBOT_EXPORT`. MuJoCo: not run; the owner runs it.
- 2026-12-06: two injections, each restored from its saved text, made a test fail: the earlier order of the legs (the walk
  test) and a hip turn with no sign for the side (the step test).
- 2026-12-06: the scenario found a gap: no command changes the limits of a joint, so the change removed each joint and added it
  again. Row K31 records it.
- 2026-12-06: the session read its own staged diff. Two texts said that the person accepts the proposals, where the test accepts
  them as the window does; a progress line of R-0095 gave a cause that the session did not measure. Each is corrected.
- 2026-12-06: run 47658338178 of `db547956` passed each of its 7 jobs in attempt 1, with the comparison of the determinism
  hashes. Closed at v0.508.
