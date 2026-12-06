---
id: 0526
title: A reason with a reject
status: Done
phase: P26
opened: 2026-12-06
depends-on: [0522]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0115, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0150, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0184, 0185, 0187, 0188, 0199, 0202, 0212, 0217]
writes:
  create:
    - tasks/TASK-0526-a-reason-with-a-reject.md
    - docs/adr/0217-a-reason-with-a-reject.md
    - 3DEngine.ImageTests/RejectReasonTests.cs
  modify:
    - tasks/TASK-0526-a-reason-with-a-reject.md
    - docs/adr/0217-a-reason-with-a-reject.md
    - Engine.Api.Http/Proposals.cs
    - 3DEngine/HostedSession.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/DesktopUi.Proposal.cs
    - 3DEngine.App/Ui/DesktopUi.Command.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - Engine.Tests/Http/ProposalsEndpointTests.cs
    - Engine.Tests/Guides/AgentGuideExamplesTests.cs
    - 3DEngine.ImageTests/ProposalArcTests.cs
    - 3DEngine.ImageTests/ProposalPreviewWindowTests.cs
    - 3DEngine.ImageTests/ProposedSheetTests.cs
    - docs/guides/agent-loop.md
    - docs/adr/0092-an-agent-proposes-and-the-person-accepts.md
    - docs/adr/README.md
    - docs/roadmap.md
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
---

# TASK-0526 — A reason with a reject

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P26 of `docs/roadmap.md`. The owner answered Q2 A of R-0094 on 2026-12-05, and ADR-0214 item 3 records it: Reject opens
five reasons and "No reason", a text of at most 280 characters can go with a reason, and the closed proposal gives `answer`.
ADR-0215 item 6 puts P26 after R37. On 2026-12-06 the owner said "start P26".

## Goal

The person rejects a proposal with a reason and a text in two taps, and the agent reads both on `GET /proposals/{id}`.

## Scope (in)

1. The answer of a rejected proposal in the queue of the surface (ADR-0217 item 1).
2. The list of the six reasons after a tap on Reject (item 2).
3. The text of the reject from the command line (item 3).
4. The meaning of each reason in the guide for an agent, with a runnable example.
5. ADR-0217, the history of ADR-0092, the roadmap and the ledger.

## Scope (out)

- A text on a portrait display: it has no command line.
- The consequence on Accept (R43) and a draft for a long task (P27).

## Acceptance criteria

- [x] A reject with "Wrong value" and the text "keep 70" gives both on `GET /proposals/{id}`.
- [x] In the window a reject costs two taps: Reject, then a reason; the text comes from the command line.
- [x] A proposal that is not rejected gives `"answer": null`.
- [x] The guide gives the meaning of each reason and says that an agent ignores a value that it does not know.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner decided the reasons, the values, the limit of the text and the two taps (Q2 A of R-0094). The session chose the place
of the list, the ways that close it, the hint of the command line, the clean-up of the text, and no new diagnostic code. The
owner can change them.

## Outcome

Status: Done · commit (the merge of the branch p26-reject-reason) · v0.509

## Method

Mechanical: the queue of ADR-0092, the command line of ADR-0098 and ADR-0108, the fixed windows of the window.
Judgement:  the list under the circle of Reject; the keys go to the window while the list shows; a bad value is an exception.
Weakest:    no person tried the two taps on a touch display; the tests drive the window with no GPU.
Self-review: the session read its own staged diff (Progress); one count of the ledger was wrong and is corrected.

## Progress

- 2026-12-06: a first run of the new tests found that the list sized itself only in its second frame, so a tap in the frame
  after the tap on Reject missed its reason. The list now has a fixed size.
- 2026-12-06: four injections, each restored from its saved text, made a test fail: the queue drops the answer, the window
  gives no value for a reason, a tap on Reject rejects at once, and the command line lists commands while the list shows.
- 2026-12-06: the session read its own staged diff. The ledger first said that five tests of the arc and the page tap a reason;
  four do, and the fifth checks that a second tap on Reject closes the list. It is corrected. A key F while the list shows and
  no field has the keys still frames the view; that is not a change of this task.
- 2026-12-06: run 47669161498 of `8fab9613` passed each of its 7 jobs in attempt 1, with the comparison of the determinism
  hashes. Closed at v0.509.
