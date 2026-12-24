---
id: 0641
title: The gate of the citations does not read the worktrees of other sessions
status: Done
phase: P0.290
opened: 2026-12-24
depends-on: [0640]
governed-by: [0275]
writes:
  create:
    - tasks/TASK-0641-a-gate-does-not-read-other-worktrees.md
  modify:
    - tasks/TASK-0641-a-gate-does-not-read-other-worktrees.md
    - Engine.Tests/Governance/AffectsCitationGateTests.cs
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - docs/templates.md
    - eng/test-floor.txt
  forbid:
    - Engine.Core/**
    - Engine.Contracts/**
---

# TASK-0641 — The gate of the citations does not read the worktrees of other sessions

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Two lanes work in two worktrees of one clone, and a worktree can be in the folder `.claude/worktrees/`. The gate
`AffectsCitationGateTests` read each file of these worktrees. In the root checkout it gave 1025 offences, all of older commits.
The gates `DependencyDirectionGateTests`, `MarkerGateTests`, `TestAttributeGateTests` and `UiLibraryGateTests` already leave
this folder out.

## Goal

The gate reads only the checkout that it judges.

## Scope

In: the list of the folders that the gate does not read, and one test.

Out: the old worktrees. They stay.

## Acceptance criteria

- [x] A file in `.claude/worktrees/` is not read, and a file of a project is read.
- [x] `eng/repo-gates` passes in a checkout that holds other worktrees.

## Outcome

See the ledger entry v0.626.

## Method

The test makes a small folder with a project, a worktree of another session and a build folder. With `.claude` taken out of the
list, the test fails.

Self-review: the diff was read line by line. The gate still reads each folder that Git holds, because Git ignores `.claude`.

## Progress

- 2026-12-24: opened and closed at v0.626 on the branch `p0290-old-worktrees`.
