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
    - Engine.Tests/Queries/QueryResultShapeTests.cs
  modify:
    - tasks/TASK-0618-a-query-result-is-a-reference-type.md
    - tasks/TASK-0617-a-failed-command-releases-its-solids.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - 3DEngine.ImageTests/BodyPlaceTests.cs
    - 3DEngine.ImageTests/FaceDragTests.cs
    - 3DEngine.ImageTests/MeshToolTests.cs
    - 3DEngine.ImageTests/ShelfLoopWindowTests.cs
    - Engine.Cli/JsonRenderer.cs
    - Engine.Contracts/QueryResult.cs
    - Engine.Core/DocumentSession.cs
    - Engine.Core/Preview/PreviewDifferences.cs
    - Engine.Core/QueryBus.cs
    - Engine.Tests/Assembly/BookcaseCaseTests.cs
    - Engine.Tests/Assembly/BookcaseModuleCase.cs
    - Engine.Tests/Assembly/BookcaseScenarioTests.cs
    - Engine.Tests/Commands/BodyNameAndVisibilityTests.cs
    - Engine.Tests/Commands/BooleanJointTests.cs
    - Engine.Tests/Commands/EngineDebtTests.cs
    - Engine.Tests/Commands/HoleCommandTests.cs
    - Engine.Tests/Commands/InstanceTests.cs
    - Engine.Tests/Commands/JointFollowTests.cs
    - Engine.Tests/Commands/MakeIndependentTests.cs
    - Engine.Tests/Commands/PatternTests.cs
    - Engine.Tests/Commands/PlaceBodyTests.cs
    - Engine.Tests/Commands/PrimitiveSizeTests.cs
    - Engine.Tests/Commands/RotateCommandTests.cs
    - Engine.Tests/Commands/UnionIntersectCommandTests.cs
    - Engine.Tests/DocumentSessionConcurrencyTests.cs
    - Engine.Tests/DocumentSessionReentryTests.cs
    - Engine.Tests/Features/GetFacesTests.cs
    - Engine.Tests/Geometry/NativeCommandSmokeTests.cs
    - Engine.Tests/Http/DesktopSurfaceTests.cs
    - Engine.Tests/Import/StlImportTests.cs
    - Engine.Tests/Queries/DocumentListQueryTests.cs
    - Engine.Tests/Queries/GetBoundingBoxQueryTests.cs
    - Engine.Tests/Queries/MeasureQueryTests.cs
    - Engine.Tests/QueryBusTests.cs
    - Engine.Tests/Scenarios/ScenarioHarness.cs
    - Engine.Tests/Sketch/ChainRebuildTests.cs
    - Engine.Tests/Sketch/CurveProfileTests.cs
    - Engine.Tests/Sketch/DatumTests.cs
    - Engine.Tests/Sketch/ExtrudeDistanceTests.cs
    - Engine.Tests/Sketch/ExtrudeTests.cs
    - Engine.Tests/Sketch/FaceGoneTests.cs
    - Engine.Tests/Sketch/RebuildTests.cs
    - Engine.Tests/Sketch/SketchReferenceTests.cs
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
answer approves the change of the public shape of `Engine.Contracts`.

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
