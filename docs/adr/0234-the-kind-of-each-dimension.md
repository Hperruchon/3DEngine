---
id: 0234
title: The kind of each dimension - outside size, thickness, opening and spacing
status: Accepted
topic: Window, measuring
date: 2026-12-12
supersedes: []
superseded-by: []
amends: ['0056', '0125']
amended-by: []
affects:
  - 3DEngine.Core/Measuring/Dimensions.cs
  - 3DEngine.Core/Measuring/Gaps.cs
  - 3DEngine.App/DimensionOverlay.cs
  - 3DEngine.App/NativeThreeDEngine.cs
  - 3DEngine.App/Ui/DesktopUi.Overlay.cs
  - 3DEngine.Tests/DimensionsTests.cs
  - 3DEngine.Tests/GapsTests.cs
  - 3DEngine.ImageTests/DimensionKindTests.cs
  - 3DEngine.ImageTests/DimensionLabelsTests.cs
  - 3DEngine.ImageTests/DimensionOverlayTests.cs
enforced-by: 3DEngine.ImageTests/DimensionKindTests.cs
notes: R40. The review of the owner on the PC, item 8, and ADR-0213 give the row; G12 item 4 A of 2026-12-06 keeps the kind out of the Document; the owner took the recommended option of three questions on 2026-12-11.
---

# ADR-0234 — The kind of each dimension - outside size, thickness, opening and spacing

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Item 8 of the review of the owner on the PC asks that each dimension says what it measures: an outside size, an opening, a
thickness or a spacing. Row R40 adds that the kind comes from the pair of faces of the dimension at the time of the read, and
that the Document stores no kind (G12 item 4 A of 2026-12-06). Before this ADR the window had the lines of the overall box and of
the box of the selected body, each with an axis letter ("X 1200 mm", ADR-0056 item 5), and the word of its box before it
("Overall · X 1200 mm", ADR-0125 item 2). No dimension between two bodies existed.

On 2026-12-11 the owner took the recommended option of three questions:

- **Q1 A:** while "Dimensions" is on, the window finds the openings and the spacings of the selected body itself, to the nearest
  facing parallel face of another body on each side, with an overlap. They are presentation; nothing enters the Document.
- **Q2 A:** an opening is the free gap between two facing faces of two bodies, as the inside width or the height between two
  shelves. A spacing runs from a face of a board to the same face of the next equal parallel board, as the pitch of the shelves.
- **Q3 A:** a label gives the word of its kind first and no axis letter, as "Opening 562 mm"; the line shows the direction.

## Decision

1. **The kinds and the labels (Q3 A, amends ADR-0056 item 5 and ADR-0125 item 2).** A dimension has one of four kinds:
   "Outside", "Thickness", "Opening" and "Spacing". Its label is the word of the kind, the value and the unit, as
   "Outside 1200 mm". Each line of a box is "Outside", but the line of the thin axis of a selected board is "Thickness" (a board
   as ADR-0125 item 5 gives it). A plate of the whole is its label only: the word "Overall" leaves it, because the kind word and
   the grey colour of the plate mark it, and the longer plate went under the window of the live sketches. A plate of the
   selected body keeps its name before the label, as "Shelf · Thickness 18 mm".
2. **The openings (Q1 A, Q2 A).** On each side of the selected body along each axis of the Document, the window takes the
   nearest other body beyond it whose box overlaps its box in the two other axes, with a gap of more than zero. The opening is
   that gap, on a line between the two faces at the middle of their overlap. A body that touches gives no opening, so the
   opening of a side of a bookcase is its inside width past the shelves that touch it.
3. **The spacings (Q2 A).** When the selected body is a board, along its thin axis, the window takes on each side the nearest
   other body with a box of equal extents (within 1e-6 of the unit) that overlaps it in the two other axes. The spacing runs from
   the near face of the selected board to the same face of the other board, at a quarter of the overlap in the first other axis,
   so its line does not lie on the line of an opening.
4. **The faces are the faces of the boxes.** The window uses the box of each body in the space of the Document, which it holds
   for each frame. The box is the faces of the body only when its placement turns no axis off an axis of the Document. So a
   turned selected body has no thickness line and no gap, and a turned body gets no gap. The other bodies are the visible live
   bodies, and the hidden ones too while "Hidden too" is on, as for the overall box.
5. **Presentation.** The gaps and the kinds are presentation (ADR-0007): the Document, the commands and the log do not change,
   and the code uses + - * / and comparisons only. A gap has the colour of the selection, and its plate goes with the plates of
   the selected body in the placement of ADR-0125 item 4.

## Alternatives considered

- **A tool that measures two tapped faces (Q1 B).** The person must tap to see a gap, and a bookcase shows nothing at a look.
- **The faces of `GetFaces` in place of the boxes.** They hold the faces of a turned body too, but each frame must wait for a
  read of each body. A later task can read the faces.
- **Keep "Overall".** "Overall · Outside 3400 mm" says the same thing two times, and its plate went under the window of the live
  sketches in `DimensionLabelsTests`.

## Consequences

**Good:** a person reads the inside width, the height between two shelves, the pitch of the shelves and the thickness of a board
at a look, and each value says what it is.

**Bad:** a turned body has no gap. A body that is not a box, as a cylinder, has the gaps of its box.

## History

- 2026-12-12 · TASK-0546 · Accepted: the answers Q1 A, Q2 A and Q3 A of the owner of 2026-12-11. Amends ADR-0056 item 5 and
  ADR-0125 item 2.
