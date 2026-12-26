---
id: 0813
title: A project keeps its connections, and the check of the electricity gives a word to each line
status: Accepted
topic: Contracts, calculation
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0812']
amended-by: []
affects:
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Contracts/Wiring/ConnectionRecord.cs
  - Design.Contracts/Wiring/ElectricConditionsRecord.cs
  - Design.Contracts/Wiring/PinOrderRecord.cs
  - Design.Core/Commands/CableWires.cs
  - Design.Core/Commands/ConfirmPinOrderCommand.cs
  - Design.Core/Commands/ConfirmPinOrderCommandHandler.cs
  - Design.Core/Commands/ConnectPinsCommand.cs
  - Design.Core/Commands/ConnectPinsCommandHandler.cs
  - Design.Core/Commands/ConnectPlugsCommand.cs
  - Design.Core/Commands/ConnectPlugsCommandHandler.cs
  - Design.Core/Commands/DisconnectPinsCommand.cs
  - Design.Core/Commands/DisconnectPinsCommandHandler.cs
  - Design.Core/Commands/PinOrders.cs
  - Design.Core/Commands/RemoveComponentCommandHandler.cs
  - Design.Core/Commands/SetConnectionCommand.cs
  - Design.Core/Commands/SetConnectionCommandHandler.cs
  - Design.Core/Commands/SetElectricConditionsCommand.cs
  - Design.Core/Commands/SetElectricConditionsCommandHandler.cs
  - Design.Core/Commands/WiringResults.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/HistoryKinds/ConnectionKind.cs
  - Design.Core/HistoryKinds/ElectricConditionsKind.cs
  - Design.Core/HistoryKinds/PinOrderKind.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Queries/CheckElectricQuery.cs
  - Design.Core/Queries/CheckElectricQueryHandler.cs
  - Design.Core/Queries/GetElectricNetsQuery.cs
  - Design.Core/Queries/GetElectricNetsQueryHandler.cs
  - Design.Core/Wiring/ElectricCheck.cs
  - Design.Core/Wiring/ElectricNets.cs
  - Design.Core/Wiring/ElectricSheet.cs
  - Design.Core/Wiring/PowerIsland.cs
  - Design.Core/Wiring/PowerParts.cs
  - Design.Tests/Http/EventPayloadSchemaTests.cs
  - Design.Tests/Wiring/CheckElectricTests.cs
  - Design.Tests/Wiring/ElectricJudgeTests.cs
  - Design.Tests/Wiring/WiringCommandTests.cs
enforced-by: Design.Tests/Wiring/CheckElectricTests.cs
notes: Row S5.6, TASK-1635. It adds three records to Design.Contracts, so another agent reviews it (ADR-0289).
---

# ADR-0813 — A project keeps its connections, and the check of the electricity gives a word to each line

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A project keeps its electric parts (ADR-0812), and the calculations of a circuit exist (S5.1 to S5.4). No record says which pin joins which pin. Without it,
no program can calculate a circuit of the project.

## Decision

1. **Connection.** A `ConnectionRecord` joins two pins of two parts, or of one part. Its carrier is `wire`, `plug` or `cable`. A wire can have a
   data sheet, a length, a name and a color. An absent sheet or length is unknown, and the check says it. A plug is a direct contact, so it has no sheet and no
   length. The carrier `board` waits for the rows of the board, and it is refused now.
2. **Order of the pins.** A `PinOrderRecord` says that a person looked at the order of the pins of one connector: from the sheet of the maker, the
   marking or a meter, with a date. It is valid for the present data sheet of the part only. A new look replaces the old one. `sheet` is not sufficient for a
   JST PH plug of a battery, because two makers use two orders.
3. **Conditions.** An `ElectricConditionsRecord` holds the temperature of the air (0 to 70 °C) and the wanted time in minutes. A project has one at most. With no
   record, the check uses 25 °C and shows it. The groups of motors that are blocked together are not in the record: the check blocks each motor or none.
4. **Rules of a connection.** The two pins must exist and be different. One pair of pins has one connection, in either direction. A project has at most 60
   parts in its circuit and 200 connections. A wrong circuit is not an error: the command accepts it, and the check refuses it.
5. **Ready-made cable.** `ConnectPlugs` joins two connectors in one step, and each wire of the cable is a connection. The map of the pins comes from the links
   of the sheet, then from its text `pinMap`, then from the parameter `pinMap`. With no map the command is refused: the program does not guess it.
