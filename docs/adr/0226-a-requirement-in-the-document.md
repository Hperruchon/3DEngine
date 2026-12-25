---
id: 0226
title: A requirement in the Document, with a text, a value, a unit, references and a status
status: Amended
topic: Contracts, assembly
date: 2026-12-09
supersedes: []
superseded-by: []
amends: ['0060', '0225']
amended-by: ['0254', '0307']
affects:
  - Design.Contracts/Requirements/RequirementRecord.cs
  - Design.Contracts/Document.cs
  - Design.Contracts/Handlers/ICommandHandler.cs
  - Design.Contracts/Schema/FieldSchema.cs
  - Design.Core/CommandBus.cs
  - Design.Core/StepHistory.cs
  - Design.Core/Commands/AddRequirementCommand.cs
  - Design.Core/Commands/AddRequirementCommandHandler.cs
  - Design.Core/Commands/SetRequirementStatusCommand.cs
  - Design.Core/Commands/SetRequirementStatusCommandHandler.cs
  - Design.Core/Commands/RemoveRequirementCommand.cs
  - Design.Core/Commands/RemoveRequirementCommandHandler.cs
  - Design.Core/Commands/RequirementResults.cs
  - Design.Core/Queries/GetRequirementsQuery.cs
  - Design.Core/Queries/GetRequirementsQueryHandler.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Commands/RequirementTests.cs
  - Design.Tests/Persistence/DocumentFileTests.cs
  - Design.Tests/Http/SchemaEndpointGateTests.cs
  - Design.Tests/Http/EventPayloadSchemaTests.cs
  - Design.Core/HistoryKinds/RequirementKind.cs
enforced-by: Design.Tests/Commands/RequirementTests.cs
notes: P13a. ADR-0213 item 14 (G12 item 2 A of 2026-12-06) gives the thin row; the owner chose the commands, the references, the units and the test of a requirement on 2026-12-09.
---

# ADR-0226 — A requirement in the Document, with a text, a value, a unit, references and a status

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0157 item 7 gives each result of a check one class: guaranteed from the nominal geometry, depends on data that the
Document holds, or a physical test only. The Document held no such data. A person or an agent could not write "the gap of the
arm stays at 0.4 mm or more" into the design, and could not record that a part on the bench passed or failed.

G12 item 2 A of the review of 2026-12-06 (ADR-0213 item 14) splits row P13. P13a is thin: a requirement in the Document with a
text, a value, a unit, references to bodies, faces or joints, and a status. P13b adds the assumptions, the intended contacts
that no joint declares, and the rule of a gap as a requirement. K30a and K30b later read a limit of a requirement (ADR-0213
item 10), and R43 and P11e come after P13a.

On 2026-12-09 the owner took the recommended option of each of four questions:

| Question | Answer |
|---|---|
| The commands that change a requirement | `AddRequirement`, `SetRequirementStatus` and `RemoveRequirement`. A new text or a new value is a removal and an addition. |
| The form of the references | One text list `references`: items between commas, each `body:<id>`, `joint:<id>` or `face:<featureId>:<element>`. A reference whose target goes away stays, unresolved. |
| The unit of the value | A fixed list: `mm`, `mm2`, `mm3`, `deg`, `g`, `N`, or an empty text for a number with no unit. |
| The physical test | A date as `yyyy-mm-dd` that the client gives, a result `pass` or `fail`, and an optional note of at most 200 characters. |

## Decision

1. **The record.** The Document holds requirements (`Document.Requirements`, the record `RequirementRecord` in
   `Design.Contracts/Requirements`). A requirement takes the identifier of its command `AddRequirement`, as a joint does
   (ADR-0193 item 1). Its text is not empty and has at most 500 characters. A record never changes: a new status gives a new
   record with the same identifier. The log holds the commands, so an open and a replay give the same records.
2. **The references (the answer of 2026-12-09, A).** `references` is one text, because a parameter of a command is flat
   (ADR-0013). Items go between commas, and the spaces around an item are ignored. An item is `body:<id>`, `joint:<id>`,
   `face:<featureId>:<element>` or `face:<featureId>:<element>:<itemId>`; a face is named as `GetConnectors` names it. At the
   command, a body is live, a joint is in the Document, and the feature of a face is a feature that the log holds. The handler
   does not read the geometry, so it does not check that the element exists. An item is in the list one time. The record keeps
   the references in the order of the command. A reference stays when its body, its joint or its face goes away later: it is
   then unresolved, and the requirement does not change.
3. **The value and the unit (the answer of 2026-12-09, A).** The value is a finite number, or null for a requirement with no
   number. The unit is one of `mm`, `mm2`, `mm3`, `deg`, `g`, `N` and the empty text. A requirement with no value has the empty
   unit. The parameter `value` declares the new unit kind `requirement-value`: the unit that the parameter `unit` gives. This
   amends ADR-0060 item 2. No code converts a value, and nothing computes with it in P13a. A value in `deg` is a limit that a
   person reads, not a rotation of the Document, so `CLAUDE.md`, determinism rule 2, does not apply to it. A later check that
   compares a turn with a limit in degrees computes in a query, which writes nothing to the log (rule 1).
