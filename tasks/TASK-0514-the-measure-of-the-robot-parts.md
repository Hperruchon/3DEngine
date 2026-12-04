---
id: 0514
title: The measure of the STL files of the two robots of the owner
status: Done
phase: P0.209
opened: 2026-12-04
depends-on: [0493, 0511, 0512]
governed-by: []
writes:
  create:
    - tasks/TASK-0514-the-measure-of-the-robot-parts.md
    - Engine.Tests/Assembly/RobotPartsProbeTests.cs
    - docs/proposals/2026-12-04-the-measure-of-the-robot-parts.md
  modify:
    - tasks/TASK-0514-the-measure-of-the-robot-parts.md
    - eng/test-floor.txt
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
---

# TASK-0514 — The measure of the STL files of the two robots of the owner

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-04 the owner made the two hexapod robots, the SIXpack and the Spiderbot V6, the test case after K24 (P0.208, Q3 A),
and answered "Q1-Q13 all A" to `docs/proposals/2026-12-04-queue-motion-and-fem.md` (P0.210, ADR-0207). ADR-0207 item 2 keeps
the robot files outside the repository: a setting names their folder, and a test that needs them skips when the folder is
absent. ADR-0207 item 5 says that the measure of P0.209 checks the robot parts with the pair check of K24, and that the session
proposes a new row only if a pair of the robots stays above the limit; the owner decides it.

The files are two archives in the folder `Downloads` of the owner: `SIXpackCults3D.zip` (7 STL files and 7 STEP files) and
`Spiderbot+-+Open+Source+FPV+Hexapod+Robotics+Platform+.zip` (17 STL files). A third archive holds only the first one.

## Goal

A probe in `Engine.Tests` gives the numbers of each robot file and of each pair, and `docs/proposals/` holds them, so that the
owner and rows K26, K27, P22a and K28 start from measures and not from estimates.

## Scope (in)

1. `RobotFilesFactAttribute`: a test with it runs only when the setting `ENGINE_ROBOT_FILES` names a folder that exists and the
   native backend loads. Else it skips with a reason. A test of the attribute runs each time.
2. `RobotPartsProbeTests`: for each folder of a robot and each STL file in it, the bytes, the triangles, the shells, the box, the
   origin of the file, and the result, the work, the time and the allocated bytes of the pair check of the file with a far box.
   For each robot, the same numbers for each pair of files at the position of the files, and for one check of all the files.
3. `docs/proposals/2026-12-04-the-measure-of-the-robot-parts.md`: the numbers of one run, and what they mean for the next rows.

## Scope (out)

- A change of the bound of work or of the count of pieces (ADR-0206): the proposal gives the numbers, and the owner decides.
- The robots assembled: the probe keeps each part at the position of its file, so a pair of the probe is not a pair of a robot.
- The copies of the parts that a robot has six times, and the servos (ADR-0207 item 13).
- The STEP files: the probe reads the STL files only.

## Acceptance criteria

- [x] With the setting, the probe runs on the two robots, and the proposal holds its numbers.
- [x] Without the setting, the probe skips, and the test of the attribute passes; an injection in the attribute makes it fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The setting is an environment variable, as `DETERMINISM_HASH_FILE` and `STL_WRITE_TESTDATA` are. The folder of one run is a
copy of the STL files of the two archives in a temporary folder of the session; the archives do not change. These are choices
of the session that the owner can change.


## Outcome

Status: Done · commit (the merge of the branch p0209-robot-measure) · v0.497

## Method

Mechanical: the attribute of a skip, as `NativeManifoldFactAttribute`; the import and the check, as `CheckInterferenceQueryTests`.
Judgement:  a far box to make the check build the solid of one file; the parts at the position of their files; the message of
            the kernel for an open file; the four questions and their recommended options.
Weakest:    the times are of one Debug run on one computer, and the allocated bytes are of the whole process; the probe gives
            the message of the kernel for the triangles of the file, and the check reads the triangles of the backend.
Self-review: a review agent that did not write the change read the diff (Progress); this task corrected its two medium and five
            low findings, and the final run gave the numbers of the proposal.

## Progress

- 2026-12-04: the owner approved the merge of P0.210 and P0.211 in the session of the queue, which then took this row.
- 2026-12-04: a first run of the probe on the two robots took 3 min 27 s (a Debug build). The SIXpack gives a solid for each of
  its 7 files and a class for each of its 21 pairs; one check of the 7 files is refused by the limit of work. 6 of the 17
  Spiderbot files give no solid. The proposal holds the numbers and Q1 to Q4, and R-0091 holds the questions.
- 2026-12-04: the injection: `SkipReason` without the test of the folder made
  `The_Probe_Runs_Only_With_A_Folder_Of_Robot_Files_And_The_Native_Backend` fail ("names no folder" not found), with no compile
  error. The file was restored from its saved text.
- 2026-12-04: a review agent that did not write the change read the diff. Its findings, and what this task did:
  - Medium: the ledger and R-0091 gave one cause to the 6 Spiderbot files. Corrected: 5 are open, and the body is refused by
    the count of pieces.
  - Medium: fact 8 of the proposal gave a cause that the run did not show. Corrected: for an open file the probe now gives the
    message of the kernel, and the final run gives "The face 'mesh' has no plane." for each of the 5 files.
  - Low: with a folder of files and no robot folder the probe measured nothing and passed. Corrected: `Assert.NotEmpty`.
  - Low: the time and the bytes can include other tests. Corrected in the proposal: the run used a filter, and a full test run
    with the setting runs one test more than `eng/test-floor.txt` gives.
  - Low: a refused check gave the work 0. Corrected: it gives "-".
  - Low: the Spiderbot table had no origin. Corrected: the column "Origin in box".
  - STE: one heading, one long sentence and the list "Not verified" of the ledger are corrected.
- 2026-12-04: the final run of the probe took 3 min 25 s, and the proposal gives the numbers of that run only. The work of each
  check is the same as in the first run; the times differ by a few percent.
- 2026-12-04: run 47391176763 of `16645ecd` passed on each job. Closed at v0.497.
