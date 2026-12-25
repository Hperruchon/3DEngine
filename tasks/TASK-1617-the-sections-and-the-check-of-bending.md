---
id: 1617
title: The app finds the thin bar in a part, and a tap says if it holds
status: Done
phase: S4.1
opened: 2026-12-25
depends-on: [1202, 1207, 1613]
governed-by: [0004, 0007, 0013, 0016, 0018, 0019, 0025, 0027, 0028, 0029, 0030, 0032, 0033, 0034, 0037, 0060, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0112, 0113, 0114, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0137, 0138, 0139, 0140, 0150, 0152, 0153, 0155, 0158, 0163, 0166, 0167, 0168, 0169, 0170, 0171, 0172, 0174, 0176, 0177, 0179, 0184, 0187, 0188, 0191, 0193, 0194, 0195, 0197, 0198, 0199, 0200, 0201, 0202, 0203, 0205, 0211, 0212, 0215, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0226, 0228, 0229, 0231, 0232, 0233, 0234, 0235, 0236, 0237, 0238, 0239, 0240, 0241, 0242, 0243, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0257, 0259, 0261, 0262, 0263, 0264, 0265, 0266, 0268, 0275, 0276, 0288, 0289, 0290, 0291, 0292, 0298, 0299, 0301, 0302, 0401, 0601, 0604, 0605, 0800, 0801, 0802, 0803]
writes:
  create:
    - tasks/TASK-1617-the-sections-and-the-check-of-bending.md
    - Client.App.Tests/BendingToolTests.cs
    - Client.App/BendingCard.cs
    - Client.App/BendingChecks.cs
    - Client.App/Window/BendingTool.cs
    - Design.Core/Queries/CheckBendingQuery.cs
    - Design.Core/Queries/CheckBendingQueryHandler.cs
    - Design.Core/Queries/HeldArm.cs
    - Design.Core/Queries/SolidSlices.cs
    - Design.Mechanics/Bars/HeldBar.cs
    - Design.Mechanics/Bars/Section.cs
    - Design.Tests/Mechanics/HeldBarTests.cs
    - Design.Tests/Mechanics/SectionTests.cs
    - Design.Tests/Queries/CheckBendingTests.cs
    - docs/adr/0803-the-bar-in-a-solid-and-the-check-of-its-bending.md
  modify:
    - tasks/TASK-1617-the-sections-and-the-check-of-bending.md
    - Client.App.Tests/RingTurnTests.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Ui/WindowUi.Ring.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Mechanics/Bars/Bar.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0276-the-long-checks-run-after-the-serial-section.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/design/sheets/resistance.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Data/Cases/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1617 — The app finds the thin bar in a part, and a tap says if it holds

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S4.1 of `docs/design/order.md`. The rows S1.2 and S1.3 have the laws of a bar and of a catch, and no person can use them. The row takes the smaller
scope of its last column: catch and clip only.

## Goal

A person touches a thin part and types a force, and the app says how far the part bends and if it holds.

## Scope (in)

- The cut of any solid: area, centre, second moments and shear area.
- The bar between a force and the face that holds the part, found in the solid.
- The query `CheckBending` with the four words and their reasons, and the code `E-CHECK-FORCE-INVALID`.
- The tool in the window: the face, the point, the force, the answer.

## Scope (out)

- Plates, compression, thin zones and two held ends: S4.2. A saved question and the check of a catch: B5.6. The whole part: S8.
- `docs/design/sheets/pieces-reliees.md`, sections 1 and 5: no force of the motion comes to this tool yet.

## Acceptance criteria

- [x] A tapered bar, a T, a tube and one arm of the lid of box 1 give their area, second moment and length within 0.01 %.
- [x] A curved arm, a hole, a thin body behind the bar and a bar two times as long as thick are "not verified", with the reason.
- [x] No material says so. A filling that is not known never gives "good" above 2.4 mm.
- [x] A judge compares the cut with another calculation on random shapes, and each planted error fails.
- [x] A person makes the check with three gestures at 384 x 823 and on the PC, and a picture shows each one.

## Progress

- 2026-12-25: opened on the branch `s4-1-bending`, from main at v0.673. The cuts, the search in the solid, the laws and the query.
- 2026-12-25: the tool "Ça tient ?" in the window, its card, its texts and its pictures at the two sizes.
- 2026-12-25: the review of another agent found three ways to a false "good": a bar that shifts to one side, a round that meets the body at an angle, and
  a stiffness across the layers with no low side. They are corrected with their tests, and also the high, medium and low findings.
- 2026-12-25: the full run of the tests found two lists that did not know the new query: the scene of `DocumentWriteGateTests` and `readers.txt`.
- 2026-12-25: ten of the twelve pictures had no part. The test gave a new scene to a renderer that knows one scene. The test now looks for the part.
- 2026-12-25: the second look of the review found one more way to a false "good": a sharp corner a little under the top of the body. It is corrected with
  five shapes in the test, and seven planted faults of seven make a test fail.
- 2026-12-25: the look at this correction found another false "good": the sharp tip of a narrow gap between the bar and a wall. It is corrected with seven
  tests. Five planted faults of five make a test fail, and one of them is the smaller correction that reads only the lowest corner of the wall.
- 2026-12-25: the documents, the counts and the ledger. The last look of the review has no finding. The task is Done.
- 2026-12-25: rebased on main at v0.683. The query already refused a body with a fault (ADR-0401), and `BodyWithAFaultTests` now holds this. A planted fault that
  hides the fault from the query makes this test fail. Two lines of `unused-known-cases.txt` that a program uses now are gone.

## Method

The laws come from the design sheets. The limits that no sheet has are our own calculation, and ADR-0803 item 7 lists them. No case changed.

Weakest: the places where a solid can hide a sharp corner. Each look of the review found a new one, and the rule now refuses "good" for each wall and each growth of
the body within one thickness of the foot. A measured part has not confirmed a word.

Self-review: another agent read the diff in four looks. The first three found five ways to a false "good": a bar that shifts to one side, a round that meets the
body at an angle, a stiffness with no low side, a sharp corner under the top of the body, and the sharp tip of a narrow gap beside a wall. Each one is
corrected with its tests. The fourth look tried 232 fixed gaps and 150 random ones on commit 76a04997, and it has no finding. It did not try a wall that
is a concave arc.
