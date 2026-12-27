---
id: 1750
title: The tests are checked by their names, and no file holds their number
status: Done
phase: P0.556
opened: 2026-12-27
depends-on: []
governed-by: [0074, 0275, 0290, 0824, 0886]
removed-tests: [Design.Tests.Governance.WriteSetJudgeTests 1, Design.Tests.Pipeline.QuickCheckTests 1]
writes:
  create:
    - tasks/TASK-1750-the-tests-are-checked-by-their-names.md
    - docs/adr/0886-the-tests-are-checked-by-their-names.md
  modify:
    - .github/workflows/ci.yml
    - Design.Tests/Governance/MarkerGateTests.cs
    - Design.Tests/Governance/WriteSetJudgeTests.cs
    - Design.Tests/Pipeline/QuickCheckTests.cs
    - eng/count-tests.js
    - eng/quick-check/**
    - eng/test-floor.txt
    - eng/write-set-check/Judge.cs
    - docs/**
---

# TASK-1750 — The tests are checked by their names, and no file holds their number

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal
No person updates a number of tests. A test that did not run, or that disappears, is named.

## Acceptance criteria
- [x] A method that did not run fails by its name. Two removed methods: old, only 416 against 410; new, the two names.
- [x] A class that is not discovered (`internal`): old, only 416 against 391; new, its five methods by name.
- [x] A project with no result: old and new, the check fails and names the project.
- [x] A method that disappears from the source: old, silent after a new number; new, its name and the line of the field. A number that is one too low fails.
## Progress
- 2026-12-27 · The check, the tests, the injections and the documents are written.

## Outcome

Status: Done · the commit that closes this task · v0.897
## Method
Self-review: a later cleaning of an old task file with the field gave a false failure; the check now ignores a deleted task file.
