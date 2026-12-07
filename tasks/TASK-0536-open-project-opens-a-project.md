---
id: 0536
title: "Open project..." shows project files only, an STL file goes to "Import STL...", and a failed open says what to do
status: Done
phase: R41
opened: 2026-12-08
depends-on: [0535]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0085, 0086, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0110, 0111, 0114, 0116, 0120, 0124, 0127, 0129, 0130, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224]
writes:
  create:
    - tasks/TASK-0536-open-project-opens-a-project.md
    - docs/adr/0224-open-project-opens-a-project.md
  modify:
    - tasks/TASK-0536-open-project-opens-a-project.md
    - docs/adr/0224-open-project-opens-a-project.md
    - docs/adr/0106-open-project-shows-an-stl-file-too.md
    - docs/adr/README.md
    - 3DEngine.App/ProjectFiles.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.Home.cs
    - 3DEngine.ImageTests/ProjectPathTests.cs
    - 3DEngine.ImageTests/StlOpenTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0536 — "Open project..." shows project files only, an STL file goes to "Import STL...", and a failed open says what to do

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R41 of `docs/roadmap.md`. The review of the owner on the PC (`docs/proposals/2026-12-04-owner-review-pc.md`, item 7) found
the open of a project confusing. P0.137 (ADR-0106) made "Open project..." show "Project or STL" first and send an STL file to
the import. On 2026-12-05 the owner answered Q5 with A: "Open project..." shows project files only, and the import takes the STL
files (ADR-0213 item 9). G12 item 6 A of 2026-12-06: the ADR of R41 also decides the open of a project on the phone, which R34
builds.

## Goal

The dialog of the open shows only projects, each filter names its format, and a failed open says in words what happened and
what to do.

## Scope (in)

1. `ProjectFiles`: one filter for the open; the names of the filters with their extension; no change of an open into an
   import; an STL file chosen as a project is refused with the way to import it; the words of a failed open.
2. The host: each dialog keeps its purpose; the refusal of an open of a project tells the home screen so.
3. The home screen: "Choose another file" opens the dialog of the action that failed.
4. ADR-0224, which amends ADR-0106 items 1 and 2 and decides the open of a project on the phone for R34.
5. The tests of `ProjectPathTests` and `StlOpenTests`.

## Scope (out)

- The open of a project on the phone: R34 builds it (ADR-0224 item 5).
- A new diagnostic code for each failure of the check of a file.
- The label "Import STL...": it stays (ADR-0224, "Alternatives considered").

## Acceptance criteria

- [x] "Open project..." asks for one filter, "3DEngine project (.3de)", and "Import STL..." for "STL file (.stl)".
- [x] An STL file from the dialog of the open is refused with the way to import it; no project opens and no import waits.
- [x] A project whose log does not bind gives words that name no command, although the message of the engine names
      `CreateBox`; a moved project and a held project each give their own words.
- [x] After a refused open of a project, "Choose another file" asks for the open of a project.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes.

## Decisions

The owner decided the task (Q5 A). The session chose the label "Import STL..." in place of "Import...", the names of the
filters, the words of a failed open, and the decision for the phone (ADR-0224 item 5), as the recommended options. The owner
can change these choices.

## Outcome

Status: Done · commit (the merge of the branch r41-open-and-import) · v0.520

## Method

Mechanical: one filter for the open, the names of the filters, the removal of `PurposeOf` and of its theory, the flag of a
            project in `FileOutcome` and in the message of the home screen.
Judgement:  the words of a failed open, chosen from what the window knows and from two phrases of the engine; the label
            "Import STL..." in place of "Import..."; the decision for the phone (ADR-0224 item 5).
Weakest:    no person ran the dialog of the system with this change; the step of the host that gives the flag of a project to
            the home screen has no test, because it needs a window. The words depend on two phrases of the messages of the
            engine.
Self-review: the session read its own staged diff before the commit: the open, the refusal of an STL file before the check,
            the words of each failure, the message of the engine on the error output, and "Choose another file". It read
            ADR-0102, ADR-0106, ADR-0213 item 9 and ADR-0222, not each ADR of the field `governed-by`, which the gate
            computes from the write set. It found no fault.

## Progress

- 2026-12-08: opened. The code, ADR-0224 and the tests. The 37 tests of `ProjectPathTests`, `StlOpenTests` and
  `FileDialogStateTests` pass; the theory of `PurposeOf` (6 cases) goes with the method.
- 2026-12-08: five injections, each restored from its saved text and followed by a build, made the named test fail: the open
  with the STL filter too; no refusal of an STL file; the message of the engine on the screen; no words for a held file; and
  "Choose another file" that opens the import. The step of the host that gives the flag of a project to the home screen has
  no test, because it needs a window (ADR-0106, "Consequences").
- 2026-12-08: run 47941809175 of `bae4d00a` failed on Linux and macOS: a second open of a held project succeeded there, so
  the test of the held file got no refusal. The lock of a journal is advisory on those systems (ADR-0015 item 13), and the
  other tests of a held file assert the refusal on Windows only. The test now does the same, and ADR-0224 says so.
- 2026-12-08: run 47943979008 of `44154aa8` passed each of its 7 jobs in attempt 1. Closed at v0.520.
