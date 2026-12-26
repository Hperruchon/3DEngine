---
id: 0815
title: The word of a motion is the worst of its lines, and a line is good only with each value and each side
status: Accepted
topic: Calculation, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Mechanics/MotionCheck.cs
  - Design.Core/Mechanics/MotionContact.cs
  - Design.Core/Mechanics/MotionInputs.cs
  - Design.Core/Mechanics/MotionOrders.cs
  - Design.Core/Queries/CheckMotionQuery.cs
  - Design.Core/Queries/CheckMotionQueryHandler.cs
  - Design.Tests/Http/RunsEndpointTests.cs
enforced-by: Design.Tests/Mechanics/CheckMotionTests.cs
notes: Row S3.6, TASK-1640. Another agent reviews it, because it changes a calculation (ADR-0614).
---

# ADR-0815 — The word of a motion is the worst of its lines, and a line is good only with each value and each side

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A project keeps its motions (ADR-0808), and the calculation blocks give the efforts and the places of a machine (S3.1 to S3.5). No program gave a word for a
motion. `docs/design/sheets/pieces-reliees.md`, section 4, gives the words. This decision says how the query gives them, and what it does not calculate.

## Decision

1. **The query.** `CheckMotion` takes one motion, the voltage and the pairs that touch on purpose. It has a short form and a long form in the one runner (ADR-0605). The section of
   the session reads the machine and copies the shapes. The other work reads no Document. It stops in less than 0.2 s.
2. **The lines.** Each motor, each joint that moves with no motor, each spring, the contact and each thing that the reader found has its line. The word of the answer is the worst line. A finding of
   the reader is never forgotten: the floor of the project is "not verified" until S7.12 uses it. When a line is not good, no other line stays "good", except a contact
   that is refused at a known place.
3. **The word of a motor.** The motor runs with each value at its low side and at its high side, and with each corner of these sides: mass, spring, blocked effort, free speed, friction, rotor and the two efficiencies.
   Its other joints do what their orders say. One run fails and one does not: "depends", with the name of the value that decides. A sheet with no side of the
   effort and the speed gets a spread of 10 %. A limit that comes from a current, or from a part of the blocked effort, uses each side that the
   sheet writes, and at least 10 %. The time of a protection has its two sides too. More than ten values with two sides give "not verified". The effort for each time and the place that the
   motor follows must both be good. A joint that only holds uses the permitted gap at each instant.
4. **What is "not verified".** A motor that moves another joint through a transmission, a stepper (its sheet cannot hold a curve yet), a sheet with no rated effort, no friction, no
   rotor or no gear ratio, a free current that can be as high as the blocked current, a slider with no transmission, and a sheet with several voltages when the caller gives none. A play that nobody knows, or that is not below the
   permitted gap, gives "depends".
5. **The contact.** The places come from the orders. Between two places, the way of a corner of a moving body is at most 1 mm long and a pivot turns at most 10 degrees.
   The way is the sum of the parts of each joint, because two joints can bring a corner back to its place.
   `CheckPoses` gives the class of each pair, and an overlap is "refused" with its place and its instant. A motion has at most 400 places and 100,000 pieces of shape in this check. Above it,
   the line is "not verified" and says how many places it read. The same is true when it stops early.
6. **The kept answer.** The key has the machine, the orders, the voltage, the pairs, and the shape and the place of each body. When the file is not written, the run says so with `W-MOTION-RESULT-NOT-SAVED`.
7. **The outside forces.** A project has no outside force that changes with time, so the calculation has no such time. A row that adds one must give its instants.

## Alternatives considered

- **The words of the middle values only.** Refused: a motor that is 9 % weaker than its sheet then gets a false "good".
- **The rated effort is absent, so the blocked effort is the limit.** Refused: a motor that stays blocked burns.
- **The contact at the places that the motor really has.** Later. When the motor does not follow its order, the contact is only "not verified".
- **`GetRequiredEffort` and `GetMotionResult` as two more queries** (`docs/design/registry.md`). Not made: the line of a joint gives its effort, also with no motor, and `GET /runs/{id}` gives the
  result with "out of date". A saved result after an open comes with S3.9.

## Consequences

Good: an agent finds a weak motor and a body on the way with one query, and it reads the reason.

Bad: a motor that is really late on a stiff machine needs small steps of time. An order of 1.2 m in 20 s took 22 to 32 s on the PC. The person can stop it, and he sees the percent. The spread of 10 % is a
usual one, and a bad motor can be worse. A thin body can go through another one between two places of the contact, by less than 1 mm. The sum of the parts is longer than the real way, so a machine
with several joints passes the 400 places sooner: 5 of 60 random machines of the reviewer then get "not verified".

Next: S3.7 shows the answer in the window. S3.11 adds the air. S6.1 adds the other orders. S6.5 adds the current. S7.12 adds the floor.

## History

- 2026-12-26 · TASK-1640 · Written.
- 2026-12-26 · TASK-0823 · No decision changes. The worst line is first, and each late motor has its own runs, as item 3 says (ADR-0408).
