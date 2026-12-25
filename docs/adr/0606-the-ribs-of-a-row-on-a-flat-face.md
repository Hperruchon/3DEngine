---
id: 0606
title: The ribs of a row on a flat face
status: Accepted
topic: Geometry, commands
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Core/Commands/RepeatShapeCommand.cs
  - Design.Core/Commands/RepeatShapeCommandHandler.cs
  - Design.Core/ShapeSteps/RepeatStep.cs
  - Design.Core/ShapeSteps/RaisedRibs.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Kernel/Brep.cs
  - Design.Kernel/KernelSolid.cs
  - Design.Tests/Repeat/RepeatShapeTests.cs
  - Design.Tests/Repeat/RepeatShapeJudgeTests.cs
enforced-by: Design.Tests/Repeat/RepeatShapeTests.cs
notes: Row B6.2, TASK-1209. It adds a command and changes no old project. No change of Design.Contracts.
---

# ADR-0606 — The ribs of a row on a flat face

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The function "Répéter" puts a row of ribs on a flat face, and the row follows the size of the body (`docs/design/sheets/nervures-fabrication.md`,
sections 6.3 to 6.5). `AddPattern` (ADR-0263) repeats whole bodies and reads no face. `RepeatLayout` (B6.1) gives the places on a face. The answers were
written before the code (`Design.Tests/Repeat/Cases/`).

## Decision

1. **The record.** `RepeatShape` (schema version 1) records the body, the face (`featureId`, `element`, `itemId`), `shape`, `section`, `width`, `height`,
   the direction, `mode`, `pitch`, `count`, `margin`, `marginLow`, `marginHigh` and `clearance`. It holds what the person typed, and no calculated place.
   So each apply, replay and rebuild makes the row again. The command consumes the body and makes one new body, as a `Hole` does (ADR-0198). An absent
   value means: `rectangle`, `spacing`, a margin of 0 at the ends of a rib, a clearance of one width. Later rows add fields that can be absent.
2. **The answer.** The command gives the new body, the count of the ribs, the real pitch and the real space. One rib has no pitch.
3. **The frame.** The face is one plane with the normal n. The direction goes on this plane exactly, and a rib goes along n x direction. Each axis is
   multiplied by the double nearest to 1 / its length, so each corner is an exact rational number. The axes of a turned body are rounded, so the edges of its
   face are not exactly square. A corner of a rib within 0.000001 mm of the border of the face goes on the border. No sliver stays there.
4. **The solid.** In the owned kernel, a rib is a prism from the face to its top. No part of it is inside the body. Its faces have the names
   `r<copy>/<piece>/` with `top`, `side-a`, `side-b`, `end-a` or `end-b`. The copies and the pieces start at 0. `side-a` is on the side where the
   row starts, and `end-a` is the low end. One union adds all the ribs.
5. **The face.** No such face gives `E-REPEAT-FACE-NOT-FOUND`. A curved face, and a name on two planes, give `E-REPEAT-FACE-CURVED`. The facets of a
   curve are curved, also when one facet is left.
6. **The values.** A size below 0.001 mm, a negative or infinite length, a direction square to the face, a pitch that is not larger than the width, a
   value that the mode needs and that is absent, and a value that the mode does not use give `E-REPEAT-VALUE-INVALID`. More than 1000 ribs give
   `E-REPEAT-TOO-MANY`, as in a pattern. A row or a face with no room gives `E-REPEAT-NO-ROOM` with its numbers.
7. **The backend.** Its tool is one mesh of separate prisms, and one union adds it. Each prism starts 1/8 of the height inside the body, so no face of
   the tool is on the face. The body must have this thickness behind each rib. A thinner wall, and an edge of the face sharper than a right angle with
   no margin, give `E-REPEAT-NOT-WHOLE`.
8. **The checks.** The step is accepted when each point is true, else the code is `E-REPEAT-NOT-WHOLE` with the numbers of the ribs and a place:
   1. the change of the volume is the sum of the volumes of the ribs above the face, calculated from their own corners;
   2. the top of each rib has its whole area, and the foot of no rib is open;
   3. no face of the body goes into a rib or touches its top.

   The numbers of the points 1 and 2 are fractions with no rounding. A difference of at most 0.000001 mm³ or mm² counts as zero. Point 3 reads doubles and
   leaves out the last 0.000001 mm at the sides of a rib, so a rib can end on a wall.
9. **The warning.** `W-REPEAT-CUT` names four groups of ribs apart: cut by an opening, left out by an opening, made shorter by a sloped edge, left out by a
   sloped edge.
10. **The rebuild.** A new size makes the row, the checks and the warning again. When a check fails, the body keeps its last solid and gets the fault of
    the rebuild with the reason (ADR-0245).

## Evidence for items 3, 7 and 8

- **The start of the tool.** Section 6.5 of the sheet starts the tool 1/8 of the height inside the body, for each engine. On a body that `Rotate` turned,
  the two exact sides of check 1 are then not equal: the ribs leave the body beside an edge that is not exactly square. With the start on the face
  they are equal as fractions (case REP-19).
- **The limit of 0.000001.** 60 random open boxes were turned, with ribs from wall to wall on the floor. With no limit, each one was refused, because
  a rounded wall leans by the last digit of a number. With the limit each one is accepted, and no two corners are at one place.
- **Point 3.** A bridge at 10.8 above a face at 10 misses a rib of 0.8 by the rounding of 10.8. The points 1 and 2 see nothing, and the top of the rib
  touches the bridge.
- **The speed.** The time of the whole command on a PC with Windows, the median of five runs of a Release build: 22 ribs in 57 ms, and 60 ribs in 70 ms. On a turned
  body: 79 ms and 200 ms. One run with 200 ribs takes 0.2 s, and one run with 1000 ribs takes 1.1 s. So the general union is fast enough, and the strips
  of section 6.8 are not built. No phone was measured.

## Alternatives considered

- **Build the strips and the sides directly** (section 6.8). It is a second way to make a shape, for a time that nobody sees.
- **Record the places of the ribs.** The row would not follow the size.
- **Use an `AddPattern` of one rib and a union.** The ribs do not follow the face, and they do not stop before an opening.
- **Cut a rib where a bridge or a wall is in its way.** The person asks for ribs of one height, so the row is refused with the numbers of the ribs.
- **Start the tool of the backend on the face.** Two engines would then decide in different ways which side of a common face stays.

## Consequences

**Good:** the row follows the face. Each rib is whole, or the step is refused with the place. An old project does not change.

**Bad:** a version of the app before this row refuses a file that holds `RepeatShape`. A wall thinner than 1/8 of the height of the ribs is refused. A body
with a round hole gives the volume of its facets after the ribs, as after a chamfer (ADR-0301).

## History

- 2026-12-25 · TASK-1209 · Written.
