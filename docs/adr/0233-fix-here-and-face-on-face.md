---
id: 0233
title: Fix here and Face on face - two shortcuts of a joint on the ring of a body
status: Accepted
topic: Window, assembly
date: 2026-12-11
supersedes: []
superseded-by: []
amends: ['0212', '0228']
amended-by: []
affects:
  - Client.App/JointArm.cs
  - Client.App/FaceOnFaceArm.cs
  - Client.App/BodyActions.cs
  - Client.App/SessionScreen.cs
  - Client.App/WindowDispatch.cs
  - Client.App/Window/WindowAction.cs
  - Client.App/Ui/WindowUi.Ring.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App.Tests/RingShortcutTests.cs
  - Client.App.Tests/ProposalPanelTests.cs
  - Client.App.Tests/RingToolsTests.cs
  - Client.App/Window/PlaceControls.cs
enforced-by: Client.App.Tests/RingShortcutTests.cs
notes: R38c. Row R38 (ADR-0213 item 13; the review of the owner on the PC, items 1 and 2) gives the two shortcuts; the owner took Q1 A and Q4 A on 2026-12-11.
---

# ADR-0233 — Fix here and Face on face - two shortcuts of a joint on the ring of a body

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R38 asks for two short paths to a joint on the ring of a body. "Fix here" holds a board where it is, fixed to the body that
it rests on. "Face on face" puts a face of a board on a face of another body, so the board slides on it. Before this ADR, a
fixed joint as placed took three taps ("Joint", a face of the other body, "Fixed": ADR-0228 item 4), and the window had no
path to a `planar` joint (ADR-0231). On 2026-12-11 the owner took the recommended option of four questions for R38 with R40:
Q1 A made R38c a task of its own, and Q4 A gave the two shortcuts and their taps. ADR-0232 records the other answers.

## Decision

1. **The ring (amends ADR-0212 item 1 and ADR-0228 item 4).** The ring and the command line of a body that no joint holds get
   "Fix here" and then "Face on face" after "Joint", for a native body and for a mesh body. A ring that has no room for each
   tool loses "Face on face" first, then "Fix here", then "Joint", "Snap" and "Turn", as before. The command line keeps each
   of them. A body that a joint holds has neither.
2. **Fix here (Q4 A).** "Fix here" arms the arm of "Joint" with the kind `fixed` set. The next tap must be on one other body: a
   face of a native body, or three taps on the rim of a hole of a mesh body, as for a joint as placed. The parent connector
   sends one `AddJoint` of the kind `fixed` with the option `asPlaced` at once, with no choice of the kind. The body does not
   move. A tap on the body itself, a tap on no body and the key Escape end the arm and send nothing.
3. **Face on face (Q4 A).** "Face on face" arms two taps: a face of the selected body, then a face of one other body. A face of a
   native body is the face that `GetFaceAt` names; a side of a mesh body is the connector of the tap (mode `frame`), as "Snap"
   takes it (ADR-0212 item 4). The second tap sends one `AddJoint` of the kind `planar` with the alignment "opposite": the body
   moves onto the face and keeps its place along it and its nearest turn (ADR-0231 item 3). A first tap on another body, a
   second tap on the body itself, a part with no face name, a tap on no body and the key Escape end the arm and send nothing.
   A face that looks the same way as the face of the parent gives the refusal of `AddJoint` in the line of the document.
4. **The arms.** "Snap", "Joint", "Fix here" and "Face on face" each end the arm of the others, so one arm at most takes the
   taps. The arms are a state of the client (ADR-0007): only the `AddJoint` enters the log.

## Alternatives considered

- **Fix here with a tap on the body under the board.** The body under the board is not always the body that holds it, and a
  pick of the body under a point needs a new query. One tap on a face says the parent and its face.
- **Face on face from the selected face.** A selected face of the body would save one tap of the arm, but the person must
  select the face first, so the count of the taps is the same.
- **A mesh body without Face on face.** A mesh body takes "Snap" with the connector of a tap; the same connector gives a
  `planar` joint with no new rule.

## Consequences

**Good:** a fixed joint as placed takes two taps, and a `planar` joint has a path in the window.

**Bad:** the ring is fuller. On the phone of the owner in portrait, and on other small rings, "Face on face" and often "Fix
here" are only in the command line.

## History

- 2026-12-11 · TASK-0545 · Accepted: the answers Q1 A and Q4 A of the owner of 2026-12-11. Amends ADR-0212 item 1 and ADR-0228
  item 4.
- 2026-12-13 · TASK-0551 · The code of this decision for the actions and the armed taps of the window moves from
  `SessionScreen.cs` to `WindowDispatch.cs` (ADR-0238), and the affects field names the new file. No decision changes.
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
- 2026-12-26 · TASK-0680 · No decision changes. The affects field follows the pieces of ADR-0310.
