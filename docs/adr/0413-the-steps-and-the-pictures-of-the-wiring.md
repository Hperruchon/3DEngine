---
id: 0413
title: The wiring is made one step at a time, the source last, and each plug is seen from the side of the wire
status: Accepted
topic: Queries, calculation
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Wiring/WiringStepsTests.cs
notes: Row S5.16, TASK-0832. The query gives the steps and the window gives the words. It adds no saved data.
---

# ADR-0413 — The wiring is made one step at a time, the source last, and each plug is seen from the side of the wire

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A person makes the wiring with the hands, from paper or from a phone. An error of the order or of a side of a plug can burn a part. The project knows the pins, but the sheet of a part does not always say
from which side it shows its plug.

## Decision

1. **The order.** `GetWiringSteps` gives the new addresses, then the wires of the minus, of the plus, of the signals, of the motors and of the sources. A wire that touches a battery or a supply is always in
   the last group. A wire between two parts with no role, such as a fuse and a switch, has the kind of its net.
2. **One step.** One wire is one step. A ready-made cable is one step with all its wires, and it comes with its last wire, because a person cannot plug one half of it. Each connection of the project is
   in one step, also a wrong one.
3. **The address.** A part has a step when its typed address is not the address of its maker, or when nobody knows the address of its maker. The person connects this part alone.
4. **The side.** The pins go from left to right, seen from the side of the wire. The order of a sheet that shows the mating side is turned. When the sheet does not say its side, the page says « Côté
   inconnu », and the names of the pins decide. An order that nobody confirmed gives a warning on the page.
5. **The pages.** One list of boxes, lines and texts makes the window, the PDF and the SVG, so the three show the same thing. The CSV has one line for each wire.
6. **The word.** Each page shows the word of `CheckElectric`. A refused wiring says on each page: do not connect the source. The list before the first power stands before the first wire of a source.
7. **« Fait »** is a setting of the device. The mark of the list before the first power has the key of the wiring, so another wiring asks for the measures again.

## Alternatives considered

- **One step for each wire of a cable.** Refused: a person would plug the same cable three times, and its plus would come before the signals of the other parts.
- **To suppose the mating side when the sheet is silent.** Refused: a wrong side gives a crossed cable, and nothing in the page would say it.

## Consequences

Good: two readers who did not know the project made the list of the connections again from the pictures only.

Bad: no sheet of the library says the side of its plug now, so the pages of these parts show « Côté inconnu ». The font of the PDF has the letters of Western Europe only, so another letter of a name is "?". The SVG and
the CSV keep it.

## History

- 2026-12-26 · TASK-0832 · Written.
