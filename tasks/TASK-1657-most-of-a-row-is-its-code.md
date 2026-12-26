---
id: 1657
title: Most of the work of a row is its code
status: Done
phase: P0.525
opened: 2026-12-26
depends-on: []
governed-by: [0614, 0824]
writes:
  create:
    - tasks/TASK-1657-most-of-a-row-is-its-code.md
    - docs/adr/0824-most-of-a-row-is-its-code.md
  modify:
    - CLAUDE.md
    - docs/CURRENT-STATE.md
    - docs/adr/0614-fewer-documents-and-lighter-rules.md
    - docs/adr/README.md
    - docs/design/order.md
    - docs/design/lane/order.template.md
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1657 — Most of the work of a row is its code

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

ADR-0824 is in force in `CLAUDE.md` and in the rules of the run.

## Acceptance criteria

- [x] The two files give the same limits as ADR-0824.

## Outcome
Status: Done · the commit that closes this task · v0.775

## Method
Mechanical: the texts. Judgement: the means, because the owner gave the targets for the code and the planted faults only.
Weakest: no gate counts the lines of the tests.
Self-review: the diff was read.