4. **The status and the physical test (ADR-0157 item 7, the answer of 2026-12-09, A).** The status is one of:
   - `measured`: a measure of the model or of a part gives the value;
   - `estimated`: no measure gives the value;
   - `to-verify`: the requirement waits for a physical test;
   - `verified`: a physical test gave a result.

   Only `verified` has a test: a date as `yyyy-mm-dd`, a day of the calendar, a result `pass` or `fail`, and a note of at most
   200 characters or none. The client gives the date, because a handler reads no clock and a replay must give the same record.
5. **The events and the bus.** A handler gives the created, the changed and the removed requirements with the rule of the joints
   (ADR-0193 item 6): one time in the three lists, and a changed or removed requirement is in the Document. The commit emits
   `requirement.created`, `requirement.removed` and `requirement.changed` after the joint events. The created and the changed
   event carry the whole record. An Undo and a Redo move a requirement as they move a joint (ADR-0031).
6. **The commands (the answer of 2026-12-09, A).**
   - `AddRequirement`: `text`, `value`, `unit`, `references`, `status`, and `date`, `result` and `note` for `verified`.
   - `SetRequirementStatus`: `requirementId`, `status`, and `date`, `result` and `note` for `verified`. The status and the test
     that the requirement has already change nothing, so they are refused, as a state that a joint has (ADR-0194 item 2). A new
     test of a verified requirement is a change.
   - `RemoveRequirement`: `requirementId`.
7. **The query.** `GetRequirements` gives each requirement with its whole record in the order of the log of its
   `AddRequirement`, as `GetJoints` does (ADR-0193 item 7).
8. **The diagnostic codes.** `E-REQUIREMENT-ID-IN-USE` (the identifier of a command of the log), `E-REQUIREMENT-NOT-FOUND` (no
   such requirement), `E-REQUIREMENT-INVALID` (a text, a value, a unit, a status or a test that is not valid, or no change) and
   `E-REQUIREMENT-REFERENCE-INVALID` (an item of `references` that is not valid).
9. **An intended contact (amends ADR-0225 item 6).** ADR-0225 item 6 says that P13a stores the intended contacts. Row P13b holds
   the intended contacts that no joint declares, and each joint declares its pair (ADR-0157 item 5, ADR-0194 item 3). So P13a
   stores no intended contact, and P13b stores them. The meaning stays the meaning of ADR-0225 item 6: an intended contact holds
   when the class of its pair is `Touching`.

## Alternatives considered

- **An edit command for each field (`EditRequirement`).** One command changes any field, so the log does not say which field
  changed. The owner chose three commands.
- **Fixed slots for the references.** Up to four slots, each a kind and an identifier. No text to parse, but a fixed limit and
  many fields. The owner chose one text list.
- **A free text unit.** Two requirements could write one unit in two ways, and a check could not read it. The owner chose a
  fixed list.
- **A free text result of a test.** A check could not read pass or fail. The owner chose `pass` or `fail` and a note.
- **A check of the element of a face at the command.** The handler would read the faces of the body, as `AddJoint` does. A
  requirement does not place a body, and the body can change later, so the record keeps the name and P13a does not read the
  geometry.
- **Five unit kinds (`area`, `volume`, `degree`, `mass`, `force`) in place of `requirement-value`.** No parameter other than
  `value` uses them now, and a later change can add them at a low cost (`CLAUDE.md`, "Method"). One kind that follows `unit`
  is the form of `constraint-value` (ADR-0060 item 4).

## Consequences

**Good:** the Document holds what a design must do, where each number comes from, and the result of each physical test. An
agent reads the requirements with `GetRequirements` and a client sees each change on the event stream. K30a, K30b and P13b can
read a limit with no change of the contract.

**Bad:** a body reference names a body identifier, and a boolean operation consumes its bodies (ADR-0021). A requirement on a
body that a `Subtract` consumes becomes unresolved, and no check reports it before P25 (the unresolved references of G8 A). A requirement cannot
change its text or its value: the client removes it and adds a new one, which gets a new identifier.

**Next:** P13b adds the assumptions, the intended contacts that no joint declares, and the rule of a gap; K30a and K30b read a
limit; R43 and P11e follow.

## History

- 2026-12-09 · TASK-0538 · The record: a requirement with a text, a value, a unit, references and a status, the three commands,
  the query, the events and four codes (row P13a, G12 item 2 A of 2026-12-06, the answers of the owner of 2026-12-09). It
  amends ADR-0060 item 2 (the unit kind `requirement-value`) and ADR-0225 item 6 (P13b stores the intended contacts).
- 2026-12-09 · TASK-0538 · Shipped at v0.522.
- 2026-12-18 · TASK-0570 · ADR-0254 item 1 amends items 1 and 6: a requirement has a kind, "requirement" or "assumption", and
  `AddRequirement` takes it. ADR-0254 gives the intended contacts that no joint declares.
- 2026-12-25 · TASK-0657 · No change of a decision. The code moved from the command bus to `Design.Core/HistoryKinds`, so `affects` names it.
- 2026-12-25 · TASK-0671 · ADR-0307 item 1 amends item 1: a requirement can have a measure and a source.
