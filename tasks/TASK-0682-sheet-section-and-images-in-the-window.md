---
id: 0682
title: The sheet, the section and the images in the new window
status: Done
phase: B2.14
opened: 2026-12-26
depends-on: [0681]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0123, 0124, 0125, 0127, 0129, 0130, 0131, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0187, 0188, 0190, 0199, 0202, 0205, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0237, 0238, 0240, 0241, 0243, 0245, 0246, 0257, 0266, 0268, 0275, 0288, 0289, 0291, 0292, 0307, 0308, 0309, 0601, 0800, 0802, 0803]
writes:
  create:
    - Client.App.Tests/DrawingPageTests.cs
    - Client.App.Tests/ImageControlsTests.cs
    - Client.App.Tests/SectionControlsTests.cs
    - Client.App/Window/DrawingPage.cs
    - Client.App/Window/ImageControls.cs
    - Client.App/Window/SectionControls.cs
    - tasks/TASK-0682-sheet-section-and-images-in-the-window.md
  modify:
    - Client.App.Tests/ProposedSheetTests.cs
    - Client.App.Tests/ResponsiveLayoutTests.cs
    - Client.App.Tests/SectionViewTests.cs
    - Client.App.Tests/SheetAddTests.cs
    - Client.App.Tests/SheetExportTests.cs
    - Client.App.Tests/SheetPageTests.cs
    - Client.App.Tests/SheetSectionPageTests.cs
    - Client.App.Tests/SheetTitlePageTests.cs
    - Client.App.Tests/SheetValueTests.cs
    - Client.App.Tests/TypedValueTests.cs
    - Client.App/ProposedSheet.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Ui/WindowUi.Pad.cs
    - Client.App/Ui/WindowUi.Panel.cs
    - Client.App/Ui/WindowUi.Rows.cs
    - Client.App/Ui/WindowUi.Views.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.Sheet.cs
    - Client.App/WindowDispatch.cs
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Governance/window-old-files.txt
    - Design.Tests/Governance/window-text-known-places.txt
    - docs/CURRENT-STATE.md
    - docs/adr/0163-the-desktop-window-resizes-and-maximizes.md
    - docs/adr/0167-add-a-view-to-a-sheet-from-the-window.md
    - docs/adr/0168-the-sheet-page.md
    - docs/adr/0170-export-a-sheet-from-the-window.md
    - docs/adr/0171-the-section-action-of-the-sheet-page.md
    - docs/adr/0172-the-layout-of-small-windows-and-of-each-state.md
    - docs/adr/0176-put-a-value-on-a-sheet-from-the-window.md
    - docs/adr/0177-the-proposal-of-the-agent-on-the-sheet-page.md
    - docs/adr/0184-the-section-view.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  delete:
    - Client.App/Ui/WindowUi.Image.cs
    - Client.App/Ui/WindowUi.Section.cs
    - Client.App/Ui/WindowUi.Sheet.cs
    - Client.App/Ui/WindowUi.SheetPage.cs
  forbid:
    - testdata/**
---

# TASK-0682: The sheet, the section and the images in the new window

## Motivation

The page of a sheet, the section and the images were in four files of the older window, in English (row B2.14, `docs/design/screens.md` 2.3).

## Scope (in)

- `DrawingPage.cs`: the page of a sheet, its views, scale, alignment, section and values, its files in PDF, SVG and DXF, and the pad of a new sheet.
- `SectionControls.cs`: start and end, the next plane, the distance, the other side.
- `ImageControls.cs`: a file, a place on a plane, a calibration, a contour to accept or to reject.
- The four older files leave.

## Scope (out)

- The rest of the older window (row B2.15), a hand pull of the plane of a section, and finding V262 (`ProjectFiles.cs`).

## Acceptance criteria

- Each control of the older parts does the same thing on a PC and on a phone, and a test presses it.
- Each text comes from the language files.

## Outcome

Status: Done · the commit that closes this task · v0.757

## Method

- The list of the controls came first, and `DrawingPageTests`, `SectionControlsTests` and `ImageControlsTests` press each one in French at the two sizes.
- No planted fault and no reviewer: no calculation, no gap and no form of a saved project changes (ADR-0614).
- Pictures on a PC and on a phone in French, seen by the agent.

Self-review: the diff was read before the merge. The pictures and the tests found a line of a cut over the buttons, a cut text and buttons that moved for one frame. Each one is corrected.
