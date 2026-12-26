---
id: 0314
title: The change of a hollow
status: Accepted
topic: Geometry, commands
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0607', '0609']
amended-by: []
enforced-by: Design.Tests/Hollow/HollowBodyTests.cs
notes: Row B4.4, TASK-0690. It adds a command and changes no old project. No change of Design.Contracts.
---

# ADR-0314 — The change of a hollow

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`HollowBody` (ADR-0607) records a wall, the open faces and the part that stays. No command changed them after the step. The card of « Vider » needs this change,
and it also shows the three inside sizes. The answers were written before the code (`Design.Tests/Hollow/Cases/hollow.json`, list `changes`).

## Decision

1. **The command.** `SetHollow` (schema version 1) records `hollowId`, `thickness`, `openFaces` and `keep`, which is the whole new state, as `SetRound` does. The state obeys
   each law of `HollowBody` on the body before the step. An impossible state is refused with the code of `HollowBody`, and the step keeps its state. The later steps then run
   again as in ADR-0609, item 5.
2. **The query.** `GetFeatures` gives `thickness` in `values`, and `openFaces` and `keep` in `choices`.
3. **A new `keep`.** The faces of the body keep their names, but they go to the other side of the wall (ADR-0607, item 3). A round on an outer edge would become a round on an
   inner edge with no word. So `E-FEATURE-NOT-REMOVABLE` refuses a new `keep` when a reader names a face of the hollow or of its body. A reader is a later step, a mirrored copy,
   a joint, a screw, a fit, a requirement, or a plane or a reference of a sketch that comes after the hollow. The cut of a lid reads `keep` itself, so it follows.
4. **A face that leaves, or a side that opens or closes.** A reader of a face that the new state takes out stops the change, with the rule of ADR-0609, item 4. A side that opens keeps its
   name on the rim only. So a reader of that side stops the change too, in the two directions: a hole there would cut nothing. The centre of the rim of
   another side moves then, as after a new size, and a joint on it follows. An edge of the side stays, so a round or a chamfer runs again.
5. **An inside size.** The command holds no inside size, because the size of the first body gives it. The window sends `SetBoxSize` and `SetHollow` with `keep` = `inside` in one
   undo unit. So the typed number is the recorded number, and no sum is saved.

## Alternatives considered

- **Three inside sizes in the record.** Two commands then hold one size, and they can disagree.
- **Change the names in the later steps when `keep` changes.** The log would hold another edge than the one that the person touched.
- **A removal and a new `HollowBody`.** The hollow then goes to the end of the history, after the rounds, and most rounds stop it.

## Consequences

**Good:** the wall, the open sides and « du dedans » or « du dehors » change at any time. An old project opens with the same design, because no old file holds the command.

**Bad:** with a round on the hollow, the person cannot change `keep` before the round goes. No command removes a plane, so a plane on the hollow keeps `keep`. A hole of an
independent copy stops the change of the source too. A version of the app before this row refuses a file that holds `SetHollow`.

## History

- 2026-12-26 · TASK-0690 · Written.
