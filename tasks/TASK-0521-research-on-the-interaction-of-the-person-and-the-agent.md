---
id: 0521
title: A research report and one model of the interaction of the person and the agent in the window, with questions for the owner
status: Active
phase: P0.215
opened: 2026-12-05
depends-on: [0519]
governed-by: []
writes:
  create:
    - tasks/TASK-0521-research-on-the-interaction-of-the-person-and-the-agent.md
    - docs/proposals/2026-12-05-research-ai-interaction.md
    - docs/proposals/2026-12-05-the-interaction-of-the-person-and-the-agent.md
  modify:
    - tasks/TASK-0521-research-on-the-interaction-of-the-person-and-the-agent.md
    - docs/proposals/2026-12-05-research-ai-interaction.md
    - docs/proposals/2026-12-05-the-interaction-of-the-person-and-the-agent.md
    - docs/register.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
    - 3DEngine/**
    - 3DEngine.App/**
    - 3DEngine.Android/**
    - docs/adr/**
    - docs/roadmap.md
    - docs/guides/**
---

# TASK-0521 — A research report and one model of the interaction of the person and the agent in the window, with questions for the owner

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-04 the owner reviewed the sessions on the PC (`docs/proposals/2026-12-04-owner-review-pc.md`, on the unmerged
branch `constraints-record`). The main loop that the owner wants is: understand the target, propose a change, preview it,
validate it, accept it, and keep an editable assembly. Items 3 and 4 of the review ask for a preview before an accept and for a
shared context.

A planning session found that row P17b ("add the rule propose first to the guide") rests on a false premise: section 1 of
`docs/guides/agent-loop.md` already says "Do not change the Document of a person with `POST /commands`", and the sessions of
the review changed the Document directly anyway. The planning session asked the owner to choose between a refusal of the
host, a notice with Undo, and text only. The owner did not answer, and asked for research first, so that the interaction is
planned as a whole and not row by row.

## Goal

The owner gets a research report on the interaction of a person and an AI agent in a visual design tool, and one model of that
interaction for this repository, with the rows that it adds or changes and questions with "A" as the recommendation.

## Scope (in)

- A survey of research and of shipped tools, with the source of each claim, and a list of the sources that the session could
  not open (`docs/proposals/2026-12-05-research-ai-interaction.md`).
- A comparison with what exists on `main` and on the branch `constraints-record`, from files that the session read.
- One interaction model, the rows that it adds or changes, mockups of the window, and the questions
  (`docs/proposals/2026-12-05-the-interaction-of-the-person-and-the-agent.md`).
- A goldfish review by five reviewers with no earlier context, and the correction of their findings.
- One register entry for the open questions, and the ledger entry.

## Scope (out)

- Product code, an ADR, the roadmap and the guide. The rows and the ADRs wait for the answers of the owner.
- A merge. The owner gives the order to merge in a session of the owner.

## Acceptance criteria

- [ ] The report gives a source for each claim and says which sources the session could not open.
- [ ] The proposal gives one model, each row that it adds or changes, a mockup of each change in the window, and the
      questions with "A" as the recommendation.
- [ ] Each statement about the repository names a file that the session read.
- [ ] The five goldfish reviewers ran, and the task records what it corrected and what it did not correct.
- [ ] The write-set check, `eng/repo-gates` and `dotnet test` pass.

## Notes for the implementer

The mockups are a page on claude.ai, as the earlier proposals of the redesign did (`docs/proposals/2026-11-10-gaps-to-the-render.md`).
The repository holds no picture in `docs/`.

## Progress

- 2026-12-05: the task opened on the branch `research-ai-interaction` from `main` at `f69339a3`. TASK-0520, ADR-0212 and
  v0.503 are on the unmerged branch `constraints-record`, so this task takes TASK-0521, P0.215 and v0.504, and no ADR.
- 2026-12-05: four research agents surveyed HCI principles, shipped products, review interfaces, and pointing with CAD agents.
  Their notes are in the shared notes folder of the planning sessions. The session checked three claims again: Horvitz
  principles 5 and 8 from the PDF text, the merge of Onshape, and the figures of Mozannar et al.
- 2026-12-05: the report, the proposal, register entry R-0094 and the ledger entry v0.504 are written. The mockups are seven
  boards on the canvas `https://claude.ai/artifact/AXEMteBuKJYc35eeCb2uSW`.
