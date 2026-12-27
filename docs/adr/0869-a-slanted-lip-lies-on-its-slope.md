---
id: 0869
title: The lip of a lid that slides can be slanted, so nothing hangs in the print
status: Accepted
topic: Geometry, checks, window
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0616', '0618', '0816']
amended-by: []
enforced-by: Design.Tests/Lids/SlopedLipTests.cs
notes: Row B8.4, TASK-1723. One added field, lipRise. No new command and no new code.
---

# ADR-0869 — The lip of a lid that slides can be slanted, so nothing hangs in the print

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The flat lip of ADR-0616 hangs in the air: 431.36 mm2 on the box 1. Nobody measured its drop, so its line is "not verified".

## Decision

1. `CutForLid` and `SetLid` get the field `lipRise`. Without it the lip is flat, so an old project opens with the same design. A rise of zero or
   less is refused, and a rise above the room is refused with `E-LID-NO-ROOM`.
2. The lip goes up by `lipRise` over the depth of the groove, and the ribs of the lid have the same slope. `lipThickness` is then the thickness of
   the lip at its free edge.
3. The gap goes along the height, from the lid on the floor up to the two slopes. The errors of the widths change it by the slope.
4. Each printed slope is a stair, so it is known to half a layer. A class of 0.08 mm layers gives the word, and the line names a better class.
5. The slopes push the arms away from their bumps. The hold counts this push for the lid and for the things in the box. `Bars/Catch.cs` does not change.
6. When nothing hangs, the line of the lip is absent. It never says "good".
7. The window offers « Mettre la lèvre en biais » on the line of the lip that hangs. Nothing changes without this tap. The free edge keeps 1.4 mm, the
   slope goes 0.1 mm higher than the groove is deep, and the room in height is 0.25 mm.
8. The joint of a slanted lid keeps the lid on its floor. The floor and the two ends of the ribs are contacts with the function "rest".

## Consequences

- With layers of 0.08 mm the gap is 0.181 to 0.479 with IT9, which is good. It is 0.074 to 0.586 with IT11, which depends.
- The box is 0.83 mm higher than with the flat lip.
- An agent that changes the size of a box without the window leaves the joint of the lid as it was. The check then refuses until the window
  changes a size. A lid that was open is closed after a change of size.
- Not taken: the slope as the first choice. A flat lip stays the choice of a new lid, and the box 1 does not change.
- A flat lid with a thing on its plate can give another reason than before. The word stays "not verified".
