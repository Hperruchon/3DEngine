---
id: 1737
title: The nuts, washers, inserts and screws are data of the project
status: Done
phase: B11.4
opened: 2026-12-27
depends-on: [1731]
governed-by: [0197, 0255, 0289, 0604, 0614, 0824, 0873, 0876]
writes:
  create:
    - tasks/TASK-1737-hardware-as-data.md
    - docs/adr/0876-the-hardware-as-data-of-the-project.md
    - Design.Contracts/Fasteners/HardwareRecord.cs
    - Design.Core/**/*Hardware*.cs
    - Design.Tests/Commands/HardwareTests.cs
    - testdata/projects/hardware.*
  modify:
    - docs/**
    - tasks/TASK-1737-hardware-as-data.md
    - testdata/projects/README.md
    - Client.App/StepTexts.cs
    - Client.App.Tests/HistoryListTests.cs
    - Client.App/Texts/**
    - Design.Api.Http/Endpoints/Schema*.cs
    - Design.Contracts/BodyRecord.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Commands/**
    - Design.Core/H*/*.cs
    - Design.Core/Queries/GetBodyInfoQuery.cs
    - Design.Tests/**
    - eng/quick-check/readers.txt
  forbid:
    - Design.Core/Fasteners/**
---
# TASK-1737 — The nuts, washers, inserts and screws are data of the project
## Goal
A project holds its hardware with the sheet, the size and the place of each piece (`vis-montage`, section 4.2).
Out of scope: each check of the hardware, the window, and `ScrewTable` (row B11.3).
## Acceptance criteria
- [x] A replay gives the same hardware.
- [x] An old project with screws opens, and `GetHardware` counts them.
- [x] The project keeps the text of its sheet, so a newer sheet does not change it.
- [x] Each wrong piece is refused with its code.
## Method
- The two longer tests take 0.9 s and 1.8 s when they run alone. Their steps show the start of the program, and no long step.
- The new kept project `hardware` was made by the program of this task. No older kept project changes.
- The review found a false corner after `Rotate` and after `Translate` of a placed body. Its three inputs are test steps.
- The full check found three codes with no sentence in the window. They have one now, and the test of the steps makes a piece of hardware.
Self-review: the row gives no word "good". No contract field of an old record changes.
## Outcome
Status: Done · the commit that closes this task · v0.869
