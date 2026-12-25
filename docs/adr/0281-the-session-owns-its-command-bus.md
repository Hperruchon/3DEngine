---
id: 0281
title: The session owns its command bus, and the Document holds it with no static table
status: Amended
topic: Document session, contracts
date: 2026-12-20
supersedes: []
superseded-by: []
amends: []
amended-by: ['0297']
affects:
  - Design.Contracts/Document.cs
  - Design.Core/CommandBus.cs
  - Design.Core/Hosting/DesignHosting.cs
  - Design.Tests/Hosting/DesignHostingTests.cs
enforced-by: Design.Tests/Hosting/DesignHostingTests.cs
notes: Phase P0.260, TASK-0628. Finding E24 part 2 of the codebase review of 2026-10-04 (R-0033); the owner, 2026-12-20, answer 3 A.
---

# ADR-0281 — The session owns its command bus, and the Document holds it with no static table

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E10 gave one command bus to each Document, because the bus holds the sequence of the events: a second bus would start the
sequence at 1 again. A static table of `Design.Core` (`ConditionalWeakTable<Document, CommandBus>`) held the bus of each Document,
and the feature list read the placements of a step through it (ADR-0193 item 9). Finding E24 part 2 of the codebase review of
2026-10-04: the table gives one bus to a Document for its whole life, and the public `DesignKit.CreateCommandBus` then throws when
a session exists. The owner answered A on 2026-12-20 (TASK-0624): the session owns its bus, and the static table goes.

## Decision

1. The Document holds its bus. `Document.Claim` (internal) gives the Document to the first bus, and refuses each later bus.
   `Document.Bus` (internal) gives it. The type is `object`, because `Design.Contracts` does not reference `Design.Core`. The
   public shape of `Design.Contracts` does not change.
2. The static table of `CommandBus` goes. `CommandBus.PlacedBy` reads the bus of the Document.
3. Only the engine makes a bus. The constructors of `CommandBus` and `DesignKit.CreateCommandBus` are internal. A host gets the
   bus of its Document through its `DocumentSession`, which makes it. A replay and the determinism probe make their own bus on
   their own Document, as before.
4. The rule of E10 stays: a Document has one bus for its whole life.

## Alternatives considered

- A bus that a later session can take over. No host needs two sessions on one Document, and the sequence of the events would need
  a transfer. A later task can add it at a low cost.
- A field of the type `CommandBus` in the Document. `Design.Contracts` cannot name a type of `Design.Core`.

## Consequences

- No public path makes a second bus, so the throw of E24 part 2 cannot reach a host.
- A Document that nobody uses still goes, because the bus and the Document refer to each other only.
- `DesignHostingTests.Only_The_Engine_Makes_A_Command_Bus_And_The_Document_Holds_It` holds items 1 to 3.

## History

- 2026-12-20 · TASK-0628 · Created.
- 2026-12-25 · TASK-0657 · ADR-0297 amends item 2: `StepFollow.PlacedBy` takes the place of `CommandBus.PlacedBy`, and it also reads the bus of the Document.
