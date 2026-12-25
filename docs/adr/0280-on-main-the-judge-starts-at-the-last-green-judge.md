---
id: 0280
title: On main the judge of the write set starts at the last commit that it passed
status: Amended
topic: Pipeline
date: 2026-12-20
supersedes: []
superseded-by: []
amends: []
amended-by: ['0290']
affects:
  - .github/workflows/ci.yml
  - Design.Tests/Governance/WriteSetJudgeTests.cs
enforced-by: Design.Tests/Governance/WriteSetJudgeTests.cs
notes: Phase P0.258, TASK-0626. Finding T32; the owner, 2026-12-20, answer 1 A.
---

# ADR-0280 — On main the judge of the write set starts at the last commit that it passed

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T32 of the codebase review of 2026-10-09: a green later push hides a red earlier push. TASK-0057 corrected the branch:
the job judges each commit after the merge base with `main`. On `main` the job judged the commits of the push only
(`--range "$PUSH_BEFORE"`). A commit that the judge refused on `main` made one run red, and the next push made the job green again,
with the refused commit still in the history. The review of 2026-12-20 keeps T32 open in part, and it is the only medium finding.
The owner answered A on 2026-12-20 (TASK-0624).

## Decision

1. On `main` the base of the range is the newest commit of `main`, at or before the tip before the push, whose job "Write set of
   the governing task" passed. The step reads the last 30 completed runs of the workflow on `main` (event push, not cancelled) with the token of
   the job, and the permission `actions: read`. The job keeps `contents: read`.
2. The judge reads each commit after that base with the strict rules, as before. A commit that the judge refused stays in the
   range of each later push, so each later run of `main` stays red, for 30 runs at most (item 3).
3. When no run of the 30 passed with a commit before the tip, the base is the tip before the push, as until TASK-0626. When the
   list of the runs cannot be read, the step tries three times and then fails: a new attempt of the job reads it (ADR-0290).
4. A run whose job of the write set passed and whose other jobs failed is a base: the other jobs do not judge the write set.

## Alternatives considered

- The last run of `main` that passed in full. A lost runner or a slow test moves the base back, and the job judges more commits
  for no reason of the write set.
- A file of commits that the judge accepts after a refusal. Nothing needs it now; a later task can add it at a low cost.

## Consequences

- A refused commit on `main` cannot be hidden by a later push. The cost is that the job of the write set stays red for 30 runs.
- The job calls the interface of GitHub two times or more on each push to `main`. The range is the push, or more pushes when a newer push
  took the place of a waiting run (ADR-0290).
- `WriteSetJudgeTests.The_Workflow_Runs_The_Judge_Of_Main_On_Each_Commit` holds the lines of the step and the permission.

## History

- 2026-12-20 · TASK-0626 · Created.
- 2026-12-24 · TASK-0643 · Amended by ADR-0290: the judge and the gates also come from the base of the range.
