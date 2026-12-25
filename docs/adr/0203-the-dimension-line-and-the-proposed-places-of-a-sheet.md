---
id: 0203
title: The line of a dimension of a sheet, with the ends of its edge and the flag true length, and the places that the engine proposes for an agent
status: Amended
topic: Drawing, queries, agent
date: 2026-11-29
supersedes: []
superseded-by: []
amends: ['0159']
amended-by: ['0258']
affects:
  - Design.Core/Drawing/DimensionLines.cs
  - Design.Core/Queries/GetSheetQuery.cs
  - Design.Core/Queries/GetSheetQueryHandler.cs
  - Design.Core/Queries/ProposeSheetDimensionsQuery.cs
  - Design.Core/Queries/ProposeSheetDimensionsQueryHandler.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Export/SvgExport.cs
  - Design.Tests/Drawing/SheetDimensionLineTests.cs
enforced-by: Design.Tests/Drawing/SheetDimensionLineTests.cs
notes: Phase R22d, TASK-0504. The owner told the window lane to start R22d on 2026-11-29; the choices take the recommended option. No change of Design.Contracts, of a command or of an event kind.
---

# ADR-0203 — The line of a dimension of a sheet, with the ends of its edge and the flag true length, and the places that the engine proposes for an agent

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R22d asks for two things. First: "The agent proposes the place of each dimension, and the person accepts or rejects it
(ADR-0092, ADR-0118 item 5, ADR-0146 item 2)". Second: "the dimension line of a sheet: the ends of the measured edge on the paper
and the flag 'true length', in GetSheet and in the SVG (answer D7 A of 2026-11-15, ADR-0159 item 5)".

Since P10.3 a sheet holds dimensions: `PlaceSheetDimension` records the source, the view and the place on the paper (ADR-0158),
and `GetSheet` gives the value from the design at each read. Since R30f an agent can post a proposal of sheet commands, and the
sheet page shows each proposed dimension as an amber value until the person accepts or rejects the proposal (ADR-0092,
ADR-0177). But nothing gives the agent the values that a view can show or a good place for them, and `GetSheet` and the SVG give
no line of a dimension: the SVG has the text only (ADR-0159 item 5). The window finds the measured edge of a value from the faces
of a body and tests its true length (`EdgeValues`, ADR-0146 item 1), but the engine has no such code.

`SheetDimensionInfo` is a type of `Design.Core/Queries`, not of `Design.Contracts`. The record changes no file of
`Design.Contracts`, no command and no event kind.

## Decision

1. **The measured edge.** The engine finds the edge of a source in the edges of the live bodies (the edges of `GetFaces`, in the
   order of the bodies and of their edges):
   - a constraint "distance" on a line, or on the two points of a line: the edge between the face "end" of an extrude and the
     side face of that line;
   - a constraint "radius" on a circle or an arc: the edge between the face "end" and the side face of that circle or arc;
   - the distance of an extrude: each edge between two side faces of that extrude.

   A mesh body, a body with a fault and a body with no solid give no edges. A source with no such edge, as a sketch with no
   extrude, has no line.
2. **The line in `GetSheet`.** `SheetDimensionInfo` gets the member `line`, null for a lost dimension and for a source with no
   edge. It holds `fromX`, `fromY`, `toX` and `toY` on the paper, in millimetres from the lower left corner, and `trueLength`.
   - A point of the design goes to the paper as the lines of the view go (ADR-0155 item 5).
   - A length goes from one end of its edge to the other, with the ends of an edge in more than one part as the window takes
     them.
   - The distance of an extrude takes its side edge whose middle is farthest from the place of the view, the first one of a tie.
   - A radius goes from the centre of its circle to the point of the circle nearest to the place of the dimension; a diameter
     goes through the centre, from the opposite point to that point. The centre is the centre of the circle through three
     points of the edge.
   - `trueLength` follows ADR-0146 item 1: a length is true when its edge is across the direction of the view, and a radius when
     the plane of its circle faces the view; the squares of the two sides differ by at most 1e-6 of their size, as in the window.

   The line is presentation (ADR-0007): each read computes it, and the code uses + − × ÷ and sqrt only.
3. **No new command and no new record.** The line comes from the design now, so a new distance of an extrude moves it at the
   next read, and the log does not change.
