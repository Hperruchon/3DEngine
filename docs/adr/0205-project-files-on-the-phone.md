---
id: 0205
title: Project files on the phone through a private working file
status: Amended
topic: Persistence, phone
date: 2026-12-04
supersedes: []
superseded-by: []
amends: ['0102']
amended-by: ['0605']
affects:
  - Client.App/PhoneFiles.cs
  - Client.App/ISessionHost.cs
  - Client.App/LocalSessionHost.cs
  - Client.App/ProjectFiles.cs
  - Client.App/SessionScreen.cs
  - Client.App/Window/WindowAction.cs
  - Client.App/Window/KeptWork.cs
  - Client.App/Window/SaveNotice.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.Android/PhoneHost.cs
  - Client.Android/MainActivity.cs
  - Client.App/StlOpening.cs
  - Client.App/WindowDispatch.cs
  - Client.App.Tests/PhoneFilesTests.cs
  - Client.App.Tests/KeptWorkTests.cs
  - Client.App.Tests/SaveNoticeTests.cs
  - Client.App.Tests/DesktopDocumentTests.cs
enforced-by: Client.App.Tests/PhoneFilesTests.cs
notes: Phase R34, TASK-0508. The owner answered Q1 A, Q2 A, Q3 A and Q4 A on 2026-12-04 ("a a a a"). No change of Design.Contracts, of Design.Core, of a command or of an event kind.
---

# ADR-0205 — Project files on the phone through a private working file

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R34 gives the phone the project files of the desktop (P9g, ADR-0102). Until R34 the phone had no document folder, so
ADR-0102 item 9 kept it to "Import STL..." and "New part", and R-0056 held the gap.

On the desktop the project file is the journal of the session: `DocumentJournal` holds the file with `FileMode.CreateNew` and
appends each commit, so the file is always up to date and the window has "Save as..." only. The document picker of Android gives
a content address (`content://...`), not a path. A `FileStream` cannot open it, so the journal cannot append to it. SDL reads and
writes a content address as one whole file (`Window.LoadFile`, `Window.WriteFile`), and mode "wb" truncates the file. SDL keeps a
lasting permission for a folder only, not for a file, so a content address of a file is usable while the program runs, and
probably not after a new start of the process. Android can end a program in the background with no notice (R-0088 holds four
failed creates of the activity).

These facts remove the obvious alternative, a journal on the content address (Q1 C): a provider such as Drive may not permit an
append, and a write that fails in the middle of a commit can damage the file. The proposal
`e4ded768:docs/proposals/2026-12-04-project-files-on-the-phone.md` gives the facts with their sources and the four questions.

## Decision

1. **A private working file (Q1 A).** "Open project..." on the phone reads the bytes of the chosen content address through SDL, at
   most 64 MiB, and writes them to a new working file in the private folder of the program (`<local data>/3DEngine/projects`).
   The check of ADR-0030 item 5 opens the working file in a scratch session. A file that the check refuses leaves the person with
   the window and its message, and its working file is deleted. An accepted file starts a new session that holds the working file
   as its journal, as on the desktop. The content address is the origin of the working file. A new part journals in the folder
   `unsaved` inside the private folder. One change of document waits for the next session: an open refuses while a new part is
   pending, and a new part refuses while an open is pending. The new session reads the origin again before it starts, because the document
   before it can write its last changes to the same file after the open. When nobody can read the origin then, it does not open, and the copy stays on the
   start screen.
2. **Save (Q1 A).** A document with an origin has "Save" after "Open project..." in the file menu and in the command line. "Save"
   reads the bytes of the working file in the serial section of the session and writes them to the origin, with no dialog. A
   failed write gives `E-IO-SAVE-FAILED` with the name of the file, and the origin stays. "Save as..." on the phone writes to the
   content address of the save dialog of Android, which is the origin from then on; a new part first moves its journal from the
   folder `unsaved` to a working file (ADR-0015 item 9). The top bar shows the name of the origin and no folder. "Save" with no
   origin is "Save as...". A write empties the shared file first, because a content address permits no replacement of a file. So the
   program reads the file again after the write and compares each byte. Only an equal content makes the document "saved". When the
   file already holds each byte, "Save" writes nothing.
3. **The background and the end (Q2 A).** The program writes the working file to its origin at the background, at the end of the program
   and before a change of document. This automatic write obeys three rules:
   - It does nothing when no change came after the last complete write, or after the open.
   - It first compares the origin with the last bytes that the program knows. If another program changed them, or if the program cannot
     read them, it does not write. When an earlier write of the program stopped, the origin can hold the beginning of the working file,
     and this is not a change of another program.
   - When it cannot write, a notice in the window gives the reason, in French or in English. The document stays "not saved", and the
     notice offers "Save as...". The same failure with no new change does not give a second notice. Another notice waits behind the
     first one, so the person reads each one.
