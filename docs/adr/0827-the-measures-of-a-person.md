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

The table of a desktop printer has wide errors, so `CheckMaking` often says `depends` (ADR-0613). Section 7.10 of `nervures-fabrication.md` calculates with a few measures.

## Decision

1. **The limits.** `MeasuredSizes` takes 5 to 20 measured lengths of one drawn size. The limits are the mean error, plus and minus k times the spread, plus and minus the error
   of the calliper. The factor k comes from the table of the section. A number of parts between two lines takes the line with fewer parts, because its factor is larger.
2. **The calliper.** Its error is 0.03 mm. This number is a choice with no source, so the person can give his own.
3. **The query.** `GetMeasuredErrors` changes nothing. With no length it gives the commands that draw the measuring piece: five slots and seven tongues of 10 mm. With lengths it
   gives the `SetDataValue` commands of the four limits, with the state `measured`, rounded to the outside. The person accepts them. A size below 10 mm is refused.
4. **A longer part.** A size of 10 mm does not show the shrink of a long part. Limits from longer parts have the condition `up to N mm`, the only one that `CheckMaking` reads.
   A size above 10 mm takes the widest of these limits, with each state: the ones with no condition, each shorter length, and each longer length to the first one with its two
   limits. The weakest state goes to the answer. When one limit is a measure, only a measured length ends the list. New limits of 10 mm take no long limit away.
   Above 50 mm with no such longer length, the word is `depends`, also with one measured limit. Joined limits refuse a gap only when all of its interval is outside the range.
5. **The reasons.** `longer than the measured parts` names the case above 50 mm. `measured errors larger than the range` says that no drawn gap is good with these limits.

## Options

1. The commands come from a query, and the limits are typed values. Selected: undo, the source text and the saved form exist already.
2. A new command that keeps each measured length, or a new key for the shrink. Refused: a new saved form that the condition of a value makes unnecessary.
3. A sign that measured limits are uncertain for a long part, with the word `good`. Refused: a check never says "good" when an unknown decides.

## Consequences

A project that has typed measured limits and a gap above 50 mm goes from `good` or `refused` to `depends`. Its saved file does not change. A long measure can make the word of a
size below 50 mm weaker: a measure near this size makes it sure again. Long measures alone give `not-verified`. A round hole takes the limits of the slots.