4. **The query `ProposeSheetDimensions`.** It takes `sheetId` and `viewId`, and gives `sheetId`, `viewId` and `proposals`. Each
   proposal holds `source`, `sourceKind`, `label`, `value`, the place `x` and `y`, and the `line` at that place. The proposals are
   the values of the design that the view shows in their true length and that the sheet does not show yet in any view (ADR-0118
   item 5: each value shows one time), in the order of the sketches, of their constraints, and of the extrudes in the log. A
   sheet that is not live gives `E-SHEET-NOT-FOUND`, and a view that is not on the sheet `E-SHEET-VIEW-NOT-FOUND`. No new code.
   An agent sends the places as a proposal of `PlaceSheetDimension` commands (ADR-0092), and the person accepts or rejects it on
   the sheet page, where each proposed value shows in amber (ADR-0177). The query changes nothing.
5. **The proposed place.** A length goes 10 mm of paper from the middle of its edge, across the edge, on the side away from the
   place of the view. A radius or a diameter goes 10 mm past its circle, on the line from the place of the view through the centre
   of the circle. A place nearer than 7 mm to an earlier proposal goes 7 mm farther out, until it is free (ISO 129-1: at least 10 mm
   from the outline, about 7 mm apart).
6. **The line in the SVG (amends ADR-0159 item 5).** A dimension whose length is true in its view gets thin strokes in the group
   `dimension-lines`, before the texts:
   - a length: an extension line from each end of the edge, 1 mm from it, to 2 mm past the dimension line; the dimension line
     through the place, parallel to the edge, with an arrow at each end, as the arrows of a section (ADR-0169 item 6);
   - a radius: an arrow from the place to the circle when the place is outside the circle, or from the centre to the circle;
   - a diameter: an arrow from the centre to each of its two points, and a thin line from the nearer point to a place outside the
     circle.

   The text of such a dimension stays horizontal (the unidirectional method of ISO 129-1): 1 mm above a dimension line that is
   nearer to horizontal, or 1 mm left of one nearer to vertical, with its middle at the height of the place. A dimension with no
   line, or whose length is not true, keeps its text only, centred at its place, as before.
7. **Out of scope.** The PDF and the DXF file keep the text only (register entry R-0087). ADR-0258 item 1 amends this: since
   TASK-0574 they draw the lines and put the text beside them, as the SVG file. The window draws no dimension line on
   the sheet page. A dimension of an angle, a chain of dimensions (R22b) and a place that avoids the lines of the view are not in
   R22d.

## Alternatives considered

- **The agent computes the places from the lines of `GetSheet`.** The lines do not say which edge measures which value, so the
  agent must guess; the engine knows the faces of each edge.
- **A command that places each proposed dimension.** The place is a choice of the person, so it must go through a proposal and
  its accept (ADR-0092), not straight into the log.
- **The line stored in the record of the dimension.** It then needs a new field of `Design.Contracts` and the owner, and it is
  wrong after a change of the design; a read gives it from the design now.
- **A line also for a dimension that is not true.** The drawing then shows a length that is not the length on the paper; ADR-0146
  item 1 shows a value only where its length is true.
- **Each text rotated along its line (the aligned method).** It needs a rotation in each of the three files; the horizontal text
  needs none.

## Consequences

**Good:** an agent gets the values that a view can show and a place for each, with one query; it posts them as one proposal, and
the person accepts or rejects it. A file shows each true dimension with its extension lines and arrows, and a reader of `GetSheet`
knows where each dimension measures and if its length is true there.

**Bad:**
- Only the SVG draws the line; the PDF and the DXF file keep the text (R-0087).
- A proposed place can be on a line of the view or on the text of another view; only the proposals of one query keep apart.
- A text of a long value can cross a vertical dimension line; the text has no width in the engine.
- The distance of an extrude takes one side edge by its place on the paper, which can be a hidden edge.
- A section view measures the edges of the whole body, not of the cut.

## History

- 2026-11-29 · TASK-0504 · Accepted. The owner told the window lane to start R22d; each choice takes the recommended option.
  Amends ADR-0159 item 5.
- 2026-12-18 · TASK-0574 · Amended by ADR-0258 item 1: the PDF and the DXF file draw the dimension lines.
