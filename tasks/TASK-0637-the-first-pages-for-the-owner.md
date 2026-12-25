---
id: 0637
title: The first pages for the owner exist, and the documents hold no known false sentence
status: Done
phase: P0.269
opened: 2026-12-22
depends-on: [0636]
governed-by: [0007, 0009, 0019, 0023, 0029, 0239, 0240, 0242, 0247, 0259]
writes:
  create:
    - tasks/TASK-0637-the-first-pages-for-the-owner.md
    - README.md
    - .ignore
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/ou-on-en-est.md
    - docs/images/window.png
  modify:
    - tasks/TASK-0637-the-first-pages-for-the-owner.md
    - Client.Core/Documentation/Architecture.md
    - Client.Desktop/Documentation/Architecture.md
    - Client.Desktop/Documentation/Running.md
    - CLAUDE.md
    - THIRD-PARTY-NOTICES.md
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/android-test-sheet.md
    - docs/demo-stl-test-sheet.md
    - docs/glossary.md
    - docs/guides/agent-loop.md
    - docs/guides/r45-the-shelf-with-the-agent.md
    - docs/register.md
    - docs/roadmap.md
    - docs/templates.md
  forbid:
    - Design.Core/**
    - Design.Contracts/**
    - Client.App/**
---

# TASK-0637 — The first pages for the owner exist, and the documents hold no known false sentence

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-22 the owner asked to review all the documents, because almost each one tells finished work and no page says what the
program can do. He approved the first step of the plan: three pages, the correction of false sentences, and no change of a program.

## Goal

The owner and a visitor find in a few minutes what the project is, what the program can do and what comes next.

## Scope

In: `README.md`, two pages in French, the false sentences that the review of the documents found, and `.ignore`. Out: the
charter, the rules for the agents, the archive of old records, and each program. Each one needs a new answer of the owner.

## Acceptance criteria

- [x] `README.md` gives a picture and the command to run the program, in French and in English.
- [x] `docs/fr/ce-que-l-app-sait-faire.md` says for each function if the window has it, an agent only, or nothing.
- [x] `docs/fr/ou-on-en-est.md` gives the stage, the decisions, what waits for the owner and the known faults.
- [x] A search of the repository does not read the old records, and a search that names their folder reads them.
- [x] `eng/repo-gates` passes.

## Outcome

See the ledger entry v0.622.

## Method

The counts come from `HandlerCatalog` and from the names of the commands and queries in `Client.App`. The faults of the checks come from a
read of `CheckScrewsQueryHandler`, `CheckToolAccessQueryHandler` and `CheckPrintMeasuresQueryHandler`; no test of this task runs them.
The picture is an output of `MixImageTests`.

Self-review: no gate holds the two pages in French, so a change of the program can make them false. The charter still calls
`Design.Api.Http` a deployment process; only the owner changes the charter.

## Progress

- 2026-12-22: opened and closed at v0.622 on the branch `doc-first-pages`. The owner reads the pages before a merge.
- 2026-12-22: the owner accepted the pages and the merge. Run 51141922927 of `fced1f4a` failed at attempts 1 and 2 only because
  GitHub gave no macOS runner; the other jobs passed. The page of the stage now holds the decision on free forms.
