---
id: 0504
title: The line of a dimension of a sheet, with the ends of its edge and the flag true length, and the places that the engine proposes for an agent
status: Done
phase: R22d
opened: 2026-11-29
depends-on: [0384, 0395, 0422]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0048, 0060, 0083, 0089, 0112, 0153, 0155, 0158, 0159, 0160, 0164, 0165, 0166, 0167, 0168, 0169, 0171, 0179, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203]
writes:
  create:
    - tasks/TASK-0504-the-dimension-line-and-the-proposed-places.md
    - docs/adr/0203-the-dimension-line-and-the-proposed-places-of-a-sheet.md
    - Engine.Core/Drawing/DimensionLines.cs
    - Engine.Core/Queries/ProposeSheetDimensionsQuery.cs
    - Engine.Core/Queries/ProposeSheetDimensionsQueryHandler.cs
    - Engine.Tests/Drawing/SheetDimensionLineTests.cs
  modify:
    - tasks/TASK-0504-the-dimension-line-and-the-proposed-places.md
    - docs/adr/0203-the-dimension-line-and-the-proposed-places-of-a-sheet.md
    - Engine.Core/Queries/GetSheetQuery.cs
    - Engine.Core/Queries/GetSheetQueryHandler.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/Export/SvgExport.cs
    - docs/adr/0159-the-svg-export-of-a-sheet.md
    - docs/adr/README.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - Engine.Api.Http/**
    - Engine.Kernel/**
    - 3DEngine.App/**
    - 3DEngine.Core/**
---

# TASK-0504 — The line of a dimension of a sheet, with the ends of its edge and the flag true length, and the places that the engine proposes for an agent

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R22d of the roadmap: "The agent proposes the place of each dimension, and the person accepts or rejects it (ADR-0092, ADR-0118
item 5, ADR-0146 item 2). After R22c and P10 … It also gives the dimension line of a sheet: the ends of the measured edge on the
paper and the flag 'true length', in GetSheet and in the SVG (answer D7 A of 2026-11-15, ADR-0159 item 5)." R22c (TASK-0384), P10.3
(TASK-0395) and the proposal of a sheet on the sheet page (R30f, TASK-0422) are on `main`. The owner told the window lane to start
R22d on 2026-11-29. The coordinating session of the lanes gave the numbers TASK-0504, ADR-0203, R-0087 and the version v0.486,
which it renumbers at the merge. The branch `r22d-dimension-place` starts from `21868d5c` (v0.485).

## Goal

An agent gets, for a view of a sheet, the values that the view shows in their true length and a place for each, and posts them as
one proposal that the person accepts or rejects; `GetSheet` and the SVG give the line of each dimension.

## Scope (in)

1. The measured edge of a source, and the member `line` of each dimension in `GetSheet` (ADR-0203 items 1 to 3).
2. The query `ProposeSheetDimensions` and the rule of the proposed place (items 4 and 5).
3. The extension lines, the dimension line, the arrows and the place of the text in the SVG (item 6).
4. ADR-0203, the amendment of ADR-0159 item 5, the register entry R-0087, the tests, the roadmap, the ledger and the counts.

## Scope (out)

- A change of `Engine.Contracts`, of a command, of an event kind or of `Engine.Api.Http`; no new diagnostic code.
- The line in the PDF and the DXF file (R-0087), the line on the sheet page of the window, an angle, a chain (R22b), and a place
  that avoids the lines of the view.

## Acceptance criteria

- [x] A length gives the ends of its edge on the paper, true in a view across the edge and not true along it; the distance of an
  extrude takes its far side edge; a diameter goes through the centre of its circle; a lost dimension and a sketch with no body
  have no line (`SheetDimensionLineTests`).
- [x] `ProposeSheetDimensions` gives the true values of a view that the sheet does not show, at 10 mm from the edge or the circle,
  7 mm apart, and refuses a sheet or a view that is not there.
- [x] A dimension placed at a proposal has the line of the proposal in `GetSheet`; the SVG draws its extension lines and its two
  arrows, and puts its text 1 mm above the line; a dimension that is not true keeps its text only.
- [x] An injection in each part makes a named test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

ADR-0203 holds the decisions and the alternatives. Each choice takes the recommended option.

## Outcome

Status: Done · commit (the merge of the branch r22d-dimension-place) · v0.487

## Method

Mechanical: the query and its handler in the form of `GetSheetQueryHandler`, the entry of `HandlerCatalog`, the member `line`, the
group of the SVG, the roadmap rows and the counts of `eng/test-floor.txt`.

Judgement: the faces that name the measured edge, the far side edge for the distance of an extrude, the point of a circle nearest
to the place, the side and the spacing of a proposed place, no line for a value that is not true, and the horizontal text
(ADR-0203, "Alternatives considered").

Weakest: the place of a proposal does not avoid the lines of the view or the texts of other views, and no person looked at the
SVG; the tests check the numbers of the strokes and of the texts.

## Progress

- 2026-11-29: opened from `21868d5c` (v0.485) on the branch `r22d-dimension-place`; ADR-0203, the measured edge, the line in
  `GetSheet`, `ProposeSheetDimensions`, the strokes of the SVG, 8 new tests, R-0087, the roadmap and the ledger entry v0.486.
- 2026-11-29: eleven injections each made a named test fail: a length that is always true, no centre of the view on the
  paper, a diameter from the centre, the first side edge of an extrude, a proposal on the side of the view, a value of the sheet
  proposed again, a value that is not true proposed, strokes for a value that is not true (after a diameter seen edge on went into
  the test), no gap of the text, no spacing of the proposals, and no extension lines. Local: 0 warnings, 3516 tests pass.
- 2026-11-29: took `main` at `8145afb4` (v0.486), with P0.204 (TASK-0502); the ledger entry is v0.487.
- 2026-11-29: run 46246204758 of `b7e904c8` passed on each job. Closed at v0.487.
