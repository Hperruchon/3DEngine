---
id: 1691
title: The window shows how a whole part bends and where it is loaded
status: Done
phase: S8.11
opened: 2026-12-26
depends-on: [1674]
governed-by: [0406, 0814, 0824, 0832, 0835, 0837, 0007]
writes:
  create:
    - tasks/TASK-1691-the-card-of-a-whole-part.md
    - Client.App/**
    - Client.App.Tests/**
    - Design.Core/Mechanics/**
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/*.cs
  modify:
    - Client.App/**
    - Client.App.Tests/**
    - Design.Core/**
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/*.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Mechanics/Cases/**
    - Design.Contracts/**
---

## Goal
A person sees how far a whole part bends, where it is loaded most, and what the calculation does not know.

## Scope (in)
- The highest stress in the answer of `CheckStrength`, with its error and its place, or the reason that there is none.
- The card of a whole part, its five colours, its bent shape and the slider, on the PC and on the phone.

## Scope (out)
- The word "good" and the judgement of the stress (S8.14).

## Acceptance criteria
- [x] The answer gives the highest stress with its error and its place, or says why there is none.
- [x] The window shows each state. A part that is too big for the phone is "pas vérifié".
- [x] The colours and the bent shape never go into the project.

## Progress
- 2026-12-26: the stress is in the answer.
- 2026-12-26: the answer in memory has the picture of the bent part, and the four findings of the review are corrected.
- 2026-12-26: the window has the card, the five colours, the bent shape and the slider. Pictures at three sizes are looked at.
- 2026-12-26: the four failures of the gates are corrected; the free place beside a card is in the shared theme.

## Outcome
Status: Done · the commit that closes this task · v0.832

## Method
Self-review: the stress is compared with the formula of a bar at the place that the answer names.
Weakest: no real phone ran it, and no picture shows a part that is moved or turned.
