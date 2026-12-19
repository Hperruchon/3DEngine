---
id: 0595
title: A skipped emulator job fails the comparison of the determinism hashes
status: Done
phase: P0.229
opened: 2026-12-19
depends-on: [0594]
governed-by: [0074, 0173, 0208]
writes:
  create:
    - tasks/TASK-0595-a-skipped-emulator-job-fails-the-run.md
    - Engine.Tests/Pipeline/CompareDeterminismTests.cs
  modify:
    - tasks/TASK-0595-a-skipped-emulator-job-fails-the-run.md
    - tasks/TASK-0594-the-self-review-gate-reads-each-named-task.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - eng/compare-determinism.js
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0595 — A skipped emulator job fails the comparison of the determinism hashes

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding T213 (medium) of the codebase review of 2026-12-18 (b): a probe put `if: ${{ false }}` on the job `android-emulator`.
The job was skipped, `eng/compare-determinism.js` gave a warning for the missing hash of the phone, and the run passed with no
proof of Android. ADR-0208 item 6 says that a missing hash of the emulator fails the run.

## Goal

A run whose emulator job was skipped is red.

## Scope (in)

1. `eng/compare-determinism.js` fails when the result of the emulator job is `skipped`.
2. A test of the script for each result of the job.

## Scope (out)

- A failed or cancelled emulator job: the run is already red, and the script still compares the three desktop runners (T152).

## Acceptance criteria

- [x] The script fails for `skipped` and for `success` with no hash of the phone, and compares three for `failure` and
      `cancelled`.
- [x] With the old script, the test for `skipped` fails.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.579

## Method

Mechanical: the result of the job that the workflow gives to the script; a test that runs the script with Node.js.
Judgement:  the script fails, and the gate of the text of the job stays as it is. Each way to skip the job or its steps
            (`if:` or `continue-on-error`) leaves no hash, and a skipped job or a passed job with no hash now fails.
Weakest:    a cancelled emulator job compares three only; the run of such a job is red, as before.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.228 for finding T213, because the list "Next" is empty. The change, four tests, one injection and
  ledger entry v0.579. Records the green run of TASK-0594. Closed at v0.579.
- 2026-12-19: run 50494472227 of the branch (`99482cb4`) failed at attempt 1 in the job of the emulator only: the program lost its
  surface, came back, and wrote no determinism hash (the pattern of V141; the change touches no code of the phone). Attempt 2
  passed on each job. Entry v0.580 records it; the run of the merge on `main` follows in the next entry.
