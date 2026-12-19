---
id: 0273
title: A STEP reader of another vendor reads the sample files in the pipeline
status: Accepted
topic: Export, pipeline
date: 2026-12-19
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - .github/workflows/ci.yml
  - eng/step-reader/check.js
  - eng/step-reader/package.json
  - eng/step-reader/package-lock.json
  - Engine.Tests/Export/StepSampleFilesTests.cs
enforced-by: Engine.Tests/Export/StepSampleFilesTests.cs
notes: Phase P0.226, TASK-0592. On 2026-12-19 the session offered three next steps; the owner answered "a", a reader of another vendor in continuous integration, which downloads a package from outside the repository. The session took the recommended form.
---

# ADR-0273 — A STEP reader of another vendor reads the sample files in the pipeline

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The tests of ADR-0070 and of ADR-0269 to ADR-0272 read the STEP file with the reader of the tests, `StepReader`, and check its
text and its topology. Each of K6e, K6f and K6g says in "Not verified" that no program of another vendor read a file. A fault
that the reader of the tests and the writer share stays hidden. The computer of the owner has no Python (`CLAUDE.md`), and the
scripts of `eng/` are Node.js.

## Decision

1. **The reader.** Open CASCADE Technology reads the files, as the WebAssembly build of the npm package `occt-import-js`
   (LGPL-2.1). `eng/step-reader/package-lock.json` pins its version and its hash, and `npm ci` installs it. The repository holds
   no file of the package, and no program of the engine uses it.
2. **The samples.** `StepSampleFilesTests` builds eleven shapes through the commands: boxes (one hollow, one with a name),
   a cylinder, a plate with a hole, a bulge, a bite, a rounded corner, a slot with a hole, a shaft with a flat and a hole that a
   slot opens. It checks the counts of solids, faces and cylindrical faces of each file. When `STEP_SAMPLES_DIR` names a folder,
   it writes each file and `samples.json` there, with the exact volume of each shape from its curves.
3. **The check.** `eng/step-reader/check.js` reads each file. It fails when Open CASCADE does not read a file, when the count of
   solids or of faces differs from the list, when a face has no triangle, or when the signed volume of the triangles is more
   than 0.5 % from the exact volume. The step "Read the STEP files with Open CASCADE" of the job "Gate" runs it on each system.

## Alternatives considered

- **`pythonocc-core` or `cadquery-ocp` in Python.** They give the checks of `BRepCheck_Analyzer`, but they need Python, which
  the computer of the owner does not have, and a large download on each runner.
- **A reader in C#.** No free STEP reader of another vendor exists for .NET.

## Consequences

**Good:** a program of another vendor reads each kind of face that the writer makes, on each run, and the volume shows a face
on the wrong side of its loops or an arc that turns the wrong way.

**Bad:** each run downloads about 11 MB. The reader triangulates a face with its sense set the wrong way with the same volume, so
the tests of the sense stay in `StepCylinderTests`, `StepArcTests` and `StepOpenBandTests`.

## History

- 2026-12-19 · TASK-0592 · Accepted.
