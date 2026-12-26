---
id: 0837
title: The question about a whole part keeps its faces and forces as text, and it never says "good" by itself
status: Accepted
topic: Contracts, calculation, strength
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0814', '0832']
amended-by: []
enforced-by: Design.Tests/Mechanics/CheckStrengthTests.cs
---

# ADR-0837 — The question about a whole part keeps its faces and forces as text, and it never says "good" by itself

## Context

`StrengthCheckRecord` knows one kind, `catch`. Row S8.10 asks about one whole part: which faces hold it, which forces act, or which motion gives them.

## Decision

1. The kind `whole` is new. The record gets three optional fields: `heldFaces`, `forces` and `motionId`. An old project keeps its bytes, because an absent
   field is not written. The two lists are JSON texts with one form for each content. The reader refuses each member that it does not know, so no force is
   lost in silence. A face is held `fixed`, `slides` (it can only push) or `pin`. A list grows later with a member, and with no new field.
2. With a motion, each joint follows its order exactly. A coarse grid compares the bend of each instant, and three grids study the instant that bends most. The instants of ADR-0832
   are for the stress: a moment about the centre of mass is not the moment at a support, so they can miss the largest bend. A part that the motion holds gets its weight and
   its held faces. A part that moves gets neither. The force of a joint acts on the face of the joint. If the joint has no face, the question must give it.
3. The bend uses one material, the softest that the ranges of the sheet permit in shear and in volume. The mass is the high one of the plastic, or the
   weighed mass when that is more. The number has the error of the three grids.
4. When a phone has not enough memory, the run fails with `W-STRENGTH-MEMORY`, and the kept result stays. The PC gives "not verified" and its reason.
5. No line says "good". Nobody gives the largest permitted bend, and the highest stress has no known error before row S8.6. The method `Strength` in
   `CheckStrengthQueryHandler` is the one place for that stress. "Good" also needs the fold of a thin part and the tested list (row S8.14).

## Consequences

**Good:** the window and an agent start one run, and it writes one file. The kept result is out of date when one input changes.

**Bad:** the bend has no direction of print, so it is too large for a part that is loaded along its layers. A motor that is late or too weak is not here:
`CheckMotion` tells it. A gear or a floor in the motion has its own line, and no word can be "good".
A joint with no motor, and a force on a held face, also have their lines. Two instants that differ by less than the error of the coarse grid can change places.

**Next:** S8.11 shows the answer in the window. S8.14 gives the words.
