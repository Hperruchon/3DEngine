---
id: 0515
title: The connector of a mesh body
status: Done
phase: K26
opened: 2026-12-04
depends-on: [0493, 0514]
governed-by: [0004, 0012, 0016, 0021, 0028, 0031, 0033, 0037, 0060, 0074, 0083, 0089, 0112, 0153, 0155, 0158, 0181, 0191, 0193, 0194, 0195, 0197, 0198, 0209]
writes:
  create:
    - tasks/TASK-0515-the-connector-of-a-mesh-body.md
    - docs/adr/0209-the-connector-of-a-mesh-body.md
    - Engine.Tests/Commands/MeshConnectorTests.cs
  modify:
    - tasks/TASK-0515-the-connector-of-a-mesh-body.md
    - Engine.Core/Commands/AddJointCommand.cs
    - Engine.Core/Commands/AddJointCommandHandler.cs
    - Engine.Core/Commands/PlaceByConnectorsCommand.cs
    - Engine.Core/Commands/PlaceByConnectorsCommandHandler.cs
    - Engine.Core/Commands/JointResults.cs
    - Engine.Core/Commands/JointTree.cs
    - Engine.Core/Determinism/CrossPlatformProbe.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
    - docs/adr/0083-the-mesh-body-and-the-stl-import.md
    - docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md
    - docs/adr/0193-the-joints-of-a-part.md
    - docs/adr/README.md
    - docs/guides/agent-loop.md
    - docs/diagnostics.md
    - docs/android-test-sheet.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
---

# TASK-0515 — The connector of a mesh body

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K26 of `docs/roadmap.md`: `AddJoint` and `PlaceByConnectors` take a connector on a body of an STL file. Today a connector
names a face or a datum (ADR-0193 item 2), and a mesh body has no face and takes no datum (ADR-0083 item 4). ADR-0207 item 4
(the answer Q3 A of the owner) gave the form: a frame in the frame of the body from numbers, with + − × ÷ and sqrt only, and no
face fitted to the triangles. The task is a new meaning of the record `JointConnector` of `Engine.Contracts`, so the session
stopped and asked four questions. On 2026-12-04 the owner took the recommended option for each one (ADR-0209, section Context).

## Goal

A joint and a placement by connectors connect the STL parts of the two robots of the owner, with a frame that has the same bits
on each platform.

## Scope (in)

1. ADR-0209: the record, the fields, the two modes, the zero of the angle and the flip, the amendments of ADR-0083 item 4,
   ADR-0157 item 4 and ADR-0193 item 2.
2. `AddJoint` and `PlaceByConnectors`: the mode and the nine numbers of each side, with their parameters and their encoder.
3. `JointResults.Connector`: the path of a mesh connector and its refusals with `E-JOINT-CONNECTOR-INVALID`.
4. `JointTree.MeshFrame` and `JointTree.RimFrame`: the frame of each mode.
5. The probe of the determinism hash: a second bracket on a pivot of two mesh frames.
6. The tests, the agent guide and the line of the code in `docs/diagnostics.md`.

## Scope (out)

- The pick of three points in the window (R36).
- A check that the points are on the mesh (anti-objective 9: no face is fitted to the triangles).
- A face connector or a datum on a mesh body: they stay refused.
- The robots assembled (R37).

## Acceptance criteria

- [x] The tests of `MeshConnectorTests` pass: the frame of each mode, each refusal, the place of the child, the zero of the
      angle, the flip by the order of the points, the same frame at each placement, `PlaceByConnectors`, Undo and an open.
- [x] An injection in each rule of the frame and of the refusals makes a test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes with the
      same determinism hash on each platform of the pipeline.

## Decisions

The owner made the four decisions of ADR-0209. The session chose the names of the fields (`parentMesh`, `parentX1` to
`parentZ3`), the unit kind `length` for each number, the code `E-JOINT-CONNECTOR-INVALID` for each refusal, the numbers of
the probe, and the limit of a sine of 1e-6 under which two directions count as one line (ADR-0209 item 3). The owner can change these choices.


## Outcome

Status: Done · commit (the merge of the branch k26-mesh-connector) · v0.498

## Method

Mechanical: the ten fields of each side as the fields of a face and a datum, with a script; the tests as `JointTests` and
            `PlaceBodyTests`.
Judgement:  the frame of the body as the frame of the STL file; the formula of the centre of a circle; the limit of a sine of
            1e-6; the division by the largest part; a second bracket in the probe.
Weakest:    the limit of 1e-6 is a choice of the session and not a measure of the robot files; no robot part has a joint yet.
Self-review: a review agent that did not write the change read the diff (Progress); this task corrected its two medium and
            seven low findings, and three more injections proved the corrections.

## Progress

- 2026-12-04: the owner answered the four questions of K26 with the recommended option (Q1 to Q4 A).
- 2026-12-04: the code, ADR-0209 and nine tests in `MeshConnectorTests`. The round trip of `DocumentFileTests` holds the
  ten fields of each side of the two commands, and the probe of the determinism hash puts a second bracket on a pivot of two
  mesh frames.
- 2026-12-04: the injections, each built and run, then the file restored from its saved text. Each one made a test fail with no
  compile error:
  - the centre of the rim with |a|² and |b|² exchanged: 3 tests;
  - U with no removal of its part along the normal: 2 tests;
  - no refusal of a mesh frame on a body that is not a mesh body: 1 test;
  - no refusal of a side that names a face or a datum and a mesh frame: 1 test;
  - each mode that is not null accepted as a rim: 1 test;
  - the frame moved into the frame of the body by its placement, as for a datum: 1 test.
  The first form of the two refusal injections, `if (false)`, gave a compile error (unreachable code), so it proved nothing;
  the second form compiled and a test failed.
- 2026-12-04: a review agent that did not write the change read the diff. Its findings, and what this task did:
  - Medium: decimal points on one line, as (1.1, 2.2, 3.3), (2.2, 4.4, 6.6) and (3.3, 6.6, 9.9), gave m · m = 3.5e-29 and a
    centre near 1e16 mm, because the refusal tested an exact zero. Corrected: two directions whose sine is at most 1e-6 count
    as one line (ADR-0209 item 3), and a new test holds the decimal cases.
  - Medium: step 10 of `docs/android-test-sheet.md` gave the old hash of the probe. Corrected: the new hash of the Windows run
    of this task, `3466949c…`, and the line "since TASK-0515".
  - Low: the check that a number is finite had no injection that a test caught, because the frame is refused too. Corrected:
    the test of the refusals checks the message of each refusal.
  - Low: a normal above 1.3e154 was refused as "zero", and a normal of 1e-160 gave a normal of length 1.0000056. Corrected:
    each direction is divided by its largest part before its length.
  - Low: no test of the message of a mesh side with no connector, and none of `PlaceByConnectors` with a mesh parent or a
    refusal. Corrected: the message is in the test of the refusals, and a new test holds the two others.
  - Low: "bit for bit" in two comments, and `Assert.Equal` takes -0 and +0 as equal. Corrected: the two tests compare the bits.
  - Low: the comment of the probe said that the state holds the frames. Corrected: it compares the placed triangles.
  - Low: the first clause of the code in `docs/diagnostics.md` now says "no mesh frame".
  - STE: two long sentences of ADR-0209 are cut.
- 2026-12-04: three more injections, each built and run, then restored. Each one made a test fail with no compile error: no
  check that a number is finite (1 test, the message); the limit of the sine set to 0 (1 test); no division by the largest part
  (1 test).
- 2026-12-04: run 47411901081 of `e8b7f85c` passed on each job, with the same hash on each platform of the pipeline. Closed at v0.498.
