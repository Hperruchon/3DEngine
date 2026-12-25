---
id: 0669
title: The window gives the function of a gap and shows three counts for the gaps
status: Done
phase: B1.6
opened: 2026-12-25
depends-on: [0661, 0664, 0667]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0137, 0138, 0139, 0140, 0150, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0178, 0184, 0187, 0188, 0199, 0202, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0239, 0240, 0241, 0243, 0245, 0246, 0257, 0261, 0266, 0268, 0275, 0288, 0289, 0291, 0306, 0401, 0601, 0800, 0802, 0803]
writes:
  create:
    - tasks/TASK-0669-the-function-of-a-gap-in-the-window.md
    - Client.App.Tests/CheckListTests.cs
    - Client.App.Tests/FitCardTests.cs
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/FunctionToolTests.cs
    - Client.App/FitCard.cs
    - Client.App/FitChecks.cs
    - Client.App/Window/CheckList.cs
    - Client.App/Window/FunctionTool.cs
    - docs/adr/0306-the-function-of-a-gap-in-the-window.md
  modify:
    - Client.App/FaceArm.cs
    - tasks/TASK-0669-the-function-of-a-gap-in-the-window.md
    - Client.App.Tests/CommandLineTests.cs
    - Client.App.Tests/DocumentPathTests.cs
    - Client.App.Tests/FixedControlsTests.cs
    - Client.App.Tests/FixedStatusImageTests.cs
    - Client.App.Tests/FixedStatusTests.cs
    - Client.App.Tests/OverlapStatusTests.cs
    - Client.App.Tests/RingTurnTests.cs
    - Client.App/BodyActions.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Ui/WindowUi.Fixed.cs
    - Client.App/Ui/WindowUi.Panel.cs
    - Client.App/Ui/WindowUi.Ring.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Design.Tests/Governance/window-old-files.txt
    - Design.Tests/Governance/window-text-known-places.txt
    - docs/CURRENT-STATE.md
    - docs/adr/0229-the-status-line-counts-the-overlaps.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/plan.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/test-floor.txt
    - Client.App.Tests/CheckListTests.cs
    - Client.App.Tests/FitCardTests.cs
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/FunctionToolTests.cs
    - Client.App/FitCard.cs
    - Client.App/FitChecks.cs
    - Client.App/Window/CheckList.cs
    - Client.App/Window/FunctionTool.cs
    - docs/adr/0306-the-function-of-a-gap-in-the-window.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - testdata/**
---

# TASK-0669 — The window gives the function of a gap and shows three counts for the gaps

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B1.6 of `docs/design/order.md`, and annex 4, section "Window". `CheckFits` says if a gap does its function, but only an agent could give a function and read the
answer. The window wrote "all correct" also when a lid had no gap.

## Goal

A person gives the function of a gap by touch or by mouse, with the command of the agent. The window counts what is good, refused and not verified.

## Scope (in)

- The tool "Fonction" on the ring and in the command line, with its card, on a PC and on a phone.
- The list with three counts, and "Poser" for all the contacts.
- The end of the words "all correct".

## Scope (out)

- The last pictures and the phone (B1.7). The movable card. The removal of a function in the window, and the two functions that need numbers.

## Acceptance criteria

- [x] Touch, mouse and agent give the same command.
- [x] The good count is green only for a check that ended for this document, with good lines only.
- [x] The person types no gap, and each reason of the check has its words in the two languages.
- [x] One Undo removes the functions of "Poser".

## Method

Twenty planted faults of the code each made a test fail. They cover the green count (three), an old count (two), an unknown reason, a rounded limit, a
touch on the wrong part, a second `AddFit`, the group of "Poser", the key Escape, the ring (two),
and the seven corrections of the review.

Mechanical: the ring, the list, the texts. Judgement: what shows while a check runs, who chooses the opposite faces, and which tool leaves a full ring (ADR-0306).

The window calculates no word and no gap. It rounds the numbers of the check, and FitCardTests holds the side of the rounding.

Weakest: `FitChecks`, which holds the steps of the question. The tests use the true window code with a camera, and no person tried it by hand.

Self-review: another agent reviewed the diff and calculated the two cases again: a lid of 62.87 mm gives a gap of 0.33 mm, good, and 63.10 mm gives
0.10 mm, too tight by 0.04 mm. It found no false "good", no critical and no high finding. It gave two medium and five low findings, and all are corrected:
"never touch" showed the total and not the side that decides; a sketch on a face kept the next tap; a part in one side did not show its sides; a limit
rounded to the gap that it refused; the two other faces of a function did not name it; "Face on face" did not end the question; and ADR-0306 now says
that "Poser" shows the first pairs and the number of the others.

## Progress

- 2026-12-25: opened on the branch `b1-6-window`, from main at v0.691. The code, the tests, the pictures and ADR-0306.
- 2026-12-25: the review by another agent, and its seven corrections. Done at v0.693.
