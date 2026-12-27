---
id: 0878
title: A named size is a wish, and the step holds the number
status: Accepted
topic: Clients, rendering
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0032']
amended-by: []
enforced-by: Design.Tests/Sizes/NamedSizeTests.cs
notes: Row B17.4, TASK-1739. Two new kinds of record. No field of an old record changes.
---

# ADR-0878 — A named size is a wish, and the step holds the number

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0032 item 2 keeps only the number of a typed sum. The person must type the same thickness in each part.
Sheet E of `plus-de-formes` gives a name to a size, and a formula to a field of a step.

## Decision

1. `NamedSizeRecord` holds a name, a formula and a kind, `length` or `number`. `SizeLinkRecord` holds a target, a field and a formula. The id of each is the id of the command that made it.
2. The geometry is the truth, and the formula is a wish. Each command records the number that it used. A replay applies the entry: it never calculates a shape from a formula, and it refuses nothing.
3. A command that sets a field with a formula must send the value of the formula, bit for bit. If not, the answer is `E-NAMEDSIZE-LINKED`. A formula with no value also refuses. A field that the step does not use now is not compared. The person changes or removes the formula first.
4. The answer "follows" compares the bits of the step with the value of the formula. Each read calculates it, and no file holds it.
5. A change of a size changes no part. The warning `W-NAMEDSIZE-NOT-FOLLOWED` names each field that does not follow now. The clients send the steps (B17.15).
6. A change of a size that takes the value away from another size or link is refused.
7. `RemoveNamedSize` has `refuse` or `keep`. `keep` writes the formula of the size, in parentheses, in each place that used it. It is refused if a value changes or a text becomes too long.
8. The links of a step go with the step, in the same change. A removed step takes no new link. One undo brings both back.
9. A formula holds the id of a size in braces, so a new name changes no formula. Two names are the same if they are equal in Form C without capitals.
10. The limits are 200 sizes, 1000 links and 32 characters for a name.

## Consequences

- An old project has no such record, so its design, its bytes and its answers stay the same.
- A program of an older version does not know the two kinds of record.
- `Design.Core/Sizes/SizeFields.cs` lists each field that takes a formula. A test asks for a reason for each other `Set` command.
- ADR-0032 stays for the pad: the pad calculates a sum and sends a number.
- Not taken: the replay calculates the shapes from the formulas. Then a new version could change an old part with no message.
- Not taken: a saved mark "follows". It could disagree with the numbers.
