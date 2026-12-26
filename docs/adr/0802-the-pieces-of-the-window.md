---
id: 0802
title: The new window is made of pieces, and the old window can only become shorter
status: Accepted
topic: Clients, layout
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0027']
amended-by: []
affects:
  - Client.App/Window/**
  - Client.App/Ui/WindowUi.cs
  - Client.App/Ui/Theme.cs
enforced-by: Design.Tests/Governance/WindowPiecesGateTests.cs
notes: Row P0.289, TASK-1604. Section 5.1 of docs/design/order.md.
---

# ADR-0802 — The new window is made of pieces, and the old window can only become shorter

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The class `WindowUi` has 28 files, more than 10,000 lines, and fields that each file reads. Two lanes cannot change it at the same time.
Milestone 2 replaces each of its screens. Two complete windows with a switch between them are not permitted (`docs/design/order.md`, 5.1).

## Decision

1. **A piece.** Each file of `Client.App/Window/` holds one class with the name of the file: its state, its drawing and nothing else.
   Its test is `Client.App.Tests/<Name>Tests.cs`. A small type of the piece is nested in its class.
2. **The frame.** `WindowFrame` holds each piece. A piece never uses another piece, the frame or the head (item 4). A piece gets each
   other value as an argument. Drawing with no state that several pieces share is in `Ui/Theme.cs`.
3. **The actions.** `Window/WindowAction.cs` (before: `Ui/PanelAction.cs`) holds what a piece asks from the host. Each piece can use it.
   It holds only records and enumerations, with no value that changes.
4. **The head.** `Ui/AppWindow.cs` takes the input and holds the frame. `Ui/LibraryContext.cs` holds the fonts and the context of Dear
   ImGui. `Ui/WindowCommands.cs` gives the commands of the command line. The old window left with TASK-0683.
   `Client.App/Ui/` gets no new file.
5. **The library.** The files of `Client.App/Window/` can name the namespace `ImGuiNET`, as the files of `Client.App/Ui/` (ADR-0027
   items 1 and 8).
6. **The namespace.** The pieces keep the namespace `Client.App.Ui`. A namespace `Client.App.Window` hides the class `Client.Vulkan.Window`
   in the files of `Client.App`, and the build fails.
7. **The first piece.** `AssemblyMarks` draws the lines of the screws, and `WindowUi.Screws.cs` leaves.

## Consequences

**Good:** a row adds a new piece with no lock on the other pieces. The size of the old window only goes down.

**Bad:** the folder and the namespace of a piece have different names. A row that must change the old window must first remove the same
number of lines. The gate counts lines and names: longer lines pass. A state that a piece keeps in a static class of
`Client.App`, outside the two folders, passes too. A review must see both.

**Next:** the rows of `docs/design/order.md`, section 5.1, replace the other files, until B2.18.

## History

- 2026-12-25 · TASK-1604 · Accepted during the run (ADR-0289): another agent reviewed the record and the change.
- 2026-12-26 · TASK-0683 · Items 2 and 4 say what holds the pieces now: the old window and its list of files left.
