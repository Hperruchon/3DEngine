---
id: 1202
title: The answer card that a person moves and docks
status: Done
phase: B2.3
opened: 2026-12-25
depends-on: [1604]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0061, 0072, 0073, 0075, 0076, 0077, 0078, 0079, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0137, 0138, 0139, 0140, 0145, 0150, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0184, 0185, 0186, 0187, 0188, 0199, 0202, 0204, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0251, 0257, 0261, 0266, 0268, 0275, 0284, 0289, 0291, 0601, 0800, 0802]
writes:
  create:
    - tasks/TASK-1202-the-answer-card.md
    - docs/adr/0601-the-answer-card.md
    - Client.App/Window/AnswerCard.cs
    - Client.App/DeviceSettings.cs
    - Client.App.Tests/AnswerCardTests.cs
  modify:
    - tasks/TASK-1202-the-answer-card.md
    - docs/adr/0601-the-answer-card.md
    - Client.App/Window/AnswerCard.cs
    - Client.App/DeviceSettings.cs
    - Client.App.Tests/AnswerCardTests.cs
    - Client.Android/PhoneHost.cs
    - Client.App.Tests/FontTests.cs
    - Client.App.Tests/JointGizmoTests.cs
    - Client.App/ConstraintCard.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowUi.Card.cs
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Ui/WindowUi.Orbit.cs
    - Client.App/Ui/WindowUi.Remove.cs
    - Client.App/Ui/WindowUi.Ring.cs
    - Client.App/Ui/WindowUi.Views.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Client.Desktop/DesktopHost.cs
    - Client.Desktop/DesktopSession.cs
    - Design.Tests/Governance/WindowTextGateTests.cs
    - Design.Tests/Governance/window-old-files.txt
    - Design.Tests/Governance/window-text-known-places.txt
    - eng/test-floor.txt
    - docs/adr/0240-the-gizmo-of-a-held-body-and-its-status.md
    - docs/adr/0246-the-removal-of-a-body-and-its-dependants.md
    - docs/adr/README.md
    - docs/INDEX.md
    - docs/design/lane/leaves.js
    - docs/design/lane/packages-b.js
    - docs/design/lane/done.json
    - docs/design/order.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
  forbid:
    - Design.Core/**
    - Design.Contracts/**
---

# TASK-1202 — The answer card that a person moves and docks

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B2.3 of `docs/design/order.md`, and section 5 of `docs/design/screens.md`. The later rows put their answers in this card.

## Goal

An answer shows near its part. A person moves it, docks it at the right or at the bottom, and finds it there after a restart.

## Scope

In: the card, its place on the device, and "Status" of a held body as its first answer.

Out: the curve, the action buttons and « Corriger » (the rows that need them), and the keyboard way to the three places (B2.9).

## Acceptance criteria

- [x] The pictures at 1440 x 900, 384 x 823, 823 x 384 and 360 x 640 show the card in each place, with no cut text.
- [x] The card never opens over its part.
- [x] The place and the folded state stay after a restart, in a file of the device and not in the project.
- [x] One planted fault for the move, the dock and the restart makes its test fail.

## Outcome

Status: Done · see the ledger entry v0.660

## Method

Mechanical: the texts, the lists of the gates and the affects fields.
Judgement: "Status" uses the card now, so `UnusedGateTests` needs no known case and the old card leaves. The camera moves only when the docked
card comes over the part or its tools. A place that a person gives stays, also over the part (`screens.md` 5.3, item 6).
Weakest: a person did not try the card on a real phone. On the phone sizes the old ring takes the room near the part.

Seven planted faults of seven made their test fail: the move, the dock, the restart, a card over the part, a turn of the view, the zoom of
the person and the next answer.

Self-review: another agent read the diff and the pictures. It gave 0 critical, 0 high, 5 medium and 6 low findings, and it accepted ADR-0601 on
conditions. All are corrected but one: on a phone on its side the folded card covers the tool "Status" of the old ring, until B2.8. The
agent did not read the corrections, because no finding was critical or high.

## Progress

- 2026-12-25: done at v0.660.
- 2026-12-25: the findings of the review are corrected.
- 2026-12-25: four planted faults make their tests fail (move, dock, restart, card over the part). The desktop starts.
- 2026-12-25: opened on the branch `b2-3-card`. The card works, and "Status" uses it.
