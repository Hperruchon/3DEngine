---
id: 0808
title: A project keeps its motions, and an angle of an order is a decimal text with its full turns
status: Amended
topic: Contracts, calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: ['0810']
affects:
  - CLAUDE.md
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Contracts/Mechanics/MotionRecord.cs
  - Design.Core/Commands/AddMotionCommand.cs
  - Design.Core/Commands/AddMotionCommandHandler.cs
  - Design.Core/Commands/MotionResults.cs
  - Design.Core/Commands/RemoveMotionCommand.cs
  - Design.Core/Commands/RemoveMotionCommandHandler.cs
  - Design.Core/Commands/SetMotionCommand.cs
  - Design.Core/Commands/SetMotionCommandHandler.cs
  - Design.Core/Data/OrderText.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/HistoryKinds/MotionKind.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Queries/GetMotionsQuery.cs
  - Design.Core/Queries/GetMotionsQueryHandler.cs
enforced-by: Design.Tests/Mechanics/MotionRecordTests.cs
notes: Row S3.3, TASK-1627. It adds a record and an exception to a rule of determinism, so another agent reviewed and accepted it (ADR-0289).
---

# ADR-0808 — A project keeps its motions, and an angle of an order is a decimal text with its full turns

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A person gives a motion as a list of orders: go to 140 mm in 0.5 s, turn at 60 turns per minute, wait, stop. A project had no place
for it. Rule 2 of `CLAUDE.md`, section "Determinism rules", forbids an angle in the log. A cosine and a sine lose the full turns: 370 degrees
becomes 10 degrees, and the motor then does not do what the person wrote (case MOT-47).

## Decision

1. **Motion.** `MotionRecord` holds a name, the orders, the held bodies, the direction of the weight in the frame of the project, and three
   optional limits: `AcceptedDelay` in s, `AllowedGap` in mm for the sliders, and `AllowedTurn` in degrees for the pivots. An absent limit
   stays absent. A later check must say what it could not judge.
2. **Orders.** `Orders` is one JSON text of at most 64 KiB. Each order has a code in `do`: `start`, `moveTo`, `moveBy`, `turnAt`, `stop`, `wait`,
   `together` or `repeat`. The head of `OrderText` shows each form. Each number is a decimal text with its unit beside it, and the project keeps
   it as it was typed. A pivot takes `deg`, with `deg/s` or `1/min`. A slider takes `mm` and `mm/s`. A time is in s. A move has a duration
   or a speed, never both. With none of the two, the calculation finds the shortest time. An unknown member or a wrong unit is refused, and
   the message names the order. The text has one form, with sorted members, so two equal lists are two equal texts.
3. **Held bodies.** `HeldBodyIds` is the only list of what is held. The project has no floor yet, so an empty list is refused. The list keeps
   the origin of each body, so a cut or a move of the body changes nothing. A motion stays whole when its joint or its held body leaves.
4. **Query.** `GetMotions` gives each motion and `Missing`: each joint and each held body that is gone, and each joint that lost one of its
   bodies. It gives no word. A motion
   with a missing thing cannot be `good`.
5. **Exception to rule 2 of the determinism rules.** An angle that is an input of a calculation is a decimal text in degrees with its full turns.
   Examples are an order and the free place of a spring. Such an angle never places a body in the Document. The place of a body stays a
   quaternion or a cosine and a sine. The text goes in the log with no calculation, so a replay gives the same text on each platform.

## Alternatives considered

- **The angle in a number of JSON.** Refused: 0.10 becomes 0.1, so the text of a person does not come back as it was typed.
- **A quaternion and a count of turns.** Refused: two values for one number, and the calculation needs the angle.
- **One allowed gap for all joints.** Refused: one number would be mm for a slider and degrees for a pivot.
- **The orders of a joint leave with the joint.** Refused: a motion that loses a part of its orders in silence can get a false "good".
- **A refusal of two orders for one joint at the same time.** Not here: the person keeps what he wrote, and the check gives the word.

## Consequences

Good: a kept old project opens with the same design and the same bytes, because the change only adds a record kind.
The hand, the typed line and the agent can write the same text.

Bad: a list with an unknown code is refused. So a row that adds an order must also change `OrderText`.

Next: S3.4 turns the orders into numbers. S3.6 gives the word. S6.2 adds the order that waits for a component. S7.5 adds the floor.

## History

- 2026-12-25 · TASK-1627 · Accepted during the run (ADR-0289), after the review of another agent.
- 2026-12-26 · TASK-1632 · Amended by ADR-0810: item 3 permits an empty list of held bodies when the project has a floor.
