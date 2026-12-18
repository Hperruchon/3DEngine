---
id: 0565
title: The print measures of the geometry - the thinnest wall of a body and the smallest gap between two bodies
status: Active
phase: K30a
opened: 2026-12-18
depends-on: [0537]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0083, 0089, 0112, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0215, 0226, 0231, 0235, 0245, 0246, 0249, 0250]
writes:
  create:
    - tasks/TASK-0565-the-print-measures-of-the-geometry.md
    - docs/adr/0250-the-print-measures-of-the-geometry.md
    - Engine.Core/Queries/CheckPrintMeasuresQuery.cs
    - Engine.Core/Queries/CheckPrintMeasuresQueryHandler.cs
    - Engine.Tests/Queries/CheckPrintMeasuresTests.cs
  modify:
    - tasks/TASK-0565-the-print-measures-of-the-geometry.md
    - docs/adr/0250-the-print-measures-of-the-geometry.md
    - docs/adr/README.md
    - Engine.Core/Hosting/HandlerCatalog.cs
    - docs/diagnostics.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0565 — The print measures of the geometry: the thinnest wall of a body and the smallest gap between two bodies

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K30a. ADR-0213 item 10 (Q6 A of the owner, 2026-12-05) makes the thinnest wall of a body and the smallest gap between two
bodies into checks with the class "guaranteed from the nominal geometry". On 2026-12-18 the owner ordered autonomous work on the
roadmap; the session takes the recommended option for each choice and records the options in ADR-0250.

## Goal

A query gives the thinnest wall of each body and the smallest gap between two bodies, with the bodies that each measure covers.

## Scope (in)

1. The query `CheckPrintMeasures` and its answer (ADR-0250 items 1, 2, 5 and 6).
2. The search of the thinnest wall, exact on rationals (items 3 and 4).
3. The limit of the work (item 7).

## Scope (out)

- The pass or the fail against a limit of a requirement: row K30b.
- The print orientation, the supports and the overhangs (ADR-0213 item 10).
- A line in the window. No row asks for one yet.

## Acceptance criteria

- [x] The floor under a pocket is the thinnest wall of a plate, with its points
      (`CheckPrintMeasuresTests.The_Thinnest_Wall_Of_A_Plate_With_A_Pocket_Is_Its_Floor`).
- [x] The air between two teeth is no wall (`CheckPrintMeasuresTests.The_Air_Between_Two_Teeth_Is_No_Wall`).
- [x] Two pieces that meet at a sharp edge give no wall
      (`CheckPrintMeasuresTests.Two_Pieces_That_Meet_At_A_Sharp_Edge_Give_No_Wall`).
- [x] The smallest gap names its two bodies, a contact counts apart, and `bodyIds` chooses the bodies
      (`CheckPrintMeasuresTests.The_Smallest_Gap_Names_Its_Two_Bodies_And_A_Contact_Counts_Apart`).
- [x] A wall at a hole and a mesh body have their marks
      (`CheckPrintMeasuresTests.A_Wall_At_A_Hole_Is_Exact_For_Its_Facets_And_Has_Their_Mark`,
      `CheckPrintMeasuresTests.A_Mesh_Body_Has_Its_Wall_With_The_Mark_Of_A_Mesh`).
- [x] A pair undecided at the depth limit makes the answer incomplete
- [x] A pair with air between its pieces is apart and leaves the answer complete
      (`CheckPrintMeasuresTests.A_Pair_Undecided_At_The_Depth_Limit_Makes_The_Answer_Incomplete`).
- [x] A list that is not valid is refused (`CheckPrintMeasuresTests.A_List_That_Is_Not_Valid_Is_Refused`).
- [x] An injection for each new rule makes a named test fail, or the ledger says that no test fails (nine injections, ledger
      entry v0.549).
- [ ] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Progress

- 2026-12-18: opened under the autonomous order of the owner.

## Outcome

Status: Done · v0.549

## Method

Mechanical: the parse of the list, the preparation of the bodies and the gap reuse the pair check; the walk of the tree follows
            the gap search of ADR-0206 item 2.
Judgement:  the definition of a wall (three conditions and the rule of the pieces that meet), the best-first search with the
            rule "apart", and the mark of an incomplete answer, in place of a sampled ray method (ADR-0250, C2).
Weakest:    condition 3 (no piece crossed) and the rule "apart" at a split have no test that fails without them; the time on
            the lamp support case is 34 seconds. The ledger entry gives each.
Self-review: I read the whole diff before the commit. I found and corrected: a comment of a test that gave a wrong floor, a test
            that read the order of the two points, a test that the first pair of the gap passed by chance, citations of
            ADRs whose affects do not name the new files (the citation gate), and a depth-first search that passed the work
            limit on a real bracket (found by a probe, replaced by the best-first search).
