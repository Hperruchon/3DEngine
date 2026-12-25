---
id: 0241
title: A drag of a held body along its free motions
status: Amended
topic: Assembly, window
date: 2026-12-14
supersedes: []
superseded-by: []
amends: ['0026', '0038', '0199', '0240']
amended-by: ['0309']
affects:
  - Client.Core/Input/Intents.cs
  - Client.App/JointGizmo.cs
  - Client.App/TurnHandle.cs
  - Client.App/SessionScreen.cs
  - Client.App.Tests/JointGizmoTests.cs
  - Client.Core.Tests/IntentParityTests.cs
enforced-by: Client.App.Tests/JointGizmoTests.cs
notes: R38b2. The owner chose "Drag the body itself" and "Selected body only" on 2026-12-14 (ADR-0240, "Context").
---

# ADR-0241 — A drag of a held body along its free motions

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-14 the owner said "Start R38b" and chose two ways to move a body that a joint holds: the gizmo with locked axes and the
drag of the body itself (ADR-0240, "Context"). The owner also chose "Selected body only": a press on a held body that is selected
moves it, and each other press orbits. The owner split the row into two tasks. R38b1 (ADR-0240) gives the gizmo, the drag of its
free arrows and squares, and the ring of a turn. On 2026-12-14 the owner said "Start R38b2". This decision is the drag of the body.

The intent layer already gives a drag of a handle: a press on a handle that moves beyond the slop gives `GizmoStartIntent`, and a
press that does not move stays a tap or a click (ADR-0038 item 5). So the body can be a handle of the hit test.

## Decision

1. **The press on the body (amends ADR-0026 item 3 and ADR-0038 item 5).** The hit test of the window gives the handle
   `GizmoHandle.Body` for a press on the selected body that a joint holds, when the joint gizmo of ADR-0240 shows on it and:
   - the joint that holds it has a free move (`GetFreeMotions`), or
   - the joint is a pivot, which has its ring.
   The body is under the press when the nearest visible body that the ray of the press hits is that body (`Picker.Nearest`). A
   free arrow, a free square and the ring of a turn come before the body, so a press on them keeps their handle. A press on
   another body, on empty space, or on a body whose joint has no free move and is not a pivot takes no handle, so a drag of one
   finger or of the left button orbits as before. A press on the body that does not move beyond the slop is a tap or a click, so
   it selects as before. The mouse, a finger and a pen give the same intents.
2. **The drag of the body (amends ADR-0199 item 3 and ADR-0240 items 1 and 4).** A press on the body takes the free square when
   the joint has two free moves, and the free arrow when it has one: a planar joint moves in its face, and a slider along its
   normal. The projection goes through the point of the body under the press, not through the origin of the gizmo, so that point
   follows the pointer. Each other rule of ADR-0240 item 4 applies: a whole tenth of the unit, the limits of a slider, the preview
   of the subtree, the value beside the gizmo, the free handle in yellow, and one `SetJointValue` at the end. A press on the body
   of a pivot turns it as the ring does (ADR-0199 item 4). A planar joint whose turn is free keeps its ring for the turn, because
   its body moves in its face.
3. **Out of scope.** A drag of a body that is not selected, and a drag along a free motion of a joint higher in the tree.

## Consequences

- A person moves a slider, a planar joint and a pivot by the body itself, with the mouse or a finger, after one tap to select it.
- A drag that starts on the selected held body no longer orbits. A drag beside it, or on another body, orbits.
- The choices of the press are functions of `JointGizmo` that a test drives (finding V246); the host keeps one call for each.

## Alternatives considered

- **A press on any held body.** The owner chose "Selected body only", so an orbit that starts on a body stays an orbit.
- **The projection through the origin of the gizmo.** With perspective, the point under the pointer then slides off the pointer
  when the press is far from the origin.
- **The turn of a planar joint by a drag of its body.** The body has two free moves, so a drag cannot say which motion it is.

## History

- 2026-12-14 · TASK-0554 · Accepted.
- 2026-12-25 · TASK-0673 · ADR-0309 item 5 amends item 2: the active handle is cyan and not yellow. With "Arrêter au contact", a pull by hand of a pivot stops.
