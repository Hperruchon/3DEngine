---
id: 0545
title: Fix here and Face on face - two shortcuts of a joint on the ring of a body
status: Done
phase: R38c
opened: 2026-12-11
depends-on: [0544]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0119, 0120, 0122, 0124, 0127, 0128, 0129, 0130, 0131, 0132, 0133, 0135, 0136, 0137, 0138, 0139, 0140, 0150, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233]
writes:
  create:
    - tasks/TASK-0545-fix-here-and-face-on-face.md
    - docs/adr/0233-fix-here-and-face-on-face.md
    - 3DEngine.App/FaceOnFaceArm.cs
    - 3DEngine.ImageTests/RingShortcutTests.cs
  modify:
    - tasks/TASK-0545-fix-here-and-face-on-face.md
    - docs/adr/0233-fix-here-and-face-on-face.md
    - docs/adr/0212-the-mesh-tools-of-the-window.md
    - docs/adr/0228-a-joint-as-placed.md
    - docs/adr/README.md
    - 3DEngine.App/JointArm.cs
    - 3DEngine.App/FaceOnFaceArm.cs
    - 3DEngine.App/BodyActions.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/PanelAction.cs
    - 3DEngine.App/Ui/DesktopUi.Place.cs
    - 3DEngine.App/Ui/DesktopUi.Ring.cs
    - 3DEngine.App/Ui/DesktopUi.Command.cs
    - 3DEngine.ImageTests/RingShortcutTests.cs
    - 3DEngine.ImageTests/ProposalArcTests.cs
    - 3DEngine.ImageTests/RingToolsTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0545 — Fix here and Face on face - two shortcuts of a joint on the ring of a body

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R38 of `docs/roadmap.md` (ADR-0213 item 13; the review of the owner on the PC, items 1 and 2). On 2026-12-11 the owner split
R38 with R40 into three tasks (Q1 A) and gave the taps of the two shortcuts (Q4 A). R38a (TASK-0544) showed the constraints in
the view. This task is R38c.

## Goal

A person fixes a board where it is with two taps, and puts a face of a board on a face of a side with three taps.

## Scope (in)

1. "Fix here" and "Face on face" on the ring and in the command line of a body that no joint holds (ADR-0233 item 1).
2. "Fix here": a fixed joint as placed with one tap on the other body (item 2).
3. "Face on face": a planar joint with a tap on a face of the body and a tap on a face of the other body (item 3).
4. ADR-0233, which amends ADR-0212 and ADR-0228.

## Scope (out)

- The kind of each dimension: R40.
- A drag along the free motions: R38b.
- A change of `Engine.Contracts`: the two shortcuts send the `AddJoint` of today.

## Acceptance criteria

- [x] The ring and the command line of a free body have "Fix here" and "Face on face" after "Joint"; a held body has neither.
- [x] A small ring loses "Face on face" first, then "Fix here", then "Joint".
- [x] "Fix here" and one tap on a face of the other body give one fixed joint as placed; the body does not move.
- [x] "Face on face" and two taps give one planar joint; the body moves onto the face and keeps its place along it.
- [x] A side of a mesh body is the connector of its tap.
- [x] Each wrong tap and the key Escape end the arm and send nothing.
- [x] An injection for each rule makes a named test fail (15 of 15).
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 48759746129).

## Decisions

The owner took Q1 A and Q4 A on 2026-12-11 (ADR-0233, "Context"). The session chose the place of the two labels after "Joint",
the order in which they leave a small ring, and the reuse of the arm of "Joint" for "Fix here". The owner can change these
choices.

## Method

Mechanical: the index of the ADRs, the history lines of the amended ADRs, the test floor, and the two tests that count the
            labels of a ring.
Judgement:  the order in which the labels leave a small ring, and the refusals of each arm.
Weakest:    the host methods FaceTap and the send of "Fix here" after its tap have no test that runs the host; the tests run
            the arms and BodyActions.
Self-review: I read the whole diff before the commit. "Fix here" reuses the arm of "Joint", so a mesh parent and each refusal
             behave as for a joint as placed; its kind is cleared by End, so a later "Joint" asks for the kind again. The
             host ends the other arms at each arm. Two tests that counted the labels of a ring failed on the new labels, and
             one of them showed that a ring of 1440 x 900 has no room for "Face on face"; the test now says so.

## Progress

- 2026-12-11: opened. The owner took Q1 A and Q4 A.
- 2026-12-12: run 48759746129 of `09bc7ff2` passed each of its 7 jobs in attempt 1. Done at v0.529.
