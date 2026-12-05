---
id: 0516
title: The record of the answers of 2026-12-05 on the relations of an assembly and the context of the person, in an ADR and the roadmap
status: Done
phase: P0.213
opened: 2026-12-05
depends-on: [0515]
governed-by: [0210]
writes:
  create:
    - tasks/TASK-0516-the-answers-on-the-relations-of-an-assembly-and-the-context.md
    - docs/adr/0210-the-relations-of-an-assembly-and-the-context-of-the-person.md
    - docs/proposals/2026-12-04-owner-review-pc.md
    - docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md
  modify:
    - tasks/TASK-0516-the-answers-on-the-relations-of-an-assembly-and-the-context.md
    - docs/adr/0210-the-relations-of-an-assembly-and-the-context-of-the-person.md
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

# TASK-0516 — The record of the answers of 2026-12-05 on the relations of an assembly and the context of the person, in an ADR and the roadmap

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-04 the owner gave a review of the sessions on the PC with the shelf and the lamp bracket. A planning session put it
in `docs/proposals/2026-12-04-owner-review-pc.md`, with a map to the repository. On 2026-12-05 the owner asked to compare the
fixed joint with the usual constraints of a CAD tool, and to send the selection of the person through the message system. The
session wrote `docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md` with the questions Q1 to Q7. On 2026-12-05
the owner answered "All A".

## Goal

An ADR and the roadmap hold the answers Q1 A to Q7 A, so that a later session finds the decision in the repository and not in a
transcript.

## Scope (in)

- The two proposals: the review of the owner as the owner gave it, with its map, and the proposal with its questions.
- ADR-0210: the decision of Q1 A to Q7 A, and the ADR that each new row amends when it is built.
- `docs/roadmap.md`: the rows P0.213, P11c, P11d, P17b, P23, P25, R38, R39, R40, R41 and K30, and a paragraph of the order.
- `docs/adr/README.md`: the row of ADR-0210.

## Scope (out)

- Code. Each row opens its own ADR when it changes the Document, the contract or the surface.
- The amendments of ADR-0007, ADR-0092, ADR-0106, ADR-0157, ADR-0193 and ADR-0209. Each row makes its amendment when it changes
  the code, so the ADRs and the code agree until then (ADR-0210 item 8).
- The review of the phone and the goldfish review of the whole list. They come later.

## Acceptance criteria

- [x] ADR-0210 records Q1 A to Q7 A and names the ADR that each row amends.
- [x] The roadmap holds each new row with its dependency, and the section "Order" gives the next rows.
- [x] The proposal says that it is answered, and it names each point that changed between its text and the record.
- [x] A review agent that did not write the change reviewed the diff, and the block "Method" of this task has its line
  "Self-review:".

## Outcome

Status: Done · commit 661f46b7 · v0.499

## Method

Mechanical: the rows and the order of the proposal in the roadmap; the index of the ADRs.
Judgement:  that the connector from numbers on each body goes into P11c, because K26 was done at v0.498 before the answer;
            that the rule "propose first" is the new row P17b, because P17 was done; that a closing joint of P11d is a fixed
            joint only; that ADR-0210 amends no ADR now; the rows R41 and K30, which the proposal did not name.
Weakest:    no gate holds the decision itself; the rows hold it when they are built. The behaviour of the other CAD tools in
            the proposal comes from general knowledge. Nobody ran the window for the map of the review.
Self-review: a review agent that did not write the change read the staged diff. It found no must-fix and four should-fix
            points: the order paragraph stood before the paragraph of K26; K30 gave one class to a measure and to a
            limit of P13; the fixed kind of a closing joint and three dependencies of the order were not named in the
            proposal. This task corrected each one, and five nits: the citation of `Placements`, the zero value of a
            joint at the current place, the dependency of P0.213, the source of "the phone has no HTTP surface", and
            the width of two lines. It kept the length of the rows, as the older rows.

## Progress

- 2026-12-05: the owner answered "All A" in the planning session. The branch `owner-review-2026-12-04` starts from `main` at
  v0.498 (43f8ef06).
- 2026-12-05: a review agent read the staged diff; this task corrected its findings (block "Method").
- 2026-12-05: run 47546884349 of `661f46b7` passed on each of its 7 jobs. Closed at v0.499.
