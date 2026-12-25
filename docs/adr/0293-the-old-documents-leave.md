---
id: 0293
title: The old documents leave the repository, and git keeps them
status: Accepted
topic: Process
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Engine.Tests/Governance/AdrGateTests.cs
  - Engine.Tests/Governance/CodebaseReviewGateTests.cs
  - Engine.Tests/Governance/TaskGovernanceGateTests.cs
  - Engine.Tests/Governance/WriteSetGateTests.cs
enforced-by: Engine.Tests/Governance/AdrGateTests.cs
notes: Phase P0.285, TASK-0653. The owner, 2026-12-24 - the old documents leave.
---

# ADR-0293 — The old documents leave the repository, and git keeps them

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner said on 2026-12-24 that no unused document stays (`docs/design/order.md`, section 5.1). At v0.641 the repository held 639
task files, 66 reviews, 33 proposals and a ledger of 20,146 lines. The change of the names (P0.286) must read each file. Some gates
needed the old files: a review names the review before it, a withdrawn decision had an archive, and a task names the tasks before it.

## Decision

1. **The commit `e4ded768` holds the old documents.** `docs/INDEX.md` gives this commit and the commands that open an old file. A
   later cleaning adds its commit there.
2. **What stays:** the last codebase review, the ledger from the version that this review examined, the task of each ledger heading
   that stays, each task that an open row names, and each open or accepted entry of the register. A row of the roadmap stays when it
   is open or when its task stays.
3. **A proposal leaves**, because each decision holds its own rule. A citation of a source is not a need: it becomes
   `e4ded768:<path>`, which `git show` opens. The records that stay (the ledger, the review and the closed tasks) keep their text.
4. **A withdrawn or superseded decision is deleted.** No folder holds it. The line "Removed numbers" of `docs/adr/README.md` keeps
   its number, and `AdrGateTests` refuses a record, a row or a plan with this number. It cannot see a deletion that forgets this line: the review of the task looks.
5. **The review that stays has `previous: none`.** Its section on the earlier findings stays complete.
6. **`depends-on` is checked for an open task only.** A closed task is a record, and the tasks that it names can leave.
7. **The line "Self-review:"** is necessary in the task of each ledger heading. No entry is older than this rule now.
8. The head of `docs/register.md` gives the highest used number of each block. A number is used one time.
9. ADR-0157, ADR-0162, ADR-0213 and ADR-0214 had only proposals in the field `affects`. Each one now names its own file.

## Alternatives considered

- **Keep the proposals that a decision cites.** Then 31 of 33 stay, and nobody needs their text to obey the decision.
- **A second repository for the old files.** Git holds them already.

## Consequences

- A search in the repository finds no old rule. A search in the old files needs the commit.
- A copy of the repository with no history does not hold the old files.
- The next codebase review compares its measures of the rule files with the values after this cleaning.

## History

- 2026-12-25 · TASK-0653 · First version.
- 2026-12-25 · TASK-0653 · Another agent accepted this record and the changes in ADR-0157 and ADR-0207 (ADR-0289). It compared the
  criteria C1 to C11 with the design file: the meaning is the same.
