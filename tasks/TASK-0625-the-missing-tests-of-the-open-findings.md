---
id: 0625
title: The missing tests of the open findings V84, V246, T209 and T207
status: Done
phase: P0.257
opened: 2026-12-20
depends-on: [0624]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0092, 0159, 0160, 0161, 0185, 0198, 0199, 0211, 0220, 0238, 0240, 0242, 0246, 0275]
writes:
  create:
    - tasks/TASK-0625-the-missing-tests-of-the-open-findings.md
    - Engine.Tests/Http/TestHostSubscribeLimitTests.cs
  modify:
    - tasks/TASK-0625-the-missing-tests-of-the-open-findings.md
    - tasks/TASK-0624-the-answers-on-the-open-findings.md
    - Engine.Api.Http/EngineSurface.cs
    - docs/adr/0005-event-stream-and-replay.md
    - Engine.Tests/Commands/HoleCommandTests.cs
    - 3DEngine.App/Ui/DesktopUi.Joint.cs
    - 3DEngine.ImageTests/WindowDispatchTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid: []
---

# TASK-0625 — The missing tests of the open findings V84, V246, T209 and T207

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Answer 11 of the owner on 2026-12-20 (TASK-0624): write the missing tests of V84, V246, T209 and T207. Each finding is low.

- V84 (review of 2026-11-05): no test drove the armed tap of "Sketch on face" from the arm to the commands in the log.
- V246 (review of 2026-12-13): no test ran the host flow of the taps of Turn, Snap and Joint. TASK-0551 (ADR-0238) moved the
  dispatch and the taps into `WindowDispatch`, and tests drive it. The reviews since then leave "the structure tree and the count
  of the overlaps" as reads of the frame with no test.
- T209 (review of 2026-11-29): open parts are `E-GEOM-FACES-FAILED` of the hole, a rebuild that removes the face of a hole or
  makes it curved, no gizmo on a body that a joint holds, and a refusal of the pad with `E-JOINT-LIMIT` that keeps the text.
- T207 (review of 2026-11-28 (b)): a host of a test waits 30 s for the subscribe frame. A busy runner gave a valid frame the close
  1007 (main run 46113600404).

## Goal

Each open part has a test that fails with the old code or an injected fault, or a reason in the ledger.

## Scope

In: the tests, the rule of T207 in `EngineSurface` with a History line of ADR-0005, and one visibility change (`OpenTurnPad`
from private to internal).

Out: a new diagnostic code. A module initializer in `Engine.Tests`: the write-set judge refuses it (finding T31).

## Acceptance criteria

- [x] T207: a host in the environment Development, as each host of the test factory, has no subscribe limit; a host in the
  environment Production keeps 30 s.
- [x] V84: a window test arms "Sketch on face", taps the top of the base, and finds one CreateDatum and one CreateSketch.
- [x] T209: a rebuild that removes the bottom face of a hole gives the second hole the fault of the rebuild with the reason.
- [x] T209: the pad of the angle keeps its text and the reason after a refusal with `E-JOINT-LIMIT`.
- [x] Each new test fails on an injection, and passes after the restore.
- [x] `dotnet test` passes, and the write-set check and the repository gates pass.

## Outcome

See the ledger entry v0.609.

## Method

Read the findings in the reviews of 2026-11-05, 2026-11-28 (b), 2026-11-29, 2026-12-13 and 2026-12-20, and the ledger entry of
TASK-0502. Read the code of each path before the test. Inject one fault for each test.

Self-review: each test names its finding and the answer; each injection is in the ledger entry.

## Progress

- 2026-12-20: opened from answer 11 of TASK-0624.
- 2026-12-20: the tests, entry v0.609. Records the green run of TASK-0624. Closed at v0.609.
- 2026-12-20: run 50621894012 of the branch (`d54f7e62`) passed at attempt 1; merged to `main` at `27221833` (TASK-0626).
