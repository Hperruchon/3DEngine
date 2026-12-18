---
id: 0586
title: The solid of a body in the STEP file has the name of the body
status: Done
phase: K6d
opened: 2026-12-18
depends-on: [0200, 0585]
governed-by: [0004, 0048, 0070, 0083, 0269]
writes:
  create:
    - tasks/TASK-0586-the-name-of-a-body-in-the-step-file.md
    - docs/adr/0269-the-name-of-a-body-in-the-step-file.md
  modify:
    - tasks/TASK-0586-the-name-of-a-body-in-the-step-file.md
    - tasks/TASK-0585-codebase-review-2026-12-18-b.md
    - docs/adr/0269-the-name-of-a-body-in-the-step-file.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Core/Export/StepExport.cs
    - Engine.Tests/Export/StepExportTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - 3DEngine.App/**
---

# TASK-0586 — The solid of a body in the STEP file has the name of the body

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K6 is "STEP export for the analytic subset". ADR-0070 item 6 keeps the name and the colour of a body in the file for a later
slice. The codebase review of 2026-12-18 (b) recommends the name first: it changes no contract, and a colour needs a colour in
the Document first.

## Goal

A program that reads a STEP file of the engine shows the names that the person gave to the bodies.

## Scope (in)

1. The name of a body on its solid, and the identifier for a body with no name (ADR-0269 item 1).
2. The text of a name in ASCII, as ISO 10303-21 gives it (item 2).

## Scope (out)

- The colour of a body, and a product for each body.
- The surfaces of K5.

## Acceptance criteria

- [x] A name is a string of the standard in ASCII: an apostrophe and a reverse solidus doubled, `\X2\` and `\X4\` for the other
      characters, one directive for one run (`StepExportTests.A_Name_Is_A_String_Of_The_Standard_In_Ascii`).
- [x] The solid of a named body has its name, the solid of a body with no name has its identifier, and the file is ASCII
      (`StepExportTests.Each_Solid_Has_The_Name_Of_Its_Body_Or_Its_Identifier`); the hash of ADR-0070 item 1 does not change.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.570

## Method

Mechanical: the name from `BodyRecord.Name`, through the same writer.
Judgement:  the name alone, not with the identifier, and the directives of the standard for a character outside ASCII
            (ADR-0269).
Weakest:    no program of another vendor read a file with a name; the test reads the text of the file.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after the review of 2026-12-18 (b). The name, the text, two new tests (nine cases), eight injections,
  ADR-0269 and ledger entry v0.570. Records the green run of TASK-0585. Closed at v0.570.
- 2026-12-19: run 50405025333 of the branch (`fd6e3965`) passed on each job at attempt 1, and run 50407793678 of the merge
  `1c6cd2e6` on `main`. Entry v0.571 records them.
