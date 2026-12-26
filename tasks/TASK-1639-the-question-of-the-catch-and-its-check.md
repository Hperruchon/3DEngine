---
id: 1639
title: A project keeps the question of a catch, and the check says if the catch holds
status: Done
phase: B5.6
opened: 2026-12-26
depends-on: [1635]
governed-by: [0004, 0007, 0008, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0029, 0031, 0033, 0037, 0045, 0060, 0072, 0083, 0089, 0112, 0114, 0127, 0129, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0211, 0215, 0220, 0223, 0226, 0227, 0231, 0232, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0288, 0289, 0290, 0291, 0292, 0297, 0298, 0299, 0301, 0302, 0304, 0307, 0401, 0404, 0405, 0406, 0604, 0605, 0606, 0607, 0608, 0609, 0610, 0613, 0616, 0618, 0800, 0801, 0805, 0807, 0808, 0810, 0812, 0813, 0814]
writes:
  create:
    - Design.Contracts/Strength/StrengthCheckRecord.cs
    - Design.Core/Commands/AddStrengthCheckCommand.cs
    - Design.Core/Commands/AddStrengthCheckCommandHandler.cs
    - Design.Core/Commands/RemoveStrengthCheckCommand.cs
    - Design.Core/Commands/RemoveStrengthCheckCommandHandler.cs
    - Design.Core/Commands/SetStrengthCheckCommand.cs
    - Design.Core/Commands/SetStrengthCheckCommandHandler.cs
    - Design.Core/Commands/StrengthCheckResults.cs
    - Design.Core/HistoryKinds/StrengthCheckKind.cs
    - Design.Core/Queries/CatchAnswer.cs
    - Design.Core/Queries/CatchReading.cs
    - Design.Core/Queries/CatchShape.cs
    - Design.Core/Queries/CheckCatchQuery.cs
    - Design.Core/Queries/CheckCatchQueryHandler.cs
    - Design.Core/Queries/GetStrengthChecksQuery.cs
    - Design.Core/Queries/GetStrengthChecksQueryHandler.cs
    - Design.Tests/Lids/CatchInputsTests.cs
    - Design.Tests/Lids/CheckCatchTests.cs
    - Design.Tests/Lids/StrengthCheckCommandTests.cs
    - docs/adr/0814-the-question-of-the-catch-and-its-check.md
    - tasks/TASK-1639-the-question-of-the-catch-and-its-check.md
    - testdata/projects/lid-and-its-question.3de
    - testdata/projects/lid-and-its-question.json
  modify:
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/HistoryKinds/RecordKinds.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Mechanics/SurfaceFriction.cs
    - Design.Core/Queries/LidCatch.cs
    - Design.Mechanics/Bars/Catch.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - Design.Tests/Http/EventPayloadSchemaTests.cs
    - Design.Tests/Mechanics/CatchTests.cs
    - Design.Tests/Mechanics/MotionInputsTests.cs
    - Design.Tests/Objects/Cases/today.json
    - Design.Tests/Objects/ObjectFileTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Persistence/OldProjectContent.cs
    - Design.Tests/Persistence/OldProjectTests.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - docs/CURRENT-STATE.md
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
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
    - testdata/projects/README.md
  forbid:
    - Design.Tests/Mechanics/Cases/**
    - testdata/projects/.gitattributes
    - testdata/projects/assembly-of-bodies.3de
    - testdata/projects/assembly-of-bodies.json
    - testdata/projects/bookcase-modules.3de
    - testdata/projects/bookcase-modules.json
    - testdata/projects/bookcase.3de
    - testdata/projects/bookcase.json
    - testdata/projects/lamp.3de
    - testdata/projects/lamp.json
    - testdata/projects/machine-and-electrics.3de
    - testdata/projects/machine-and-electrics.json
    - testdata/projects/part-references.3de
    - testdata/projects/part-references.json
    - testdata/projects/shapes.3de
    - testdata/projects/shapes.json
    - testdata/projects/sketches-and-sheets.3de
    - testdata/projects/sketches-and-sheets.json
    - testdata/projects/undo-and-faults.3de
    - testdata/projects/undo-and-faults.json
    - testdata/stl/**
---

# TASK-1639 — A project keeps the question of a catch, and the check says if the catch holds

## Context

The row B5.6 of `docs/design/order.md`. A lid can have two arms with hooks, but nothing says if they hold it. ADR-0814 gives the decision.

## Goal

A person or an agent saves the question "does the catch hold" and gets one of the four words, with the value that decides. No absent value gives "good".

## Scope (in)

- One record, three commands, and the queries `GetStrengthChecks` and `CheckCatch`, with a kept result.

## Scope (out)

- The card in the window and the slider for the tilt: B5.7. The clip: B5.10. The other kinds of the record and their fields: with their first reader.

## Acceptance criteria

- [x] The four words for box 1, and the faults K-A to K-E with their words and numbers.
- [x] A kept result is out of date after a change of each input.
- [x] With no filling named the word is "depends". With no material it is "not-verified".
- [x] A catch that never touches its bump and an arm that is cut through are never "good".
- [x] Each kept old project opens with the same design and keeps its bytes.
- [x] Another agent accepts ADR-0814.

## Progress

- 2026-12-26 — The record, the commands, the queries, the check, the tests and the documents are written.
- 2026-12-26 — First look of the reviewer: four high findings and a low one, all corrected. The key of a kept word now has the role of the two bodies, their declared
  contact and the holders of each face. The plate behind the arms must be full, and a hook has a least size. The factor 1.3 stays, with its proof in `Catch.cs`. A value of
  the material for the filling of the print comes before a value with no condition.
- 2026-12-26 — Second look: no false "good" and one lost answer, corrected. The notch of the finger behind the arms of a shorter lid (98, 90 and 80 mm) takes no word away. The softness
  with this notch, against the law: 1.571 and 1.624 for box 1, 1.293 and 1.327 at L/t 17.2, 2.064 and 2.100 at 6.25. No agent read this last correction.
- 2026-12-26 — P0.515 came to the main branch: each kind of record needs a kept project. `lid-and-its-question` holds the new kind.
  The block "forbid" had the whole folder `testdata`. It now names each older file, and none of them changed.

## Outcome

Status: Done · the commit that closes this task · v0.755

## Method

- Mechanical: the commands, the queries and the documents. The gates hold them.
- Judgement: which form of a solid is a catch that the law knows, in ADR-0814 item 5.
- Weakest: the search of the catch on the two solids. A form that no test has can be read wrong.

Self-review: five planted faults on the word. The tests found four. The fifth, a lid that is printed on its side, passed first, so a test was added.
