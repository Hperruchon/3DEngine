---
id: 1739
title: The named sizes, their records and their links to the sizes of the parts
status: Active
phase: B17.4
opened: 2026-12-27
depends-on: [1732, 1738]
governed-by: [0032, 0289, 0295, 0824, 0878]
writes:
  create:
    - tasks/TASK-1739-named-sizes-and-links.md
    - docs/adr/0878-a-named-size-is-a-wish-and-the-step-holds-the-number.md
    - Design.Contracts/Sizes/**
    - Design.Core/Sizes/**
    - Design.Core/Commands/*Size*
    - Design.Core/HistoryKinds/*Size*
    - Design.Core/Queries/GetNamedSizes*
    - Design.Tests/Sizes/*.cs
    - testdata/projects/named-sizes.*
  modify:
    - tasks/TASK-1739-named-sizes-and-links.md
    - Client.App/StepTexts.cs
    - Client.App/Texts/**
    - Design.Api.Http/Endpoints/**
    - Design.Core/**
    - Design.Tests/Http/EventPayloadSchemaTests.cs
    - Design.Tests/Persistence/**
    - eng/quick-check/readers.txt
    - testdata/projects/README.md
    - docs/**
  forbid:
    - Design.Tests/Sizes/Cases/**
---

# TASK-1739 — The named sizes, their records and their links to the sizes of the parts
## Goal
Give a name to a size and a formula to a field of a step. Out of scope: the window and the change in one gesture (B17.15).
## Acceptance criteria
- [x] SIZE-7 to SIZE-10 and SIZE-12 to SIZE-15 give the answers of the files.
- [x] The log holds the numbers. A replay gives the same bits (SIZE-14).
- [x] Each kept old project opens with the same design. `named-sizes` is a new kept project.
## Method
- The two records are in `Design.Contracts/Sizes/`, like the other records. The row gave the folder above.
- `Document.cs`, `DocumentFile.cs`, `DocumentFork.cs` and `PreviewDifferences.cs` need no line: a kind of record is enough.
Self-review: the diff has only the files of the row. Each `Set` command has its fields in `SizeFields.cs` or a reason in the test.
- Two planted faults failed `NamedSizeTests`: the rule of `E-NAMEDSIZE-LINKED` also in a replay, and "follows" for each formula with a value.
- The five codes of TASK-1738 are in `/schema/diagnostics` here, because these commands give them. So the two tasks merge together.
## Outcome
Status: Active
