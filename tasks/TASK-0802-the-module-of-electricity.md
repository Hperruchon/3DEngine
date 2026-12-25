---
id: 0802
title: The calculation of electricity has its module, and the form of its drawing is decided
status: Done
phase: S5.1
opened: 2026-12-25
depends-on: [1612]
governed-by: [0004, 0244, 0264, 0275, 0289, 0291, 0294, 0400]
writes:
  create:
    - tasks/TASK-0802-the-module-of-electricity.md
    - docs/adr/0400-the-calculation-of-electricity-and-the-form-of-its-drawing.md
    - Design.Electric/Design.Electric.csproj
  modify:
    - 3DEngine.sln
    - Design.Core/Design.Core.csproj
    - Design.Tests/Design.Tests.csproj
    - Design.Tests/Governance/BuiltAssemblyReferenceTests.cs
    - Design.Tests/Governance/DependencyDirectionGateTests.cs
    - Design.Tests/Governance/DeterminismCallGateTests.cs
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0118-the-2d-drawing-of-a-part.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/android/check-platforms.js
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Electric/Cases/**
---

# TASK-0802 — The calculation of electricity has its module, and the form of its drawing is decided

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The row S5.1 of `docs/design/order.md`. The rows S5.2 to S5.4 wait for it. ADR-0288 item 11 leaves open the module and the form of the drawing.

## Goal

The empty module `Design.Electric` is in each list of projects, and ADR-0400 says if the app draws a schematic.

## Scope (in)

- The project `Design.Electric`, in the solution and in each list that `docs/design/order.md`, section 5, letter P, names.
- ADR-0400, and the sentence of ADR-0118 that waits for it.

## Scope (out)

- Each calculation: S5.2 to S5.4.
- The saved connections: S5.6. The board: S9.1.

## Acceptance criteria

- [x] `Math.Pow` in `Design.Electric` fails a test.
- [x] A package in `Design.Electric` fails a test.
- [x] A reference from `Design.Electric` to another block fails a test.

## Progress

- 2026-12-25: the project is in each list, and ADR-0400 is written.
- 2026-12-25: three planted faults of three made their gate fail: `Math.Pow`, a package, and a reference to `Design.Mechanics`.
- 2026-12-25: the review of another agent accepted ADR-0400 with corrections. The units, the list of connections and the schematic of the board are corrected.
- 2026-12-25: the task is done.

## Outcome
Status: Done · commit 0ba502b8 and the commit that closes this task · v0.655

## Method
Mechanical: the lists of projects, the solution file, the index.
Judgement:  the wiring of a machine has no schematic, and the board has one. The plan already had the wiring picture and the view "Schéma"; ADR-0400
says how the two get their connections.
Weakest:    the module is empty, so no test shows that the units and the states of ADR-0400 are sufficient. The cases of S5.2 show it.
Self-review: a fresh agent reviewed the diff and accepted ADR-0400. It found 0 critical, 0 high, 3 medium and 5 low findings. Seven are corrected.
The last one asked for `Design.Electric` in the list of `eng/android/check-apk.sh`. `docs/design/registry.md`, section 2, gives this change to the first
row whose code in `Design.Core` uses a type of the module.
