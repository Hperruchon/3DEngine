---
id: 0215
title: The pair check of a sequence of poses in one query, with the bodies placed in memory and a limit of work for each pair
status: Amended
topic: Assembly, agent, checks
date: 2026-12-06
supersedes: []
superseded-by: []
amends: ['0214']
amended-by: ['0239', '0807']
affects:
  - Design.Core/Queries/CheckPosesQuery.cs
  - Design.Core/Queries/CheckPosesQueryHandler.cs
  - Design.Core/Queries/MeasureTarget.cs
  - Design.Core/Queries/CheckInterferenceQueryHandler.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
enforced-by: Design.Tests/Queries/CheckPosesTests.cs
notes: Phase K28 step 2, TASK-0524. ADR-0207 item 6 allows step 2 when the measure of step 1 shows that it is too slow. Items 1 to 5 hold choices of the session that the owner can change. Item 6 records the answer "Finish now" of the owner on 2026-12-06.
---

# ADR-0215 — The pair check of a sequence of poses in one query, with the bodies placed in memory and a limit of work for each pair

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K28 checks a sequence of poses, such as the steps of a gait. The owner decided two steps (ADR-0207 item 6). Step 1
(TASK-0519, v0.502) adds no engine code: an agent posts one proposal of `SetJointValue` commands for each pose, reads the
`checks` of its preview on a fork (ADR-0185), and withdraws it. Step 2 adds a query `CheckPoses` only if a measure shows that
step 1 is too slow. Step 1 measured 1.0 s for one pose and 10.3 s for 20 poses on bodies of the engine, and R37 was to measure
the SIXpack.

The session measured the SIXpack of R37 with the arrangement that the owner confirmed on 2026-12-06: 28 bodies (the body, the
lid, two caps, and for each of the six legs the U bracket, the leg, the hip servo and the knee servo), 12 joints and a log of
68 entries. One local run on Windows with the native backend gave these results:

- One `CheckInterference` of the 28 bodies at rest stops with `E-CHECK-WORK-LIMIT` after 7 s to 9 s. One check has a limit
  of 150,000 tests for all its pairs (ADR-0206 item 3), and the 378 pairs need more.
- The preview of one pose took 18.6 s to 23.2 s. A preview gives only the pairs whose state changes, and it has the same
  limit for all its pairs. Each pair that it gave was in the state `limit` before the pose. A fault that is present at rest
  and at the pose does not show. So step 1 gives no answer for the SIXpack, at any time. On the walk of R37 the preview gave
  no fault, and this query gave two faults at each pose: each cap overlaps its front hip servo.
- The 378 pairs, each in its own `CheckInterference`, took 238 s. The most work of one pair was 51,727 tests, so each pair
  is below the limit of one check.

The session also found an error: `KernelProjection.OfRecord` keeps a solid under a key that holds the placement of the record,
but on a miss it builds the solid at the placement of the Document. A record with the placement of a pose got the solid of the
Document. No query used such a record before this ADR.

## Decision

1. **The query.** `CheckPoses` takes `poses`, and the optional `bodyIds`, `intendedPairs` and `margin`. A parameter of a query
   is flat (ADR-0016), so `poses` is one text: the poses are separated by `|`, and the values of one pose by `,`. A value is
   `jointId:cos:sin` for a pivot and `jointId:distance` for a slider. The client turns an angle into a cosine and a sine
   (determinism rule 2). An empty pose is the Document as it is, and a joint that a pose does not name keeps its value. The
   query checks each value as `SetJointValue` checks it: the joint exists and is not fixed, the value has the form of the
   kind, and it is inside the limits. A text that is not valid gives `E-CHECK-POSE-INVALID`; the other refusals give the
   codes of `SetJointValue`. `bodyIds` and `intendedPairs` have the form of `CheckInterference`.
2. **The placements in memory.** The query computes the placement of each body of a pose through the joint tree, as
   `SetJointValue` does (ADR-0193 items 3 and 4), with + − × ÷ and sqrt only. Each value takes the placement of the parent
   of its joint in the pose, so the order of the values does not change the answer. The query writes nothing to the log,
   makes no fork and changes nothing. The solid of a body at a pose is its shape at the placement of the pose; the query does
   not use the solid that `OfRecord` keeps for the Document. A body that the next pose does not move keeps its solid and the
   test of its shells, so a pose costs work only for the bodies that it moves.
