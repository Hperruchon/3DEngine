---
id: 1204
title: The messages, the reasons, the steps, the files and the start errors are in French and in English
status: Done
phase: P0.278
opened: 2026-12-25
depends-on: [1604]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0046, 0047, 0061, 0072, 0073, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0089, 0092, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0108, 0110, 0111, 0114, 0116, 0117, 0119, 0120, 0123, 0124, 0127, 0128, 0129, 0130, 0131, 0135, 0137, 0138, 0140, 0141, 0148, 0149, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0184, 0185, 0187, 0188, 0190, 0199, 0202, 0204, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0257, 0266, 0268, 0275, 0284, 0289, 0291, 0292, 0601, 0800]
writes:
  create:
    - tasks/TASK-1204-the-messages-and-the-steps-in-two-languages.md
    - Client.App/Texts/ReasonTexts.cs
    - Client.App.Tests/TestLanguage.cs
    - Client.App.Tests/ReasonTextsTests.cs
    - Client.App.Tests/MessageLanguageTests.cs
  modify:
    - tasks/TASK-1204-the-messages-and-the-steps-in-two-languages.md
    - Client.App/Texts/ReasonTexts.cs
    - Client.App.Tests/TestLanguage.cs
    - Client.App.Tests/ReasonTextsTests.cs
    - Client.App.Tests/MessageLanguageTests.cs
    - Client.App.Tests/SheetSectionPageTests.cs
    - Client.App.Tests/ProjectPathTests.cs
    - Client.App.Tests/StlOpenTests.cs
    - Client.App/AcceptHold.cs
    - Client.App/BodyActions.cs
    - Client.App/FaceArm.cs
    - Client.App/FaceDrag.cs
    - Client.App/FaceOnFaceArm.cs
    - Client.App/HistorySteps.cs
    - Client.App/ImageActions.cs
    - Client.App/JointArm.cs
    - Client.App/JointGizmo.cs
    - Client.App/PhoneFiles.cs
    - Client.App/ProjectFiles.cs
    - Client.App/SessionScreen.cs
    - Client.App/SheetActions.cs
    - Client.App/SheetExports.cs
    - Client.App/SheetPage.cs
    - Client.App/SizeNote.cs
    - Client.App/SketchActions.cs
    - Client.App/SnapArm.cs
    - Client.App/StepTexts.cs
    - Client.App/StlOpening.cs
    - Client.App/Texts/WindowTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/TurnHandle.cs
    - Client.App/Ui/WindowUi.Pad.cs
    - Client.App/Ui/WindowUi.Rows.cs
    - Client.App/ViewLines.cs
    - Client.App/WindowDispatch.cs
    - Client.Desktop/DesktopHost.cs
    - Client.Desktop/DesktopSession.cs
    - Client.Desktop/DesktopSurface.cs
    - Client.Desktop/StartMessage.cs
    - Design.Tests/Governance/WindowTextGateTests.cs
    - Design.Tests/Governance/window-text-known-places.txt
    - Design.Tests/Governance/window-old-files.txt
    - eng/test-floor.txt
    - docs/adr/0800-the-texts-of-the-window-are-in-language-files.md
    - docs/templates.md
    - docs/roadmap.md
    - docs/register.md
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ce-que-l-app-sait-faire.md
  forbid:
    - Design.Core/**
    - Design.Contracts/**
---

# TASK-1204 — The messages, the reasons, the steps, the files and the start errors are in French and in English

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.278 of `docs/design/order.md`. P0.277 made the two language files (ADR-0800). The texts outside `Client.App/Ui/` stay in the
code, in English, and the design side gives its reasons in English.

## Goal

A person reads each message of the app outside the screens of milestone 2 in the language of the system.

## Scope

In: the messages of the tools, the reasons of the design side, the steps, the files, the start errors and the files of the phone.

Out: the labels of the screens that milestone 2 replaces. The table gives the row of each one.

| Text that stays in English | Row |
|---|---|
| `ConstraintTree`, the rows of the tree of the joints | B2.18 |
| `DependantTexts`, the lines of the card of a removal | B2.8 |
| `EdgeValues`, `DimensionOverlay`, `FaceOverlay`, `SketchValues`, the labels of a sketch, the text of a drag of a face, the reason of a body with a fault | B2.12 |
| `ProposedValues`, the outcome of an accepted proposal | B2.13 |
| While a proposal waits on a phone and a body is selected: a message of more than one line ends in three dots | B2.13 |
| `ProposedSheet`, the name "Sheet 1" of a new sheet | B2.14 |
| The errors of an expression in the pad of numbers | B2.9 |
| "(assumed)" beside the unit of the top bar | B2.7 |
| The title "The file did not open" and its two buttons | B2.10 |
| The English sentences of the codes, which are the messages of the design side now | P0.279 |

Two texts stay in English with no row, because a person of the window does not see them: the notes on the error output, and the
refusal of an address in the settings (`DesignSurface`). A detail that the system or .NET gives keeps its language.

## Acceptance criteria

- [x] Each message, reason and step of the scope is in `fr.json` and in `en.json`, and the list of old places is shorter.
- [x] A code of the design side with no sentence makes a test fail. A command with no text of its step makes a test fail.
- [x] No message is cut at 1440 x 900 and at 384 x 823, in the two languages. The table gives the one state that is left.
- [x] A piece of `Client.App/Window/` with a literal text fails the test of P0.277.

## Outcome

Done at v0.665. The two language files hold about 340 new texts. The list above gives the rest.

## Method

Mechanical: the code and command tests, the values and the typography of each French text, the gate of the literal texts, and the size tests at
1440 x 900 and 384 x 823. The tests hold a planted code and a planted command. The gate has four new planted cases.

Judgement: the words of each French sentence, and which texts wait for milestone 2.

Weakest: a code has one French sentence for each of its causes, so a sentence can be too general. The size tests hold five scenes and not each message.

Self-review: another agent read the diff and each French text: 0 critical, 5 high, 6 medium and 6 low findings. A second look at the correction found
3 medium and 3 low ones. All are corrected but two: the state of the table (B2.13), and the refusal of a travel, which shows its code only, as before.
The agents did not read the last corrections.

## Progress

- 2026-12-25: done at v0.665. The findings of the review are corrected.

- 2026-12-25: the texts, the reasons, the steps and their tests work. Left: the review, the documents and the quick check.
- 2026-12-25: opened on the branch `p0278-texts`.
