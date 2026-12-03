---
id: 0507
title: The command line on a document file, an unknown command name through the bus, and one choice of the backend for each host
status: Done
phase: P0.206
opened: 2026-12-01
depends-on: [0506]
governed-by: [0002, 0004, 0006, 0007, 0014, 0015, 0016, 0018, 0019, 0020, 0021, 0028, 0029, 0031, 0033, 0036, 0037, 0045, 0061, 0073, 0079, 0083, 0102, 0153, 0159, 0160, 0161, 0179, 0185, 0187, 0188, 0190, 0191, 0193, 0194, 0197, 0204]
writes:
  create:
    - tasks/TASK-0507-the-command-line-on-a-document-file.md
    - docs/adr/0204-the-command-line-on-a-document-file-and-one-backend-choice.md
    - Engine.Geometry.Manifold/BackendChoice.cs
    - Engine.Tests/Cli/CliDocumentFileTests.cs
    - Engine.Tests/Hosting/UnknownCommandBusTests.cs
  modify:
    - tasks/TASK-0507-the-command-line-on-a-document-file.md
    - docs/adr/0204-the-command-line-on-a-document-file-and-one-backend-choice.md
    - Engine.Cli/Cli.cs
    - Engine.Cli/Usage.cs
    - Engine.Core/CommandBus.cs
    - Engine.Core/DocumentSession.cs
    - Engine.Api.Http/Endpoints/CommandsEndpoint.cs
    - Engine.Api.Http.Server/ServerEngine.cs
    - Engine.Api.Http.Server/Program.cs
    - 3DEngine/DesktopSession.cs
    - 3DEngine.Android/PhoneHost.cs
    - Engine.Tests/Hosting/BackendSelectionTests.cs
    - Engine.Tests/Assembly/ContainerModelTests.cs
    - docs/adr/README.md
    - docs/diagnostics.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
    - 3DEngine.App/**
    - 3DEngine.Core/**
---

# TASK-0507 — The command line on a document file, an unknown command name through the bus, and one choice of the backend for each host

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-11-30 the owner answered "Work on a file" for findings E6 (c) and (e) of the codebase review of 2026-09-23 (R-0027),
and "One shared function" for finding E39 of the codebase review of 2026-10-08 (R-0036). TASK-0506 (P0.205) recorded the
answers and made row P0.206. Each run of the command line built an empty Document, an unknown command name got its refusal
outside the bus, and the hosts held four copies of the choice of the backend.

## Goal

The command line works on a document file, each refusal of a command name goes through the bus, and each host uses one choice
of the backend.

## Scope (in)

1. `apply` and `query` take `--file <document.3de>`: `apply` opens or makes the file and the bus writes the command to it;
   `query` reads the file with no change (ADR-0204 items 1 to 4).
2. `DocumentSession.RefuseUnknown` takes an unknown command name through the bus; the command line and `POST /commands` use it
   (ADR-0204 item 5).
3. `BackendChoice` in `Engine.Geometry.Manifold`; the command line, the server, the desktop and the phone use it (ADR-0204
   item 6).
4. The tests, ADR-0204, the row of `E-CMD-UNKNOWN`, the register, the roadmap and the ledger.

## Scope (out)

- An unknown query name through the bus: a query gives no event.
- E34 of R-0036 (the version of the backend) and C1 and P1 of R-0027.
- The part of E6 (b) on the cache of the results (TASK-0506, scope out).
- The comments of the older tests of the command line that say that each run has a fresh Document: they are still true with
  no `--file`.

## Acceptance criteria

- [x] A query with `--file` finds the body that an `apply` with `--file` wrote, and a second `apply` builds on the first.
- [x] A refused first command leaves no file, and a query never changes its file.
- [x] An unknown command name gets its refusal from the bus, with a `Seq`, the event `command.rejected` and the version of the
  Document; with no native library the command line still gives `E-CMD-UNKNOWN` (E37).
- [x] Only `Engine.Geometry.Manifold` probes the native library; each host calls `BackendChoice`.
- [x] An injection in each part makes a named test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

ADR-0204 holds the decisions and the alternatives. Each choice follows the answers of the owner of 2026-11-30.

## Outcome

Status: Done · commit (the merge of the branch p0206-cli-file) · v0.489

## Method

Mechanical: the four copies of the choice of the backend became one call; the option `--file` uses the open, the read and the
            make of `DocumentFile` that the hosts use.
Judgement:  the delete of a new file after a refused first command; the refusal of an unknown name in the bus with no entry in
            the idempotency cache; the code `E-GEOM-BACKEND-INIT` stays in each host, because `Engine.Geometry.Manifold`
            references `Engine.Contracts` only.
Weakest:    no test shows that a query reads a file that the desktop holds: the read is the read of the export (E119), and its own
            tests show it. The first injection below also made query open the file for a write, and no test of a query failed.

## Progress

- 2026-12-01: the code, ADR-0204 and 17 new tests. The injections: apply with no journal (`A_Second_Apply_Builds_On_The_First`),
  no delete of a new file (`A_Refused_First_Command_Leaves_No_File`), an unknown name outside the bus
  (`An_Unknown_Name_On_A_File_Gets_The_Version_Of_The_Document_And_Does_Not_Change_The_File`), a bus with no event
  (`An_Unknown_Name_Takes_The_Next_Seq_And_Gives_The_Event_Command_Rejected`), a host that probes the library
  (`Only_The_Project_Of_The_Native_Backend_Probes_The_Library`), and a kind that differs
  (`A_Kind_That_Differs_From_The_Kind_Of_The_File_Is_A_Usage_Error`). Each named test failed.
- 2026-12-03: run 46724411540 of `c4a44f9a` passed on each job. Closed at v0.489.
