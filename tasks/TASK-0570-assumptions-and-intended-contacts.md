---
id: 0570
title: An assumption is a requirement of its kind, and an intended contact that no joint declares is a record of the Document
status: Done
phase: P13b
opened: 2026-12-18
depends-on: [0569]
governed-by: [0004, 0006, 0008, 0012, 0013, 0015, 0016, 0018, 0019, 0020, 0021, 0028, 0031, 0033, 0037, 0045, 0060, 0083, 0089, 0112, 0114, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0182, 0188, 0190, 0191, 0192, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0204, 0206, 0210, 0211, 0215, 0220, 0223, 0225, 0226, 0227, 0228, 0231, 0232, 0235, 0236, 0237, 0239, 0245, 0246, 0249, 0250, 0252, 0253, 0254]
writes:
  create:
    - tasks/TASK-0570-assumptions-and-intended-contacts.md
    - Engine.Contracts/Requirements/IntendedContactRecord.cs
    - Engine.Core/Commands/AddIntendedContactCommand.cs
    - Engine.Core/Commands/AddIntendedContactCommandHandler.cs
    - Engine.Core/Commands/ContactResults.cs
    - Engine.Core/Commands/RemoveIntendedContactCommand.cs
    - Engine.Core/Commands/RemoveIntendedContactCommandHandler.cs
    - Engine.Core/Queries/GetIntendedContactsQuery.cs
    - Engine.Core/Queries/GetIntendedContactsQueryHandler.cs
    - Engine.Tests/Commands/IntendedContactTests.cs
    - docs/adr/0254-assumptions-and-intended-contacts.md
  modify:
    - tasks/TASK-0570-assumptions-and-intended-contacts.md
    - tasks/TASK-0569-the-rule-of-a-gap-in-the-pair-check.md
    - docs/adr/0254-assumptions-and-intended-contacts.md
    - docs/CURRENT-STATE.md
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Engine.Contracts/Document.cs
    - Engine.Contracts/Handlers/ICommandHandler.cs
    - Engine.Contracts/Requirements/RequirementRecord.cs
    - Engine.Core/CommandBus.cs
    - Engine.Core/Commands/AddRequirementCommand.cs
    - Engine.Core/Commands/AddRequirementCommandHandler.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/Queries/CheckInterferenceQueryHandler.cs
    - Engine.Core/StepHistory.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
    - docs/adr/0182-the-pair-check-at-one-position.md
    - docs/adr/0226-a-requirement-in-the-document.md
    - docs/adr/README.md
    - docs/diagnostics.md
    - docs/roadmap.md
    - eng/test-floor.txt
  forbid:
    - Engine.Kernel/**
---

# TASK-0570 — An assumption is a requirement of its kind, and an intended contact that no joint declares is a record of the Document

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P13b. Step 1 (TASK-0569, v0.553) gave the rule of a gap. The assumptions and the intended contacts change the public shape
of `Engine.Contracts`, so the session asked the owner on 2026-12-18. The owner answered "All a" on 2026-12-18 (Q1 to Q5; Q3 to Q5
are for row P19). ADR-0254 records the answers.

## Goal

The Document holds the assumptions and the intended contacts that no joint declares, and the pair check reads the contacts.

## Scope (in)

1. The kind of a requirement (ADR-0254 item 1).
2. The record of an intended contact, its two commands, its events and its query (items 2, 3 and 5).
3. The contacts as intended pairs of `CheckInterference` (item 4).

## Scope (out)

- The contacts in `CheckTravel` and `CheckEnvelope` (item 4).
- A view of a contact or of a kind in the window.
- Row P19 (Q3 to Q5).

## Acceptance criteria

- [x] An assumption is a requirement of its kind, an entry with no kind holds no kind, and a wrong kind is refused
      (`IntendedContactTests.An_Assumption_Is_A_Requirement_Of_Its_Kind`).
- [x] A contact makes an overlap intended, and Undo, Redo and a file keep it
      (`IntendedContactTests.A_Contact_Makes_An_Overlap_Intended_And_Undo_And_A_File_Keep_The_Rule`).
- [x] A contact stays when a body is consumed, and its removal ends it
      (`IntendedContactTests.A_Contact_Stays_When_A_Body_Is_Consumed_And_Remove_Ends_It`).
- [x] Each wrong contact is refused (`IntendedContactTests.Each_Wrong_Contact_Is_Refused`).
- [x] Each new command reads back its own entry (`DocumentFileTests.Each_Handler_Of_The_Catalog_Reads_Back_Its_Own_Command`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.554

## Method

Mechanical: the record, the lists of the bus and the history, the events and the query in the form of the groups (ADR-0235).
Judgement:  a contact on the identities of the bodies, a contact of a joint pair refused, and the kind in the log only when the
            command gives it (ADR-0254).
Weakest:    no view in the window; the travel and the envelope checks do not read the contacts.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after the answers "All a" of the owner. The kind, the contact, four tests, ADR-0254 and ledger entry
  v0.554. Five injections, each restored, made a named test of `IntendedContactTests` fail: no contact pairs in the check, no
  check of the kind, the kind always in the log, no refusal of a joint pair, and an Undo that keeps the contacts. Records the
  green run of TASK-0569. Closed at v0.554.
- 2026-12-18: run 50325831657 of the branch (v0.554) passed on each job. TASK-0571 records it in ledger entry v0.555.
