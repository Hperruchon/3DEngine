---
id: 1708
title: The records with a historic use only leave the repository
status: Done
phase: P0.539
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0293, 0614]
writes:
  create:
    - tasks/TASK-1708-old-records-leave.md
  modify:
    - tasks/**
    - docs/**
    - Client.App.Tests/ShelfLoopWindowTests.cs
    - Design.Tests/Governance/ProjectNamesGateTests.cs
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - docs/CHARTER.md
---

# TASK-1708 — The records with a historic use only leave the repository

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The owner ordered on 2026-12-26 that each file with a historic use only leaves the active repository, when git holds it and nothing active needs it. There is no archive folder and no ZIP file.

## Acceptance criteria

- [x] The closed tasks, the old reviews and the ledger entries before v0.836 are not in the tree. `docs/INDEX.md` names the commit that holds them.
- [x] Each path that an active file names exists, and each gate passes.
- [x] A decision leaves only when nothing of it is in force.

## Progress

- 2026-12-27 · The files left, and the four references to them have the commit.

## Outcome

Status: Done · the commit that closes this task · v0.851

## Method

Self-review: a search in the tracked files found four references to a removed file, and each one now names the commit or is gone. No gate changed its limit. One line left the list of exceptions of `ProjectNamesGateTests`, because its file left.
