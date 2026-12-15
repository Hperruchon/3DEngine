---
id: 0558
title: The size of a box or a cylinder, and the checks after its rebuild
status: Done
phase: P12
opened: 2026-12-15
depends-on: [0557]
governed-by: [0004, 0007, 0012, 0013, 0016, 0018, 0019, 0021, 0025, 0027, 0028, 0029, 0030, 0031, 0032, 0033, 0034, 0035, 0037, 0039, 0054, 0055, 0059, 0060, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0112, 0113, 0114, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0137, 0138, 0139, 0140, 0150, 0152, 0153, 0155, 0158, 0163, 0166, 0167, 0168, 0169, 0170, 0171, 0172, 0174, 0176, 0177, 0178, 0179, 0181, 0184, 0187, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0199, 0200, 0201, 0202, 0203, 0211, 0212, 0215, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0226, 0227, 0228, 0229, 0231, 0232, 0233, 0234, 0235, 0236, 0237, 0238, 0239, 0240, 0241, 0243, 0245]
writes:
  create:
    - tasks/TASK-0558-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md
    - docs/adr/0245-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md
    - Engine.Core/Commands/SetBoxSizeCommand.cs
    - Engine.Core/Commands/SetBoxSizeCommandHandler.cs
    - Engine.Core/Commands/SetCylinderSizeCommand.cs
    - Engine.Core/Commands/SetCylinderSizeCommandHandler.cs
    - Engine.Core/Commands/PrimitiveSize.cs
    - Engine.Tests/Commands/PrimitiveSizeTests.cs
    - 3DEngine.App/SizeNote.cs
    - 3DEngine.ImageTests/PrimitiveSizeUiTests.cs
  modify:
    - tasks/TASK-0558-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md
    - docs/adr/0245-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md
    - docs/adr/0054-ordered-feature-list.md
    - docs/adr/0229-the-status-line-counts-the-overlaps.md
    - docs/adr/README.md
    - Engine.Core/Commands/SetBoxSizeCommand.cs
    - Engine.Core/Commands/SetBoxSizeCommandHandler.cs
    - Engine.Core/Commands/SetCylinderSizeCommand.cs
    - Engine.Core/Commands/SetCylinderSizeCommandHandler.cs
    - Engine.Core/Commands/PrimitiveSize.cs
    - Engine.Core/Commands/CreateCylinderCommandHandler.cs
    - Engine.Core/Features/FeatureList.cs
    - Engine.Core/Features/Regeneration.cs
    - Engine.Core/Sketch/FeatureGraph.cs
    - Engine.Core/Queries/GetFeaturesQuery.cs
    - Engine.Core/Queries/GetFeaturesQueryHandler.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Engine.Tests/Commands/PrimitiveSizeTests.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
    - 3DEngine.App/SizeNote.cs
    - 3DEngine.App/OverlapCheck.cs
    - 3DEngine.App/BodyActions.cs
    - 3DEngine.App/StepTexts.cs
    - 3DEngine.App/WindowDispatch.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - 3DEngine.App/Ui/DesktopUi.Command.cs
    - 3DEngine.App/Ui/DesktopUi.Fixed.cs
    - 3DEngine.App/Ui/DesktopUi.Orbit.cs
    - 3DEngine.App/Ui/DesktopUi.Pad.cs
    - 3DEngine.App/Ui/DesktopUi.Ring.cs
    - 3DEngine.App/Ui/PanelAction.cs
    - 3DEngine.ImageTests/PrimitiveSizeUiTests.cs
    - 3DEngine.ImageTests/WindowDispatchTests.cs
    - docs/diagnostics.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0558 — The size of a box or a cylinder, and the checks after its rebuild

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P12 is the parametric loop of capability 3 (`docs/proposals/2026-11-12-assembly-with-ai.md`): "A change of the diameter of
the collar of the knob rebuilds the part and runs the checks again, with no STL and no manual history". No command changed a
box or a cylinder after its create. On 2026-12-15 the owner said "Start P12" and answered four questions (ADR-0245, "Context").

## Goal

A person or an agent changes the size of a box or a cylinder in effect, the chain after it rebuilds, and the window says what
the edit changed in the overlaps.

## Scope (in)

1. The commands `SetBoxSize` and `SetCylinderSize`, their refusals, the size in effect and the rebuild (ADR-0245 items 1 to 5).
2. The field `values` of `GetFeatures` (item 6).
3. "Set size" on the ring and in the command line for a face of a box or a cylinder, and its pad (item 7).
4. The note of the status line after an edit of a size (item 8).
5. The correction of finding V247 in `WindowDispatch.cs` (item 12).

## Scope (out)

- An edit of the size of a cone, a sphere or a torus.
- A drag of a face that changes a size (row R29).
- A named value of a proposal of an agent with a new size (`ProposedValues`).
- A list of checks in the Document (P13b).

## Acceptance criteria

- [x] A new diameter of the collar of the knob of the lamp rebuilds the knob, and the check of the assembly reads the new knob.
- [x] A live box, a consumed cylinder and a datum on a face follow a new size; an undo, a redo, a replay and an open give the
      size in effect; each refusal gives its code; a rebuild that fails gives a fault and not a refusal.
- [x] "Set size" shows only for a face of a box or a cylinder; the pad starts with the size in effect and shows the diameter of
      a cylinder; its apply reaches the log.
- [x] The status line says what the edit changed in the overlaps, after the first check that ended after the edit.
- [x] The turn of the pad "Turn" starts from the placement in the session (V247).
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49569822773).

## Decisions

The owner took the four answers of ADR-0245, "Context", on 2026-12-15. The session chose: three new codes in place of a wider
meaning of the codes of ADR-0049; the label "Set size" with the short text "Size", because the rows already use the label
"Size"; the field names "x", "y", "z", "diameter" and "height" of the pad; the text of the note and of the step; at most two
pairs by name in the note. The owner can change these choices.

## Method

Mechanical: the two commands and their encoders, the registry of the codes, the list of the schema and the sample commands.
Judgement:  the size in effect comes from `FeatureList.Creator`, so each reader of a creator reads it with no change; the graph
            of the planes reads the create after the edit before the log holds it (`FeatureGraph.With`); the note waits for
            the first check that started after the edit, by the ordinal of the check, not by the version of the bodies.
Weakest:    no person tapped "Set size" in the window or on the phone; the host passes the feature of the selected face with
            no test of its own (V246).
Self-review: I read the full diff before the commit. The refusals, the size in effect and its undo, the walk of the chain
            and the solid of the primitive each have an injection that a test catches (25 in all). The ADR citations of
            ADR-0049 items 2, 5 and 6 and ADR-0032 item 8 agree with those ADRs. I corrected the old comments that said no
            edit changes a box or a cylinder, and a ledger sentence that hid the new read of GetFeatures.

## Progress

- 2026-12-15: opened. The owner said "Start P12" and answered four questions.
- 2026-12-15: run 49569822773 of `b5c73b0e` passed each of its 7 jobs in attempt 2. Attempt 1 lost the macOS runner: the job
  "Gate on macos-latest" was cancelled with no runner, so the comparison of the hashes was skipped. Done at v0.542.
