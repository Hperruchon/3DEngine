---
id: 0285
title: A gate follows each value that becomes a diagnostic code back to a registered code, and the code stays a string
status: Accepted
topic: Diagnostics, governance
date: 2026-12-20
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Tests/Diagnostics/CodeFlow.cs
  - Design.Tests/Diagnostics/CodeFlowTests.cs
  - Design.Tests/Diagnostics/DiagnosticsRegistryGateTests.cs
  - Design.Tests/Governance/ConstantStrings.cs
  - eng/repo-gates/RepoGates.csproj
  - eng/repo-gates/DiscardedTasks.cs
enforced-by: Design.Tests/Diagnostics/DiagnosticsRegistryGateTests.cs
notes: Phase P0.265, TASK-0633. Finding T143 of the codebase review of 2026-12-13; the owner, 2026-12-20, answer 5 B.
---

# ADR-0285 — A gate follows each value that becomes a diagnostic code back to a registered code, and the code stays a string

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T143: the gate of the parts of a code reads constants only. A severity from an enumeration, a cast of a number to a
char, a switch on a char or an index of a string gave a code that the program builds, and the gate did not see it. The review
recommended a type for a code whose instances are the fields of the registry (Q4, option A). That changes `ErrorDetail.Code`
and `Diagnostic.Code` in `Design.Contracts` and about 430 places. On 2026-12-20 the owner chose option B: keep the string, and
add a gate that reads the compiled meaning of the code.

## Decision

1. `CodeFlow` starts at each property or field of type string whose name ends in `Code` in the Engine projects (`Code`,
   `FailedCode`, `ConsumedCode`), and at the parameter of a record that gives such a property.
2. It goes back through each value that the compiler sends there: an argument to its parameter, an assignment or an initializer
   to its member or local, a return to its method, and the branches of a conditional, a `??`, a `?.` and a switch.
3. Each value at the end of the walk must be a constant that is a registered code, or null. Any other value is a code that the
   program builds, and the gate names its file, its line and its text.
4. The gate `Each_Value_That_Becomes_A_Code_Is_A_Registered_Code` runs in `Design.Tests` and in the program `repo-gates`. It
   also fails when the walk reads fewer than 400 values, so a walk that lost its roots does not pass. The walk reads 563 values
   today.
5. `ConstantStrings` gives the semantic models of the files (`Models`). Its mark of a project in work stayed after the
   compilation of that project, so a later project that referenced it did not get it: `Design.Core` had no `Design.Contracts`
   when `Design.Api.Http` came first. The mark now goes when the compilation is complete.

## Alternatives considered

- Option A, a type for a code in `Design.Contracts`. It gives a compile error, which is stronger, but it changes the public
  shape and about 430 places. The owner chose B.
- More forms in the scanner of parts. Each review found new forms; a walk of the compiled meaning ends that series.

## Consequences

- A code from a method outside the sources, as `Replace` or `ToUpperInvariant`, is a finding, also when its result is a
  registered code. Write the field of `DiagnosticCodes`.
- A value that reaches a member named `Code` that does not hold a diagnostic code must be a registered code too. No such member
  exists today.
- Point 5 makes the other gates that read `ConstantStrings` bind more names. Each of them passes.

## History

- 2026-12-20 · TASK-0633 · Created.
