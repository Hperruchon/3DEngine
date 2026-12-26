---
id: 1660
title: A person can measure his own parts, and the measures give the errors of his process
status: Done
phase: B7.9
opened: 2026-12-26
depends-on: [1221]
governed-by: [0289, 0290, 0604, 0610, 0613, 0614, 0824, 0827]
writes:
  create:
    - docs/adr/0827-the-measures-of-a-person.md
    - tasks/TASK-1660-the-measures-of-a-person.md
    - Design.Core/Queries/GetMeasuredErrorsQuery.cs
    - Design.Core/Queries/GetMeasuredErrorsQueryHandler.cs
    - Design.Core/Queries/StepList.cs
    - Design.Making/MeasuredSizes.cs
    - Design.Tests/Making/MeasuringPieceTests.cs
  modify:
    - Design.Core/Export/MakingSheetExport.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/CheckMakingQuery.cs
    - Design.Core/Queries/CheckMakingQueryHandler.cs
    - Design.Core/Queries/GetComponentBodyStepsQueryHandler.cs
    - Design.Core/Queries/MadePart.cs
    - Design.Making/MadeGap.cs
    - Design.Making/PartError.cs
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - Design.Tests/Making/CheckMakingTests.cs
    - Design.Tests/Making/MadeGapTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0613-the-gap-between-made-parts.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/register.md
    - eng/test-floor.txt
  forbid:
    - Client.App/**
---

# TASK-1660 — A person can measure his own parts, and the measures give the errors of his process

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

A few measured parts give the errors of a process, and `CheckMaking` says "good" only where they are enough. No answer demands them.

## Scope (out)

- The page of the window. Another row holds the files of the window.

## Acceptance criteria

- [x] M7-13, M7-14 and M7-15 have their numbers.
- [x] With no measure, each answer is as before.
- [x] A size that is longer than the measured parts is never "good".
- [x] The reviewer accepts the calculation.

## Progress

- 2026-12-26: the calculation, the query, the words for a long part and the documents are written.
- 2026-12-26: the review found four false "good" and one false "refused" with long measures. The limits of all lengths are joined now, and each input is a test.
- 2026-12-26: the second look found that a limit with one side stopped `CheckMaking`, and two more ways to a false "good". Both are corrected, and each input is in one table test.

## Method

Mechanical: the move of `StepList` to its own file, the documents and the lists.
Judgement:  a long part needs its own five measures, because no table gives its shrink.
Weakest:    the error of the calliper has no source, and round holes take the limits of the slots.
Self-review: I read the diff. A test found that the same measures again gave commands that the app refuses, and the query now leaves them out.

## Outcome

Status: Done · the commit that closes this task · v0.787
