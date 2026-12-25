---
id: 0264
title: A query checks that a cylinder of a tool on the axis of a screw is free of each body
status: Amended
topic: Assembly
date: 2026-12-18
supersedes: []
superseded-by: []
amends: []
amended-by: ['0401', '0305']
affects:
  - Design.Core/Queries/AxisCylinder.cs
  - Design.Core/Queries/CheckToolAccessQuery.cs
  - Design.Core/Queries/CheckToolAccessQueryHandler.cs
  - Design.Core/Queries/CheckPosesQueryHandler.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Tests/Hosting/DocumentWriteGateTests.cs
  - Design.Tests/Queries/CheckToolAccessTests.cs
enforced-by: Design.Tests/Queries/CheckToolAccessTests.cs
notes: Row K20, TASK-0580. The session took the recommended option of each choice in the loop of the owner of 2026-12-18.
---

# ADR-0264 — A query checks that a cylinder of a tool on the axis of a screw is free of each body

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K20 asks for a query that checks that a cylinder on the axis of a screw is free at a stated state of the assembly
(ADR-0157 item 14). K18 (ADR-0256) gives the place of a screw and the check of its holes. The owner ordered on 2026-12-18 that
the session works the list alone and takes the recommended option of each design choice. No field of `Design.Contracts` changes.

## Decision

1. **The query (amended by ADR-0305 item 4).** `CheckToolAccess` takes a screw, the diameter of the tool and its length, in mm. The cylinder of the tool is on
   the axis of the screw. It starts at the top of the head and goes away from the seat; the top of a countersunk head is the
   seat. The outcome is `pass` when no body is in the cylinder and `fail` when a body is in it. A screw with no place
   now gives `undecided` and a fault, as `CheckScrews` does. So does a body that the check cannot read (ADR-0401 item 2). A screw that is not in the Document gives `E-SCREW-NOT-FOUND`. A
   diameter or a length that is not above 0 or not finite gives `E-GEOM-INVALID-PARAM`.
2. **The obstacles (amended by ADR-0305 item 4).** A body is in the cylinder when a convex piece of its solid comes into it by more than 1e-6 mm. The query
   clips each piece between the two ends of the cylinder and takes the point of the clipped piece nearest to the axis: a vertex,
   a point of an edge, or the crossing of the axis with the plane of the piece. The result gives each body in the cylinder with
   the distance from the top of the head to its nearest material in the cylinder, in the order of that distance. The query
   uses doubles with `+ - * /` and `sqrt` only, and writes nothing to the log.
3. **The state.** The parameter `pose` gives the state of the assembly to check: one pose in the form of `CheckPoses`
   (ADR-0215 item 1), with the same checks of each value. The query places the bodies of the pose in memory, as `CheckPoses`
   does, and a pose that moves the body of the screw moves its axis with it. With no pose the query reads the Document as it
   is. A text with more than one pose gives `E-CHECK-POSE-INVALID`.

## Alternatives considered

- **Lines along the axis at samples of the radius.** A thin edge between two lines escapes the check. The clipped piece gives
  the nearest point with no sample.
- **The tool from the bottom of the hole.** The tool turns the head, so the room above the head is the question.
- **The state of the Document only.** The client would change the joints with commands to ask, and the log would grow with
  each question. `CheckPoses` already places a pose in memory, and the query reads the same function.
- **A list of poses.** One question per pose is enough for a tool; a client asks again for the next state.
- **The exact numbers of the kernel.** The tolerance of the touch makes a rounding of the double far smaller than the result
  needs, and the query writes nothing to the log.

## Consequences

**Good:** the agent can check that a key reaches each screw of the bookcase before it proposes the assembly.

**Bad:**
- A tool with a wide grip, such as a screwdriver handle, is one cylinder of its largest diameter.
- A body that the tool meets before the head, such as a body in the counterbore, gives a distance from the top of the head.

## History

- 2026-12-18 · TASK-0580 · Accepted.
- 2026-12-25 · TASK-0807 · ADR-0401 amends item 1: a body that the check cannot read gives `undecided`.
- 2026-12-25 · TASK-0667 · ADR-0305 amends items 1 and 2: material on the axis blocks the tool, and a tool needs a straight way to its place.
