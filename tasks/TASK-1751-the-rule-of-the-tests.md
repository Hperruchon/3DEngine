---
id: 1751
title: A common behaviour is tested at its common mechanism
status: Done
phase: P0.557
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824, 0884]
removed-tests: [Design.Tests.Governance.WindowPiecesGateTests 1]
writes:
  create:
    - tasks/TASK-1751-the-rule-of-the-tests.md
    - docs/adr/0884-a-common-behaviour-is-tested-at-its-mechanism.md
  modify:
    - docs/**
    - Design.Tests/Governance/WindowPiecesGateTests.cs
---

# TASK-1751 — A common behaviour is tested at its common mechanism

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The owner ordered a new strategy of the tests on 2026-12-27. The rule applies before each new task.

## Acceptance criteria

- [x] ADR-0884 and step 9 of `docs/design/order.md` and of its template give the rule.
- [x] No document asks for one test for each line of an acceptance, for a test file of each piece, or for a limit between code and tests.

## Method

Self-review: I searched the plan, the templates and the ADRs for each old obligation. `WindowPiecesGateTests` no longer asks for a test file for each piece of the window.

## Outcome

Status: Done · the commit that closes this task · v0.898

## Progress

- 2026-12-27 · The rule is written.
