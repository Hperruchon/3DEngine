---
id: 0247
title: The shelf with the person and the agent - four window tests, the run of the owner, and the two gaps they found
status: Accepted
topic: Window, agent, surface
date: 2026-12-16
supersedes: []
superseded-by: []
amends: ['0185', '0187', '0246']
amended-by: []
affects:
  - Design.Core/Features/Dependants.cs
  - Design.Core/Preview/PreviewDifferences.cs
  - Design.Api.Http/PreviewContent.cs
  - Client.App/DependantTexts.cs
  - Client.App/Window/ProposalView.cs
  - Client.App.Tests/ShelfLoopWindowTests.cs
  - Client.App.Tests/ProposalPreviewWindowTests.cs
  - Design.Tests/Commands/RemoveBodyTests.cs
  - Design.Tests/Http/ProposalPreviewTests.cs
  - Design.Tests/Http/ProposalAcceptTests.cs
  - docs/guides/agent-loop.md
  - docs/guides/r45-the-shelf-with-the-agent.md
enforced-by: Client.App.Tests/ShelfLoopWindowTests.cs
notes: R45. The owner answered three questions on 2026-12-16, each with the recommended option, and chose the form of the size in the preview.
---

# ADR-0247 — The shelf with the person and the agent: four window tests, the run of the owner, and the two gaps they found

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R45 checks the loop of the review of the owner on the PC (`e4ded768:docs/proposals/2026-12-04-owner-review-pc.md`): "understand the
target, propose a change, preview it, validate it, accept it, and keep an editable assembly". Its acceptance is the four
acceptance examples of items 1 to 4 of that review, in the window, and the row closes only after the owner runs them. A
session has no screen and no mouse, so it cannot do the run itself.

On 2026-12-16, after P25 (ADR-0246), the owner answered three questions, each with the recommended option:

- **Form.** "Tests + run sheet": one window test for each example on the shelf of the bookcase of K10a, with a scripted agent
  where the example needs one, and a run sheet with the exact steps and the words for the agent. The task stays Active until
  the owner says that each example passes.
- **Agent.** "Claude Code, real": in the run of the owner the agent is a Claude Code session that talks to the window on
  127.0.0.1 through the HTTP surface, as in R39.
- **Gaps.** "Small in R45, else row": a gap that one task closes in about a day goes into R45; a larger gap gets a new row of
  the roadmap, and R45 waits for it.

The first run of the four tests found two gaps:

1. The card of a removal, the unresolved rows and the panel of a preview named a joint only by its kind, "Joint fixed". On the
   shelf the back panel holds two shelves, and the card said "Joint fixed" two times, so the person could not see which shelf
   depends on the back panel. Item 2 of the review asks for that.
2. The panel of a preview gave the volume of each body only (ADR-0187 item 6). Example 3 asks that the person inspects the
   "dimensions" of the proposal before the accept. On 2026-12-16 the owner chose "Size row under volume" for it.

## Decision

1. **The tests and the run (the answers Form and Agent).** `Client.App.Tests/ShelfLoopWindowTests.cs` holds one test for each
   example. Each test runs the window of the desktop host: `WindowDispatch` on the `HostedSession` of a real `DesktopSurface`,
   the scene of a device with no window, the actions of the ring and the taps of "Fix here". A scripted agent talks HTTP to the
   same surface: `GET /context`, `POST /proposals`, and the fork of ADR-0220. `docs/guides/r45-the-shelf-with-the-agent.md` is
   the run of the owner: the same four examples, with the words to type to a real agent and the conditions to pass. The
   tests are not the proof of the row; the run of the owner is.
2. **A joint names its other body (gap 1, amends ADR-0246 item 3).** A `DependantEntry` of the kind `joint` also gives
   `OtherBodyId` and `OtherName`: the live body at the other end of the joint, and its name. The other end is the end of the
   joint outside the chain of the removed body. A joint follows its bodies through a `Translate`, a `Rotate` or a boolean
   (ADR-0227), so that end is a live body. For each other kind, and when no live body is at the other end, both are null. The engine gives them, so the card, the unresolved rows,
   the preview and an agent read the same body with no other read. The window writes "Joint fixed with Bas".
3. **The size in the preview (gap 2, the answer of the owner, amends ADR-0185 item 9 and ADR-0187 item 6).** Each measure of a
   preview also gives `box`, the box of the body in the axes of the Document from the query `GetBoundingBox`, read on the fork
   as the other values of the preview; it is null when the query refuses. The comparison of two previews (ADR-0188 item 6)
   compares it. The panel shows the size on its own line under the row of the body: "Size 1164 x 394 x 18", and for a body
   whose size changes "Size 60 x 40 x 10 → 75 x 40 x 25" in amber. Three numbers do not fit a column of the table, so the size
   is a line and not a column. The numbers have at most two decimals and no groups of digits, and the line of the unit says
   "Measure: volume in cubic mm, size in mm".
4. **The close of the row.** The task of R45 merges with the status Active. A later task records the table of section 7 of
   the run sheet, and sets R45 to Done when each example passes. A failed example is a gap under the answer Gaps.

## Consequences

- Example 1 needed no change: "Move", "Fix here" and the joints as placed of ADR-0228 keep the arrangement, and a move of
  the root moves each panel.
- Examples 2 and 4 needed gap 1 only, and example 3 needed gap 2 only.
- An agent reads the size of each body of its proposal in the preview, and the guide for an agent says so
  (`docs/guides/agent-loop.md`, section 7).
- A proposal with many bodies has two lines for each body in the panel, so the panel says "and N more lines" sooner.

## Alternatives considered

- **The window names the other body from its own joints.** The host has the joints, but the card of a preview comes from the
  surface at each frame, and the tests of the dispatch have no joints of the host. The engine has the chain, so one rule
  there serves each reader.
- **The size in place of the volume, or no size.** The owner chose a size row under the volume.
- **A column for the size.** A column of the panel at its least width is about 75 pixels wide; "1164 x 394 x 18" needs more.

## History

- 2026-12-16 · TASK-0560 · Accepted with the three answers of the owner of 2026-12-16 and the answer on the size. Amends
  ADR-0185 item 9, ADR-0187 item 6 and ADR-0246 item 3.
- 2026-12-17 · TASK-0563 · Item 4 done: a session did the run on the order of the owner (v0.544 for examples 1 to 3, v0.546
  for example 4), each example passes, and the owner accepted the table. R45 is Done at v0.547.
- 2026-12-26 · TASK-0680 · No decision changes. The affects field follows the pieces of ADR-0310.
