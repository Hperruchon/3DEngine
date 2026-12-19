---
id: 0592
title: A STEP reader of another vendor reads the sample files in the pipeline
status: Done
phase: P0.226
opened: 2026-12-19
depends-on: [0591]
governed-by: [0173, 0273]
writes:
  create:
    - tasks/TASK-0592-a-step-reader-in-the-pipeline.md
    - docs/adr/0273-a-step-reader-of-another-vendor-in-the-pipeline.md
    - Engine.Tests/Export/StepSampleFilesTests.cs
    - eng/step-reader/check.js
    - eng/step-reader/package.json
    - eng/step-reader/package-lock.json
  modify:
    - tasks/TASK-0592-a-step-reader-in-the-pipeline.md
    - tasks/TASK-0591-a-moved-vertex-has-three-faces.md
    - docs/adr/0273-a-step-reader-of-another-vendor-in-the-pipeline.md
    - docs/adr/README.md
    - docs/INDEX.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - .github/workflows/ci.yml
    - Engine.Tests/Export/StepSampleFilesTests.cs
    - eng/step-reader/check.js
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0592 — A STEP reader of another vendor reads the sample files in the pipeline

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

K6e, K6f and K6g say that no program of another vendor read a STEP file of the engine. On 2026-12-19 the owner answered "a" to
the question of the session: put such a reader in continuous integration.

## Goal

Each run of the pipeline reads a STEP file of each kind of face with Open CASCADE Technology.

## Scope (in)

1. The sample files and their list (ADR-0273 item 2).
2. The check and the step of the pipeline (items 1 and 3).

## Scope (out)

- A check of the sense of a curved face by the reader (ADR-0273, "Bad").

## Acceptance criteria

- [x] Open CASCADE reads the eleven sample files with their solids, faces and volumes (a local run with `occt-import-js`
      0.0.23).
- [x] An arc that turns the wrong way, and a circle of a wrong radius, make the check fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.576

## Method

Mechanical: the samples through the commands, and the volume of the triangles of the reader.
Judgement:  the form of the reader (Node.js, not Python) and the limit of 0.5 % (ADR-0273).
Weakest:    the reader gives the same volume for a curved face whose sense is set the wrong way; two injections of the sense
            passed the check.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.225 on the answer "a" of the owner. The samples, the check, the step of the pipeline, four
  injections, ADR-0273 and ledger entry v0.576. Records the green run of TASK-0591. Closed at v0.576.
- 2026-12-19: run 50438181729 of the branch (`31ece0ed`) passed on each job at attempt 1, with "11 of 11 files read as the list
  gives" on Windows, macOS and Linux, and run 50438920115 of the merge `7f69a9b8` on `main`. Entry v0.577 records them.
