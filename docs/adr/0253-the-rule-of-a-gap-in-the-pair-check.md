---
id: 0253
title: The rule of a gap in the pair check - each pair that is apart against the value of a requirement
status: Amended
topic: Geometry, assembly, agent
date: 2026-12-18
supersedes: []
superseded-by: []
amends: ['0182']
amended-by: ['0303', '0401', '0403']
affects:
  - Design.Core/Queries/CheckInterferenceQuery.cs
  - Design.Core/Queries/CheckInterferenceQueryHandler.cs
  - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
  - Design.Tests/Queries/GapRuleTests.cs
enforced-by: Design.Tests/Queries/GapRuleTests.cs
notes: Row P13b, step 1, TASK-0569. The owner ordered autonomous work on 2026-12-18; the session took the recommended option for each choice and records the options here. The other parts of P13b change Design.Contracts and wait for the owner.
---

# ADR-0253 — The rule of a gap in the pair check: each pair that is apart against the value of a requirement

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0157 item 7 says that the rule of a gap is a requirement (P13) with a value of the process, and that its result has the
class "depends on data". Row P13b holds this rule, the assumptions, and the intended contacts that no joint declares
(ADR-0226, "Next"). The assumptions and the intended contacts need new records in `Design.Contracts`, so they wait for the
owner (`CLAUDE.md`, "Stop and ask"). The rule of a gap needs no new record: a requirement of P13a holds the value.

ADR-0252 (row K30b) compares the smallest gap of the print measures with a requirement. The pair check `CheckInterference`
(ADR-0182) gives the gap of each pair, and a person or an agent reads it to find each pair that is too near.

On 2026-12-18 the owner ordered autonomous work on the roadmap and no design questions. The session took the recommended option
for each choice below and records the other options.

## Decision

1. **The query names the requirement (choice C1, option A).** `CheckInterference` takes one more optional parameter,
   `gapRequirementId`. The requirement has the rule of ADR-0252 item 2: it is in the Document, its unit is `mm` and its value is
   a finite length above zero. Else the query gives `E-REQUIREMENT-NOT-FOUND` or `E-CHECK-LIMIT-INVALID`, before it reads the
   geometry. A check with no requirement gives the answer of ADR-0182, and a preview of a proposal gives no requirement.
2. **Each pair (choice C2, option A; amended by ADR-0303 item 5).** The answer gives `gaps`, a check of ADR-0252 item 5 with the
   measure `gap`: one item for each pair, in the order of the pairs, with its two bodies, its gap and `meshOnly`. A gap
   below the value fails; else it passes. An intended pair and the pair of a joint are judged too, because the value is a
   gap of the process, not of the design. A pair that has the field `fault` fails. Each other pair that touches or overlaps
   is undecided.
3. **The class and the outcome (amended by ADR-0303 item 5 and ADR-0401 item 6).** The check has the class `DependsOnData`, and its outcome is `fail` when
   an item fails, else `undecided` when an item is undecided or when
   it has no item, else `pass`. The pairs, their classes and their faults do not change.

## Alternatives considered

- **C1 B: the requirement as a parameter of each check that measures a gap (CheckTravel, CheckEnvelope) in the same row.** Each
  of those checks has its own tolerance (ADR-0195 item 3). A later row can add the parameter when a case asks for it.
- **C2 B: a fault for each pair below the value.** The field `fault` then mixes the geometry and the data, and each client of
  the pair check (the status line, the preview of a proposal) would change.
- **C2 C: no item for an intended pair or a joint pair.** A pin in a hole printed in place is a joint pair, and its clearance is
  the gap that the process limits.

## Consequences

**Good:** the pair check gives each pair that is too near for the process, with the class of ADR-0157 item 7, and no
contract changes. The rule reuses the check of ADR-0252, so the two answers have one form.

**Bad:**
- The caller must name the requirement each time, because a requirement does not say what it limits (ADR-0252, C1 B).
- The status line and the preview of a proposal do not show the rule. No row asks for it yet.

## History

- 2026-12-18 · TASK-0569 · Accepted: the recommended option for C1 and C2, under the autonomous order of the owner of
  2026-12-18. Amends ADR-0182 items 1 and 5.
- 2026-12-25 · TASK-0807 · ADR-0401 amends item 3: a check with no item is undecided.
- 2026-12-25 · TASK-0664 · Amended by ADR-0303: items 2 and 3. A contact is undecided, and an overlap fails.
- 2026-12-25 · TASK-0811 · Amended by ADR-0403: the word holds for the true round faces, and an excluded body has no word.
