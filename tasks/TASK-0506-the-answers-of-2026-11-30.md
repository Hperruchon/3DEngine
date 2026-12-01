---
id: 0506
title: The record of the answers of the owner of 2026-11-30
status: Done
phase: P0.205
opened: 2026-11-30
depends-on: [0504]
governed-by: []
writes:
  create:
    - tasks/TASK-0506-the-answers-of-2026-11-30.md
  modify:
    - tasks/TASK-0506-the-answers-of-2026-11-30.md
    - docs/adr/0006-command-execution-model.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0506 — The record of the answers of the owner of 2026-11-30

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-11-30 the owner answered in the chat the questions that waited for the owner: the method of K24 (proposal of
TASK-0493), register entries R-0070 and R-0079, and findings E6 (b, c, e), E17 (the last part) and E39. This task records the
answers. It changes no code.

## Goal

Each answer is in the file that it changes, and each new piece of work has a row of the roadmap.

## Scope (in)

1. K24: the owner answered "Join tiles + box tree". Row K24 gives the method: merge the convex pieces of a face that share an
   edge, in a copy for the check and the travel; a tree of boxes in place of the filter of item 2 of the proposal; a new bound
   from a new measure.
2. R-0070: the owner answered "Accept stand-in sizes". The entry moves to the accepted compromises.
3. R-0079: the owner answered "Fix it". Row P0.207 does the exit.
4. E6 (b): the owner answered "Change the ADR". ADR-0006 sections 4 and 5 and validation rules 3 and 6 give no `Cancellable`
   flag and no bounded queue.
5. E6 (c) and (e): the owner answered "Work on a file". Row P0.206.
6. E17, the last part: the owner answered "Accept, keep it loud". ADR-0006 section 1 says that an exception of a handler leaves
   the bus before the commit.
7. E39: the owner answered "One shared function". Row P0.206.

## Scope (out)

- The code of K24, of P0.206 and of P0.207.
- The record of the answer in the proposal of TASK-0493, on the branch `k24-proposal`: the first commit of K24 does it.
- The part of E6 (b) on the cache of the results of ADR-0006 section 7, which this task did not check.

## Acceptance criteria

- [x] Each answer of the list is in the file that it changes, with the words of the owner.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · commit (the merge of the branch p0205-answers) · v0.488

## Method

Mechanical: the move of R-0070, the progress lines of the register and the rows of the roadmap, by two scripts.
Judgement:  the words of ADR-0006 for the two answers, and the split of the new work into P0.206 and P0.207.
Weakest:    the code of each host was read for E6 and E39 on 2026-11-30, and the part of the cache of E6 (b) was not read.

## Progress

- 2026-11-30: the owner answered in the chat. K24 "Join tiles + box tree"; R-0070 "Accept stand-in sizes"; R-0079 "Fix it";
  E6 (b) "Change the ADR"; E6 (c, e) "Work on a file"; E17 "Accept, keep it loud"; E39 "One shared function". ADR-0006, the
  register and the roadmap record them. Ledger v0.488.
- 2026-12-01: run 46535133695 of `95634eba` passed on each job. Closed at v0.488.