6. **Change and removal.** `SetConnection` gives all the values again, and an absent one becomes unknown. The name of a cable changes or removes all
   its wires. One wire of a cable cannot change or leave alone.
7. **A part that leaves.** `RemoveComponent` also removes the connections of the part and its orders of pins, and names the connections in `connectionIds`. When
   another data sheet has no longer a pin that is joined, the connection stays, and the check names it with "not-verified".
8. **Nets.** `GetElectricNets` gives the groups of pins with one voltage, the pins with no connection, the connections, the conditions and the orders of the pins.
9. **Check.** `CheckElectric` gives one line for each question: its `kind`, its subject, its word, and the numbers, the limit and the missing inputs. It
   writes nothing. The word of the project is the worst word. These rules keep a "good" true:
   - A line uses the low and the high value of each input. The wires that a missing value touches are "not-verified".
   - Each number goes into the unit of its key first. A sheet can give 420 mA or 85 %.
   - A motor whose sheet names no exact model (`reference`) keeps its circuit at "not-verified", as in ADR-0807. One name can hold several versions with other currents.
   - A part with no usable sheet, or of a kind with no model, is closed: the program does not know what is in it. Each line of its circuit is "not-verified" at best.
   - Two makers or two readers that do not agree on a value make "not-verified".
   - A connector with an order of pins that nobody confirmed is "not-verified", with its name. This is the reversed pair of ADR-0812 item 5.
     Two readers confirm it, but not when the connector has the state `unknown`, `unconfirmed` or `supposed`. A maker can print no order, or two orders.
   - A look at a ready-made cable is valid while the wires of the cable agree with the map of its present sheet. After a change, the line is "not-verified".
   - A pin with no connection has a line. A pin that the part needs is "not-verified", and another free pin is "depends". A part that
     gets no power is refused.
   - Two sources on one plus net are refused. A source above 30 V is refused.
   - A battery that needs a fuse and has none before its load is refused. With a fuse, the line `protection` is "not-verified": S5.10 compares the fuse and the
     wire in a short circuit.
   - The minus pins of one part are one pin, unless a link of the sheet names one of them. The same rule holds for the plus pins of a motor, a battery and a supply.
   - A power pin with `ampsMax` in its sheet has a line `current`, and the outputs of a part with `ampsMaxAll` have one line together. If more than one wire
     comes to a pin, the program knows only the highest possible sum, so a sum above the limit is "not-verified". The same rule holds when another output of the part has no
     `ampsMaxAll`. A power pin with no `ampsMax` has no line.
   - A signal pin has two limits: `voltsMax` and `voltsMin`. The rise of the minus lowers the signal. With a rise and no `voltsMin`, the word is "not-verified".
   - A signal net that touches a closed part is "not-verified" at best.
   - A linear regulator has a line `regulator-heat` with its heat in milliwatts. It is always "not-verified", because no sheet says yet what heat it holds.
     The heat of a switching regulator is not calculated.
   - A card whose `watts` is more than its `amps` at the lowest voltage that it gets has two values that do not agree, so it is "not-verified".
   - The sum of the currents of the signal pins of a card is not a line now. S5.10 adds it.
   - A name, a color or a body changes no word.

## Consequences

- One mistake of a wire gives a word and the names of the two pins, before the person buys or connects.
- Most projects stay at "not-verified" until a person looks at the plugs. This is the intention.
- A machine with 60 parts in chains has its words in less than one second. 59 motors that are blocked on one weak source need 5 to 7 seconds on the PC. The phone
  was not tried.
- An old project has no such record and opens with the same bytes.

## Alternatives

- **Refuse a wrong connection in the command.** Rejected: a person must be able to draw a wrong circuit and see why it is wrong.
- **Keep the nets in the project.** Rejected: the connections already give them, and two places can disagree.
- **Keep the connections when a part leaves.** Rejected: a connection to nothing has no meaning, and the answer names each one that leaves.
- **Suppose the order of the pins of a known plug.** Rejected: two makers use two orders for one plug, and a reversed battery burns the card.

## History

- 2026-12-26 · TASK-1635 · Written during the run (ADR-0289), and accepted by another agent. Its look found that nine cases gave no line or a wrong word; item 9 has their rules.
- 2026-12-26 · TASK-0824 · The first real sheets showed a false "good". Item 9 gets the rules of the unit, of the exact model and of the connector with a weak state. Another agent accepted them.
