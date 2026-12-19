---
id: 0594
title: The gate of the self-review reads each task that the ledger names, whatever its status
status: Done
phase: P0.228
opened: 2026-12-19
depends-on: [0593]
governed-by: []
writes:
  create:
    - tasks/TASK-0594-the-self-review-gate-reads-each-named-task.md
  modify:
    - tasks/TASK-0594-the-self-review-gate-reads-each-named-task.md
    - tasks/TASK-0593-hidden-bodies-count-in-the-gaps.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - Engine.Tests/Governance/CodebaseReviewGateTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0594 — The gate of the self-review reads each task that the ledger names, whatever its status

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T214 (medium) of the codebase review of 2026-12-18 (b): the gate of the self-review read only a task whose status is
Done. A probe removed the line "Self-review:" from a merged task and set its status to Active, and each gate passed. The finding
also named TASK-0523 as Active after its merge; its status is now Done, so that part needs no change.

## Goal

A task that a ledger entry from the entry of TASK-0509 on names cannot lose its line "Self-review:" through its status.

## Scope (in)

1. `CodebaseReviewGateTests` reads each such task, whatever its status.

## Scope (out)

- A gate that each task that the ledger names is Done: R45 was merged as Active on purpose, until a run of the owner.

## Acceptance criteria

- [x] Each task that the ledger names from TASK-0509 on has the line today, so the wider gate passes on `main`.
- [x] The injection "TASK-0592 set to Active with no line Self-review" fails the new gate and passes the old gate.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.578

## Method

Mechanical: the filter of the status goes; the injection shows the gap and its close.
Judgement:  the correction checks the line whatever the status, and adds no gate on the status (Scope (out)).
Weakest:    a task that no ledger heading names stays outside the rule, as before.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.227 for finding T214, because the list "Next" is empty. The change, one injection and ledger entry
  v0.578. Records the green run of TASK-0593. Closed at v0.578.
- 2026-12-19: run 50493328143 of the branch (`268f253f`) passed on each job at attempt 1. Entry v0.579 records it; the run of
  the merge on `main` follows in the next entry.
