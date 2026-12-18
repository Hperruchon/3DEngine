---
id: 0258
title: The PDF and the DXF file draw the dimension lines and put the text of a dimension beside its line, as the SVG file
status: Accepted
topic: Drawing, export
date: 2026-12-18
supersedes: []
superseded-by: []
amends: ['0203']
amended-by: []
affects:
  - Engine.Core/Export/PdfExport.cs
  - Engine.Core/Export/DxfExport.cs
  - Engine.Tests/Export/PdfExportTests.cs
  - Engine.Tests/Export/DxfExportTests.cs
enforced-by: Engine.Tests/Export/DxfExportTests.cs
notes: Phase P0.222, TASK-0574. The test of the PDF file is in Engine.Tests/Export/PdfExportTests.cs. Closes register entry R-0087. The session took the recommended option in the loop of the owner of 2026-12-18.
---

# ADR-0258 — The PDF and the DXF file draw the dimension lines and put the text of a dimension beside its line, as the SVG file

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Since R22d the SVG file draws the extension lines, the dimension line and the arrows of each dimension whose length is true, and
puts its text beside the line (ADR-0203 item 6). ADR-0203 item 7 kept the text only in the PDF and the DXF file, and register entry
R-0087 records the difference. The three files of one sheet then show different drawings.

## Decision

1. **The lines (amends ADR-0203 item 7).** The PDF file and the DXF file write the strokes of `DimensionLines.Strokes` of each
   dimension after the lines of the views and before the texts. The PDF file draws them thin, with no dashes, and fills the head
   of each arrow, as the arrows of a section. The DXF file writes each stroke as a LINE and the head of each arrow as a SOLID, on
   the layer of the texts, as the arrows of a section (ADR-0169 item 6).
2. **The text.** The text of a dimension goes to `DimensionLines.TextPlace`, with its anchor: the PDF file moves the start of the
   text by the width of the text of Helvetica, or by half of it for the middle; the DXF file gives the justification 1 for the
   middle and 2 for the end, with the point of the alignment in group 11. A dimension with no strokes keeps its text centred at its
   place, as before.

## Alternatives considered

- **A DIMENSION entity of DXF.** It needs a block of the drawing for each dimension and a style of dimension in the table
  section. A reader then draws its own lines, which can differ from the SVG file.
- **Keep the difference.** The person then gets three drawings of one sheet.

## Consequences

**Good:** the SVG, PDF and DXF files of one sheet show the same lines and the same places of the texts.

**Bad:** a reader of the DXF file sees the dimensions as lines and texts, not as associative dimensions.

## History

- 2026-12-18 · TASK-0574 · Accepted. Amends ADR-0203 item 7. Closes R-0087.
