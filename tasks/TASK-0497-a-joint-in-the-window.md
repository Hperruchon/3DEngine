---
id: 0497
title: A joint in the window, a turn handle on a pivot, the pad of the angle, and the first contact of the travel in the view
status: Done
phase: R23
opened: 2026-11-28
depends-on: [0489, 0490]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0031, 0032, 0034, 0043, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0109, 0110, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0121, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0137, 0138, 0139, 0140, 0150, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0178, 0184, 0186, 0187, 0188, 0191, 0199]
writes:
  create:
    - tasks/TASK-0497-a-joint-in-the-window.md
    - docs/adr/0199-a-joint-in-the-window.md
    - 3DEngine.App/SessionJoints.cs
    - 3DEngine.App/TurnHandle.cs
    - 3DEngine.App/Ui/DesktopUi.Joint.cs
    - 3DEngine.ImageTests/JointTurnTests.cs
    - 3DEngine.ImageTests/JointTurnImageTests.cs
  modify:
    - tasks/TASK-0497-a-joint-in-the-window.md
    - docs/adr/0199-a-joint-in-the-window.md
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/SceneRenderer.cs
    - 3DEngine.App/SessionBodies.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - 3DEngine.App/Ui/DesktopUi.Command.cs
    - 3DEngine.App/Ui/DesktopUi.Orbit.cs
    - 3DEngine.App/Ui/DesktopUi.Ring.cs
    - 3DEngine.App/Ui/PanelAction.cs
    - docs/adr/0038-translate-gizmo.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
    - 3DEngine.Core/**
    - 3DEngine.Vulkan/Shaders/**
---

# TASK-0497 — A joint in the window, a turn handle on a pivot, the pad of the angle, and the first contact of the travel in the view

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R23 of the roadmap: "A joint in the window: a rotation handle on a pivot and a pad for the angle, one `Rotate` at the end of a
drag, and the contact and the envelope of the checks in the view. After P11." P11a and P11b (ADR-0193, ADR-0194) and K12a
(ADR-0195) are on `main` at `499a7e12` (v0.477). Since ADR-0191 and ADR-0193 a drag sends one `SetJointValue` with a cosine and a
sine, not a `Rotate`, and no angle enters the log (`CLAUDE.md`, determinism rule 2). The envelope is row K13, which is not done.
The coordinating session of the lanes of 2026-11-28 gave the numbers TASK-0497, ADR-0199 and the version v0.479 (it renumbers the
version at the merge). The branch `r23-joint-in-window` starts from `499a7e12`.

## Goal

A person turns the child of a pivot by a drag of a handle or by a pad of the angle, sees the bodies turn before the command, and
sees the first contact of the travel of the joint in the view, with no change of the engine.

## Scope (in)

1. The joints of the session in the window, and no move and no gizmo for a body that a joint holds (ADR-0199 item 1).
2. "Turn" on the ring and in the command line of the child of a pivot, with the angle, and the pad of the angle (item 2).
3. The turn handle on the parent connector, its drag to a whole degree in the limits, one `SetJointValue` at the end, and the
   preview of the drag (items 3 to 5).
4. `CheckTravel` off the frame thread, and its first contact on the arc of the limits (item 6).
5. ADR-0199, the amendment of ADR-0038 item 7, the tests, the picture test, the roadmap, the ledger and the counts of the tests.

## Scope (out)

- A change of `Engine.Contracts`, of `Engine.Core`, of `3DEngine.Core` or of a shader; no new diagnostic code.
- The envelope (K13), the handle and the pad of a slider, a tool for the state tight or loose, and a tool that adds a joint.

## Acceptance criteria

- [x] The ring and the command line of the child of a held pivot have "Turn" with the angle and no "Move"; the child of a fixed
  joint has neither; a body that no joint holds keeps "Move" (`JointTurnTests`).
- [x] The pad of the angle starts with the angle now, and an apply of 90 gives one `SetJointValue` with the exact numbers (0, 1).
- [x] A drag gives a whole degree, the nearer limit with its own numbers outside the limits, one `SetJointValue` at its end, and
  nothing for a cancel or for no change.
- [x] The preview puts each point of each body under the joint where the command puts it; a picture of the preview equals the
  picture after the command (`JointTurnImageTests`).
- [x] The arc of the limits shows a free travel, the first contact with its mark and its note, and a refusal with its code.
- [x] An injection in each part makes a named test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

ADR-0199 holds the decisions and the alternatives. The standing order of the owner of 2026-11-28 answered each choice with the
recommended option.

## Outcome

Status: Done · commit (the merge of the branch r23-joint-in-window) · v0.483

## Method

Mechanical: the segment "Turn" and its icon, the pad, the joints of the window from the events, the roadmap rows and the counts of
`eng/test-floor.txt`.

Judgement: no move and no gizmo for a held body, the drag to a whole degree with the nearer limit outside the limits, the exact
numbers of a quarter turn, the preview about the pivot, and the travel read one time for each version (ADR-0199, "Alternatives
considered").

Weakest: no person saw the window. `JointTurnImageTests` renders the preview off screen and compares it with the picture after the
command; the colours, the sizes of the handle and the note under the circle are not checked in a picture.

## Progress

- 2026-11-28: opened from `499a7e12` (v0.477) on the branch `r23-joint-in-window`; ADR-0199, the joints in the window, "Turn" and
  its pad, the turn handle and its drag, the preview, the travel on the arc, 17 new tests, the roadmap and the ledger entry v0.479.
- 2026-11-28: local, a clean build with 0 warnings; `dotnet test` gives 3474 passed and 1 failed, `A_Review_Is_Not_Overdue`, because R23
  is the fifth product milestone after the review of v0.471. The review TASK-0495 must reach `main` first; then this branch takes
  `main` again. The write-set check passes, and `eng/repo-gates` fails only on the same check.
- 2026-11-29: took `main` at `276cb2d1` (v0.480), with the review TASK-0495, K23 and P0.203; the ledger entry is v0.481, and the
  run 46200468021 of `f3ae5311` failed only on `A_Review_Is_Not_Overdue`, as the coordinating session read it.
- 2026-11-29: took `main` at `0f8636ff` (v0.482), with K13 and K19; the ledger entry is v0.483.
- 2026-11-29: run 46208513592 of `466f57b4` passed on each job. Closed at v0.483.
