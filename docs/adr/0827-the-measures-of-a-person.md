---
id: 0827
title: A person can measure his own parts, and the measures give the errors of his process
status: Accepted
topic: Contracts, calculation
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0613']
amended-by: []
enforced-by: Design.Tests/Making/MeasuringPieceTests.cs
notes: Row B7.9, TASK-1660. It adds one query. It adds no command, no key and no field of a saved file.
---

# ADR-0827 — A person can measure his own parts, and the measures give the errors of his process

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The table of a desktop printer has wide errors, so `CheckMaking` often says `depends` (ADR-0613). A few measures of the parts of one person say more.
`docs/design/sheets/nervures-fabrication.md`, section 7.10, gives the calculation. No answer can demand a measure.

## Decision

1. **The limits.** `MeasuredSizes` takes 5 to 20 measured lengths of one drawn size. The limits are the mean error, plus and minus k times the spread, plus and minus the error
   of the calliper. The factor k comes from the table of the section. A number of parts between two lines takes the line with fewer parts, because its factor is larger.
2. **The calliper.** Its error is 0.03 mm. This number is a choice with no source, so the person can give his own.
3. **The query.** `GetMeasuredErrors` takes the process and the lengths, and changes nothing. With no length it gives the commands that draw the measuring piece: five slots and
   seven tongues of 10 mm, in two directions. With lengths it gives the `SetDataValue` commands for `insideLow`, `insideHigh`, `outsideLow` and `outsideHigh`, with the
   state `measured`. Each limit is rounded to the outside. The person accepts the commands. Fewer than five lengths give no limit, and the answer says how many are missing.
4. **A longer part.** A part also shrinks along its length, and a size of 10 mm does not show it. Limits from parts longer than 10 mm have the condition `up to N mm`. This is the
   only condition that `CheckMaking` reads. The error of a part is between the ones of a shorter and of a longer part. So a size above 10 mm takes the widest of these limits: the ones
   with no condition, each shorter length, and each longer length to the first one with its two limits. A limit with one side only counts too.
   - Above 50 mm with no such longer length, the limits are supposed, so the word is `depends`. One measured limit is enough for this rule.
   - Joined limits have no middle that a person measured. They refuse a gap only when all of its interval is outside the range.
5. **The reasons.** `longer than the measured parts` names the case above 50 mm. `measured errors larger than the range` says that no drawn gap is good with these limits. The member
   `more` of `GetMeasuredErrors` says if more parts can give a smaller k.

## Options

1. The commands come from a query, and the limits are typed values. Selected: undo, the source text and the saved form exist already.
2. A new command that keeps each measured length. Refused: it is a new saved form, and no answer reads the lengths again.
3. A new key for the shrink of a long part. Refused: the condition of a value says it, and the sheets keep one list of keys.
4. A sign for each long part that measured limits are uncertain, with the word `good`. Refused: a check never says "good" when an unknown decides.

## Consequences

A project that has typed measured limits and a gap above 50 mm goes from `good` or `refused` to `depends`. Its saved file does not change. A long measure can make the word of a size
below 50 mm weaker: a measure near this size makes it sure again. Long measures alone give `not-verified`, because the limits of a short part are missing. The long parts need five lengths also, which is
stricter than the section. A round hole takes the limits of the slots, as in ADR-0613. The page of the window waits.
