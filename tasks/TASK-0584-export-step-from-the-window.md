---
id: 0584
title: The window exports the live bodies as one STEP file with "Export STEP..."
status: Done
phase: K6c
opened: 2026-12-18
depends-on: [0200, 0316]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0113, 0116, 0117, 0119, 0120, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0137, 0138, 0140, 0150, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0178, 0184, 0187, 0188, 0199, 0202, 0212, 0217, 0218, 0219, 0221, 0222, 0223, 0224, 0228, 0232, 0233, 0238, 0240, 0243, 0245, 0246, 0257, 0266, 0268]
writes:
  create:
    - tasks/TASK-0584-export-step-from-the-window.md
    - docs/adr/0268-export-step-from-the-window.md
  modify:
    - tasks/TASK-0584-export-step-from-the-window.md
    - tasks/TASK-0583-the-bookcase-scenario.md
    - docs/adr/0268-export-step-from-the-window.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - 3DEngine.App/ProjectFiles.cs
    - 3DEngine.App/WindowDispatch.cs
    - 3DEngine.App/Ui/PanelAction.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - 3DEngine.App/Ui/DesktopUi.Command.cs
    - 3DEngine.App/Ui/DesktopUi.Part.cs
    - 3DEngine.ImageTests/ProjectPathTests.cs
    - 3DEngine.ImageTests/DesktopDocumentTests.cs
    - 3DEngine.ImageTests/PartRingTests.cs
    - 3DEngine.ImageTests/SheetExportTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0584 — The window exports the live bodies as one STEP file with "Export STEP..."

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K6 is "STEP export for the analytic subset". K6a and K6b (TASK-0200, TASK-0201, ADR-0070) give the file from the surface and
the command line. ADR-0070 says that the button of the desktop comes in a later slice. After R28 the list "Next" is empty. On
2026-12-18 the session asked the owner and started the recommended option, this slice, while it waits for the answer.

## Goal

A person exports a STEP file from the window, with no terminal.

## Scope (in)

1. "Export STEP..." in the file menu and in the command line, and the save dialog of a STEP file (ADR-0268 item 1).
2. The write of the file of the engine, with its refusal (item 2).

## Scope (out)

- The name and the colour of a body in the file, and the surfaces of K5.
- The phone.

## Acceptance criteria

- [x] The save dialog starts at the name of the project with ".step", the file has the bytes of `StepExport`, the line names the
      count of bodies, and the project keeps its bytes; a body with a fault gives `E-EXPORT-BODY-FAILED` and no file
      (`ProjectPathTests.Export_Step_Writes_The_Step_File_Of_The_Engine_And_A_Refusal_Writes_Nothing`).
- [x] The file menu and the command line give `ExportStepAction` (`DesktopDocumentTests`, `PartRingTests`, `ProjectPathTests`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.568

## Method

Mechanical: the path of "Export STL..." with the writer of ADR-0070.
Judgement:  the line names the count of bodies, because a STEP file has no count of triangles (ADR-0268 item 2).
Weakest:    the window did not run with a person; the tests use the dialogs of a test.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after R28. The action, the dialog, the write, one new test, five injections, ADR-0268 and ledger entry
  v0.568. Records the green run of TASK-0583. Closed at v0.568.
- 2026-12-18: run 50399342845 of the branch (`8ae19d0f`) passed on each job at attempt 1, and run 50400901421 of the merge
  `e1c833c9` on `main`. Entry v0.569 records them.
