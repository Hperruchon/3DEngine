---
id: 0671
title: The walls stand in the one list of the checks, with a limit and its source
status: Done
phase: B2.4
opened: 2026-12-25
depends-on: [0670]
governed-by: [0004, 0007, 0008, 0012, 0013, 0016, 0018, 0019, 0021, 0025, 0027, 0028, 0029, 0030, 0031, 0032, 0033, 0034, 0037, 0045, 0060, 0072, 0073, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0089, 0092, 0093, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0108, 0110, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0124, 0127, 0129, 0130, 0131, 0135, 0137, 0138, 0140, 0141, 0148, 0149, 0153, 0155, 0158, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0179, 0184, 0187, 0188, 0191, 0193, 0194, 0197, 0198, 0199, 0202, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0226, 0227, 0228, 0229, 0231, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0249, 0250, 0252, 0253, 0254, 0255, 0257, 0262, 0263, 0265, 0266, 0268, 0275, 0276, 0287, 0288, 0289, 0290, 0291, 0297, 0298, 0299, 0302, 0305, 0306, 0307, 0401, 0403, 0601, 0604, 0800, 0802, 0803]
writes:
  create:
    - tasks/TASK-0671-the-walls-in-the-list-of-the-checks.md
    - Client.App.Tests/WallChecksTests.cs
    - Client.App/WallChecks.cs
    - Design.Core/Queries/WallLimit.cs
    - Design.Tests/Queries/WallRequirementTests.cs
    - docs/adr/0307-the-walls-in-the-one-list-of-the-checks.md
    - tasks/TASK-0671-the-walls-in-the-list-of-the-checks.md
  modify:
    - Client.App.Tests/BodyRowsTests.cs
    - Client.App.Tests/CheckListTests.cs
    - Client.App.Tests/FaceArmTests.cs
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/FunctionToolTests.cs
    - Client.App.Tests/KeptLidTests.cs
    - Client.App.Tests/WallChecksTests.cs
    - Client.App/FaceArm.cs
    - Client.App/FitCard.cs
    - Client.App/FitChecks.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/WindowUi.Panel.cs
    - Client.App/Ui/WindowUi.Rows.cs
    - Client.App/WallChecks.cs
    - Client.App/Window/AnswerCard.cs
    - Client.App/Window/CheckList.cs
    - Client.App/Window/FunctionTool.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/WindowDispatch.cs
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Design.Contracts/Requirements/RequirementRecord.cs
    - Design.Core/Commands/AddRequirementCommand.cs
    - Design.Core/Commands/AddRequirementCommandHandler.cs
    - Design.Core/Commands/RequirementResults.cs
    - Design.Core/HistoryKinds/RequirementKind.cs
    - Design.Core/Queries/CheckWallsAndGapsQuery.cs
    - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
    - Design.Core/Queries/WallLimit.cs
    - Design.Tests/Governance/window-old-files.txt
    - Design.Tests/Governance/window-text-known-places.txt
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Queries/WallRequirementTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0084-the-rows-of-the-selected-body.md
    - docs/adr/0100-a-path-line-from-the-document-to-the-selection.md
    - docs/adr/0108-the-look-of-the-render.md
    - docs/adr/0117-the-rows-of-a-body-as-in-the-render.md
    - docs/adr/0226-a-requirement-in-the-document.md
    - docs/adr/0252-the-limits-of-the-print-measures.md
    - docs/adr/0298-the-function-of-a-gap.md
    - docs/adr/0306-the-function-of-a-gap-in-the-window.md
    - docs/adr/0307-the-walls-in-the-one-list-of-the-checks.md
    - docs/adr/0403-the-word-of-a-gap-beside-a-round-face.md
    - docs/adr/README.md
    - docs/android-test-sheet.md
    - docs/design/annex.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
    - tasks/TASK-0671-the-walls-in-the-list-of-the-checks.md
  forbid:
    - testdata/**
---

# TASK-0671 — The walls stand in the one list of the checks, with a limit and its source

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B2.4 of `docs/design/order.md`, and `docs/design/screens.md`, section 2.2. The window counts the gaps only. A thin wall is an answer that only an
agent can ask, and its limit has no place in the document.

## Goal

One list gives the state of the gaps and of the walls. A line leads to the place on the part, and its card gives the measure, the limit and its source.

## Scope (in)

- A measure and a source on a requirement, the limit of a wall in the check, and the walls in the list, the marks and the card of the window.
- The size of the text of a card, and the end of the word "correct" in green beside a part (R-0112).

## Scope (out)

- Marks for the other checks. The row permits marks for the walls and the gaps only.
- A field in the window for the limit. Lines for the checks of later rows. The run on the phone.

## Acceptance criteria

- [x] The two marks of a wall of 1.0 mm stand within 0.01 mm of the points of the check.
- [x] An estimate, an assumption, a failed test, a missing limit or an unknown never gives "good", for a
  requirement with the measure.
- [x] A saved file with no measure and no source opens with the same design.
- [x] No word is cut or covered on the size of the PC and of the phone.

## Method

Twenty-one planted faults each made a test fail. The faults: the word of the true round for a hole and for a shaft; the printed parts only; an estimate and an assumption that pass; the parts of a
limit; the measure, the source and the unit of the record; a limit that nobody confirmed; the order of the limits; an old word after a command; one mark in
place of two; the row of the source; a document with one part; the bar of the list; the title on a narrow screen; the size of the text; an STL body
that passes; and counts that show before the walls end.

Mechanical: the texts and the rows. Judgement: a list in which a part has no limit is not green, because nobody checked that part.

Weakest: the window starts each check again after each command (R-0113), so a large document waits longer for its counts.

Self-review: another agent reviewed the diff and calculated the two cases again. A flat wall of 1.0 mm for 1.2 mm is refused, too thin by 0.20 mm. A true wall
of 1 mm beside a hole of radius 5 passes at 0.98, is undecided at 1.00 and fails at 1.03. It found no critical and no high finding. Four medium findings are
corrected: an STL body could give "good"; the counts showed before the walls ended; and two texts said that no older answer changes and that no guess
passes, which is true only for a requirement with the measure. The word near a round face is in the list of choices for the owner.

## Progress

- 2026-12-25: opened on the branch `b2-4-checks`, from main at v0.694.
- 2026-12-25: the review by another agent, and its corrections. Rebased on main at v0.695. Done at v0.696.
