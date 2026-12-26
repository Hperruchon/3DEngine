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
  - Design.Core/Commands/SetRepeatCommand.cs
  - Design.Core/Commands/SetRepeatCommandHandler.cs
  - Design.Core/Queries/GetFeaturesQuery.cs
  - Design.Core/Queries/GetFeaturesQueryHandler.cs
  - Design.Core/ShapeSteps/RepeatStep.cs
  - Design.Core/ShapeSteps/ShapeStep.cs
  - Design.Core/ShapeSteps/RaisedRibs.cs
  - Design.Core/ShapeSteps/ShapeStepList.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Kernel/Brep.cs
  - Design.Kernel/Geometry.cs
  - Design.Kernel/KernelSolid.cs
  - Design.Tests/Repeat/RepeatShapeTests.cs
  - Design.Tests/Repeat/RepeatShapeJudgeTests.cs
  - Design.Tests/Repeat/SetRepeatTests.cs
enforced-by: Design.Tests/Repeat/RepeatShapeTests.cs
notes: Rows B6.2 (TASK-1209) and B6.3 (TASK-1219). It adds two commands and changes no old project. No change of Design.Contracts.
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
   multiplied by the double nearest to 1 / its length, so each corner is an exact rational number. The axes of a turned body are rounded, so its walls are
   not exactly square to its face. For this reason, a side or a top of a rib that is within 0.000001 mm of a plane of the body is exactly on that plane. The
   upright plane through each edge of the face counts too. Each corner of a rib is the exact common point of three planes. So a rib and its wall have no slit
   between them, and two rows that meet at an edge of the body have the same corners.
4. **The solid.** In the owned kernel, a rib is a prism from the face to its top. No part of it is inside the body. Its faces have the names
   `r<copy>/<piece>/` with `top`, `side-a`, `side-b`, `end-a` or `end-b`. The copies and the pieces start at 0. `side-a` is on the side where the
   row starts, and `end-a` is the low end. One union adds all the ribs.
5. **The face.** No such face gives `E-REPEAT-FACE-NOT-FOUND`. A curved face, and a name on two planes, give `E-REPEAT-FACE-CURVED`. The facets of a
   curve are curved, also when one facet is left.
6. **The values.** A size below 0.001 mm, a negative or infinite length, a direction square to the face, a pitch that is not larger than the width, a
   value that the mode needs and that is absent, and a value that the mode does not use give `E-REPEAT-VALUE-INVALID`. More than 1000 ribs give
   `E-REPEAT-TOO-MANY`, as in a pattern. A row or a face with no room gives `E-REPEAT-NO-ROOM` with its numbers.
7. **The backend.** Its tool is one mesh of separate prisms, and one union adds it. Each prism starts inside the body, by 1/8 of the height and at most
   0.1 mm. So no face of the tool is on the face. The body must be thicker than this length behind each rib. A thinner wall, and an edge of the face sharper
   than a right angle with no margin, give `E-REPEAT-NOT-WHOLE`. A side of a rib that lies on a wall goes into the wall by the same length, when no other
   face of the body is there.
8. **The checks.** The step is accepted when each point is true, else the code is `E-REPEAT-NOT-WHOLE` with the numbers of the ribs and a place:
   1. the change of the volume is the sum of the volumes of the ribs above the face, calculated from their own corners;
   2. the top of each rib has its whole area, and the foot of no rib is open;
   3. no face of the body goes into a rib or touches its top;
   4. a rib that touches a wall has a common surface with it. A square rib end at a sloped or round wall touches it with one edge only. No STEP file can hold
      such a solid. The message asks for a margin or a clearance.

   The numbers of the points 1 and 2 are fractions with no rounding, and they are equal exactly. The points 3 and 4 count a length of 0.000001 mm as zero, so
   a rib can end on a wall. Point 4 does not read the first 0.001 mm above the face, or
   a third of the height when this is less, because a wall that leans away from a rib starts at its foot.
9. **The warning.** `W-REPEAT-CUT` names four groups of ribs apart: cut by an opening, left out by an opening, made shorter by a sloped edge, left out by a
   sloped edge.
10. **The rebuild.** A new size makes the row, the checks and the warning again. When a check fails, the body keeps its last solid and gets the fault of
    the rebuild with the reason (ADR-0245).
