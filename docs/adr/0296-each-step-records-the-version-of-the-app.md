---
id: 0296
title: Each step of a saved project records the version of the app
status: Accepted
topic: Persistence
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0015']
amended-by: []
affects:
  - Design.Core/CommandBus.cs
  - Design.Core/Hosting/DesignHosting.cs
  - Design.Core/Persistence/EntryCodec.cs
  - Design.Api.Http/DesignHost.cs
  - Design.Cli/Cli.cs
  - Client.App/LocalSessionHost.cs
  - Design.Tests/Persistence/AppVersionTests.cs
  - Client.App.Tests/PhoneFilesTests.cs
  - Directory.Build.targets
enforced-by: Design.Tests/Persistence/AppVersionTests.cs
notes: Phase P0.274, TASK-0656. Another agent accepts it, because the information is only added (CLAUDE.md, section "Stop and ask").
---

# ADR-0296 — Each step of a saved project records the version of the app

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A step of a saved project records the geometry backend and its version, but not the version of the app. When an old project opens
with a fault, nobody can say which version of the app wrote the step. The plan changes the commands many times in the next
milestones (`docs/design/annex.md`, W2), so the record must exist before the first of these changes.

## Decision

1. **The member.** The line of a step holds `"app":"v0.622+d617d28f"` after `backend` and before `command`. The text is the version of
   the last entry of the ledger, the sign `+`, and the first eight characters of the commit. It ends with `.modified` when the build had
   files that were not committed. When git gives no commit to the build, the text `unknown` takes its place.
2. **Who gives it.** A host gives the text to `DesignHosting.CreateDefault`. The hosts are the one of the PC and of
   `design-api-http`, the one of the phone, and the command line. A session with no host writes no member, so its lines keep their bytes.
3. **Who writes the text.** `Directory.Build.targets` makes it at each build and gives it to the SDK of .NET as the informational version
   of `Design.Api.Http`, `Design.Cli` and `Client.App`. Each host reads the version of its own assembly. `AppVersionTests` compares it with
   the ledger. A build that finds no version in the ledger fails.
4. **The readers.** An open does not use the member and does not check it. The format version does not change, because the older
   engines also ignore it. A step keeps the text of the app that wrote it: an open and a save change no line.
5. **The Document does not hold it.** `LogEntry` and the other contracts do not change. A replay, a hash, a fork and a query do not see the
   version, so it can change no result.

## Alternatives considered

- **The version in the header.** The header is written one time, and many versions of the app can write steps in one project.
- **A member of `LogEntry` and a query that shows it.** No function needs it now. The file holds the text, so a later change can add
  the reader and migrate nothing.
- **A new format version.** v0.622 then refuses each new file, and the member changes nothing in the design.
- **The informational version that the SDK makes.** It gives the commit, but not the version of the ledger and not the mark.
- **A source file that the build makes.** Five gates refuse a source that MSBuild adds, because they read only the files of the repository.
- **One reader of the version in `Design.Core`.** `DeterminismCallGateTests` refuses reflection in the projects that write the log. So each of
  the three hosts has its own line.

## Consequences

**Good:** each fault of an old project names the build that wrote its step.

**Bad:** each line is about 30 bytes longer. Each build calls git three times, about 0.1 s in all, and the three projects and those that use them
compile again after a commit. No test holds the mark `.modified`, because a test cannot know the state of the files at the build.
A build of another copy of the sources, with no git, gives `unknown`.

## History

- 2026-12-25 · TASK-0656 · Written, and accepted by another agent that reviewed it.
