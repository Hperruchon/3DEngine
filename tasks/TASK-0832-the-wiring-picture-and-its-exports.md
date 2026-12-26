---
id: 832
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

- [ ] Case 35: the order of the steps, the battery last, one step for each new address, and each expected voltage with its range.
- [ ] Case 18: a plug is seen from the side of the wire, also when its sheet shows the other side.
- [ ] Two readers make the list of the 14 connections from the pictures only.
- [ ] The tool « Câbler » shows the steps, keeps « Fait » on the device, and writes the PDF, the SVG and the CSV.

## Progress

- 2026-12-26: The row is open.
