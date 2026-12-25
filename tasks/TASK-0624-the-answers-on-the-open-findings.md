---
id: 0624
title: The answers of the owner on the thirteen questions of the open findings
status: Done
phase: P0.256
opened: 2026-12-20
depends-on: [0623]
governed-by: []
writes:
  create:
    - tasks/TASK-0624-the-answers-on-the-open-findings.md
  modify:
    - tasks/TASK-0624-the-answers-on-the-open-findings.md
    - tasks/TASK-0623-no-32-bit-native-file-in-the-desktop-output.md
    - docs/android-test-sheet.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid: []
---

# TASK-0624 — The answers of the owner on the thirteen questions of the open findings

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-20 the session put thirteen questions to the owner, one for each open finding that needs a choice. The owner answered
"tout a" (all A) at 11:35 UTC.

## Goal

The repository records each answer, and the two answers that need no code close their entries.

## Scope (in)

The answers, with A for each:

1. T32 (medium): the job of a branch judges each commit from the merge base with `main`. That part is fixed since TASK-0057;
   the question named it by error. The open part is on `main`, where the job judges the commits of the push only. Its correction
   in the sense of the answer: on `main` the job judges each commit after the last commit of `main` whose run passed.
2. E84: the journal breaks also when a write succeeds and the flush and the cut both fail.
3. E24 part 2 (R-0033): the session owns its command bus, and the static table goes.
4. C1 (R-0027): `IBRepOps` and `IFeatureIdMap` leave `Design.Contracts`, with an ADR.
5. T143: a diagnostic code is a field of a registry type, so a code built at run time does not compile.
6. P1 (R-0027): a measure of the pause of the snapshot on a large scene comes first; the snapshot leaves the lock only if the
   pause is long.
7. E262: `CheckAssemblyOrder` has a rule for a coaxial cylinder in a hole before the tests of the features.
8. V242: the window starts a new read of `CheckTravel` only for an event that changes a placement or a joint.
9. V15: a measure of the costs of the render loop comes first; then memory of the device with a copy through a staging buffer.
10. E34 (R-0036): accepted. The C API of Manifold gives no version, so `/schema/backend` gives the pinned version.
11. V84, V246, T209 and T207: the tests that the findings name.
12. V143: accepted. 100 relaunches on the S23 Ultra (v0.605) showed no crash.
13. R-0104: a close from the recent apps keeps the part; step 9 of the test sheet says so.

## Scope (out)

- The code of answers 1 to 9 and 11: each is a task of its own, in this order: 11, 1, 2, 7, 8, 3, 4, 5, 6, 9.

## Acceptance criteria

- [x] R-0036 and R-0104 are closed; R-0027 and R-0033 have a progress line.
- [x] Step 9 of `docs/android-test-sheet.md` gives the answer 13.
- [x] The write-set check and `eng/repo-gates` pass, and continuous integration passes on the branch.

## Outcome

E34 and V143 are accepted. Open findings: 0 critical, 0 high, 1 medium and 14 low.

## Method

Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-20: the answers, entry v0.608. Records the green run of TASK-0623. Closed at v0.608.
- 2026-12-20: run 50620731176 of the branch (`2dbc4900`) passed at attempt 1; merged to `main` at `5f9db334` (TASK-0625).
