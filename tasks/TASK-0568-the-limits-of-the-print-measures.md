---
id: 0568
title: The limits of the print measures - a wall and a gap against the value of a requirement
status: Done
phase: K30b
opened: 2026-12-18
depends-on: [0565, 0538]
governed-by: [0004, 0013, 0016, 0018, 0019, 0028, 0033, 0037, 0060, 0083, 0114, 0153, 0155, 0158, 0166, 0179, 0182, 0188, 0193, 0195, 0197, 0198, 0200, 0201, 0206, 0210, 0211, 0215, 0220, 0223, 0226, 0229, 0231, 0235, 0236, 0237, 0239, 0245, 0250, 0252]
writes:
  create:
    - tasks/TASK-0568-the-limits-of-the-print-measures.md
    - docs/adr/0252-the-limits-of-the-print-measures.md
    - Engine.Tests/Queries/CheckPrintLimitsTests.cs
  modify:
    - tasks/TASK-0568-the-limits-of-the-print-measures.md
    - docs/adr/0252-the-limits-of-the-print-measures.md
    - docs/adr/0250-the-print-measures-of-the-geometry.md
    - docs/adr/README.md
    - Engine.Core/Queries/CheckPrintMeasuresQuery.cs
    - Engine.Core/Queries/CheckPrintMeasuresQueryHandler.cs
    - Engine.Core/Queries/CheckInterferenceQuery.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - tasks/TASK-0567-the-proposal-queue-in-the-session-layer.md
    - docs/diagnostics.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0568 — The limits of the print measures: a wall and a gap against the value of a requirement

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K30b (G12 item 2 A of 2026-12-06). `CheckPrintMeasures` (ADR-0250, row K30a) gives the thinnest wall of each body and the
smallest gap between two bodies. A requirement of P13a (ADR-0226) holds a value and a unit, but no field that names a measure.
On 2026-12-18 the owner ordered autonomous work on the roadmap; the session takes the recommended option for each choice and
records the options in ADR-0252.

## Goal

The query gives the pass or the fail of each print measure against the value of a requirement, with the class "depends on
data" (ADR-0157 item 7).

## Scope (in)

1. Two optional parameters of `CheckPrintMeasures` that name a requirement for the wall and one for the gap (ADR-0252 item 1).
2. The refusal of a requirement that is no limit of a length (item 2), with the new code `E-CHECK-LIMIT-INVALID`.
3. The outcome of each wall and of the gap, and of each check (items 3 to 5).
4. The time of the query on the lamp support case, which the review of 2026-12-18 asked this row to examine (finding E275).

## Scope (out)

- A field of the requirement that names its measure (ADR-0252, C1 B): a change of `Engine.Contracts` that needs the owner.
- A change of the status of a requirement from the outcome.
- A line in the window.

## Acceptance criteria

- [x] A wall passes at or above its limit and fails below it, with the class DependsOnData
      (`CheckPrintLimitsTests.A_Wall_Passes_At_Or_Above_Its_Limit_And_Fails_Below_It`).
- [x] A gap names its bodies, and the wall check comes first
      (`CheckPrintLimitsTests.A_Gap_Names_Its_Bodies_And_The_Wall_Check_Comes_First`).
- [x] No gap passes, and no requirement gives no check (`CheckPrintLimitsTests.No_Gap_Passes_And_No_Requirement_Gives_No_Check`).
- [x] A requirement that is no length is refused (`CheckPrintLimitsTests.A_Requirement_That_Is_No_Length_Is_Refused`).
- [x] An incomplete wall fails below the limit and is undecided above it
      (`CheckPrintLimitsTests.An_Incomplete_Wall_Fails_Below_The_Limit_And_Is_Undecided_Above_It`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.552

## Method

Mechanical: two parameters, one code, the records of the answer, and the tests of the plate and of the boxes of K30a.
Judgement:  the requirement that the query names (not a new field of the requirement), an incomplete wall at or above the limit
            as undecided, and a contact that the gap check does not judge (ADR-0252, C1 to C3).
Weakest:    the query time does not change: the limits read the measures, and the measures take about 35 seconds on the lamp
            support case. E275 stays open.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after P29 (v0.551). The query, five tests, ADR-0252, the code and ledger entry v0.552. A probe on the lamp
  support case: 35.4 s; each wall passes 1.2 mm, and the gap of 0.25 fails 0.4 mm. Records the green run of P29 in TASK-0567.
  Closed at v0.552.
- 2026-12-18: run 50294718542 of `db35004f` passed on each job. TASK-0569 records it, because this task was Done in its commit.
