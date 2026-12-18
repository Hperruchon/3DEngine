---
id: 0266
title: A drag of the arrow of a selected face changes the size of its box or cylinder, or the distance of its extrude
status: Accepted
topic: Window
date: 2026-12-18
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - 3DEngine.App/FaceDrag.cs
  - 3DEngine.App/BodyActions.cs
  - 3DEngine.App/NativeThreeDEngine.cs
  - 3DEngine.App/Ui/PanelAction.cs
  - 3DEngine.App/Ui/DesktopUi.Overlay.cs
  - 3DEngine.Core/Input/Intents.cs
  - 3DEngine.ImageTests/FaceDragTests.cs
enforced-by: 3DEngine.ImageTests/FaceDragTests.cs
notes: Row R29, TASK-0582. ADR-0157 item 15 asks for the drag of a face. The session took the recommended option of each choice in the loop of the owner of 2026-12-18.
---

# ADR-0266 — A drag of the arrow of a selected face changes the size of its box or cylinder, or the distance of its extrude

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0157 item 15 asks for the drag of a face as a change of the value that owns the face: the distance of an extrude or the size
of a primitive. P12 (ADR-0245) gives `SetBoxSize` and `SetCylinderSize`, and the window already sends `SetExtrudeDistance`. The
window has the translate gizmo (ADR-0038) and the turn handle (ADR-0199), which drag through the intents of the gizmo. No field
of `Engine.Contracts` changes, and no command is new.

## Decision

1. **The target.** A selected face has a target when one value owns it: each of the six faces of a box (`sizeX`, `sizeY` or
   `sizeZ`), the faces `+z` and `-z` of a cylinder (`height`), and the face `end` of the selected extrude (`distance`). The side
   of a cylinder is curved, and the start of an extrude is on its sketch, so they have no target. The window reads the kind and
   the values from `GetFeatures` and the distance from `GetBodyInfo`, and keeps the target with the geometry key of the body.
2. **The arrow and the drag.** The target shows an arrow of 70 points from the point of the face along its normal, with a knob,
   in the colour of a selected item. A press within 14 points of the knob or 8 points of the line takes it; the arrow wins over
   each other handle. A normal within about 18 degrees of the line of sight gives no arrow, because a drag along it is not exact.
   A drag moves the outline of the face along the normal by the part of the move along the arrow, and the text beside the knob
   gives the new value. The window computes the shift with `+`, `-`, `*` and `/` only.
3. **The commands.** The end of the drag sends the change of the value. A box and a cylinder are about their centre, so the
   window also sends a `PlaceBody` of the body by half of the shift along the normal, in one group, which is one step of Undo.
   Then the opposite face stays. It does so only when the body is the primitive or a chain of `Translate` and `Rotate` of it, and
   no tight joint holds it. Else the size changes about the centre and nothing moves: a move of the result of a boolean moves its
   other operands too, and the joint places a held body. An extrude grows from its sketch, so its start face stays with no move.
   A shift of zero, a cancel and a value of zero or less send nothing; the last gives a line in the status line.

## Alternatives considered

- **A change about the centre in each case.** It is simple, but the face that the person holds moves by half of the drag only,
  and the opposite face moves too. The person expects the face under the pointer to follow the pointer.
- **A new command that changes a size and keeps one face.** It is exact for each body, but it is a new command and a new record
  of the log. `PlaceBody` in one group gives the same result for the common case with no change of `Engine.Contracts`.
- **A drag of the face itself, with no arrow.** A press on a face selects it, and a drag of the body moves the body (ADR-0240).
  An arrow keeps the two gestures apart.

## Consequences

**Good:** a size changes by a drag, with the value in view, and Undo takes it back in one step.

**Bad:**
- The face of a box in the result of a boolean changes about the centre of the box, so the opposite face moves too.
- The radius of a cylinder has no drag.

## History

- 2026-12-18 · TASK-0582 · Accepted.
