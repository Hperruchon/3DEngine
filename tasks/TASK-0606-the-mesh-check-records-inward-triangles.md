---
id: 0606
title: A test records that the check of a mesh takes a closed mesh whose triangles face in
status: Done
phase: P0.239
opened: 2026-12-19
depends-on: [0605]
governed-by: [0197]
writes:
  create:
    - tasks/TASK-0606-the-mesh-check-records-inward-triangles.md
  modify:
    - tasks/TASK-0606-the-mesh-check-records-inward-triangles.md
    - tasks/TASK-0605-a-joint-on-a-faulted-datum-is-tested.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Tests/Export/PrintExportTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0606 — A test records that the check of a mesh takes a closed mesh whose triangles face in

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T208 (low) of the third codebase review of 2026-11-28. TASK-0498 made it smaller. Two parts stayed open: no test records
that the check of a mesh of ADR-0197 item 4 takes a closed mesh whose triangles face in, and no test has a write of the command
line that fails part of the way.

## Goal

A change of the choice "closed and oriented, in or out" fails a test.

## Scope (in)

1. `PrintExportTests.The_Check_Of_A_Mesh_Takes_A_Closed_Mesh_Whose_Triangles_Face_In`.

## Scope (out)

- The write of the command line that fails part of the way. It needs a file system that fails in a test.

## Acceptance criteria

- [x] The test passes, and with a check that refuses a negative signed volume it fails.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.590

## Method

Mechanical: the test computes the signed volume of each mesh and calls `StlExport.MeshFault`.
Judgement:  the test records the present choice; it does not decide that the choice is right.
Weakest:    the second open part of T208 stays.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.238 for finding T208. The test, one injection and ledger entry v0.590. Records the green run of
  TASK-0605. Closed at v0.590.
- 2026-12-19: run 50509523721 of the branch (`c6d758e2`) passed on each job at attempt 1. Entry v0.591 records it; the run of
  the merge on `main` follows in the next entry.
