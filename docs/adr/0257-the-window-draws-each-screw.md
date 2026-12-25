---
id: 0257
title: The window draws each screw as lines of two cylinders over the view, with the marks of the constraints
status: Accepted
topic: Desktop, assembly
date: 2026-12-18
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Client.App/ScrewMarks.cs
  - Client.App/Window/AssemblyMarks.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/SessionScreen.cs
  - Client.App.Tests/ScrewMarksTests.cs
  - Client.App.Tests/AssemblyMarksTests.cs
enforced-by: Client.App.Tests/ScrewMarksTests.cs
notes: Row R51, TASK-0573. Q5 A of the owner of 2026-12-18 (ADR-0255 item 6). The session took the recommended option of each choice in the loop of the owner of 2026-12-18.
---

# ADR-0257 — The window draws each screw as lines of two cylinders over the view, with the marks of the constraints

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner chose on 2026-12-18 that a screw is data with no body, and that the window draws it (Q5 A, ADR-0255 item 6). Row R51
holds the drawing. `GetScrews` gives each screw with its frame, the nominal diameter, the length and the head of its table.

## Decision

1. **The lines.** The window draws each screw with a frame as two parts, each two circles of 24 straight lines and four lines along
   the axis: the shank, of the nominal diameter, from the start of the shank to the tip; and the head, a cylinder of dk and k
   above the seat, or a cone from dk at the seat to d at k under it for ISO 10642. A screw with no place has no lines. The lines
   go over the view in the ink of the marks of the constraints, with a casing, as the outlines of ADR-0232 item 4.
2. **The switch.** The switch "Constraints" of the views net shows and hides the lines with the marks of the constraints, because
   both are marks of the assembly.
3. **The read.** The host reads `GetScrews` off the frame thread, one time for each count of the shapes and of the log, and keeps
   the last result while a new read runs. The lines are presentation (ADR-0007): they read the query and send nothing. The angles
   of the circles use the sine and the cosine, which the determinism rules permit outside the log.

## Alternatives considered

- **A mesh of each screw in the renderer.** It needs a new kind of shape in `Client.Core` for data with no body, and a screw
  then hides the faces behind it. Lines show the screw and the hole together.
- **A switch of its own.** One more cell in the views net for a small set of lines.
- **A thread drawn as a helix.** More lines with no new information for a check.

## Consequences

**Good:** the person sees each screw in place, and a screw follows its body.

**Bad:**
- The lines have no depth test: a screw behind a body shows through it.
- The session did not look at a running window; the tests check the lines and the frame of the interface.

## History

- 2026-12-18 · TASK-0573 · Accepted.
- 2026-12-25 · TASK-1604 · The drawing of the lines moves to the piece `Client.App/Window/AssemblyMarks.cs` (ADR-0802). The decision does not change.
