---
id: 0493
title: The pair check of bodies with holes, with fewer pieces and a faster gap search
status: Done
phase: K24
opened: 2026-11-28
depends-on: [0492]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0057, 0060, 0076, 0089, 0112, 0180, 0181, 0182, 0185, 0188, 0191, 0192, 0194, 0195, 0196, 0198, 0200, 0206]
writes:
  create:
    - tasks/TASK-0493-the-pair-check-of-bodies-with-holes.md
    - docs/proposals/2026-11-28-the-pair-check-of-bodies-with-holes.md
    - docs/adr/0206-the-pair-check-of-bodies-with-holes.md
    - Engine.Kernel/SplitCount.cs
    - Engine.Tests/Queries/PairCheckWorkTests.cs
  modify:
    - tasks/TASK-0493-the-pair-check-of-bodies-with-holes.md
    - docs/proposals/2026-11-28-the-pair-check-of-bodies-with-holes.md
    - docs/adr/0206-the-pair-check-of-bodies-with-holes.md
    - Engine.Kernel/Bsp.cs
    - Engine.Kernel/KernelSolid.cs
    - Engine.Kernel/PlanarBoolean.cs
    - Engine.Core/Queries/NearestPoints.cs
    - Engine.Core/Queries/CheckInterferenceQuery.cs
    - Engine.Core/Queries/CheckInterferenceQueryHandler.cs
    - Engine.Core/Queries/CheckTravelQuery.cs
    - Engine.Core/Queries/CheckTravelQueryHandler.cs
    - Engine.Core/Queries/CheckAssemblyOrderQueryHandler.cs
    - Engine.Core/Queries/ExactSweep.cs
    - Engine.Core/Preview/PreviewDifferences.cs
    - Engine.Tests/Assembly/LampSupportCaseTests.cs
    - Engine.Tests/Http/ProposalAcceptTests.cs
    - Engine.Tests/Queries/CheckInterferenceQueryTests.cs
    - Engine.Tests/Queries/CheckTravelTests.cs
    - docs/adr/0182-the-pair-check-at-one-position.md
    - docs/adr/0188-the-accept-after-a-preview-and-the-group-in-the-log.md
    - docs/adr/0195-the-travel-of-a-pivot.md
    - docs/adr/0196-the-exact-sweep-of-a-slider.md
    - docs/adr/0200-the-order-of-assembly-along-the-axes.md
    - docs/adr/README.md
    - docs/diagnostics.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - 3DEngine.App/**
    - 3DEngine.Core/**
---

# TASK-0493 — The pair check of bodies with holes, with fewer pieces and a faster gap search

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K24: the bound of work of ADR-0182 item 8 refuses 8 of the 21 pairs of the lamp case. The row says that its ADR decides the
method. The method changes the time that one query can hold the session, so the first commit is a proposal with questions for the
owner, and the forbid holds the code until the answers.

## Goal

The pair check gives the class of each pair of the lamp case, with an ADR that decides the method.

## Scope (in)

1. The proposal `docs/proposals/2026-11-28-the-pair-check-of-bodies-with-holes.md`: the measures, a recommended method and the
   questions Q1 to Q3.
2. After the answers: the ADR, the code and the tests. The write set grows then.

## Scope (out)

- The order of K12 and K24: P0.202 (TASK-0492).

## Acceptance criteria

- [x] The proposal gives each fact with its source or its measure, and each question with a recommended option.
- [x] The owner answers Q1 to Q3, and the first commit after the answers records them.
- [x] `LampSupportCaseTests` gives the class of each pair.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

On 2026-11-30 the owner answered "Join tiles + box tree (Recommended)": the join of the pieces of a face in a copy for the check
and the travel (Q2 A), a tree of boxes built in a fixed order in the place of item 2 of the proposal, and a new bound from a new
measure that stays a count (Q3 A). Section 7 of the proposal records the answer. ADR-0206 holds the decision; the values of the
bound and the way of the count are choices of the session that the owner can change.

## Outcome

Status: Done · commit (the merge of the branch k24-pair-check) · v0.492

## Method

Mechanical: two probe tests that were not committed: the pieces of each body, a merge of the pieces that share an edge, and the
            time of the gap search for three pairs; on 2026-12-04 the same probes measured the join and the tree.
Judgement:  the recommended method of the proposal; the count of 100 splits as one test, the limit of 150,000 tests and of
            40,000 pieces; the sweeps that keep their limit of 100,000 (R-0089).
Weakest:    the times come from one run of a Debug build. No test shows that the check reads the joined copy and not the solid:
            the answer is the same, and only the time and the work change.

## Progress

- 2026-11-28: opened under the standing order of 2026-11-28, after P0.202; the proposal with the questions Q1 to Q3. Not merged
  before the answers.
- 2026-12-04: the answer of the owner of 2026-11-30 recorded in the proposal (section 7) and here, under the standing order of
  2026-12-04. The write set grows for the ADR, the code and the tests.
- 2026-12-04: ADR-0206, the code and the tests. The measures: the join takes the crossbar from 1,966 to 784 pieces in 264 ms;
  the 21 pairs of the lamp case need about 92,000 tests, at most 58,142 for the bracket and the knob (4.5 s, Debug build). The
  injections, each in the code of one rule: a join that keeps a turn to the right
  (`Triangles_Of_An_L_Join_Only_To_Convex_Polygons`), a tree that prunes each pair at the same distance and a search that does
  not stop at its count (`The_Tree_Gives_The_Pair_Of_The_Loop_Over_Each_Pair_Of_Pieces`), a split that does not stop at its
  limit (`A_Boolean_With_A_Count_Stops_At_The_Split_Past_The_Count`), booleans outside the count
  (`Two_Spheres_Apart_Need_Few_Tests_And_A_Check_Stops_At_Its_Limit`), no count of the pieces
  (`The_Bound_Of_The_Work_Comes_Before_The_Solid_Of_A_Mesh_Body`), shells outside the count
  (`The_Test_Of_The_Shells_Of_A_Mesh_Counts_In_The_Work_Of_The_Check`), and no count in a sample of the travel
  (`A_Sample_Whose_Tests_Pass_The_Limit_Refuses_The_Travel`). Each named test failed, with no compile error. The first form of
  the first injection was not caught by the plate with holes: the booleans split a convex piece by a line, so two of their
  pieces that share a whole edge always give a convex union; the test of the L was added for it.
- 2026-12-04: run 47240171294 of `bec9c9de` passed on each job, the compare of the determinism hashes too. Closed at v0.492.
