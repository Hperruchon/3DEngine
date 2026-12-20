---
id: 0633
title: A gate follows each value that becomes a diagnostic code back to a registered code
status: Done
phase: P0.265
opened: 2026-12-20
depends-on: [0632]
governed-by: [0275, 0285]
writes:
  create:
    - tasks/TASK-0633-a-gate-follows-each-value-to-a-code.md
    - docs/adr/0285-a-gate-follows-each-value-to-a-code.md
    - Engine.Tests/Diagnostics/CodeFlow.cs
    - Engine.Tests/Diagnostics/CodeFlowTests.cs
  modify:
    - tasks/TASK-0633-a-gate-follows-each-value-to-a-code.md
    - tasks/TASK-0632-mesh-buffers-in-device-memory.md
    - Engine.Tests/Diagnostics/DiagnosticsRegistryGateTests.cs
    - Engine.Tests/Governance/ConstantStrings.cs
    - eng/repo-gates/RepoGates.csproj
    - eng/repo-gates/DiscardedTasks.cs
    - docs/adr/README.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
---

# TASK-0633 — A gate follows each value that becomes a diagnostic code back to a registered code

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T143 of the codebase review of 2026-12-13: a code that the program builds from a part with no constant form passes the
gate of the parts of a code. On 2026-12-20 the owner chose option B for answer 5: keep the string, and add a semantic gate.

## Goal

A gate that reads the compiled meaning of each value that becomes a code, and names each value that is not a registered code.

## Scope

In: `CodeFlow`, the gate in `DiagnosticsRegistryGateTests` and in `repo-gates`, 13 tests of the walk, and the correction of the
compilations of `ConstantStrings` that the gate needs.

Out: a type for a code in `Engine.Contracts` (option A).

## Acceptance criteria

- [x] The gate passes on the repository and reads 563 values.
- [x] The forms of T143 each give one finding: an enumeration, a cast, an interpolation, a switch, an index, a call.
- [x] A code built in `CreateBoxCommandHandler` with `Replace` fails the new gate and passes the gate of the parts.
- [x] `repo-gates` runs the gate.
- [x] `dotnet test` passes, and the write-set check and the repository gates pass.

## Outcome

See the ledger entry v0.617.

## Method

Read `DiagnosticsRegistryGateTests`, `DiagnosticsScanner`, `ConstantStrings` and the project file of `repo-gates`. A first run
read 174 values only: the compilation of `Engine.Core` had no `Engine.Contracts`. The mark of a project in work stayed after its
compilation; the fix removes it.

Self-review: the walk follows members by name. A value that reaches a property named `Code` through a path that the walk does
not know, as a reflection call or a dictionary, does not get a check. The count of values guards against a walk that lost its
roots.

## Progress

- 2026-12-20: opened from answer 5 B of the owner, written, proved by injection, and closed at v0.617.
- 2026-12-20: run 50679036270 of the branch (`cb0199da`) passed at attempt 1; merged to `main` at `db1399e7` (TASK-0634).
