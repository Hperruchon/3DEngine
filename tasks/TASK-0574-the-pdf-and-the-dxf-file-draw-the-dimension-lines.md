---
id: 0574
title: The PDF and the DXF file draw the dimension lines and put the text of a dimension beside its line, as the SVG file
status: Done
phase: P0.222
opened: 2026-12-18
depends-on: [0504]
governed-by: [0004, 0048, 0160, 0161, 0164, 0165, 0169, 0179, 0258]
writes:
  create:
    - tasks/TASK-0574-the-pdf-and-the-dxf-file-draw-the-dimension-lines.md
    - docs/adr/0258-the-pdf-and-the-dxf-file-draw-the-dimension-lines.md
  modify:
    - tasks/TASK-0574-the-pdf-and-the-dxf-file-draw-the-dimension-lines.md
    - tasks/TASK-0573-the-window-draws-each-screw.md
    - docs/adr/0258-the-pdf-and-the-dxf-file-draw-the-dimension-lines.md
    - docs/adr/0203-the-dimension-line-and-the-proposed-places-of-a-sheet.md
    - docs/adr/README.md
    - docs/register.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Core/Export/PdfExport.cs
    - Engine.Core/Export/DxfExport.cs
    - Engine.Tests/Export/PdfExportTests.cs
    - Engine.Tests/Export/DxfExportTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0574 — The PDF and the DXF file draw the dimension lines and put the text of a dimension beside its line, as the SVG file

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Register entry R-0087: since R22d only the SVG file draws the lines of a dimension. The roadmap list "Next" holds no row that a
session can do without the owner after R51, so the loop of the owner of 2026-12-18 takes an open entry with a task exit.

## Goal

The SVG, PDF and DXF files of one sheet show the same dimensions.

## Scope (in)

1. The strokes of each dimension in the PDF and the DXF file (ADR-0258 item 1).
2. The text at the place of `DimensionLines.TextPlace` (item 2).

## Scope (out)

- A DIMENSION entity of DXF.
- The window: the sheet page draws no dimension line (ADR-0203 item 7).

## Acceptance criteria

- [x] The PDF file has the thin lines and the filled heads of a true dimension, the text above a horizontal line and left of a
      vertical line, and a text only for a dimension that is not true (`PdfExportTests.A_True_Dimension_Has_Its_Lines_And_Its_Text_Beside_Them`).
- [x] The DXF file has the LINE and SOLID entities on the layer of the texts, and the justification of each text
      (`DxfExportTests.A_True_Dimension_Has_Its_Lines_And_Its_Text_Beside_Them`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.558

## Method

Mechanical: the strokes and the arrows as the arrows of a section in each file.
Judgement:  lines and texts in DXF in place of a DIMENSION entity (ADR-0258).
Weakest:    no reader program opened the files; the tests read the text of each file.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after R51. The strokes and the text place in the PDF and the DXF file, two tests, ADR-0258 (amends ADR-0203
  item 7) and ledger entry v0.558. Eight injections, each restored, made the two new tests fail: no strokes and no heads in the
  PDF file, the end anchor as the middle, the text at the place; no LINE, no SOLID, the justification 1 for the end, and the text
  at the place in the DXF file. Closes R-0087. Records the green run of TASK-0573. Closed at v0.558.
- 2026-12-18: attempt 4 of run 50339202747 of the branch (`6adfec8c`) passed on each job; attempts 1 to 3 lost their macOS
  runner. TASK-0575 records it.
