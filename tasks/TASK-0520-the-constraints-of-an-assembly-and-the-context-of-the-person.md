---
id: 0520
title: The record of the answers of 2026-12-05 on the constraints of an assembly and the context of the person, in an ADR and the roadmap
status: Active
phase: P0.214
opened: 2026-12-05
depends-on: [0519]
governed-by: [0212]
writes:
  create:
    - tasks/TASK-0520-the-constraints-of-an-assembly-and-the-context-of-the-person.md
    - docs/adr/0212-the-constraints-of-an-assembly-and-the-context-of-the-person.md
    - docs/proposals/2026-12-04-owner-review-pc.md
    - docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md
    - docs/proposals/2026-12-05-the-constraints-of-an-assembly.md
    - docs/proposals/2026-12-05-research-constraint-issues.md
  modify:
    - tasks/TASK-0520-the-constraints-of-an-assembly-and-the-context-of-the-person.md
    - docs/adr/0212-the-constraints-of-an-assembly-and-the-context-of-the-person.md
    - docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md
    - docs/proposals/2026-12-05-the-constraints-of-an-assembly.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
    - 3DEngine/**
    - 3DEngine.App/**
    - 3DEngine.Android/**
---

# TASK-0520 — The record of the answers of 2026-12-05 on the constraints of an assembly and the context of the person, in an ADR and the roadmap

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-04 the owner gave a review of the sessions on the PC with the shelf and the lamp bracket. On 2026-12-05 a planning
session wrote two proposals and the owner answered them:

- `docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md`, Q1 to Q7: "All A".
- The joint at the current place: kept (research question Q9 A, then "Yes, confirm J1").
- `docs/proposals/2026-12-05-the-constraints-of-an-assembly.md`, C1 to C6: "All A".
- A requirement: the view shows each constraint, so a body that only rests on another looks different from a body that a
  constraint holds.

A first record of Q1 to Q7 (P0.213, TASK-0516, ADR-0210, v0.499) was made on the branch `owner-review-2026-12-04` and not
merged. Other work then took those numbers on `main`, and the constraint proposal replaced part of that record. This task
makes the record again from `main` with new numbers.

## Goal

An ADR and the roadmap hold the answers, so that a later session finds the decision in the repository and not in a
transcript.

## Scope (in)

- The four proposals: the review of the owner as the owner gave it, with its map; the first proposal; the constraint
  proposal; the research report.
- ADR-0212: the decision, and the ADR that each new row amends when it is built.
- `docs/roadmap.md`: the rows P0.214, P11c, P11d, P11e, P17b, P23, P25, R38, R38b, R39, R40, R41 and K30, and a paragraph of
  the order.
- `docs/adr/README.md`: the row of ADR-0212.

## Scope (out)

- Code. Each row opens its own ADR when it changes the Document, the contract or the surface.
- The amendments of the earlier ADRs (ADR-0212 item 12).
- The review of the phone and the goldfish review of the whole list. They come later.
- The branch `owner-review-2026-12-04`. It stays unmerged.

## Acceptance criteria

- [x] ADR-0212 records Q1 A to Q7 A, the joint at the current place and C1 A to C6 A, and names the ADR that each row
  amends.
- [x] The roadmap holds each new row with its dependency, and the section "Order" gives the next rows.
- [x] Each proposal says that it is answered.
- [x] A review agent that did not write the change reviewed the diff, and the block "Method" of this task has its line
  "Self-review:".

## Outcome

Status: Active

## Method

Mechanical: the rows and the order of the proposals in the roadmap; the index of the ADRs; the copy of the proposals from the
branch `owner-review-2026-12-04` (`f0661d98`) and of the research report from `998cc0be`.
Judgement:  that R38b comes after P11e and P23 after R38b, so the rows after R37 have one order; that no register entry is needed, because no
            question of the owner stays open (the proofs of P11d are work of that row); that the research report enters
            the repository as the source of the ADR.
Weakest:    no gate holds the decision itself; the rows hold it when they are built. The closed forms of P11d are checked on
            paper only. The behaviour of the other CAD tools comes from their own pages and from the research agents.
Self-review: a review agent that did not write the change read the staged diff. It found two must-fix points: the ledger
            missed the failed Windows job of run 47557626922, and ADR-0212 item 2 said that a resize moves the child
            today. It found six should-fix points: P11e must amend ADR-0157 item 5 and handle R-0093; item 10 and row K30
            gave two classes; the ADR did not say what happened to Q1 A and Q3 A; row R37 kept the old order; the first
            proposal named ADR-0210 as if it were on main. This task corrected each one, and five nits: C2 A in item 11,
            CAD at its first use, "P0.213" in the first proposal, the order of P23 in that proposal, and the targets of
            the guide in P23. It kept "Done at v0.503" in the row, as the earlier records do.

## Progress

- 2026-12-05: the owner answered C1 to C6 "All A" in the planning session. The branch `constraints-record` starts from
  `main` at v0.502 (`f69339a3`).
- 2026-12-05: a review agent read the staged diff; this task corrected its findings (block "Method").
- 2026-12-05: commit `bd0cdffc`. Then the owner added the requirement to see each constraint in the view: ADR-0212 item 13
  and row R38.
