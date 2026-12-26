---
id: 0224
title: "Open project..." shows project files only, an STL file goes to "Import STL...", and a failed open says what to do
status: Accepted
topic: Persistence, clients
date: 2026-12-08
supersedes: []
superseded-by: []
amends: ['0106']
amended-by: []
affects:
  - Client.App/ProjectFiles.cs
  - Client.App/SessionScreen.cs
  - Client.App/Window/FileMessages.cs
  - Client.App.Tests/ProjectPathTests.cs
  - Client.App.Tests/StlOpenTests.cs
enforced-by: Client.App.Tests/ProjectPathTests.cs
---

# ADR-0224 — "Open project..." shows project files only, an STL file goes to "Import STL...", and a failed open says what to do

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0106 (P0.137, the order of the owner of 2026-11-09) gave the dialog of "Open project..." the first filter "Project or
STL", and sent an STL file from that dialog to the import. The review of the owner on the PC
(`e4ded768:docs/proposals/2026-12-04-owner-review-pc.md`, item 7) found the open of a project confusing, "because the visible workflow
appeared to expect an STL". It asks to separate "Open project" from the import of geometry, to show the supported formats in
the file chooser, and to explain a failure with no knowledge of the internal commands.

On 2026-12-05 the owner answered Q5 with A: "Open project..." shows project files only, and the import takes the STL files
(ADR-0213 item 9). Row R41 builds it. G12 item 6 A of 2026-12-06 adds that this record also decides the open of a project on
the phone, which R34 builds.

Before this record a failed open gave the message of the engine. Each failure of the check of a file has the code
`E-IO-LOAD-FAILED`, and some messages name a command of the log, for example "The entry of version 1 (CreateBox) does not
bind". After a failed open of a project, "Choose another file" opened the dialog of an STL file.

## Decision

1. **One kind for each action (amends ADR-0106 item 1).** "Open project..." opens the dialog of the system with one filter, the
   project with `3de`. "Import STL..." keeps its one filter, the STL file with `stl`. Each dialog keeps the purpose that the
   window gives it (ADR-0102 item 2); the host does not change an open into an import (amends ADR-0106 item 2).
2. **The names of the filters give the format.** The project filter is "3DEngine project (.3de)" and the STL filter is "STL
   file (.stl)", in the open, the import, "Save as..." and "Export STL...".
3. **An STL file chosen as a project.** A person can type the name of an STL file in the dialog of the open. The window refuses
   it before the check of the engine, with the words "<name> is an STL file, not a project. To make a new part from it, use
   "Import STL..."". No project opens and no import waits.
4. **A failed open says what to do.** The message of the home screen and the line of the document give one sentence of what
   happened and one of what to do, with no name of a command of the log. The code stays under the message. The window
   chooses the words from what it knows: a file that is not in its folder any more, a file that another program or window
   holds, another open in progress, and each other failure ("not a project that this version of 3DEngine can open, or the
   file is damaged"). The message of the engine goes to the error output, for a diagnosis. After a refused open of a project,
   "Choose another file" opens the dialog of a project again; after a refused import, the dialog of an STL file.
5. **The phone (for R34).** The document picker of Android filters by MIME type, and a file `.3de` has no type of its own.
   So R34 shows each file in the picker of "Open project", and the host applies items 3 and 4 to the name of the chosen
   document: a name that ends with `.stl` gets the words of item 3, and a document that fails the check gets the words of
   item 4. "Import STL..." on the phone keeps its picker. R34 amends this item when it builds it.
6. **No contract change.** The filters, the words and the choice of the dialog are in the client. No command, no event and no
   code is new.

## Alternatives considered

- **Keep "Project or STL" first (Q5 B).** The owner took A.
- **Send an STL file from the open to the import, with one filter.** A person who types an STL name gets a new part with no
  word of why. The separation of the two actions is the request of the review.
- **Choose the words from the message of the engine only.** The window has better facts for two cases (a file that is not
  there, an STL name), and a match on one more phrase of the engine is small. A new code for each failure of the check would
  change the registry of codes for a client need.
- **Rename "Import STL..." to "Import...".** Q5 A says "Import...". The label keeps "STL", because the review asks to show the
  supported formats, and STL is the only format of the import.

## Consequences

**Good:** the dialog of the open shows only what it opens, and each filter names its format. A failed open tells the person
what happened and what to do, in words, and "Choose another file" goes back to the same kind of file.

**Bad:** the words of item 4 depend on two phrases of the messages of the engine, "cannot be held" and "already in progress".
A change of those messages gives the general words; `ProjectPathTests` holds the held file on Windows, because on Linux
and macOS the lock of a journal is advisory (ADR-0015 item 13) and a second open of a held file succeeds there. The message of the engine is not on
the screen any more, so a diagnosis needs the error output.

**Next:** R34 builds item 5 on the phone. The owner checks the open on the PC.

## History

- 2026-12-08 · TASK-0536 · The record, with Q5 A of 2026-12-05; the label "Import STL...", the names of the filters and the
  words of items 3 and 4 are choices of the session.
- 2026-12-08 · TASK-0536 · Shipped at v0.520.
- 2026-12-26 · TASK-0677 · Row B2.10 removes the old start page. The affects field names the file of the messages.
