---
id: 0817
title: The files to make the parts - one STL as it lies on the plate, one STEP and one sheet that says what is not verified
status: Accepted
topic: Export, printing
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0197', '0401']
amended-by: []
affects:
  - Client.App.Tests/MakingDialogsTests.cs
  - Client.App/MakingDialogs.cs
  - Client.App/ProjectFiles.cs
  - Client.Vulkan/Window.FileDialog.cs
  - Design.Core/Export/MakingFiles.cs
  - Design.Core/Export/MakingSheetExport.cs
  - Design.Core/Export/PrintPosition.cs
  - Design.Core/Export/StepExport.cs
  - Design.Core/Export/StlExport.cs
  - Design.Core/Export/StoredZip.cs
  - Design.Api.Http/DesignSurface.cs
  - Design.Api.Http/Endpoints/ExportEndpoint.cs
  - Design.Cli/Cli.cs
  - Design.Cli/Usage.cs
  - Design.Tests/Export/PrintExportTests.cs
  - Design.Tests/Making/MakingFilesTests.cs
enforced-by: Design.Tests/Making/MakingFilesTests.cs
notes: Row B7.6, TASK-1647. It changes no saved file. The exports of the whole project stay as they are.
---

# ADR-0817 — The files to make the parts: one STL as it lies on the plate, one STEP and one sheet that says what is not verified

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A person makes parts from files. The present print export gives an STL in the place of the drawing, with no name of the project and no word of the checks.
`docs/design/sheets/nervures-fabrication.md`, section 7.9, gives the rules of the new files. The app never forbids: a refused part gives its files too.

## Decision

1. **One part, one file.** Bodies with one shape, one process, one material, one direction down and one state are one part, and the sheet gives the number to make. A
   mirrored copy has another shape, so it has its own file. A bought part and a body that is not to print give no file.
2. **The STEP of each part** stays in its place in the drawing, with its exact faces. A part from an STL file has no STEP, and the sheet says it.
3. **The STL lies on its face.** The part turns with the direction down that the check uses, and its lowest point is at 0. The turn uses `+`, `-`, `*`, `/` only on the
   corners in single precision, so each platform gives the same bytes. The part is a turn and never a mirror.
4. **A name in simple letters.** It holds the project, the part and the version. A table changes each letter; the tables of the system can differ. `_refuse` marks a refused part.
5. **The sheet is a text**, in French, or in English when a person asks. It gives each word of `CheckMaking`, each missing value, and a list of what is not
   verified. A line that nobody calculated says "pas vérifié". A part with no file takes the word "bon" away from the whole.
6. **One ZIP writer of our own**, with no compression and one fixed date. The same files give the same bytes on each platform. The one of .NET gives other bytes when its
   compression changes. It adds no component.
7. **An older shape still gives its STL here.** ADR-0197 and ADR-0401 item 3 refuse a mesh of a body with a fault, and this stays for the other exports. Here the file has `_refuse` in its name, and the
   sheet says that it shows an older state. An open mesh has no inside, so it gives no STL, and the other parts are made.
8. **Up to date.** A file is up to date while the shape, the values and the place are the same. When one is not, the SHA-256 of the triangles decides, so an undo gives an
   up-to-date file again. A new name or a new version does not change it. The list is on the device and not in the project.

## Alternatives considered

- **`ZipArchive` of .NET.** It is ready, but a new version of .NET can change the bytes. The tests use it as the second reader.
- **No file for a refused part.** It is safer for a person who does not read. But the owner wants an app that warns and does not forbid.
- **One 3MF file.** The sheet leaves it for later.

## Consequences

**Good:** a person gives one folder to the print software, and each part lies as the check supposed. The sheet keeps the words next to the files.

**Bad:**
- The checks run again at each export, so a large project waits.
- An STL file of a refused part can go to the printer when nobody reads its name.
- The picture of each part is the work of B7.13.

## History

- 2026-12-26 · TASK-1647 · Written.
