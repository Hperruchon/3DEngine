---
id: 0218
title: The consequence on Accept - the counts of the preview under the word, what the preview never checks, and the bodies that go
status: Amended
topic: Agent, window
date: 2026-12-06
supersedes: []
superseded-by: []
amends: ['0092', '0136', '0187']
amended-by: ['0243', '0246', '0260']
affects:
  - Client.App/Window/ProposalPanel.cs
  - Client.App/Window/ProposalView.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/SceneRenderer.cs
  - Client.App/SessionScreen.cs
  - Client.App.Tests/AcceptConsequenceTests.cs
enforced-by: Client.App.Tests/AcceptConsequenceTests.cs
notes: Phase R43, TASK-0527. The owner took Q3 A of R-0094, corrected by the second check, on 2026-12-05 (ADR-0214 item 4). Items 1 to 3 hold choices of the session about the place of the counts, the text of the header and the look of a body that goes; the owner can change them.
---

# ADR-0218 — The consequence on Accept: the counts of the preview under the word, what the preview never checks, and the bodies that go

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0214 item 4 records the answer of the owner (Q3 A of R-0094, corrected by the second check): "From the shown preview: N,
the new faults; M, the bodies that go; K, the pairs in the state `limit`. Accept says "· N new faults", "· M bodies go" and
"· K not checked" for each count above 0. While the panel says "updating", Accept shows no count. In "Both" a body that goes
has a dotted grey outline and the word "goes"." The list of what the preview never checks goes in the header of the panel and
in the guide, not on Accept. Row R43 of `docs/roadmap.md` adds that the ADR amends ADR-0187 items 4 to 6 and ADR-0092 item 7,
and checks the longest label against ADR-0136. Its acceptance: "a proposal that removes the back panel and makes one overlap
shows "Accept · 1 new fault · 1 body goes" and the outline".

What exists:

- The window holds the last preview of the shown proposal as a `PreviewCard` (ADR-0187 item 3): `Current`, `Error`,
  `FailedIndex`, the bodies that the commands add, remove and change, and the pairs whose check changes (`Checks`). A
  `PairCheck` has `Fault`: true for an overlap that is not intended.
- The word Accept is right of its circle, on one line (ADR-0092 item 7). The arc ends at the first angle from 305 down to
  255 degrees where Accept and its word lie on no target of a tool of the ring (ADR-0136 item 1).
- In "Both" the scene draws the Document as it is, and the new shapes in dashed amber lines (ADR-0187 items 4 and 5).
- The engine has no command that removes one body alone. A boolean consumes its two bodies and makes a new one, and
  `Translate` consumes the moved body and makes a new one. So a moved body counts in `bodies.removed`.

## Decision

1. **The counts under the word Accept (amends ADR-0092 item 7 and ADR-0136 item 1).**
   - N counts the pairs of `Checks` whose check after the commands has `Fault` true and whose check before has not. M counts
     the bodies of `bodies.removed`. K counts the pairs of `Checks` whose state after the commands is `limit`. The preview
     lists only the pairs whose state changes, so a pair that stays in `limit` does not count.
   - The label of Accept is the word "Accept", then one line under it for each count above 0, in the order "· N new faults",
     "· M bodies go" and "· K not checked", with "· 1 new fault" and "· 1 body goes" for one. The lines have the amber of the
     word. A tap on a line of a count accepts, as a tap on the word does.
   - No count shows with no preview of the shown proposal, while the preview is not current (the panel says "updating"),
     for a failed preview, and for a preview that stops at a command, because the accept then applies nothing.
   - A count is a line of its own, so the label is as wide as its widest line, "· 12 not checked" for two digits, and not
     as wide as the whole text on one line. The label has two parts, the box of the word and the box of the lines of the
     counts. Each part is a target of Accept, and the rule of ADR-0136 item 1 tests each part.
   - The rule also ends the arc earlier when a part passes the right edge of the safe area less 16 pixels. Each window of
     this frame and of the last frame is an obstacle too, because a window takes the tap. The window of the sheet page is
     not an obstacle, because it lies under the arc (ADR-0177 item 5).
   - A first pass puts the lines of the counts under the word. When no angle from 305 down to 255 degrees agrees, a second
     pass puts them under the circle, from the left edge of the circle, or further left so that they end at the right edge.
     With no angle in the two passes, the arc ends at 305 degrees with the counts under the word.
   - The place of the ring still comes from the word alone. When a preview arrives, the ring does not move.
