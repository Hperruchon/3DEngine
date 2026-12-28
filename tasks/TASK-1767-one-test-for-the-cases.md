---
id: 1767
title: One test runs the case files of the geometry, the joints and the routes
status: Done
phase: P0.568
opened: 2026-12-28
depends-on: []
governed-by: [0223, 0289, 0614, 0824, 0884, 0886, 0893]
removed-tests: [Design.Tests.Http.AgentRouteTests 4, Design.Tests.Http.PictureTests 1, Design.Tests.Joints.BallAndTurningSlideTests 7]
writes:
  create:
    - tasks/TASK-1767-one-test-for-the-cases.md
    - Design.Tests/Http/Cases/**
    - Design.Tests/Http/ServedHost.cs
    - Design.Tests/Scenarios/CaseFileTests.cs
    - Design.Tests/Scenarios/CaseRun.cs
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/design/lane/order.template.md
    - docs/design/order.md
    - docs/design/registry.md
    - docs/fr/ou-on-en-est.md
    - Design.Tests/Http/AgentRouteTests.cs
    - Design.Tests/Http/PictureTests.cs
    - Design.Tests/Joints/BallAndTurningSlideTests.cs
    - Design.Tests/Joints/Cases/**
    - Design.Tests/Persistence/OldProjectContent.cs
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
  forbid:
    - Client.*/**
    - Design.Core/**
    - Design.Api.Http/**
---

# TASK-1767 — One test runs the case files of the geometry, the joints and the routes

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

A new geometry, joint or route adds a case file and no C#. One theory finds each file with the member `run` and sends it to the real surface.

## Acceptance criteria

- [x] An unknown command, query, route, path or field fails, and so does a case that checks nothing or an answer that no line uses.
- [x] A refusal leaves the content as it was, and each project opens again with the same content.
- [x] The files JNT-01 to JNT-10 and JNT-24 run, and so do the refusals of web pages, of the open, of the save and of the picture.
- [x] The C# that they replace is deleted. The reviewed answers and planted errors did not change.
- [x] Step 9 of `docs/design/order.md` sends new geometry, joints and routes to a case file.

## Progress

- 2026-12-28 · Limit: a case cannot measure triangles, call a function inside the engine or wait for a window. These checks stay in C#.

## Outcome

Status: Done · the commit that closes this task · v0.915

## Method

Self-review: the diff was read. A lean limit with 1e-5 too much and an Origin `null` that passes made JNT-04, JNT-06, JNT-07 and both web page cases fail. A fresh reviewer tried 27 wrong inputs: none was grave. Ten of its eleven findings are corrected, and the header of `CaseRun.cs` states the last one (a planted error of an answer in prose).
