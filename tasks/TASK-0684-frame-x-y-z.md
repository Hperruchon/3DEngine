---
id: 0684
title: The frame X, Y, Z in the window
status: Done
phase: B2.17
opened: 2026-12-26
depends-on: [0683]
governed-by: [0007, 0009, 0019, 0023, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0085, 0086, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0110, 0111, 0114, 0116, 0120, 0124, 0127, 0129, 0130, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0257, 0266, 0275, 0289, 0291, 0292, 0307, 0308, 0309, 0601, 0800, 0802, 0803]
writes:
  create:
    - Client.App.Tests/FrameAxesTests.cs
    - Client.App/AxesPlace.cs
    - Client.App/Window/FrameAxes.cs
    - tasks/TASK-0684-frame-x-y-z.md
  modify:
    - Client.App.Tests/AppWindowTests.cs
    - Client.App.Tests/NumberPadTests.cs
    - Client.App.Tests/PartFoldTests.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/AppWindow.cs
    - Client.App/Window/HiddenChip.cs
    - Client.App/Window/NumberPad.cs
    - Client.App/Window/PartFold.cs
    - Client.App/Window/WindowFrame.cs
    - Client.Core/Numeric/NumericPad.cs
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  delete:

  forbid:
    - testdata/**
---

# TASK-0684: The frame X, Y, Z in the window

## Motivation

The owner asked for the axes in each space, with the place of the thing in hand (row B2.17).

## Scope (in)

- Three axes at the bottom left. A touch on a letter looks along its axis, and a second touch from the other side.
- The place of the selected part or face from the origin, in millimetres, and the menu of the origin.
- The origin of the project or of a face. It is a choice of the view and follows its face.
- The open point of B2.15: a typed name or number is not lost.

## Scope (out)

- The origin in the saved project, and a place in the sheet of a drawing.

## Acceptance criteria

- The sentences of the row B2.17 in `docs/design/order.md`, one test for each.
- A press elsewhere applies a correct number or name. A wrong number stays with its reason.

## Outcome

Status: Done · the commit that closes this task · 2026-12-26

## Method

- The values of the mock-up are the judge of the calculation.
- Five planted faults in `AxesPlace` (a side that changes, the start for the middle, a minus zero, a turned part, the sign of Z): each one made a
  test fail.
- The pictures showed the axes over the part on a phone, and a control of 42 pixels. Both are corrected.

Self-review: the author read the diff. The origin is in the memory of the window only. The axes on the part follow a drag at its end.
