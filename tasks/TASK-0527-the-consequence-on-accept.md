---
id: 0527
title: The consequence on Accept
status: Done
phase: R43
opened: 2026-12-06
depends-on: [0526]
governed-by: [0007, 0019, 0025, 0027, 0029, 0030, 0032, 0034, 0043, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0089, 0091, 0092, 0093, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0109, 0110, 0111, 0113, 0114, 0115, 0116, 0117, 0119, 0120, 0123, 0124, 0125, 0127, 0129, 0130, 0131, 0133, 0134, 0135, 0136, 0137, 0138, 0139, 0140, 0141, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0186, 0187, 0188, 0199, 0202, 0212, 0217, 0218]
writes:
  create:
    - tasks/TASK-0527-the-consequence-on-accept.md
    - docs/adr/0218-the-consequence-on-accept.md
    - 3DEngine.ImageTests/AcceptConsequenceTests.cs
  modify:
    - tasks/TASK-0527-the-consequence-on-accept.md
    - docs/adr/0218-the-consequence-on-accept.md
    - 3DEngine.ImageTests/AcceptConsequenceTests.cs
    - 3DEngine.App/Ui/DesktopUi.Proposal.cs
    - 3DEngine.App/Ui/DesktopUi.Preview.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - 3DEngine.App/SceneRenderer.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - docs/guides/agent-loop.md
    - docs/adr/0092-an-agent-proposes-and-the-person-accepts.md
    - docs/adr/0136-the-arc-ends-before-the-tools-and-the-caption-wraps.md
    - docs/adr/0187-the-preview-of-a-proposal-in-the-window.md
    - docs/adr/README.md
    - docs/roadmap.md
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
---

# TASK-0527 — The consequence on Accept

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R43 of `docs/roadmap.md`. The owner answered Q3 A of R-0094 on 2026-12-05, corrected by the second check, and ADR-0214
item 4 records it: from the shown preview, Accept says the new faults, the bodies that go and the pairs not checked, and in
"Both" a body that goes has a dotted grey outline and the word "goes". ADR-0215 item 6 puts R43 after P26. On 2026-12-06 the
owner said "Start R43".

## Goal

Before the tap on Accept, the person sees what the accept breaks, what it removes and what the preview could not check.

## Scope (in)

1. The three counts from the preview, under the word Accept (ADR-0218 item 1), and the check of the longest label against
   the rule of ADR-0136.
2. The line of what the preview never checks in the header of the panel (item 2).
3. The dotted grey outline and the word "goes" of a body that goes, in "Both" (item 3).
4. The meaning of each count and what the preview never checks, in the guide for an agent.
5. ADR-0218, the history of ADR-0092, ADR-0136 and ADR-0187, the roadmap and the ledger.

## Scope (out)

- A command that removes one body alone: the engine has none, and the row does not ask for one.
- A draft for a long task (P27) and the door of an agent (P17b).

## Acceptance criteria

- [x] A proposal that removes the back panel and makes one overlap shows "Accept · 1 new fault · 1 body goes" and the outline.
- [x] While the panel says "updating", Accept shows no count.
- [x] The longest label lies on no tool of the ring and in the display, at each tested size, wherever the word alone does.
- [x] The header of the panel and the guide say what the preview never checks.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Decisions

The owner decided the three counts, their texts and their order, no count while the panel updates, the outline and the word,
and the place of what the preview never checks (Q3 A of R-0094). The session chose a line for each count under the word, the
two parts of the label, the second pass of the end of the arc, the windows as obstacles, the place of the ring from the word
alone, the text of the header, the grey and the dots, and the place of the word "goes". The owner can change them.

## Outcome

Status: Done · commit (the merge of the branch r43-accept-consequence) · v0.510

## Method

Mechanical: the preview card of ADR-0187, the edge pipelines of ADR-0109, the end rule of ADR-0136.
Judgement:  a line for each count; the end of the arc also keeps the label in the display; the word above the box.
Weakest:    no tested place reaches the right edge of the end rule; ADR-0218 records it.
Self-review: the session read its own staged diff (Progress); one comment had a broken line wrap and is corrected.

## Progress

- 2026-12-06: the row asks for a proposal that removes the back panel. The engine has no command that removes one body alone:
  a boolean consumes two bodies, and `Translate` consumes the moved body. So the acceptance test builds the preview of the
  row, and a second test reads the counts from the fork of a real `Translate`.
- 2026-12-06: a first run of the image tests found three faults of the change. At 640 by 360 the label passed the command
  line, so each window of this frame and of the last frame, except the sheet page, is now an obstacle of the end of the arc.
  At 960 by 540 a wider label moved the ring, so the place of the ring comes from the word alone. The header did not wrap
  again in a narrower panel, so it now wraps at the final width.
- 2026-12-06: the counts beside the word met the command line at 960 by 540, so a second pass puts them under the circle,
  and the label has two parts, so the box that holds both does not count as an obstacle where it is empty.
- 2026-12-06: nine injections, each restored from its saved text. Seven made a test fail: an old fault counted as new, the
  counts of a preview that is not current, a solid outline, the word "goes" in each mode, no header line, no second pass,
  and the windows not obstacles. Two passed: the end rule that tests the word alone, and the end rule with no right edge. A
  probe of 120 more places near the right edge, with and without the right edge, found no place where the word alone is
  clear and the label is not. ADR-0218 records it as a bad consequence.
- 2026-12-06: the session read its own staged diff. A comment of `GoingWords` had a broken line wrap; it is corrected. The
  windows are now obstacles of the end of the arc also with no tool on the ring, which is the intent of ADR-0218 item 1.
- 2026-12-06: run 47695518975 of `cb494764` passed each of its 7 jobs in attempt 1, with the comparison of the determinism
  hashes. Closed at v0.510.
