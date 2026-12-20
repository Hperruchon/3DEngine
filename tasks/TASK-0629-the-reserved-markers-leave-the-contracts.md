---
id: 0629
title: The reserved markers IBRepOps and IFeatureIdMap leave Engine.Contracts
status: Done
phase: P0.261
opened: 2026-12-20
depends-on: [0628]
governed-by: [0001, 0008, 0012, 0018, 0036, 0275, 0282]
writes:
  create:
    - tasks/TASK-0629-the-reserved-markers-leave-the-contracts.md
    - docs/adr/0282-the-reserved-boundary-capabilities-leave-the-contracts.md
  modify:
    - tasks/TASK-0629-the-reserved-markers-leave-the-contracts.md
    - tasks/TASK-0628-the-session-owns-its-command-bus.md
    - Engine.Contracts/Geometry/IBRepOps.cs
    - Engine.Contracts/Geometry/IFeatureIdMap.cs
    - Engine.Tests/Geometry/InProcessMeshBackendTests.cs
    - Engine.Tests/Geometry/ManifoldGeometryBackendTests.cs
    - docs/adr/0001-kernel-abstraction-capabilities.md
    - docs/adr/0012-geometry-backend-wiring.md
    - docs/adr/README.md
    - docs/glossary.md
    - docs/INDEX.md
    - docs/register.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid: []
---

# TASK-0629 — The reserved markers IBRepOps and IFeatureIdMap leave Engine.Contracts

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding C1 of the codebase review of 2026-09-23 (R-0027): two empty interfaces, `IBRepOps` and `IFeatureIdMap`, reserve a
backend of boundary representation in the public contract, and nothing implements them. Answer 4 of the owner on 2026-12-20
(TASK-0624): A, remove both, with an ADR. The owner approved this change of the public shape of `Engine.Contracts`.

## Goal

`Engine.Contracts` holds no empty marker interface.

## Scope

In: the two files, the two tests that asked a backend for them, ADR-0282, the notes in ADR-0001 and ADR-0012, the glossary,
`docs/INDEX.md`, and a test that refuses an empty public interface in `Engine.Contracts`.

Out: the flags `BRep` and `FaceIds` of `BackendCapabilities` (ADR-0282 item 3), and finding P1 (TASK-0630).

## Acceptance criteria

- [x] `IBRepOps` and `IFeatureIdMap` are gone, and no code of the solution names them.
- [x] `No_Public_Interface_Of_The_Contracts_Is_An_Empty_Marker` fails when `IBRepOps` comes back, and passes without it.
- [x] ADR-0282 is in the same commit, as the contract rule of `CLAUDE.md` needs.
- [x] `dotnet test` passes, and the write-set check and the repository gates pass.

## Outcome

See the ledger entry v0.613.

## Method

Search each `.cs` and `.md` file for the two names. Only the two files, two tests, ADR-0001, ADR-0012, the glossary,
`docs/INDEX.md`, the register, the reviews and two task files name them. Reviews, the ledger and closed tasks keep their text.

Self-review: the public shape changes with the approval of the owner; no command, event or saved document named the markers.

## Progress

- 2026-12-20: opened from answer 4 of TASK-0624.
- 2026-12-20: the change, entry v0.613. Records the green run of TASK-0628. Closed at v0.613.
- 2026-12-20: run 50625986591 of the branch (`0260e471`) passed at attempt 1; merged to `main` at `6fd9cfd0` (TASK-0630).
