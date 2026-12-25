---
id: 0665
title: The phone keeps each work that is not saved, and says when a save fails
status: Active
phase: P0.502
opened: 2026-12-25
depends-on: [0806]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0061, 0072, 0073, 0075, 0076, 0077, 0078, 0079, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0123, 0124, 0125, 0127, 0129, 0130, 0131, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0204, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0251, 0257, 0266, 0268, 0275, 0296, 0601, 0605, 0800, 0802]
writes:
  create:
    - tasks/TASK-0665-the-phone-keeps-its-work.md
    - Client.App/Window/KeptWork.cs
    - Client.App/Window/SaveNotice.cs
    - Client.App.Tests/KeptWorkTests.cs
    - Client.App.Tests/SaveNoticeTests.cs
  modify:
    - tasks/TASK-0665-the-phone-keeps-its-work.md
    - Client.Android/PhoneHost.cs
    - Client.App/ISessionHost.cs
    - Client.App/PhoneFiles.cs
    - Client.App/ProjectFiles.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/WindowUi.Home.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Client.App.Tests/PhoneFilesTests.cs
    - Design.Tests/Governance/WindowTextGateTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0205-project-files-on-the-phone.md
    - docs/adr/0605-the-results-beside-the-project-and-the-one-runner.md
    - docs/android-test-sheet.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-0665 — The phone keeps each work that is not saved, and says when a save fails

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The findings V251, V252 and V253 of `docs/reviews/2026-12-25-codebase-review.md`. A write that fails is silent on the phone, and the top bar says
"saved". The next start deletes the working files. The pause writes an old project over a newer file of the PC. A damaged file opens with no message.

## Goal

The phone loses no work in silence, and "saved" is true each time that a person reads it.

## Scope (in)

- "Saved" only after a complete write, and a notice in the window for each failure.
- The working files that stay, and the start screen that offers them.
- The automatic write that compares first.
- The notice of a damaged file.

## Scope (out)

- The rule "the last save wins" for "Save" of the person: the owner chose it (ADR-0205 item 5).
- The files of the desktop.

## Acceptance criteria

- [x] A write that fails shows its reason in French and in English, and the project stays "not saved".
- [x] A write that stops in the middle leaves a complete private copy.
- [x] Each working file with no complete write stays, and the start offers it.
- [x] The pause writes only after a change, and never over a change of another program.
- [x] A damaged file says so, and the original keeps its bytes until a change.

## Outcome

The five criteria are true in the tests, on Windows. Nobody ran the app on a phone. The job of the emulator got no new step: it starts the app with no
document, so a proof needs taps on the window and a read of the private folder, and this is not a low cost. Step 18 of the test sheet has the check.

"Save" of the person still replaces a file that another program changed, because the owner chose it.

## Method

The new tests use the new methods, so they do not compile on the old code. Planted faults put the old behaviour back for each of the five points, and each
one made a test fail: "saved" for each document with a file, a failure in the log only, a start that deletes each working file, a write at each pause, a
write with no comparison, and no notice of a damaged file.

The gate of the texts followed the path of a file into the window. `StlOpening.FileName` is now an end of its walk. Two new cases of the gate show that
the same method name in another class still counts.

Weakest: the order of the calls in `PhoneHost`. No test runs its loop, and the critical finding of the review was there. The tests now make the same calls in the same order.

Self-review: another agent read the diff and looked for a way to lose work. It found 1 critical, 1 high, 4 medium and 3 low findings. Its second look
at the correction found 4 low ones. Each one is corrected with a test, except the low ones that have no visible result. No third look.

## Progress

- 2026-12-25: opened on the branch `p0-502-phone`, from main at v0.671. The files of the phone, the two pieces of the window, and their tests.
- 2026-12-25: the review of another agent found 1 critical, 1 high, 4 medium and 3 low findings. Each critical, high and medium one is corrected
  with a test.
- 2026-12-25: the second look found 4 low findings, and they are corrected. The ledger, the roadmap and the pages of the owner. Done at v0.674.
- 2026-12-25: one quick check stopped on a native fault of the test program (c0000005). It did not come back in three complete runs. The ledger states it.
