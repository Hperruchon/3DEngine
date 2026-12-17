---
id: 0564
title: A change of the limits of a joint that keeps the joint, its identifier and its value
status: Active
phase: K31
opened: 2026-12-17
depends-on: [0525]
governed-by: [0004, 0007, 0012, 0016, 0019, 0021, 0025, 0027, 0028, 0029, 0030, 0031, 0032, 0033, 0034, 0037, 0060, 0072, 0083, 0089, 0092, 0110, 0112, 0127, 0129, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0177, 0179, 0185, 0187, 0188, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0206, 0215, 0217, 0218, 0220, 0223, 0226, 0231, 0235, 0239, 0240, 0242, 0243, 0245, 0246, 0247, 0249]
writes:
  create:
    - tasks/TASK-0564-a-change-of-the-limits-of-a-joint.md
    - docs/adr/0249-a-change-of-the-limits-of-a-joint.md
    - Engine.Core/Commands/SetJointLimitsCommand.cs
    - Engine.Core/Commands/SetJointLimitsCommandHandler.cs
    - Engine.Tests/Commands/JointLimitsTests.cs
  modify:
    - tasks/TASK-0564-a-change-of-the-limits-of-a-joint.md
    - docs/adr/0249-a-change-of-the-limits-of-a-joint.md
    - docs/adr/0185-the-preview-of-a-proposal-on-a-fork.md
    - docs/adr/0187-the-preview-of-a-proposal-in-the-window.md
    - docs/adr/0193-the-joints-of-a-part.md
    - docs/adr/README.md
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/Preview/PreviewDifferences.cs
    - Engine.Core/Preview/DocumentFork.cs
    - Engine.Api.Http/Proposals.Preview.cs
    - Engine.Api.Http/PreviewContent.cs
    - 3DEngine/HostedSession.cs
    - 3DEngine.App/ProposalPreview.cs
    - 3DEngine.App/Ui/DesktopUi.Preview.cs
    - Engine.Tests/Http/ProposalAcceptTests.cs
    - Engine.Tests/Http/ProposalPreviewTests.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
    - 3DEngine.ImageTests/ProposalPreviewWindowTests.cs
    - docs/guides/agent-loop.md
    - docs/diagnostics.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-0564 — A change of the limits of a joint that keeps the joint, its identifier and its value

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K31. R37 found the gap: to give the twelve joints of the SIXpack the limits of the walk, the agent removed each joint and
added it again, so each joint got a new identifier and the change took 24 commands in two proposals (ADR-0216 item 5). On
2026-12-17 the owner took the recommended option for each of the four questions of ADR-0249.

## Goal

A command `SetJointLimits` changes the limits of a pivot or of a slider and keeps the joint, and the preview shows the change.

## Scope (in)

1. The command `SetJointLimits` with its checks (ADR-0249 items 1 to 3).
2. The member `limits` of the preview of a proposal, and its comparison at an accept (item 4).
3. The lines of the panel of the preview in the window (item 4).
4. The guide for an agent, section 2.

## Scope (out)

- An editor of the limits in the window (the answer Q4 A).
- A change of the SIXpack scenario of ADR-0216 item 5. It runs only with the files of the owner.
- A change of `Engine.Contracts`. The record of a joint already holds its limits.

## Acceptance criteria

- [x] `SetJointLimits` sets, changes and removes the limits of a pivot and of a slider; the joint keeps its identifier and its
      value, no body moves, the step emits `joint.changed` only, and `Undo`, `Redo` and an open give the same joints
      (`JointLimitsTests.SetJointLimits_Keeps_The_Joint_Its_Identifier_And_Its_Value`).
- [x] A fixed or planar joint, a command with no limits and no `none`, with both, with a part of the numbers, and the same limits
      are refused with `E-JOINT-INVALID`; an unknown joint gives `E-JOINT-NOT-FOUND`
      (`JointLimitsTests.A_Fixed_Or_Planar_Joint_Missing_Fields_And_The_Same_Limits_Are_Refused`).
- [x] A value outside the new limits is refused with `E-JOINT-LIMIT` and nothing changes, also for a loose joint and a joint as
      placed (`JointLimitsTests.A_Value_Outside_The_New_Limits_Is_Refused_And_Nothing_Moves`).
- [x] A proposal of twelve `SetJointLimits` previews with one change of limits for each joint and no body change
      (`JointLimitsTests.The_Preview_Gives_Each_Joint_Whose_Limits_Change`).
- [x] The panel of the window gives each joint whose limits change
      (`ProposalPreviewWindowTests.The_Panel_Gives_Each_Joint_Whose_Limits_Change`).
- [x] An injection for each new rule makes a named test fail (nine injections, ledger entry v0.548).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes
      (run 50149135027, attempt 2).

## Progress

- 2026-12-17: opened. The owner answered Q1 to Q4 with the recommended option.
- 2026-12-17: the review of the diff by a second agent found that `docs/diagnostics.md` did not name the new handler for the
  three codes; the task added the three sentences.
- 2026-12-17: run 50149135027 of `442399c9` passed each of its 7 jobs in attempt 2; attempt 1 lost its runner on macOS.

## Outcome

Status: Done · v0.548

## Method

Mechanical: the command, its handler and its catalog line follow `SetJointValue` and `SetJointState`; the record `LimitChange`
            follows the other differences of the preview.
Judgement:  the four answers of the owner (ADR-0249). The limits before go on a second, quiet line, because the panel cut
            "(was none)" at the end of one line of 40 characters.
Weakest:    the explicit check of the kind gives a clear message only; `JointResults.Limits` and the check of the same limits
            refuse the same commands, so no injection of it makes a test fail.
Self-review: a second agent read the diff and ADR-0249 before the commit. It found one real point, the missing sources in
            `docs/diagnostics.md`, which the task corrected. It noted that a pivot range across 180 degrees shows as
            "170° to -170°"; the task keeps it, because the turn handle uses the same text.