11. **The change.** `SetRepeat` (schema version 1) records `repeatId` and the whole new row: each value of item 1 without the body and the face. An
    absent value is absent in the new row too. The row stays on its face. The engine makes the new row on the body before the step, with the laws and the
    codes of items 5 to 8. So a row that cannot be is refused, and the step keeps its values. When the owned kernel cannot build the body before the step,
    the code is `E-GEOM-FACES-FAILED`.
    - **A reader of a face.** A joint, a screw, a fit or a requirement can name a face that the new row takes out: a face of a rib that leaves, or a face of
      the body that the ribs then cover. The command is refused with `E-FEATURE-NOT-REMOVABLE` and the reader. When the present row has a fault, nobody
      knows which faces it has. Each face of the row or of the body that is not in the new row then counts. A reader on a `MakeIndependent` body of the
      row counts too, as in ADR-0609 item 4.
    - **A later step (amended by TASK-1231).** A later step can also lose a face because of the change: the top of a rib of a second row is an example.
      The command is then refused too, with the same code and the reader. The rebuild of each edited step compares the faces, so each command that changes a
      step has this rule: a size, a sketch, a distance, a row, a chamfer, a round, a lid, a mirror and `RemoveFeature`. A later step that fails
      keeps its last solid, so it loses no face. The open of an old project refuses nothing.
    - **The rebuild.** The step and the later steps run again, as after `SetBoxSize` (ADR-0245 items 3 and 5). A later step that cannot follow keeps the last
      solid and gets the fault `W-FEATURE-REBUILD-FAILED`. A row on the top of a rib that left is an example. A name `r<copy>/<piece>/` counts from the
      start of the row, so a later step follows the rib with the same number.
    - **The identifiers.** `E-REPEAT-NOT-FOUND` names no row in effect, and `E-REPEAT-ID-IN-USE` is a command sent again.
12. **The values and the removal.** `GetFeatures` gives the numbers in effect in `values`, and `shape`, `section` and `mode` in `choices`, with the names of
    the parameters of `SetRepeat`. A value that the row does not have is not there. `RemoveFeature` takes out a row (ADR-0609). A second row then runs again
    on the free face, so it takes the free place.

## Evidence for items 3, 7 and 8

- **The start of the tool.** Section 6.5 of the sheet starts the tool 1/8 of the height inside the body, for each engine. On a body that `Rotate` turned,
  the two exact sides of check 1 are then not equal: the ribs leave the body beside an edge that is not exactly square. With the start on the face
  they are equal as fractions (case REP-19).
- **The planes of the body.** 40 random open boxes were turned, with ribs from wall to wall on the floor. When a rib has its own planes, each box has a slit of
  1e-17 mm between a rib and its wall. A limit on the difference of the volume hides this fault. With the planes of the body, no box has a slit, in the
  kernel or in the triangles, and the two sides of check 1 are equal as fractions.
- **Point 4.** A row in a round cup, a row at 45 degrees in a tray and a rib beside the corner of a block were accepted with the points 1 to 3 only. The export
  of the STEP file then refused the whole document.
- **Point 3.** A bridge at 10.8 above a face at 10 misses a rib of 0.8 by the rounding of 10.8. The points 1 and 2 see nothing, and the top of the rib
  touches the bridge.
- **The speed.** The time of the whole command on a PC with Windows, the median of five runs of a Release build: 22 ribs in 57 ms, and 60 ribs in 70 ms. On a turned
  body: 79 ms and 200 ms. One run with 200 ribs takes 0.2 s, and one run with 1000 ribs takes 1.1 s. So the general union is fast enough, and the strips
  of section 6.8 are not built. These bodies have no hole. A plate with ten round holes has 10,000 faces in the kernel: 23 ribs take 3 s and 60 ribs take 5 s, one run
  each. The union and the exact volume of check 1 take most of this time. No phone was measured.
- **A false refusal stays.** Two blocks can make one wall whose two faces differ by 1e-15 mm. A rib that ends there can be refused: 2 of 15 such bodies were. A wall
  that leans by 0.00001 to 0.001 mm over 5 mm is refused also. The refusal is careful: no bad rib is accepted.

## Alternatives considered

- **Build the strips and the sides directly** (section 6.8). It is a second way to make a shape, for a time that nobody sees.
- **Record the places of the ribs.** The row would not follow the size.
- **Use an `AddPattern` of one rib and a union.** The ribs do not follow the face, and they do not stop before an opening.
- **Let the end of a rib follow a sloped or round wall.** The rib is then not the prism of the sheet, and its volume has no simple formula. The person can
  ask for it later, and the command can then have one more value.
- **Cut a rib where a bridge or a wall is in its way.** The person asks for ribs of one height, so the row is refused with the numbers of the ribs.
- **Record only the values that change.** An absent value would then have two meanings: "no change" and "the usual value".
- **Let `SetRepeat` move the row to another face.** Remove the row and make a new one: the names of the ribs have no meaning on another face.
- **Accept a change that leaves a joint with no face.** The joint would lose its place with no word.
- **Start the tool of the backend on the face.** Two engines would then decide in different ways which side of a common face stays.

## Consequences

**Good:** the row follows the face. Each rib is whole, or the step is refused with the place. An old project does not change.

**Bad:** a version of the app before these rows refuses a file that holds `RepeatShape` or `SetRepeat`. `SetRepeat` makes the row two times, once for the laws and once
for the rebuild. In a Release build on the PC, 60 ribs take 0.18 s for the first command and 0.28 s for the change. A row inside a round or sloped
wall needs a margin at the ends of its ribs. A wall thinner than the hidden length of item 7 is refused. A body with a round hole gives the volume of its facets after the ribs, as after a chamfer (ADR-0301).

## History

- 2026-12-25 · TASK-1209 · Written.
- 2026-12-25 · TASK-1219 · Items 11 and 12: the change of a row, its values and its removal (row B6.3).
- 2026-12-26 · TASK-1231 · Item 11: a face of a later step stops the change too (P0.512).
