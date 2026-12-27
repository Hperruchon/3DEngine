---
id: 0874
title: A part has a look, a colour and a texture, that changes no answer
status: Accepted
topic: Contracts, events, queries
date: 2026-12-27
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Look/LookTests.cs
notes: Row B18.1, TASK-1734. It adds one record, two event kinds, one command, one query and two codes. The schema of the saved file stays 1.
---

# ADR-0874 — A part has a look, a colour and a texture, that changes no answer

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Each part has the same colour in the window. The owner wants to choose the colour of a part, and `docs/design/sheets/step-couleur-liaisons.md` gives the design.
A look is information of the design, so an undo, a save and an agent must see it.

## Decision

1. **The record.** `LookRecord` has the origin of the body, a colour `#rrggbb` in small letters and a texture. Each of the two values can be null. The events are
   `look.changed` and `look.removed`. The record is only added: a project with no look keeps its bytes. No key of a result reads the record.
2. **The command.** `SetBodyLook` gives the whole look of one body. With no colour and no texture, the body loses its look. `E-LOOK-INVALID` refuses a colour
   or a texture that does not exist. The same look again is applied and changes nothing, because a group gives a look to parts of which one has it already.
3. **What the steps do.** A step of one body keeps the look. A union or an intersection keeps each value only if the two parts had the same value.
   `I-LOOK-DROPPED` names the two parts and the values that are lost. A cut keeps the look of the part that is cut. When a source is removed, or a copy
   becomes independent, the copy gets the look that it showed.
4. **The query.** `GetLooks` gives the colour and the texture that each live body shows, and their origin: `own`, `source`, `material` or `usual`. An own look
   replaces the whole look of the source. A look with a texture alone has the usual colour, not the colour of the material.

## Alternatives rejected

- A field in the body record: each body event of an old project changes.
- The first part gives its look to the union: the second part loses its colour and nobody says it.
- A refusal of the same look: the group for identical parts fails at the first part.

## Consequences

The union compares the looks and not the colours of the materials. Row B18.2 draws the colour, B18.3 gives the card, and later rows draw the texture.
