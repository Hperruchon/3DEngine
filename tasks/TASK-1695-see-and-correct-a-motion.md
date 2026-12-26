---
id: 1695
title: « Voir » and « Corriger » on the card of a motion
status: Done
phase: S3.10
opened: 2026-12-26
depends-on: [1693]
governed-by: [0815, 0824, 0007]
writes:
  create:
    - tasks/TASK-1695-see-and-correct-a-motion.md
    - Client.App/**
    - Client.App.Tests/**
  modify:
    - Client.App/**
    - Client.App.Tests/**
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Core/**
    - Design.Contracts/**
---

## Goal

When a motion does not pass, the person sees the instant of the fault and gets a change that passes.

## Scope (in)

- « Voir » stops the play and puts the drawing at the worst known instant.
- « Corriger » gives at most two proposals: the same motion slower, or a motor with another sheet.
- The program runs `CheckMotion` on a copy with the change. A proposal shows only if the word is "bon".
- « Appliquer » sends the checked change as one step of undo.

## Scope (out)

- Another ratio, and a spring. The card also has no « Voir » and no « Corriger » for "pas vérifié".

## Acceptance criteria

- [x] « Voir » goes to the instant that the card names.
- [x] Each shown proposal gives its word before and after, and the project does not change before « Appliquer ».
- [x] After « Appliquer », the card calculates again and gives the promised word. One undo takes the change back.
- [x] Without a motor that passes, the card does not propose a motor.

## Progress

- 2026-12-26: code, table of two cases, and pictures at three sizes.
- 2026-12-26: closed at v0.842.

## Outcome

Status: Done · the commit that closes this task · v0.842

## Method

Self-review: no calculation of `Design.*` changes, so no reviewer (ADR-0824). The word comes from the same query as the card.
Weakest: the tests take 2 s to 8 s, because each check of a motion takes 0.2 s to 0.4 s and a search needs about seven.
No sheet of the library passes now, so the proposal of a motor is only tried with a sheet of the project.
