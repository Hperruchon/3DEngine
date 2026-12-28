---
id: 1765
title: The test of box 1 passes on each day
status: Done
phase: P0.566
opened: 2026-12-28
depends-on: []
governed-by: [0289, 0614, 0884]
writes:
  create:
    - tasks/TASK-1765-test-without-the-date.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/design/lane/order.template.md
    - docs/design/order.md
    - docs/fr/ou-on-en-est.md
    - Client.App.Tests/BoxOneByHandTests.cs
  forbid:
    - Client.App/**
    - Design.Core/**
---

# TASK-1765 — The test of box 1 passes on each day

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The test compares a made project with a kept project of 2026-12-27. The app writes the date of the day, so the test failed from the next day.

## Acceptance criteria

- [x] The comparison ignores the value of a date, and it still needs a date in the correct form.

## Outcome

Status: Done · the commit that closes this task · v0.909

## Method

Self-review: the two cases failed on 2026-12-28 before the correction and pass after it. No other test reads the date of the day.
