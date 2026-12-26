---
id: 1647
title: The files to make the parts
status: Done
phase: B7.6
opened: 2026-12-26
depends-on: [1644]
governed-by: [0002, 0004, 0007, 0016, 0017, 0018, 0019, 0023, 0025, 0029, 0030, 0048, 0070, 0072, 0083, 0092, 0102, 0106, 0159, 0160, 0161, 0170, 0185, 0191, 0197, 0204, 0205, 0211, 0220, 0224, 0239, 0240, 0242, 0247, 0259, 0268, 0269, 0270, 0271, 0272, 0275, 0279, 0288, 0289, 0291, 0292, 0294, 0296, 0304, 0401, 0604, 0605, 0610, 0800, 0817]
writes:
  create:
    - Client.App/MakingDialogs.cs
    - Client.App.Tests/MakingDialogsTests.cs
    - Design.Core/Export/MakingFiles.cs
    - Design.Core/Export/MakingSheetExport.cs
    - Design.Core/Export/PrintPosition.cs
    - Design.Core/Export/StoredZip.cs
    - Design.Tests/Making/MakingFilesTests.cs
    - docs/adr/0817-the-files-to-make-the-parts.md
    - tasks/TASK-1647-the-files-to-make-the-parts.md
  modify:
    - Client.App/ProjectFiles.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.Vulkan/Window.FileDialog.cs
    - Design.Api.Http/DesignSurface.cs
    - Design.Api.Http/Endpoints/ExportEndpoint.cs
    - Design.Cli/Cli.cs
    - Design.Cli/Usage.cs
    - Design.Core/Export/StepExport.cs
    - Design.Core/Export/StlExport.cs
    - Design.Tests/Export/PrintExportTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Making/BodyProcessTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0197-the-role-of-a-body-and-the-print-export.md
    - docs/adr/0401-one-rule-for-a-body-with-a-fault.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Making/Cases/**
    - testdata/**
---

# TASK-1647 — The files to make the parts

## Context

The row B7.6 of `docs/design/order.md`. The checks give a word for each part, but no file goes with it. ADR-0817 gives the decision.

## Goal

A person gets one STL for each part as it lies on the plate, its STEP, and a sheet that says each word and what nobody verified.

## Scope (in)

- The files, the names, the sheet and the ZIP file in `Design.Core`. `design export make` and `GET /export/make`.
- In the client: the folder on the PC, the ZIP file on the phone, and the list of the files that are up to date.

## Scope (out)

- The page "Fabriquer" and its buttons: B7.7. The picture of each part: B7.13.

## Acceptance criteria

- [x] The cases M7-17, M7-19, M7-21, M7-26 and the second part of M7-27.
- [x] Each STL, read again, has the volume of its part.
- [x] No line with a missing value says "bon".
- [x] The case M7-18 in the client: a new name is up to date, a new size is stale, and its undo is up to date.

## Progress

- 2026-12-26 — The files, the command line and the route are written.
- 2026-12-26 — The client writes the folder on the PC and the ZIP file on the phone, and it keeps the list of the files.

## Outcome

Status: Done · the commit that closes this task · v0.769

## Method

- Mechanical: the command line, the route and the texts.
- Judgement: the words of the sheet, in ADR-0817 items 5 and 7.
- Weakest: the part in its print position. A second reader in the test reads the bytes and calculates the volume and the lowest point.

Self-review: the first test of the open mesh had three good parts and the case asks for four. It is corrected.
