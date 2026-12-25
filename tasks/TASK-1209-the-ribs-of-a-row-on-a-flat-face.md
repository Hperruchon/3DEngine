---
id: 1209
title: A command puts a row of raised ribs on a flat face
status: Done
phase: B6.2
opened: 2026-12-25
depends-on: [1201, 1203, 1208]
governed-by: [0004, 0007, 0012, 0013, 0016, 0019, 0021, 0028, 0029, 0031, 0033, 0037, 0057, 0058, 0060, 0072, 0076, 0083, 0089, 0112, 0114, 0127, 0129, 0143, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0180, 0181, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0206, 0211, 0215, 0220, 0223, 0226, 0231, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0286, 0288, 0289, 0290, 0291, 0292, 0298, 0299, 0301, 0302, 0401, 0602, 0604, 0605, 0606, 0800]
writes:
  create:
    - tasks/TASK-1209-the-ribs-of-a-row-on-a-flat-face.md
    - docs/adr/0606-the-ribs-of-a-row-on-a-flat-face.md
    - Design.Core/Commands/RepeatShapeCommand.cs
    - Design.Core/Commands/RepeatShapeCommandHandler.cs
    - Design.Core/ShapeSteps/RepeatStep.cs
    - Design.Core/ShapeSteps/RaisedRibs.cs
    - Design.Tests/Repeat/RepeatShapeTests.cs
    - Design.Tests/Repeat/RepeatShapeJudgeTests.cs
  modify:
    - tasks/TASK-1209-the-ribs-of-a-row-on-a-flat-face.md
    - docs/adr/0606-the-ribs-of-a-row-on-a-flat-face.md
    - Design.Core/Commands/RepeatShapeCommand.cs
    - Design.Core/Commands/RepeatShapeCommandHandler.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/ShapeSteps/RepeatStep.cs
    - Design.Core/ShapeSteps/RaisedRibs.cs
    - Design.Core/ShapeSteps/ShapeStepList.cs
    - Design.Kernel/Brep.cs
    - Design.Kernel/Geometry.cs
    - Design.Kernel/KernelSolid.cs
    - Design.Kernel/RepeatLayout.cs
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Tests/Repeat/RepeatShapeTests.cs
    - Design.Tests/Repeat/RepeatShapeJudgeTests.cs
    - Design.Tests/Repeat/RepeatLayoutTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - docs/CURRENT-STATE.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/design/sheets/nervures-fabrication.md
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
    - Design.Tests/Repeat/Cases/**
    - Design.Contracts/**
    - Design.Mechanics/**
    - testdata/**
---

# TASK-1209 — A command puts a row of raised ribs on a flat face

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B6.2 of `docs/design/order.md`. The function "Répéter" puts ribs on a face of a box or of a tool. B6.1 gives the places of a row, and no command uses
them yet.

## Goal

One command puts a row of raised ribs on a flat face. The row follows the size of the body. Each rib is whole, or the step is refused with its reason.

## Scope (in)

- The command `RepeatShape` with the shape `rib` and the section `rectangle`, in the three modes of the row.
- The step in `Design.Core/ShapeSteps/`, the two checks, the seven codes and their texts.
- The time for 22 and for 60 ribs.

## Scope (out)

- The groove, a second direction and `skip`: B6.5. Case REP-17 is a case of a groove, so it stays there.
- A later change of a row: B6.3. The window: B6.4.

## Acceptance criteria

- [x] REP-3, 6, 16, 18, 19, 24 to 28 and 31, and the first four answers of REP-30, give their answers. No case changed.
- [x] A second calculation judges random plates, and it compares each face that the row does not touch.
- [x] The time is measured and written.
- [x] Each planted error of these cases, and one planted fault for each rule, makes a test fail.
- [x] Another agent reviews the diff and calculates two cases again.

## Progress

- 2026-12-25: opened on the branch `b6-2-repeat`, from main at v0.678. The command, its step, its tests and ADR-0606.
- 2026-12-25: the corrections after the first review. 18,000 random plates and 3,000 more agree with the second calculation. Thirty-eight planted faults of
  thirty-eight make a test fail. The test of box 1 is now two cases, because it took more than one second.
- 2026-12-25: the second review: 0 critical, 0 high, 2 medium and 2 low findings. The time with holes and the very low rib are corrected. Done at v0.687.
- 2026-12-25: rebased on main at v0.686, with new counts and the version v0.687.

## Findings that stay open

- Medium: with round holes the command is slow (ten holes: 23 ribs in 3 s, 60 ribs in 5 s). The union and the exact volume take the time.
- Medium: two blocks that make one wall, with faces 1e-15 mm apart, can refuse a good row with a reason that is not the true one.
- Low: a wall that leans by 0.00001 to 0.001 mm over 5 mm refuses a good row in the same way.

## Method

Self-review: I read the whole diff against the sheet and ADR-0606. No planted fault stayed in the code, and no test takes more than one second on a free PC.
The quick check and the write-set check are the last steps before the last commit.