2. **What the preview never checks (amends ADR-0187 item 6).** Under the title of the panel, the line "Never checked:
   strength, supports, the order of assembly" is in the colour of a disabled text. It wraps at its spaces to the width of
   the panel. When the panel gets narrower beside a tool of the ring, the line wraps again at the new width, and the panel
   grows up by each added line. The guide for an agent says the same and gives the meaning of each count.
3. **A body that goes (amends ADR-0187 items 4 and 5).** In the mode "Both" each body of `bodies.removed` keeps its fill,
   and its edges are a dotted grey line (#99999e, dots of 2 pixels, a half width of 1 pixel) in the place of the light
   line of a body: first the hidden pipeline at alpha 0.45, then the visible pipeline at alpha 1. The selected body keeps
   the colour of the selection. The word "goes", in the colour of a disabled text on a plate of the colour of the windows,
   is 6 pixels above the middle of the top edge of the box of the body on the screen, so it does not hide the outline. The
   host gives that place before each frame, from the corners of the box in front of the eye. "Before", "After" and the
   sheet page show no outline and no word. ADR-0260 item 1 amends this item: since TASK-0576 a word that meets a text or a
   control of the proposal moves up past it.
4. **No change of the contract.** No change of `Design.Contracts`, of the surface, of the log, of a query or of an event
   kind, and no new diagnostic code. The counts and the outline are presentation (ADR-0007).

## Alternatives considered

- **The whole label on one line, "Accept · 1 new fault · 1 body goes".** The text of the owner reads so. With three counts of
  two digits the line is about three times as wide as the widest count line. Near the right edge of the display it has no
  angle that keeps it in the display. Rejected; the text of the label for a test still joins the lines with spaces.
- **The counts in the lines of the proposal inside the ring.** They are then far from Accept, and the person can accept
  without reading them. Rejected.
- **The removed body in dashed amber lines.** Amber is the colour of the new shapes, so the person cannot tell what comes
  from what goes. Rejected.

## Consequences

**Good:** the person sees on Accept what the accept breaks and removes, and which pairs the preview could not check, before
the tap. The counts come from the same preview as the panel and the answer for an agent. A moved body shows as a body that
goes and a new shape, which is what the Document records.

**Bad:**

- A move with `Translate` says "· 1 body goes", also when the person sees the same part in a new place. The guide says why.
- The label is up to four lines high. The test checks 341 places (11 landscape sizes, 30 places of the ring of a body and
  the ring of the part): where the word alone lies on no tool and in the display, the label does too. Seven of nine
  injections fail a test. Two pass: the rule that tests the word alone, and the rule with no right edge. At the tested places
  the second pass and the windows keep the counts off each tool and in the display before the right edge acts, and 120
  more places near the right edge gave the same result. The right edge stays as a guard; no test reaches it.
- As the word before, the label can lie on a chip of a value of the selected body, and a tap there goes to the chip.
- The word "goes" draws on the scene behind each window, so a window can hide it.

## History

- 2026-12-06 · TASK-0527 · Accepted with the answer of the owner of 2026-12-05 (Q3 A of R-0094, ADR-0214 item 4). Shipped at
  v0.510.
- 2026-12-15 · TASK-0556 · ADR-0243 amends item 1: the word of Accept on the card of a question is "Yes, this one", with no
  count of the preview, because a question applies nothing.
- 2026-12-16 · TASK-0559 · ADR-0246 item 6 amends item 1: the label of Accept adds "· N become unresolved" after the count of
  the bodies that go.
- 2026-12-18 · TASK-0576 · ADR-0260 item 1 amends item 3: the word "goes" moves up past each text and control of the proposal.
- 2026-12-26 · TASK-0680 · No decision changes. The affects field follows the pieces of ADR-0310.
