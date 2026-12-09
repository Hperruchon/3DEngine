---
id: 0538
title: A requirement in the Document, with a text, a value, a unit, references and a status
status: Done
phase: P13a
opened: 2026-12-09
depends-on: [0537]
governed-by: [0004, 0006, 0008, 0012, 0013, 0015, 0016, 0018, 0019, 0020, 0021, 0028, 0031, 0033, 0037, 0045, 0060, 0083, 0089, 0112, 0114, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0204, 0211, 0215, 0220, 0223, 0226]
writes:
  create:
    - tasks/TASK-0538-a-requirement-in-the-document.md
    - docs/adr/0226-a-requirement-in-the-document.md
    - Engine.Contracts/Requirements/RequirementRecord.cs
    - Engine.Core/Commands/AddRequirementCommand.cs
    - Engine.Core/Commands/AddRequirementCommandHandler.cs
    - Engine.Core/Commands/SetRequirementStatusCommand.cs
    - Engine.Core/Commands/SetRequirementStatusCommandHandler.cs
    - Engine.Core/Commands/RemoveRequirementCommand.cs
    - Engine.Core/Commands/RemoveRequirementCommandHandler.cs
    - Engine.Core/Commands/RequirementResults.cs
    - Engine.Core/Queries/GetRequirementsQuery.cs
    - Engine.Core/Queries/GetRequirementsQueryHandler.cs
    - Engine.Tests/Commands/RequirementTests.cs
  modify:
    - tasks/TASK-0538-a-requirement-in-the-document.md
    - docs/adr/0226-a-requirement-in-the-document.md
    - docs/adr/0060-unit-kind-in-the-command-schema.md
    - docs/adr/0225-one-tolerance-for-the-checks-of-an-assembly.md
    - docs/adr/README.md
    - Engine.Contracts/Document.cs
    - Engine.Contracts/Handlers/ICommandHandler.cs
    - Engine.Contracts/Schema/FieldSchema.cs
    - Engine.Core/CommandBus.cs
    - Engine.Core/StepHistory.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
    - Engine.Tests/Http/SchemaEndpointGateTests.cs
    - Engine.Tests/Http/EventPayloadSchemaTests.cs
    - docs/diagnostics.md
    - docs/guides/agent-loop.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - 3DEngine.App/**
---

# TASK-0538 — A requirement in the Document, with a text, a value, a unit, references and a status

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P13a of `docs/roadmap.md`. G12 item 2 A of the review of 2026-12-06 (ADR-0213 item 14) splits P13 and puts a thin P13a
first: a requirement in the Document with a text, a value, a unit, references to bodies, faces or joints, and a status
(ADR-0157 item 7). K30a, K30b and P13b read it later; R43 and P11e come after it. The record changes the contract of
`Engine.Contracts`, so ADR-0226 comes in the same commit (`CLAUDE.md`, "Stop and ask").

## Goal

A person or an agent records what the design must do, where each value comes from, and the result of each physical test, in
the Document and in its log.

## Scope (in)

1. The record `RequirementRecord` in `Engine.Contracts/Requirements`, and `Document.Requirements`.
2. The commands `AddRequirement`, `SetRequirementStatus` and `RemoveRequirement`, the query `GetRequirements`, and the events
   `requirement.created`, `requirement.changed` and `requirement.removed`, with Undo and Redo.
3. The unit kind `requirement-value` (amends ADR-0060 item 2) and four diagnostic codes.
4. ADR-0226, which also amends ADR-0225 item 6: P13b stores the intended contacts that no joint declares.
5. The tests, the samples of the document file, and the guide of the agent loop.

## Scope (out)

- The assumptions, the intended contacts that no joint declares, and the rule of a gap: P13b.
- A check that reads a limit of a requirement: K30b.
- A view of the requirements in the window or on the phone. No row asks for it yet.
- A report of an unresolved reference: P25 (G8 A).

## Acceptance criteria

- [x] `AddRequirement` records each field, `GetRequirements` gives the records in the order of the log, and
      `requirement.created` carries the whole record.
- [x] Each field that is not valid and each reference that is not valid is refused with its code.
- [x] `SetRequirementStatus` changes the status and the test; the same status and test again are refused.
- [x] `RemoveRequirement`, Undo and Redo move a requirement; a reference stays when its body and its joint go away.
- [x] An open of the file gives the same requirements.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes.

## Decisions

The owner decided the row (G12 item 2 A of 2026-12-06). On 2026-12-09 the owner took the recommended option of four
questions: three commands, one text list of references, a fixed list of units, and a test with a date, a result and a note
(ADR-0226, "Context"). The session chose the statuses `measured`, `estimated`, `to-verify` and `verified`, the limits of 500
and 200 characters, an optional value, the unit kind `requirement-value`, and the amendment of ADR-0225 item 6. The owner can
change these choices.

## Method

Mechanical: the record, the three lists of the handler result, the step, the effect and the events in the bus in the form of
            the joints, the catalog, the codes, the samples of the document file, the index of the ADRs and the test floor.
Judgement:  the statuses and their names; an optional value; the limits of 500 and 200 characters; the check of a reference
            at the command only (a body is live, a joint exists, a face names a feature of the log, its element is not read);
            the unit kind `requirement-value` in the form of `constraint-value`; the amendment of ADR-0225 item 6.
Weakest:    a reference to a body goes unresolved after a boolean operation, and no check reports it before P25. The element
            of a face reference is not checked, so a wrong element stays in the record.
Self-review: the session read its own diff before the commit: the record, the bus, the handlers, the parser of the
            references, the events, the tests and the documents. The gates found two citations of ADR-0157 and ADR-0194 in the
            new code and the list of the unit vocabulary in a test, and the session corrected them. An injection of the event
            schema made no test fail, because the payload test emitted no requirement event and read no list and no record; the
            session added a requirement scenario and the two types to that test. It read ADR-0157 item 7, ADR-0193, ADR-0194,
            ADR-0060, ADR-0213 items 10, 12 and 14 and ADR-0225, not each ADR of the field `governed-by`, which the gate
            computes from the write set.

## Progress

- 2026-12-09: opened. The owner took the recommended option of four questions. The record, the commands, the query, the
  events and the tests. Six injections, each restored from its saved text and followed by a build: a unit `cm`, a body that is
  not live, a test with the status `estimated`, no refusal of a command with no change, an Undo with no requirement, and no
  schema entry of `requirement.created`; each made one named test fail.
- 2026-12-09: a clean build has 0 warnings; `dotnet build 3DEngine.Android` passes; the tests give 2252, 399, 3 and 1107;
  the write-set check and `eng/repo-gates` pass. Run 48385329190 of `852f9ba7` passed each of its 7 jobs in attempt 2, after attempt 1 lost the gate on macOS (cancelled) and skipped the comparison of the determinism hashes. Closed at v0.522.
