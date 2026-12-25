---
id: 0619
title: A read of the session gets a view of the Document that the end of the section closes
status: Done
phase: P0.251
opened: 2026-12-20
depends-on: [0618]
governed-by: [0004, 0005, 0008, 0010, 0015, 0016, 0018, 0019, 0020, 0021, 0024, 0025, 0028, 0033, 0037, 0045, 0048, 0054, 0060, 0070, 0076, 0083, 0089, 0092, 0112, 0142, 0143, 0144, 0145, 0147, 0153, 0159, 0160, 0161, 0164, 0165, 0169, 0177, 0179, 0180, 0181, 0182, 0183, 0185, 0187, 0188, 0190, 0191, 0192, 0193, 0197, 0198, 0200, 0203, 0204, 0206, 0211, 0217, 0220, 0226, 0227, 0231, 0235, 0237, 0240, 0242, 0244, 0245, 0246, 0247, 0249, 0251, 0254, 0255, 0258, 0262, 0263, 0264, 0265, 0269, 0270, 0271, 0272, 0274, 0275, 0276, 0278, 0279]
writes:
  create:
    - tasks/TASK-0619-a-read-of-the-session-gets-a-view.md
    - docs/adr/0279-a-read-of-the-session-gets-a-view.md
    - Design.Contracts/IDocumentView.cs
    - Design.Core/SectionView.cs
    - Design.Tests/DocumentSessionViewTests.cs
  modify:
    - tasks/TASK-0619-a-read-of-the-session-gets-a-view.md
    - tasks/TASK-0618-a-query-result-is-a-reference-type.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Client.App.Tests/ProposedSheetTests.cs
    - Design.Api.Http/WebSockets/EventBroadcaster.cs
    - Design.Api.Http/WebSockets/WireMessage.cs
    - Design.Contracts/Document.cs
    - Design.Core/DocumentSession.cs
    - Design.Core/Export/DxfExport.cs
    - Design.Core/Export/PdfExport.cs
    - Design.Core/Export/StepExport.cs
    - Design.Core/Export/StlExport.cs
    - Design.Core/Export/SvgExport.cs
    - Design.Core/Export/UrdfExport.cs
    - Design.Core/Features/Dependants.cs
    - Design.Core/Features/FeatureList.cs
    - Design.Core/IEventSink.cs
    - Design.Core/LogOrder.cs
    - Design.Core/Preview/DocumentFork.cs
    - Design.Core/Proposing/Proposals.cs
    - Design.Core/Queries/GetFreeMotionsQueryHandler.cs
    - Design.Tests/Assembly/BookcaseCaseTests.cs
    - Design.Tests/CommandBusTests.cs
    - Design.Tests/Commands/HoleCommandTests.cs
    - Design.Tests/Commands/InstanceTests.cs
    - Design.Tests/Commands/MakeIndependentTests.cs
    - Design.Tests/Commands/PatternTests.cs
    - Design.Tests/Commands/UnionIntersectCommandTests.cs
    - Design.Tests/Drawing/ViewCurvesTests.cs
    - Design.Tests/Drawing/ViewEdgesTests.cs
    - Design.Tests/Drawing/ViewEllipsesTests.cs
    - Design.Tests/Drawing/ViewPlaceTests.cs
    - Design.Tests/Export/StepArcTests.cs
    - Design.Tests/Export/StepCylinderTests.cs
    - Design.Tests/Export/StepExportTests.cs
    - Design.Tests/Export/StepOpenBandTests.cs
    - Design.Tests/Features/GetFacesTests.cs
    - Design.Tests/Features/KeptBooleanTests.cs
    - Design.Tests/Features/RegenerationTests.cs
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - Design.Tests/Queries/CheckAssemblyOrderTests.cs
    - Design.Tests/Queries/CheckInterferenceQueryTests.cs
    - Design.Tests/Queries/GetConnectorsQueryTests.cs
    - Design.Tests/Queries/MeasureQueryTests.cs
    - Design.Tests/Queries/SplitQueryTests.cs
    - Design.Tests/Sketch/DatumTests.cs
    - Design.Tests/Sketch/FaceGoneTests.cs
    - Design.Tests/Sketch/SketchReferenceTests.cs
    - docs/adr/README.md
  forbid: []
---

# TASK-0619 — A read of the session gets a view of the Document that the end of the section closes

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E19 of the codebase review of 2026-10-04 (R-0033): `DocumentSession.Read` gave the live Document and the writable
event sink, and a reference that left the section was a reader with no lock. The owner chose on 2026-12-20 (answer Q5 A) that a
read of the session gets a read-only view of the Document. The answer approves the change of the public shape of
`Design.Contracts`.

## Goal

A reference to the Document or to the events that leaves a read of the session throws at its next use, and a reader cannot
append an event.

## Scope (in)

1. `IDocumentView`, `IEventLog` and `SectionView`; the new signatures of `Read` and `ReadGeometry`.
2. The public functions of the engine that a reader calls with the view, and each caller in the tests.
3. `DocumentSessionViewTests`, and ADR-0279.

## Scope (out)

- A view of the backend that `ReadGeometry` gives (ADR-0279, Consequences).
- `DesignHost.Document` and `DesignKit.CreateQueryBus`, which the review named as other paths: `DesignHost.Document` is internal
  now, and only the session calls `CreateQueryBus` outside the tests.

## Acceptance criteria

- [x] A view, a collection, an enumerator, an indexer of the log and the events that leave the section throw at their next use.
- [x] A copy that the function makes stays valid.
- [x] `Read` gives the events with no `Append`.
- [x] A cache of the engine gives the same entry for a view and for its Document.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes on the
      branch.

## Outcome

ADR-0279 records the view. Two tests kept a live collection out of the section (`GetConnectorsQueryTests` and
`ProposedSheetTests`); the guard found them, and they now copy it.

## Method

The build listed each caller that gave the view to a function that takes a `Document`. A public function of the engine took the
view; a test of an internal function reads `SectionView.Live`.

Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-20: the view, the events, four tests, two injections (no close of the view at the end of the section: the test of a
  reference that leaves failed; the cache of the feature list keyed on another object: the test of the cache failed), ADR-0279,
  entry v0.603. Records the green run of TASK-0618. Closed at v0.603.
- 2026-12-20: run 50564642866 of the branch (`872069ff`) passed at attempt 1; merged to `main` at `e7e00119` (TASK-0620).
