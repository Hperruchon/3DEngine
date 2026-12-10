---
id: 0539
title: A joint follows an edit, and a body keeps its shown name and its place through its origin
status: Done
phase: K32
opened: 2026-12-10
depends-on: [0538]
governed-by: [0004, 0006, 0007, 0008, 0012, 0013, 0015, 0016, 0019, 0020, 0021, 0025, 0027, 0028, 0029, 0030, 0031, 0032, 0033, 0034, 0037, 0045, 0054, 0060, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0107, 0108, 0109, 0110, 0112, 0113, 0114, 0116, 0117, 0119, 0120, 0121, 0123, 0124, 0125, 0127, 0129, 0131, 0138, 0140, 0153, 0163, 0166, 0167, 0168, 0172, 0174, 0175, 0178, 0179, 0181, 0184, 0187, 0188, 0190, 0191, 0193, 0194, 0197, 0198, 0199, 0204, 0217, 0218, 0220, 0221, 0226, 0227]
writes:
  create:
    - tasks/TASK-0539-a-joint-follows-an-edit.md
    - docs/adr/0227-a-joint-follows-an-edit.md
    - Engine.Core/Commands/JointFollow.cs
    - Engine.Tests/Commands/JointFollowTests.cs
    - 3DEngine.ImageTests/BodyOriginTests.cs
  modify:
    - tasks/TASK-0539-a-joint-follows-an-edit.md
    - docs/adr/0227-a-joint-follows-an-edit.md
    - docs/adr/0193-the-joints-of-a-part.md
    - docs/adr/0194-the-loose-state-the-intended-pairs-and-the-snap-by-connectors.md
    - docs/adr/README.md
    - Engine.Contracts/BodyRecord.cs
    - Engine.Core/CommandBus.cs
    - Engine.Core/Commands/TranslateCommandHandler.cs
    - Engine.Core/Commands/RotateCommandHandler.cs
    - Engine.Core/Features/FeatureList.cs
    - Engine.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - 3DEngine.App/SessionBodies.cs
    - 3DEngine.App/HistorySteps.cs
    - 3DEngine.App/ProposedValues.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - 3DEngine.App/Ui/DesktopUi.Fixed.cs
    - 3DEngine.App/Ui/DesktopUi.Overlay.cs
    - 3DEngine.App/Ui/DesktopUi.Panel.cs
    - 3DEngine.App/Ui/DesktopUi.Preview.cs
    - Engine.Tests/Commands/JointFindingsTests.cs
    - Engine.Tests/Commands/RotateCommandTests.cs
    - docs/diagnostics.md
    - docs/register.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
---

# TASK-0539 — A joint follows an edit, and a body keeps its shown name and its place through its origin

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K32 of `docs/roadmap.md` (G1 A of the review of 2026-12-06). `AddJoint` reads each connector frame one time, so a later
edit of a shape does not move the child, and a `Translate`, a `Rotate` or a boolean consumes its body, so the joint places
nothing after it (R-0083). Item B6 of the review of the phone found that the same consumption changes the shown name of a body
and moves it to the end of the list (Q4 A). The change adds a field to `BodyRecord` and a member to `body.created`, so
ADR-0227 comes in the same commit (`CLAUDE.md`, "Stop and ask").

## Goal

A joint stays on its bodies through each move and each edit, the child follows, and a person sees one name and one place for
each body.

## Scope (in)

1. A step of the bus after each command: each joint names the live end of the chain of consumers of its two bodies, reads
   its connectors again when a body is new or changed its shape, and its tree places its children again (ADR-0227 items 1
   to 4).
2. The refusal of a `Translate` and of a `Rotate` of the tight child of a joint (item 6).
3. The optional field `Origin` of `BodyRecord`, the member `origin` of `body.created`, and the shown name and the place in
   the list of the window and the phone (item 5).
4. ADR-0227, which amends ADR-0193 items 2 and 6 and the consequence of finding E254 in ADR-0194.
5. The tests, and the close of R-0083.

## Scope (out)

- A report of a connector whose face a cut removed: P25.
- The constraints of an assembly: P11c1 and the rows after it.

## Acceptance criteria

- [x] A shelf keeps its joint after a `Translate` of the side and after a new thickness of the side, and the board follows
      in its record, its box and its faces.
- [x] The moved side keeps its name and its origin; an unnamed moved body keeps its shown name and its place in the list of
      the window, after an event and after the first read of a new client.
- [x] One Undo reverses the move and the follow; a Redo and an open of the file give the same records and faces.
- [x] A `Translate` and a `Rotate` of a tight child are refused with `E-JOINT-PLACED`; a loose child moves, and its joint
      follows the new body.
- [x] A boolean gives the joint to its result; a boolean of the two bodies of a joint leaves the joint as it was.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes.

## Decisions

The owner decided the row (G1 A and Q4 A of 2026-12-06). On 2026-12-10 the owner took the recommended option of three
questions: a step of the bus, the refusal of a move of a tight child, and an origin on the body (ADR-0227, "Context"). The
session chose the triggers of a new read of a connector, the rule for a joint whose two bodies end at one body, the origin of
the first consumed body, and the order of the first read of a client. The owner can change these choices.

## Method

Mechanical: the new field and its event member, the schema of `body.created`, the five places of the shown name in the
            client, the index of the ADRs, the history lines of ADR-0193 and ADR-0194, and the test floor.
Judgement:  the follow as a second effect of the commit, merged into the step of the command so that one Undo reverses it;
            the triggers of a new read; the placements of the follow in the feature list; the origin of the first consumed
            body; the refusal of a move of a tight child.
Weakest:    a connector whose face a cut removed keeps its old frame, and no check reports it before P25. A log of before
            K32 can give other placements, or not open when it moves a tight child (ADR-0227 items 4 and 6).
Self-review: the session read its own diff before the commit: the bus, the follow, the two refusals, the origin, the
            feature list, the client and the documents. A first full run found a new image test outside the collection of the
            devices and a field `governed-by` that the gate computes; the session corrected both. The first injection showed
            that the shelf test read only the box of the board, so the faces were in the old place; the session gave the
            follow placements to the feature list and added the face check. It read ADR-0193, ADR-0194, ADR-0157 item 1 and
            ADR-0059 item 3, not each ADR of the field `governed-by`, which the gate computes from the write set.

## Progress

- 2026-12-10: opened. The owner took the recommended option of three questions. The follow, the refusal, the origin, the
  client and the tests. Four injections, each restored from its saved text, made a named test fail.
- 2026-12-10: a clean build has 0 warnings; `dotnet build 3DEngine.Android` passes; the tests give 2255, 399, 3 and 1109;
  the write-set check and `eng/repo-gates` pass. Run 48435993398 of `9e9a6ad8` passed each of its 7 jobs in attempt 1. Closed at v0.523.
