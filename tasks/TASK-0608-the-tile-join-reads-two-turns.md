---
id: 0608
title: The join of the tiles reads two turns of a union, not each vertex
status: Done
phase: P0.241
opened: 2026-12-19
depends-on: [0607]
governed-by: [0057, 0076, 0089, 0112, 0198, 0206]
writes:
  create:
    - tasks/TASK-0608-the-tile-join-reads-two-turns.md
    - Engine.Tests/Queries/JoinedTilesTurnTests.cs
  modify:
    - tasks/TASK-0608-the-tile-join-reads-two-turns.md
    - tasks/TASK-0607-the-surface-gives-the-origin-of-a-body.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Kernel/KernelSolid.cs
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0608 — The join of the tiles reads two turns of a union, not each vertex

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E268 (medium) of the codebase review of 2026-12-06: the join of the tiles of ADR-0206 item 1 (`KernelSolid.JoinedTiles`)
read each vertex of a union to test it, and left and entered each edge of the two polygons at each join. A fan of triangles in
one plane, as the cap of a cylinder from an STL exporter, grows one polygon, so the cost grew with the square of its
triangles. The review measured 48.8 s for 16,000 triangles. The correction of the review: test the turns at the two ends of the
shared edge only, and count the join in the work, or give it the token.

## Goal

The join gives the same polygons as before, in less time on a large flat face of a mesh.

## Scope (in)

1. When the two polygons of a join are strict (each turn to the left), the test reads the turns at the two ends of the shared
   edge only; else it reads each vertex, as before.
2. When the union stays in the place of p, only the edges that change leave and enter the map of the edges.
3. A test that compares the polygons with the earlier join, kept in the test, on five solids.

## Scope (out)

- A count of the join in the work, and the token of cancellation. The join stays quadratic in the steps of its walk, with a
  smaller factor; E268 stays open in that part.

## Acceptance criteria

- [x] The polygons of the join are the polygons of the earlier join, vertex for vertex and in order, on five solids.
- [x] Each of three injections in the new test of the turns or in the new edges fails a test.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.592

## Method

Mechanical: the test keeps the earlier join as the reference and compares the polygons as text.
Judgement:  the condition "both polygons strict", which makes the two-turn test equal to the test of each vertex.
Weakest:    the time is a local measure on one computer in a Debug build; no test holds a time.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.240 for finding E268. The change, the test, four injections, a probe of the time and ledger entry
  v0.592. Records the green run of TASK-0607. Closed at v0.592.
- 2026-12-19: run 50513219616 of the branch (`437364c1`) passed on each job at attempt 1. Entry v0.593 records it; the run of
  the merge on `main` follows in the next entry.
