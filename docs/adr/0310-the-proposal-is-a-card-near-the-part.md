---
id: 0310
title: The proposal of the assistant is a card near the part, and the work goes on while it waits
status: Accepted
topic: Window
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0107', '0111', '0130', '0133', '0134', '0135', '0136', '0139', '0152', '0187', '0217']
amended-by: []
affects:
  - Client.App/PreviewTexts.cs
  - Client.App/ProposalCard.cs
  - Client.App/Window/ProposalPanel.cs
  - Client.App/Window/ProposalView.cs
enforced-by: Client.App.Tests/ProposalPanelTests.cs
notes: Phase B2.13, TASK-0680. ProposalPanelTests holds items 1 to 4, and ProposalViewTests holds item 5.
---

# ADR-0310 — The proposal of the assistant is a card near the part, and the work goes on while it waits

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The older window drew a proposal as an arc around the part. Eleven decisions placed that arc, and a docked card could still cover "Accept" (finding V254).
`docs/design/screens.md`, section 2.4, gives one amber card with "Accepter", "Refuser" and "Demander un changement".

## Decision

1. **The place.** The card is near the part on a computer, and at the bottom of a phone. The answer of the part folds, so no card covers a button. One proposal
   shows, and the others wait in a count.
2. **The answer.** One touch refuses, with no reason. "Demander un changement" asks for a reason or for words, and the assistant receives them. After the answer, one sentence says what
   changed, with "Annuler".
3. **The work.** Nothing stops while a proposal waits. The card folds to one line. After an edit by hand the preview is calculated again.
4. **The warning.** The card says a new fault, a part that goes, a joint that is lost and a contact with no answer. A result that is not calculated is never "no fault".
   "Accepter" stays usable. An order that is not possible now changes nothing, and the card says so.
5. **The view.** "Avant", "Après" and "Les deux" change the view of the parts. A folded card shows both, because its switch is not there.

## Alternatives considered

- **Keep the arc.** It has no place for a finger on a phone, and its place changed in six decisions.
- **A window that stops the work.** The person then answers to continue, and not because the proposal is good.

## Consequences

- An open list of reasons on a phone covers the part until the person answers or goes back.

## History

- 2026-12-26 · TASK-0680 · Accepted: row B2.13.
