# Project files on the phone (R34)

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

- Date: 2026-12-04. TASK-0508, phase R34, register entry R-0056. Written by the phone lane, after R35.
- Answers: on 2026-12-04 the owner answered "a a a a": Q1 A, Q2 A, Q3 A and Q4 A. ADR-0205 records them.
- Status: a proposal. Not a rule. ADR-0205 is the rule.

## 1 The question

Row R34: "The phone opens and saves a project file through the document picker of Android, which gives a content address and not
a path. The home screen of the phone gets 'Open project' and 'Save' as the desktop has them (P9g). Its ADR decides how a content
address takes the place of a folder." The owner answered "give the phone project files" on 2026-11-26.

## 2 The facts

Each fact was read in the repository or in the source of SDL on 2026-12-04. The facts about SDL come from the branches `main` and
`release-3.2.x` of libsdl-org/SDL; parts of two files were read from a summary only, and are marked "(summary)".

1. On the desktop the project file is the journal of the session. `DocumentJournal` holds the file open with `FileMode.CreateNew`
   and appends each commit. So the file is always up to date, and the desktop has "Save as...", not "Save" (ADR-0102, ADR-0174
   item 4). "Save as..." refuses a file that exists.
2. On the phone `PhoneFiles.HasFolder` is false and `Open` refuses each path, so the home screen shows "Import STL..." and "New
   part" only (ADR-0102 item 9).
3. A content address (`content://...`) is not a path. `DocumentJournal` cannot append to it through `FileStream`.
4. `Window.LoadFile` and `Window.WriteFile` read and write a content address through `SDL_IOFromFile`, which sends a path that
   starts with `content://` to `Android_JNI_OpenFileDescriptor`. The phone already reads a chosen STL file this way, and the
   export of a sheet writes one (ADR-0170 item 3). Mode "wb" truncates the file ("wt") (summary).
5. `SDL_ShowSaveFileDialog` works on Android: the Java side uses `Intent.ACTION_CREATE_DOCUMENT` (summary), so the person chooses
   a folder or a service, and Android makes a new empty document. In `release-3.2.x` SDL does not give the default location to
   Android, so the dialog does not propose a name.
6. SDL keeps a lasting permission (`takePersistableUriPermission`) only for a folder, not for a file. So a content address of a
   file is usable while the app runs, and probably not after a new start of the process. No run on the phone showed it.
7. Android can end the process of an app in the background with no notice. R-0088 holds four failed creates of the activity.

## 3 The recommended model

1. **A working copy.** "Open project..." reads the bytes of the chosen file through SDL, checks them as the desktop checks a file
   (ADR-0030 item 5), and writes them to a private file in the folder of the app. The session opens that private file, and its
   journal appends there, as on the desktop. The content address is the "origin" of the private file.
2. **Save.** "Save" writes the bytes of the private file to its origin through SDL, after the last commit, with no dialog. A new
   part has no origin, so its first "Save" is "Save as...": the save dialog of Android gives the origin.
3. **The background.** When the app goes into the background, the phone writes the private file to its origin too, so a process
   that Android ends loses no saved work.
4. **The home screen.** "Open project...", "Import STL..." and "New part". The file menu on the file name gets "Save" and "Save
   as...". No recent projects in this phase (fact 6).
5. **No change of `Engine.Contracts`, of `Engine.Core` or of a command.** The model is a client of the existing session: the
   change is in `PhoneFiles`, the phone host and the panel.

## 4 What the model costs

About 2 days. The tests give the dialogs as samples, as for the desktop. The step on the phone needs the owner: open a file from
a folder of the phone, change it, save, close the app, and open it again.

## 5 The questions for the owner

Q1 · Where does the session write while a project is open?
- **A (recommended).** A private copy in the folder of the app, with its journal, as on the desktop; "Save" writes the copy to
  the content address.
- B. Only in memory; "Save" writes the content address. A crash loses all the work since the last save.
- C. The journal appends to the content address itself. Drive and other services may not permit an append; a failed write in
  the middle of a commit can damage the file.

Q2 · When does the content address get the bytes?
- **A (recommended).** At "Save", and each time the app goes into the background.
- B. At "Save" only.
- C. After each command. Slow on a service in the network, and each command waits.

Q3 · Recent projects on the phone?
- **A (recommended).** Not in R34. The person opens a project through the picker each time. A later phase adds Java code that
  keeps a lasting permission, and then the list.
- B. In R34, with that Java code now (about 1 more day, and a change of `MainActivity`).

Q4 · The file at the content address changed on another device between the open and the save (for example on Drive).
- **A (recommended).** The last save wins, with no check, as a text editor on the phone does.
- B. The phone keeps a hash of the bytes at the open, and "Save" refuses when the file changed; the person then uses "Save as...".

## 6 Out of this document

A share sheet of Android, a folder as a whole (a project with its assets in one folder), and the open of a project that an e-mail
or another app gives to the phone.
