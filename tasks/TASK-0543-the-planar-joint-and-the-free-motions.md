---
id: 0543
title: The planar joint puts a face of the child on a face of the parent, and a query gives the free motions of each body
status: Done
phase: P11c2
opened: 2026-12-10
depends-on: [0540, 0542, 0537]
governed-by: [0004, 0006, 0007, 0008, 0012, 0013, 0015, 0016, 0018, 0019, 0020, 0021, 0028, 0029, 0031, 0033, 0037, 0045, 0048, 0060, 0072, 0074, 0083, 0089, 0112, 0114, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0181, 0188, 0190, 0191, 0193, 0194, 0195, 0196, 0197, 0198, 0199, 0200, 0201, 0203, 0204, 0206, 0209, 0211, 0215, 0220, 0223, 0226, 0227, 0228, 0231]
writes:
  create:
    - tasks/TASK-0543-the-planar-joint-and-the-free-motions.md
    - docs/adr/0231-the-planar-joint-and-the-free-motions.md
    - Engine.Core/Queries/GetFreeMotionsQuery.cs
    - Engine.Core/Queries/GetFreeMotionsQueryHandler.cs
    - Engine.Tests/Commands/PlanarJointTests.cs
  modify:
    - tasks/TASK-0543-the-planar-joint-and-the-free-motions.md
    - docs/adr/0231-the-planar-joint-and-the-free-motions.md
    - docs/adr/0193-the-joints-of-a-part.md
    - docs/adr/README.md
    - Engine.Contracts/Joints/JointRecord.cs
    - Engine.Core/CommandBus.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Core/Commands/AddJointCommand.cs
    - Engine.Core/Commands/AddJointCommandHandler.cs
    - Engine.Core/Commands/SetJointValueCommand.cs
    - Engine.Core/Commands/SetJointValueCommandHandler.cs
    - Engine.Core/Commands/JointResults.cs
    - Engine.Core/Commands/JointTree.cs
    - Engine.Core/Export/UrdfExport.cs
    - Engine.Core/Queries/CheckTravelQueryHandler.cs
    - Engine.Core/Queries/CheckEnvelopeQueryHandler.cs
    - Engine.Core/Queries/CheckPosesQueryHandler.cs
    - Engine.Core/Queries/GetFreeMotionsQuery.cs
    - Engine.Core/Queries/GetFreeMotionsQueryHandler.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/Determinism/CrossPlatformProbe.cs
    - Engine.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - 3DEngine.App/SessionJoints.cs
    - Engine.Tests/Commands/PlanarJointTests.cs
    - Engine.Tests/ReplayDeterminism/CrossPlatformHashTests.cs
    - docs/diagnostics.md
    - docs/android-test-sheet.md
    - docs/guides/agent-loop.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
---

# TASK-0543 — The planar joint puts a face of the child on a face of the parent, and a query gives the free motions of each body

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P11c2 of `docs/roadmap.md` (C1 A of 2026-12-05; G5 A and G6 A of 2026-12-06; ADR-0213 item 3). ADR-0193 gives the kinds
`fixed`, `pivot` and `slider`. The row adds the kind `planar`: a face of the child on a face of the parent, with one parent,
two moves along the face and one turn about the normal. The proof of P11d1 (ADR-0230 item 6) gives the fields of its record. The
row also gives a query of the free motions of each body, and a decision on `planar` at each switch on the kind of a joint.

## Goal

A person or an agent puts a board on a side with a `planar` joint and slides it along the side with `SetJointValue`; a move of
the side carries the board. An agent reads how each body can move.

## Scope (in)

1. The kind `planar`, the two distances `U` and `V` of a value, and the alignment of a joint (ADR-0231 items 1 and 2).
2. The place at the creation, and the values (items 3 and 4).
3. The shared code of a consumer that cannot use a kind (item 5).
4. The query `GetFreeMotions` (item 6).
5. A step of the probe of the determinism hash, and the hash in step 10 of `docs/android-test-sheet.md` (item 7).
6. ADR-0231, which amends ADR-0193.

## Scope (out)

- The kind `planar` in the window, and a drag along the free motions: rows R38 and R38b.
- Several parents: row P11d2.
- Limits of a `planar` joint, and a meaning of `planar` for the URDF export and the checks of a travel.

## Acceptance criteria

- [x] A board slides along its side with `SetJointValue` of `u` and `v`, and keeps its turn and its offset.
- [x] A move of the side carries the board.
- [x] An export of a `planar` joint gives `E-JOINT-KIND-UNSUPPORTED`, and so do `CheckTravel`, `CheckEnvelope` and
      `CheckPoses`.
- [x] `AddJoint` moves the board onto the face, square to it, and keeps its place along the face and its nearest turn.
- [x] The alignment "same" gives no flip, and a face that looks the other way is refused by the test of K33.
- [x] `GetFreeMotions` gives the motions of each body, the nearest joint first, with axes in the Document.
- [x] A value with `U` and `V` of 0 and an `AddJoint` with no alignment keep their bytes; an open and an Undo give the same
      places.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes.

## Decisions

The owner decided the row (C1 A, G5 A, G6 A). On 2026-12-10 the owner took the recommended option of four questions: `U` and
`V` in `JointValue`, a move onto the face at the creation, one shared code, and each motion with its axis (ADR-0231,
"Context"). The session chose the nearest turn from the ratio of the matrix, the parts of `SetJointValue` that stay, the order
of the motions, and the refusal of a face that looks the other way. The owner can change these choices.

## Method

Mechanical: the registry of the code, the schema of the events, the index of the ADRs and the test floor.
Judgement:  the nearest turn, the motion of `planar`, the parts of a value, and the decision at each switch on the kind.
Weakest:    a `planar` joint has no limits, so nothing keeps a board on its side; the window does not show the kind yet.
Self-review: the session read its own diff before the commit: the contract, the motion, the values, the consumers, the query,
            the probe, the tests and the documents. The first injection run found three faults: an exact reversed face gives a
            turn of zero, so the test of K33 needed a face reversed within its sine; the value rule refused planar limits with
            the same code, so the test checks the message; and one injection did not build. It read ADR-0193, ADR-0213,
            ADR-0228 and ADR-0230, not each ADR of the field `governed-by`, which the gate computes from the write set.

## Progress

- 2026-12-10: opened. The owner took the recommended option of four questions. The kind, the query, the probe step and
  eleven tests. Sixteen injections, each restored from its saved text, made a named test fail.
- 2026-12-11: a clean build has 0 warnings; `dotnet build 3DEngine.Android` passes; the tests give 2284, 399, 3 and 1117; the
  write-set check and `eng/repo-gates` pass. Run 48668251997 of `b5529e66` passed each of its 7 jobs in attempt 1, with the
  comparison of the determinism hashes. Closed at v0.527.
