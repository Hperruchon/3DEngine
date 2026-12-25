---
id: 0616
title: The long checks run their long part after the serial section of the session
status: Done
phase: P0.248
opened: 2026-12-20
depends-on: [0615]
governed-by: [0004, 0012, 0015, 0016, 0018, 0021, 0028, 0031, 0033, 0037, 0060, 0182, 0188, 0190, 0191, 0192, 0193, 0194, 0195, 0196, 0200, 0204, 0206, 0209, 0210, 0215, 0225, 0228, 0231, 0235, 0237, 0239, 0250, 0252, 0253, 0254, 0264, 0275, 0276]
writes:
  create:
    - tasks/TASK-0616-long-checks-after-the-serial-section.md
    - docs/adr/0276-the-long-checks-run-after-the-serial-section.md
    - Design.Core/Queries/ISplitQueryHandler.cs
    - Design.Tests/Queries/SplitQueryTests.cs
  modify:
    - tasks/TASK-0616-long-checks-after-the-serial-section.md
    - tasks/TASK-0615-codebase-review-2026-12-20.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Design.Core/DocumentSession.cs
    - Design.Core/QueryBus.cs
    - Design.Core/Queries/CheckInterferenceQueryHandler.cs
    - Design.Core/Queries/CheckPrintMeasuresQueryHandler.cs
    - Design.Core/Queries/CheckTravelQueryHandler.cs
    - Design.Core/Queries/CheckPosesQueryHandler.cs
    - Design.Core/Commands/JointTree.cs
  forbid:
    - Design.Contracts/**
---

# TASK-0616 — The long checks run their long part after the serial section of the session

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E275 of the codebase review of 2026-12-18: a query holds the serial section of the session while it runs, and
`CheckPrintMeasures` held it for about 34 seconds on the lamp support case. The owner chose on 2026-12-20 (answer Q2 A) that
the long checks run on a copy of the Document outside the serial section, in each host.

## Goal

A command of the person does not wait for the long part of `CheckInterference`, `CheckPrintMeasures`, `CheckTravel` or
`CheckPoses`.

## Scope (in)

1. `ISplitQueryHandler` and `SplitQuery`, `QueryBus.Begin`, and the change of `DocumentSession.Query`.
2. The four checks in two parts, and `JointTree.Subtree` on copies for `CheckTravel`.
3. `SplitQueryTests`, and ADR-0276.

## Scope (out)

- A shorter time of the part in the section (the solids that the cache of the kernel does not hold).
- The other queries: each one is short.

## Acceptance criteria

- [x] Each of the four checks has two parts, and the part after the section keeps no Document and no backend.
- [x] A command applies while the long part of a query runs, and the answer has the version that the first part read.
- [x] Each test of the four checks passes with no change, so each answer and each refusal is the same as before.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes on the
      branch.

## Outcome

Status: Done · v0.600

## Method

Mechanical: the move of the code of each check after its count of the pieces into `Rest`.
Judgement:  the copy is the part of the Document that each check reads, not a copy of the whole Document (ADR-0276,
            "Alternatives considered"); the plan of `CheckPoses` keeps the order of its refusals.
Weakest:    no test times a check on the lamp support case with a command in parallel; the test of the session uses a query
            whose long part waits.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-20: opened after the review of 2026-12-20. The two parts, ten tests, two injections (the long part run inside the
  section: the test of the session failed after 30 seconds; a closure of `CheckInterference` that keeps the Document: the test
  of the closures failed), ADR-0276, entry v0.600. Records the green run of TASK-0615. Closed at v0.600.
- 2026-12-20: run 50561490193 of the branch (`43b73a20`) passed on each job at attempt 1. Entry v0.601 records it; the merge
  `c37e437a` changed nothing of the tree, so the session did not wait for its run (ADR-0275 item 4), and the next entry
  records it.
