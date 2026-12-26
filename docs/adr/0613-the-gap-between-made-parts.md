---
id: 0613
title: CheckMaking gives the gap between made parts, from the errors of the process of each part
status: Amended
topic: Contracts, calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: ['0816']
affects:
  - Design.Making/**
  - Design.Values/FitTable.cs
  - Design.Core/Queries/CheckMakingQuery.cs
  - Design.Core/Queries/CheckMakingQueryHandler.cs
  - Design.Core/Queries/MadePart.cs
  - Design.Core/Queries/MeasuredGap.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Tests/Making/CheckMakingTests.cs
  - Design.Tests/Making/MadeGapTests.cs
enforced-by: Design.Tests/Making/MadeGapTests.cs
notes: Row B7.2, TASK-1221. It adds one query and one calculation block. It changes no saved file.
---

# ADR-0613 — CheckMaking gives the gap between made parts, from the errors of the process of each part

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckFits` gives a word for the drawn gap (ADR-0299). The made parts do not have the drawn sizes. ADR-0610 gives each body its process, and the process gives
its errors. The project needs a second word, for the gap that the made parts have. `docs/design/sheets/nervures-fabrication.md`, sections 7.4 and 7.7, gives the rules.

## Decision

1. **The interval.** The new block `Design.Making` references `Design.Values` only. Its class `MadeGap` adds the error of the hole or of the slot to the drawn gap, and
   takes off the error of the part in it. It does this for the best parts and for the worst parts. This plain sum is the worst case, and no probability is in it.
2. **The error of a size.** A process gives it in one of these ways. The first one that exists wins.
   - The two limits `insideLow` and `insideHigh`, or `outsideLow` and `outsideHigh`: how far a product, or a measured part, is from the drawn size.
   - The line of its list `errors` for this feature and this size.
   - Its grades, IT6 to IT14. The width comes from the table of `FitTable`, and one half of it goes to each side.

   The size that selects the line or the width is the one of the slot or of the hole, for the two parts.
3. **The word.**
   - `good`: the interval of the worst parts is in the range of the function. The limits are in the range.
   - `refused`, for a part with a class: the interval of the best parts is not in the range.
   - `refused`, for a product with two limits: the two ends are outside the range.
   - `refused`, for a measured part: the middle of the interval is outside the range.
   - `depends`: each other case. The line names the size with the largest error.
   - A value that is supposed never gives `good` or `refused`. A value that nobody confirmed gives `not-verified`.
   - `good` also needs a good drawn gap, because the other tests of the drawing do not run on a bad one.
4. **What is permitted.** The line gives the drawn gaps that these errors permit. It also gives how wrong each size can be when the drawn gap stays. Two parts
   with a class share the margin. A product leaves all the rest of the margin to the other part.
5. **One measure of a gap.** `CheckMaking` runs `CheckFits` and reads its gap, so the two queries never disagree on a drawn gap. `CheckFits` keeps the place of the gap in an
   internal field, `MeasuredGap`, and its answer does not change.
6. **A surface in the air.** A face hangs when it looks down and is flatter than 45 degrees, and when a part of it is not on the plate. At 45 degrees it does not hang. The test
   compares squares, so it has no angle. When a face of a gap hangs, and its part is made in layers, `CheckMaking` adds one line for it. This line is `not-verified`, because
   the first layer in the air goes down and no table says by how much. Row B7.3 counts the value `lipDrop`.
7. **When there is no word.** The line is `not-verified`, and its list `missing` names each value that is absent.
   - A part has no process, or no material. A bought part needs no material.
   - A part made in layers has no direction down. A process has layers when it has one of the keys of a layer, of a line or of a plate.
   - The gap is along the direction down of a part in layers (row B7.3), or it is tilted to it.
   - The function is `press`: the interval is there, but no calculation gives the hold.
   - The function is `rest`, `never-touch` or `lock-turn`: no rule exists for it.
   - The gap has no function, or the drawing has another fault.
   - A value of a process with a condition is not used, because nothing says that the part has this condition. A limit that exists only with a condition
     is `missing`, and no grade takes its place.

   A bought part has the sheet `bought`, or a sheet that says only limits, with no measured one. A sheet with a grade, a layer or a line of errors is a
   process, also when it has typed limits.
8. **The query.** `CheckMaking` takes `bodyIds` and `processId`. `processId` takes the place of the process of these bodies in the answer only, to compare two ways to make a part.
   A bought part keeps its own limits. The query has no code of its own.
9. **Both ends outside.** A gap can be too tight at one end and too wide at the other end. The word is then `refused`, as section 11.2 of
   `docs/design/registry.md` says. Section 11.1 said another thing, and it now gives this exception (finding E287).

## Alternatives considered

- **A second word in `CheckFits`.** Its word is for the drawing, and old projects and tests read it. A line with two words is not clear.
- **A probability.** The errors of one printer are not independent, and no data gives their spread.
- **A common error for a part with no process.** The word would then be for a part that nobody chose.
- **`depends` for a product with its two ends outside.** Some products would fit. But the range is not sure at either end, and the seller promises nothing better.

## Consequences

**Good:** the person sees which size decides, and how good it must be. The compare parameter shows if another way to make the part gives a better word.

**Bad:** with the sheet `desktop-print`, almost no gap is `good` before the person measures the printer. A height gap has no word before row B7.3.

**Next:** B7.3 counts the layers and the drop of a lip. B7.9 brings the measure. B7.10 marks the surfaces in the view. B15.3 brings the other ways to make a part.

## History

- 2026-12-25 · TASK-1221 · Accepted during the run (ADR-0289), after the review of another agent.
