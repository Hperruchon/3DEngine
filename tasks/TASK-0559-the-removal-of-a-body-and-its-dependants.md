---
id: 0559
title: The removal of a body, and its dependants as unresolved references
status: Done
phase: P25
opened: 2026-12-15
depends-on: [0558]
governed-by: [0004, 0007, 0012, 0016, 0018, 0019, 0021, 0025, 0027, 0028, 0029, 0030, 0031, 0032, 0033, 0034, 0035, 0037, 0039, 0051, 0052, 0054, 0055, 0059, 0060, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0112, 0113, 0114, 0115, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0150, 0152, 0153, 0155, 0158, 0163, 0166, 0167, 0168, 0169, 0170, 0171, 0172, 0174, 0175, 0176, 0177, 0178, 0179, 0181, 0184, 0185, 0187, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0199, 0200, 0201, 0202, 0203, 0206, 0212, 0215, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0226, 0227, 0228, 0229, 0231, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246]
writes:
  create:
    - tasks/TASK-0559-the-removal-of-a-body-and-its-dependants.md
    - docs/adr/0246-the-removal-of-a-body-and-its-dependants.md
    - Engine.Core/Commands/RemoveBodyCommand.cs
    - Engine.Core/Commands/RemoveBodyCommandHandler.cs
    - Engine.Core/Features/Dependants.cs
    - Engine.Core/Queries/GetBodyDependantsQuery.cs
    - Engine.Core/Queries/GetBodyDependantsQueryHandler.cs
    - Engine.Tests/Commands/RemoveBodyTests.cs
    - 3DEngine.App/DependantTexts.cs
    - 3DEngine.App/Ui/DesktopUi.Remove.cs
    - 3DEngine.ImageTests/RemoveBodyUiTests.cs
  modify:
    - tasks/TASK-0559-the-removal-of-a-body-and-its-dependants.md
    - docs/adr/0246-the-removal-of-a-body-and-its-dependants.md
    - docs/adr/0054-ordered-feature-list.md
    - docs/adr/0122-dimensions-is-a-segment-of-the-ring.md
    - docs/adr/0131-the-rows-under-the-part-on-a-portrait-display.md
    - docs/adr/0187-the-preview-of-a-proposal-in-the-window.md
    - docs/adr/0218-the-consequence-on-accept.md
    - docs/adr/README.md
    - Engine.Core/Commands/RemoveBodyCommand.cs
    - Engine.Core/Commands/RemoveBodyCommandHandler.cs
    - Engine.Core/Features/Dependants.cs
    - Engine.Core/Features/FeatureList.cs
    - Engine.Core/Features/Regeneration.cs
    - Engine.Core/Sketch/DatumResolver.cs
    - Engine.Core/Queries/GetBodyDependantsQuery.cs
    - Engine.Core/Queries/GetBodyDependantsQueryHandler.cs
    - Engine.Core/Preview/DocumentFork.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Api.Http/Proposals.Preview.cs
    - Engine.Api.Http/PreviewContent.cs
    - Engine.Tests/Commands/RemoveBodyTests.cs
    - Engine.Tests/Http/ProposalAcceptTests.cs
    - Engine.Tests/Http/ProposalPreviewTests.cs
    - Engine.Tests/Persistence/DocumentFileTests.cs
    - 3DEngine/HostedSession.cs
    - 3DEngine.App/BodyActions.cs
    - 3DEngine.App/DependantTexts.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/ProposalPreview.cs
    - 3DEngine.App/WindowDispatch.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - 3DEngine.App/Ui/DesktopUi.Card.cs
    - 3DEngine.App/Ui/DesktopUi.Command.cs
    - 3DEngine.App/Ui/DesktopUi.Orbit.cs
    - 3DEngine.App/Ui/DesktopUi.Panel.cs
    - 3DEngine.App/Ui/DesktopUi.Preview.cs
    - 3DEngine.App/Ui/DesktopUi.Proposal.cs
    - 3DEngine.App/Ui/DesktopUi.Remove.cs
    - 3DEngine.App/Ui/DesktopUi.Ring.cs
    - 3DEngine.App/Ui/PanelAction.cs
    - 3DEngine.ImageTests/RemoveBodyUiTests.cs
    - 3DEngine.ImageTests/WindowDispatchTests.cs
    - 3DEngine.ImageTests/RingDimensionsTests.cs
    - 3DEngine.ImageTests/RingToolsTests.cs
    - 3DEngine.ImageTests/RingImageTests.cs
    - 3DEngine.ImageTests/CornerRingLabelsTests.cs
    - 3DEngine.ImageTests/DimensionOverlayTests.cs
    - 3DEngine.ImageTests/AcceptConsequenceTests.cs
    - docs/diagnostics.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0559 — The removal of a body, and its dependants as unresolved references

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P25 comes from item 2 of the review of the owner on the PC and G8 A of 2026-12-06. No command removed a body, and row R45
needs one. On 2026-12-15 the owner said "Start R45", chose "P25 first, then R45" and answered four questions; on 2026-12-16 the
owner chose the place of "Remove" on a small ring (ADR-0246, "Context").

