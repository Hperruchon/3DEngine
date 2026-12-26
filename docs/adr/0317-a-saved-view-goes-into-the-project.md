---
id: 0317
title: A saved view goes into the project with its light, and the camera in hand stays out
status: Amended
topic: Clients, rendering
date: 2026-12-26
supersedes: []
superseded-by: []
amends: [0009, 0023]
amended-by: [0852]
enforced-by: Design.Tests/View/SavedViewCommandTests.cs
notes: Row B7.13, TASK-0695.
---

# ADR-0317 — A saved view goes into the project with its light, and the camera in hand stays out

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

No camera entered the design (ADR-0009, ADR-0023 item 2). The owner gave the go of 2026-12-24 for a tool that keeps a view. The picture and the instructions of a later row must show the same view again.

## Decision

1. **The record.** `SavedViewRecord` holds a name, an eye, a target, an up direction, a lens or a height, and a light. A place is in millimetres. A direction is three numbers, never an angle. The three events are `saved-view.created`, `.changed` and `.removed`. The saved files only gain information: an old project has no view and opens with the same design.
2. **The commands.** `AddSavedView`, `SetSavedView` and `RemoveSavedView` change the views, with one undo each. `GetSavedViews` reads them. The window and the agent use the same ones.
3. **The refusals.** `E-SAVEDVIEW-INVALID` refuses these values: a place farther than 1,000,000 mm; an eye nearer than 1 mm to its target; a lens outside 10 to 500 mm; a lens with a height, or none of the two; a height outside 1 to 1,000,000 mm; a view that leans; a light whose height is less than a tenth of its length; an up or a light direction shorter than 0.001; a force or a shadow outside 0 to 1; a change that changes nothing.
4. **The camera.** The lens is in millimetres for a film whose short side is 24 mm. The short side of the picture decides, so a lens is the same on a computer and on an upright phone. With no perspective, the height is what the short side shows at the target.
5. **The light.** A view holds the direction, the force and the softness of the shadow. The three ready lights are values of the window. The light in hand is not in the project.
6. **What the window does.** « Garder » sends the command, then puts the camera at the saved values. Thus the kept picture and the shown picture come from the same numbers.
7. **No calculation reads a view.** A test reads the source of each `Design.*` project and permits only the files of this record.

ADR-0852 adds `FollowsBodyId`, an optional field that changes no saved project.

## Alternatives considered

- **Keep the views in the settings of the app.** They do not go with the project to the phone or to another person.
- **An angle for the lens and for the sun.** An angle needs a sine to be used, and the saved files hold no angle that places a thing (`CLAUDE.md`, determinism rule 2).
- **Let the longer side of the picture decide.** The same lens would then show another size on each screen.

## Consequences

Good: a view gives the same picture after a save and an open. The agent can prepare a view.

Bad: a long part that fills a wide computer window can go over the edge of an upright phone, because the short side decides. The person then goes farther and keeps another view.

## History

- 2026-12-26 · TASK-0695 · Written.
- 2026-12-26 · TASK-0698 · Amended by ADR-0852.
