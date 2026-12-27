---
id: 0864
title: A clip is a lid that is put on, with two arms that bend
status: Accepted
topic: Geometry, checks, window
date: 2026-12-27
supersedes: []
superseded-by: []
amends: [0318]
amended-by: []
enforced-by: Design.Tests/Lids/ClipTests.cs
notes: Row B5.10, TASK-1715. A new value of the field kind. No new field and no new code.
---

# ADR-0864 — A clip is a lid that is put on, with two arms that bend

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The lid of ADR-0318 has no catch with a shape. The law `Clip` of `Catch.cs` had no user. R-0701 says that a tooth on the arm has no law.

## Decision

1. The kind `clip` of `CutForLid` and `SetLid` is the lid of ADR-0318 with two equal clips, in the middle of two opposite sides.
2. The arm is a loop: two legs, a window and a bar at the end. The bump is on the wall of the box, with two slopes of 45 degrees. So the arm stays a plain bar, and the law holds.
3. The sizes are fields that `CutForLid` has already. An old project does not change.
4. The low force is the force of one clip. The high force is the force of two clips. The play goes to the two sides, so each clip has one half of it.
5. The answer, the card and the texts are the ones of the catch that slides. A lid that goes straight up has no slider of the tilt.
6. An arm that bends across the printed layers is "not verified". A value with no measure is never "good".
7. The window gives fixed sizes: 34 x 10 x 2 mm with an undercut of 0.8 mm. A box that is too small gets a sentence with the sizes that it needs.
8. The kind `rim` with `catch` = `arms` stays a word. An old project keeps its answer.

## Consequences

- The lid of the window opens with 0.1 to 10.8 N and closes with 0 to 12.1 N in solid PLA. The stretch is at most 0.399 % of 0.464 %.
- The drawn clip 10 x 2.4 x 10 with an undercut of 2.0 is refused, because it needs 69 N or more. Its line "breaks" says "depends": the errors of
  the print can make the undercut smaller. With exact sizes the law says that it breaks (STR-15).
- Not taken: arms that become shorter in a small box, because a shorter arm breaks sooner.
