---
id: 0824
title: Most of the work of a row is its code, with fewer tests, reviews and planted faults
status: Amended
topic: Process, run
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0614']
amended-by: ['0884']
enforced-by: Design.Tests/Governance/CodebaseReviewGateTests.cs
---

# ADR-0824 — Most of the work of a row is its code

## Context

In the night of 2026-12-26 the tests took 24 % of the tokens, the reviews 19 %, the code 17 %, the documents 16 % and the planted faults
10 %. The owner decided on 2026-12-26: the code must reach 40 to 50 %, the planted faults 5 %, and the tests and the reviews take less.

## Decision

1. A row writes one test for each line of its acceptance, with its cases in one table. The tests are not longer than the code.
2. Another agent reviews only a calculation that can say "good", a gap or a clearance, or the form of the saved projects. It reads the code
   and not the tests. It looks one time. A second look follows only a false "good" or a lost project.
3. The input of each finding becomes a case of a test.
4. Planted faults are only for a calculation that can say "good", at most two in a row. A change of a gate keeps its injected violation.
5. A ledger entry has at most 8 lines, a new task file at most 45 lines and a new ADR at most 45 lines.

## Consequences

**Good:** a row costs less for the same code.
**Bad:** a correction of a high finding that is not a false "good" reaches `main` with no second reader. Fewer planted faults show fewer
weak tests. A false "good" that the first look does not see stays until the codebase review.
**Next:** measure the split again after about 20 rows. If a false "good" reaches `main`, the second look comes back for calculations.

## History

- 2026-12-26 · TASK-1657 · The record is written.
