---
id: 0643
title: A merge waits for the quick check of the PC, and GitHub runs each test after the merge
status: Active
phase: P0.292
opened: 2026-12-24
depends-on: [0642]
governed-by: [0173, 0273, 0275, 0280, 0289, 0290]
writes:
  create:
    - tasks/TASK-0643-a-merge-waits-for-the-quick-tests.md
    - docs/adr/0290-a-merge-waits-for-the-quick-check-of-the-pc.md
    - eng/quick-check/plan.js
    - eng/quick-check/quick-check.js
    - eng/quick-check/slow-tests.txt
    - Engine.Tests/Pipeline/QuickCheckTests.cs
  modify:
    - tasks/TASK-0643-a-merge-waits-for-the-quick-tests.md
    - .github/workflows/ci.yml
    - CLAUDE.md
    - Engine.Tests/Governance/OneSystemListTests.cs
    - Engine.Tests/OneSystem.cs
    - Engine.Tests/Pipeline/QuickCheckTests.cs
    - Engine.Tests/Pipeline/TestStepTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0275-some-tests-run-on-linux-only.md
    - docs/adr/0290-a-merge-waits-for-the-quick-check-of-the-pc.md
    - docs/adr/README.md
    - docs/design/lane/order.template.md
    - docs/design/lane/render.js
    - docs/design/order.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/roadmap.md
    - docs/templates.md
    - eng/quick-check/plan.js
    - eng/quick-check/quick-check.js
    - eng/quick-check/slow-tests.txt
    - eng/repo-gates/Program.cs
    - eng/test-floor.txt
  forbid:
    - Engine.Core/**
    - Engine.Contracts/**
---

# TASK-0643 — A merge waits for the quick check of the PC, and GitHub runs each test after the merge

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-24 the owner said that the work waits too long, and that a test of a thing that the change does not touch has no
interest. He decided that a task merges as soon as the quick tests pass on his PC.

## Goal

One command of about one minute gives the condition of a merge, and no session waits for GitHub.

## Scope

In: the program of the quick check, the list of the slow tests, the parts of the gate program, the trigger of the pipeline, the gates
that ran two times on Linux, and each text that gave the old condition of a merge.

Out: small parts in place of the old lamp support and the old bookcase in six slow tests (P0.293). Four lanes in place of two.

## Acceptance criteria

- [x] The quick check of a change of the drawing code takes about one minute on the PC of the owner.
- [x] A change of documents runs the gates only.
- [x] A file that no rule knows runs each test.
- [x] A slow test runs when the change touches the files that it proves, or the test itself.
- [x] A part that fails, that cannot start or that ran no test gives a red answer.
- [x] No text of the rules tells a session to wait for GitHub before a merge.

## Outcome

See the ledger entry v0.628.

## Method

Each rule of the choice got a planted fault, and a test failed for each one.

Self-review: pending.

## Progress

- 2026-12-24: opened on the branch `p0292-less-waiting`.
