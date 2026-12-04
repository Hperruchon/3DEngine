---
id: 0509
title: A review after fifteen product milestones with a self-review of each task, the record of the council of 2026-12-04, and the rows of the two robots
status: Done
phase: P0.208
opened: 2026-12-04
depends-on: [0507]
governed-by: []
writes:
  create:
    - tasks/TASK-0509-fewer-reviews-council-and-robot-rows.md
    - docs/proposals/2026-12-04-architecture-council.md
    - docs/proposals/2026-12-04-queue-motion-and-fem.md
  modify:
    - tasks/TASK-0509-fewer-reviews-council-and-robot-rows.md
    - CLAUDE.md
    - docs/templates.md
    - Engine.Tests/Governance/CodebaseReviewGateTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - 3DEngine/**
    - 3DEngine.App/**
    - 3DEngine.Android/**
    - docs/CHARTER.md
---

# TASK-0509 — A review after fifteen product milestones with a self-review of each task, the record of the council of 2026-12-04, and the rows of the two robots

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-04 a planning session measured the cost of the codebase reviews. The 58 files of `docs/reviews/` hold 721
findings: 2 critical, 60 high, 204 medium and 455 low. In 2026-11 the rule of TASK-0083 (a review after four product
milestones or twelve ledger entries) gave 40 reviews, and the last 12 of them found 0 critical and 2 high findings. 282 of the
489 ledger entries are reviews or fix tasks.

The owner answered three questions in the chat on 2026-12-04:

- **Q1 A.** A deep review only after fifteen product milestones, or when the owner asks for one; no limit of twelve
  entries; each task reviews its own diff before its merge; a medium or low finding gets no task of its own, and a task that
  changes its file corrects it.
- **Q2 A.** A council of independent review agents examines the coherence of the charter, the ADRs, the gates and the code
  one time now. The owner said: "let's use a llm council on all the task for tonight".
- **Q3 A.** Four new rows make the two hexapod robots of the owner (Spiderbot V6 and SIXpack) the test case after K24: a
  connector on a mesh body, K24 also for mesh bodies, a sequence of poses on a preview copy, and a URDF export. The owner also
  asked how to formulate the next objectives for the simulation of an assembly in motion, and maybe for FEM (finite element
  method).

## Goal

The review rule, its gate and the self-review follow Q1 A, and the council report and the plan of Q2 A and Q3 A are in
`docs/proposals/` with their rows in the roadmap.

## Scope (in)

1. `docs/templates.md` sections 2 and 7, `CLAUDE.md` and `CodebaseReviewGateTests`: the limit of fifteen product milestones,
   no limit of entries, the line "Self-review:" in the block "Method" of each Done task of the ledger entry of TASK-0509 or of a later entry, and medium and low
   findings with no task of their own.
2. `docs/proposals/2026-12-04-architecture-council.md`: the verified findings of the council.
3. `docs/proposals/2026-12-04-queue-motion-and-fem.md`: the assessment of the queue, the proposed order, and the proposed
   wording of the objectives for motion simulation and FEM, for a decision of the owner.
4. `docs/roadmap.md`: the four rows of Q3 A, the order of 2026-12-04, and the correction of the false sentence "The next
   milestone is 'CAD on one part'" (that milestone was complete at v0.109).

## Scope (out)

- A change of `docs/CHARTER.md`: the owner decides each objective. The proposal gives the wording only.
- A correction of a finding of the council: each one waits for the owner, or for the task that changes its file.
- The code of the four new rows.
- The branches of the phone lane (R34, R35).

## Acceptance criteria

- [x] `A_Review_Is_Not_Overdue` uses the limit of fifteen product milestones and no limit of entries.
- [x] A Done task of the ledger entry of TASK-0509 or of a later entry without a line "Self-review:" fails a gate; an
  injection shows it.
- [x] The two proposals and the rows are in the repository, and each design detail that the owner did not decide is
  marked as a proposal.
- [x] A review agent that did not write the change reviewed the diff, and the block "Method" of this task has its line
  "Self-review:".
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.


## Outcome

Status: Done · commit (the merge of the branch p0208-renumber) · v0.493

## Method

Mechanical: the limit of the gate and its cases; the rows K26, K28 and P22a; the record of the council and of the panel.
Judgement:  the start of the rule at the ledger entry of TASK-0509 and not at a task number; the place of the line
            "Self-review:" in the block "Method"; which design details of the rows stay proposals.
Weakest:    the robot counts come from the sizes of the STL files, and nobody imported the files; the council read the code
            and ran nothing. No gate holds the rule for medium and low findings.
Self-review: a review agent that did not write the change read the diff of cc37db3d; 87ace1b3 and 9063c7fd correct its
            findings (TASK-0509, Progress). The session of the merge read the diff against `main` at v0.492 and corrected
            the counts and the versions of the ledger entry.

## Progress

- 2026-12-04: the owner answered Q1 A, Q2 A and Q3 A in the chat. The council runs as a workflow on a read-only worktree at
  `8828a72e` (v0.489): six lenses, one skeptic for each finding, a planning panel of three, and two judges.
- 2026-12-04: a review agent read the diff. Corrections: the gate reads the line "Self-review:" in the block "Method" only,
  with a case for a Windows line end; the ledger entry takes v0.491 after R35 (v0.490) on `main`, and R34 takes the next
  free version; the roadmap rows mark each open design detail as a proposal, and the order says that C1 and C2 wait for
  the owner; the rule names where a task finds the open medium and low findings. The branch took `main` at v0.490.
- 2026-12-04: run 47233957210 of `87ace1b3` passed on each job. A parallel session reported that P0.207 (TASK-0510)
  merged on `main` at v0.491 and that K24 takes v0.492. TASK-0510 has no line "Self-review:", so the rule now starts at
  the ledger entry of TASK-0509 and not at a task number. This task takes the next free version at its merge.
- 2026-12-04: the owner said "Merge P0.208". The branch p0208-renumber starts at 9063c7fd and takes `main` at v0.492
  (eb1b70ac), with P0.207 (v0.491) and K24 (v0.492). This task takes v0.493. The conflicts were the test floor, the rows
  P0.207 and K24, the section "Order" of the roadmap and the ledger; the counts of the ledger entry are corrected.
- 2026-12-04: run 47288884919 of `e2aec5d3` passed on each job. Closed at v0.493.
