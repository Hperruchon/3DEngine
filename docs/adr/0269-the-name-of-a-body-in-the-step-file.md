---
id: 0269
title: The solid of a body in the STEP file has the name of the body
status: Accepted
topic: Export
date: 2026-12-18
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Engine.Core/Export/StepExport.cs
  - Engine.Tests/Export/StepExportTests.cs
enforced-by: Engine.Tests/Export/StepExportTests.cs
notes: Row K6d, TASK-0586. ADR-0070 item 6 keeps the name and the colour of a body in the file for a later slice of K6. The review of 2026-12-18 (b) recommends the name first. The session took the recommended option under the autonomous order of the owner of 2026-12-18.
---

# ADR-0269 — The solid of a body in the STEP file has the name of the body

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0070 writes each live body as a `MANIFOLD_SOLID_BREP` or a `BREP_WITH_VOIDS` whose name is the identifier of the body. A
program that reads the file shows a list of identifiers, not the names that the person gave ("Shelf", "Left side"). ADR-0070
item 6 keeps the name and the colour of a body for a later slice. A body has a name in the Document (`BodyRecord.Name`) and no
colour, so a colour needs a change of `Engine.Contracts` first. A body can have a name with any character, and the file is
ASCII (ISO 10303-21).

## Decision

1. **The name.** The solid of a body with a name has that name. The solid of a body with no name, or with an empty name, keeps
   the identifier of its body, so the file of a document with no names has the same bytes as before this ADR, and the hash
   of ADR-0070 item 1 does not change. The product of the file keeps the name `document`.
2. **The text.** A name is a string of ISO 10303-21 in ASCII (`StepExport.Text`). A printable ASCII character stays. An
   apostrophe and a reverse solidus are doubled. Each run of other characters is one directive `\X2\` with four hexadecimal
   digits for each character of the basic plane, or `\X4\` with eight digits for each code point above it, and `\X0\` ends
   the run. The text uses no culture and no transcendental function, so it is the same on each platform.

## Alternatives considered

- **The name and the identifier together, for example `Shelf {id}`.** It keeps the link to the Document, but a reader shows a
  long name. A person reads the name; an agent reads the Document.
- **A product for each body.** It gives an assembly of parts in the reader, with a name for each part. It changes the
  structure of each file and needs a placement for each product. It is a larger change for a later row.
- **A name in UTF-8 with no directive.** The standard of the file is ASCII, so a strict reader refuses it.

## Consequences

**Good:** a reader shows the names of the person. A file with no names does not change.

**Bad:** two bodies with the same name give two solids with the same name; the standard permits it.

## History

- 2026-12-18 · TASK-0586 · Accepted.
