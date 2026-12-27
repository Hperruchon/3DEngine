---
id: 1749
title: One test reads the declaration of each command and query, and a parameter declares its bound
status: Done
phase: P0.555
opened: 2026-12-27
depends-on: []
governed-by: [0013, 0016, 0289, 0614, 0824]
removed-tests: [Design.Tests.Drawing.SheetScaleTests 1, Design.Tests.Hosting.DispatchSurfaceGateTests 2]
writes:
  create:
    - tasks/TASK-1749-one-test-for-all-commands.md
    - Design.Tests/Hosting/AllCommandsTests.cs
    - docs/adr/0885-a-bound-is-declared-and-one-test-reads-the-declarations.md
  modify:
    - Design.Contracts/Schema/FieldSchema.cs
    - Design.Core/CommandBus.cs
    - Design.Core/Commands/**
    - Design.Api.Http/Schema/SchemaTypes.cs
    - Design.Tests/**
    - Design.Tests/Hosting/DispatchSurfaceGateTests.cs
    - Design.Tests/Http/SchemaEndpointGateTests.cs
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - docs/**
  forbid:
    - Client.App.Tests/**
---

# TASK-1749 — One test reads the declaration of each command and query, and a parameter declares its bound

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The owner asked for this on 2026-12-27. A standard command needs no test of its own, and the common checks have one place.

## Acceptance criteria

- [x] One test class finds each command and each query, and each case names the command, the parameter, the value and the rule.
- [x] Each parameter keeps its value through Bind, Create, Encode and the text of the log. No fault was found.
- [x] `FieldSchema` declares a bound, `CommandBus` checks it with the same code, and the schema endpoint shows it.
- [x] A table made from the geometry finds a size with a wrong bound or with no bound.
- [x] The hand checks and the old tests that repeat this are removed. The kept old projects open with the same design.

## Progress

- 2026-12-27 · Another agent reviewed the change and accepted ADR-0885. Its input is a case: an absent optional parameter. The first form of the case did not compile; it is corrected.
- 2026-12-27 · Injection, removed after: a new command `CreateGear` with a correct declaration gives 25 more cases with no line of test, all good.
- 2026-12-27 · Injection: its sizes with no bound, or with "at least 0": 2 cases fail. No line in the catalog: 1 case fails.
- 2026-12-27 · Injection: two sizes exchanged in `Encode`: 10 cases fail. No check of "above" in the bus: 44 cases fail.
- 2026-12-27 · Injection: a text NaN passes the binder: 366 cases fail. A number NaN passes it: only `ParameterBinderTests` fails (3 cases).
- 2026-12-27 · `DocumentFileTests` failed: an infinite `CreateBox` is now refused by the bound. The test now gives an infinite `Translate` to `EntryCodec`; its text case still goes through the bus.
- 2026-12-27 · Not covered: undo and redo of the 44 commands that no kept project uses; the bounds of queries; a bound that depends on another value.

## Outcome

Status: Done · the commit that closes this task · v0.896

## Method

ADR-0885 is Proposed: another agent must accept it, because it adds two optional members to `Design.Contracts` (ADR-0289).
Self-review: the schema gate did not know the two new members; it now compares them with the declaration.
