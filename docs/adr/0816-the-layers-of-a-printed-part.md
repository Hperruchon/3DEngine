---
id: 0816
title: CheckMaking counts the layers of a print - the face on the plate, the heights, the lip in the air and the catch
status: Accepted
topic: Contracts, calculation
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0613', '0615', '0814']
amended-by: []
affects:
  - Design.Making/LayerHeight.cs
  - Design.Making/LayeredGap.cs
  - Design.Making/StartFace.cs
  - Design.Making/SurfaceInAir.cs
  - Design.Core/Drawing/ViewEdges.cs
  - Design.Core/Queries/CatchAnswer.cs
  - Design.Core/Queries/CheckMakingQuery.cs
  - Design.Core/Queries/CheckMakingQueryHandler.cs
  - Design.Core/Queries/MadeCatches.cs
  - Design.Core/Queries/MadePart.cs
  - Design.Core/Queries/PartChecks.cs
  - Design.Core/Queries/PlateFaces.cs
  - Design.Core/Queries/PrintedHeights.cs
  - Design.Tests/Making/LayersTests.cs
enforced-by: Design.Tests/Making/LayersTests.cs
notes: Row B7.3, TASK-1644. It adds fields to the answer of `CheckMaking`. It changes no saved file.
---

# ADR-0816 — CheckMaking counts the layers of a print: the face on the plate, the heights, the lip in the air and the catch

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0613 gives no word to a gap along the direction down of a print. `docs/design/sheets/nervures-fabrication.md`, section 7.5, now gives the rules of the layers.
A person often types no direction down.

## Decision

1. **A height.** A surface goes to the nearest layer. The first layer has its own thickness, and the lowest point of the part has the height 0. In the middle of a
   layer, the two heights are possible, and the word counts them both. The numbers are decimal, so the middle is exact: `Design.Making` does not reference the kernel.
2. **A gap in height.** The printed heights give one gap or more, and the errors of the process come on top of each one. The word is the one of all of them, or
   `depends` when they do not agree. The answer supposes layers of one thickness, and says it. `noHeightWorks` is true only when each other height of the slot is
   refused too, with its lower surface where it is.
3. **The face on the plate.** A typed direction stays. With none, the app takes a flat face with the whole part on one side of it. The order is: the least area in the
   air, the largest area on the plate, the face that is the most down in the drawing. Each line names the face, and says if the app calculated it. The face is not
   sure when a round face can come under it, also behind the facets of the drawing or with no facet at all, and in a file of triangles. Then no height has a word, and the line names the round face.
   The curve of a round face does not say what a cut took away. A round face that goes under the plate only as a whole is then not sure. Two faces are the
   exception: a face that stands on the plate, and a part of a turn that lies along the plate, such as a round edge.
4. **What is not known.** An absent thickness of the layer gives `not-verified`, with the answer for 0.08, 0.12, 0.16, 0.20, 0.24 and 0.28 mm. A thickness that nobody
   confirmed gives `not-verified` too, and a guess gives `depends`. A tilted gap stays `not-verified`: the sheet has no rule for it.
5. **The lip in the air.** No table says how much the first layer in the air goes down. The line of the lip is `not-verified` until a person types `lipDrop`. It always
   gives the drop that is permitted before the parts touch. The drop then goes off the two sides of the gap. A drop of 0 keeps the word of the gap. A larger drop
   gives `depends`. When the widest gap is below the minimum for each part, it gives `refused`.
6. **The catch.** Each question of a catch has one line in `catches`, with the word of `CheckCatch` for the lid alone. `CheckCatch` now uses the printed height of the arm
   and the printed volume of the lid, so the two queries give one word. With an unknown layer of a printed lid, `CheckCatch` keeps its word and names `layer-height` in `unverified`. The
   line in `catches` is then `not-verified`. Arms that are not flat in the layers have no word, as before.

This changes ADR-0613 (a height has a word), ADR-0615 item 9 (the app can choose the direction down for its answer, and saves nothing) and ADR-0814 (the height).

## Alternatives considered

- **`not-verified` until the person types the direction down.** The person then types it for each part, and the app can calculate it. The answer names the face, so an error is visible.
- **The nearest height only, when a surface is in the middle of a layer.** Two programs that prepare a print can take two heights. One of them could give a false "good".
- **A usual drop for the lip.** No source gives one for these printers. A typical number would be a guess that looks sure.
- **The mass of the lid from the ratio of its thicknesses.** The notch and the hooks do not follow this ratio. The volume of the printed heights is exact.

## Consequences

**Good:** the gap in height of box 1 has a word for each thickness of the layer. The person sees that 0.16 is good and that 0.20 is not.

**Bad:** a part with a round face near the plate has no calculated face. The person must type the direction, and even then a height has no word.

**Next:** B7.7 shows the lines in the window. B8.4 gives the drop of a printed test piece.

## History

- 2026-12-26 · TASK-1644 · Accepted during the run (ADR-0289), after the review of another agent.
