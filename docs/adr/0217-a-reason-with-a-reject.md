---
id: 0217
title: A reason with a reject - six reasons after Reject, a text from the command line, and the answer of a closed proposal
status: Amended
topic: Agent, window
date: 2026-12-06
supersedes: []
superseded-by: []
amends: ['0092']
amended-by: ['0310']
affects:
  - Design.Core/Proposing/Proposals.cs
  - Client.Desktop/HostedSession.cs
  - Client.App/SessionScreen.cs
  - Client.App/Window/ProposalPanel.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App/Ui/WindowUi.cs
  - Design.Tests/Http/ProposalsEndpointTests.cs
  - Design.Tests/Guides/AgentGuideExamplesTests.cs
  - Client.App.Tests/ProposalPanelTests.cs
  - Client.App.Tests/ProposedSheetTests.cs
  - Client.App/QueueDesk.cs
enforced-by: Client.App.Tests/ProposalPanelTests.cs
notes: Phase P26, TASK-0526. The owner took Q2 A of R-0094 on 2026-12-05 (ADR-0214 item 3). Items 2 and 3 hold choices of the session about the place of the list and the text that the owner can change.
---

# ADR-0217 — A reason with a reject: six reasons after Reject, a text from the command line, and the answer of a closed proposal

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0092 item 6 says: "A reject closes the proposal with no command." The agent then reads only the state `rejected`. It does
not know if the person refused the piece, the value, the method, the size of the proposal or the time. So the agent can make
the same error again.

On 2026-12-05 the owner answered Q2 A of R-0094, and ADR-0214 item 3 records it: Reject opens five reasons and "No reason",
a text of at most 280 characters can go with a reason, the closed proposal gives `answer` with `reason` and `text`, and a
reject costs two taps. Row P26 of `docs/roadmap.md` adds that the text comes from the command line, and that its ADR amends
ADR-0092 items 4 and 6.

What exists:

- `Proposals.Reject(id)` in `Design.Api.Http` closes an open proposal. No route calls it; only the window does, through
  `IProposalDesk.Reject` of `HostedSession` (ADR-0092 item 2).
- A tap on Reject on the arc gives `RejectProposalAction` at once (ADR-0092 item 7).
- The command line at the upper right of a landscape display takes a text with Control and K (ADR-0098, ADR-0108 item 4). A
  portrait display has no command line.

## Decision

1. **The answer (amends ADR-0092 items 4 and 6).** A rejected proposal keeps the answer of the person, and
   `GET /proposals/{id}` gives it as `answer`: `{ "reason": …, "text": … }`. `reason` is one of `wrong-target`,
   `wrong-value`, `wrong-approach`, `split` and `later`, or null for "No reason". `text` is null or a text of 1 to 280
   characters with no control character. A proposal in each other state gives `"answer": null`. `Proposals.Reject(id,
   reason, text)` refuses a reason out of that set and a text out of those limits with `ArgumentException`, and the proposal
   stays open: no route calls it, so such a value is a fault of the window and not a refusal of the surface. No new
   diagnostic code. `Design.Contracts` does not change. An agent ignores a value of `reason` that it does not know, so a
   later task can add a value.
2. **The reasons in the window (amends ADR-0092 item 6).** A tap on Reject opens a list of six reasons under its circle, in
   this order: "Wrong piece" (`wrong-target`), "Wrong value" (`wrong-value`), "Wrong approach" (`wrong-approach`), "Split it"
   (`split`), "Not now" (`later`) and "No reason" (null). Each reason is a target of 44 pixels in height (ADR-0027 item 6). A
   tap on a reason rejects with its value, so a reject costs two taps. When the room under the circle is too small, the list
   goes above the circle, and else to the bottom of the display. A second tap on Reject, Escape, a tap on Accept, another
   shown proposal and an accept that runs close the list with no reject. While the list shows, the keys go to the window, so
   Escape reaches no intent.
3. **The text from the command line.** A reject takes the text of the command line at the tap on the reason. The person can
   type it before the tap on Reject or while the list shows. While the list shows, the empty field says "Add a text, then tap
   a reason", it lists no command, so a typed word runs nothing, and it holds up to 280 characters. The window removes each
   control character and each space at an end, keeps the first 280 characters with no half of a pair of surrogates at the
   cut, and gives null for an empty text. The reject empties the field. A portrait display has no command line, so its reject
   has no text.
4. **The status line.** The outcome of a reject stays "Proposal rejected: no command applied" (ADR-0092 item 6).

## Alternatives considered

- **A field of text in the list.** The window has a command line that takes text already, and a second field doubles the
  focus rules. Rejected.
- **The reasons as commands of the command line.** A reject then needs Control and K and a search, which is not two taps on a
  touch display. Rejected.
- **A refusal code for a bad reason.** No route takes a reason, so no agent can send a bad one. A code with no caller is
  noise in `docs/diagnostics.md`. Rejected.

## Consequences

**Good:** an agent reads why the person rejected a proposal, and the guide says what to do for each reason. A reject with no
text still costs two taps.

**Bad:** a reject costs two taps and not one. A portrait display gives no text. The window keeps the values of the reasons
beside the values of the surface, because the application project does not reference the surface library; a test compares
the two lists.

## History

- 2026-12-06 · TASK-0526 · Accepted with the answer of the owner of 2026-12-05 (Q2 A of R-0094, ADR-0214 item 3). Shipped at
  v0.509.
- 2026-12-18 · TASK-0567 · No decision changes. ADR-0251 moves the queue of the proposals to `Design.Core/Proposing/` and the
  parts of the desk that read it to `Client.App/QueueDesk.cs`, and the affects field names the new files.
- 2026-12-26 · TASK-0680 · Amended by ADR-0310: the proposal is a card near the part, and no arc.
