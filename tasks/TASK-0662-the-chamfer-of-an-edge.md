---
id: 0662
title: A command makes a flat chamfer on the edges of a body
status: Done
phase: B3.1
opened: 2026-12-25
depends-on: [0650, 1203]
governed-by: [0004, 0007, 0012, 0013, 0016, 0019, 0021, 0028, 0029, 0031, 0033, 0035, 0037, 0039, 0054, 0055, 0058, 0059, 0060, 0072, 0076, 0083, 0089, 0112, 0114, 0127, 0129, 0143, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0181, 0185, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0211, 0215, 0220, 0223, 0226, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0286, 0288, 0289, 0290, 0291, 0298, 0299, 0301, 0602, 0604, 0800]
writes:
  create:
    - tasks/TASK-0662-the-chamfer-of-an-edge.md
    - docs/adr/0301-the-flat-chamfer-of-an-edge.md
    - Design.Core/Commands/ChamferEdgesCommand.cs
    - Design.Core/Commands/ChamferEdgesCommandHandler.cs
    - Design.Core/ShapeSteps/ChamferStep.cs
    - Design.Core/ShapeSteps/EdgeCut.cs
    - Design.Core/ShapeSteps/EdgeName.cs
    - Design.Core/ShapeSteps/SquareEdge.cs
    - Design.Tests/Rounds/ChamferTests.cs
  modify:
    - tasks/TASK-0662-the-chamfer-of-an-edge.md
    - docs/adr/0301-the-flat-chamfer-of-an-edge.md
    - Design.Core/Commands/ChamferEdgesCommand.cs
    - Design.Core/Commands/ChamferEdgesCommandHandler.cs
    - Design.Core/Commands/HoleCommandHandler.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Features/KernelProjection.cs
    - Design.Core/Features/Regeneration.cs
    - Design.Core/GeometryKeys.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/ShapeSteps/ChamferStep.cs
    - Design.Core/ShapeSteps/EdgeCut.cs
    - Design.Core/ShapeSteps/EdgeName.cs
    - Design.Core/ShapeSteps/SquareEdge.cs
    - Design.Core/ShapeSteps/ShapeStepList.cs
    - Design.Core/ShapeSteps/SurfaceStep.cs
    - Design.Core/Sketch/FaceGone.cs
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Tests/Rounds/ChamferTests.cs
    - Design.Tests/Features/KernelWalkTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - docs/CURRENT-STATE.md
    - docs/adr/0198-the-hole-command.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Rounds/Cases/**
    - Design.Contracts/**
    - Design.Mechanics/**
    - testdata/**
---

# TASK-0662 — A command makes a flat chamfer on the edges of a body

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B3.1 of `docs/design/order.md`. A box to print needs chamfers, and no command makes one. The rounds of B3.2 and B3.3 need the same name of an edge
and the same tests of an edge.

## Goal

One command cuts straight square edges of a body with a flat chamfer, and refuses each other edge with its reason.

## Scope (in)

- `ChamferEdges` with its record, its step, its codes and its texts in two languages.
- The cases RND-1 to RND-4, and each refusal of a chamfer in `refusals.json`.
- Two and three chosen edges at one square corner (RND-25 and RND-53): the plain cuts of this row already give them.

## Scope (out)

- Rounds: B3.2 and B3.3. The window, `SetChamfer` and `RemoveFeature`: B3.4.

## Acceptance criteria

- [x] 1 mm on an edge of 100 mm removes 50 mm³.
- [x] A new size of the box, undo, redo, and a save with an open give the values of RND-3.
- [x] Each refusal of the cases gives its code, and the Document does not change.
- [x] Each planted error of these cases fails a test.
- [x] Each old project opens with the same design, and the determinism hash does not change.

## Outcome

`ChamferEdges` cuts straight square edges, and each other edge is refused with its reason. The author of the project sees four choices in
`docs/fr/choix-faits-sans-toi.md`.

## Method

The cases were written before the code, and no case changed. The planted errors of the cases, and each part of the law that was taken out, made a test
fail. Four of them passed first, and a stronger test or a simpler law followed.

Weakest: the law of the room around a cut. It reads each face of the body near the cut, with exact numbers, and its proof is by cases and by the random bodies of
the review.

Self-review: another agent read the diff, calculated RND-53 and RND-1 with RND-3 from the geometry, and the numbers agree. It found 1 critical, 1 medium and 7 low
findings. A second look at the correction found one more critical finding, which the correction made: a wall just after the cut lost its foot. Each one
is corrected with a test, except the probe of the systems: a hash inside a unit test holds the cut until the next stop row. The third look, at the last correction
only, found no wrong cut in 2,726 cuts, and it accepts ADR-0301.

## Progress

- 2026-12-25: opened on the branch `b3-1-chamfer`, from main at v0.666. The command, its step, ADR-0301 and the cases.
- 2026-12-25: the review found one critical fault: a hollow that touches the cut was accepted. It is corrected with its tests, and so are its other findings.
- 2026-12-25: the second look is done. The ledger, the roadmap and the pages of the owner. Done at v0.672.
- 2026-12-25: TASK-0666 gave the file `FlatCut.cs` the name `EdgeCut.cs`, so the write set names it.
