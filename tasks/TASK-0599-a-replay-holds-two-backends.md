---
id: 0599
title: ADR-0220 states the second backend that a replay of the fork holds, and a test counts it
status: Done
phase: P0.233
opened: 2026-12-19
depends-on: [0598]
governed-by: [0004, 0185, 0187, 0188, 0220, 0246, 0248, 0249]
writes:
  create:
    - tasks/TASK-0599-a-replay-holds-two-backends.md
  modify:
    - tasks/TASK-0599-a-replay-holds-two-backends.md
    - tasks/TASK-0598-the-fork-sends-no-event.md
    - docs/adr/0220-the-fork-of-the-agent.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Core/Preview/DocumentFork.cs
    - Engine.Tests/Http/AgentForkTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Api.Http/**
    - 3DEngine.App/**
---

# TASK-0599 — ADR-0220 states the second backend that a replay of the fork holds, and a test counts it

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E270 (low) of the codebase review of 2026-12-18 (b): ADR-0220 item 2 gives the fork of an agent "one more Document with a
backend". The replay opens the new fork while the old fork and its backend still live, so the fork holds two backends for that
time. The comment of `DocumentFork` ("at most one backend of a fork lives at a time") did not describe the fork of an agent.

## Goal

The text of ADR-0220 and of `DocumentFork` agrees with the code, and a test holds the count.

## Scope (in)

1. ADR-0220 item 2 states the second backend and its reason; the comment of `DocumentFork` says the same.
2. A test with a factory that counts the backends that live.

## Scope (out)

- A close of the old fork before the replay. "Open" is the session of the fork today (`_session is not null`), so a replay that
  a request cancels after such a close would leave the fork closed with its commands. The review gave this option first; the
  session took the second option of the review, because the first one needs a new state of the fork.

## Acceptance criteria

- [x] After the first open, one backend lives; a replay holds two at most, and one lives after it.
- [x] The injection "close the old fork before the open of the new one" makes the test fail with (1, 1).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.583

## Method

Mechanical: a factory of backends that counts each backend until the fork frees it.
Judgement:  the choice of the second option of the review (Scope (out)).
Weakest:    a preview of the proposals can add one more backend; the test does not open a preview.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.232 for finding E270, because the list "Next" is empty. The text, the test, one injection and
  ledger entry v0.583. Records the green run of TASK-0598. Closed at v0.583.
- 2026-12-19: run 50499624862 of the branch (`8e92492a`) passed on each job at attempt 1. Entry v0.584 records it; the run of
  the merge on `main` follows in the next entry.
