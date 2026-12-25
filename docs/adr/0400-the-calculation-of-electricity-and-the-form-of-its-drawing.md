---
id: 0400
title: The calculation of electricity has one module, and the wiring has no schematic
status: Accepted
topic: Calculation, electricity
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0118']
amended-by: []
affects:
  - Design.Electric/**
enforced-by: Design.Tests/Governance/DependencyDirectionGateTests.cs
notes: Phase S5.1, TASK-0802. DeterminismCallGateTests holds the operations of item 1.
---

# ADR-0400 — The calculation of electricity has one module, and the wiring has no schematic

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0288 item 11 puts the components, the wires, the battery and the circuit board in the plan. It leaves open the module of the calculation
and the form of the drawing, also if the app draws a schematic. The rows S5.2 to S5.4 of `docs/design/order.md` write the calculation, and the
rows S5.8, S5.16 and S9 draw. ADR-0288 says that this package decides.

The person builds a machine from bought parts. A wrong wire can burn a part, and the worst fault of the tool is a false "good".

## Decision

1. **The module.** `Design.Electric` holds the calculation of electricity: voltages, currents, the heat of a wire, a fuse, a battery. It gets
   numbers and gives numbers. It uses `+`, `-`, `*`, `/`, the square root and comparisons only. It knows no data sheet, no body and no text of
   the screen.
2. **Its references.** It references `Design.Values` only, and no package. `Design.Core` references it (ADR-0295 item 2). It does not
   reference `Design.Mechanics`. `Design.Core` passes the torque, the speed and the voltage of a motor between the two as numbers.
3. **The units.** V, A, ohm, W, s, m, °C, N.m and rad/s (`docs/design/registry.md`, section 10.3). The caller changes the units of a data sheet.
4. **An answer with no number.** A circuit can have no voltage that solves it, or no source, or a calculation that does not settle. The module
   then gives a state that says it, and no number. It never gives the last number of a loop as an answer. The caller cannot make "good" from such a state.
5. **The list of connections is the one truth.** A connection joins two pins. The project saves the connections. The groups of connected pins
   are calculated from them, and the project does not save the groups.
6. **The wiring of a machine has no schematic.** The person connects the components in the 3D view or in the list. The wiring picture is made
   from the list and shows the real connectors. The app has no drawing with symbols for it.
7. **The circuit board has a schematic, made from the same list (amends ADR-0118 items 1 and 7).** The view "Schéma" of the rows S9 shows the
   components of the board as symbols. A person can move a symbol, and this changes no connection. A new connection enters the list. The sheet
   of a part has no electrical schematic, as before (ADR-0162).

## Alternatives considered

- **A schematic for the wiring of a machine.** It is the custom of electronics. But a person who does not read symbols must then find the real plug
  of each symbol. A schematic also does not show a plug that is turned around. The wiring picture shows the plug.
- **The schematic as the truth, and the wires made from it.** The project then holds the same connection two times, and the two can disagree.
- **The calculation in `Design.Mechanics`.** A motor belongs to the two subjects. But a circuit has no body and no place, and each block must stay
  usable alone.
- **An outside program for circuits.** ADR-0288 item 4 refuses one in the app. Each circuit of this part has an answer by hand, so the tests need none.

## Consequences

**Good:** the PC, the phone, the command line and the assistant get the same numbers from one module. The board starts from the list that the
wiring already has.

**Bad:** a person who knows electronics finds no schematic for a machine. The module is empty on the day of this record, and no program uses it
before the query `CheckElectric` of S5.6.

**Next:** S5.2 writes the solver with the form of its input. S5.6 saves the connections. S9.1 decides the module of the board.

## History

- 2026-12-25 · TASK-0802 · Accepted during the run (ADR-0289), after the review of another agent.
