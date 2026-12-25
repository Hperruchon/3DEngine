---
id: 0601
title: One card shows an answer near the part, and the device keeps its place
status: Accepted
topic: Clients, layout
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0240']
amended-by: []
affects:
  - Client.App/Window/AnswerCard.cs
  - Client.App/Window/WindowAction.cs
  - Client.App/Window/WindowFrame.cs
  - Client.App/DeviceSettings.cs
  - Client.App/ConstraintCard.cs
  - Client.App/SessionScreen.cs
  - Client.App/WindowDispatch.cs
  - Client.App/Ui/Theme.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/Ui/WindowUi.Views.cs
  - Client.Desktop/DesktopSession.cs
  - Client.Android/PhoneHost.cs
enforced-by: Client.App.Tests/AnswerCardTests.cs
notes: Row B2.3, TASK-1202. Section 5 of docs/design/screens.md.
---

# ADR-0601 — One card shows an answer near the part, and the device keeps its place

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The answers of the plan need one card that a person can move and dock (`docs/design/annex.md`, Q69 B). The old window has one answer:
the card "Status" of a body that a joint holds (ADR-0240 item 5). It had a fixed place, no button to close it, and English texts.

## Decision

1. **The card.** `AnswerCard` draws an answer: a title, one sentence and at most four lines, the lines that fail first.
   `docs/design/screens.md`, section 5, gives its sizes, its places and its gestures. "Status" is its first answer (amends ADR-0240 item 5).
   Its sentence gives the free motions, and no longer the words "partly fixed".
2. **It does not open over its part.** The card tries the places near the part. It also avoids the tools around the part. With no free
   place it docks for this answer. A card that a person puts over the part stays there.
3. **A docked card takes its room from the view.** The free part of the scene (ADR-0140) becomes smaller. The host frames
   the scene again, as "Frame" does, when the card comes over the part or its tools. If not, the camera of the person stays. The camera
   also stays when the card docks because the person zoomed.
4. **The settings of the device.** `DeviceSettings` keeps the place and the folded state in `settings.json`, in the local application data.
   A project never holds them (ADR-0007). A field that a version does not know stays in the file. A fault of the file stops nothing.
5. **The keyboard** gets the three places with the command field (B2.9). Until then a press on the button gives them.

## Alternatives considered

- **The setting in each document.** The place is a taste of one person on one device, so a project must not carry it.
- **A separate card for each answer.** Five packages would build five cards.

## Consequences

**Good:** each later row gives only its answer. The old file `WindowUi.Card.cs` is gone.

**Bad:** until B2.8 the old ring is around the part, so the card has fewer places. On a phone of 360 x 640 the open card, the ring and the
rows of the body are close together. On a phone on its side the folded card covers most of the tool "Status" of the old ring. On a phone of 384 x 823 "near" docks at the bottom,
because the old ring takes the room. The text of 15 is smaller than the text of the old window.

**Next:** B2.4 opens the card from a check. The curve, the action buttons and « Corriger » come with the rows that need them.

## History

- 2026-12-25 · TASK-1202 · Accepted during the run (ADR-0289): another agent reviewed the record and the change.
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
