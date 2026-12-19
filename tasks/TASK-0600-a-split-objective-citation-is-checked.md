---
id: 0600
title: The gate checks each objective that an item of the list "Next" cites over two lines
status: Done
phase: P0.234
opened: 2026-12-19
depends-on: [0599]
governed-by: []
writes:
  create:
    - tasks/TASK-0600-a-split-objective-citation-is-checked.md
  modify:
    - tasks/TASK-0600-a-split-objective-citation-is-checked.md
    - tasks/TASK-0599-a-replay-holds-two-backends.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Tests/Governance/ObjectiveReferenceGateTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0600 — The gate checks each objective that an item of the list "Next" cites over two lines

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T218 (low) of the codebase review of 2026-12-18 (b): the test of the list "Next" joins the lines of an item, but the test
of the cited objectives reads one line at a time. "Objective" at the end of a line and "99." on the next line met the first rule,
and no test checked the number 99.

## Goal

Each number that an item of "Next" cites as an objective exists in the charter, also over two lines.

## Scope (in)

1. `ObjectiveReferenceGateTests.Each_Objective_That_The_List_Next_Cites_Exists` checks each number of each joined item.

## Scope (out)

- The other documents: their citations stay on one line, as before.

## Acceptance criteria

- [x] The injection "Objective" and "99." on two lines of item 2 of "Next" fails the new test; the four old tests passed with it.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.584

## Method

Mechanical: the same expression of a citation on the joined item.
Judgement:  none.
Weakest:    a citation split over two lines outside "Next" is still not checked (Scope (out)).
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.233 for finding T218, because the list "Next" is empty of rows to do. The test, one injection and
  ledger entry v0.584. Records the green run of TASK-0599. Closed at v0.584.
- 2026-12-19: run 50500662303 of the branch (`5469defe`) passed on each job at attempt 1. Entry v0.585 records it; the run of
  the merge on `main` follows in the next entry.
