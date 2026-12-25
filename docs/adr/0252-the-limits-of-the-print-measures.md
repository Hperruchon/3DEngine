---
id: 0252
title: The limits of the print measures - a wall and a gap against the value of a requirement
status: Amended
topic: Geometry, assembly, agent
date: 2026-12-18
supersedes: []
superseded-by: []
amends: ['0250']
amended-by: ['0299', '0401', '0305', '0307']
affects:
  - Design.Core/Queries/CheckWallsAndGapsQuery.cs
  - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
  - Design.Core/Queries/CheckInterferenceQuery.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Queries/WallAndGapLimitsTests.cs
enforced-by: Design.Tests/Queries/WallAndGapLimitsTests.cs
notes: Row K30b, TASK-0568. The owner ordered autonomous work on 2026-12-18; the session took the recommended option for each choice and records the options here.
---

# ADR-0252 — The limits of the print measures: a wall and a gap against the value of a requirement

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0250 (row K30a) gives the thinnest wall of each body and the smallest gap between two bodies, with the class "guaranteed
from the nominal geometry". Row K30b (G12 item 2 A of 2026-12-06) gives the pass or the fail of each measure against a limit of
a requirement of P13a (ADR-0226), with the class "depends on data" (ADR-0157 item 7).

A requirement holds a text, a value, a unit, references and a status (ADR-0226 items 1 to 4). It has no field that says which
measure it limits. A new field is a change of `Design.Contracts` and of each saved Document, and `CLAUDE.md` asks the owner for
it.

On 2026-12-18 the owner ordered autonomous work on the roadmap and no design questions. The session took the recommended option
for each choice below and records the other options.

## Decision

1. **The query names the requirement (choice C1, option A).** `CheckWallsAndGaps` takes two more parameters, each optional:
   `wallRequirementId`, the requirement whose value is the least thickness of each wall, and `gapRequirementId`, the
   requirement whose value is the least gap between two bodies. The record of a requirement does not change, so
   `Design.Contracts` and each saved Document do not change. A query without the two parameters gives the answer of ADR-0250.
2. **A valid limit.** The requirement is in the Document, its unit is `mm`, and its value is a finite length above zero. A
   requirement that the Document does not hold gives `E-REQUIREMENT-NOT-FOUND`. A requirement with another unit, with no value, or
   with a value that is not above zero gives `E-CHECK-LIMIT-INVALID`. The query checks each requirement before it reads the
   geometry. The status of the requirement does not change the check, and the query does not change the status: a query writes
   nothing (ADR-0250 item 1).
3. **The wall (choice C2, option A; amended by ADR-0305 items 1 and 2).** The check of a wall has one item for each body of the answer:
   - a body with no wall is undecided (ADR-0305 item 1);
   - a wall below the limit fails, also when the search is not complete, because that wall exists;
   - a wall at the limit or above it passes when the search is complete (ADR-0250 item 4);
   - a wall at the limit or above it is undecided when the search is not complete, because a thinner wall can exist.
4. **The gap (choice C3, option A; ADR-0299 item 1).** The check of a gap has the item of the smallest gap of ADR-0250 item 5, with its two
   bodies: below the limit it fails, else it passes. It also has one item for each pair that touches or overlaps: an overlap that the
   Document does not declare fails, and each other contact is undecided. With fewer than two bodies the check has no item and is
   undecided (ADR-0401 item 6). An excluded body has no item, unless the query names it (ADR-0401 item 7).
5. **The answer and the class.** The answer gives `limits`, the check of each named requirement, the wall first. A check gives
   the requirement, the measure (`wall` or `gap`), the limit in mm, its items, its outcome, and the class `DependsOnData`. Its
   outcome is `fail` when an item fails, else `undecided` when an item is undecided, else `pass`. Each item gives its body, the
   second body of a gap, the measure, its outcome and the mark `meshOnly` of ADR-0250 item 6. The measures keep the class
   `Guaranteed`. Each comparison uses the measure as the answer gives it, a double from an exact square and a root, so each
   platform gives the same outcome. A measure at most 0.000001 mm below the limit is at the limit (ADR-0401 item 5).

## Alternatives considered

- **C1 B: a new field of the requirement that names its measure.** The requirement then says what it limits, and the query
  finds it alone. It changes `Design.Contracts`, the command `AddRequirement` and each saved Document, so it needs the owner.
  A later row can add it; the parameters of this query can stay.
- **C1 C: the measure from the text of the requirement.** A text is for a person, and a rule on words breaks without an error.
- **C1 D: the limit only from the references of the requirement.** A reference names a body, a joint or a face, not a measure.
- **C2 B: a wall at or above the limit passes also when the search is not complete.** It is simpler, but it can pass a part
  that has a thinner wall.
- **C3 B: a contact as a gap of 0, so a gap limit fails at each contact.** Most assemblies hold parts that touch on purpose,
  so each gap check of an assembly then fails. The pair check judges a contact with its intended pairs and its joints.
- **C3 C: the limit on each pair, not only on the smallest gap.** The pair check already gives each gap. The smallest gap
  decides the outcome alone.

## Consequences

**Good:** an agent and a client get the pass or the fail of the two print measures against the values of the Document in one
query, with the class of ADR-0157 item 7. No contract and no saved Document change.

**Bad:**
- The caller must know which requirement limits which measure, because the requirement does not say it (C1 B).
- The references of a requirement do not choose the bodies. The caller gives the bodies with `bodyIds`.
- A pass on a body with `meshOnly` holds for its facets. ADR-0250 item 6 says that the wall at a hole on the facets is at most
  the depth of one facet thicker than on the circle, so a pass near the limit at a hole can be wrong by that depth.
- The query time is the time of ADR-0250: about 34 seconds on the lamp support case (finding E275).

## History

- 2026-12-18 · TASK-0568 · Accepted: the recommended option for C1 to C3, under the autonomous order of the owner of
  2026-12-18. Amends ADR-0250 items 1 and 6.
- 2026-12-25 · TASK-0660 · ADR-0299 amends item 4: two bodies in contact do not pass.
- 2026-12-25 · TASK-0807 · ADR-0401 amends items 3 to 5: no wall with a stopped search, a check that measured nothing, a length on its limit, and an
  excluded body.
- 2026-12-25 · TASK-0667 · ADR-0305 amends item 3: a body with no wall is undecided.
- 2026-12-25 · TASK-0671 · ADR-0307 item 2 amends items 1 and 2: with no name, the wall requirements of the Document give the limits.
