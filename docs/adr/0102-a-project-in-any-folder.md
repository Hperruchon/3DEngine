---
id: 0102
title: The window opens and saves a project in any folder, through the dialogs of the system
status: Amended
topic: Persistence, clients
date: 2026-11-08
supersedes: []
superseded-by: []
amends: ['0030', '0083']
amended-by: ['0100', '0106', '0174', '0205', '0800']
affects:
  - Client.App/ProjectFiles.cs
  - Client.App/ISessionHost.cs
  - Client.App/SessionScreen.cs
  - Client.App/WindowDispatch.cs
  - Client.App/PhoneFiles.cs
  - Client.App/Window/WindowAction.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App/Ui/WindowUi.Fixed.cs
  - Client.App/Window/FileMessages.cs
  - Client.App/Ui/WindowUi.Panel.cs
  - Client.Vulkan/Window.FileDialog.cs
  - Client.Desktop/DesktopDocument.cs
  - Client.Desktop/DesktopSession.cs
  - Client.Desktop/DesktopSurface.cs
  - Client.Desktop/RecentProjects.cs
  - Client.App.Tests/ProjectPathTests.cs
  - Client.App.Tests/DesktopDocumentTests.cs
  - Client.App.Tests/FileDialogStateTests.cs
  - Client.App.Tests/NumericPadUiTests.cs
  - Client.App.Tests/StlNameTests.cs
  - Client.App.Tests/StlOpenTests.cs
enforced-by: Client.App.Tests/ProjectPathTests.cs
---

# ADR-0102 — The window opens and saves a project in any folder, through the dialogs of the system

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-11-08 the owner asked to use the desktop for a personal project, the entry hall shelf, with no command line and no
agent (phase P9g, TASK-0316). At v0.298:

- "Open file" on the home screen opened the dialog of the system for an STL file only, and each file of the dialog went to
  the STL import (ADR-0083 D1). No path of the window opened a `.3de` file from a dialog.
- A save and an open by name used one folder, `<documents of the account>/3DEngine` (ADR-0030 items 2 and 3), and the home
  screen gave the five newest files of that folder (ADR-0083 D6). The shelf is in another folder.
- "Save as" and "Export STL" took the name of a field of the panel and wrote into that one folder.
- A start with `--file` (P9f) opened a file in each folder, but it needs a terminal.

The owner answered the four questions of the task on 2026-11-08:

- **Q1 A.** The folder of a save: the save dialog of the system, in each folder.
- **Q2 A.** The recent rows: a list of the last eight paths that this desktop opened or saved, in a file of the local
  application data, not in a Document. A path that no longer exists leaves the list.
- **Q3 A.** A change of project while the document has no file and holds at least one command: a question with "Save
  as...", "Discard" and "Cancel". "Discard" leaves the journal in the folder of unsaved documents (ADR-0030 item 6).
- **Q4 A.** The phone is out of scope.

## Decision

1. **Two actions (amends ADR-0030 item 3 and ADR-0083 D1).** The home screen, the panel and the command line give "Open
   project..." and "Import STL..." as two actions. "Open project..." opens the dialog of the system with the filter
   "3DEngine project" and `3de`, in each folder; the path goes through the check of ADR-0030 item 5 and the next session
   of R14b. "Import STL..." keeps the behaviour of P9c. The panel has no name field: its file controls are "Open
   project...", "Save as...", "Export STL..." and "Import STL...". Each label ends with three dots, because it opens a
   dialog. ADR-0174 item 4 (TASK-0419) moves the four file controls to the file menu on the file name of the path line.
2. **The purpose of a dialog.** Each dialog of the system keeps the purpose that the window gives it (import, open of a
   project, save, export), and its result gives that purpose back. A late result of one purpose goes to that purpose only.
3. **Save as (Q1 A, amends ADR-0030 item 3).** "Save as..." opens the save dialog of the system with the filter `3de`, at
   the file of the project, or where the system chooses for a document with no file. The chosen path gets `.3de` when it
   has none. `DocumentSession.SaveAs` moves the journal there (ADR-0015 item 9): for a document with a file, the old file
   goes, as before. A target that exists is refused with `E-IO-SAVE-FAILED`, because the session does not replace a file.
4. **Export STL.** "Export STL..." opens the save dialog of the system with the filter `stl`, at the name of the project
   with `.stl`. The chosen path gets `.stl` when it has none. The line says "Exported", and the file of the project does not
   change.
5. **The question (Q3 A).** Before a change of project (an open, a recent row, a new part or an import) while the document
   has no file and holds at least one command, a window asks "Save as...", "Discard" or "Cancel". "Save as..." opens the
   save dialog, and the change follows a save; a closed dialog or a failed save drops it. "Discard" makes the change, and
   the journal stays in the folder of unsaved documents. "Cancel" drops the change.
6. **The recent projects (Q2 A, amends ADR-0083 D6).** The home screen gives the last eight projects that this desktop
   opened or saved, in each folder, with the name and the folder in the quiet colour; a tap opens the path. The list is the
   file `recent-projects.txt` beside the folder of unsaved documents, or the file of the setting `Desktop:RecentFile`. Each
   session that holds a file of a project adds it, from the window, an agent or the setting `file`. A failed read or write
   of the list stops nothing.
7. **The top bar.** The folder of the file of a project follows its name, in the quiet colour, cut at its start, where at
   least 48 pixels are left of the command line.
8. **The surface of an agent does not change.** `POST /document/save` and `POST /document/open` keep their names in the
   document folder of ADR-0030 item 2, and `DocumentFolder.Resolve` keeps its rules.
9. **The phone (Q4 A).** The phone opens and saves a project through a private working file whose origin is a content
   address of the document picker of Android (ADR-0205). A host with no files shows "Import STL..." and no project.
10. **No contract change.** No command, no event and no code is new.

## Consequences

**Good:** a person makes, saves, opens, changes and exports a project in each folder from the window only, and cannot take
the export for the save of the project.

**Bad:** "Save as..." on a document with a file moves that file, as before; a person who wants a copy must copy the file.
A save over a file that exists is refused, although the dialog of the system asked whether to replace it. The pictures of
the dialogs of the system need a person: the tests give their results as samples.

## History

- 2026-11-08 · TASK-0316 · The record, with the answers of the owner.
- 2026-11-09 · TASK-0316 · Shipped at v0.299; the row waits for the run of the owner.
- 2026-11-09 · TASK-0317 · Item 9: the register entry R-0056 holds the project file of the phone.
- 2026-11-09 · TASK-0314 · ADR-0100 item 6 amends item 7: the folder follows the file name only while the path is the
  document only.
- 2026-11-09 · TASK-0328 · ADR-0106 amends item 1: the dialog of "Open project..." shows "Project or STL" first, and an STL
  file chosen there goes to the import.
- 2026-11-19 · TASK-0419 · ADR-0174 item 4 amends item 1: the four file controls are in the file menu on the file name.
- 2026-12-13 · TASK-0551 · The code of this decision for the actions and the armed taps of the window moves from
  `SessionScreen.cs` to `WindowDispatch.cs` (ADR-0238), and the affects field names the new file. No decision changes.
- 2026-12-04 · TASK-0508 · ADR-0205 amends item 9: the phone has project files through a private working file.
- 2026-12-25 · TASK-1603 · ADR-0800 item 8 amends item 5: the question has its texts in the language files, and new words for "Discard"
  and "Cancel". The answers do the same as before.
- 2026-12-26 · TASK-0677 · Row B2.10 removes the old start page. The affects field names the file of the messages.
