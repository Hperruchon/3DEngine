---
id: 0803
title: The app finds the thin bar in a part, and it says if this bar holds
status: Accepted
topic: Calculation, strength
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Client.App/BendingCard.cs
  - Client.App/BendingChecks.cs
  - Client.App/SessionScreen.cs
  - Client.App/Ui/WindowUi.Ring.cs
  - Client.App/Window/BendingTool.cs
  - Client.App/Window/WindowAction.cs
  - Client.App/WindowDispatch.cs
  - Design.Core/Queries/CheckBending*
  - Design.Core/Queries/GetThinZones*
  - Design.Core/Queries/HeldArm.cs
  - Design.Core/Queries/SolidSlices.cs
  - Design.Core/Queries/ThinZones.cs
  - Design.Mechanics/Bars/HeldBar.cs
  - Design.Mechanics/Bars/Section.cs
enforced-by: Design.Tests/Queries/CheckBendingTests.cs
notes: Phase S4.1, TASK-1617. SectionTests holds item 2, CheckBendingTests holds items 1 to 5 and 9, HeldBarTests holds items 6 to 8, and BendingToolTests holds item 10.
---

# ADR-0803 — The app finds the thin bar in a part, and it says if this bar holds

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Rows S1.2 and S1.3 made the laws of a bar and of a catch (`Design.Mechanics/Bars/`). They get a length, a width and a thickness. A person has a
drawn part and a finger. `docs/design/sheets/resistance.md`, sections A5 to A9, says what the app must find in the part and when it must be silent.
The sheet leaves open how the app finds the bar, what holds it, and some limits. No case file has a case for S25, so the tests of this row have
their own cases.

## Decision

1. **The query.** `CheckBending` gets a body, the face that is held, a point, a direction and a force from low to high in newtons. `middle` puts the
   force in the middle of the width of the bar, because a finger does not touch this place. It gives the word of `docs/design/registry.md`, section 11.1,
   the bar that it found, the bend, the stretch of the fibres, its limit, what decides, the largest force that is still "good", and the radius that the corners need. A force with no direction or with a low side above its high
   side gives `E-CHECK-FORCE-INVALID`. The sheet also has the fields `materialId` and `ends`. They do not exist: the body has its material
   (ADR-0604), and two held ends come with S4.2.
2. **The cuts.** `SolidSlices` cuts the exact solid across the line from the held face to the force. The edges of the solid join the pieces of a cut, so
   no small error of a place opens an outline. The solid has flat facets, and a cut puts the corners of a round face around the line on the true
   circle. The area and the second moment are then within 0.01 % of the drawing. The other round faces have an axis across the line, and their facets are
   the corners of item 4.
3. **The way.** The search starts at the cut under the force, and it goes to the held face one station at a time. A station is each place where the
   solid has a vertex. So it sees each neck, hole and step, and not only 41 places. It refuses a curved bar, a bar that changes by more than 1 for
   each 6 of its length, a hole, a second piece, and a bar that another wall also holds. The middle of the bar goes to one side by at most 1 for each 12
   of its length. A part that shifts has cuts as thick as before, and its true thickness is smaller. At this limit, our calculation of a plane gives at
   most 1.19 times the stretch at 0.1 mm from a kink, and the root has 1.3. A tooth stays "not verified", as the sheet says.
4. **The held end.** The bar ends where its cut becomes two times as large within one thickness. The round corners there have one radius or two, and the
   smallest one and the largest one go to the law. A round is good only if it touches the bar and lies along the body where it ends. A corner of
   another form has no radius, and then the word is at most "depends". A side of the bar can also go straight on along the body. When the body grows on
   this side within one thickness under its top, there is a sharp corner too. Our calculation gives 1.57 times the stretch for a step 0.1 mm under the
   top of a bar of 3 mm, and 0.95 for a step of 2 mm. A wall beside the bar can make a narrow gap with a sharp tip there, and the top of the wall is
   somewhere else. Another calculation gives a larger stretch at this tip than at the step, at each depth. So the word is also at most "depends" when
   a part of a wall that faces the bar is within one thickness of the bar and within one thickness under the top. A deeper gap gives this word too,
   which is on the safe side. A face that is itself the end of the bar shows no body that holds it. Then the word is at most "depends".
