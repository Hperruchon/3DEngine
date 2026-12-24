---
id: 1600
title: A folder for Windows that starts with a double click
status: Active
phase: P0.276
opened: 2026-12-24
depends-on: []
governed-by: [0007, 0017, 0019, 0025, 0029, 0030, 0061, 0102, 0163, 0173, 0223, 0275, 0284, 0289, 0290, 0291]
writes:
  create:
    - tasks/TASK-1600-double-click-start.md
    - 3DEngine/StartMessage.cs
    - 3DEngine.ImageTests/StartMessageTests.cs
    - Engine.Tests/Pipeline/WindowsFolderTests.cs
    - eng/windows-folder/make-windows-folder.js
    - eng/windows-folder/check-windows-folder.js
  modify:
    - tasks/TASK-1600-double-click-start.md
    - 3DEngine/3DEngine.csproj
    - 3DEngine/DesktopEngineHost.cs
    - 3DEngine/DesktopSurface.cs
    - 3DEngine/StartMessage.cs
    - 3DEngine/Documentation/Running.md
    - 3DEngine.ImageTests/StartMessageTests.cs
    - 3DEngine.ImageTests/DesktopSessionTests.cs
    - Engine.Tests/Pipeline/WindowsFolderTests.cs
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
    - Engine.Core/**
    - Engine.Contracts/**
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

- [ ] A copy of the folder outside the repository starts with no `dotnet` on the path and opens a `.3de` file.
- [ ] The start shows no console window.
- [ ] A failed start shows a message when no program reads the error output.
- [ ] The folder holds no 32-bit file, and the command fails when one is there.
- [ ] The command downloads nothing.

## Progress

- 2026-12-25: main taken at v0.632. The conflict was in `eng/test-floor.txt`: the counts of the two changes are added.

- 2026-12-25: a file that arrives in the old folder during the publish is kept (finding A of the second review).
- 2026-12-24: another agent reviewed the change. Its ten findings are corrected or named in the block "Method".
- 2026-12-24: the program, the message, the command and its check work on the PC of the owner.
- 2026-12-24: opened on the branch `p0276-double-click-start`, in the lane S2.
