---
id: 0295
title: The calculations share one project of values, and a gate holds the names of the register
status: Accepted
topic: Calculation, process
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0058', '0288']
amended-by: []
affects:
  - Design.Values/**
  - Design.Tests/Governance/RegistryNamesGateTests.cs
enforced-by: Design.Tests/Governance/RegistryNamesGateTests.cs
notes: Phase P0.280, TASK-0655. DependencyDirectionGateTests, DeterminismCallGateTests and LowHighTests hold items 1 to 5.
---

# ADR-0295 — The calculations share one project of values, and a gate holds the names of the register

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The plan has blocks for the gaps, the strength, the motion, the electricity and the boards. In the sheets of the plan, six blocks each
had their own low and high value, their own words and their own rule for the worst word. Six copies of one rule drift, and one copy
then gives a false "good". The four lanes also write names at the same time, so one thing can get two names.

A number of a data sheet is a decimal text. Most decimal texts have no exact double. A nearest double can be above the low side of
the maker, and then a "good" stands on a number that nobody guaranteed.

## Decision

1. **The project.** `Design.Values` holds what the calculation blocks share. It references no project and no package.
2. **The references (amends ADR-0058 item 1 and ADR-0288 item 6).** `Design.Core` references `Design.Contracts`, `Design.Kernel`,
   `Design.Values` and the calculation blocks. A calculation block, also the module of our own calculation, references
   `Design.Values`. The dependency gate holds the exact list. The row that adds a block adds its name to the gate.
3. **The sides.** `LowHigh` has a low side, a typical number, a high side and a state. The true number is never outside the two sides.
   Each operation uses `+`, `-`, `*` and `/`, then moves a side one step away with `Math.BitDecrement` or `Math.BitIncrement`. These
   two functions change the bits of a double, and they give the same result on each platform. A sum that is exact does not move. A
   missing side stays missing. If a divisor can be 0 or less, the result has no side. A result has the weakest state of its inputs.
4. **The units and the texts.** `DecimalText` keeps the text as the person typed it, with its exact value. `Units` is the only place of
   a factor, and its table is closed. A change of unit is exact until one rounding at its end: down for the low side, up for the high
   side.
5. **The words.** `Verdict` has the four words of the register. `NotVerified` is its first value, so a verdict that nobody set never
   says "good". The worst line gives the word of the whole. A list with no line gives `NotVerified`.
6. **The names.** A command, a query or a diagnostic code that did not exist at the commit `d617d28f` must be in
   `docs/design/registry.md`, in backticks, outside section 17 and the lines that start with "Dropped". A row that needs another name adds it to the
   register in the same commit.

## Alternatives considered

- **The nearest double, with a tolerance in each check.** Each check then needs its own reason for its tolerance, and one check can forget it.
- **Exact fractions in `LowHigh`.** The bar laws need a square root, and a fraction grows at each step.
- **`LowHigh` gives the verdict.** The rule at an exact limit is different for a size and for a force (`registry.md`, section 11.2).
  The row that checks a limit writes the rule.

## Consequences

**Good:** one rule for the sides, one table of units and one worst word for each block.

**Bad:** a product by 1 also moves its sides by one step, so a long calculation has a range that is slightly too wide. The width can change
a "good" into "it depends" only when the margin is almost zero. A result does not say which input had which state: the rule of the
margin of 1.2 (`registry.md`, section 11.3) must read the inputs. No program uses these types on the day of this record: the list of ADR-0292 names the row
that uses each one.

**Next:** B1.2 uses the values and the words. B2.1 uses the units and the texts. The square root and the mark "stale" enter with their first use.

## History

- 2026-12-25 · TASK-0655 · Accepted during the run (ADR-0289), after the review of another agent.
