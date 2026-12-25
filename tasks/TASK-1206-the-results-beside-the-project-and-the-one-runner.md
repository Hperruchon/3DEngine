---
id: 1206
title: A result is kept beside the project, and a long calculation can be followed and stopped
status: Done
phase: B2.2
opened: 2026-12-25
depends-on: [1205]
governed-by: [0004, 0007, 0013, 0015, 0016, 0019, 0025, 0029, 0030, 0061, 0072, 0073, 0079, 0083, 0092, 0102, 0114, 0153, 0155, 0158, 0159, 0160, 0161, 0166, 0179, 0185, 0188, 0190, 0193, 0195, 0197, 0198, 0200, 0201, 0204, 0205, 0211, 0215, 0219, 0220, 0221, 0222, 0223, 0226, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0247, 0248, 0251, 0252, 0254, 0255, 0259, 0262, 0265, 0275, 0276, 0278, 0279, 0288, 0289, 0290, 0291, 0292, 0294, 0296, 0297, 0298, 0601, 0604, 0605, 0800]
writes:
  create:
    - tasks/TASK-1206-the-results-beside-the-project-and-the-one-runner.md
    - Design.Api.Http/Endpoints/RunsEndpoint.cs
    - Design.Core/Analysis/CalculationInputs.cs
    - Design.Core/Analysis/CalculationRunner.cs
    - Design.Core/Analysis/ICalculationHandler.cs
    - Design.Core/Persistence/CalculationResult.cs
    - Design.Core/Persistence/ResultStore.cs
    - Design.Tests/Analysis/CalculationRunnerTests.cs
    - Design.Tests/Analysis/LengthCalculation.cs
    - Design.Tests/Http/RunsEndpointTests.cs
    - Design.Tests/Persistence/ResultStoreTests.cs
    - docs/adr/0605-the-results-beside-the-project-and-the-one-runner.md
  modify:
    - tasks/TASK-1206-the-results-beside-the-project-and-the-one-runner.md
    - Client.Android/PhoneHost.cs
    - Client.App/PhoneFiles.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App.Tests/PhoneFilesTests.cs
    - Design.Api.Http/AgentFork.cs
    - Design.Api.Http/DesignSurface.cs
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/DocumentSession.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/adr/0205-project-files-on-the-phone.md
    - docs/adr/0276-the-long-checks-run-after-the-serial-section.md
    - docs/adr/README.md
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Mechanics/**
    - Design.Core/Queries/CheckFitsQueryHandler.cs
---

# TASK-1206 — A result is kept beside the project, and a long calculation can be followed and stopped

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B2.2 of `docs/design/order.md`. The motion, the strength and the ground need a long calculation with a progress and a stop. Their results
must be there after an open, and must say when the design changed.

## Goal

A later calculation gets one runner, one store and the mark "périmé".

## Scope (in)

- `CalculationInputs` (the key), `ResultStore`, `CalculationRunner`, and the three routes `/runs`.
- The folder of the results on the PC and on the phone.

## Scope (out)

- Each real calculation, the queries that read a result (S3.6), "Garder l'essai" (S7.12) and the window.

## Acceptance criteria

- [x] A cut in the middle of a write leaves the old file.
- [x] A new name keeps a result, and a new size makes it out of date, also after an open.
- [x] A run in progress stops in 0.5 s, and two runs go one after the other.
- [x] A result changes neither the Document nor the project file.
- [x] Another agent accepts ADR-0605, and each planted fault fails a test.

## Method

The store and the key came first, then the runner, then the routes. The tests use a small calculation that no program has.

Weakest: no real calculation uses the runner yet, so its cost for a large design is not measured.

Self-review: another agent read the diff. It found 1 high, 4 medium and 12 low findings, with no critical one. The high one: a partial answer could say
"good" to a client that calls the class. A second look at the correction found no new fault and accepts ADR-0605. Four low findings stay open, and
the ADR states them. Twenty-seven planted faults of twenty-seven make a test fail. Two control runs with no fault passed.

The first quick check failed: the tests of `/runs` never ended their host, because xUnit 2 does not call `IAsyncDisposable` on a test class. Two tests
of the kept solids then counted an open fork. The class now has `IAsyncLifetime`.

## Progress

- 2026-12-25: opened on the branch `b2-2-results`, from main at v0.666. The runner, the store, the routes, ADR-0605 and the tests.
- 2026-12-25: the findings of the review are corrected, and the first faults are planted.
- 2026-12-25: the second look is done. The ledger and the pages of the owner. Done at v0.669.
