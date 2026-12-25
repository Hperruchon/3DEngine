---
id: 1222
title: One script writes the closing lines of a row
status: Done
phase: P0.507
opened: 2026-12-25
depends-on: []
governed-by: [0289]
writes:
  create:
    - tasks/TASK-1222-one-script-closes-a-row.md
    - eng/lane/close.js
    - Design.Tests/Pipeline/CloseToolTests.cs
  modify:
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/order.template.md
    - docs/design/order.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/test-floor.txt
  delete: []
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1222 — One script writes the closing lines of a row

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A session closes a row by hand in six files. This uses many tokens, and merges break it: two ledger headings and two roadmap lines.

## Goal

`eng/lane/close.js` writes the closing lines of a row, and a second run after a rebase replaces them.

## Scope (in)

- The script, its tests and one sentence in `docs/design/order.md`.

## Scope (out)

- A change of `CLAUDE.md`, of `lane.js` or of the gates.

## Acceptance criteria

- [x] One run writes the lines with the next version after `origin/main`.
- [x] A second run after main took the version replaces them.
- [x] A missing place gives exit code 1, and no file changes.

## Progress

- 2026-12-25: the script and four tests. Three planted faults each made a test fail.
- 2026-12-25: the review found one high, one medium and two low findings. The high and the medium are corrected, and one low.

## Outcome
Status: Done · the commit that closes this task · v0.713

## Method
Mechanical: the tests with a temporary folder.
Judgement:  a repair has no line in the plan, so the script adds its line to the table of Track 0.
Weakest:    one real rebase ran, for this row. A test writes the two ledgers by hand.
Self-review: the agent read the diff, and a reviewer examined the tool.
