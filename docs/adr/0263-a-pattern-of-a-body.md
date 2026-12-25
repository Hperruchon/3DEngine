---
id: 0263
title: A linear, a grid and a radial pattern of a body give instances of the body in one step
status: Accepted
topic: Assembly
date: 2026-12-18
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Core/Commands/AddPatternCommand.cs
  - Design.Core/Commands/AddPatternCommandHandler.cs
  - Design.Core/Commands/PatternSteps.cs
  - Design.Core/Features/FeatureList.cs
  - Design.Core/Features/KernelProjection.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Tests/Commands/PatternTests.cs
  - Design.Tests/Persistence/DocumentFileTests.cs
  - Design.Core/ShapeSteps/**
enforced-by: Design.Tests/Commands/PatternTests.cs
notes: Row K21, TASK-0579. The session took the recommended option of each choice in the loop of the owner of 2026-12-18.
---

# ADR-0263 — A linear, a grid and a radial pattern of a body give instances of the body in one step

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K21 asks for a linear and a grid pattern of a body, and a radial pattern that records a quaternion for each copy, as
`Rotate` does. With P20 each copy is an instance. P20a (ADR-0262) gives the instance: a body with the shape of its source at
its own placement, which follows each change of that shape. The owner ordered on 2026-12-18 that the session works the list
alone and takes the recommended option of each design choice. No field of `Design.Contracts` changes here.

## Decision

1. **The command.** `AddPattern` takes a live body, a kind (`linear`, `grid` or `radial`) and the count of places along the first
   direction, the source included. Each copy is an instance of the source (ADR-0262 item 1), so one Undo removes the pattern and
   an edit of the source changes each copy. A pattern of an instance gives instances of the source of that instance, around the
   place of the instance. The output `bodyIds` names the copies in their order.
2. **The values.** A linear pattern takes the step `dx`, `dy`, `dz`. A grid pattern also takes `count2` places along the step
   `ex`, `ey`, `ez`. A radial pattern takes the quaternion `qw`, `qx`, `qy`, `qz` of one step and the centre `cx`, `cy`, `cz`.
   The counts give from 1 to 1000 copies besides the source. A value that is not finite, a value that the kind needs and that
   is absent, a kind that is not known, and a quaternion with no turn give `E-GEOM-INVALID-PARAM`.
3. **The places.** Copy k of a linear pattern is at the placement of the source moved by k steps. Copy (i, j) of a grid pattern
   is moved by i first steps and j second steps, with i first, and the source (0, 0) is not a copy. Copy k of a radial pattern
   is the placement of the source turned k times about the centre: the turn of copy k is the product of the step, with the
   length 1, k times, and of the turn of the source. So each copy records its own quaternion in its placement, and the log holds
   the numbers of one step and no angle (determinism rule 2). The client computes the cosine and the sine of the half angle.
   `PatternSteps` gives the identifier and the placement of each copy from the command and the placement of the source at its
   step, with `+ - * /` and `sqrt` only. The handler and the feature graph read the same function, so the record of a copy and
   the placement that the owned kernel applies are equal.

## Alternatives considered

- **A quaternion for each copy in the command.** A command field holds one number, so a list needs a text of numbers. One step
  and its powers give each copy its quaternion with no list.
- **A pattern record in the Document, with a later edit of the count.** That is a new shape of `Design.Contracts`, and no row
  asks for it yet. A later row can add it: the copies keep their identifiers.
- **A copy with a shape of its own.** That is row P20b.
- **The count of copies, with no source.** CAD programs count the places with the source, and a grid then has `count` by
  `count2` places.

## Consequences

**Good:** a row of shelves, the holes of a plate and the legs of a table are one command, and one edit changes each copy.

**Bad:**
- A copy has the limits of an instance: only `PlaceBody` moves it (ADR-0262 item 3).
- A radial pattern of many steps adds the rounding of each product; a step of length 1 keeps the copies near the circle.

## History

- 2026-12-18 · TASK-0579 · Accepted.
- 2026-12-25 · TASK-1203 · The code of the steps is in `Design.Core/ShapeSteps/` (ADR-0602), so `affects` names it. No item changes.
- 2026-12-25 · TASK-1219 · ADR-0606 gives `RepeatShape` and `SetRepeat` for a shape on a face. `AddPattern` stays as it is: a repeat of whole bodies.
