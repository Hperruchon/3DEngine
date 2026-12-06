---
id: 0522
title: The record of the answers of the owner on the interaction of the person and the agent, in an ADR and the roadmap
status: Active
phase: P0.216
opened: 2026-12-06
depends-on: [0521]
governed-by: [0214]
writes:
  create:
    - tasks/TASK-0522-the-record-of-the-answers-on-the-interaction.md
    - docs/adr/0214-the-interaction-of-the-person-and-the-agent.md
  modify:
    - tasks/TASK-0522-the-record-of-the-answers-on-the-interaction.md
    - docs/adr/0214-the-interaction-of-the-person-and-the-agent.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/register.md
    - docs/CURRENT-STATE.md
    - docs/proposals/2026-12-05-the-interaction-of-the-person-and-the-agent.md
    - docs/proposals/2026-12-05-research-ai-interaction.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
    - 3DEngine/**
    - 3DEngine.App/**
    - 3DEngine.Android/**
    - docs/guides/**
---

# TASK-0522 — The record of the answers of the owner on the interaction of the person and the agent, in an ADR and the roadmap

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

TASK-0521 (P0.215, v0.504) wrote a research report and one model of the interaction of the person and the agent in the
window (`docs/proposals/2026-12-05-the-interaction-of-the-person-and-the-agent.md`). The owner took A for Q1 to Q4 on
2026-12-05 and A for Q5 on 2026-12-06, and said "Yes, record them". Register entry R-0094 waits for this record.

## Goal

One ADR holds the answers Q1 to Q5 and the corrections of section 6 of the proposal. The roadmap has the new rows P26, R43
and P27, the order, and a note on R37. R-0094 closes.

## Scope (in)

- ADR-0214, an index line in `docs/adr/README.md`.
- The rows P26, R43 and P27 in `docs/roadmap.md`, a note on R37, and the order in the section "Order".
- R-0094 moves to "Closed".
- A ledger entry v0.505.

## Scope (out)

- The row P17b. It is on the unmerged branch `constraints-record`. ADR-0214 holds its new text, and the task that merges
  that branch writes it into the row.
- The guide for an agent (`docs/guides/**`). The rule "an edit of the person is intent" goes into the guide with P17b.
- Each change of the surface or the window. Each row opens its own ADR.

## Acceptance criteria

- ADR-0214 has the status `Accepted`, gives Q1 to Q5 and the corrections, and passes the gates of the ADRs.
- The roadmap rows cite ADR-0214. R-0094 is closed with the reason.
- `dotnet test`, the write-set check and the repository gates pass.

## Notes for the implementer

- The R37 session planned TASK-0521, ADR-0213 and v0.504 (a memory note of 2026-12-06). This branch took TASK-0521, v0.504,
  TASK-0522, ADR-0214 and v0.505. The branch that merges second renumbers.

## Outcome

Status: Done · commit (the merge of the branch research-ai-interaction) · v0.505

## Method

Mechanical: the index line, the closed entry R-0094, the ledger entry and the citations of ADR-0212 of `constraints-record`.
Judgement:  the text of each row and of ADR-0214 from the answers; the order of P26, R43, P27, P17b and R37.
Weakest:    R37 waits for two rows, one of which waits for the merge of `constraints-record` (the owner confirmed it).
Self-review: the session read its own staged diff against the proposal; it found the citations of the wrong ADR-0212.

## Progress

- 2026-12-06: opened on the branch `research-ai-interaction` after the merge of `main` at `cc86a476` and the close of
  TASK-0521. Numbers checked on `main` and on each unmerged branch: TASK-0522, ADR-0214 and v0.505 were free. ADR-0213 is
  left free for the R37 session.
- 2026-12-06: ADR-0214, the rows P26, R43 and P27, the note on R37, the order, the closed R-0094 and the ledger entry v0.505.
  The proposal, the report and R-0094 cited the ADR-0212 of `constraints-record`, which on `main` is now the mesh tools of
  R36; each citation now names the branch. The write set got the report for that correction.
- 2026-12-06: the owner answered "Yes, R37 waits" to the question if R37 waits for P17b and P27. ADR-0214 ("Next") and the
  ledger entry record it. No branch of R37 existed; the session "Finish the work queue in autonomy" got a message with the
  decision and the numbers of this branch.
