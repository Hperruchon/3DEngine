---
id: 1743
title: A screw, its nut, its washers and its holes are one fixing
status: Done
phase: B11.6
opened: 2026-12-27
depends-on: [1737]
governed-by: [0289, 0604, 0609, 0614, 0824, 0876, 0881]
writes:
  create:
    - tasks/TASK-1743-fixing-as-one-group.md
    - docs/adr/0881-a-fixing-is-one-record.md
    - Design.Contracts/Fasteners/FasteningRecord.cs
    - Design.Core/**/*Fastening*.cs
    - Design.Core/Commands/SetHole*.cs
    - Design.Tests/Commands/FasteningTests.cs
    - testdata/projects/fastening.*
  modify:
    - eng/test-floor.txt
    - docs/**
    - testdata/projects/README.md
    - Client.App*/**
    - Design.Api.Http/Endpoints/Schema*.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Commands/**
    - Design.Core/H*/*.cs
    - Design.Core/ShapeSteps/**
    - Design.Core/Sizes/SizeFields.cs
    - Design.Tests/**
    - Design.Tests/Governance/unused-known-cases.txt
    - eng/quick-check/readers.txt
  forbid:
    - Design.Core/Fasteners/**
    - Design.Core/Queries/CheckScrewsQueryHandler.cs
---
# TASK-1743 — A screw, its nut, its washers and its holes are one fixing
## Goal
A person places, changes and removes a fixing as one thing (`vis-montage`, section 4.3). Out of scope: the window (B11.18), the pocket of a nut (B11.7).
## Acceptance criteria
- [x] C34: a group places the fixing. One undo removes all of it, and one redo brings it back. A refusal leaves no half fixing.
- [x] A larger screw with its old holes is refused with the reason. With its new holes, the bodies follow.
- [x] An old project keeps its bytes and its answers.
## Method
The plan names `CutForHardware`. This task uses `Hole` and adds `SetHole` (ADR-0881).
Self-review: SetHole did not rebuild its body at first, and the part `Hole` of a step gave the id of its face. The tests hold both. The review found a false "no fault" (a head on the inner side), a wrong refusal of a screw sheet with one side of a width, and a change with no warning. Each one is corrected and has its case. A second look found that an offset or a turned screw hid the wrong side, and a thread hole that is closed toward the screw. The cases hold them; no review read this last correction. The gates then found a code out of the register and two texts out of order.
## Outcome
Status: Done · the commit that closes this task · v0.890
