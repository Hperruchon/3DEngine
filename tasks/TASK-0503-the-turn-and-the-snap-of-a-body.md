---
id: 0503
title: The turn of a body about the axis of the view and the snap of a body to a body by two faces, in the window
status: Done
phase: R27
opened: 2026-11-29
depends-on: [0489, 0497]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0119, 0120, 0122, 0124, 0127, 0128, 0129, 0130, 0131, 0132, 0133, 0135, 0136, 0137, 0138, 0139, 0140, 0150, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0178, 0184, 0187, 0188, 0199, 0202]
writes:
  create:
    - tasks/TASK-0503-the-turn-and-the-snap-of-a-body.md
    - docs/adr/0202-the-turn-and-the-snap-of-a-body-in-the-window.md
    - 3DEngine.App/BodyTurn.cs
    - 3DEngine.App/SnapArm.cs
    - 3DEngine.App/Ui/DesktopUi.Place.cs
    - 3DEngine.ImageTests/BodyPlaceTests.cs
  modify:
    - tasks/TASK-0503-the-turn-and-the-snap-of-a-body.md
    - docs/adr/0202-the-turn-and-the-snap-of-a-body-in-the-window.md
    - 3DEngine.App/BodyActions.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.Command.cs
    - 3DEngine.App/Ui/DesktopUi.Orbit.cs
    - 3DEngine.App/Ui/DesktopUi.Ring.cs
    - 3DEngine.App/Ui/PanelAction.cs
    - 3DEngine.ImageTests/JointTurnTests.cs
    - 3DEngine.ImageTests/ProposalArcTests.cs
    - 3DEngine.ImageTests/RingImageTests.cs
    - 3DEngine.ImageTests/RingToolsTests.cs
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

# TASK-0503 — The turn of a body about the axis of the view and the snap of a body to a body by two faces, in the window

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R27 of the roadmap: "A tool of the window that turns a body, and the snap of a body to a body by two connectors (ADR-0157 items
3 and 4). After P11." P11.0 gave `PlaceBody` (ADR-0191), P11b gave `PlaceByConnectors` (ADR-0194), and R23 gave the joint in the
window (ADR-0199); each is on `main`. The owner told the window lane to start R27 on 2026-11-29, and the coordinating session of
the lanes gave the numbers TASK-0503, ADR-0202, R-0087 and the version v0.485, which it renumbers at the merge. The branch
`r27-turn-and-snap` starts from `d583b84a` (v0.483).

## Goal

A person turns a body that no joint holds by a number of degrees about an axis that they see, and puts a body on a face of another
body with two taps, with no change of the engine.

## Scope (in)

1. "Turn" on the ring and in the command line of a body that no joint holds, and its pad of a turn about the axis of the view,
   which sends one `PlaceBody` (ADR-0202 items 1 and 2).
2. "Snap" for a body with a selected face, its arm, and the tap that sends one `PlaceByConnectors`, or nothing when an agent or
   an undo changed the armed body (items 3 and 4).
3. ADR-0202, the tests, the roadmap, the ledger and the counts of the tests.

## Scope (out)

- A change of `Engine.Contracts`, of `Engine.Core`, of `3DEngine.Core` or of a shader; no new diagnostic code.
- A turn handle for a body that no joint holds, a datum as a connector, a preview of the snap, a snap that adds a joint, and the
  turn of a mesh body (item 5).
- The findings V241 to V245 of the review of 2026-11-29: P0.204 (TASK-0502) holds them.

## Acceptance criteria

- [x] A body that no joint holds has "Turn" in the command line, and "Snap" when a face is selected; the ring has them where it has
  room, and a small ring and a portrait ring keep the tools and the layout of before; a mesh body and a held body have neither
  (`BodyPlaceTests`, `RingToolsTests`, `ResponsiveLayoutTests`).
- [x] The pad "Turn about" the axis of the view starts at 0, and an apply gives one action with that axis.
- [x] A turn of 90 degrees gives exact numbers, keeps the centre of the box of the body, and is one `PlaceBody`; a whole turn and an
  angle that is not finite send nothing.
- [x] A snap of the face "-z" of the child to the face "+z" of the parent is one `PlaceByConnectors` and puts the child on the
  parent, face to face; a changed body, a tap on no body or on the armed body, and a face with no name send nothing.
- [x] An injection in each part makes a named test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

ADR-0202 holds the decisions and the alternatives. Each choice takes the recommended option.

## Outcome

Status: Done · commit (the merge of the branch r27-turn-and-snap) · v0.485

## Method

Mechanical: the segments "Turn" and "Snap", the icon of "Snap", the two actions, the two commands of `BodyActions`, the roadmap
rows and the counts of `eng/test-floor.txt`.

Judgement: the axis of the view for the pad, the turn about the centre of the box, a pad of a change and not of a value, the
selected face as the connector of the child, and the arm that sends nothing for a changed body (ADR-0202, "Alternatives
considered").

Weakest: no person saw the window. The tests do not draw the icon of "Snap" in a picture, and the pick of the tap of the snap is
tested through `BodyActions` with a hit that the test gives, not through the host of the window.

## Progress

- 2026-11-29: opened from `d583b84a` (v0.483) on the branch `r27-turn-and-snap`; ADR-0202, "Turn" and its pad, "Snap" and its arm,
  9 new tests, 8 injections that each fail a named test, the roadmap and the ledger entry v0.485.
- 2026-11-29: the full `dotnet test` failed in 20 tests of the ring and of the layout: "Turn" on each ring made small rings grow
  over the rows and the windows. The owner answered "Ring if room": "Snap" and then "Turn" leave a ring with no room first. The
  fixed label lists of the large landscape rings (`RingToolsTests`, `RingImageTests`, `ProposalArcTests`, `JointTurnTests`) now
  have "Turn"; `BodyPlaceTests` has 8 tests, and 5 injections more each failed a named test.
- 2026-11-29: took `main` at `0f847a22` (v0.484), with the review of 2026-11-29 (TASK-0501); the ledger entry stays v0.485.
- 2026-11-29: run 46242825415 of `8ae80363` passed on each job. Closed at v0.485.
