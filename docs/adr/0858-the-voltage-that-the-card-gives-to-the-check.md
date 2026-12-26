---
id: 0858
title: The card of a motion gives the check the voltage of the sheet that is nearest to the one source
status: Accepted
topic: Clients, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Client.App.Tests/MotionCircuitTests.cs
notes: Row S6.6, TASK-1703. No contract and no saved file changes.
---

# ADR-0858 — The card of a motion gives the check the voltage of the sheet that is nearest to the one source

## Context

`CheckMotion` needs a voltage when the sheet of a motor has more than one. The card gave none, so such a motor had no word.
The agent gives the voltage itself. A person who touches « Jouer » does not.

## Decision

1. The card takes the nominal voltage of the source: `voltsNominal` of a battery, or the middle of the range of a supply.
2. It gives the voltage that each sheet has and that is nearest to this one. At the same distance, it takes the lower one.
3. It gives no voltage without exactly one source, behind a regulator, with a motor that has no component, or when the
   sheets have no common voltage. The check then says that it needs one.
4. The voltage only chooses the row of the sheet. The line of the circuit still judges the true voltage at each instant, and
   a voltage outside the rows stays "it depends" (ADR-0410).
5. « Corriger » asks the check with the same rule.

## Alternatives considered

- Ask the person. Rejected: the project already has the source, and the question needs a word of electricity.
- The highest row of the sheet. Rejected: it gives the motor more torque than the source can.
- Always the row below the source. Rejected: a battery of 3.6 V has no row below 3.7 V, and it would never get a word.

## Consequences

- The key of a result has this voltage. A kept result of a motor with one voltage keeps its key.
- A project with two sources still needs the agent.

## History

- 2026-12-26 · TASK-1703 · Written.
