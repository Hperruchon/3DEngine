---
id: 0494
title: The role of a body and the print export, one STL file for each part to print with a check of its mesh
status: Done
phase: P14
opened: 2026-11-28
depends-on: [0492]
governed-by: [0002, 0004, 0005, 0006, 0008, 0010, 0012, 0013, 0015, 0016, 0018, 0019, 0020, 0021, 0028, 0031, 0033, 0037, 0045, 0048, 0049, 0059, 0060, 0083, 0089, 0112, 0114, 0153, 0155, 0158, 0159, 0160, 0161, 0166, 0167, 0168, 0169, 0179, 0181, 0188, 0189, 0190, 0191, 0192, 0193, 0194, 0195, 0197]
writes:
  create:
    - tasks/TASK-0494-the-role-of-a-body-and-the-print-export.md
    - docs/proposals/2026-11-28-the-role-of-a-body-and-the-print-export.md
    - docs/adr/0197-the-role-of-a-body-and-the-print-export.md
    - Engine.Core/Commands/SetBodyRoleCommand.cs
    - Engine.Core/Commands/SetBodyRoleCommandHandler.cs
    - Engine.Tests/Export/PrintExportTests.cs
  modify:
    - tasks/TASK-0494-the-role-of-a-body-and-the-print-export.md
    - docs/proposals/2026-11-28-the-role-of-a-body-and-the-print-export.md
    - Engine.Contracts/BodyRecord.cs
    - Engine.Core/Commands/BooleanStep.cs
    - Engine.Core/Commands/SubtractCommandHandler.cs
    - Engine.Core/Commands/RotateCommandHandler.cs
    - Engine.Core/Commands/TranslateCommandHandler.cs
    - Engine.Core/CommandBus.cs
    - Engine.Core/Export/StlExport.cs
    - Engine.Core/Queries/GetBodyInfoQuery.cs
    - Engine.Core/Queries/GetBodiesQueryHandler.cs
    - Engine.Core/Queries/GetBodyInfoQueryHandler.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Api.Http/Endpoints/ExportEndpoint.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Engine.Api.Http/WebSockets/WireMessage.cs
    - Engine.Cli/Cli.cs
    - Engine.Tests/Http/EventPayloadSchemaTests.cs
    - Engine.Tests/Http/HttpBodyNameScenarioTests.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
    - docs/adr/0048-stl-export.md
    - docs/adr/README.md
    - docs/diagnostics.md
    - docs/guides/agent-loop.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
---

# TASK-0494 — The role of a body and the print export, one STL file for each part to print with a check of its mesh

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P14 (ADR-0126 items 6 and 7). The role is a new field of `BodyRecord`, so it changes the public shape of `Engine.Contracts`, and
`CLAUDE.md` ("Stop and ask") asks the owner first. So the first commit is a proposal with questions, and the forbid holds
`Engine.Contracts/**` until the answers.

## Goal

A body has a role, and the export gives one checked STL file for each part to print, with an ADR in the same commit as the change of
`Engine.Contracts`.

## Scope (in)

1. The proposal `docs/proposals/2026-11-28-the-role-of-a-body-and-the-print-export.md`: the facts, a recommended model and the
   questions Q1 to Q5.
2. After the answers: the ADR, the field, the command, the export and a test of each rule. The write set grows then.

## Scope (out)

- The envelope (K13) and the 3MF export.

## Acceptance criteria

- [x] The proposal gives each fact with its file, and each question with a recommended option.
- [x] The owner answers Q1 to Q5, and the first commit after the answers records them.
- [x] The ADR and the change of `Engine.Contracts` are in one commit, with a test of each rule.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · commit (the merge of the branch p14-roles) · v0.477

## Method

Mechanical: the facts of section 2 of the proposal, each read in its file.
Judgement:  the recommended model; a proposal and not a decision, because the change of the public shape needs the owner.
Weakest:    the check reads the floats of the file, so a part whose doubles are a closed mesh can fail when two vertices round
            to one float; no test has a real part that fails.

## Progress

- 2026-11-28: opened under the standing order of 2026-11-28; the proposal with the questions Q1 to Q5. Not merged before the
  answers.
- 2026-11-28: the owner answered "P14, all A" for Q1 to Q5: a field `Role` of `BodyRecord`, null for `print`; one of the three
  roles `print`, `context` and `excluded`; a folder of files on the command line and one body for each HTTP request; a part
  whose mesh fails the check is refused with its own code, and the other parts are written; and P14 is the role, the command and
  the export with its check in one row, 3MF later. This commit records them.
- 2026-11-28: ADR-0197, the field `Role`, `SetBodyRole`, the role through a move and a boolean, the member `role` of the events and
  the readers, `StlExport.Print` and `Part` with the check of a mesh, `engine export print`, `/export/stl?bodyId=`, four codes, and
  6 tests in `Engine.Tests/Export/PrintExportTests.cs`. Two injections (no check; a move that drops the role) each made a test fail.
  Ledger v0.477.
- 2026-11-28: run 46168576312 of `b15ffd92` passed on each job. Closed at v0.477.
