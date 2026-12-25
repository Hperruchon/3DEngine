---
id: 0675
title: The plain pattern in the window, one STL for each part
status: Done
phase: B2.6
opened: 2026-12-25
depends-on: [0674]
governed-by: [0073, 0131, 0308, 0309]
writes:
  create:
    - tasks/TASK-0675-pattern-and-one-stl-for-each-part.md
  modify:
    - Client.App.Tests/JoinHoleTests.cs
    - Client.App.Tests/ProjectPathTests.cs
    - Client.App.Tests/SpaceToolsTests.cs
    - Client.App.Tests/ToolRingTests.cs
    - Client.Core.Tests/SdlInputTests.cs
    - Client.App/BodyActions.cs
    - Client.App/PartArms.cs
    - Client.App/ProjectFiles.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Window/FunctionTool.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/WindowDispatch.cs
    - Client.Core/Input/InputSamples.cs
    - Client.Vulkan/SdlInput.cs
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - testdata/**
---

# TASK-0675 — The plain pattern in the window, one STL for each part

## Motivation

Row B2.6 of `docs/design/order.md`. The card of « Join » of B2.5 also hid the parts to touch on the phone.

## Scope (in)

- The tool « Repeat »: one touch on a plane face, then the width, the height and the pitch. The key is G.
- One STL file for each printed part, on PC and phone.
- The card of « Join » is small: one line, the three ways in one row, and a cross.

## Scope (out)

- A preview, the other shapes of a pattern, and a change of the ribs.
- A number pad with no keys on a PC with a keyboard: the pad has no such form.

## Acceptance criteria

- [x] One touch and three values send one `RepeatShapeCommand`, also on a part that turned.
- [x] Two printed parts give two STL files.
- [x] The card of « Join » is at most 130 high on the phone, and each button is in it.

## Outcome

Status: Done · the commit that closes this task · v0.725

## Method

Weakest: nobody tried the dialogs of a phone or started the app by hand. The number pad can lie over the part.

Self-review: the pictures in French of the two sizes were read. The first one showed cut words on the card; corrected.

Review by another agent: one high and two medium findings on the ribs and the export, and the pad that stayed at a sketch; all corrected. Open: the direction on a round face. No test ran the export dialogs of a phone.

Second look: the high finding is closed. A sketch by a touch of a face now ends the pad. A failed write of the first part on a phone now names each part.

Open: `Ribs` is slow on a plate with many round holes: 4 to 5 s for 9 holes and 16 s for 16 (Debug build, loaded PC). This fault is not of this row.

## Progress

- 2026-12-25: opened on the branch `b2-6-pattern`, from main at v0.723. The tool, the files, the card, their tests and the documents.
- 2026-12-25: the findings of the review: the direction of the ribs, the lines of an export that stops, the pad at a sketch.
- 2026-12-25: the quick check: the key G and the tool in three tests, one French space, one citation.
