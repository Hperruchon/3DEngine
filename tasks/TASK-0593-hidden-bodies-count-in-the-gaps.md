---
id: 0593
title: A hidden body counts in the gaps while "Hidden too" is on
status: Done
phase: P0.227
opened: 2026-12-19
depends-on: [0592]
governed-by: [0007, 0019, 0025, 0029, 0031, 0043, 0072, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0085, 0086, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0109, 0110, 0111, 0114, 0116, 0120, 0121, 0124, 0127, 0129, 0130, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0186, 0187, 0188, 0191, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0227, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0257, 0266]
writes:
  create:
    - tasks/TASK-0593-hidden-bodies-count-in-the-gaps.md
  modify:
    - tasks/TASK-0593-hidden-bodies-count-in-the-gaps.md
    - tasks/TASK-0592-a-step-reader-in-the-pipeline.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - 3DEngine.App/SessionBodies.cs
    - 3DEngine.App/SceneRenderer.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.ImageTests/DimensionKindTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0593 — A hidden body counts in the gaps while "Hidden too" is on

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding V248 (medium) of the codebase review of 2026-12-18 (b): ADR-0234 says that a hidden body counts in the openings and the
spacings while "Hidden too" is on. The window gave `BoxOf` to `DimensionOverlay.GapsOf`, and `BoxOf` gives null for a hidden
body, so a hidden body never counted. The test of R40 used a stub that gave the box of each body.

## Goal

The window gives the gaps of the selected body with each hidden body while "Hidden too" is on.

## Scope (in)

1. `SessionBodies.GapsOf` takes the box of the mesh of each live body, visible or hidden.
2. The window takes the gaps from it. A test through `SessionBodies` and a real session.

## Scope (out)

- Each other use of `BoxOf`, which must stay the box of a visible body.

## Acceptance criteria

- [x] With "Hidden too" on, the middle board of three has an opening of 40 and a spacing of 50 to the hidden low board; with it
      off, it has no gap to that board.
- [x] The injection "the gaps take BoxOf again" makes the new test fail.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.577

## Method

Mechanical: the box of each mesh, as for the union of "Hidden too".
Judgement:  the gaps go through `SessionBodies`, so that the test reads the same path as the window.
Weakest:    the test runs only where Vulkan runs (Linux in continuous integration, and the computer of the owner).
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.226 for finding V248, because the list "Next" is empty. The fix, the test, one injection and ledger
  entry v0.577. Records the green run of TASK-0592. Closed at v0.577.
- 2026-12-19: run 50492162130 of the branch (`ef46c78d`) passed on each job at attempt 1. Entry v0.578 records it; the run of
  the merge `fd4c1df9` on `main` follows in the next entry.
