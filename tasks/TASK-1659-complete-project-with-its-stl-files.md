---
id: 1659
title: Complete project with its STL files
status: Done
phase: B11.21
opened: 2026-12-26
depends-on: []
governed-by: [0015, 0044, 0083, 0205, 0224, 0826]
writes:
  create:
    - Client.App.Tests/CompleteProjectFilesTests.cs
    - Design.Core/Persistence/CompleteProject.cs
    - Design.Tests/Persistence/CompleteProjectTests.cs
    - docs/adr/0826-a-complete-project-is-one-zip-file.md
    - tasks/TASK-1659-complete-project-with-its-stl-files.md
  modify:
    - Client.Android/PhoneHost.cs
    - Client.App.Tests/PhoneFilesTests.cs
    - Client.App.Tests/ProjectPathTests.cs
    - Client.App/PhoneFiles.cs
    - Client.App/ProjectFiles.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/WindowCommands.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/WindowDispatch.cs
    - Client.App/Window/SpaceTools.cs
    - Client.Desktop/DesktopDocument.cs
    - Client.Vulkan/Window.FileDialog.cs
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Export/StoredZip.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0044-asset-store.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  delete: []
  forbid: []
---

# TASK-1659 — Complete project with its STL files

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A `.3de` file names its STL files, but does not hold them. On another device the project opens with missing parts.

## Goal

One ZIP file holds the project and its STL files, and it opens on a PC and on a phone (ADR-0826).

## Scope (in)

- The writer, the strict reader, the action "Complete project...", and "Open..." for a `.zip` file.

## Scope (out)

- A share sheet on the phone. The proof on a phone is row B11.22.

## Acceptance criteria

- [x] C35: a compressed entry, 1001 entries, a double name, a false size and a wrong hash are refused, and no file is written.
- [x] A refusal takes at most 100 MB of memory more.
- [x] The PC and the phone code open the file with its STL file, and the ZIP file stays.

## Outcome

Status: Done · the commit that closes this task · v0.788

## Method

Mechanical: the texts, the documents and the lists.
Judgement:  the reader accepts only the bytes that the app writes, so it needs no rule for each form of ZIP (ADR-0826 item 3).
Weakest:    the dialogs of a real phone. The tests use the phone code with a store in memory.
Self-review: I read the diff again. The read changed the text of the export, which said "1 imported files". Two planted faults (believe the head, believe the name) each made one case fail.

## Progress

- 2026-12-26: the writer, the reader, the window and the tests on the branch `b11-21-project`.
- 2026-12-26: the quick check found that the action had no place in the window. It is in the space of the files to make.
- 2026-12-26: closed again after these corrections.
- 2026-12-26: the memory of a refusal is counted for its own thread, because other tests run at the same time.
