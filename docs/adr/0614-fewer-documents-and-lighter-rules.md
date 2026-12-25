---
id: 0614
title: The plan has fewer documents, and only a few changes need another agent or a planted fault
status: Accepted
topic: Process, run
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0288', '0290']
amended-by: []
affects:
  - CLAUDE.md
  - docs/INDEX.md
  - docs/design/lane/order.template.md
  - Design.Tests/Governance/CodebaseReviewGateTests.cs
enforced-by: Design.Tests/Governance/CodebaseReviewGateTests.cs
---

# ADR-0614 — Fewer documents and lighter rules

## Context

Each row cost a task file, an ADR, lines in several documents, a review by another agent and planted faults. Each line that an agent reads
is paid again at each later turn. The owner wants to keep the speed of the run. He decided the five points below on 2026-12-25.

## Decision

1. The roadmap, the French plan of the run, the review of the plan, the table of the old charter numbers and the run sheet of the STL
   demonstration leave the repository. `docs/INDEX.md` names the commit that holds them. The counter of the reviews reads the phase in the
   heading of each ledger entry.
2. `docs/INDEX.md` has one short line for each folder.
3. For each row, the minimum is a short task file and a short ledger entry. An ADR is only for a real choice.
   `docs/fr/ou-on-en-est.md` stays.
4. Another agent reviews only a change of a calculation, of a gap or a clearance, or of the form of the saved projects. Another change
   merges when the quick check passes.
5. Planted faults are only for a calculation, at most five in a row. A change of a gate still needs its injected violation.

## Consequences

**Good:** a row writes and reads less.
**Bad:** a fault in the window, a text, a tool or a gate can reach `main` with no second reader. The codebase review finds it later.
**Next:** nothing.

## History

- 2026-12-25 · TASK-1223 · The record is written.
