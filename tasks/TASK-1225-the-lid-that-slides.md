---
id: 1225
title: The lid that slides, made from its box
status: Done
phase: B5.2
opened: 2026-12-25
depends-on: [1210, 1213, 1217]
governed-by: [0004, 0007, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0029, 0031, 0033, 0037, 0054, 0055, 0059, 0060, 0072, 0076, 0083, 0089, 0112, 0114, 0127, 0129, 0143, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0181, 0188, 0190, 0191, 0193, 0194, 0195, 0196, 0197, 0198, 0200, 0201, 0203, 0206, 0211, 0215, 0220, 0223, 0226, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0276, 0286, 0288, 0289, 0290, 0291, 0298, 0299, 0301, 0302, 0304, 0401, 0602, 0604, 0605, 0606, 0607, 0608, 0609, 0610, 0613, 0616, 0800, 0805, 0807, 0808]
writes:
  create:
    - tasks/TASK-1225-the-lid-that-slides.md
    - docs/adr/0616-the-lid-that-slides-and-the-place-of-its-stop.md
    - Design.Core/Commands/CreateLidCommand.cs
    - Design.Core/Commands/CreateLidCommandHandler.cs
    - Design.Core/Commands/CutForLidCommand.cs
    - Design.Core/Commands/CutForLidCommandHandler.cs
    - Design.Core/Commands/SetLidCommand.cs
    - Design.Core/Commands/SetLidCommandHandler.cs
    - Design.Core/ShapeSteps/LidCutStep.cs
    - Design.Core/ShapeSteps/LidShape.cs
    - Design.Core/ShapeSteps/LidStep.cs
    - Design.Tests/Lids/LidTests.cs
  modify:
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/Commands/RemoveFeatureCommandHandler.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Features/Regeneration.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/CheckTravelQueryHandler.cs
    - Design.Core/Queries/GetFeaturesQuery.cs
    - Design.Core/ShapeSteps/HollowShape.cs
    - Design.Core/ShapeSteps/ShapeStep.cs
    - Design.Core/ShapeSteps/ShapeStepList.cs
    - Design.Tests/Objects/Cases/today.json
    - Design.Tests/Objects/ObjectFileTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0239-the-overlap-of-a-joint-pair-is-a-fault.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  delete: []
  forbid: []
---

# TASK-1225 — The lid that slides, made from its box

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B5.2 of `docs/design/order.md`. The good files of B5.0 hold a box with a drawn lid, and B5.1 made the order check end on it.

## Goal

A box gets a lid that slides with commands, the lid follows the box, and the travel gives the place of a stop.

## Scope (in)

- `CutForLid`, `CreateLid` and `SetLid` for the kind `slide`.
- The first overlap of a joint pair in `CheckTravel`, to 0.001 mm.

## Scope (out)

- The window (B5.3), the catch (B5.5), the hinge (B5.8), the clip (B5.10), the rim (B5.13) and `lipRise` (B8.4).

## Acceptance criteria

- [x] From 100 to 140 mm the gap stays 0.33 mm.
- [x] A lid that stops at half is refused with the place.
- [x] The case 1-E gives 51.200 mm with a travel of 104.8 and with one of 110.
- [x] The step gives the volumes of the good file of box 1, within 0.01 mm3.

## Outcome

Status: Done · the commit that closes this task · v0.727

## Method

Mechanical: the texts, the codes, the lists and the counts.
Judgement:  the body that is accepted, the joint that names a face on both sides, and what counts as an overlap in a half.
Weakest:    1-E in the object file starts its travel at 10 mm, after the bumps, because the overlap of the catch waits for B5.5.
Self-review: another agent reviewed the change and accepts ADR-0616. It calculated the volumes, 220 random sliders and 150 random pivots in its own way. It found no
            critical or high fault. Three findings are corrected: a thin layer that was taken as the stop, two false limits, and a hollow that could leave behind a move.

## Progress

- 2026-12-25: opened on the branch `b5-2-lid`. The three commands, the halving and their tests are written. A second calculation in the tests gives the same box and lid
  for 180 random boxes. Five planted faults on the calculation each make a test fail.
- 2026-12-25: the findings of the review are corrected, with three tests.
- 2026-12-26: the three numbers of the direction declare their unit.
- 2026-12-26: closed at v0.727.
