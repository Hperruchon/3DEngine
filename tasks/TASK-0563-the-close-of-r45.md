---
id: 0563
title: The close of R45, the shelf with the person and the agent
status: Active
phase: R45
opened: 2026-12-17
depends-on: [0562]
governed-by: [0247]
writes:
  create:
    - tasks/TASK-0563-the-close-of-r45.md
  modify:
    - tasks/TASK-0563-the-close-of-r45.md
    - tasks/TASK-0560-the-shelf-with-the-person-and-the-agent.md
    - tasks/TASK-0561-the-run-of-r45-by-a-session.md
    - tasks/TASK-0562-the-targets-of-the-review-of-a-fork.md
    - docs/adr/0247-the-shelf-with-the-person-and-the-agent.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Api.Http/**
    - 3DEngine.App/**
---

# TASK-0563 — The close of R45, the shelf with the person and the agent

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0247 item 4 says that a later task records the table of section 7 of `docs/guides/r45-the-shelf-with-the-agent.md`, and
sets R45 to Done when each example passes. The run of 2026-12-17 on v0.544 (TASK-0561) passed examples 1 to 3, and example 4
failed at step 3. TASK-0562 (v0.546) gave the review of a fork its targets. On 2026-12-17 the owner said "Build and rerun". A
session built the desktop from `main` at v0.546 and ran example 4 again. Then the owner said "Accept, close R45".

## Goal

The ledger holds the final table of the run, and R45, TASK-0560, TASK-0561 and TASK-0562 are Done.

## Scope (in)

1. The table of section 7 in the ledger, with the new run of example 4.
2. The status Done for R45 and its four tasks, a line in "Shipped", and the order of the roadmap without R45.
3. A register entry for the gap of the new run.

## Scope (out)

- A change of code. The new run found one small gap of the window; the register holds it.

## Acceptance criteria

- [x] The ledger holds the table of the four examples, and the owner accepted it ("Accept, close R45", 2026-12-17).
- [x] R45 says "Done at v0.547", "Shipped" names it, and TASK-0560, TASK-0561, TASK-0562 and this task are Done.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes
      (run 50127975014).

## Progress

- 2026-12-17: opened and closed at v0.547. The owner said "Accept, close R45".
- 2026-12-17: run 50127975014 of `952df43c` passed each of its 7 jobs in attempt 1. The owner said "Accept, close R45", so the
  task merges after green.

## Method

Mechanical: the status of the four tasks, the row, the line of "Shipped", the order, the history line of ADR-0247, the register
            entry, and the table of the ledger.
Judgement:  the shelf of the new run came from a file of `engine apply` and not from the window, because examples 1 to 3 had
            built it in the window already and example 4 tests the selection, the target and the preview; the ledger says so.
            The covered summary is a register entry and not a fail, because each condition of "Pass when" holds.
Weakest:    the owner accepted a run that a session did; no person did the steps with the mouse.
Self-review: I read the full diff before the commit, and the governance tests found a missing "Self-review:" line. The session
            read ADR-0247, the only ADR of the governed-by list.
