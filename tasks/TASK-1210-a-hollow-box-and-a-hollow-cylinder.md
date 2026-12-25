---
id: 1210
title: A command makes a box or a cylinder hollow
status: Done
phase: B4.1
opened: 2026-12-25
depends-on: [0651, 0666, 1203]
governed-by: [0004, 0007, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0029, 0031, 0033, 0037, 0060, 0072, 0083, 0089, 0112, 0114, 0127, 0129, 0143, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0181, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0211, 0215, 0220, 0223, 0226, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0286, 0288, 0289, 0290, 0291, 0298, 0299, 0301, 0302, 0304, 0401, 0602, 0604, 0605, 0606, 0607, 0800]
writes:
  create:
    - tasks/TASK-1210-a-hollow-box-and-a-hollow-cylinder.md
    - docs/adr/0607-a-hollow-box-and-a-hollow-cylinder.md
    - Design.Core/Commands/HollowBodyCommand.cs
    - Design.Core/Commands/HollowBodyCommandHandler.cs
    - Design.Core/ShapeSteps/HollowShape.cs
    - Design.Core/ShapeSteps/HollowStep.cs
    - Design.Tests/Hollow/HollowBodyTests.cs
  modify:
    - tasks/TASK-1210-a-hollow-box-and-a-hollow-cylinder.md
    - docs/adr/0607-a-hollow-box-and-a-hollow-cylinder.md
    - Design.Core/Commands/HollowBodyCommand.cs
    - Design.Core/Commands/HollowBodyCommandHandler.cs
    - Design.Core/ShapeSteps/HollowShape.cs
    - Design.Core/ShapeSteps/HollowStep.cs
    - Design.Tests/Hollow/HollowBodyTests.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/CutMass.cs
    - Design.Core/Queries/HiddenParts.cs
    - Design.Core/ShapeSteps/ShapeStepList.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
  forbid:
    - Design.Tests/Hollow/Cases/**
    - Design.Contracts/**
    - Design.Mechanics/**
    - testdata/**
---

# TASK-1210 — A command makes a box or a cylinder hollow

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B4.1 of `docs/design/order.md`. A hollow box needed two bodies and a `Subtract`, and its walls did not follow a change of size.

## Goal

One command makes a box or a cylinder hollow. The walls keep their thickness after a change of size. An impossible hollow is refused with its reason.

## Scope (in)

- The command `HollowBody` with `thickness`, `openFaces` and `keep`, on a whole box and on a whole cylinder.
- The step in `Design.Core/ShapeSteps/`, the true volume of a cylinder, the two codes and their texts.

## Scope (out)

- The drawn contour and its rounds: B4.2. The window, and the change and the removal of a hollow: B4.4.

## Acceptance criteria

- [x] The cases of row B4.1 in `hollow.json` and `refusals.json` give their answers. No case changed.
- [x] A second calculation, with cells and no solid, judges random boxes.
- [x] One planted fault for each rule makes a test fail.
- [x] Another agent reviews the diff and calculates two cases again.

## Progress

- 2026-12-25: opened on the branch `b4-1-hollow`, from main at v0.687. The command, its step, its tests and ADR-0607.
- 2026-12-25: the review: 0 critical, 0 high, 0 medium and 4 low findings, all corrected. Seventeen planted faults of seventeen make a test fail. Done at v0.688.

## Method

Self-review: I read the whole diff against the row, the cases and ADR-0607. No planted fault stayed in the code, and no test takes more than one second.
The quick check and the write-set check are the last steps before the last commit.
