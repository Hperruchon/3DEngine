---
id: 1603
title: The texts of the window are in language files, with one screen in French and in English
status: Done
phase: P0.277
opened: 2026-12-25
depends-on: []
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0113, 0116, 0117, 0119, 0120, 0123, 0124, 0125, 0127, 0129, 0131, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0172, 0184, 0187, 0199, 0205, 0217, 0218, 0221, 0222, 0223, 0224, 0232, 0240, 0243, 0245, 0246, 0257, 0268, 0275, 0284, 0289, 0291, 0800]
writes:
  create:
    - tasks/TASK-1603-the-texts-of-the-window-leave-the-code.md
    - docs/adr/0800-the-texts-of-the-window-are-in-language-files.md
    - Client.App/Texts/WindowTexts.cs
    - Client.App/Texts/fr.json
    - Client.App/Texts/en.json
    - Client.App.Tests/QuestionLanguageTests.cs
    - Design.Tests/Governance/WindowTextGateTests.cs
    - Design.Tests/Governance/window-text-known-places.txt
  modify:
    - tasks/TASK-1603-the-texts-of-the-window-leave-the-code.md
    - docs/adr/0800-the-texts-of-the-window-are-in-language-files.md
    - Client.App/Texts/WindowTexts.cs
    - Client.App/Texts/fr.json
    - Client.App/Texts/en.json
    - Client.App/Client.App.csproj
    - Client.App/ProjectFiles.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Ui/WindowUi.Home.cs
    - Client.App/Ui/WindowUi.Joint.cs
    - Client.Desktop/DesktopSurface.cs
    - Client.Desktop/Documentation/Running.md
    - Client.App.Tests/QuestionLanguageTests.cs
    - Client.App.Tests/FontTests.cs
    - Client.App.Tests/ProjectPathTests.cs
    - Design.Tests/Governance/WindowTextGateTests.cs
    - Design.Tests/Governance/window-text-known-places.txt
    - eng/test-floor.txt
    - docs/adr/0091-the-fonts-of-the-redesign.md
    - docs/adr/0102-a-project-in-any-folder.md
    - docs/adr/README.md
    - docs/templates.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
  forbid:
    - Design.Core/**
    - Design.Contracts/**
---

# TASK-1603 — The texts of the window are in language files, with one screen in French and in English

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.277 of `docs/design/order.md`, and part W5 of `docs/design/annex.md`, section 3. The window has its texts in the code, in English.
P0.289 makes the frame of the new window, and its pieces take their texts from this mechanism.

## Goal

The window takes its texts from one file for each language, and a literal text in a drawing call makes a test fail.

## Scope

In: the two language files, the reader, the characters of the atlas, the gate with its list of old places, and one screen.

Out: the other present screens (milestone 2 replaces them), the texts outside `Client.App/Ui/` (P0.278), a choice of the language in the
window (R-0700).

## Acceptance criteria

- [x] A literal text in a drawing call makes a test fail, and the list of the old places cannot take a new line.
- [x] A key with no text in French or in English makes a test fail.
- [x] Each character of the language files is in each font of the atlas.
- [x] The question before a change of project shows in French and in English, and no text is cut at 1440 x 900 and at 360 x 640.

## Outcome

Status: Done · see the ledger entry v0.650

## Method

Mechanical: the two files, the reader and the resource.
Judgement: the row names no screen, and each file of `Client.App/Ui/` leaves in milestone 2. The question before a change of project is a
small screen whose texts are all in one place, and the new window still needs it. Its texts stay when its drawing moves in B2.10.
Weakest: the walk of the gate does not follow a text from outside `Client.App`.

Self-review: another agent planted more than 40 forms and accepted ADR-0800. It gave 2 high, 3 medium and 3 low findings. The gate now
follows an interface, an override, a call with a value of the drawing library, a default value, `params`, a method that is given as a value
and a query. It does not refuse the options of a framework method any more. The same agent
read the corrections: 1 medium and 2 low findings. A key from an array or from a switch with a throw is accepted now.
Not corrected: the key of a `Dictionary` that a loop uses only after "##" gives a false alarm, because the walk does not know which half the
loop draws. No code has this form. The finding on the space before "?" was wrong: the file has U+00A0.

## Progress

- 2026-12-25: done at v0.650.
- 2026-12-25: the findings of the review are corrected.
- 2026-12-25: the files, the gate and the question work. The desktop showed the question in both languages.
- 2026-12-25: opened on the branch `p0277-texts`.
