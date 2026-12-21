---
id: 0636
title: The tap of computer use on Reject of the arc of a proposal works, and R-0100 closes as not reproduced
status: Done
phase: P0.268
opened: 2026-12-21
depends-on: [0635]
governed-by: []
writes:
  create:
    - tasks/TASK-0636-the-reject-tap-is-not-reproduced.md
  modify:
    - tasks/TASK-0636-the-reject-tap-is-not-reproduced.md
    - tasks/TASK-0635-units-of-outputs-and-results.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - 3DEngine.App/**
---

# TASK-0636 — The tap of computer use on Reject of the arc of a proposal works, and R-0100 closes as not reproduced

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

R-0100: in the run of R45 of 2026-12-17 the clicks of computer use on Reject opened no list of reasons. On 2026-12-21 the owner
asked for R-0100 ("r0100").

## Goal

Find the cause, or show that the tap works and close the entry with the answer of the owner.

## Scope

In: a run of the desktop with computer use, and the record. Out: a change of the code; the run gave no fault to correct.

## Acceptance criteria

- [x] With computer use, a tap on Reject opens the reasons, a second tap closes them, and a third tap opens them again.
- [x] A tap on "Wrong value" rejects the proposal, and `GET /proposals/{id}` gives the reason `wrong-value`.
- [x] The owner accepted the close as not reproduced (2026-12-21, "yes").

## Outcome

See the ledger entry v0.620.

## Method

The Release build of v0.619 ran with `--port 5199` and folders in the scratchpad. `POST /proposals` posted one `CreateBox`.
Computer use clicked "New part", then the centre of the Reject circle, with full control of the screen; the background clicks of
computer use do not reach the window, which takes real input only. `DesktopUi.Proposal.cs` has no change since commit
`bbd89988` of 2026-12-17, the version of the run of R45.

Self-review: the cause is not found. A likely cause is a click that arrives two times: each tap on Reject opens or closes the
list, so two taps leave it closed, and a second tap on Accept changes nothing. No test holds that guess.

## Progress

- 2026-12-21: opened from R-0100, run with computer use, closed at v0.620 with the answer of the owner.
- 2026-12-21: run 50791619958 of the branch (`3e1c425f`) and run 50792744369 of the merge `b489d78b` on `main` passed at attempt 1.
