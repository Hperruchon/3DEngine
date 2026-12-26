---
id: 0684
title: The frame X, Y, Z in the window
status: Active
phase: B2.17
opened: 2026-12-26
depends-on: [0683]
governed-by: [0007, 0137]
writes:
  create:
    - tasks/TASK-0684-frame-x-y-z.md
  modify:
    - Client.App.Tests/AppWindowTests.cs
    - Client.App.Tests/NumberPadTests.cs
    - Client.App.Tests/PartFoldTests.cs
    - Client.App/Ui/AppWindow.cs
    - Client.App/Window/NumberPad.cs
    - Client.App/Window/PartFold.cs
    - Client.Core/Numeric/NumericPad.cs
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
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

Status: Active

## Method

- The values of the mock-up are the judge of the calculation.
