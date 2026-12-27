---
id: 1725
title: A tap finds each flat face that GetFaces names
status: Done
phase: P0.546
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0304, 0607, 0614, 0824]
writes:
  create:
    - tasks/TASK-1725-face-of-a-hollow-wall.md
  modify:
    - docs/**
    - tasks/TASK-1717-end-of-ribs.md
    - tasks/TASK-1725-face-of-a-hollow-wall.md
    - Design.Core/Sketch/FaceFinder.cs
    - Client.App/HollowPlan.cs
    - Client.App/RepeatPlan.cs
    - Design.Tests/Sketch/FaceFinderTests.cs
    - Client.App.Tests/MockUpTasksTests.cs
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
---

# TASK-1725 — A tap finds each flat face that GetFaces names
## Goal
`GetFaceAt` refused an outside wall of a hollow box that `GetFaces` names. Correct the shared cause one time.
Out of scope: a sketch on such a wall. It takes no datum (ADR-0607).
## Acceptance criteria
- [x] On a hollow box, a point on each flat face gives the name of `GetFaces`. The same after a lid cut, a hole and a round.
- [x] A point off each face gives the refusal.
- [x] The repeat tool makes ribs by hand on that wall, at the size of the PC and of the phone.
- [x] Old projects open with the same design. The saved form does not change.
## Method
- Cause: `FaceFinder` found the face and its name. Then it asked for the datum of that name, and a wall that a hollow makes has none.
  The point, the tolerance and the cut pieces were correct. Now the face has its name, and its frame is empty.
- `FaceFinder` also refuses a flat facet that a cut leaves of a round, as `GetFaces` does.
- Callers: `BodyActions.FaceAt` and `IsCurved`, `SketchActions.CreateOnFace`, and the hosts.
- Two workarounds in `HollowPlan` and `RepeatPlan` go away. They read the list of faces in place of `GetFaceAt`.
- The lid cut comes before the hole and the round in the test, because a lid cut refuses a body that has them.
- No ADR: ADR-0607 already says that such a wall takes no datum.
- Local runs: 1195 tests of the engine and 278 tests of the window pass. No run on the phone.
Self-review: the diff changes no check that says "good" and no saved form. A joint on such a wall has no test of its own.
## Outcome
Status: Done · the commit that closes this task · v0.863
