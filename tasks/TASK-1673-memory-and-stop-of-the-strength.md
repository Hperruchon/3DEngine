---
id: 1673
title: The memory, the stop and the speed of the strength of a part
status: Done
phase: S8.9
opened: 2026-12-26
depends-on: [1666]
governed-by: [0402, 0404, 0406, 0801, 0824]
writes:
  create:
    - tasks/TASK-1673-memory-and-stop-of-the-strength.md
  modify:
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/SolidStudyTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - eng/long-cases/Program.cs
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

## Goal
The strength of a part tells its memory before it starts, and it stops at once.

## Scope (in)
- The forecast of the memory within 5 %, and the limits of a PC and of a phone.
- A stop within 0.5 s, and the count of the grids that have an answer.
- The large grids in `eng/long-cases`: SOL-39 and SOL-58.

## Scope (out)
- The question of the app: S8.10. The times on the phone: no phone is here, the next stop row measures them.

## Acceptance criteria
- [x] The memory of two large grids is within 5 % of its forecast, with one thread and with all.
- [x] A stop at any moment of a large grid ends in 0.5 s.
- [x] Case 39: the bits are the same with 1, 4 and 16 threads.

## Progress
- 2026-12-26: the code, its test and the two long cases. In use: 739 and 711 MB for 737, 430 and 440 MB for 445 and 457 (one thread, 28 threads). Slowest stop: 0.27 s.

## Outcome
Status: Done · the commit that closes this task · v0.819

## Method
Mechanical: `dotnet run -c Release --project eng/long-cases -- SOL-36 SOL-39 SOL-58`.
Judgement: the forecast has a part for the waste of the memory manager, measured on this PC.
Self-review: another agent read the change and found no fault here. It did not measure the memory again.
Weakest: no phone ran it, and only Windows measured the memory.
