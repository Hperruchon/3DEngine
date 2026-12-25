---
id: 0279
title: A read of the session gets a view of the Document that the end of the section closes
status: Accepted
topic: Document session, contracts
date: 2026-12-20
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Contracts/IDocumentView.cs
  - Design.Contracts/Document.cs
  - Design.Core/IEventSink.cs
  - Design.Core/SectionView.cs
  - Design.Core/DocumentSession.cs
  - Design.Core/Features/FeatureList.cs
  - Design.Core/Export/DxfExport.cs
  - Design.Core/Export/PdfExport.cs
  - Design.Core/Export/StepExport.cs
  - Design.Core/Export/StlExport.cs
  - Design.Core/Export/SvgExport.cs
  - Design.Core/Export/UrdfExport.cs
  - Design.Core/Proposing/Proposals.cs
  - Design.Core/Queries/GetFreeMotionsQueryHandler.cs
  - Design.Api.Http/WebSockets/EventBroadcaster.cs
enforced-by: Design.Tests/DocumentSessionViewTests.cs
notes: Phase P0.251, TASK-0619. Finding E19 of the codebase review of 2026-10-04 (R-0033). The owner, 2026-12-20, Q5 A.
---

# ADR-0279 — A read of the session gets a view of the Document that the end of the section closes

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`DocumentSession.Read` gave the function the live `Document` and the writable event sink. `Document.Bodies` and the other
collections are live views of dictionaries. A reference that left the section was a reader with no lock: a review agent kept a
view of `Bodies` that counted 0 and then 2 after two later commands, and a function appended an event with `Seq` 999 to the ring
(finding E19 of the codebase review of 2026-10-04, R-0033). `ReadGeometry` gave the live `Document` too. The comment on `Read`
was the only rule.

The owner chose on 2026-12-20 (answer Q5 A) that a read of the session gets a read-only view of the Document. The answer
approves the change of the public shape of `Design.Contracts`.

## Decision

1. **The view.** `IDocumentView` in `Design.Contracts` holds each public member of the Document that a reader can see: the
   identity, the version, the log and the collections. `Document` implements it.
2. **The events.** `IEventLog` holds `Snapshot` and `Count`. `IEventSink` extends it with `Append`. `Read` gives an `IEventLog`,
   so a reader cannot append an event.
3. **The end of the section.** For each call, `Read` and `ReadGeometry` give a new `SectionView`. The session closes it when the
   section ends. After that, each member, each collection that the view gave, each enumerator and each indexer of the log throws
   `InvalidOperationException`. A record that the function copied out stays valid: the records are immutable. A reference that
   leaves the section is a defect, so it throws and has no diagnostic code, as a call back into the session (finding E20).
4. **The signatures.** `Read` takes a `Func<IDocumentView, IEventLog, T>`, and `ReadGeometry` a
   `Func<IDocumentView, IGeometryBackend, T>`.
5. **The functions of the engine.** A public function that a reader calls with the view takes an `IDocumentView`: the exports
   (DXF, PDF, STEP, STL, SVG, URDF), `Proposals.Add`, `GetFreeMotionsQueryHandler.Of`, `FeatureList.Of` and `LogOrder.Bodies`.
   `SectionView.Live` gives the Document under an open view, for a function and a cache of the engine that have the Document as
   their key. It throws for a closed view and for a view that the engine did not make. `Live` is internal to `Design.Core`.

## Alternatives considered

- **A copy of the Document for each read.** It is safe, but a read of the version or of one body copies each collection.
- **A projection to copied data only.** Each reader would name its data in a new type; about 100 callers change, and the
  exports still need the records.
- **The live Document and a gate.** A gate can find `Read((d, _) => d)` but not a collection that a reader keeps in a field.

## Consequences

**Good:** a reference that leaves the section fails at its next use, in a test, and does not read a Document that changes. A
reader cannot append an event. Two tests kept a live collection out of the section; they now copy it.

**Bad:** each access to a collection of the view makes a small object. `ReadGeometry` still gives the live backend: a reader can
call an operation of the backend. A view of the backend is a separate change.

## History

- 2026-12-20 · TASK-0619 · Accepted, by the answer Q5 A of the owner.
