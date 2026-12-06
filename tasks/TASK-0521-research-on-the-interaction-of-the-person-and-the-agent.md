---
id: 0521
title: A research report and one model of the interaction of the person and the agent in the window, with questions for the owner
status: Done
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

## Outcome

Status: Done · commit (the merge of the branch research-ai-interaction) · v0.504

## Method

Mechanical: the table of what the repository has today; the URLs of the sources from the notes of the research agents.
Judgement:  one model of five items, three rows (P17b changed, P26, R43) and four questions; the start option of P17b.
Weakest:    the claims from abstracts and product pages that the session did not open; section 7 of the report lists them.
Self-review: five goldfish reviewers read the first version and three read the second check; Progress lists each correction
             and each refusal; the planning session found the changed line of R-0067, and the task restored it.

## Progress

- 2026-12-05: the task opened on the branch `research-ai-interaction` from `main` at `f69339a3`. TASK-0520, ADR-0212 and
  v0.503 are on the unmerged branch `constraints-record`, so this task takes TASK-0521, P0.215 and v0.504, and no ADR.
- 2026-12-05: four research agents surveyed HCI principles, shipped products, review interfaces, and pointing with CAD agents.
  Their notes are in the shared notes folder of the planning sessions. The session checked three claims again: Horvitz
  principles 5 and 8 from the PDF text, the merge of Onshape, and the figures of Mozannar et al.
- 2026-12-05: the report, the proposal, register entry R-0094 and the ledger entry v0.504 are written. The mockups are seven
  boards on the canvas `https://claude.ai/artifact/AXEMteBuKJYc35eeCb2uSW`.
- 2026-12-05: the first commit (`0e8271a4`) came before `dotnet test` ended, because the first run printed nothing through a
  filter that matched no line. The run after it passed: 3636 tests, 0 failed (2206 in `Engine.Tests` with 1 skipped, 392,
  1035 and 3).
- 2026-12-05: the goldfish review. Five reviewers with no earlier context (egm-design, egm-zoom-out, egm-inventive-catalyst,
  egm-codebase-details, egm-implementation-readiness) read the first version. Corrected:
  - P17b made each direct command a group of its own. That gives `groupId` a new meaning (ADR-0188 item 1), refuses an
    `Undo` of the agent (item 4), and cannot tell a direct command from a proposal after an open (design 2, codebase 1,
    readiness 3). The setting is now a start option, with no group, no notice and no mark.
  - P17b refused only `POST /commands`; `POST /document/open` and `POST /document/save` also change the Document or its file
    (readiness 1, codebase 3). It now amends ADR-0019 item 2 and is a write policy that the host gives to the surface
    (design 3). The refusal has a status (409) and the error envelope; its task names the code (readiness 4).
  - R42 said that ADR-0188 item 6 does not change; the accept matches the preview by the version only (design 1,
    codebase 2). R42 moved to "later" with the revision key and the coupled parameters (design 6, readiness 6).
  - R43 showed the actor in a list of steps that does not exist (codebase 4, design 8). The list moved to a later row R44;
    R43 got a rule for each count, the state `limit`, and no count while the preview updates (design 7, readiness 7).
  - P26 got the wire values of the reasons, the null rule, "Not now", the two taps, and the guide (readiness 8).
  - Eight questions became four, with the other choices as defaults (zoom-out 3). Q1 got option D, the auto-accept of a
    clean direct change (inventive 1). The details for P23 and R39 became notes, not row changes (zoom-out 5).
  - The text of a step, the author of a command, the citation of the owner review on `constraints-record`, the counts of
    chips and questions, and the captions of the boards (codebase 5 to 7, design 9, readiness 11, inventive 6).
  - Board 1b no longer draws an applied change in amber, which means a waiting proposal (design 8).
- 2026-12-05: not corrected, with the reason:
  - Zoom-out 1 (no second door at all) and zoom-out 2 (defer R42): Q1 B gives the owner the choice with no start option; R42
    is deferred as zoom-out asked.
  - Zoom-out 4 (defer the label of Accept): kept as Q3 A, with Q3 B as the choice without it, because the owner review asks
    for "highlighted additions, removals" and the label costs no new data.
  - Inventive 2 (a review list of unchecked steps now), 3 (a part accept by the closure of names), 4 (a reason from the
    gesture) and 5 (a consequence against the selection): recorded as later ideas in section 4 of the proposal and section 5
    of the report. Each needs P23 or a list of steps first.
  - Readiness 2 (R37 and the door): the answer is in Q4 A (proposals of at most 16 commands, or the start option); the row
    R37 does not change before the answers.
  - Design 5 (the agent learns the policy only from a refusal): the refusal names the policy; a read route waits for the task
    of P17b.
  - Design 9, the last point (what happens if `constraints-record` changes): the rows on `main` (P26, R43) do not depend on
    it; P17b changes text only after that branch merges.
- 2026-12-05: the planning session found that the replace of "Q1 to Q8" in `bc1c47a1` also changed the exit line of the
  closed entry R-0067. This commit restores that line. The ledger entry now says that the register is full (15 of 15).
- 2026-12-05: the owner answered "all A" for Q1 to Q4 and asked if the model is the most interesting one after the latest
  work. The session searched the web again (section 8 of the report) and asked three goldfish reviewers (inventive
  catalyst, zoom-out, design) to judge the model against those facts.
- 2026-12-05: the three reviews agree that the door, the reasons and the consequence are right, and that the unit of
  review and the attention of the person are too small. Section 9 of the report and section 6 of the proposal record
  them: Q3 A and Q4 A corrected, one rule of the guide, a note on the charter ("No consumer has a privilege"), and Q5 (a
  draft, row P27). Not taken: the revision key now (design review), because a ready draft does not change.
- 2026-12-06: the owner took Q5 A (a draft, row P27). The proposal, R-0094 and the ledger entry record it. R-0094 now
  waits for a task that records Q1 to Q5 in an ADR and the roadmap; this task may not write either (its write set).
- 2026-12-06: merged `main` at `cc86a476` (R36, v0.503) into the branch. The one conflict was the end of the ledger; the
  entry v0.503 now comes before v0.504, and the counts of v0.504 follow the merge (3645 tests, 9 product milestones).
- 2026-12-06: closed. The owner answered Q1 to Q5. TASK-0522 (P0.216) records the answers in an ADR and the roadmap, and
  closes R-0094.
