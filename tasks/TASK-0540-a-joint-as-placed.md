---
id: 0540
title: A joint at the current place of the child, and a connector from numbers on each body
status: Done
phase: P11c1
opened: 2026-12-10
depends-on: [0539]
governed-by: [0004, 0006, 0007, 0012, 0015, 0016, 0019, 0020, 0021, 0025, 0027, 0028, 0029, 0030, 0031, 0032, 0033, 0034, 0037, 0045, 0060, 0072, 0073, 0074, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0112, 0113, 0114, 0116, 0119, 0120, 0122, 0124, 0127, 0128, 0129, 0130, 0131, 0132, 0133, 0135, 0136, 0137, 0138, 0139, 0140, 0150, 0152, 0153, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0179, 0181, 0184, 0187, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0199, 0202, 0204, 0209, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0226, 0227, 0228]
writes:
  create:
    - tasks/TASK-0540-a-joint-as-placed.md
    - docs/adr/0228-a-joint-as-placed.md
    - Engine.Tests/Commands/JointAsPlacedTests.cs
  modify:
    - tasks/TASK-0540-a-joint-as-placed.md
    - docs/adr/0228-a-joint-as-placed.md
    - docs/adr/0193-the-joints-of-a-part.md
    - docs/adr/0209-the-connector-of-a-mesh-body.md
    - docs/adr/0212-the-mesh-tools-of-the-window.md
    - docs/adr/0227-a-joint-follows-an-edit.md
    - docs/adr/README.md
    - Engine.Core/CommandBus.cs
    - Engine.Core/Commands/AddJointCommand.cs
    - Engine.Core/Commands/AddJointCommandHandler.cs
    - Engine.Core/Commands/JointTree.cs
    - Engine.Core/Commands/JointResults.cs
    - Engine.Core/Commands/JointFollow.cs
    - Engine.Core/Determinism/CrossPlatformProbe.cs
    - Engine.Tests/ReplayDeterminism/CrossPlatformHashTests.cs
    - Engine.Tests/Commands/MeshConnectorTests.cs
    - 3DEngine.App/JointArm.cs
    - 3DEngine.App/BodyActions.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.Place.cs
    - 3DEngine.App/Ui/DesktopUi.Ring.cs
    - 3DEngine.App/Ui/DesktopUi.Command.cs
    - 3DEngine.ImageTests/MeshToolTests.cs
    - 3DEngine.ImageTests/RingToolsTests.cs
    - 3DEngine.ImageTests/RingImageTests.cs
    - 3DEngine.ImageTests/ProposalArcTests.cs
    - docs/diagnostics.md
    - docs/android-test-sheet.md
    - docs/register.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0540 — A joint at the current place of the child, and a connector from numbers on each body

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P11c1 of `docs/roadmap.md` (Q2 A and C1 A of 2026-12-05, G5 A of 2026-12-06, Q6 A of the review of the phone). `AddJoint`
moves the child until its connector meets the connector of the parent (ADR-0193 item 3), so a person who placed the panels of
a shelf by hand cannot fix them where they are. The frame from numbers of ADR-0209 takes only a mesh body, and "Joint" is on
the ring of a mesh body only (ADR-0212 item 1). The change adds a field to the schema of `AddJoint`, so ADR-0228 comes in the
same commit.

## Goal

A person fixes the panels of a shelf that the person placed by hand, and nothing moves.

## Scope (in)

1. The option `asPlaced` of `AddJoint`, with no value, and the computed child connector (ADR-0228 items 1 and 2).
2. The frame from numbers on each body (item 3).
3. "Joint" on each body that no joint holds, and the joint as placed in the window (item 4).
4. A frame that goes through the move of its body, and a face frame that keeps its direction U (items 5 and 6).
5. The step of the probe of the determinism hash, and the new hash in step 10 of `docs/android-test-sheet.md` (item 7).
6. ADR-0228, which amends ADR-0193 items 3, 4 and 6, ADR-0209 item 2, ADR-0212 items 1 and 5, and ADR-0227 item 2.

## Scope (out)

- The run of the phone with the new probe: the step of the owner (R-0090).
- The kind `planar` and the free motions: P11c2.
- The phone: the phone shows no ring tool of a joint yet.

## Acceptance criteria

- [x] A board placed by hand with a turn and joined as placed to a face of a side does not move; its record does not change;
      a `PlaceBody` of the side carries it; an open of the file gives the same records.
- [x] A pivot and a slider as placed start at the zero, and `SetJointValue` moves the child from there.
- [x] A child connector, a value, and limits that do not hold the zero are refused; an entry with no option keeps its bytes.
- [x] A frame from numbers takes a native body.
- [x] A `Translate` and a `Rotate` of the parent carry the child of a joint as placed, with a frame from numbers and with a face.
- [x] "Joint" is on the ring and in the command line of each body that no joint holds; a tap on a face of another native body
      or three rim taps on a mesh body and a kind send one `AddJoint` with `asPlaced`, and the child stays where it is.
- [x] The probe has the new step, and the hash of the probe of before this task is still `3466949c…`.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes.

## Decisions

The owner decided the row (Q2 A, C1 A, G5 A and Q6 A). On 2026-12-10 the owner took the recommended option of four questions:
the field `asPlaced`, no value, a tap on the parent, and a frame that follows a move (ADR-0228, "Context"). The session chose
the formula of the move of a frame, the direction U that a face frame keeps, the three labels of the kinds, and the messages of
the line of the document. The owner can change these choices.

## Method

Mechanical: the field and its schema entry, the removal of one refusal, the ring and command line conditions, the index of the
            ADRs, the history lines of the amended ADRs, the hash in the test sheet, and the test floor.
Judgement:  the computed child connector; the move of a frame through the step that consumed its body; the direction U of a
            frame that is read again; the states of the arm of "Joint".
Weakest:    the computed child connector names no face, so an edit of the shape of the child does not move it. A log of K32
            whose `Rotate` turned a parent with a joint can give another turn of the child (ADR-0228 item 7).
Self-review: the session read its own diff before the commit: the handler, the frame code, the follow, the probe, the arm, the
            ring and the documents. The first run of the move test failed after a `Rotate` of the side with a face connector:
            the face frame took a new U from the axes of the Document and turned the board about the normal; the session added
            item 6. The first run of the file test failed because the file started after the first commands; the test now
            creates the file first. Two injections first missed their text because of the line ends; the session ran them again.
            It read ADR-0193, ADR-0209, ADR-0212 and ADR-0227, not each ADR of the field `governed-by`, which the gate computes
            from the write set.

## Progress

- 2026-12-10: opened. The owner took the recommended option of four questions. The engine, the probe, the window and the
  tests. Nine injections, each restored from its saved text, made a named test fail.
- 2026-12-10: a clean build has 0 warnings; `dotnet build 3DEngine.Android` passes; the tests give 2263, 399, 3 and 1112;
  the write-set check and `eng/repo-gates` pass. Run 48494525104 of `779bfd53` passed each of its 7 jobs in attempt 1, with
  the same hash on the three runners. The self-review found that item 6 also keeps the U of a datum connector; a datum takes
  its U by a rule of the axes too, so the session kept the code and made items 6 and 7 of ADR-0228 say it. Closed at v0.524.
