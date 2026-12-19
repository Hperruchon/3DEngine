---
id: 0607
title: GetBodyInfo, GetBodies and the snapshot give the origin of a body
status: Done
phase: P0.240
opened: 2026-12-19
depends-on: [0606]
governed-by: [0004, 0005, 0010, 0016, 0018, 0019, 0020, 0021, 0028, 0033, 0037, 0045, 0049, 0060, 0189, 0191, 0192, 0197, 0262, 0274]
writes:
  create:
    - tasks/TASK-0607-the-surface-gives-the-origin-of-a-body.md
    - docs/adr/0274-a-client-reads-the-origin-of-a-body-from-the-surface.md
  modify:
    - tasks/TASK-0607-the-surface-gives-the-origin-of-a-body.md
    - tasks/TASK-0606-the-mesh-check-records-inward-triangles.md
    - docs/adr/0227-a-joint-follows-an-edit.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Core/Queries/GetBodyInfoQuery.cs
    - Engine.Core/Queries/GetBodyInfoQueryHandler.cs
    - Engine.Core/Queries/GetBodiesQueryHandler.cs
    - Engine.Api.Http/WebSockets/WireMessage.cs
    - Engine.Tests/Commands/BodyNameAndVisibilityTests.cs
    - Engine.Tests/Queries/DocumentListQueryTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - 3DEngine.App/**
---

# TASK-0607 — GetBodyInfo, GetBodies and the snapshot give the origin of a body

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E274 (low) of the codebase review of 2026-12-06: ADR-0227 item 5 says that a client shows an unnamed body by its origin
and orders the bodies by it, but only `body.created` gave the origin. A client after `subscription.reset`, or one that reads
`GetBodies` first, could not show a body of a `Translate` or a boolean as the window does.

## Goal

A client reads the origin of each live body from `GetBodyInfo`, `GetBodies` and the snapshot of a subscription.

## Scope (in)

1. ADR-0274, which amends ADR-0227 item 5.
2. The optional member `Origin` of `BodyInfo` and of each body of the snapshot.
3. The tests.

## Scope (out)

- A change of `Engine.Contracts`: `BodyOrigin` is there since ADR-0227.
- A change of the window, which reads the record in the process.

## Acceptance criteria

- [x] `GetBodyInfo` and `GetBodies` give the origin of a moved and of a cut body, and the snapshot gives it.
- [x] With the origin gone from the snapshot, the new test fails.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.591

## Method

Mechanical: the tests compare the results with the expected records.
Judgement:  the first correction of the review (add the field), not the second (record the limit); ADR-0274 gives the reason.
Weakest:    no test of a client over HTTP reads the new member; the tests read the results in the process.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.239 for finding E274. ADR-0274, the change, the tests, one injection and ledger entry v0.591.
  Records the green run of TASK-0606. Closed at v0.591.
- 2026-12-19: run 50511186034 of the branch (`e042777d`) passed on each job at attempt 1. Entry v0.592 records it; the run of
  the merge on `main` follows in the next entry.
