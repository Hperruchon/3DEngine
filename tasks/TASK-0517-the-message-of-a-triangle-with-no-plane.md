---
id: 0517
title: The message of a triangle with no plane
status: Done
phase: P0.213
opened: 2026-12-05
depends-on: [0516]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0182, 0188, 0191, 0192, 0194, 0200, 0206, 0210]
writes:
  create:
    - tasks/TASK-0517-the-message-of-a-triangle-with-no-plane.md
  modify:
    - tasks/TASK-0517-the-message-of-a-triangle-with-no-plane.md
    - Engine.Core/Queries/CheckInterferenceQueryHandler.cs
    - Engine.Tests/Queries/CheckInterferenceQueryTests.cs
    - docs/diagnostics.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0517 — The message of a triangle with no plane

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.213 of `docs/roadmap.md`. The measure of P0.209 (TASK-0514) found that 5 of the 17 Spiderbot files have triangles of zero
area. The pair check refuses such a mesh with `E-MESH-UNSUPPORTED`, and the message says that the triangles "do not close a
solid". That is not the cause, so a person looks for a hole that is not there. On 2026-12-05 the owner answered R-0091 Q2 with
A: a small P0 task corrects the message, after K27 (ADR-0210, section Context).

## Goal

A mesh with a triangle of zero area is refused with a message that names the triangle and its three points.

## Scope (in)

1. `CheckInterferenceQueryHandler`: before the solid of a mesh body, the first triangle whose three points are on one line
   gives the refusal, with the same code.
2. A test, and the line of the code in `docs/diagnostics.md`.

## Scope (out)

- A repair of the triangles: the engine does not change a mesh (anti-objective 9).
- The other queries that refuse a mesh body: they refuse each mesh body, with their own message.

## Acceptance criteria

- [x] A test of a closed mesh with a triangle of zero area gets `E-MESH-UNSUPPORTED` with the triangle and its three points in
      the message.
- [x] An injection that removes the test of the triangle makes the test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner decided the task (R-0091 Q2 A). The session chose the words of the message, the number of the triangle in the order
of the backend, and the points as the doubles of the backend. The owner can change these choices.


## Outcome

Status: Done · commit (the merge of the branch p0213-mesh-message) · v0.500

## Method

Mechanical: the test as the tests of a refused mesh in `CheckInterferenceQueryTests`.
Judgement:  the words of the message; the number of the triangle in the order of the backend; the scan before the solid.
Weakest:    no run on the Spiderbot files of the owner gives the new message yet; the test uses one cube.
Self-review: the session read its own staged diff (Progress); it moved the helper `Point`, which stood between the comment of
            `MeshSolid` and its method.

## Progress

- 2026-12-05: the code and the test `A_Mesh_With_A_Triangle_Of_Zero_Area_Is_Refused_With_The_Triangle_In_The_Message`. The backend
  keeps the triangle of zero area of the test, so the check reaches it. An injection that skips the test of the triangle made the
  test fail with no compile error, and the file was restored from its saved text.
- 2026-12-05: the self-review of the diff found that the new helper `Point` stood between the comment of `MeshSolid` and its
  method. Corrected: `Point` comes before that comment. The scan of the triangles is one cross product for each triangle, as
  the solid of the kernel computes each plane, so it adds no count of work.
- 2026-12-05: run 47550496236 of `8ce1469e` passed on each job. Closed at v0.500.
