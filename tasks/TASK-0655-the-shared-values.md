---
id: 0655
title: The calculations share one project of values, and a gate holds the names of the register
status: Done
phase: P0.280
opened: 2026-12-25
depends-on: [0654]
governed-by: [0004, 0244, 0264, 0275, 0289, 0290, 0291, 0292, 0294, 0295]
writes:
  create:
    - tasks/TASK-0655-the-shared-values.md
    - docs/adr/0295-the-shared-values-and-the-names-of-the-register.md
    - Design.Values/Design.Values.csproj
    - Design.Values/DecimalText.cs
    - Design.Values/LowHigh.cs
    - Design.Values/Units.cs
    - Design.Values/ValueState.cs
    - Design.Values/Verdict.cs
    - Design.Tests/Values/LowHighTests.cs
    - Design.Tests/Values/UnitsTests.cs
    - Design.Tests/Values/VerdictTests.cs
    - Design.Tests/Governance/RegistryNamesGateTests.cs
  modify:
    - 3DEngine.sln
    - CLAUDE.md
    - Design.Core/Design.Core.csproj
    - Design.Tests/Design.Tests.csproj
    - Design.Tests/Governance/BuiltAssemblyReferenceTests.cs
    - Design.Tests/Governance/DependencyDirectionGateTests.cs
    - Design.Tests/Governance/DeterminismCallGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0058-the-engine-reads-the-owned-kernel.md
    - docs/adr/0288-the-charter-in-ten-promises-and-our-own-simulation.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - docs/templates.md
    - eng/android/check-platforms.js
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Data/Cases/**
---

# TASK-0655 — The calculations share one project of values, and a gate holds the names of the register

## Context

The row P0.280 of `docs/design/order.md`. The rows B1.1 and S1.1 wait for it. `docs/design/registry.md`, sections 2, 3, 10, 11 and 18,
gives the types and the test.

## Goal

The calculation blocks have one project for a value with its two sides, the units, the decimal texts and the words of an answer.

## Scope (in)

- The project `Design.Values`: `LowHigh`, `ValueState`, `Units`, `DecimalText`, `Verdict` and `Verdicts.Worst`.
- Each list of projects that `docs/design/registry.md`, section 2, names.
- `RegistryNamesGateTests`, the amendments of ADR-0058 and ADR-0288, and the two sentences of `CLAUDE.md`.

## Scope (out)

- The library of data sheets, the sine, `FitTable`, the formulas and the fractions: other rows make them.
- The rule that compares a value with a limit, the square root and the mark "stale": they enter with their first use.
- The unit kinds of `FieldSchema.cs` (B2.1).

## Acceptance criteria

- [x] `Math.Sin` in `Design.Values` fails a test.
- [x] A command, a query or a code that is not in the register fails a test.
- [x] Each side of a result of `LowHigh` and of a change of unit is on the safe side of the exact number.
- [x] The table of units agrees with `Design.Tests/Data/Cases/units.json`.

## Progress

- 2026-12-25: the project, its tests, the gate, ADR-0295 and the documents exist. Six planted faults made their test fail: `Math.Sin`, a reference to
  a project, a command and a code that are not in the register, a side with no step, and a rounding to the wrong side.
- 2026-12-25: the review of another agent. The gate of the names reads each item of a list and leaves out the dropped names.
- 2026-12-25: the task is done.

## Outcome
Status: Done · commit 3d711147 and the commit that closes this task · v0.648

## Method
Mechanical: the lists of projects, the solution file, the table of units.
Judgement:  a side moves by one step also when a product is exact, because an exact test of a product needs more code. The table of units is one
text, because the gate of the diagnostic codes refuses the text of the watt alone. The square root, the mark "stale" and the comparison with a
limit wait for their first use.
Weakest:    the range becomes wider at each product. A long calculation can give "it depends" very near a limit. The cases of S1.2 show it.
Self-review: a fresh agent reviewed the diff, calculated the sides again with exact fractions and accepted ADR-0295. The gate of the names now
reads two handlers on one line, stops at another form, and leaves out the dropped names. The French page, the register and a comment are corrected.
The words "the calculation blocks" stay in `CLAUDE.md` and in ADR-0058, although no block exists yet: `docs/design/registry.md`, section 15.1, gives this
text, so that no later row changes it again. The list of `eng/android/check-apk.sh` changes at the first use (`registry.md`, section 2, item 8).
