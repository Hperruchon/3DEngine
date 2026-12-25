---
id: 1221
title: CheckMaking gives the gap between made parts, from the errors of the process of each part
status: Done
phase: B7.2
opened: 2026-12-25
depends-on: [1216]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0083, 0089, 0112, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0215, 0226, 0231, 0235, 0239, 0240, 0242, 0244, 0245, 0246, 0247, 0249, 0250, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0276, 0288, 0289, 0290, 0291, 0294, 0295, 0298, 0299, 0301, 0302, 0303, 0304, 0401, 0402, 0403, 0604, 0606, 0607, 0609, 0610, 0613, 0805]
writes:
  create:
    - Design.Core/Queries/CheckMakingQuery.cs
    - Design.Core/Queries/CheckMakingQueryHandler.cs
    - Design.Core/Queries/MadePart.cs
    - Design.Core/Queries/MeasuredGap.cs
    - Design.Making/**
    - Design.Tests/Making/CheckMakingTests.cs
    - Design.Tests/Making/MadeGapTests.cs
    - Design.Tests/Making/MakingCase.cs
    - docs/adr/0613-the-gap-between-made-parts.md
    - tasks/TASK-1221-the-gap-between-made-parts.md
  modify:
    - 3DEngine.sln
    - Design.Core/Data/DataValues.cs
    - Design.Core/Design.Core.csproj
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/CheckFitsQuery.cs
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/Queries/FlatGap.cs
    - Design.Tests/Design.Tests.csproj
    - Design.Tests/Governance/BuiltAssemblyReferenceTests.cs
    - Design.Tests/Governance/DependencyDirectionGateTests.cs
    - Design.Tests/Governance/DeterminismCallGateTests.cs
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - Design.Tests/Objects/Cases/today.json
    - Design.Tests/Objects/ObjectFileTests.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - Design.Values/FitTable.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/design/sheets/nervures-fabrication.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/android/check-platforms.js
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Making/Cases/**
    - Design.Tests/Data/Cases/**
    - testdata/**
---

# TASK-1221 — CheckMaking gives the gap between made parts, from the errors of the process of each part

## Context

The row B7.2 of `docs/design/order.md`. A body has a process with its errors (B7.1). `CheckFits` gives a word for the drawn gap only.

## Goal

A person or an agent sees if two parts go together after they are made, and which size decides.

## Scope (in)

- The calculation block `Design.Making`: the made gap, its word, and the test of a surface in the air.
- The query `CheckMaking`.
- The line "sag of the lips" of box 1, with no number.
- The decision ADR-0613, and the correction of the finding E287 in the register of names.

## Scope (out)

- The layers, the start face and the value of the drop: B7.3.
- The measure of a printer: B7.9.
- The marks in the view and the areas of M7-16: B7.10.
- A place in the window.

## Acceptance criteria

- [x] M7-1 to M7-7, M7-30 and FIT-106 give their answers.
- [x] The seven directions of M7-16 give their answers.
- [x] M7-20: a part with no process or no material gives "not verified", and the line names what is absent.
- [x] The pin of the hinge box gives "not verified" and its interval, never "refused".
- [x] No word "good" is false for a random choice of sizes inside the limits.
- [x] Five planted faults in the calculation each make a test fail.

## Progress

- 2026-12-25: the code, the tests, the decision and the documents exist. The review gave three findings, and they are corrected. A second look at the correction found nothing.

## Outcome

Status: Done · the commit that closes this task · v0.714

`CheckMaking` and the block `Design.Making` exist. ADR-0613 is accepted by another agent. The ledger entry of B7.2 gives the proofs and what stays.

## Method
Mechanical: the counts, the lists of the projects, the documents.
Judgement:  a plain sum of the errors, and "not verified" for each value that is absent. `CheckMaking` reads the gap of `CheckFits` and never measures it again.
Weakest:    the grades of a desktop print are our choice. The word is as good as this table, until the printer is measured.
Self-review: the diff was read again. Each number of a line comes from the case files or from a second way.
