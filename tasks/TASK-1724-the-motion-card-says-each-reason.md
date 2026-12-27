---
id: 1724
title: The motion card says each reason of the calculation
status: Done
phase: P0.545
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1724-the-motion-card-says-each-reason.md
  modify:
    - Client.App.Tests/DriveToolTests.cs
    - Client.App.Tests/ReasonTextsTests.cs
    - Client.App/MotionCard.cs
    - Client.App/WiringWords.cs
    - Client.App/Texts/fr.json
    - Client.App/Texts/en.json
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-1724 — The motion card says each reason of the calculation

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

A typed motor with a stall torque near its limit gave « Le calcul donne une raison que l'app ne sait pas encore dire ».
The reason was « it depends on the stall torque ». Other reasons of the calculations had no text either.

## Acceptance criteria

- [x] The motor with 0.00005 N·m at 360 x 640 gets a plain sentence.
- [x] Each finding of the machine (`MachineWords`) has a text on the motion card. A test reads the words from the code.
- [x] The other reasons of `CheckMotion` that had no text have one, in French and in English.
- [x] Four kinds of line of `CheckElectric` that had no title have one.

## Progress

- 2026-12-27 · A finding with its own reason is known by the start of its name, which is its kind.

## Outcome

Status: Done · the commit that closes this task · v0.864

## Method

Self-review: only texts and their choice change; no rule that gives a word changed. The card at 360 x 640 was read with a
long new text: the folded card cuts the sentence, as before, and the person opens it. The test covers `MachineWords` only:
a new reason written elsewhere can still have no text.
