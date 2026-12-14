---
id: 0552
title: The overlap of a joint pair is a fault
status: Done
phase: P11e
opened: 2026-12-14
depends-on: [0550, 0538]
governed-by: [0004, 0007, 0016, 0018, 0019, 0025, 0028, 0029, 0033, 0037, 0060, 0072, 0182, 0185, 0187, 0188, 0191, 0192, 0194, 0195, 0196, 0200, 0206, 0210, 0215, 0225, 0229, 0231, 0237, 0239]
writes:
  create:
    - tasks/TASK-0552-the-overlap-of-a-joint-pair-is-a-fault.md
    - docs/adr/0239-the-overlap-of-a-joint-pair-is-a-fault.md
  modify:
    - tasks/TASK-0552-the-overlap-of-a-joint-pair-is-a-fault.md
    - docs/adr/0239-the-overlap-of-a-joint-pair-is-a-fault.md
    - docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md
    - docs/adr/0182-the-pair-check-at-one-position.md
    - docs/adr/0194-the-loose-state-the-intended-pairs-and-the-snap-by-connectors.md
    - docs/adr/0195-the-travel-of-a-pivot.md
    - docs/adr/0196-the-exact-sweep-of-a-slider.md
    - docs/adr/0210-the-class-of-a-mesh-pair-from-crossings.md
    - docs/adr/0215-the-pair-check-of-a-sequence-of-poses.md
    - docs/adr/README.md
    - docs/guides/agent-loop.md
    - docs/register.md
    - Engine.Core/Queries/CheckInterferenceQuery.cs
    - Engine.Core/Queries/CheckInterferenceQueryHandler.cs
    - Engine.Core/Queries/CheckPosesQuery.cs
    - Engine.Core/Queries/CheckPosesQueryHandler.cs
    - Engine.Core/Queries/CheckTravelQueryHandler.cs
    - Engine.Core/Preview/PreviewDifferences.cs
    - 3DEngine.App/OverlapCheck.cs
    - Engine.Tests/Commands/JointStateTests.cs
    - Engine.Tests/Governance/RegisterGateTests.cs
    - Engine.Tests/Http/ProposalPreviewTests.cs
    - Engine.Tests/Queries/CheckPosesTests.cs
    - Engine.Tests/Queries/CheckSlideTests.cs
    - Engine.Tests/Queries/CheckTravelTests.cs
    - Engine.Tests/Queries/MeshCrossingsTests.cs
    - 3DEngine.ImageTests/OverlapStatusTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0552 — The overlap of a joint pair is a fault

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P11e of the roadmap: ADR-0213 item 6 (the owner, 2026-12-05, C4 A) makes an overlap of the two bodies of a joint a fault
again, and `CheckTravel` no longer exempts the pair. K33 (ADR-0225) gives the class of a joined contact, and P13a (ADR-0226)
gives the requirements. Register entry R-0098 holds the joined pairs of the SIXpack, meshes whose triangles cross. On
2026-12-14 the owner said "Start P11e" and took the recommended option of three questions: "Overlap at samples", "No fault,
marked" and "Keep it" (ADR-0239, "Context").

## Goal

A joint no longer hides an overlap of its two bodies in `CheckInterference`, `CheckPoses`, `CheckTravel`, the preview of a
proposal and the status line of the window. A contact stays no fault.

## Scope (in)

1. The pair check, the pose check and the window count: a joint pair is not intended, and its overlap is a fault (ADR-0239
   items 1 and 4).
2. The travel of a pivot and of a slider: the overlap of a joint pair at samples at most 1 mm apart (item 2).
3. A joint pair of meshes whose triangles cross: no fault, with the class and the basis kept (item 3). It closes R-0098.
4. The open findings of the files that this task changes: E267 (`CheckInterferenceQueryHandler.cs` and the preview), T210
   (`CheckPosesTests.cs`, `CheckTravelTests.cs`) and T216 (`docs/register.md`).

## Scope (out)

- A drag along the free motions and the status on request (R38b).
- The intended contacts that no joint declares (P13b).
- E268, whose file is in `Engine.Kernel`, which this task does not change.
- T208: its part in the tests of the travel is fixed; its open part is the command line and a write that fails.

## Acceptance criteria

- [x] A fixed joint puts its two bodies in contact with no fault, and a loose joint whose parent moves 5 mm into the child
      gives a fault.
- [x] The shelf of P11c1 shows its overlap in the status line with its joint as placed.
- [x] A contact of the joint pair does not stop a travel; the first overlap does, at most about 1 mm deep; a slider stops at
      an overlap at its lower limit and not at a layer of 0.005 mm.
- [x] A joint pair of meshes that cross has no fault, and a mesh inside a mesh with a joint has one.
- [x] `CheckPoses` checks the joint pairs and gives the answer of `CheckInterference` for them.
- [x] A pair that the piece limit refuses spends no work of a preview (E267). The three rules of T210 have a test. The
      register gate refuses an accepted or a closed entry with no line of its exit (T216).
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49289127739).

## Decisions

The owner took "Overlap at samples", "No fault, marked" and "Keep it" on 2026-12-14 (ADR-0239, "Context"). The session chose:
`intended` marks the pairs of the parameter only; the stop of a joint pair has the gap 0 and the two bodies, as a contact
has; the slider tests its joint pairs only up to the first contact of the sweep; the correction of E267 compares the message
of the count from one function; R-0083 gets the closing line that its progress line gives. The owner can change these
choices.

## Method

Mechanical: the history lines and the index rows of ADR-0157, 0182, 0194, 0195, 0196, 0210 and 0215; the guide; the counts of
            the tests; the closing line of R-0083.
Judgement:  the step of the samples of a joint pair from the bound of the radius; the samples of a slider; the rule of the
            crossings; which open findings the changed files hold.
Weakest:    the travel of a joint pair is sampled, so an overlap thinner than about 1 mm that starts and ends between two
            samples is not found. The SIXpack walk was not run, because the robot files are not on this computer.
Self-review: I read the whole diff before the commit. One fault found and corrected: a slide of a very long span cast its
             count of samples to an int that wraps, so its joint pairs had no test; the count is now compared as a double, and a
             slide of 5,000 mm is refused. Each new path has an injection that a named test catches (15 of 15).

## Progress

- 2026-12-14: opened. The owner said "Start P11e" and took the three recommended options.
- 2026-12-14: run 49289127739 of `20cdb23e` passed each of its 7 jobs in attempt 1. Done at v0.536.
