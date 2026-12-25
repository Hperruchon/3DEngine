---
id: 0303
title: The parts that overlap, touch or are near with no function
status: Amended
topic: Geometry, assembly, calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0253', '0299']
amended-by: ['0403']
affects:
  - Design.Core/Queries/CheckFitsQuery.cs
  - Design.Core/Queries/CheckFitsQueryHandler.cs
  - Design.Core/Queries/CheckInterferenceQuery.cs
  - Design.Core/Queries/CheckInterferenceQueryHandler.cs
  - Design.Core/Queries/ContactPlaces.cs
  - Design.Core/Queries/DrawnPieces.cs
  - Design.Values/FitTable.cs
  - Design.Tests/Fits/NoFunctionTests.cs
enforced-by: Design.Tests/Fits/NoFunctionTests.cs
notes: Row B1.4, TASK-0664. GapRuleTests holds item 5. Another agent reviewed it (ADR-0289).
---

# ADR-0303 — The parts that overlap, touch or are near with no function

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckFits` gives the word of each function (ADR-0299). A person can forget a function, and then no line shows it. The rule of a gap of
`CheckInterference` gave no item to two bodies that touch (ADR-0253 item 2), so a check with contacts only passed. A joint and a group say that
two bodies hold together. They do not say that the contact is correct.

## Decision

1. **Two bodies with no function (amends ADR-0299 item 7).** The answer depends on the drawn bodies. No line of them is "good".

   | The bodies | The line |
   |---|---|
   | overlap | refused, "overlap", with its volume and its box |
   | overlap, and the Document declares it (ADR-0254) | not verified, "declared overlap" |
   | overlap by at most the depth of the facets of their round faces | not verified, "round face near the other body" |
   | touch: a gap of at most 0.01 mm | in the line of the contacts (item 2) |
   | are near | not verified, "no function", with the two distances |
   | are far | no line |

   Two bodies are near up to the largest gap of H11/c11. The size is the largest side of the box of the smaller body, which has the box with
   the smaller volume. Above 500 mm the value of 500 applies, which is 1.28 mm. The limit itself is near. The depth of the facets of each body
   increases this distance, because a true round face is outside its facets.
   A body of an STL file does not say its true faces. Its depth is 1 % of the diagonal of its box, and its line is "imported STL".
   A body with a fault and a limit of the work give "not verified" too. An excluded body has no line.
2. **One line for all the contacts.** It has a list. Each contact has its two bodies, its gap, one of its points, and the text `faces`
   that `AddFit` takes with the function `rest`. The action "Poser" is one proposal with one `AddFit` for each text. No text exists
   for a contact on an edge or a point, on a round face, or on a face that two bodies have. The contact then says why, and it stays "not verified". A contact with a
   gap above 0.000001 mm also has a text. Its function `rest` then says "refused, too wide", because `rest` needs a gap of 0.
3. **Two bodies that have a function and touch in another place** are in the same list for this place. An overlap in another place has a line
   "refused" when no line of the two bodies shows it. A place is not another contact in three cases only:
   1. Its point on each body is on the two faces of a known contact: a function, or two faces that touch over an area. The limit is 0.000004 mm, and
      the depth of an overlap of this function more. A slope that starts at the edge of a known contact is the same contact when its
      nearest place is on it. This is true for this piece of the slope only. Beside a round face, each corner of the two pieces must
      also be on the known face or behind its plane, because the true surface goes farther than the nearest drawn place. The middle of
      the corners in this plane counts too.
   2. The two drawn pieces are more than 0.01 mm apart in their distance from the axis of a hole and its shaft. The distances are those of the two
      whole pieces, with the true circles. A round face on another axis gets the depth of its facets. The nearest drawn point decides nothing,
      because the true contact can be at another point of the pieces.
   3. The piece of the shaft is in the true circle of the shaft, and the piece of the hole is out of the true circle of the hole, at the
      heights where the wall of this hole goes all the way round. At another height, item 3.2 decides. The function of this hole and this shaft then gives the answer.

   The true surface of a round face that turns outward can touch where its facets do not. The search adds the depth of the facets. When it finds
   such a place, and the two bodies have a "good" line, they get one more line, "round face near the other body".
4. **A joint, a group and an intended contact change nothing here.** A function is the only record that says why two bodies touch.
5. **The rule of a gap in `CheckInterference` (amends ADR-0253 items 2 and 3).** Each pair has one item. A fault fails. Each other pair
   that touches or overlaps is undecided, also when it is intended or in a joint.
6. **The work.** The pieces of a body are read one time for all its pairs. The boxes come first, so a far pair reads nothing. An overlap uses the exact
   solids. The distance and the places use doubles. The corners of a small piece can become one point as doubles, so a piece with no area has no
   inside, and its edges give its distance. The error is then at most 0.000001 mm. A distance at a limit gives a line.

## Alternatives considered

- **A line for each contact.** Three modules of a bookcase then give 15 lines, and the useful line is lost.
- **A contact in a joint is good.** The word "good" then comes from no measurement.
- **`rest` for each contact, with no question.** The app cannot know if a contact is wanted. A lid that touches its groove is an example.
- **The exact search for the distance.** It needs 27 seconds for a plate with ten holes and ten pins in a debug build, and the search in doubles
  needs 0.3 seconds. A test compares the two.

## Consequences

**Good:** a forgotten function is visible. A whole answer "good" now says that no two bodies touch with no function, and that two bodies
that are near have one.

**Bad:** some good designs stay "not verified". An opening in the side of a hole gives a contact when the gap of the function is at most 0.01 mm on
each side. A face beside a known contact, under a round face, gives "round face near the other body". A contact on an edge or on a round face can have no function `rest`, so the answer of such a project stays "not verified". Two bodies that
have a function and are near in another place, and do not touch there, have no line. `CheckInterference` keeps the exact search of the gap,
which is slow for a plate with many holes.

## History

- 2026-12-25 · TASK-0664 · Written.
- 2026-12-25 · TASK-0811 · Amended by ADR-0403: item 5. An overlap that only the drawing of a hole can make is undecided.
