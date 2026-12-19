---
id: 0605
title: A test refuses a joint on a datum with a fault, and compares the faces bit for bit
status: Done
phase: P0.238
opened: 2026-12-19
depends-on: [0604]
governed-by: [0227]
writes:
  create:
    - tasks/TASK-0605-a-joint-on-a-faulted-datum-is-tested.md
  modify:
    - tasks/TASK-0605-a-joint-on-a-faulted-datum-is-tested.md
    - tasks/TASK-0604-each-emulator-check-reads-after-its-step.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Tests/Commands/JointFindingsTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0605 — A test refuses a joint on a datum with a fault, and compares the faces bit for bit

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T206 (low) of the second codebase review of 2026-11-28. TASK-0488 made it smaller. Two parts stayed open: no test has a
datum with a fault as a connector, and the comparison of the faces after an open, an `Undo` and a `Redo` takes -0.0 and +0.0
as equal, although ADR-0193 item 9 says that an open gives the same solids bit for bit.

## Goal

A joint on a datum with a fault fails a test if it is applied, and a change of the sign of a zero in a face fails a test.

## Scope (in)

1. `JointFindingsTests.A_Datum_With_A_Fault_Is_No_Connector`.
2. `JointFindingsTests.An_Open_An_Undo_And_A_Redo_Give_The_Same_Faces` compares the bits of each number.

## Scope (out)

- The third open part of T206: three tests of TASK-0488 need the native backend, and the new test needs it too, for the union.

## Acceptance criteria

- [x] The new test passes, and with the check of the fault removed from `JointResults.Connector` it fails.
- [x] The comparison of the faces reads the bits of each number.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.589

## Method

Mechanical: the test applies the commands and reads the refusal; the comparison reads `BitConverter.DoubleToInt64Bits`.
Judgement:  a union is the shortest way to a datum with a fault.
Weakest:    no injection makes a zero of another sign, so the bit comparison is not proved to fail by an injection.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.237 for finding T206. The tests, one injection and ledger entry v0.589. Records the green run of
  TASK-0604. Closed at v0.589.
- 2026-12-19: run 50508311695 of the branch (`907d9f7a`) passed on each job at attempt 1. Entry v0.590 records it; the run of
  the merge on `main` follows in the next entry.
