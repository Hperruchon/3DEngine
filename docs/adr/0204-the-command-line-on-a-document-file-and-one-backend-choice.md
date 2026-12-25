---
id: 0204
title: The command line on a document file, an unknown command name through the bus, and one choice of the backend
status: Accepted
topic: Command line, hosts
date: 2026-12-01
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Cli/Cli.cs
  - Design.Cli/Usage.cs
  - Design.Core/CommandBus.cs
  - Design.Core/DocumentSession.cs
  - Design.Api.Http/Endpoints/CommandsEndpoint.cs
  - Design.Api.Http.Server/ServerDesign.cs
  - Design.Api.Http.Server/Program.cs
  - Design.Geometry.Manifold/BackendChoice.cs
  - Client.Desktop/DesktopSession.cs
  - Client.Android/PhoneHost.cs
  - Design.Tests/Cli/CliDocumentFileTests.cs
  - Design.Tests/Hosting/UnknownCommandBusTests.cs
  - Design.Tests/Hosting/BackendSelectionTests.cs
enforced-by: Design.Tests/Cli/CliDocumentFileTests.cs
notes: Phase P0.206, TASK-0507. The owner answered "Work on a file" (E6 (c), (e)) and "One shared function" (E39) on 2026-11-30 (P0.205). No change of Design.Contracts, of a command or of an event kind.
---

# ADR-0204 — The command line on a document file, an unknown command name through the bus, and one choice of the backend

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Three findings of earlier codebase reviews stayed open in R-0027 and R-0036:

- **E6 (e)** (review of 2026-09-23). Each run of `design apply` and `design query` built an empty Document. A query never found
  a body, and a second command could not build on the first. This contradicts the charter rule for `Design.Cli`, and ADR-0002
  item 3 makes the command line the test client.
- **E6 (c)** (the same review). The command line and `POST /commands` refused an unknown command name outside the bus. That
  refusal had no event and no sequence number (`Seq`), but each other refusal of the bus has both (ADR-0020 item 2).
- **E39** (review of 2026-10-08). Each host held its own copy of the choice of the backend, and the command line and the server
  each held their own record of the options. The finding named two copies. The desktop and the phone held two more, so the
  count was four.

On 2026-11-30 the owner answered "Work on a file" for E6 (c) and (e), and "One shared function" for E39 (TASK-0506, P0.205).

Two constraints remove the obvious designs. First, `Command` is abstract, and TASK-0002 and TASK-0007 refused a sentinel type
of `Command`, so the bus cannot get an unknown name as a `Command`. Second, `Design.Geometry.Manifold` references
`Design.Contracts` only (ADR-0014 section 4), and the constant `E-GEOM-BACKEND-INIT` is in `Design.Core`. Finding E37 also
stays: with no native library, a misspelled name gives its own error and not the exit code 3.

## Decision

1. `apply` and `query` take the option `--file <document.3de>`. It comes one time, in any order with `--kind` and `--folder`,
   before the first `--param`. A blank path or a path that is not valid is a usage error. With no `--file`, each run keeps the
   one-shot Document of earlier, which is a check of one command with no file.
2. With `--file`, `apply` opens an existing file as each host does (`DocumentFile.Open`): the entries apply with no write, and
   the bus then writes the applied command to the file (ADR-0015 items 4 and 8). `query` reads the file with read access and no
   journal (`DocumentFile.Read`), as the export does, so the file does not change and a file that the desktop holds reads
   (finding E119). The file gives the kind and the length unit. A `--kind` that differs from the kind of the file is a usage
   error.
3. With `--file`, `apply` makes a file that does not exist, as a new part, or as an assembly with `--kind assembly`. When the
   command does not apply, the command line deletes the new file, because it holds a header only. A refused first command
   therefore leaves no file. `query` with a file that does not exist gives `E-IO-LOAD-FAILED` and makes no file.
4. A file that does not open gives its error as JSON, `{ "error": { "code", "message" } }`, with the exit code 1, as the
   export does. Each warning of the open or the read goes to the error output, one line `code: message`. The standard output
   keeps the shape of `CommandResult` and `QueryResult`.
5. `DocumentSession.RefuseUnknown(name, schemaVersion, commandId)` takes a name that no handler holds through the bus, in its
   serial section. The refusal takes the next `Seq`, gives the event `command.rejected` with `E-CMD-UNKNOWN`, and gives the
   version of the Document. It uses the one shape of a refusal of the bus. It does not go into the idempotency cache, and the
   journal writes nothing. A name that a handler holds throws `ArgumentException`. The command line and `POST /commands` use
   it. With no native library the command line has no bus, so it gives `E-CMD-UNKNOWN` itself with the version 0 (E37). An
   unknown query name stays outside the bus, because a query gives no event.
6. `BackendChoice` in `Design.Geometry.Manifold` is the one choice of the backend. `Choose` gives the factory of the backend,
   or null and the reason of the stop. The command line, the server, the desktop and the phone call it, and each host writes
   `E-GEOM-BACKEND-INIT` before the reason. A test gives a factory of the managed backend, or a probe that answers false. No
   argument and no setting of a host gives either one, so anti-objective 9 holds. A test refuses a call of
   `IsNativeAvailable` or `UnavailableReason` in a production file outside `Design.Geometry.Manifold`.

The alternatives:

- A positional path, `design apply <document.3de> <command>`. Refused: it breaks each script and each test that uses the
  current form, and the one-shot check of a command stays useful.
- `apply` refuses a file that does not exist, and a new verb makes a file. Refused: it adds a verb for one case, and the
  server does the same as item 3 for its `--file` (ADR-0015 item 10).
- A sentinel `Command` for an unknown name. Refused by TASK-0002 and TASK-0007; a name in the bus is smaller.
- The code `E-GEOM-BACKEND-INIT` as a literal in `Design.Geometry.Manifold`. Refused: a second definition of a code can drift,
  and the host already writes its own exit code.

## Consequences

**Good:** a script and an agent can build a part with the command line alone, one command for each run, and read it with a
query. Each refusal of a command name has an event and a `Seq`, so a subscriber of the server sees it. A change of the
backend choice is one change in one file.

**Bad:** each `apply` with `--file` replays the whole file before its command, so a long file costs more time for each run.
The file is held for the write during the run, so an `apply` on a file that the desktop holds fails with `E-IO-LOAD-FAILED`.
A subscriber of the server now gets `command.rejected` for an unknown name, which it did not get before.

**Next:** none. R-0027 and R-0036 record the end of E6 (c), E6 (e) and E39.

## History

- 2026-12-01 · TASK-0507 · Created (phase P0.206).
