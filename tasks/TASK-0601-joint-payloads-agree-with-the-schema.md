---
id: 0601
title: A test ties the payloads of the joint events to /schema/events
status: Done
phase: P0.235
opened: 2026-12-19
depends-on: [0600]
governed-by: [0226, 0235]
writes:
  create:
    - tasks/TASK-0601-joint-payloads-agree-with-the-schema.md
  modify:
    - tasks/TASK-0601-joint-payloads-agree-with-the-schema.md
    - tasks/TASK-0600-a-split-objective-citation-is-checked.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - Engine.Tests/Http/EventPayloadSchemaTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Api.Http/**
    - 3DEngine.App/**
---

# TASK-0601 — A test ties the payloads of the joint events to /schema/events

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T217 (low) of the codebase review of 2026-12-18 (b): P11c2 and R38a added `alignment` and `asPlaced` to the payload of a
joint and to its entry of `/schema/events`, and no test tied the two. The test of the payloads had no `joint.*` event.

## Goal

A field of a joint event that its entry does not list fails a test.

## Scope (in)

1. `EventPayloadSchemaTests.Each_Payload_That_The_Bus_Emits_Agrees_With_Its_Entry` adds a slider as placed, its limits, a
   value, a move of its parent, its removal, an undo and a redo.

## Scope (out)

- A change of the payload or of the schema: they agree today.

## Acceptance criteria

- [x] The test sees `joint.created`, `joint.changed` and `joint.removed`, and each payload agrees with its entry.
- [x] The injection "the entry has no field asPlaced" fails the test; the old test passed with it.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.585

## Method

Mechanical: the check of the test reads each event of the scenario against its entry.
Judgement:  the scenario takes the commands that the review named, and the limits for the optional field.
Weakest:    the test runs on the native backend only (`NativeManifoldFact`), as before.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.234 for finding T217, because the list "Next" has no row to do. The test, one injection and ledger
  entry v0.585. Records the green run of TASK-0600. Closed at v0.585.
- 2026-12-19: run 50501736649 of the branch (`b585c521`) passed on each job at attempt 1. Entry v0.586 records it; the run of
  the merge `fdaf77c2` on `main` follows in the next entry.
