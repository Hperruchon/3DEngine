---
id: 0828
title: A sheet gives the place of a mounted plug, and two queries check its way out and the heat of a closed box
status: Accepted
topic: Contracts, calculation, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0409', '0812']
amended-by: []
enforced-by: Design.Tests/Wiring/PlugAccessTests.cs
notes: Row S5.12, TASK-1661. BoxHeatTests holds items 6 to 8. The text of a data sheet is in the saved files, so another agent reviews it (ADR-0614).
---

# ADR-0828 — The way of a plug and the air in a box

## Context

Cases 29 to 31 of `electronique` ask if a plug can leave, if it passes in a hole, and if a box stays cold enough. No sheet gave the place of a plug (ADR-0812 item 4).

## Decision

1. **Plug.** A connector of a sheet can have `plugX`, `plugY`, `plugZ` (the centre of its end at the part), `plugOut` and `plugUp` (`+x` to `-z`), `plugLength`, `plugWidth` and
   `plugHeight`, in mm, in the frame of the part. `plugHeight` is along `plugUp`. A missing member is an unknown, and the word is then "not verified".
2. **Frame.** The first form of the sheet makes the body of the part. The steps of the body give where this form is now. A body that does not start with this form, such as an
   imported one, does not show how the part is turned: "not verified".
3. **Way.** `CheckPlugAccess` moves the plug out in a straight line, over its own length. Material in the way gives "refused" with the travel. A round face is facets, so the true face is
   between two boxes, a large one and a small one: between them the word is "depends". A body with no exact shape gives "not verified". `awayBodyIds` names what a person removes first, and never the part itself.
4. **Own shape.** The block of a part can hold its seated plug, so this material counts only in front of the plug, and then the word is "depends". A round face has the margin of item 3.
5. **Hole.** The diagonal of the plug passes in a round hole, or the wires pass and the plug comes after (`wire-then-plug`). The wires are the connections at the pins of the
   connector. With fewer connections than pins, a hole that is too small for all the pins gives "depends". No wire, a wire with no sheet or more than 19 wires gives "not verified".
6. **Heat.** `CheckBoxHeat` gives the lowest and the highest air temperature from the walls and the watts, with the two ends of section 4.9 of the sheet. The high end takes the area of the
   space and not of the outside: heat that goes only straight through the walls behind the space meets more resistance than the true heat, so the air is never warmer than this end. "Good" is 54 °C at most at the high
   end. "Refused" is more than 57 °C at the low end. The air of the room is the one of the project, or 25 °C with a flag.
7. **What is a box.** Six sides at right angles. A side counts when 75 % of its rectangle is flat and half of it has an inside face. Five sides must count. The middle of the
   space has no material: all of it but 5 mm at each wall, or a quarter of a small space. The faces that look one way cover at most 115 % of the space, and
   a pocket in a wall at most 2 % of its side. Each other shape, and two bodies more than 1 mm apart, give "not verified".
8. **Open box.** With five sides, or with less than the full rectangle at one side, the box can be open and thus colder: the word is never "refused". A round edge has this effect too.

A supposed number never gives "good": the word is "depends", and the answer names it. The shape of each other electric part that has a body counts too, if it is not in `awayBodyIds`.

## Consequences

- An old project opens with the same design. A sheet with no plug keeps its hash. An app before this decision refuses a sheet with a plug.
- The space for the hand, the wires behind the plug, the jacket of a cable, a slanted wall, an opening, a lid that leaks and a narrow channel at a wall are not in the calculation. A part
  with no body is not seen. `docs/limits.md` says it.
- Section 4.9 took the outside area. A cube of 40 mm with walls of 5.8 mm and 0.62 W had 53.6 °C and "good", and it now has 81.8 °C and "depends". Case 31 keeps the old values beside the new ones.
- The heat is for PLA only. `CheckElectric` does not use this air: the agent gives it with `SetElectricConditions`.

## Alternatives

- **The place of the plug in each project.** Rejected: the maker decides it, and each project would copy it.
- **`ExactSweep` for the way.** Rejected: the straight sweep of a box is a box, and one intersection gives the travel too.

## History

- 2026-12-26 · TASK-1661 · Written during the run (ADR-0289).
- 2026-12-26 · TASK-1661 · Item 6: the area of the space replaces the outside area at the high end, because it gives fewer results "good" (ADR-0289).
