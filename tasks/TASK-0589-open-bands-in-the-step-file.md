---
id: 0589
title: A band of a cylinder that a cut along the axis opened is one cylindrical face in the STEP file
status: Done
phase: K6g
opened: 2026-12-19
depends-on: [0588]
governed-by: [0004, 0048, 0070, 0083, 0269, 0270, 0271, 0272]
writes:
  create:
    - tasks/TASK-0589-open-bands-in-the-step-file.md
    - docs/adr/0272-open-bands-in-the-step-file.md
    - Engine.Tests/Export/StepOpenBandTests.cs
  modify:
    - tasks/TASK-0589-open-bands-in-the-step-file.md
    - tasks/TASK-0588-arcs-of-a-sketch-in-the-step-file.md
    - docs/adr/0272-open-bands-in-the-step-file.md
    - docs/adr/0270-exact-cylinders-in-the-step-file.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Core/Export/StepExport.cs
    - Engine.Core/Export/StepRings.cs
    - Engine.Tests/Export/StepOpenBandTests.cs
    - Engine.Tests/Export/StepCylinderTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - 3DEngine.App/**
---

# TASK-0589 — A band of a cylinder that a cut along the axis opened is one cylindrical face in the STEP file

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

K6f (ADR-0271) writes a band of four sides as one cylindrical face when its arcs end at the radius. A cut along the axis ends
the arcs on a chord, so a shaft with a flat stays 40 or more plane faces. On 2026-12-19 the coordinator relayed to start this
row (option B) under the autonomous order of the owner.

## Goal

A program that reads a STEP file of the engine shows a shaft with a flat, or a hole that a slot opens, as one cylindrical face.

## Scope (in)

1. The move of the ends of the arcs to the circle, and its conditions (ADR-0272 items 1 and 2).
2. The test of ADR-0270 for a cylinder cut on one side (item 3).

## Scope (out)

- A cut that is not along the axis, the cone, the sphere and the torus.

## Acceptance criteria

- [x] A cylinder with a flat is one cylindrical face with each vertex on the circle and on the plane of the flat; a hole that a
      slot opens is one face of the sense `.F.`; each arc starts at the first direction of its circle and passes the side of
      the material (`StepOpenBandTests`).
- [x] A radius that the facets do not have gives no band.
- [x] In each file each edge is used twice, once in each direction.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.573

## Method

Mechanical: the point of the circle in two planes, with `+ - * /` and `sqrt`.
Judgement:  the move of a vertex of the kernel by up to the sagitta of a facet, and its limit (ADR-0272 items 1 and 2).
Weakest:    no program of another vendor read a file with a moved vertex. Two injections survived: the limit of the move and the
            check that the line is parallel to the axis; no shape of the engine reaches them now, so they stay as guards.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after K6f. The move, three new tests (one test of ADR-0270 moved here), seven injections, ADR-0272 and
  ledger entry v0.573. Records the green run of TASK-0588. Closed at v0.573.
- 2026-12-19: run 50416587868 of the branch (`093188c7`) passed on each job at attempt 1, and run 50417710642 of the merge
  `2f3cb893` on `main`. Entry v0.574 records them.
