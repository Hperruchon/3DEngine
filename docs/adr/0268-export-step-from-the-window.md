---
id: 0268
title: The window exports the live bodies as one STEP file with "Export STEP..."
status: Accepted
topic: Window, clients
date: 2026-12-18
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Client.App/ProjectFiles.cs
  - Client.App/WindowDispatch.cs
  - Client.App/Window/WindowAction.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App.Tests/ProjectPathTests.cs
enforced-by: Client.App.Tests/ProjectPathTests.cs
notes: Row K6c, TASK-0584. ADR-0070 keeps the button of the desktop for a later slice of K6. The session took the recommended option while it waits for the answer of the owner of 2026-12-18.
---

# ADR-0268 — The window exports the live bodies as one STEP file with "Export STEP..."

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0070 gives the STEP file of the live bodies from `GET /export/step` and `design export step`, and keeps the button of the
desktop for a later slice of K6. The window exports an STL file with "Export STL..." through the project path of ADR-0102. A
person with no terminal has no STEP file. No field of `Design.Contracts` changes, and the writer does not change.

## Decision

1. **The control.** "Export STEP..." is in the file menu, after "Export STL...", and in the command line, as each control of a
   file is (ADR-0102 item 1). It opens the save dialog of the system with the filter "STEP file (.step)", at the name of the
   project with ".step", or where the system chooses for a document with no file. The result of the dialog has its own purpose,
   so a late result of another dialog never writes a STEP file.
2. **The write.** The result writes `StepExport.Write` of the Document at the path, with ".step" when the dialog leaves it out.
   The line says "Exported N bodies to <name>.step", because a STEP file has no count of triangles. The export refuses a whole
   file for one body that it cannot write (ADR-0070 item 3), so a refusal gives its code and its reason in the line and on the
   home screen, and writes no file. A write that fails gives `E-IO-SAVE-FAILED`. The file of the project does not change.

## Alternatives considered

- **One "Export..." with a choice of format.** It is one control less, but it needs a new dialog of a choice. The menu has room,
  and each control does one thing.
- **The name of a body in the file in the same slice.** It changes the bytes of each file, and the hash of the pipeline. It is a
  slice of its own.

## Consequences

**Good:** a person gets a STEP file from the window, with the same bytes as from the surface and the command line.

**Bad:** the file menu has one more line.

## History

- 2026-12-18 · TASK-0584 · Accepted.
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
