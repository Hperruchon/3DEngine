---
id: 1689
title: The wiring picture and its exports
status: Done
phase: S5.16
opened: 2026-12-26
depends-on: [1681]
governed-by: [0289, 0614, 0813, 0824]
writes:
  create:
    - tasks/TASK-1689-the-wiring-picture-and-its-exports.md
    - Client.App/**
    - Client.App.Tests/**
    - Design.Core/Queries/**
    - Design.Core/Wiring/**
    - Design.Tests/Wiring/**
  modify:
    - Design.Core/Export/**
    - docs/**
    - tasks/TASK-1689-the-wiring-picture-and-its-exports.md
    - Client.App/**
    - Client.App.Tests/**
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Wiring/**
    - Design.Tests/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Electric/Cases/**
---

# TASK-1689 — The wiring picture and its exports

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S5.16 of `docs/design/order.md`. The project gives the steps of the wiring, one step for each wire, as pictures (PDF and SVG) and as a list (CSV). A line break inside a number is corrected first.

## Scope (out)

- The colours of the insulation in the 3D scene, and the picture of a plug as it looks in reality.

## Acceptance criteria

- [x] No line of the window breaks inside a number, or between a number and its unit.
- [x] Case 35: the 16 steps in their order, the list before the first power, and the range of each voltage.
- [x] Case 18: the picture shows a connector from the side of the wire, also when its sheet gives the other side.
- [x] Two readers that see only the pictures write the given list of connections.

## Progress

- 2026-12-26: The window makes its own line breaks for a text with a number.
- 2026-12-26: `GetWiringSteps`, the notice in the window, and its files PDF, SVG and CSV.

## Outcome

Status: Done · the commit that closes this task · v0.822

## Method

- Mechanical: one table for the line breaks.
- Judge: two agents that saw only the PDF wrote the 14 connections of case 35, each with its pins, colour and length, and no disagreement.
- Pictures: the list and the steps at three sizes, and the three pages of the PDF.
- Weakest: the notice does not say how to join four wires on one pin of the card. A first reader asked for it.
- Not verified: the real phone, and a printed page.
Self-review: read the whole diff. The notice says "good" nowhere. The view from the side of the wire comes from the sheet, and an order that nobody confirmed has a warning at each step.
