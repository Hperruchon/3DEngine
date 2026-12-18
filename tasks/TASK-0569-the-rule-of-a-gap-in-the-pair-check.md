---
id: 0569
title: The rule of a gap in the pair check - each pair that is apart against the value of a requirement
status: Done
phase: P13b
opened: 2026-12-18
depends-on: [0568]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0182, 0188, 0191, 0192, 0194, 0200, 0206, 0210, 0215, 0225, 0229, 0239, 0250, 0252, 0253]
writes:
  create:
    - tasks/TASK-0569-the-rule-of-a-gap-in-the-pair-check.md
    - docs/adr/0253-the-rule-of-a-gap-in-the-pair-check.md
    - Engine.Tests/Queries/GapRuleTests.cs
  modify:
    - tasks/TASK-0569-the-rule-of-a-gap-in-the-pair-check.md
    - tasks/TASK-0568-the-limits-of-the-print-measures.md
    - docs/adr/0253-the-rule-of-a-gap-in-the-pair-check.md
    - docs/adr/0182-the-pair-check-at-one-position.md
    - docs/adr/README.md
    - Engine.Core/Queries/CheckInterferenceQuery.cs
    - Engine.Core/Queries/CheckInterferenceQueryHandler.cs
    - Engine.Core/Queries/CheckPrintMeasuresQueryHandler.cs
    - docs/diagnostics.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0569 — The rule of a gap in the pair check: each pair that is apart against the value of a requirement

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P13b holds the assumptions, the intended contacts that no joint declares, and the rule of a gap as a requirement with a
value of the process (ADR-0157 item 7). The first two need new records in `Engine.Contracts`, so the session asked the owner on
2026-12-18 (Q1 and Q2). The rule of a gap needs no new record. On 2026-12-18 the owner ordered autonomous work on the roadmap;
the session takes the recommended option for each choice and records the options in ADR-0253.

## Goal

The pair check gives each pair that is apart against the value of a requirement, with the class "depends on data".

## Scope (in)

1. The parameter `gapRequirementId` of `CheckInterference` and its refusals (ADR-0253 item 1).
2. The check `gaps` of the answer (items 2 and 3).

## Scope (out)

- The assumptions and the intended contacts (the rest of P13b): they wait for the answers of the owner.
- The rule in the status line, in the preview of a proposal, in `CheckTravel` and in `CheckEnvelope`.

## Acceptance criteria

- [x] Each pair that is apart is judged and a contact is not (`GapRuleTests.Each_Apart_Pair_Is_Judged_And_A_Contact_Is_Not`).
- [x] An intended pair is judged, and no requirement gives no rule
      (`GapRuleTests.An_Intended_Pair_Is_Judged_And_No_Requirement_Gives_No_Rule`).
- [x] A requirement that is no length is refused (`GapRuleTests.A_Requirement_That_Is_No_Length_Is_Refused`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.553

## Method

Mechanical: one parameter, one property of the answer, and the rule and the verdict of ADR-0252 made internal for reuse.
Judgement:  each pair apart, the intended pairs and the joint pairs included; a contact not judged; no change of a fault
            (ADR-0253, C1 and C2).
Weakest:    no client shows the rule yet; an agent reads it from the query.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after K30b (v0.552), while Q1 to Q5 wait for the owner. The parameter, three tests, ADR-0253 and ledger
  entry v0.553. Records the green run of K30b in TASK-0568. Closed at v0.553.
- 2026-12-18: run 50296887086 of the branch (v0.553) passed on each job. TASK-0570 records it in ledger entry v0.554.
