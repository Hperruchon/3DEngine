---
id: 0628
title: The session owns its command bus, and the Document holds it with no static table
status: Done
phase: P0.260
opened: 2026-12-20
depends-on: [0627]
governed-by: [0004, 0006, 0008, 0015, 0016, 0020, 0021, 0028, 0031, 0033, 0037, 0045, 0083, 0153, 0179, 0188, 0190, 0191, 0193, 0194, 0197, 0204, 0226, 0227, 0228, 0231, 0232, 0235, 0254, 0255, 0262, 0275, 0277, 0279, 0281]
writes:
  create:
    - tasks/TASK-0628-the-session-owns-its-command-bus.md
    - docs/adr/0281-the-session-owns-its-command-bus.md
  modify:
    - tasks/TASK-0628-the-session-owns-its-command-bus.md
    - tasks/TASK-0627-two-small-answers-e84-and-v242.md
    - Engine.Contracts/Document.cs
    - Engine.Core/CommandBus.cs
    - Engine.Core/Hosting/EngineHosting.cs
    - Engine.Tests/Hosting/EngineHostingTests.cs
    - docs/adr/README.md
    - docs/register.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid: []
---

# TASK-0628 — The session owns its command bus, and the Document holds it with no static table

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E24 part 2 of the codebase review of 2026-10-04 (R-0033): a static table gives one command bus to a Document for its whole
life, and the public `EngineKit.CreateCommandBus` then throws when a session exists. Answer 3 of the owner on 2026-12-20
(TASK-0624): A, the session owns its bus, and the static table goes.

## Goal

The Document holds its bus, no static table holds it, and no public member makes a bus.

## Scope

In: `Document.Claim` and `Document.Bus` (internal), the constructors of `CommandBus` and `EngineKit.CreateCommandBus` (internal),
`CommandBus.PlacedBy`, ADR-0281, one test, and the close of R-0033.

Out: a change of the public shape of `Engine.Contracts`, and a bus that a later session can take over.

## Acceptance criteria

- [x] No static table of `CommandBus` holds the bus of a Document; the Document holds it.
- [x] No public constructor of `CommandBus` and no public method of `EngineKit` gives a bus.
- [x] A second claim of a Document is refused, as a second bus was before.
- [x] The test fails with the old `CommandBus` and `EngineHosting`, and passes with the new ones.
- [x] `dotnet test` passes, and the write-set check and the repository gates pass.

## Outcome

See the ledger entry v0.612.

## Method

Read `CommandBus` (the table, `PlacedBy`, the constructors), `EngineKit`, `FeatureList.Of` and each caller of a bus constructor.
Only `Engine.Core` and `Engine.Tests` make a bus.

Self-review: the change of `Engine.Contracts` is internal; ADR-0281 is in the same commit, as the contract rule needs.

## Progress

- 2026-12-20: opened from answer 3 of TASK-0624.
- 2026-12-20: the change, entry v0.612. Records the green run of TASK-0627. Closed at v0.612.
- 2026-12-20: run 50624841121 of the branch (`de7fdf38`) passed at attempt 1; merged to `main` at `9b33930a` (TASK-0629).
