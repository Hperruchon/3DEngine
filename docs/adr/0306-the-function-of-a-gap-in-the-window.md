---
id: 0306
title: The window has the tool "Fonction" and three counts for the gaps, and the words "all correct" go away
status: Amended
topic: Window, assembly
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0229']
amended-by: ['0307']
affects:
  - Client.App/Ui/WindowUi.Fixed.cs
  - Client.App/Ui/WindowUi.Ring.cs
  - Client.App/FitChecks.cs
  - Client.App/FitCard.cs
  - Client.App/WallChecks.cs
  - Client.App/Window/CheckList.cs
  - Client.App/Window/FunctionTool.cs
  - Client.App.Tests/CommandLineTests.cs
  - Client.App.Tests/OverlapStatusTests.cs
enforced-by: Client.App.Tests/FunctionToolTests.cs
notes: Phase B1.6, TASK-0669. CheckListTests holds items 1 to 3, FitCardTests holds items 4 and 5, FunctionToolTests holds items 6 and 7, and ToolRingTests holds item 8.
---

# ADR-0306 — The window has the tool "Fonction" and three counts for the gaps, and the words "all correct" go away

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckFits` (ADR-0299, ADR-0303) says if each gap does its function. An agent only could give a function and read the answer. The window
wrote "all correct" when no step failed and no body crossed another (ADR-0229), also when a lid had no gap. Annex 4 of the plan asks for the tool
on the ring and for three counts. It leaves open how a person gives four faces, what shows during a check, and what the window does with a full ring.

## Decision

1. **The words "all correct" go away (amends ADR-0229 items 1 and 2).** With no failed feature and no overlap, the status line and the first
   row of the panel say nothing about the state. The red counts of ADR-0229 do not change.
2. **The counts.** The list says "Jeux :" and three counts of one size: good, refused, not verified. Under them it says "Autres contrôles : pas lancés".
   The good count is green only when the check ended for the present document, with one line or more and with no refused and no "not verified" line.
   A project with one body and no function has no list.
3. **The time of the check.** `CheckFits` runs off the thread of the frame, one at a time, after a change of a shape, a place or a function. While it runs,
   each count is "…". When it stops with no answer, each count is "?". After a check, the next one waits as long as the last one took, at most 5 seconds.
4. **The words.** The window decides no word. It shows the word of the check, one sentence, and its numbers. A reason that the window does not know
   says "not verified", and that the app cannot say why. What the check did not count also shows.
5. **The numbers.** A length has 0.001 mm. A refused length goes to the side of its fault, and its limit to the other side,
   so they never show as one number. "Never touch" shows the smaller side, because its minimum is for each side.
6. **The two touches.** The person touches a face of the selected part, then a face of another part, then one of eight functions. "Lock the rotation"
   and "never touch" need numbers, so they stay with the agent, and the window says it. The window sends one `AddFit`, or one `SetFit` when
   the two faces have a function. The same function again sends nothing.
7. **Four faces, and all the contacts.** A slide needs the opposite face of each part. The app shows the pair that the check found, with the width of
   each part, and the person accepts it or touches the two faces. "Poser" for all the contacts shows the first pairs, the
   number of the others and a mark on each place. One touch then sends one
   group of `AddFit`, and one Undo removes it. A contact that takes no function says why. The window colours no part from a gap: marks show the places.
8. **The ring.** With no selected face, a ring with no room loses "Fonction" right after "Ça tient ?", and the ring of a PC does not turn for it. The
   command line has it. With a selected face, "Fonction" leaves last, because the person can be at work on a gap. On the phone, a turn of the ring reaches each tool.

## Alternatives considered

- **"All correct" for the gaps too.** One green word for many checks says more than the app knows.
- **The old counts until the new check ends.** A count of an older document can say "good" for a part that moved.
- **The app takes the opposite faces with no question.** A wrong pair would give a "good" word for another gap.
- **A field for the numbers of the last two functions.** The person must then type a gap. The plan refuses this.

## Consequences

- A person sees the unknown gaps of a project at each moment. A project with parts that touch starts with "not verified".
- During the drag of a joint the counts show "…".
- A check of many holes takes some seconds. It calculates outside the lock of the session, so a command does not wait for it.

## History

- 2026-12-25 · TASK-0669 · Accepted: row B1.6. Amends ADR-0229 items 1 and 2. Shipped at v0.693.
- 2026-12-25 · TASK-0671 · ADR-0307 item 4 amends item 2: the list also holds the walls, and its title is "Contrôles :".
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
