---
id: 0541
title: The status line and the first row of the panel count the pairs of bodies that overlap with no joint between them
status: Done
phase: R49
opened: 2026-12-10
depends-on: [0537, 0540]
governed-by: [0004, 0007, 0016, 0018, 0019, 0025, 0027, 0028, 0029, 0030, 0032, 0033, 0034, 0037, 0060, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0085, 0086, 0089, 0092, 0093, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0108, 0110, 0111, 0113, 0114, 0116, 0120, 0124, 0127, 0129, 0130, 0131, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0178, 0182, 0184, 0186, 0187, 0188, 0199, 0202, 0206, 0210, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229]
writes:
  create:
    - tasks/TASK-0541-the-status-line-counts-the-overlaps.md
    - docs/adr/0229-the-status-line-counts-the-overlaps.md
    - 3DEngine.App/OverlapCheck.cs
    - 3DEngine.ImageTests/OverlapStatusTests.cs
  modify:
    - tasks/TASK-0541-the-status-line-counts-the-overlaps.md
    - docs/adr/0229-the-status-line-counts-the-overlaps.md
    - docs/adr/0093-the-layout-of-the-mix-has-no-panel-chrome.md
    - docs/adr/0100-a-path-line-from-the-document-to-the-selection.md
    - docs/adr/0108-the-look-of-the-render.md
    - docs/adr/0124-the-selection-after-a-hide-and-the-hidden-bodies-in-the-status-line.md
    - docs/adr/0127-the-fixed-controls-and-the-status-as-in-the-render.md
    - docs/adr/0188-the-accept-after-a-preview-and-the-group-in-the-log.md
    - docs/adr/README.md
    - Engine.Core/Queries/CheckInterferenceQuery.cs
    - 3DEngine.App/OverlapCheck.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.Fixed.cs
    - 3DEngine.App/Ui/DesktopUi.Panel.cs
    - 3DEngine.App/Ui/Theme.cs
    - 3DEngine.ImageTests/OverlapStatusTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0541 — The status line and the first row of the panel count the pairs of bodies that overlap with no joint between them

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R49 of `docs/roadmap.md` (Q5 A of the review of the phone, B9, and item 5 of the review of the owner on the PC). The status
line says "all correct" or "N failed", and the count holds the failed features only (ADR-0093 item 3, ADR-0108 item 5). So
three boxes that overlap at the origin show "all correct". The first row of the panel says the same (ADR-0100 item 4).

## Goal

The person sees an overlap of two bodies with no joint between them in the status line, with no query.

## Scope (in)

1. The state "N failed · N overlaps", or "all correct" with neither, in the status line and in the first row of the panel
   (ADR-0229 items 1 and 2).
2. The check of the host after each change of the bodies, off the thread of the frame, with a tenth of the limit of work, and
   "overlaps not checked" for a check that does not end (item 3).
3. ADR-0229, which amends ADR-0093 item 3, ADR-0100 item 4, ADR-0108 item 5, ADR-0124 item 2, ADR-0127 items 1 and 3, and
   ADR-0188 item 8.

## Scope (out)

- A tap on the part that selects the pairs.
- The overlap of a joint pair: P11e (ADR-0213 item 6).

## Acceptance criteria

- [x] Three boxes at the origin give three overlaps, and the shelf of P11c1 gives none.
- [x] "all correct" shows only with no failed feature and no overlap; each count is red; the panel row gives the same state.
- [x] The check has a tenth of the full limit of work, and a check that does not end gives "overlaps not checked".
- [x] One check runs at a time, and the line keeps the last count until a check ends.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes.

## Decisions

The owner decided the row (Q5 A of the review of the phone). On 2026-12-10 the owner took the recommended option of three
questions: one state, the same state in the panel, and a check after each change with a tenth of the limit of work
(ADR-0229, "Context"). The session chose the text "overlaps not checked", its quiet colour, the order of the parts, and the
version of the bodies that starts a check (the version of the lines of a flat view). The owner can change these choices.

## Method

Mechanical: the parts of the state, the colours, the history lines of the amended ADRs, the index of the ADRs, and the test
            floor.
Judgement:  the check of the host off the thread of the frame, its limit of work, and the count of a check that does not end.
Weakest:    the host itself has no test: the frame of `NativeThreeDEngine` needs a window. The tests prove the check, the cache
            and the text, and the host only joins them. A check holds the session for up to about 1 s after each change.
Self-review: the session read its own diff before the commit: the state, the colours, the panel row, the check, the cache and
            the host. It confirmed that the panel draws each part that is not red in its quiet colour, so "overlaps not
            checked" is quiet there too. The first run of the gates found two citations in `OverlapCheck.cs` of ADRs whose
            affects field does not hold it; the session removed them, because ADR-0229 states the same facts. It read
            ADR-0093, ADR-0100, ADR-0108, ADR-0124, ADR-0127, ADR-0182, ADR-0188 and ADR-0213, not each ADR of the field
            `governed-by`, which the gate computes from the write set.

## Progress

- 2026-12-10: opened. The owner took the recommended option of three questions. The window, the host and the tests. Eight
  injections, each restored from its saved text, made a named test fail.
- 2026-12-10: a clean build has 0 warnings; `dotnet build 3DEngine.Android` passes; the tests give 2263, 399, 3 and 1117; the write-set check and `eng/repo-gates` pass. Run 48635327965 of `0f885c84` passed
  each of its 7 jobs in attempt 1. Closed at v0.525.