3. **The pairs.** The query does not check an intended pair: each pair of `intendedPairs` and the two bodies of each joint.
   A pair whose boxes are apart by more than the margin on one axis is clear with no other test, because its gap is at least
   that distance. The margin is 1 mm by default. Each other pair gets the check of `CheckInterference`, with the same class,
   gap and fault.
   A pose with no contact is `not-verified` when a joint of a moving body waits, and `waitingJoints` names it (ADR-0807 item 6).
   A transmission to a joint that the pose gives no value does the same, in `transmissions`.
4. **The limits.** One query holds at most 20 poses, a cycle of a gait. Each pair of a pose, and the test of the shells of
   each body, has the limit of one check (150,000 tests, ADR-0206 item 3), and not a share of one limit. A pair above its
   limit has no answer: it goes into `limited`, the state of the pose is `limit`, and the pose goes on with the next pair. A
   body whose shells pass the limit is the pair of the body with itself, and it gives no other pair. A body of more pieces
   than the limit of `CheckInterference` is refused with `E-CHECK-WORK-LIMIT`, as in that query.
5. **The answer.** `PosesInfo` holds one `PoseCheck` for each pose, in the order of `poses`, and the margin. A `PoseCheck`
   gives the index, the state (`checked` or `limit`), the faults, the near pairs (gap at most the margin), the closest pair
   that is not a fault, the counts of the clear, the intended and the checked pairs, the work, and the limited pairs. Each
   answer is of the pose and not of the path between two poses. A body can go through another body between two free poses.
6. **The order (amends ADR-0214 item 6).** On 2026-12-06 the session asked: "Should I finish K28 step 2 and R37 now, or
   should R37 wait as ADR-0214 says?" The owner answered "Finish now". So K28 step 2, then R37, come now, before P26, R43,
   P27 and P17b. R37 does not wait for P17b and P27. Its agent builds the robot with commands, as the surface of today
   allows, and sends the change that it proposes as one proposal that the person accepts.

## Alternatives considered

- **A larger limit for the preview.** The preview replays the whole log at each pose and gives only the changed pairs, so a
  fault that does not change stays hidden. A larger limit makes each pose slower and does not show such a fault.
- **A limit for each pair in the preview.** It changes the check of each preview of each proposal (ADR-0185, ADR-0193) for one
  use, and the replay of the log at each pose stays.
- **`SetJointValue` on the Document, one pose at a time, then `CheckInterference`.** It writes each pose into the log and the
  undo, and one check of the SIXpack stops at the limit.
- **One limit for the whole query.** A pose with many near pairs stops the poses after it. The measure gave each pose of the
  walk 187,000 to 650,000 tests.

## Consequences

**Good:** an agent gets a full answer for each pose of a gait in one request, with no change of the log, of the undo or of
the replay. A pair that does not change state between poses still shows its fault. The answer is the answer of the commands:
a test compares each pose with `SetJointValue` and `CheckInterference`, for bodies of the engine and for a mesh body. No change
of `Design.Contracts`.

**Bad:** the query is slow on mesh bodies. On the SIXpack, 5 poses of the walk took 205 s with the margin of 1 mm and 260 s
with a margin of 5 mm, so about 40 s for one pose. A query holds the serial lock of the session (`DocumentSession.Query`), so a
command of the person waits while the query runs; a query of 20 such poses holds it for about 14 minutes. Register entry
R-0095 records this cost. The solids that the query keeps live for one query only.

**Next:** R37 uses the query on the walk of the SIXpack. Ways to make it faster, if R-0095 needs them: a nearest-point search
that stops at the margin, the reuse of the answer of a pair whose two bodies move together, and a query that runs on a copy of
the Document outside the lock.

## History

- 2026-12-06 · TASK-0524 · Accepted. The owner answered "Finish now"; the session chose items 1 to 5 with the measure of the
  SIXpack.
- 2026-12-14 · TASK-0552 · ADR-0239 amends item 3: the query checks the two bodies of a joint as each other pair, and does not
  check a pair of `intendedPairs` only (row P11e).
- 2026-12-25 · TASK-1626 · Amended by ADR-0807: a pose with a joint that waits is `not-verified`.
