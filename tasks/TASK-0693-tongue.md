---
id: 0693
title: The tongue and its groove in one tool
status: Done
phase: B5.12
opened: 2026-12-26
depends-on: [0692]
governed-by: ['0315', '0607', '0609']
writes:
  create:
    - Client.App.Tests/TongueToolTests.cs
    - Client.App/TongueArm.cs
    - Client.App/Window/TongueTool.cs
    - Client.App/WindowDispatch.Tongue.cs
    - Design.Core/Commands/AddTongueCommand.cs
    - Design.Core/Commands/AddTongueCommandHandler.cs
    - Design.Core/Commands/CutTongueGrooveCommand.cs
    - Design.Core/Commands/CutTongueGrooveCommandHandler.cs
    - Design.Core/Commands/SetTongueCommand.cs
    - Design.Core/Commands/SetTongueCommandHandler.cs
    - Design.Core/Commands/TongueHandler.cs
    - Design.Core/ShapeSteps/GrooveShape.cs
    - Design.Core/ShapeSteps/TongueBlock.cs
    - Design.Core/ShapeSteps/TonguePlace.cs
    - Design.Core/ShapeSteps/TongueShape.cs
    - Design.Core/ShapeSteps/TongueStep.cs
    - Design.Tests/Lids/Cases/tongue.json
    - Design.Tests/Lids/TongueTests.cs
    - docs/adr/0315-the-tongue-and-its-groove.md
    - tasks/TASK-0693-tongue.md
  modify:
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/LidTextsTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App/FaceArm.cs
    - Client.App/HistorySteps.cs
    - Client.App/LidPlan.Read.cs
    - Client.App/PartEdges.cs
    - Client.App/SessionScreen.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowCommands.cs
    - Client.App/Window/HistoryList.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.Hollow.cs
    - Client.App/WindowDispatch.cs
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/ShapeSteps/LidShape.cs
    - Design.Core/ShapeSteps/ShapeStep.cs
    - Design.Core/ShapeSteps/ShapeStepList.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - docs/CURRENT-STATE.md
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
    - eng/test-floor.txt
  delete: []
  forbid:
    - testdata/**
---

# TASK-0693: The tongue and its groove in one tool

## Motivation

Two printed parts need a tongue and a groove to stay in line, and a person must not draw them (row B5.12, `screens.md`, « Languette »).

## Scope (in)

- `AddTongue`, `CutTongueGroove` and `SetTongue`, with three codes (ADR-0315).
- « Languette » in the window: the edge, « Tout le tour », the two sizes, the other part, the gap, « Créer » and the later change.

## Scope (out)

- Round and sloped edges. A catch on the tongue.

## Acceptance criteria

- A second agent writes the volumes and the gap for one edge, three edges and the whole rim of box 1.
- No sketch is necessary. A new size of the box moves the tongue and the groove, and the gap stays.
- A wall that becomes too thin is refused with its place. One undo removes the two steps.

## Outcome

Status: Done · the commit that closes this task · v0.821

## Method

- Cases: `Design.Tests/Lids/Cases/tongue.json`, by a second agent before the code. Two planted faults: 15 of 28 tests failed, then 1 of 28. The review gave six more tests.
- A review by another agent, one time, because the row can say "good" for a wall.

Self-review: the author read the diff.

## Progress

- 2026-12-26: the case file, the three commands, the tool, the tests, the pictures, ADR-0315 and the documents.
- 2026-12-26: the review found a false "good" of `SetTongue` after a later cut, a missing roof and a false refusal. The code, six tests, ADR items 3 and 7 and the limits are corrected.
- 2026-12-26: the second look found an exception and a false refusal when a part of the tongue is not under the other body. The code and three tests are
  corrected. The end of the judgement at a move or a union is in ADR item 7 and in the limits. A text test of B5.7 follows the new text.
- 2026-12-26: the heading of the ledger and the list of the tests that read files are corrected. The task is done.
- 2026-12-26: the judgement of a new size is in the folder of the steps, as ADR-0602 asks.
- 2026-12-26: the correction is complete; the task is Done again.
