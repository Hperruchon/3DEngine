---
id: 0856
title: GitHub tests the optimised code
status: Accepted
topic: Process, tests
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: UNENFORCED (TASK-1748 removed its test)
notes: TASK-1699.
---

# ADR-0856 — GitHub tests the optimised code

## Context

The jobs "Gate" of Windows and macOS stopped at their limit of 20 minutes since v0.834, and no test failed. The step "Build" made
the code of the configuration Debug, which the compiler does not optimise. Most of the time of the tests is calculation.

## Decision

1. The step "Build" of the job "Gate" is `dotnet build -p:Optimize=true`.
2. The configuration stays Debug, so the folders, the symbols and the constant `DEBUG` do not change.
3. The local builds do not change.

## Consequences

- Measured on Windows with 4 threads, without the governance tests: 1,250 s of processor time become 828 s, and 357 s of
  waiting become 271 s. The same 5,230 tests pass. The times of GitHub are not measured yet.
- The code that GitHub tests is nearer to the code of a release. A PC with a local build tests the other form.
- The determinism hash of the three systems comes from the optimised code. The job of the phone builds the other form, and the
  last job compares the four hashes, so a difference between the two forms fails there.
- The repository has no `Debug.Assert` and no `#if DEBUG`, so no check is lost.

## Alternatives

- The configuration Release: it changes the folders that some steps and tests name, for the same time.
- More runners, each with a part of the tests: the step "Count the tests" and the hash need all the results in one place.
