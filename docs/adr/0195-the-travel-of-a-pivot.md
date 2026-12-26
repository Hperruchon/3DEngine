---
id: 0195
title: The query CheckTravel turns a pivot from limit to limit in memory and gives its first contact, with a step that passes no contact
status: Amended
topic: Kernel, queries, assembly
date: 2026-11-28
supersedes: []
superseded-by: []
amends: []
amended-by: ['0196', '0206', '0239', '0619', '0807']
affects:
  - Design.Core/Queries/CheckTravelQuery.cs
  - Design.Core/Queries/CheckTravelQueryHandler.cs
  - Design.Core/Commands/JointTree.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Queries/CheckTravelTests.cs
enforced-by: Design.Tests/Queries/CheckTravelTests.cs
notes: Phase K12a, TASK-0490. The standing order of the owner of 2026-11-28 answers the choices of this ADR with the recommended option; no change of Design.Contracts.
---

# ADR-0195 — The query CheckTravel turns a pivot from limit to limit in memory and gives its first contact, with a step that passes no contact

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K12 asks for a query that checks a pivot from one limit to the other, sampled with a margin so that no contact between two
samples is missed, with the intended contacts exempt, and that gives the first contact angle to a stated tolerance; a slider gets
one exact sweep. ADR-0126 item 4 (D4) gives the guarantee: at each sample the gap must be more than the largest movement of a point
of the bodies that turn before the next sample, and the report states the step, the radius and the tolerance. ADR-0157 item 5
exempts the pair of a joint. P11a and P11b (ADR-0193, ADR-0194) gave the joints, their limits and the pairs of the joints.

The query changes no file of `Design.Contracts`: its records are in `Design.Core/Queries`. The standing order of the owner of
2026-11-28 answers the choices below with the recommended option.

## Decision

1. **The query (K12a).** `CheckTravel` takes `jointId` and an optional `tolerance` in millimetres. The joint is a pivot with
   limits; another joint gives `E-CHECK-TRAVEL-INVALID`, and an unknown joint `E-JOINT-NOT-FOUND`. The query writes nothing to the
   log and changes nothing: it computes the placements in memory, not with commands on a fork of the Document (recommended over a
   fork, which replays the whole log for each sample). The slider and its exact sweep are row K12b.
2. **The bodies.** The bodies that turn are the child of the joint and each body under it through tight joints, with the
   placements that the tree gives at each value (`JointTree.Subtree`); each other live body does not turn. A pair of the two
   bodies of any joint of the Document is exempt, as in `CheckInterference` (ADR-0194 item 3). A mesh body or a body with a fault
   gives the refusal of `MeasureTarget.SolidOf`. The value of a loose joint does not matter: the travel turns the joint as if it
   were tight.
3. **The step (ADR-0126 item 4).** The radius is the largest distance of a vertex that turns from the axis of the pivot, with a
   margin of 1e-9 for the rounding. At each sample the gap g is the smallest exact distance of a pair (`NearestPoints`), and the
   first sample also finds an overlap (`PlanarBoolean.Intersect`). A point at the radius r moves at most r times the chord of the
   turn, so a step whose chord times r is below g passes no contact. The step is the rest of the travel, halved by the formula of
   the half angle with `sqrt` only until it is not above a half turn and its chord is small enough; the travel ends with a sample
   at the upper limit. The tolerance is 0.01 mm by default, and the travel stops at the first sample whose gap is at most the
   tolerance. Each step uses `+ - * /` and `sqrt`, so each platform gives the same answer.
   ADR-0619 items 1 to 6 replace the steps: the turn is now cells, and a body may touch another one at a limit of the joint.
4. **The answer.** `TravelInfo` gives `free`, or the first `contact` (the value of the joint as a cosine and a sine of a length
   of one, the pair, and its gap), and the count of the samples, the radius, the tolerance and the two limits. No contact comes
   before the value of `contact`, and its gap is at most the tolerance.
   With a joint that waits at a moving body and no contact, `free` is absent and `waitingJoints` names the joint (ADR-0807 item 6).
   A transmission to another joint does the same, in `transmissions`.
5. **The limits of the work.** One sample may need at most the work of `CheckInterference` (ADR-0182 item 8), and a travel at
   most 4096 samples; above either, the query gives `E-CHECK-WORK-LIMIT`. ADR-0206 item 6 (TASK-0493): each sample has its own
   count of the tests with the limit of one check, and the travel reads the joined tiles of each body and one tree of each body
   that does not turn. ADR-0619 item 7: a turn has limits of its cells and of its distances, and above them it is not verified. A tolerance that is not a finite length above zero gives
   `E-CHECK-TRAVEL-INVALID` (new).

## Alternatives considered

- **Commands on a fork of the Document (P15).** The fork replays the whole log, so each sample costs a replay.
- **A fixed count of samples with a margin.** A fixed step needs a margin of the largest step everywhere, so it either misses
  nothing and is slow, or is fast and stops far from the contact. The conservative advance takes long steps where the gap is
  large.
- **Angles with `Sin` and `Cos`.** `CLAUDE.md` rule 1 covers the log only, but the answer of an agent must be the same on each
  platform, and the formula of the half angle needs `sqrt` only.

## Consequences

**Good:** an agent asks if a pivot can turn from limit to limit, and gets the first contact with its pair, with a guarantee that
no contact comes before it.

**Bad:**
- A travel whose bodies come near but do not touch over a long arc takes many short steps; the limit of 4096 samples refuses it.
- The radius bounds each point that turns, so a long arm makes the steps short near a small part.
- The answer is in doubles: the cosine and the sine of the contact have the rounding of the products of the steps.
- The slider has no travel until K12b.

## History

- 2026-11-28 · TASK-0490 · The record, Accepted under the standing order of the owner of 2026-11-28.
- 2026-11-28 · TASK-0491 · Amended by ADR-0196: item 1, a slider with limits has a travel, by one exact sweep.
- 2026-11-29 · TASK-0498 · Finding E259 of the third codebase review of 2026-11-28: when the turn from the lower to the upper
  limit is below a half turn in exact numbers, and the doubles of the first rest round to a turn just below a whole turn, no
  travel is left. So limits of one direction with two lengths give one sample, as `JointTree.InLimits` takes them.
- 2026-11-29 · TASK-0502 · Finding E264 of the codebase review of 2026-11-29, the other direction of E259: when the turn from
  the lower to the upper limit is beyond a half turn in exact numbers, and the doubles of the first rest round to a turn at or
  just above zero, the travel is a turn just below a whole turn, and its first step is a half turn.
- 2026-12-04 · TASK-0493 · ADR-0206 amends item 5: each sample counts its tests as they run, with the limit of one check, on the joined tiles of each
  body.
- 2026-12-14 · TASK-0552 · ADR-0239 amends item 2: a pair of the two bodies of a joint is no longer exempt. Its overlap at a
  sample stops the travel and its contact does not, and no point turns more than 1 mm between two samples (row P11e).
- 2026-12-25 · TASK-1626 · Amended by ADR-0807: a joint that waits, and a travel with no answer.
- 2026-12-26 · TASK-1637 · ADR-0619 amends items 3 and 5: the turn is cells, with two limits that give "not verified".
