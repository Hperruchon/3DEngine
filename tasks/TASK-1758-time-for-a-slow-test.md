---
id: 1758
title: A long test that works is not stopped on a slow machine
status: Done
phase: P0.563
opened: 2026-12-27
depends-on: []
governed-by: [0173, 0289, 0614]
writes:
  create:
    - tasks/TASK-1758-time-for-a-slow-test.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/design/lane/order.template.md
    - docs/design/order.md
    - docs/fr/ou-on-en-est.md
    - docs/adr/0173-a-lost-runner-gets-one-automatic-re-run.md
    - .github/workflows/ci.yml
    - Design.Tests/Http/HttpConcurrencyTests.cs
  forbid:
    - Client.*/**
    - Design.Core/**
---

# TASK-1758 — A long test that works is not stopped on a slow machine

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The macOS job of v0.905 stopped a test after 2 minutes. No file names the test. On the PC of the owner, one case of
`MachineStopTests` alone takes 48 seconds on 28 processors, so it is the probable one on 3 processors.

## Acceptance criteria

- [x] The hang limit of the step "Test" is 5 minutes, and each text that gives the limit agrees.
- [x] No test is removed.

## Progress

- 2026-12-27 · Limit: the cause is probable and not proved. The macOS run after the merge decides.
- 2026-12-27 · No common test has a case above 12 seconds on the PC of the owner.

## Outcome

Status: Done · the commit that closes this task · v0.906


## Method

Self-review: each place that gives the limit was searched, and each one agrees.
