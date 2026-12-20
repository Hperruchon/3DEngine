---
id: 0613
title: Section 7 of ADR-0006 gives the true window of the cache of the bus
status: Done
phase: P0.246
opened: 2026-12-20
depends-on: [0612]
governed-by: []
writes:
  create:
    - tasks/TASK-0613-the-cache-of-the-bus-in-adr-0006.md
  modify:
    - tasks/TASK-0613-the-cache-of-the-bus-in-adr-0006.md
    - tasks/TASK-0612-the-phone-steps-15-and-16-pass.md
    - docs/adr/0006-command-execution-model.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0613 — Section 7 of ADR-0006 gives the true window of the cache of the bus

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E6 (medium) of the codebase review of 2026-09-23, register entry R-0027. TASK-0506 changed sections 4 and 5 of
ADR-0006 and said that the part of E6 (b) on the cache of section 7 was not checked. The owner, 2026-12-20: the session checks
it alone.

## Goal

Section 7 of ADR-0006 and the code agree, and E6 is fixed.

## Scope (in)

1. A read of `Engine.Core/IdempotencyCache.cs`, `Engine.Core/CommandBus.cs` and their tests against section 7.
2. The words of section 7, a line of history, and a progress line of R-0027.

## Scope (out)

- C1 and P1 of R-0027: they are other findings.

## Acceptance criteria

- [x] Section 7 gives the capacity, the order, the statuses in the window, and the open and the replay as the code has them.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.597

## Method

Mechanical: `DefaultCapacity = 1024`, a queue first in first out, `Store` after each status except `Cancelled`, and
            `lookUp` false for an entry of a log.
Judgement:  the code is correct and the words were wrong, so the text changes; the code has the tests
            `CommandBusIdempotencyTests` and `IdempotencyCacheTests`.
Weakest:    no test gives the capacity of the cache of a bus by its number; `DocumentFileTests` applies 1,024 commands and
            relies on it.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-20: the read, the words, entry v0.597. Records the green runs of TASK-0612. Closed at v0.597.
- 2026-12-20: run 50554390616 of the branch (`8982ae89`) passed on each job at attempt 1. Entry v0.598 records it; the run of
  the merge `6ef081bc` on `main` follows in the next entry.
