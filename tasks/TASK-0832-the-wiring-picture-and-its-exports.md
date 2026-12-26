---
id: 0832
title: The wiring picture and its exports
status: Active
phase: S5.16
opened: 2026-12-26
depends-on: [1681]
governed-by: [0289, 0413, 0614, 0812, 0824]
writes:
  create:
    - tasks/TASK-0832-the-wiring-picture-and-its-exports.md
    - docs/adr/0413-the-steps-and-the-pictures-of-the-wiring.md
    - Client.App/WiringNotice.cs
    - Client.App.Tests/WiringNoticeTests.cs
    - Design.Core/Export/PictureExport.cs
    - Design.Core/Queries/GetWiringStepsQuery.cs
    - Design.Core/Queries/GetWiringStepsQueryHandler.cs
    - Design.Core/Wiring/WiringSteps.cs
    - Design.Tests/Wiring/WiringStepsTests.cs
  modify:
    - tasks/TASK-0832-the-wiring-picture-and-its-exports.md
    - docs/adr/0413-the-steps-and-the-pictures-of-the-wiring.md
    - Client.App/DeviceSettings.cs
    - Client.App/ProjectFiles.cs
    - Client.App/SessionScreen.cs
    - Client.App/SheetExports.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WiringTool.cs
    - Client.App/WindowDispatch.cs
    - Client.App/WindowDispatch.Wiring.cs
    - Client.App/WiringNotice.cs
    - Client.App.Tests/WiringNoticeTests.cs
    - Design.Core/Export/PdfExport.cs
    - Design.Core/Export/PictureExport.cs
    - Design.Core/Export/SvgExport.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/GetWiringStepsQuery.cs
    - Design.Core/Queries/GetWiringStepsQueryHandler.cs
    - Design.Core/Wiring/ElectricCheck.cs
    - Design.Core/Wiring/WiringSteps.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - Design.Tests/Wiring/WiringStepsTests.cs
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Electric/Cases/**
---

# TASK-0832 — The wiring picture and its exports

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S5.16 of `docs/design/order.md`. The app says in which order a person makes the wires, one picture for each wire, and writes the pictures as PDF, SVG and CSV.

## Scope (out)

- A drawing of the real plug of a maker. The pictures are simple boxes with the numbers of the pins.

## Acceptance criteria

- [x] Case 35: the order of the steps, the battery last, one step for each new address, and each expected voltage with its range.
- [x] Case 18: a plug is seen from the side of the wire, also when its sheet shows the other side.
- [x] Two readers make the list of the 14 connections from the pictures only.
- [x] The tool « Câbler » shows the steps, keeps « Fait » on the device, and writes the PDF, the SVG and the CSV.

## Progress

- 2026-12-26: The row is open.
- 2026-12-26: The query, the pages, the three files and « Fait » work. Two readers with no knowledge of the project made the list of the 14 connections again. They found that the list before the first power spoke of power too early, and its texts are corrected.
- 2026-12-26: This branch is not merged. Another lane made the same row on the branch `s5-16-export` (TASK-1689), and its version goes to `main`. The full quick check never ended here. Left out there, if it is wanted: compare the turned plug of case 18, the pages of a refused wiring and « Fait » on the device.

## Outcome

Status: Active

## Method

- Mechanical: cases 35 and 18 come from the files of the answers. 12 pictures at three sizes; the pages of a wire, of an address and of the measures were looked at.
- Weakest: no sheet of the library says the side of its plug, so these pages show « Côté inconnu ».
- Not verified: the real phone, the save dialog of the phone with a CSV, a print on paper, and the PDF in a reader of PDF (a test reads its text and its count of pages).
Self-review: read the whole diff. The refactoring of `ElectricCheck` moves two rules and changes no word, so no other agent reviews it: the notice shows the word of the check and calculates none. Each connection is in one step, also with a pin that left its sheet.
