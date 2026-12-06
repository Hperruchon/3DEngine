---
id: 0520
title: The mesh tools of the window
status: Done
phase: R36
opened: 2026-12-05
depends-on: [0497, 0503, 0515]
governed-by: [0007, 0009, 0019, 0023, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0092, 0093, 0095, 0096, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0108, 0110, 0111, 0113, 0114, 0116, 0119, 0120, 0122, 0124, 0127, 0128, 0129, 0130, 0131, 0132, 0137, 0138, 0139, 0140, 0141, 0150, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0178, 0184, 0187, 0188, 0199, 0202, 0212]
writes:
  create:
    - tasks/TASK-0520-the-mesh-tools-of-the-window.md
    - docs/adr/0212-the-mesh-tools-of-the-window.md
    - 3DEngine.App/MeshTap.cs
    - 3DEngine.App/JointArm.cs
    - 3DEngine.ImageTests/MeshToolTests.cs
  modify:
    - tasks/TASK-0520-the-mesh-tools-of-the-window.md
    - docs/adr/0212-the-mesh-tools-of-the-window.md
    - docs/adr/0202-the-turn-and-the-snap-of-a-body-in-the-window.md
    - docs/adr/README.md
    - 3DEngine.Core/Picking/Picker.cs
    - 3DEngine.App/SnapArm.cs
    - 3DEngine.App/BodyActions.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.Place.cs
    - 3DEngine.App/Ui/DesktopUi.Command.cs
    - 3DEngine.App/Ui/DesktopUi.Orbit.cs
    - 3DEngine.App/Ui/DesktopUi.Ring.cs
    - 3DEngine.App/Ui/PanelAction.cs
    - 3DEngine.ImageTests/BodyPlaceTests.cs
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
---

# TASK-0520 — The mesh tools of the window

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R36 of `docs/roadmap.md`: "Turn" and "Snap" for a mesh body that no joint holds, a pick of three points on the triangles that
sends a connector of K26, and the turn handle of R23 on a joint whose child is a mesh body (ADR-0207). K26 (TASK-0515, ADR-0209)
gave the connector of a mesh body. The row and the proposal did not agree on what the pick of three points makes, and a mesh body
has no face for "Snap". The session asked two questions on 2026-12-05, and the owner took the recommended option for each one
(ADR-0212, section "Context").

## Goal

A person in the window turns a mesh body, snaps it by a tapped triangle, and joins two mesh bodies at the rims of their holes.

## Scope (in)

1. "Turn", "Snap" and "Joint" on the ring and in the command line of a mesh body that no joint holds, and no "Move".
2. The connector of a tap on a mesh: the mode "frame" from the tapped triangle, in the frame of the body.
3. "Snap" with a mesh child (a first tap on the child) and with a mesh parent.
4. The tool "Joint": three taps on each rim, then a choice of the kind, which sends one `AddJoint` of two rims that face the eye.
5. A test that the turn handle of R23 reads the frame of a mesh connector.

## Scope (out)

- A joint from a mesh body to a body with faces in the window.
- A preview of the snap or of the joint.
- A check that the rim points are on a circle.

## Acceptance criteria

- [x] The ring and the command line give the tools of item 1, and a portrait ring keeps its rule of room (ADR-0202 item 1).
- [x] Each pair of sides of "Snap" with a mesh puts the tap points together, through the engine.
- [x] Six taps and a kind give one `AddJoint` whose child rim meets the parent rim, and each wrong tap ends the arm.
- [x] The turn handle of a mesh child has its pivot at the centre of the rim of the parent.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner decided Q1 A and Q2 A (ADR-0212). The session chose the first tap on a mesh child for "Snap", the order of the rim
points that faces the eye, the start values of a pivot and of a slider, and no "Move" in the command line of a mesh body. The owner
can change them.

## Outcome

Status: Done · commit (the merge of the branch r36-mesh-tools) · v0.503

## Method

Mechanical: the arm as SnapArm; the commands of a side on a mesh as MeshConnectorTests; the ring tests as BodyPlaceTests.
Judgement:  the first tap of the snap of a mesh child; the direction of a rim; the labels of the kinds.
Weakest:    no person saw the window, and the host code that picks the taps (NativeThreeDEngine) has no test with a GPU.
Self-review: the session read its own diff, and a review agent read it with no context; Progress gives the findings.

## Progress

- 2026-12-05: ADR-0212 records the answers of the owner. The tests of the arms, of the connectors and of the commands pass
  locally. 28 injections were each caught; the files were restored from their saved text.
- 2026-12-05: a review agent read the diff. Findings: the side of a rim from the normals of the triangles is random for taps on
  the wall of a hole (medium); no test of a fixed joint; a false sentence in ADR-0212 item 3; two messages that name a face of a
  mesh body; an arm that stays after a change of the selection through the rows (low). The first four are corrected: the side
  now comes from the directions to the eye. ADR-0212 records the fifth as a consequence. 31 injections, each caught.
- 2026-12-05: run 47570201939 of `36052f3f` passed on each job. Closed at v0.503.
