---
id: 0275
title: The gates of the repository and the slowest tests of the engine run on Linux only
status: Amended
topic: Pipeline
date: 2026-12-20
supersedes: []
superseded-by: []
amends: []
amended-by: ['0290']
affects:
  - .github/workflows/ci.yml
  - Engine.Tests/OneSystem.cs
  - Engine.Tests/Governance/OneSystemListTests.cs
  - Engine.Tests/Pipeline/TestStepTests.cs
  - eng/test-floor.txt
enforced-by: Engine.Tests/Governance/OneSystemListTests.cs
notes: Phase P0.247, TASK-0614. The owner, 2026-12-20, Q1 A.
---

# ADR-0275 — The gates of the repository and the slowest tests of the engine run on Linux only

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A run of the pipeline took about 7.5 minutes on 2026-12-19, and the step "Test" took most of it: about 3 minutes on Ubuntu,
4.5 on Windows and 5.5 on macOS (runs 50535051341 and 50535868171). The tests of `Engine.Tests` need about 20 minutes of
processor time, and a runner has 3 or 4 cores. The gates of the namespace `Engine.Tests.Governance` took about 220 seconds of
it, and eight tests took 30 to 64 seconds each. A gate reads the files of the repository, and the files are the same on each
system. A session waits for the run of its branch and for the run of its merge on `main` at each task.

## Decision

1. **The filter.** Off Linux, the step "Test" of the job "Gate" runs `dotnet test` with the filter
   `FullyQualifiedName!~.Governance.&Systems!=Linux`. On Linux it runs each test, except the gates that the program
   `eng/repo-gates` runs in the same run (ADR-0290). The one call of `dotnet test`
   keeps its flags of the dumps on each system.
2. **The members.** The trait `Systems` = `Linux` is on the members of the list `OneSystem.Members` only: the registry gate of
   the diagnostic codes. Until TASK-0645 the list also held seven slow tests of the engine, which are gone (ADR-0290 item 3). `OneSystemListTests` compares the list with the traits in the
   assembly, and reads the filter in `ci.yml`.
3. **The counts.** `eng/test-floor.txt` gives the count of `Engine.Tests` off Linux and on Linux.
4. **The wait of a session.** After a merge, a session does not wait for the run on `main`. It reads the last complete run before
   its next merge. ADR-0290 gives the condition of a merge.

## Alternatives considered

- **Larger runners.** They cost money, and the project has none.
- **Faster tests.** Each slow test can use fewer samples. That is more work, one test at a time; it can come later.

## Consequences

**Good:** the jobs of Windows and macOS do about half the work of the tests. A local run of `Engine.Tests` with the filter took
56 seconds, against 95 seconds with no filter.

**Bad:** a fault of a slow test that shows only on Windows or macOS shows only in a run of the owner on that system. The
determinism hash still compares each system (ADR-0074), and the other tests of the engine still run on each system.

## History

- 2026-12-20 · TASK-0614 · Accepted, by the answer Q1 A of the owner.
- 2026-12-24 · TASK-0643 · Amended by ADR-0290: the gates run one time on Linux, and no merge waits for a run.
- 2026-12-24 · TASK-0645 · Item 2: the seven slow tests of the engine are gone. The filter stays for the gates.