5. **The body behind.** The laws of the sheet need a body two thicknesses deep. The app also needs a full block that goes one thickness past the
   bar on its two sides, or two past one side. The held face must cover the end of this block. The block between
   the bar and the held face bends less than 10 % of the bend of the bar, and this part goes into the high side. Else the answer is "not verified".
   A body that is held on one side of the bar only bends more than the law says: 0.87 to 1.04 thicknesses more in our calculation.
6. **The soft side.** The law adds one half of the thickness to the length and keeps 0.9 of the force (sheet, A5). Our calculation of a plane gives an extra
   length of 0.36 to 0.67 thicknesses for the bodies of item 5. On 1249 random parts, the true bend was 0.64 to 0.94 of the high side. None was
   above it. That program is not in the repository. `HeldBarTests` keeps the judge of the bar alone.
7. **More limits.** The sheet has no number for these, so each one is our choice on the safe side.

   | Limit | Number |
   |---|---|
   | Width of a full bar | at most one half of the length. A wider one is a plate |
   | Stretch at the root with one corner, because the other side of the bar goes straight on along the body | 1.4 times, and not 1.3. Our calculation gives 1.31 to 1.37 for a radius of half of the thickness |
   | Force beside the middle | at most 1/100 of the length. An open cut permits no such force |
   | Turn over of a tall thin bar | at most one third of the force of the formula |
   | Fold of a thin wall | stretch at most 0.3 (thickness / width)² |
   | Weight | 1.1 times the volume, with the force or against it |

8. **The word.** The order is the one of `docs/design/registry.md`, section 11: not verified, refused, depends, good. The margin is 1.2, and 1.0 for numbers that the
   person measured. When the word is "depends", one value decides: the filling, if it is not known. Then the force, the stiffness, the held end, the corner or the
   length. A filling that is not known never gives "good" to a bar thicker than 2.4 mm.
9. **The material.** The values come from the sheet of the body and from its filling (ADR-0604). The app does not know the direction of the layers,
   so the lower of the two stiffnesses is the low side. A missing side gives "not verified" with the reason `missing-value`. The sheet
   of the PLA has no number across the layers for the condition `part`. There the calculation uses 893 MPa in each direction, as
   `docs/design/registry.md`, section 12.1, says, until S8 decides it.
10. **The tool in the window.** The ring of a body and the command line have "Ça tient ?" (`BendingTool`). A person types the force on the pad, touches
    the place that it pushes, and touches the face that holds the part. The force goes straight into the touched face, without its part along the bar,
    and in the middle of the width. The answer card (ADR-0601) says what to touch next, and then the answer.
    - A change of the document or of the force asks again. The card then says "Calcul…", so no old word stays.
    - The question ends with Escape, with the button of the card, with another selection, and when the part moves.
    - The calculation runs off the thread of the frame, one at a time (`BendingChecks`). Nothing goes into the log.
    - When the answer says that a touched place is wrong, the next tap gives this place again.
    - An arrow and a line on the part show the force and the bar that the app found.
    - Each number on the card loses its last digits to the safe side. The ring drops this tool first when it has no room, and it turns on a phone.

## Alternatives considered

- **41 planes only, as the sheet says.** A hole or a notch between two planes stays hidden, and the word "good" is then false.
- **The bounding box of the arm.** It is right for the lid of box 1, and it is false for a T, a tube and a tapered bar.
- **A calculation of the whole part.** It is the row S8. It takes seconds and needs its own proof.
- **An exact second moment with fractions.** The error of a double is a million times smaller than the limit of 0.01 %.

## Consequences

**Good:** a tap on a clip gives an answer with its reason, and the shape can be any solid.

**Bad:** the answer is often "not verified". A bar with a hole, a bend, a step, a tooth or a thin base waits for the row S8. The numbers of item 7 have no measure.

**Next:** S4.2 adds the plates, the compression and two supports.

## History

- 2026-12-25 · TASK-1617 · Accepted during the run (ADR-0289), after the review of another agent.
- 2026-12-26 · TASK-0820 · No change of a decision. ADR-0407 gives the plates, the compression and the bar with two held ends of item 1, with numbers and no word.
