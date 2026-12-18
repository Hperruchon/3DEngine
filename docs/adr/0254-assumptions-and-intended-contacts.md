---
id: 0254
title: An assumption is a requirement of its kind, and an intended contact that no joint declares is a record of the Document
status: Accepted
topic: Contracts, assembly, agent
date: 2026-12-18
supersedes: []
superseded-by: []
amends: ['0182', '0226']
amended-by: []
affects:
  - Engine.Contracts/Requirements/RequirementRecord.cs
  - Engine.Contracts/Requirements/IntendedContactRecord.cs
  - Engine.Contracts/Document.cs
  - Engine.Contracts/Handlers/ICommandHandler.cs
  - Engine.Core/CommandBus.cs
  - Engine.Core/StepHistory.cs
  - Engine.Core/Commands/AddRequirementCommand.cs
  - Engine.Core/Commands/AddRequirementCommandHandler.cs
  - Engine.Core/Commands/AddIntendedContactCommand.cs
  - Engine.Core/Commands/AddIntendedContactCommandHandler.cs
  - Engine.Core/Commands/RemoveIntendedContactCommand.cs
  - Engine.Core/Commands/RemoveIntendedContactCommandHandler.cs
  - Engine.Core/Commands/ContactResults.cs
  - Engine.Core/Queries/GetIntendedContactsQuery.cs
  - Engine.Core/Queries/GetIntendedContactsQueryHandler.cs
  - Engine.Core/Queries/CheckInterferenceQueryHandler.cs
  - Engine.Core/DiagnosticCodes.cs
  - Engine.Core/Hosting/HandlerCatalog.cs
  - Engine.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Engine.Tests/Commands/IntendedContactTests.cs
  - Engine.Tests/Persistence/DocumentFileTests.cs
enforced-by: Engine.Tests/Commands/IntendedContactTests.cs
notes: Row P13b, TASK-0570. The owner took the recommended option A of Q1 to Q5 on 2026-12-18 ("All a"); Q3 to Q5 are for row P19 and this record keeps them for it.
---

# ADR-0254 — An assumption is a requirement of its kind, and an intended contact that no joint declares is a record of the Document

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P13b holds the assumptions, the intended contacts that no joint declares, and the rule of a gap (ADR-0226, "Next").
ADR-0253 (TASK-0569) gave the rule of a gap with no change of `Engine.Contracts`. ADR-0126 item 5 says that a requirement or an
assumption is an entry of the Document. ADR-0157 item 5 says that the Document holds each pair whose contact or overlap is
intended, and that a joint declares its two parts as such a pair. Until this record, only the parameter `intendedPairs` of
`CheckInterference` gave such a pair that no joint declares, for one query.

Both parts change the public shape of `Engine.Contracts`, so the session asked the owner on 2026-12-18. The owner answered
"All a" on 2026-12-18:

| Question | Answer |
|---|---|
| Q1: an assumption | A field `kind` on a requirement, "requirement" or "assumption". A record of an older file is a requirement. |
| Q2: an intended contact with no joint | Its own record, with the commands to add and to remove it. The checks treat it as an intended pair. |
| Q3: the place of a screw (row P19) | The axis of a cylinder face (a hole), and the face of the seat of the head. |
| Q4: the table of a screw (row P19) | ISO metric coarse threads M2 to M12, with the heads ISO 4762, ISO 7380 and ISO 10642. |
| Q5: the shape of a screw (row P19) | Data only, with no body. The window draws it. |

This record gives Q1 and Q2. The record of row P19 gives Q3 to Q5.

## Decision

1. **The kind of a requirement (Q1 A; amends ADR-0226 items 1 and 6).** `RequirementRecord` gets the field `Kind`:
   `requirement` or `assumption`. A requirement says what the design must do; an assumption says what the design takes as true.
   `AddRequirement` takes the optional parameter `kind`; with no value the record is a requirement. A kind that is not in the list
   gives `E-REQUIREMENT-INVALID`. The entry of the log holds `kind` only when the command gives it, so the entry of a command with
   no kind, and each older file, does not change. The status, the test and each other rule of ADR-0226 apply to both kinds.
   `requirement.created` and `requirement.changed` carry the kind.
2. **The intended contact (Q2 A).** The command `AddIntendedContact` takes `bodyIdA`, `bodyIdB` and an optional `note` of at most
   200 characters, and makes a record with the identifier of the command. The record holds the identity of each body: the first
   body of its chain of consumers, as a member of a group holds it (ADR-0235 item 1), so the contact stays when a later command
   consumes a body. The handler refuses a body that is not live, one body two times, a pair that a contact already holds in
   either order, a pair that a joint already declares (ADR-0157 item 5), and a longer note, with `E-CONTACT-INVALID`; an
   identifier of a command of the log gives `E-CONTACT-ID-IN-USE`. `RemoveIntendedContact` removes a contact, or gives
   `E-CONTACT-NOT-FOUND`. No body changes.
3. **The record and the bus.** `IntendedContactRecord` is in `Engine.Contracts/Requirements`, and the Document holds the contacts
   (`Document.IntendedContacts`). A record never changes. The bus treats the contacts with the rule of the groups (ADR-0235 item
   5): a handler gives the created and the removed contacts, the commit emits `contact.created` and `contact.removed` after the
   group events, the created event carries the whole record, and an Undo and a Redo move a contact as they move a group. A
   contact of a body that no live body continues stays, and gives no pair until a live body continues it, as a reference of a
   requirement stays (ADR-0226 item 2).
4. **The checks (amends ADR-0182 item 5).** `CheckInterference` treats each contact of two bodies of the check as an intended
   pair, with the pairs of `intendedPairs`: an overlap of the pair is no fault. Each client of the pair check (the status line,
   the preview of a proposal) gets the rule with no change. `CheckTravel` and `CheckEnvelope` do not read the contacts: their
   pairs are the moving body and the bodies around it, and a later row adds the rule when a case asks for it.
5. **The query.** `GetIntendedContacts` gives each contact in the order of the log of its command, with the live body of each
   identity or null.

## Alternatives considered

- **Q1 B: an assumption as its own record with its own commands.** Three more commands and three more events for a record with
  the same fields.
- **Q2 B: a requirement of the kind "contact" with two body references.** A requirement then has a meaning that its text does
  not give, and a check must read the references of each requirement.
- **Q2 C: only the parameter `intendedPairs`.** The intent is then not in the design, and each caller must give it again.
- **A contact on the body handle, not on the identity.** A move by a command consumes a body (ADR-0021), so the contact would end
  at the first move.

## Consequences

**Good:** the design holds its assumptions and its intended contacts, the pair check reads them with no parameter, and an older
file opens with no change.

**Bad:**
- `Engine.Contracts` changes: a field of `RequirementRecord`, a new record, two lists of `CommandHandlerResult` and a list of the
  Document. Each host that reads the events gets two more kinds.
- The window shows no contact and no kind yet. No row asks for it.
- The travel and the envelope checks do not read the contacts (item 4).

## History

- 2026-12-18 · TASK-0570 · Accepted with the answers "All a" of the owner of 2026-12-18 (Q1 and Q2; Q3 to Q5 for row P19).
  Amends ADR-0226 items 1 and 6 and ADR-0182 item 5.
