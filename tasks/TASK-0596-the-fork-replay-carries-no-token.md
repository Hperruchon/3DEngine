---
id: 0596
title: The replay of the fork of the agent carries no token of the commit of the person
status: Done
phase: P0.230
opened: 2026-12-19
depends-on: [0595]
governed-by: [0019, 0220, 0223, 0248]
writes:
  create:
    - tasks/TASK-0596-the-fork-replay-carries-no-token.md
  modify:
    - tasks/TASK-0596-the-fork-replay-carries-no-token.md
    - tasks/TASK-0595-a-skipped-emulator-job-fails-the-run.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Api.Http/AgentFork.cs
    - Engine.Tests/Http/AgentForkTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0596 — The replay of the fork of the agent carries no token of the commit of the person

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E269 (medium) of the codebase review of 2026-12-18 (b): the host calls `AgentFork.OnEvent` inside the serial section of
the person, and `ContinueWith` took the execution context with it. The replay then carried the token of that section, and when
it read the Document of the person before the commit ended, the session refused the read. `ReplayLocked` had set `_behind` to
false first, so the fork stayed on the old base, against ADR-0220 item 3.

## Goal

A commit of the person moves the base of the fork, also when a listener of the host is slow.

## Scope (in)

1. The worker of the fork starts inside `ExecutionContext.SuppressFlow()`, as `Proposals.KickLocked` does.
2. Each exception of the replay sets `_behind` again.
3. A test with a slow listener of the host.

## Scope (out)

- A gate on each detached task in a sink (the finding says that the pattern of E42 has no gate).

## Acceptance criteria

- [x] With a listener that sleeps 20 ms, ten commits of the person move the base of the fork to the version of the person.
- [x] With the old `AgentFork.cs`, the test fails: the base stays at 0 of 10.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.580

## Method

Mechanical: the rule of `DocumentSession` for detached work (findings E42 and E43).
Judgement:  item 2 has no test of its own: with item 1, no read of the replay is refused, so no test reaches that path.
Weakest:    the test depends on time (a sleep of 20 ms); it failed with the old code at each run, and three runs passed with the fix.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.229 for finding E269, because the list "Next" is empty. The change, one test, one injection and
  ledger entry v0.580. Records the green run of TASK-0595. Closed at v0.580.
- 2026-12-19: run 50496078976 of the branch (`49080c40`) passed on each job at attempt 1. Entry v0.581 records it; the run of
  the merge on `main` follows in the next entry.
