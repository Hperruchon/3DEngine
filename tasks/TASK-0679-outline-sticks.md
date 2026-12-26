---
id: 0679
title: An outline drawn on a face sticks to the part
status: Active
phase: B2.11
opened: 2026-12-26
depends-on: [0678]
governed-by: [0007, 0009, 0019, 0023, 0025, 0026, 0027, 0029, 0030, 0031, 0032, 0033, 0034, 0036, 0038, 0041, 0046, 0047, 0052, 0053, 0054, 0056, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0115, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0146, 0148, 0149, 0150, 0151, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0184, 0186, 0187, 0188, 0190, 0199, 0202, 0205, 0206, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0244, 0245, 0246, 0247, 0249, 0257, 0260, 0261, 0266, 0267, 0268, 0288, 0292, 0306, 0307, 0308, 0309, 0601, 0800, 0802, 0803]
writes:
  create:
    - Client.App.Tests/StickEdgesTests.cs
    - Client.App/StickEdges.cs
    - tasks/TASK-0679-outline-sticks.md
  modify:
    - Client.App.Tests/BodyRowsTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App/HistorySteps.cs
    - Client.App/SessionScreen.cs
    - Client.App/ShapeDrag.cs
    - Client.App/SketchActions.cs
    - Client.App/SketchOverlay.cs
    - Client.App/SketchValues.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/WindowUi.Rows.cs
    - Client.App/WindowDispatch.Sheet.cs
    - Client.App/WindowDispatch.cs
    - Design.Tests/Assembly/LidCase.cs
    - Design.Tests/Governance/window-text-known-places.txt
    - Design.Tests/Scenarios/ScenarioFixtures.cs
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - testdata/**
---

# TASK-0679: An outline drawn on a face sticks to the part

## Motivation

The outline moved on a grid of 5 mm, so it never met the edge of a box of 104 mm (row B2.11, `docs/design/screens.md` 2.2).

## Scope (in)

- `StickEdges.cs` reads the outside edges, the inside edges and the two middles of the face. The nearest one within 12 points takes the end.
- The gesture writes the edge references of ADR-0052 and the constraints of today, in one group.
- A size typed by hand frees the end where the gesture ended.
- The rows of the details of a part are in the language of the person.

## Scope (out)

- No new command and no new kind of constraint. The centre of a circle on the middle takes the place and does not keep it.

## Acceptance criteria

- On PC and phone, one gesture gives 104 x 2. The box goes to 144 and the outline is 144 x 2.
- The reach is 12 points at each zoom. The drawing shows during the gesture what it sticks to.
- One undo takes the whole gesture. An edge that leaves keeps the outline.
- The scenario `outline-sticks` gives the same part by commands.

## Outcome

Status: Active

## Method

Weakest: no person tried it with a finger on a real phone.

Self-review: the tests asked each case of the row, and three faults came out. A side whose end was on the middle lost its direction when a
size was typed. An edge that the solver cannot hold gave a refusal: now the outline is loose, and the window says it. The third is older
(B2.10): after a refused gesture the undo had a group, the bus always refused it, and half of an outline stayed.
