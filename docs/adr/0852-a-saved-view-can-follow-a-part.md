---
id: 0852
title: A saved view can follow a part, and its values are for the part at rest
status: Accepted
topic: Clients, rendering
date: 2026-12-26
supersedes: []
superseded-by: []
amends: [0317]
amended-by: []
enforced-by: Design.Tests/View/SavedViewCommandTests.cs, Client.App.Tests/CameraAndLightTests.cs
notes: Row B7.14, TASK-0698.
---

# ADR-0852 — A saved view can follow a part, and its values are for the part at rest

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A part that moves far leaves the picture of a saved view. The owner asked on 2026-12-24 for a view that follows a part. A motion moves the drawing only: the project does not change while it plays.

## Decision

1. **The saved values are for the part at rest.** The window subtracts the way of the part from the eye and from the target before it sends the command. Thus a view that is kept in the middle of a motion is the same as a view that is kept before it.
2. **The followed part.** `SavedViewRecord` gets `FollowsBodyId`, an optional identity. The command replaces it with the first body of the chain, so a later hole or cut keeps the follow. A new identity that is not in the project gives `E-SAVEDVIEW-INVALID`. An identity that the view already has stays permitted after the part left, so a rename or an undo works.
3. **Only the target moves.** The camera goes with the middle of the part and does not turn with it. The hand turns and zooms as before.
4. **Which moves count.** The view follows the poses of a motion that plays, and of a wire that moves with its joint. It does not follow a part that a hand pulls.
5. **A part that left.** The window says it one time, and the view stays in place. An undo that brings the part back continues the follow, with the part at its place on the screen. A view that a person replaces after its part left follows no part, and the window says it.

The event holds the field only when a view follows a part. An old project has no such field and opens with the same design.

## Alternatives considered

- **Save the values at the present time of the motion.** The same view would then depend on a time that the project does not keep.
- **A follow that is only in the hand of the window.** The person would start it again after each open, and a picture of the assistant could not follow.
- **Turn with the part.** The scene would turn around a part that is still on the screen, which is hard to read.

## Consequences

Good: a small part on a long way stays on the screen, on the computer and on the phone.

Bad: a program from before this decision reads the event and does not show the follow.

## History

- 2026-12-26 · TASK-0698 · Written.
