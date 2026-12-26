---
id: 0243
title: The window sends the context of the person and draws the targets of a proposal
status: Accepted
topic: Agent, window
date: 2026-12-15
supersedes: []
superseded-by: []
amends: ['0092', '0218', '0242']
amended-by: []
affects:
  - Client.App/ProposalCard.cs
  - Client.App/PersonContextSender.cs
  - Client.App/TargetOverlay.cs
  - Client.App/SessionScreen.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/Ui/WindowUi.Overlay.cs
  - Client.App/Window/ProposalPanel.cs
  - Client.Desktop/HostedSession.cs
  - Client.App.Tests/PersonContextWindowTests.cs
  - Client.App/QueueDesk.cs
enforced-by: Client.App.Tests/PersonContextWindowTests.cs
notes: R39. ADR-0213 item 8 (the owner, 2026-12-05, Q4 A). The owner answered four questions on 2026-12-15.
---

# ADR-0243 — The window sends the context of the person and draws the targets of a proposal

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0242 (P23) gives the surface of the context of the person and of the targets of a proposal. Until R39 no window sent a context,
and the window showed a proposal with targets and no command as a proposal of "0 commands". Row R39 of the roadmap is the window
part of ADR-0213 item 8. Its acceptance: the person selects a panel and says "remove this" in the chat, and the agent names that
panel in a proposal that the window shows before the accept.

On 2026-12-15 the owner said "Start R39" and took the recommended option of four questions:

- **When to send.** "On each change": the selection, the focus, the hidden bodies, the tool or the shown proposal, and the end of an
  orbit with the new view. Never once for each frame.
- **The targets.** "Amber outlines": each target as a selection is drawn, in amber. The camera does not move.
- **The question.** "Summary + Yes": the summary, then "Is this the piece?"; Accept reads "Yes, this one"; Reject opens the six
  reasons, with "Wrong piece" first.
- **The proof.** "Scripted agent test": a window test with a scripted agent. A live check with a real agent waits for the owner
  and does not block.

## Decision

1. **The send (amends ADR-0242 item 1).** The desktop window sends the context of ADR-0242 through its host
   (`IProposalDesk.SendContext`, which calls `DesignHost.SetContext`). The context holds the path of the selection of
   `BodyActions` (a body, its selected face and its selected edge), the body of the focus, the bodies that the window does not
   draw, the forward direction of the camera of length 1, the name of the armed tool, and the proposal that the card shows. The
   tool is the first of "Snap", "Fix here", "Joint", "Face on face", "New sketch" and "Sketch" whose arm waits, or null. The window
   sends when a member other than the view changes, with the view of that frame. A view that changed since the last frame moves,
   and the window sends nothing for it; the first frame whose view is the view of the frame before sends the new view once. So an
   orbit sends one context at its end. A component of a view that differs by at most 1e-6 is the same. The first frame sends the
   first context. The phone has no desk (ADR-0092 item 8), so it sends nothing. The host checks the form; a refused message keeps
   the last one, and the window shows no line for it, because the person did nothing wrong.
2. **The targets (amends ADR-0092 item 7).** While a card shows, the window draws each target of its proposal in the amber of a
   proposal, as a selection is drawn, with the dark casing of each mark of the viewport:
   - a body target: each edge of the body, from `GetFaces`, in the width of a selected line; a body with no edge in `GetFaces` (a
     mesh body) shows the twelve edges of its box;
   - a face target: its outline in the width of a selected line, and a light amber fill when the face is flat, has one part and no
     hole, its outline is one closed loop, and each corner is in the window, because then its picture is a simple polygon;
   - an edge target: its segments in the width of a selected edge, in either order of its faces.

   A target whose face or edge the body no longer has shows nothing. The camera does not move. The window asks `GetFaces` once for
   each target body and geometry key (finding V109).
3. **The question (amends ADR-0092 item 5 and ADR-0218 item 1).** The card of a proposal with targets and no command shows the
   summary in its caption and the line "Is this the piece?" in amber, in place of the count of the commands and of the step of
   undo. The word of Accept is "Yes, this one", with no count of the preview, because a question applies nothing. Reject opens the
   six reasons of ADR-0217, and "Wrong piece" is first. The accept of a question gives the status line "Answered · Yes, this one",
   with no button Undo. A card with commands and targets keeps its count and the word "Accept".

## Consequences

- The person selects a piece and an agent knows it; the agent can show the piece that it means before the person decides.
- An orbit sends one message at its end, so an agent on the event stream gets no stream of views.
- A face whose picture is not a simple polygon (a face with a hole, a curved face, a face across the edge of the window) shows its
  outline with no fill.
- No test drives the frame of `SessionScreen`: the rule of the send, the lines of the targets and the card have tests, and the
  frame keeps one call for each (as finding V246 says of other parts of the frame).

## Alternatives considered

- **The selection only.** The owner chose each change, so the tool and the hidden bodies reach the agent too.
- **A send at a fixed interval.** A timer sends views that the person did not stop at.
- **A frame of the targets by the camera, or numbers beside them.** The owner chose amber outlines with no move of the camera.
- **The word "Accept" on a question.** The owner chose "Yes, this one", which says what the accept means.
- **A live run with a real agent before the merge.** The owner chose the scripted agent; a live check waits for the owner.

## History

- 2026-12-15 · TASK-0556 · Accepted.
- 2026-12-18 · TASK-0567 · No decision changes. ADR-0251 moves the queue of the proposals to `Design.Core/Proposing/` and the
  parts of the desk that read it to `Client.App/QueueDesk.cs`, and the affects field names the new files.
- 2026-12-26 · TASK-0680 · No decision changes. The affects field follows the pieces of ADR-0310.
