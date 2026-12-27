---
id: 1748
title: The old tests whose protection is somewhere else leave
status: Done
phase: P0.554
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0884, 0885, 0886]
removed-tests: [Client.App.Tests 800, Design.Tests.Commands 90, Design.Tests.Http 116, Design.Tests.Pipeline 73]
writes:
  create:
    - tasks/TASK-1748-one-test-for-a-module.md
  modify:
    - Client.App.Tests/**
    - Client.App/*.cs
    - Client.Desktop/DesktopDocument.cs
    - Design.Api.Http/AgentFork.cs
    - Design.Core/Proposing/Proposals.Preview.cs
    - Design.Tests/**
    - Design.Tests/Governance/AdrGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/**
    - eng/count-tests.js
    - eng/quick-check/**
    - tasks/*.md
  forbid:
    - Design.Contracts/**
    - Design.Values/**
---

# TASK-1748 — The old tests whose protection is somewhere else leave
## Goal
The owner wants far fewer tests. A test leaves only when its protection is somewhere else (ADR-0884).
Out of scope: one common test of the screens of `Client.App`, which another task writes.
## Acceptance criteria
- [x] The gates, the tests of the calculations, of the replay and of the old projects are the tests of the base.
- [x] The tests of a loss of work, of an agent change, of a refusal of the bus and of a saved change stay or came back.
- [x] Code that only a removed test used is removed. The clean build has 0 warnings.
- [x] A decision whose test left says `UNENFORCED`, and the budget is the true number.
## Method
A script compared the methods with the base. The lines that only removed tests ran gave the list of what came back.
Self-review: I read the diff of the product code. It only removes members that no product code used. 28 decisions lose their test.
## Outcome
Status: Done · the commit that closes this task · v0.900
- 2026-12-27 · The tests of the lost surface of the phone came back.
- 2026-12-27 · The tests of the wiring notice, the sketch, the actions on a body and the drawing page came back, because the common test of the screens does not see a wrong result.
