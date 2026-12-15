---
id: 0556
title: The window sends the context of the person and draws the targets of a proposal
status: Done
phase: R39
opened: 2026-12-15
depends-on: [0555]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0115, 0116, 0117, 0119, 0120, 0123, 0124, 0125, 0127, 0129, 0130, 0131, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243]
writes:
  create:
    - tasks/TASK-0556-the-window-sends-the-context-and-draws-the-targets.md
    - docs/adr/0243-the-window-sends-the-context-and-draws-the-targets.md
    - 3DEngine.App/PersonContextSender.cs
    - 3DEngine.App/TargetOverlay.cs
    - 3DEngine.ImageTests/PersonContextWindowTests.cs
  modify:
    - tasks/TASK-0556-the-window-sends-the-context-and-draws-the-targets.md
    - docs/adr/0243-the-window-sends-the-context-and-draws-the-targets.md
    - docs/adr/0092-an-agent-proposes-and-the-person-accepts.md
    - docs/adr/0218-the-consequence-on-accept.md
    - docs/adr/0242-the-context-of-the-person-and-the-targets-of-a-proposal.md
    - docs/adr/README.md
    - 3DEngine.App/PersonContextSender.cs
    - 3DEngine.App/TargetOverlay.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - 3DEngine.App/Ui/DesktopUi.Overlay.cs
    - 3DEngine.App/Ui/DesktopUi.Proposal.cs
    - 3DEngine/HostedSession.cs
    - 3DEngine.ImageTests/PersonContextWindowTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Api.Http/**
---

# TASK-0556 — The window sends the context of the person and draws the targets of a proposal

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0213 item 8 (the owner, 2026-12-05, Q4 A) gives an agent the context of the person and the targets of a proposal. P23
(TASK-0555, ADR-0242) gives the surface. Row R39 is the window. On 2026-12-15 the owner said "Start R39" and took the recommended
option of four questions (ADR-0243, "Context").

## Goal

The person selects a piece, an agent knows it, and the window shows the piece that a proposal names before the person decides.

## Scope (in)

1. The send of the context from the desktop window on each change and at the end of an orbit (ADR-0243 item 1).
2. The targets of the shown proposal in amber (item 2).
3. The card of a question: "Is this the piece?" and "Yes, this one" (item 3).

## Scope (out)

- `RemoveBody` (row P25). The scripted agent proposes to hide the panel in its place.
- A live run with a real agent (the owner).
- The phone, which has no HTTP surface (ADR-0092 item 8).

## Acceptance criteria

- [x] The window sends the first context, a context at each change of a member other than the view, and one context at the end
      of an orbit; nothing for a frame with no change.
- [x] The view is the forward direction of the camera, of length 1; the tool is the first armed tool.
- [x] A body, a face and an edge target give their amber lines, a flat face of one loop in the window its fill, and a mesh body
      the edges of its box; a face that the body does not have gives nothing.
- [x] The window draws the targets only while a card shows; a question shows "Is this the piece?" and "Yes, this one".
- [x] The accept of a question says "Answered · Yes, this one" and applies nothing.
- [x] A scripted agent reads the selected panel at `GET /context`, names it in a proposal, and the window shows it in amber before
      the accept.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49422840936).

## Decisions

The owner took the four answers of ADR-0243, "Context", on 2026-12-15. The session chose: the names and the order of the tools;
the tolerance of 1e-6 for the same view; the box of a body with no edge in `GetFaces`; the conditions of a fill; the text
"Answered · Yes, this one". The owner can change these choices.

## Method

Mechanical: the history lines and the index rows of ADR-0092, 0218 and 0242; the count of the tests.
Judgement:  the rule "a view that changed since the last frame moves"; the fill of a face only when its picture is a simple
            polygon; the faces of a target body kept with its geometry key.
Weakest:    no test drives the frame of `NativeThreeDEngine`; the frame keeps one call to `PersonContextSender.Next`, to
            `TargetOverlay.Of` and to `SendContext`. No person ran the window with a real agent.
Self-review: the diff of the code, the tests, ADR-0243 and the roadmap. A guard in `WindowDispatch` for a question was not
            needed (`ExpectGroup` of no command adds nothing), so the task removed it. The cache of the faces and the context of
            a frame moved out of the frame into `TargetFaces` and `PersonContextSender.CardOf`, so V246 is not made worse.

## Progress

- 2026-12-15: opened. The owner said "Start R39" and answered four questions.
- 2026-12-15: run 49422840936 of `1b997ec5` passed each of its 7 jobs in attempt 1. Done at v0.540.
