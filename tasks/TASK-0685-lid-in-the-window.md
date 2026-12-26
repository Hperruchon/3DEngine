---
id: 0685
title: The lid in the window
status: Active
phase: B5.3
opened: 2026-12-26
depends-on: [0684]
governed-by: [0007, 0009, 0019, 0023, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0085, 0086, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0110, 0111, 0114, 0116, 0120, 0124, 0127, 0129, 0130, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0257, 0266, 0275, 0289, 0291, 0292, 0307, 0308, 0309, 0601, 0800, 0802, 0803]
writes:
  create:
    - tasks/TASK-0685-lid-in-the-window.md
  modify:
    - Client.App.Tests/BodyOriginTests.cs
    - Client.App.Tests/OuterSizesTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App/BendingCard.cs
    - Client.App/ConstraintCard.cs
    - Client.App/FitCard.cs
    - Client.App/HistorySteps.cs
    - Client.App/OrderRun.cs
    - Client.App/PreviewTexts.cs
    - Client.App/ProposedValues.cs
    - Client.App/SessionBodies.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Window/OuterSizes.cs
    - Client.App/Window/RemoveCard.cs
    - Design.Core/LogOrder.cs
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

# TASK-0685: The lid in the window

## Motivation

The engine makes a lid that slides and a lid that turns, and a person cannot ask for one in the window (row B5.3).

## Scope (in)

- « Couvercle » in Assembler, and in Dessiner when the part in hand is hollow.
- The card of the lid: its kind, its sizes, its catch. A second tap opens the same lid with its values.
- The lid opens and closes on the screen.
- « Boîte à couvercle » on the start page.
- A part with no name shows « Pièce 1 », and always the same number.

## Scope (out)

- The kind « Emboîté », which the row B5.13 makes.

## Acceptance criteria

- The sentences of the row B5.3 in `docs/design/order.md`, one test for each, on a computer and on a phone.

## Outcome

Status: Active

## Method

- The engine calculates each shape and each word. The window only sends the numbers of the card.

Self-review: the author read the diff.
