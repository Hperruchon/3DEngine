---
id: 0615
title: CheckMaking says if each part goes on the plate of its printer, and if its thinnest wall is thick enough
status: Amended
topic: Contracts, calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0213', '0250']
amended-by: ['0816']
affects:
  - Design.Making/PlatePosition.cs
  - Design.Making/PrinterPlate.cs
  - Design.Core/Data/DataKeys.cs
  - Design.Core/Queries/CheckMakingQuery.cs
  - Design.Core/Queries/CheckMakingQueryHandler.cs
  - Design.Core/Queries/MadePart.cs
  - Design.Core/Queries/PartChecks.cs
  - Design.Tests/Making/PlateAndWallTests.cs
  - Design.Tests/Making/PrinterPlateTests.cs
enforced-by: Design.Tests/Making/PrinterPlateTests.cs
notes: Row B7.4, TASK-1224. It adds the list `parts` to the answer of `CheckMaking`. It changes no saved file.
---

# ADR-0615 — CheckMaking says if each part goes on the plate of its printer, and if its thinnest wall is thick enough

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0213 item 10 and ADR-0250 leave the print orientation and the overhangs outside the project. ADR-0610 now gives each body a direction down and a process, and
the process gives the plate and the least wall. `docs/design/sheets/nervures-fabrication.md`, sections 7.6 and 7.7, gives the rules.

## Decision

1. **The position.** `PlatePosition` turns the part, so that its direction down is down on the plate. Its lowest point has the height 0. It never makes a mirror.
2. **The plate.** `PrinterPlate` compares the height, and then the outline on the plate. A closed corner is a rectangle of `cornerX` x `cornerY` that no part can use.
   - `good`: the part stands straight on the plate, in one of the two directions, and out of the closed corner. The limits are permitted.
   - `depends`: the part goes on the plate only in the closed corner, or only at an angle. The reason says which.
   - `refused`: the part is too high, or no angle lets it enter.
3. **A part at an angle.** The formula of the sheet gives the exact word for a rectangle. For another outline, "straight" is the least rectangle around it, or the
   part as it is drawn. `refused` then needs a proof: the part is longer than the diagonal of the plate, or its least width is above the short side. Else 127 angles are
   tried. When none is found, the word is `depends`, with the reason "no turn found".
4. **The size only.** `good` says nothing about a border, a support or how the part holds on the plate. The line says it in `notCounted`.
5. **A round face.** The drawn facets of a body are inside or outside of its true surface. `good` needs the largest outline and the largest
   height. `refused` needs a proof from the drawn points that the true body has: a round cut can remove the points near its facets. Between them the word is `not-verified`, with the reason "too near the limit". A mesh is made as it is drawn, so it has no such margin.
6. **The wall.** The thinnest wall is the one of `CheckWallsAndGaps`. A requirement of the person comes before the value `minWall` of the process. When no wall is found, the
   word is `not-verified`, and never `good`.
7. **What is not known.** The rules of ADR-0613 stay. A value that is absent, or one that nobody confirmed, gives `not-verified`. A guess of the process gives `depends`. A
   guess of a requirement can refuse a wall and never accept it, as in `CheckWallsAndGaps` (ADR-0307 item 3): two queries give one word for one requirement. A side of
   the closed corner can be 0, which says that no corner is closed. An absent side is not 0: it takes only the word `good` away, and each line that is not
   refused names it.
8. **The lines.** Each made part has one line in `parts`, also when its process has no plate. A bought part and an excluded part have none. The word of the whole answer is
   the worst word of the gaps and of the parts.
9. **The face on the plate and the overhang.** This item amends ADR-0213 item 10 and ADR-0250. The person gives the face on the plate as the direction down. A surface
   in the air is information: it never changes the word of a part, because a support can hold it. Row B7.10 gives the areas.

## Alternatives considered

- **`refused` when no angle is found.** The search tries some angles only, so this could refuse a part that enters.
- **A border around the part in the word.** No sheet gives its width, and it depends on the program that prepares the print.
- **No line for a process with no plate.** The whole answer could then be `good` for a part that nobody checked.

## Consequences

**Good:** the person sees before the print that a part of 440 mm must be made in two pieces.

**Bad:** the library gives a plate for each printer, with a condition. The word is `not-verified` until the person types the plate of the printer. A round part at some
hundredths of a millimetre from the limit has no word.

**Next:** B7.7 shows the lines in the window. B7.10 gives the surfaces in the air.

## History

- 2026-12-25 · TASK-1224 · Accepted during the run (ADR-0289), after the review of another agent.
