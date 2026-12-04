---
id: 0511
title: The record of the answers of 2026-12-04 to the questions on motion, simulation and FEM, in the charter and the roadmap
status: Done
phase: P0.210
opened: 2026-12-04
depends-on: [0509]
governed-by: [0055, 0118, 0126, 0207]
writes:
  create:
    - tasks/TASK-0511-the-answers-on-motion-simulation-and-fem.md
    - docs/adr/0207-the-geometry-of-a-motion-in-the-engine-and-its-physics-outside.md
  modify:
    - tasks/TASK-0511-the-answers-on-motion-simulation-and-fem.md
    - docs/CHARTER.md
    - docs/adr/0126-assemblies-with-joints-and-geometric-checks.md
    - docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - 3DEngine/**
    - 3DEngine.App/**
    - 3DEngine.Android/**
---

# TASK-0511 — The record of the answers of 2026-12-04 to the questions on motion, simulation and FEM, in the charter and the roadmap

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

TASK-0509 (P0.208) put the proposal `docs/proposals/2026-12-04-queue-motion-and-fem.md` in the repository, with its
questions Q1 to Q13. The proposal also holds the wording of the charter for motion simulation and FEM (finite element
method). On 2026-12-04 the owner answered in the planning session: "C1 A, C2 A, Q1-Q13 all A". P0.211 takes C1 and C2.

## Goal

The charter, an ADR and the roadmap hold the answers Q1 A to Q13 A, so that a later session finds the decision in the
repository and not in a transcript.

## Scope (in)

- `docs/CHARTER.md`: objective 11, objective 16, the non-goal "Simulation and analysis" and anti-objective 15, with the
  words of items 1 to 4 of section "Objectives for motion simulation and FEM" of the proposal (Q7 A).
- ADR-0207: the decision of Q1 A to Q13 A. It amends ADR-0126 item 1 (the charter words) and ADR-0157 item 12 (the
  validation cases).
- `docs/roadmap.md`: the rows P0.209, P0.210, P0.211, K27, K29, K14.0, R36, R37, P22b and P24; the decided form of K26, K28
  and P22a; R24, P12 and P13 after R37 (Q6 A); one sentence for objective 13 and track V (Q11 A); and the order.

## Scope (out)

- Code. Each row opens its own ADR when it changes the Document or the contract.
- Findings C1 and C2 of the council: P0.211.
- Anti-objective 5: item 5 of the proposal waits for P24.

## Acceptance criteria

- [x] The charter holds the words of items 1 to 4 of the proposal, with the sentence "Code of `Engine.*` starts no external
  program", and the charter still numbers twenty objectives.
- [x] ADR-0207 records Q1 A to Q13 A, and ADR-0126 and ADR-0157 name it in `amended-by` and hold the current words.
- [x] The roadmap rows of the proposal are in the roadmap, and no row calls a decided detail a proposal.
- [x] A review agent that did not write the change reviewed the diff, and the block "Method" of this task has its line
  "Self-review:".

## Outcome

Status: Done · commit 271e9dd0 · v0.495

## Method

Mechanical: the charter words of items 1 to 4 of the proposal; the rows of the proposal in the roadmap; the index of the
            ADRs.
Judgement:  that ADR-0207 amends ADR-0126 item 1; that "all A" covers item 7 of the proposal, which had no question;
            that `Engine.*` in anti-objective 15 means the engine code of `CLAUDE.md`; that Q4 A is overtaken by K24.
Weakest:    no gate holds the rule "no external program" or the same export bytes; nobody imported the robot files.
Self-review: a review agent that did not write the change read the diff before 271e9dd0. It found one must-fix (the
            reading of `Engine.*`) and eight should-fix points, and 271e9dd0 corrects each one.

## Progress

- 2026-12-04: the owner answered "C1 A, C2 A, Q1-Q13 all A" in the planning session. The branch starts from `main` after
  the merge of P0.208.
- 2026-12-04: a review agent read the diff. Corrections: ADR-0207 item 1 says which projects `Engine.*` means; item 14
  says that the session took "all A" to cover item 7; item 5 makes a new row a decision of the owner; `affects` names the
  charter; the rows K26, K28 and P22a name the two meanings of "Q3 A"; the row K24 records Q4 A as overtaken.
- 2026-12-04: the session of the queue merged `main` at v0.494 (P0.212, TASK-0513) into this task on the branch
  `p0210-renumber`, with the approval of the owner in that session; this task takes v0.495.
- 2026-12-04: run 47317339181 of `57588595` passed on each job. Closed at v0.495.
