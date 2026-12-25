---
id: 0639
title: The charter names no person and no company
status: Done
phase: P0.281
opened: 2026-12-24
depends-on: [0638]
governed-by: [0288]
writes:
  create:
    - tasks/TASK-0639-the-charter-names-no-person.md
  modify:
    - tasks/TASK-0639-the-charter-names-no-person.md
    - CLAUDE.md
    - README.md
    - docs/CHARTER.md
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0288-the-charter-in-ten-promises-and-our-own-simulation.md
    - docs/charter-numbers.md
    - docs/fr/charte.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
  forbid:
    - Design.Core/**
    - Design.Contracts/**
    - Client.Desktop/**
    - Client.App/**
---

# TASK-0639 — The charter names no person and no company

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-24 the owner read the charter in `main` and refused two things: the name of a person, and the sentences on work for a
company and on applications for 3D printing. He gave the words: an open-source project where a person can learn.
On the same day he said that a charter must not give the present stage.

## Goal

The charter speaks of the project only, and only of what lasts.

## Scope

In: the charter in French and in English, the table of the old numbers, the first page and the state page in French.

Out: the archive of the old charter, the old records, and each program.

## Acceptance criteria

- [x] `docs/fr/charte.md` and `docs/CHARTER.md` name no person and no company, and the two texts say the same.
- [x] The two texts give no stage. The roadmap and the French state page give it.
- [x] The table of the changes gives the date and the reason.
- [x] `eng/repo-gates` passes.

## Outcome

See the ledger entry v0.624.

## Method

Each text was read again in the two languages. A search for the name and for the removed words found no other place in the charter,
in `docs/fr/` or in `README.md`.

Self-review: the diff was read line by line. It changes documents only. No gate compares the French text and the English text, so
the session compared the changed sentences by reading.

## Progress

- 2026-12-24: opened and closed at v0.624 on the branch `charter-neutral-words-b`.
