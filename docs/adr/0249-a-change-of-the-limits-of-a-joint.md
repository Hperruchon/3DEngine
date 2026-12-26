---
id: 0249
title: A change of the limits of a joint keeps the joint, its identifier and its value
status: Accepted
topic: Contracts, assembly, agent
date: 2026-12-17
supersedes: []
superseded-by: []
amends: ['0185', '0187', '0193']
amended-by: []
affects:
  - Design.Core/Commands/SetJointLimitsCommand.cs
  - Design.Core/Commands/SetJointLimitsCommandHandler.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Preview/PreviewDifferences.cs
  - Design.Core/Preview/DocumentFork.cs
  - Design.Core/Proposing/Proposals.Preview.cs
  - Design.Core/Proposing/PreviewContent.cs
  - Client.Desktop/HostedSession.cs
  - Client.App/ProposalPreview.cs
  - Client.App/Window/ProposalView.cs
  - Design.Tests/Commands/JointLimitsTests.cs
  - Design.Tests/Http/ProposalAcceptTests.cs
  - Design.Tests/Persistence/DocumentFileTests.cs
  - Client.App.Tests/ProposalPreviewWindowTests.cs
  - Client.App/QueueDesk.cs
enforced-by: Design.Tests/Commands/JointLimitsTests.cs
notes: Phase K31, TASK-0564. The owner took the recommended option for each of the four questions on 2026-12-17.
---

# ADR-0249 — A change of the limits of a joint keeps the joint, its identifier and its value

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0193 item 5 gives a pivot and a slider optional limits, and item 6 gives three commands: `AddJoint`, `SetJointValue` and
`RemoveJoint`. No command changes the limits of a joint. In R37 (ADR-0216 item 5) the agent gave the twelve joints of the
SIXpack the limits of the walk. It removed each joint and added it again with the same connectors, the same value and the
limits. Each joint got a new identifier, and the change took 24 commands in two proposals, because a proposal holds at most 16
commands (ADR-0214 item 5). A client that kept the identifier of a joint lost it, and the person read 24 changes for one intent.

A change of the limits moves no body. The preview of a proposal (ADR-0185 items 4 and 8 to 10) shows the bodies, the sketches,
the measures and the checks only, so a proposal that changes limits only shows "No body changes" in the window (ADR-0187
item 6).

On 2026-12-17 the owner answered four questions and took the recommended option for each (Q1 to Q4 below).

## Decision

1. **The command (Q1 A).** `SetJointLimits` takes `jointId` and the limits with the fields and the checks of `AddJoint` (ADR-0193
   item 5): `lowerCos`, `lowerSin`, `upperCos` and `upperSin` for a pivot, all four; `lowerDistance` and `upperDistance` for a
   slider, both, and the lower not above the upper. `none: true` removes the limits. A command with limits and `none`, or with
   neither, is refused with `E-JOINT-INVALID`, so a field that a client forgot does not remove the limits. The log holds the
   numbers and no angle (`CLAUDE.md`, determinism rule 2).
2. **The joints that it takes (Q3 A).** A pivot or a slider, tight or loose, also a joint as placed (ADR-0228). A fixed joint and a
   planar joint have no limits (ADR-0193 item 5, ADR-0231 item 4), so the command refuses them with `E-JOINT-INVALID`. Limits
   equal to the limits of the joint change nothing and are refused with `E-JOINT-INVALID`, as `SetJointState` refuses the state
   that the joint has (ADR-0194 item 2). The records compare the numbers, so the limits (2, 0) and (1, 0) of a pivot are not
   equal.
3. **The value (Q2 A).** The joint keeps its identifier, its connectors, its state and its value. A value outside the new limits
   is refused with `E-JOINT-LIMIT`, and nothing changes; the check is the exact check of ADR-0193 item 5. The value of a loose
   joint counts, because the state "tight" places the child at it again. An agent that needs a value outside sends
   `SetJointValue` first. No body moves, so the step changes the record of the joint only, and the commit emits
   `joint.changed` with the whole record (ADR-0193 item 6) and no body event. `Undo` and `Redo` give the limits before and after.
4. **The preview (Q4 A, amends ADR-0185 item 4 and ADR-0187 item 6).** The preview of a proposal gives `limits`: each joint of
   the Document before and after the commands whose limits change, with its kind, its child, and the limits before and after
   (null for no limits), in the order of the joint identifiers. A joint that the commands add or remove is not in the list. An
   accept compares the list as a part of the result that the person saw (ADR-0188 item 6). The panel of the window gives one
   amber line for each joint, "Joint" and the name of its child with the new limits, in degrees for a pivot and in the unit
   of the Document for a slider, and under it a quiet line with the limits before, for example "Joint Hip 1: -40° to 40°" and
   "was none". The window has no editor of the limits; a later row can add one.

## Alternatives considered

- **The limits on `SetJointValue` (Q1).** One command for the value and the limits, but an existing command gets a second job.
- **No fields remove the limits (Q1).** Shorter, but a command with a forgotten field removes the limits with no word.
- **A clamp of the value (Q2).** One command, but a command of the limits then moves bodies, and a clamp of a pivot is a turn
  that the person did not ask for.
- **A value outside the limits stays (Q2).** The record then breaks its own rule, and each reader of the limits must allow it.
- **The same limits apply (Q3).** A step in the log that changes nothing, which `Undo` then takes back with no visible change.
- **An editor in the window, or no preview line (Q4).** An editor is a larger task; no line makes the person accept a change
  that the preview does not show.

## Consequences

**Good:** the agent changes the limits of the twelve joints of the SIXpack with twelve commands in one proposal, and each joint
keeps its identifier. The preview names each joint whose limits change, so the person sees what they accept. The command reuses
the checks of `AddJoint`, so a limit has one rule.

**Bad:**
- `GET /proposals/{id}/preview` has one more member, `limits`. A client that reads each member by name must read it too.
- The limits before in the window are on a second line, so a change of limits takes two lines of the panel.
- The SIXpack scenario of ADR-0216 item 5 still removes and adds each joint: it runs only with the files of the owner, and this
  task did not run it.

## History

- 2026-12-17 · TASK-0564 · Accepted: the answers of the owner, the recommended option for Q1 to Q4. Amends ADR-0193 item 6, and
  ADR-0185 item 4 and ADR-0187 item 6 for the preview.
- 2026-12-18 · TASK-0567 · No decision changes. ADR-0251 moves the queue of the proposals to `Design.Core/Proposing/` and the
  parts of the desk that read it to `Client.App/QueueDesk.cs`, and the affects field names the new files.
- 2026-12-26 · TASK-0680 · No decision changes. The affects field follows the pieces of ADR-0310.
