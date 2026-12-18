---
id: 0572
title: The check of a screw reads the line of its axis through each body, with the holes on the axis and the material on it
status: Done
phase: K18
opened: 2026-12-18
depends-on: [0571]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0083, 0089, 0112, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0215, 0226, 0231, 0235, 0245, 0246, 0249, 0250, 0254, 0255, 0256]
writes:
  create:
    - tasks/TASK-0572-the-check-of-a-screw.md
    - Engine.Core/Queries/CheckScrewsQuery.cs
    - Engine.Core/Queries/CheckScrewsQueryHandler.cs
    - Engine.Tests/Queries/CheckScrewsTests.cs
    - docs/adr/0256-the-check-of-a-screw.md
  modify:
    - tasks/TASK-0572-the-check-of-a-screw.md
    - tasks/TASK-0571-a-screw-as-data.md
    - docs/adr/0256-the-check-of-a-screw.md
    - docs/CURRENT-STATE.md
    - Engine.Core/Fasteners/ScrewTable.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - docs/adr/README.md
    - docs/roadmap.md
    - eng/test-floor.txt
  forbid:
    - Engine.Kernel/**
---

# TASK-0572 — The check of a screw reads the line of its axis through each body, with the holes on the axis and the material on it

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K18, after P19 (TASK-0571, v0.555). The loop of the owner of 2026-12-18: the session takes the recommended option of each
design choice and records the options in the ADR.

## Goal

A query checks each screw: the class of each body on its axis, the engagement, the seat of the head and the tip.

## Scope (in)

1. The query `CheckScrews` (ADR-0256 items 1 and 6).
2. The holes on the axis, the material on the axis and the classes (items 2 and 3).
3. The tip and the head (items 4 and 5).

## Scope (out)

- A minimum engagement as a requirement.
- Mesh bodies.
- A view of the check in the window.

## Acceptance criteria

- [x] A screw through a clearance hole into a tapped hole passes (`CheckScrewsTests.A_Screw_Through_A_Clearance_Hole_Into_A_Tapped_Hole_Passes`).
- [x] A screw longer than a blind hole has a blocked tip (`CheckScrewsTests.A_Screw_Longer_Than_The_Blind_Hole_Has_A_Blocked_Tip`).
- [x] A screw into material or a wrong hole is an overlap, and clearance holes only give no engagement
      (`CheckScrewsTests.A_Screw_Into_Material_Or_A_Wrong_Hole_Is_An_Overlap`).
- [x] The head needs a smaller hole and room above the seat
      (`CheckScrewsTests.The_Head_Needs_A_Smaller_Hole_And_Room_Above_The_Seat`).
- [x] The class of a hole follows the table (`CheckScrewsTests.The_Class_Of_A_Hole_Follows_The_Table`).
- [x] A screw that is not in the Document is refused (`CheckScrewsTests.A_Screw_That_Is_Not_In_The_Document_Is_Refused`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.556

## Method

Mechanical: the query in the form of the other checks.
Judgement:  the classes from the diameter of the hole on the axis, and the material from exact crossings of the axis line
            (ADR-0256 items 2 and 3).
Weakest:    the check reads the axis line only (ADR-0256, Consequences).
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after P19 (v0.555). The query, six tests, ADR-0256 and ledger entry v0.556. Injections, each restored:
  six made a named test of `CheckScrewsTests` fail (no rule of the bottom, no check of the head span, no check of the hole at
  the seat, a wide tapped range, the shank of a countersunk screw from 0, and no check of the engagement). The last two made no
  test fail at first, so the task added an assertion and a scene. Two changes made no test fail, and the code keeps them with
  a reason: a walk that toggles in place of the side of the normal (no scene of the tests touches an edge), and no test of the
  parallel axis (ADR-0256, Consequences). The review of the walk found that at one place it must enter before it leaves; the
  order is corrected. Records the green run of TASK-0571. Closed at v0.556.
- 2026-12-18: attempt 2 of run 50330440611 of the branch (`9ad6fe46`) passed on each job; attempt 1 lost its macOS runner.
  TASK-0573 records it.
