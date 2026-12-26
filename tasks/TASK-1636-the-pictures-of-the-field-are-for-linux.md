---
id: 1636
title: The pictures of the command field are for Linux only
status: Done
phase: P0.513
opened: 2026-12-26
depends-on: [676]
governed-by: [0025, 0288, 0290]
writes:
  create:
    - tasks/TASK-1636-the-pictures-of-the-field-are-for-linux.md
  modify:
    - Client.App.Tests/CommandFieldTests.cs
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - eng/test-floor.txt
  delete: []
  forbid:
    - Client.App/**
    - Design.Core/**
---

# TASK-1636 — The pictures of the command field are for Linux only

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The runs 51872136880 and 51873532775 of main failed on Windows and macOS. The picture test of TASK-0676 ran there with no Vulkan driver.

## Goal

The picture test runs only where the other picture tests run (ADR-0025 item 4).

## Scope (in)

- The mark of one test, and the test floor.

## Scope (out)

- Each other test. The code of the window.

## Acceptance criteria

- [x] The test has the mark `VulkanImageFact`.
- [x] The quick check passes.

## Progress

- 2026-12-26: the runs were read, and the test has its mark.

## Outcome
Status: Done · the commit that closes this task · v0.741

## Method
Mechanical: the mark, the floor.
Judgement:  one test for the two screens, because the mark has no form with data.
Weakest:    the run of main after the merge is the only proof on the other systems.
Self-review: read again. No other reviewer, because no calculation changes.
