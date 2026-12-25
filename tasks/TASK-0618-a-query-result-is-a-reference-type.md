---
id: 0618
title: The result of a query is a reference type, so a failed query gives no value
status: Done
phase: P0.250
opened: 2026-12-20
depends-on: [0617]
governed-by: [0002, 0004, 0008, 0015, 0016, 0019, 0025, 0112, 0114, 0180, 0181, 0185, 0188, 0189, 0190, 0191, 0198, 0202, 0204, 0206, 0227, 0228, 0236, 0244, 0245, 0247, 0249, 0262, 0263, 0265, 0266, 0267, 0274, 0275, 0276, 0278]
writes:
  create:
    - tasks/TASK-0618-a-query-result-is-a-reference-type.md
    - docs/adr/0278-a-query-result-is-a-reference-type.md
    - Design.Tests/Queries/QueryResultShapeTests.cs
  modify:
    - tasks/TASK-0618-a-query-result-is-a-reference-type.md
    - tasks/TASK-0617-a-failed-command-releases-its-solids.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Client.App.Tests/BodyPlaceTests.cs
    - Client.App.Tests/FaceDragTests.cs
    - Client.App.Tests/MeshToolTests.cs
    - Client.App.Tests/ShelfLoopWindowTests.cs
    - Design.Cli/JsonRenderer.cs
    - Design.Contracts/QueryResult.cs
    - Design.Core/DocumentSession.cs
    - Design.Core/Preview/PreviewDifferences.cs
    - Design.Core/QueryBus.cs
    - Design.Tests/Assembly/BookcaseCaseTests.cs
    - Design.Tests/Assembly/BookcaseModuleCase.cs
    - Design.Tests/Assembly/BookcaseScenarioTests.cs
    - Design.Tests/Commands/BodyNameAndVisibilityTests.cs
    - Design.Tests/Commands/BooleanJointTests.cs
    - Design.Tests/Commands/DesignDebtTests.cs
    - Design.Tests/Commands/HoleCommandTests.cs
    - Design.Tests/Commands/InstanceTests.cs
    - Design.Tests/Commands/JointFollowTests.cs
    - Design.Tests/Commands/MakeIndependentTests.cs
    - Design.Tests/Commands/PatternTests.cs
    - Design.Tests/Commands/PlaceBodyTests.cs
    - Design.Tests/Commands/PrimitiveSizeTests.cs
    - Design.Tests/Commands/RotateCommandTests.cs
    - Design.Tests/Commands/UnionIntersectCommandTests.cs
    - Design.Tests/DocumentSessionConcurrencyTests.cs
    - Design.Tests/DocumentSessionReentryTests.cs
    - Design.Tests/Features/GetFacesTests.cs
    - Design.Tests/Geometry/NativeCommandSmokeTests.cs
    - Design.Tests/Http/DesktopSurfaceTests.cs
    - Design.Tests/Import/StlImportTests.cs
    - Design.Tests/Queries/DocumentListQueryTests.cs
    - Design.Tests/Queries/GetBoundingBoxQueryTests.cs
    - Design.Tests/Queries/MeasureQueryTests.cs
    - Design.Tests/QueryBusTests.cs
    - Design.Tests/Scenarios/ScenarioHarness.cs
    - Design.Tests/Sketch/ChainRebuildTests.cs
    - Design.Tests/Sketch/CurveProfileTests.cs
    - Design.Tests/Sketch/DatumTests.cs
    - Design.Tests/Sketch/ExtrudeDistanceTests.cs
    - Design.Tests/Sketch/ExtrudeTests.cs
    - Design.Tests/Sketch/FaceGoneTests.cs
    - Design.Tests/Sketch/RebuildTests.cs
    - Design.Tests/Sketch/SketchReferenceTests.cs
    - docs/adr/README.md
    - eng/bookcase-compare/Program.cs
  forbid: []
---

# TASK-0618 — The result of a query is a reference type, so a failed query gives no value

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E13 of the codebase review of 2026-09-30 (R-0028): `QueryResult<T>.Result` has the type `T?`. For a value type as
`Aabb`, a failed query gave `default(T)`, a box of zeros, and the compiler did not make the caller check it. The owner chose on
2026-12-20 (answer Q4 A) that `QueryResult` gives no value when it has an error, so the compiler makes each caller check. The
answer approves the change of the public shape of `Design.Contracts`.

## Goal

A failed query gives null for each result type, and a read of `Result` with no check does not compile.

## Scope (in)

1. The constraint `where T : class` on `QueryResult<T>` and on each generic method that gives one.
2. Each caller of `GetBoundingBox`: it asks for `object` and reads the `Aabb` with a pattern or a cast.
3. `QueryResultShapeTests`, and ADR-0278.

## Scope (out)

- The handlers, the wire and the JSON of the hosts: they do not change.

## Acceptance criteria

- [x] `QueryResult`, `QueryBus.Query` and `DocumentSession.Query` take a reference type only.
- [x] A failed query of a box gives null.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes on the
      branch.

## Outcome

ADR-0278 adds the constraint. The two callers in the code (`PreviewDifferences` and `eng/bookcase-compare`) read the box with a
pattern, so a failed query gives no box. About 45 callers in the tests use a cast after their check of `Error`.

## Method

Each `Query<Aabb>` became `Query<object>`; the build listed each read of the result, and each read got a pattern or a cast.

Self-review: I read the whole diff before the commit. It found a blank line after a comment in `JsonRenderer`; it is removed.

## Progress

- 2026-12-20: the constraint, the callers, two tests, one injection (the constraint out of `QueryResult`: the test of the shape
  failed), ADR-0278, entry v0.602. Records the green run of TASK-0617. Closed at
  v0.602.
- 2026-12-20: run 50563567951 of the branch (`26442d7f`) passed at attempt 1; merged to `main` at `15d16b0b` (TASK-0619).
