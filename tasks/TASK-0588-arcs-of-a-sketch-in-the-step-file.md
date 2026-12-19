---
id: 0588
title: A band of an arc of the design is one cylindrical face between two arcs in the STEP file
status: Done
phase: K6f
opened: 2026-12-19
depends-on: [0587]
governed-by: [0004, 0048, 0070, 0083, 0269, 0270, 0271]
writes:
  create:
    - tasks/TASK-0588-arcs-of-a-sketch-in-the-step-file.md
    - docs/adr/0271-arcs-of-a-sketch-in-the-step-file.md
    - Engine.Tests/Export/StepArcTests.cs
  modify:
    - tasks/TASK-0588-arcs-of-a-sketch-in-the-step-file.md
    - tasks/TASK-0587-exact-cylinders-in-the-step-file.md
    - docs/adr/0271-arcs-of-a-sketch-in-the-step-file.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Core/Export/StepExport.cs
    - Engine.Core/Export/StepRings.cs
    - Engine.Tests/Export/StepArcTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - 3DEngine.App/**
---

# TASK-0588 — A band of an arc of the design is one cylindrical face between two arcs in the STEP file

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

K6e (ADR-0270) writes a whole ring of a cylinder as one cylindrical face. The side of an arc of an extruded sketch is a part of
the turn, so its facets stay planes. This row is the next slice of K6 under the autonomous order of the owner.

## Goal

A program that reads a STEP file of the engine shows a rounded corner, a slot end or a bulge as one cylindrical face.

## Scope (in)

1. The search of the bands, with their conditions (ADR-0271 items 1 and 2).
2. The arcs, the cylindrical face, and the loops of the faces that share the arcs (item 3).

## Scope (out)

- A band with more than four sides, the cone, the sphere and the torus.

## Acceptance criteria

- [x] A bulge and a bite are one cylindrical face between two arcs and two lines, with the sense `.T.` and `.F.`; a rounded
      corner has arcs that go the way of their circles; a slot with a hole has two bands and one ring (`StepArcTests`).
- [x] A box that cuts the bulge in two, and a notch in its rim, keep plane facets.
- [x] A curve that the facets do not follow gives no band.
- [x] In each file each edge is used twice, once in each direction.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.572

## Method

Mechanical: the arcs and the face from the curve of `KernelProjection.Curves`, through the writer of ADR-0070 and ADR-0270.
Judgement:  the conditions of a band, and the fallback to planes for each other set of facets (ADR-0271 item 2).
Weakest:    no program of another vendor read a file with a band; the tests read the text and check the topology. Six
            injections survived: one cycle, four runs, two planes, a vertex inside an arc, one turn of an arc, and the ring
            first. The two cut tests reach the first two before any other condition, and a later condition refuses the
            same set, so the six stay as guards.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after K6e. The bands, the arcs, seven new tests, thirteen injections, ADR-0271 and ledger entry v0.572.
  Records the green run of TASK-0587. Closed at v0.572.
- 2026-12-19: run 50413225573 of the branch (`71516c83`) passed on each job at attempt 1, and run 50414227304 of the merge
  `73bbaf65` on `main`. Entry v0.573 records them.
