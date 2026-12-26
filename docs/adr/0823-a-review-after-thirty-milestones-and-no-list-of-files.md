---
id: 0823
title: A review follows thirty product milestones, and a record lists no files
status: Accepted
topic: Process
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Governance/CodebaseReviewGateTests.cs
notes: Phase P0.522, TASK-1654. The owner, 2026-12-26 - each row must cost fewer tokens.
---

# ADR-0823 — A review follows thirty product milestones, and a record lists no files

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-26 the owner accepted three points of a report on the tokens that each row costs.

- Four lanes reach fifteen product milestones in a few hours. So a codebase review came many times each day.
- Each record held a field `affects` with its files. A gate made `governed-by` of each task equal to the records whose files
  met the write set. So an agent read each of these records. A moved file or a new comment also changed the field and the
  history of a record, with no change of a decision.
- The plan needs many runs of one calculation. ADR-0811 permits them, and the determinism rules of `CLAUDE.md` did not say it.

## Decision

1. A codebase review is due when more than thirty product milestones follow the last review, or when the owner asks.
   `CodebaseReviewGateTests` holds the limit. In the plan of the order, the review starts when 23 rows are counted.
2. A record has no list of files. The field `affects` leaves each record and the template, and `AdrGateTests` refuses it.
3. `governed-by` of a task gives the records that the writer of the task follows. `TaskGovernanceGateTests` holds that each one
   is in force, for a Ready or Active task.
4. A code file that cites ADR-0082 or a later record cites one that has a file. `AdrCitationGateTests` holds it. The rule that
   the list of the record matches the citing file leaves.
5. `CLAUDE.md` gives the limit of item 1, and states the rule of ADR-0811 as rule 7 of its determinism rules.

## Consequences

**Good:** an agent reads only the records that its task needs. A moved file changes no record. A review comes half as often.

**Bad:** no gate finds a record that a task forgets. The review of the change or the next codebase review must find it. A
codebase review looks at twice as much work, and a fault can stay twice as long.

**Next:** none.

## History

- 2026-12-26 · TASK-1654 · The record.
