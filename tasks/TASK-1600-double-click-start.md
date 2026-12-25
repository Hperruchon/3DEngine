---
id: 1600
title: A folder for Windows that starts with a double click
status: Done
phase: P0.276
opened: 2026-12-24
depends-on: []
governed-by: [0007, 0017, 0019, 0025, 0029, 0030, 0061, 0102, 0163, 0173, 0223, 0275, 0284, 0289, 0290, 0291]
writes:
  create:
    - tasks/TASK-1600-double-click-start.md
    - Client.Desktop/StartMessage.cs
    - Client.App.Tests/StartMessageTests.cs
    - Design.Tests/Pipeline/WindowsFolderTests.cs
    - eng/windows-folder/make-windows-folder.js
    - eng/windows-folder/check-windows-folder.js
  modify:
    - tasks/TASK-1600-double-click-start.md
    - Client.Desktop/Client.Desktop.csproj
    - Client.Desktop/DesktopHost.cs
    - Client.Desktop/DesktopSurface.cs
    - Client.Desktop/StartMessage.cs
    - Client.Desktop/Documentation/Running.md
    - Client.App.Tests/StartMessageTests.cs
    - Client.App.Tests/DesktopSessionTests.cs
    - Design.Tests/Pipeline/WindowsFolderTests.cs
    - eng/windows-folder/make-windows-folder.js
    - eng/windows-folder/check-windows-folder.js
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/roadmap.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Core/**
    - Design.Contracts/**
---

# TASK-1600 — A folder for Windows that starts with a double click

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.276 of `docs/design/order.md`, and part W4 of `docs/design/annex.md`, section 3. Today a person starts the desktop with
`dotnet run`, in a console. The project builds a console program, and a failed start writes its reason in that console only.

## Goal

One command makes a folder that starts the desktop with a double click, on a PC with no .NET and with no console window.

## Scope

In: the program with no console for win-x64, the message of a failed start, the command that makes and checks the folder, and the
shortcut in the folder.

Out: one file for other persons, the menu entry, the type of the `.3de` files, the French texts of a failed start, the second window
beside an open one and the notices of a package. B16.3, B16.4 and P0.278 do them. No setting of Windows changes.

## Acceptance criteria

- [x] A copy of the folder outside the repository starts with no `dotnet` on the path and opens a `.3de` file.
- [x] The start shows no console window.
- [x] A failed start shows a message when no program reads the error output.
- [x] The folder holds no 32-bit file, and the command fails when one is there.
- [x] The command downloads nothing.

## Outcome

See the ledger entry v0.633.

## Method

Mechanical: the publish for win-x64, and the reading of the headers of the libraries.
Judgement: the message box only when no program reads the errors, and the refusal of each file that the list does not hold.
Weakest: no PC without .NET was tried. A run by hand is the only proof of the real message box, that `Run` gives `StartMessage.Show`
to the sessions, that the command makes its list and its check, and that it removes its folder of work.

Self-review: another agent reviewed the first commit, started the program and planted 16 faults, of which 13 made no test fail. It
gave 2 high, 2 medium and 6 low findings. The same agent read the corrections and gave 1 medium and 5 low findings. Each fault of the
change is corrected. Two notes stay for B16.4 in the ledger: the zip, and a `.3de` file that a person drops on the program.
35 planted faults of 35 made a test fail.

## Progress

- 2026-12-25: done at v0.633.
- 2026-12-25: main taken at v0.632. The conflict was in `eng/test-floor.txt`: the counts of the two changes are added.
- 2026-12-25: a file that arrives in the old folder during the publish is kept (finding A of the second review).
- 2026-12-24: another agent reviewed the change. Its ten findings are corrected or named in the block "Method".
- 2026-12-24: the program, the message, the command and its check work on the PC of the owner.
- 2026-12-24: opened on the branch `p0276-double-click-start`, in the lane S2.