## Goal

A person or an agent removes a body, sees before the removal what becomes unresolved, and an undo gives the body back.

## Scope (in)

1. The command `RemoveBody`, its refusal, and the readers of a consumer with no output (ADR-0246 items 1, 2, 5 and 12).
2. The dependants of a body and the query `GetBodyDependants` (item 3).
3. The datum and the reference of a sketch that keep their last place with a fault (item 4).
4. The field `dependants` of the preview, its comparison at an accept, the panel and the label of Accept (item 6).
5. "Remove" on the ring and in the command line, the card of the removal, "Remove with its joints", and the place of
   "Remove" on a small ring (item 8).
6. The unresolved dependants in the structure view (item 9).

## Scope (out)

- A command that removes a datum or a sketch.
- A ring that turns (row R50).
- The scenario of the shelf with the person and the agent (row R45).

## Acceptance criteria

- [x] A proposal removes the back panel of the shelf, and the preview names its two joints and the dimension of a sheet that
      become unresolved, and not a joint of two other bodies; with the joints removed first, it names no joint.
- [x] A removal consumes the body and an undo gives it back; a body that is not live is refused; each kind of dependant is
      named and becomes unresolved; an edit of a removed box rebuilds nothing; a saved file opens with the body removed.
- [x] "Remove" follows "Hide" on the ring and is in the command line; a body with no dependant goes at once; the card names
      the dependants, and "Remove with its joints" removes the joints and the body in one step of undo.
- [x] The structure view lists the unresolved dependants, with "Remove" where a command removes one.
- [x] On a ring with no room for one more segment, "Remove" takes the place of "Dimensions", and each ring keeps its layout.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49692731363).

## Decisions

The owner took the four answers of ADR-0246, "Context", on 2026-12-15, and "Dimensions now + ring task" on 2026-12-16. The
session chose: no new code; the order of the kinds of the dependants; the text of each dependant and of the card; the place of
the card where the card "Status" is; the read of the unresolved list off the frame when the count of the log changes; the icon
of a bin. The owner can change these choices.

## Method

Mechanical: the command and its encoder, the query, the registry of the handlers, the sample command, the member lists of the
            preview, the new expectations of the ring tests.
Judgement:  a removal is a consumer, so the bus, the undo, the joints and the groups need no new rule; the faults of a datum
            and of a reference come from one reason that the resolver gives again at each rebuild; "Remove" goes onto the ring
            after the rules that make it smaller, so each old ring keeps its count and its layout.
Weakest:    no person removed a body in the window or on the phone; the host passes the unresolved list to the panel with no
            test of its own (V246); nobody timed the read of the unresolved list.
Self-review: I read the full diff before the commit. The removal, the faults, the resolver, the stop of the rebuild, the rules of
            the dependants, the fork, the preview, the ring rule, the card, the rows and the dispatch each have an injection
            that a named test catches (41). Three were not caught at first; the test of each kind now meets a later rebuild, and
            a new test of the host reads the preview card. A joint has no name, so ADR-0246 item 3 now says that the entry
            gives its kind. A tap on "Remove" reads the dependants on the frame thread, as each other body action reads.

## Progress

- 2026-12-15: opened. The owner said "Start R45", chose "P25 first, then R45", and answered four questions.
- 2026-12-16: the owner chose that "Dimensions" makes room for "Remove" on a small ring, and asked for row R50.
- 2026-12-16: run 49692731363 of `d6c9036e` passed each of its 7 jobs in attempt 1. Done at v0.543.
