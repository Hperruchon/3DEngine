---
id: 0597
title: The phase of each Done task names a row of the roadmap
status: Done
phase: P0.231
opened: 2026-12-19
depends-on: [0596]
governed-by: []
writes:
  create:
    - tasks/TASK-0597-each-done-task-names-a-row.md
  modify:
    - tasks/TASK-0597-each-done-task-names-a-row.md
    - tasks/TASK-0596-the-fork-replay-carries-no-token.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Tests/Governance/ShippedGateTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0597 — The phase of each Done task names a row of the roadmap

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T219 (low) of the codebase review of 2026-12-18 (b): the gate of the section "Shipped" reads only a phase that names a
row, so a Done task of track 0 whose phase names no row escaped it. The review named TASK-0427 (P0.170). A read of the task files
found three more: TASK-0574, TASK-0575 and TASK-0576 (P0.222, P0.223 and P0.224, of 2026-12-18), with no row and no line in
"Shipped".

## Goal

The roadmap has a row for each Done task, and a gate holds it.

## Scope (in)

1. `ShippedGateTests.Each_Done_Task_Names_A_Row_In_Its_Phase`. The phase "governance" of the reviews is out of the rule.
2. The rows P0.170, P0.222, P0.223 and P0.224, and the lines of P0.222 to P0.224 in "Shipped".

## Scope (out)

- A row for each codebase review.

## Acceptance criteria

- [x] With the roadmap of `main`, the new test names the four tasks; the old tests passed with it.
- [x] With the four rows, each test of the gate passes.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.581

## Method

Mechanical: the phases of the task files against the identifiers of the rows.
Judgement:  the text of each new row comes from the title of its task.
Weakest:    a phase of a typing error that is equal to another row still passes.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.230 for finding T219, because the list "Next" is empty. The test, four rows, three lines, one
  injection and ledger entry v0.581. Records the green run of TASK-0596. Closed at v0.581.
- 2026-12-19: run 50497381136 of the branch (`175cb0e4`) passed on each job at attempt 1. Entry v0.582 records it; the run of
  the merge on `main` follows in the next entry.
