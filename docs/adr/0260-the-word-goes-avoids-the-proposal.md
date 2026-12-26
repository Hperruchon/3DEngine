---
id: 0260
title: The word "goes" on a body that a proposal removes moves up past each text and control of the proposal that it meets
status: Accepted
topic: Agent, window
date: 2026-12-18
supersedes: []
superseded-by: []
amends: ['0218']
amended-by: []
affects:
  - Client.App/Window/ProposalView.cs
  - Client.App.Tests/AcceptConsequenceTests.cs
enforced-by: Client.App.Tests/AcceptConsequenceTests.cs
notes: Phase P0.224, TASK-0576. Closes register entry R-0102. The session took the recommended option in the loop of the owner of 2026-12-18.
---

# ADR-0260 — The word "goes" on a body that a proposal removes moves up past each text and control of the proposal that it meets

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0218 item 3 puts the word "goes" 6 pixels above the top edge of the box of a body that a proposal removes. In the run of
example 4 of R45 on v0.546, the word over the target "Fond" covered a part of the first line of the summary of the agent
(register entry R-0102). The summary and the arc of the proposal are at the centre of the display, where a body often is.

## Decision

1. **The free place (amends ADR-0218 item 3).** Each text and each control of the proposal is an obstacle: each rectangle of
   the window whose key starts with "Proposal:". When the plate of the word meets an obstacle, the word goes up to end 6 pixels
   above the highest obstacle that it meets, and the test starts again, until the plate meets none. When that place passes the
   top of the display, the word goes 6 pixels under the lowest obstacle that it meets, with the same test. The word stays in
   the middle of the box across.

## Alternatives considered

- **Move the summary.** The place of the summary follows the arc and the ring (ADR-0133, ADR-0134); a body can be anywhere, so a
  moved summary can meet another body.
- **No word when it meets the proposal.** The person then does not see which body goes.
- **Draw the word under the proposal.** The word then hides nothing, but the person cannot read it.

## Consequences

**Good:** the summary and the controls of the proposal stay readable, and each body that goes keeps its word.

**Bad:** a word that moves far up is farther from its body; the dotted outline still shows the body.

## History

- 2026-12-18 · TASK-0576 · Accepted. Amends ADR-0218 item 3. Closes R-0102.
- 2026-12-26 · TASK-0680 · No decision changes. The affects field follows the pieces of ADR-0310.
