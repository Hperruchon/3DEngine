---
id: 0561
title: The run of R45 by a session, one step of Undo for a removal with its joints, and "removed" after an accept
status: Done
phase: R45
opened: 2026-12-17
depends-on: [0560]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0085, 0086, 0089, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0115, 0116, 0120, 0124, 0127, 0129, 0130, 0131, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0187, 0188, 0190, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0247]
writes:
  create:
    - tasks/TASK-0561-the-run-of-r45-by-a-session.md
  modify:
    - tasks/TASK-0561-the-run-of-r45-by-a-session.md
    - docs/adr/0130-the-proposal-in-the-window-as-in-the-render.md
    - docs/adr/0246-the-removal-of-a-body-and-its-dependants.md
    - 3DEngine.App/BodyActions.cs
    - 3DEngine.App/StepTexts.cs
    - 3DEngine.App/WindowDispatch.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.Proposal.cs
    - 3DEngine.ImageTests/WindowDispatchTests.cs
    - 3DEngine.ImageTests/ProposalWindowTests.cs
    - 3DEngine.ImageTests/ShelfLoopWindowTests.cs
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Api.Http/**
---

# TASK-0561 — The run of R45 by a session, one step of Undo for a removal with its joints, and "removed" after an accept

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

R45 (TASK-0560, ADR-0247) closes after a run of `docs/guides/r45-the-shelf-with-the-agent.md` in the window. On 2026-12-17 the
owner told a session "do the test yourself". The session did the steps of the person in the window of the desktop at v0.544
with computer use, and the steps of the agent over HTTP on its fork. The owner did one tap: computer use could not open the
list of the reasons of Reject. The session gave the table of section 7 of the run sheet to the owner. The owner said "Yes, new
task" to a task that records the table and corrects two texts of the window that the run found.

## Goal

The ledger holds the table of the run, and the window gives the correct label of Undo after "Remove with its joints" and the
correct line after an accept that removes the selected body.

## Scope (in)

1. The label of Undo after "Remove with its joints": the window gives the group to the texts of its steps (ADR-0246 item 8).
2. The line after an accept: "Applied · Fond removed" when the preview that the person saw removes the selected body
   (ADR-0130 item 4).
3. The table of the run in the ledger, and a register entry for each other gap of the run.

## Scope (out)

- The close of R45. Example 4 showed no amber target, because the review of a fork takes no targets. The owner decides
  (R-0099).
- A change of the surface, of the engine or of the contracts.
- The other points of the run: the cut texts, the two taps of the list of the bodies, the digits after "0" in the pad, and
  "AGENT IS WORKING · 0 commands". The ledger names them.

## Acceptance criteria

- [x] After "Remove with its joints", the label of Undo names the group, and after one Undo it names the step before the group
      (`WindowDispatchTests.A_Removal_Asks_Only_For_A_Body_With_Dependants`).
- [x] An accept whose preview removes the selected body gives "Applied · Fond removed" (`ProposalWindowTests`,
      `ShelfLoopWindowTests` example 4).
- [x] An injection for each change makes a named test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes
      (run 50025432240).

## Progress

- 2026-12-17: opened after the run of the session. The owner said "Yes, new task".
- 2026-12-17: run 50025432240 of `bbd89988` passed each of its 7 jobs; macOS passed in attempt 2 after a lost runner in attempt 1.
  The task merges at v0.545 as Active, as TASK-0560: a Done task of the phase R45 marks the row done (`ShippedGateTests`).
  The task that closes R45 closes it too.
- 2026-12-17: Done at v0.547. The owner accepted the run of the four examples ("Accept, close R45"), and TASK-0563
  closes the row.

## Method

Mechanical: the history lines of ADR-0130 and ADR-0246, the row of R45, the three register entries.
Judgement:  the session did the run and the owner said that it may; the record says that it is not the run of the owner of
            ADR-0247 item 4, and R45 stays Active. Example 4 fails at its step 3, so the task does not close the row; the
            choice for R-0099 is the owner's. "removed" reads the preview that the person saw, not the scene after the accept,
            so the line agrees with the panel "1 body goes".
Weakest:    an accept with no preview in the last frame still says "rebuilt" for a removed body; no test covers that case.
Self-review: a review agent that did not write the change read the code diff. It found no bug and three small points, which
            the task does not change: more than 31 joints go past the limit of 32 expected texts of `StepTexts`, so such a
            group counts as more than one step; the test helper seeds names only, as the empty Document needs; the test reads
            the end of the label, not the name of the body. The gate of the citations refused a citation of ADR-0246 in
            `StepTexts.cs`, and the task removed it. The session read ADR-0130, ADR-0188, ADR-0246 and ADR-0247 of the
            governed-by list, not the other ADRs of the list.