4. **The working files stay (Q3 A for the list of recent projects).** The program keeps no list of recent projects, because SDL keeps no
   lasting permission for a file. A working file goes only when its origin holds it completely, or when it has no step. Each other one stays,
   also for a part that was never saved. The start screen offers these files with their name and their time ("Work that is not saved"). A person can
   delete one, after a question. A small file `<working file>.json` beside the working file gives the origin, its last known bytes and the
   last complete write, each as a SHA-256. The program changes this file before each write starts, also before a write to another address, because two addresses
   can be one file. So a stop in the middle of a write leaves a
   working file that the next start offers.
5. **The last save wins (Q4 A).** "Save" writes the origin with no check of a change on another device, as a text editor on the
   phone does. This rule is for the order of a person only. An automatic write obeys item 3.
6. **A content address keeps its name.** "Export STL..." writes a content address through SDL, as the export of a sheet does
   (ADR-0170 item 3). A content address gets no extension, because the dialog of Android made the document with its name.
7. **The desktop does not change.** `IDocumentFiles` gets `Origin`, `SaveTo` and `Save` with the desktop behaviour as the default:
   no origin, and "Save as..." moves the journal.
8. **No contract change.** No command, no event, no diagnostic code and no field of `Design.Contracts` is new. The phone is a
   client of the existing session.
9. **The shown name of a content address.** The provider of the downloads gives an address with a number and no name
   (`content://.../document/8409`, the run of 2026-12-21). So the phone asks the provider for the column `_display_name` of the
   address (`StlOpening.ContentName`), and the name of the address is the last segment only when the provider gives no name. The
   origin reads its name one time, at the start of its session, because the top bar reads the name at each frame.
10. **A kept document keeps its working file.** A session that takes the document of an earlier session of the process (ADR-0219
    item 2) takes its files too.
11. **A write at the pause of the activity.** SDL holds the thread of the session while the activity is paused, so the
    session sees the background only when the person returns. Android can end a paused program before that return. So the
    pause of the activity writes the document to its origin, on the thread of the activity, before SDL pauses (the run of
    2026-12-21). A lock in the phone host holds the write at the pause and each change of the document, so the pause
    never writes a document that a session disposes. A lock in `PhoneFiles` makes each write to a content address serial. The writes of item 3 stay.
12. **A damaged end.** The open of a file with a damaged end cuts it, in the working file only. A notice says that the last change is lost.
    The origin keeps its bytes until the person changes the document or orders a save.

This record amends ADR-0102 item 9.

## Consequences

**Good:** a person opens, changes and saves a project on the phone from a folder of the phone or from a service such as Drive. A
commit is safe in the working file at once, as on the desktop, and the background writes the origin, so a program that Android
ends loses no work. "Saved" means that the program read each byte again in the file.

**Bad:** the phone writes the whole file at each save and at each background, which is slow for a large project on a service in
the network, and it now reads the file two times for each write. A change on another device between the open and "Save" of the person is
lost (item 5). A change that comes between the comparison and the write is lost too, because a content address has no lock. A service that
gives its old bytes after a good write leaves the document "not saved". After a new start of the program, Android can refuse the write to the
origin of a kept file, and the person then uses "Save as...". Kept files take room until the person saves or deletes them. The person opens a
project through the picker each time.

**Next:** R-0056 closed at v0.621, after the run of step 17 on the S23 Ultra on 2026-12-21. A list of recent projects needs a lasting permission of a
file, which is Java code in `MainActivity`: a later row, if the owner asks for it.

## History

- 2026-12-04 · TASK-0508 · The record, with the answers of the owner of 2026-12-04.
- 2026-12-21 · TASK-0508 · The affects field names `MainActivity.cs`, `StlOpening.cs` and `WindowDispatch.cs` (ADR-0238). Items 9 and 10, from the merge onto `main` after ADR-0219 and the run of the phone of 2026-12-21. Item 11, from the same run.
- 2026-12-25 · TASK-1206 · ADR-0605 item 6 amends item 4: the results of the calculations are in another private folder, which the start keeps.
- 2026-12-25 · TASK-0665 · Findings V251, V252 and V253 of the codebase review of 2026-12-25. Items 2 to 5 and 10 change, and item 12 is new. Before, a failure was only in the log, the pause wrote each time with no comparison, and the start deleted the working files.
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
