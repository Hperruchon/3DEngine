---
id: 0496
title: The hole command, a hole of a diameter and a depth, blind or through, on a plane face at a point, as one step of the log
status: Done
phase: K23
opened: 2026-11-29
depends-on: [0466]
governed-by: [0004, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0031, 0033, 0035, 0037, 0039, 0051, 0052, 0054, 0055, 0057, 0058, 0059, 0060, 0074, 0076, 0083, 0089, 0112, 0114, 0143, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0181, 0185, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198]
writes:
  create:
    - tasks/TASK-0496-the-hole-command.md
    - docs/adr/0198-the-hole-command.md
    - Engine.Core/Commands/HoleCommand.cs
    - Engine.Core/Commands/HoleCommandHandler.cs
    - Engine.Tests/Commands/HoleCommandTests.cs
  modify:
    - tasks/TASK-0496-the-hole-command.md
    - docs/adr/0198-the-hole-command.md
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Core/Features/FeatureList.cs
    - Engine.Core/Features/KernelProjection.cs
    - Engine.Core/Features/Regeneration.cs
    - Engine.Core/Sketch/DatumResolver.cs
    - Engine.Core/Queries/CutMass.cs
    - Engine.Core/Determinism/CrossPlatformProbe.cs
    - Engine.Kernel/KernelSolid.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
    - Engine.Tests/ReplayDeterminism/CrossPlatformHashTests.cs
    - docs/adr/README.md
    - docs/diagnostics.md
    - docs/android-test-sheet.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
---

# TASK-0496 — The hole command, a hole of a diameter and a depth, blind or through, on a plane face at a point, as one step of the log

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K23. The lamp case of K10b (TASK-0466) makes each hole by a `Subtract` of a cylinder that `CreateCylinder` centres on the
origin, so a blind hole needs a move that the client computes. A new command is a new record of the log (ADR-0016), so its ADR
comes in the same commit. The coordinating session of 2026-11-28 gave the numbers TASK-0496, ADR-0198 and R-0084, and the
version v0.478; on 2026-11-29 it gave v0.479, because the review TASK-0495 takes v0.478. The command uses the capabilities that exist, so `Engine.Contracts` does not change, and the standing order of
2026-11-28 answers each open choice with the recommended option.

## Goal

One step of the log makes a round hole, blind or through, on a plane face of a body at a point, with an ADR in the same commit
and a test of each rule.

## Scope (in)

1. The command `Hole`, its handler and its tool (ADR-0198 items 1 to 5).
2. The hole in the walk of the owned kernel, the curves, the feature list, the chains of the datums, the rebuild and the measure
   of the curve (items 4 to 7).
3. Three new codes, the determinism probe (item 8), and the decision that the thread waits for P19 (item 9).

## Scope (out)

- A thread, a drill point, a counterbore or a countersink as a command; a datum on a face of a hole; the hole in the window and
  in the phone (the window lane owns `3DEngine.App/**`); the lamp case of K10b with the new command.

## Acceptance criteria

- [x] The ADR and the command are in one commit, with a test of each rule.
- [x] No change of `Engine.Contracts`.
- [x] Each new code is in `docs/diagnostics.md`.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass locally.
- [x] Continuous integration passes, with one determinism hash on the three runners.

## Outcome

Status: Done · commit (the merge of the branch k23-hole) · v0.479

## Method

Mechanical: the steps of `Subtract` and of the booleans in each walk, read in their files.
Judgement:  the point in the Document with a projection on the plane, the margin of one eighth of the diameter, and the names
            `wall` and `bottom`.
Weakest:    the margin cuts material above the face within one eighth of the diameter; no test has such a case.

## Progress

- 2026-11-29: opened under the standing order of 2026-11-28. ADR-0198, the command `Hole` with `HoleTool`, the walk of the kernel,
  the curves, the rebuild, the measure, the probe, three codes, and 9 tests in `Engine.Tests/Commands/HoleCommandTests.cs`. Three
  injections each made a test fail: no projection on the plane, no rebuild of a hole, and no inverse of the placement. Ledger
  v0.478.
- 2026-11-29: the coordinating session gave v0.479, because the review TASK-0495 takes v0.478. The ledger entry and the
  outcome use v0.479.
- 2026-11-29: the review TASK-0495 is on main at a5756671; this merge brings it into the branch. The ledger entry v0.479
  counts 1 product milestone and 1 entry since the review of v0.478.
- 2026-11-29: run 46200669885 of `eee2ba24` passed on each job. Closed at v0.479.
