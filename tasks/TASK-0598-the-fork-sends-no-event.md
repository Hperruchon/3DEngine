---
id: 0598
title: A test holds the rule that the fork of the agent sends no event to a client
status: Done
phase: P0.232
opened: 2026-12-19
depends-on: [0597]
governed-by: [0220, 0248]
writes:
  create:
    - tasks/TASK-0598-the-fork-sends-no-event.md
  modify:
    - tasks/TASK-0598-the-fork-sends-no-event.md
    - tasks/TASK-0597-each-done-task-names-a-row.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Tests/Http/AgentForkTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Api.Http/**
    - 3DEngine.App/**
---

# TASK-0598 — A test holds the rule that the fork of the agent sends no event to a client

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T211 (low) of the codebase review of 2026-12-18 (b): ADR-0220 item 6 says that the fork sends no event to a client. No
test counted the events during the commands and the replays of the fork; the rule held by construction only.

## Goal

A test fails when an event of the fork reaches a client before the accept.

## Scope (in)

1. A test with a listener of the host that counts each event, through the commands, the queries, a replay, the review and the
   accept.

## Scope (out)

- A change of the code: the rule holds today.

## Acceptance criteria

- [x] The commands, the queries, the replay and the review add no event; the commit of the person and the accept add events.
- [x] The injection "each command of the fork also applies a NoOp to the person" makes the test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.582

## Method

Mechanical: a listener of the host sees each event that a WebSocket client sees, from the same broadcaster.
Judgement:  the listener of the host stands for a WebSocket client.
Weakest:    the test counts events, not their kinds.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.231 for finding T211, because the list "Next" is empty. The test, one injection and ledger entry
  v0.582. Records the green run of TASK-0597. Closed at v0.582.
- 2026-12-19: run 50498493998 of the branch (`9f06d2d4`) passed on each job at attempt 1. Entry v0.583 records it; the run of
  the merge on `main` follows in the next entry.
