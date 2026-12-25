---
id: 1612
title: Our own calculation has one module, and each force has one form
status: Active
phase: S1.1
opened: 2026-12-25
depends-on: [0655, 1610]
governed-by: [0004, 0244, 0264, 0275, 0289, 0290, 0291, 0292, 0294, 0801]
writes:
  create:
    - tasks/TASK-1612-the-module-of-our-own-calculation.md
    - docs/adr/0801-our-own-calculation-and-the-one-form-of-a-force.md
    - Design.Mechanics/Design.Mechanics.csproj
    - Design.Mechanics/BodyMotion.cs
    - Design.Mechanics/ForceRecord.cs
    - Design.Mechanics/IForceSource.cs
    - Design.Mechanics/IMedium.cs
    - Design.Mechanics/Vectors.cs
    - Design.Tests/Mechanics/ForceSourceTests.cs
  modify:
    - 3DEngine.sln
    - Design.Core/Design.Core.csproj
    - Design.Tests/Design.Tests.csproj
    - Design.Tests/Governance/BuiltAssemblyReferenceTests.cs
    - Design.Tests/Governance/DependencyDirectionGateTests.cs
    - Design.Tests/Governance/DeterminismCallGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/design/sheets/autres-fabrications-et-air.md
    - docs/design/sheets/pieces-reliees.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/android/check-platforms.js
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1612 — Our own calculation has one module, and each force has one form

## Context

The row S1.1 of `docs/design/order.md`. The rows S1.2, S2.1, S5.1 and S7.0 wait for it. ADR-0288 item 9 leaves open the module, its references
and the form of a force.

## Goal

The module `Design.Mechanics` exists with no calculation, and one form holds each force of the rows S1 to S8 and the later air.

## Scope (in)

- The project `Design.Mechanics`, in each list of projects that `docs/design/registry.md`, section 2, names.
- `ForceRecord`, `IForceSource`, `BodyMotion`, `IMedium` and the three number types that they need.
- ADR-0801, and the texts of the plan that describe the form.

## Scope (out)

- The step, the bars, the operations on vectors, the constant of the weight: the rows S1.2 to S2.4 add them with their first use.
- The method of the step and of the ground.
- A calculation of the air.

## Acceptance criteria

- [x] `Math.Sin` in `Design.Mechanics` fails a test.
- [x] A reference from `Design.Mechanics` to `Design.Core` fails a test.
- [x] A source of the test project gives the four forces of the case `AIR-09`, with no change of the module.
- [ ] Each force of the cases `MOT-`, `STR-` and `AIR-` has a place in the form. The section below gives the place.

## Where each force of the cases goes

| Force | Cases | Place in the form |
|---|---|---|
| Weight | `MOT-01`, 05 to 07, 09, 16 to 28, 30 | the step adds it one time. A result writes it at the centre of mass, against no body |
| Spring and damper between two points | `MOT-02`, 03, 29 | `Force`, `Stiffness` and `Damping` along the line, against the second part or no part |
| Spring of a joint | `MOT-31` | the step has it in the number of the joint. A result writes a `Moment` against the parent |
| Motor, dry friction, stop, screw, belt | `MOT-04`, 05, 08 to 14, 17, 21 to 26, 35 to 42 | the step finds it. A result writes a `Force` or a `Moment` on the child against the parent |
| Force between two parts of a joint | `MOT-16`, 27, 43 | `Force` and `Moment` at the joint, on the child against the parent |
| Force that grows with the speed | `MOT-32`, `AIR-09` | `Force` and `Damping`, or `Moment` and `TurnDamping`, against no part |
| Propeller | `MOT-33` | `Force`, `Moment` and `TurnDamping` on the propeller, which is a body |
| High estimate of the air | `AIR-13` | a source of the second run. It holds the largest speed and acceleration of the first run |
| Force on a bar or a catch | `STR-01` to 22 | the laws take plain numbers in mm and N. The caller gives them from the record (row S8.8) |

## Progress

- 2026-12-25: the project, the form, its test, ADR-0801 and the documents exist. Three planted faults made their test fail: `Math.Sin`, a
  reference to `Design.Core` and a package.
