---
id: 0246
title: The removal of a body, and its dependants as unresolved references
status: Amended
topic: Feature graph, window, agent
date: 2026-12-16
supersedes: []
superseded-by: []
amends: ['0054', '0122', '0131', '0187', '0218']
amended-by: ['0247']
affects:
  - Design.Core/Commands/RemoveBodyCommand.cs
  - Design.Core/Commands/RemoveBodyCommandHandler.cs
  - Design.Core/Features/Dependants.cs
  - Design.Core/Features/FeatureList.cs
  - Design.Core/Features/Regeneration.cs
  - Design.Core/Sketch/DatumResolver.cs
  - Design.Core/Queries/GetBodyDependantsQuery.cs
  - Design.Core/Queries/GetBodyDependantsQueryHandler.cs
  - Design.Core/Preview/DocumentFork.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Proposing/Proposals.Preview.cs
  - Design.Core/Proposing/PreviewContent.cs
  - Client.Desktop/HostedSession.cs
  - Client.App/BodyActions.cs
  - Client.App/DependantTexts.cs
  - Client.App/SessionScreen.cs
  - Client.App/ProposalPreview.cs
  - Client.App/WindowDispatch.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App/Ui/WindowUi.Panel.cs
  - Client.App/Window/ProposalView.cs
  - Client.App/Window/ProposalPanel.cs
  - Client.App/Ui/WindowUi.Ring.cs
  - Client.App/Window/WindowAction.cs
  - Design.Tests/Commands/RemoveBodyTests.cs
  - Design.Tests/Http/ProposalAcceptTests.cs
  - Client.App.Tests/WindowDispatchTests.cs
  - Client.App.Tests/RingToolsTests.cs
  - Client.App.Tests/DimensionOverlayTests.cs
  - Client.App.Tests/AcceptConsequenceTests.cs
  - Client.App/QueueDesk.cs
  - Client.App/Window/RemoveCard.cs
  - Client.App.Tests/RemoveCardTests.cs
enforced-by: Design.Tests/Commands/RemoveBodyTests.cs
notes: P25. The owner answered four questions on 2026-12-15, each with the recommended option, and the place of "Remove" on a small ring on 2026-12-16.
---

# ADR-0246 — The removal of a body, and its dependants as unresolved references

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P25 comes from item 2 of the review of the owner on the PC (`e4ded768:docs/proposals/2026-12-04-owner-review-pc.md`) and G8 A of
2026-12-06 (ADR-0213). Until this record no command removed a body. Hide (`SetBodyVisibility`) keeps the body in each check, and
an agent that wants to remove the back panel of the shelf had no command for it. The acceptance of the row: "a proposal removes
the back panel of the shelf, and the preview names the joints and the dimensions that become unresolved". Row R45, the shelf
with the person and the agent, needs this row.

On 2026-12-15 the owner said "Start R45", chose "P25 first, then R45", and answered four questions, each with the recommended
option:

- **Model.** "A consumer with no output": `RemoveBody` consumes the live body, as a `Union` consumes its operands, and makes no
  body. The history stays, and an undo gives the body back.
- **Dependants.** "All, datums frozen": the dependants are the joints, the groups, the requirements, the dimensions of a sheet
  of its values, the datums on its faces and the sketches on those datums or with a reference to it. A datum keeps its last
  frame with an unresolved state. A body built on it keeps its solid until an edit needs the datum.
- **Window.** "Card if dependants": "Remove" is on the ring of a selected body after "Hide". With dependants, a card lists them
  with "Remove" and "Cancel"; with none, the body goes at once.
- **Resolve.** "Card + tree": the card also has "Remove with its joints", one step that removes the joints and the body. The
  other dependants become unresolved and show in the tree with their state.

On 2026-12-16 the session found that a ring of a phone or of a small window has no room for one more segment. The owner asked
why the ring does not turn, and then chose "Dimensions now + ring task": on a small ring "Dimensions" makes room for "Remove",
and the new row R50 makes a ring that turns.

## Decision

1. **The command (Model).** `RemoveBody { bodyId: guid }`, schema version 1. Its output is `bodyId`. The command consumes the
   live body: `FeatureList.Operands` gives the body for `RemoveBody`, so the bus checks the consumed bodies as for each other
   consumer (ADR-0021), and the body has the state `consumed` in `GetFeatures` with the removal as its consumer. A removal is
   not a row of `GetFeatures` (amends ADR-0054 item 3). The command records an identifier and no solid. An undo and a redo are
   the swap of records of each command (ADR-0031).
2. **The refusal.** A body that is not live gives `E-GEOM-BODY-NOT-FOUND`: an unknown identifier, a body that a later command
   consumed, and a body that a removal removed. No new code.
3. **The dependants and the query.** The chain of a body is the body and, for each step that made it, the bodies that the step
   consumed. `Dependants.Of` gives the dependants of a body in this order of kinds, and in each kind in the order of the log:
   - `joint`: a joint whose parent or child is a body of the chain;
   - `group`: a group with a member in the chain (a group records its members by the first body of a chain, ADR-0235);
   - `requirement`: a requirement that references a body of the chain or a joint of the first list;
   - `datum`: a datum whose reference names a feature of the chain;
   - `sketch`: a sketch on a datum of the list above, or with a reference to a feature of the chain;
   - `sheetDimension`: a dimension of a sheet whose source is the distance of an extrude of the chain, or a constraint of the
     profile of such an extrude or of a sketch of the list above.
   Each entry gives the kind, the identifier, the name (the kind of a joint, because a joint has no name; the name of a
   group, a datum or a sketch; the text of a requirement; none for a dimension), the body, and the sheet of a dimension. The query `GetBodyDependants { bodyId?: guid }`
   gives `dependants`. With a body, the body must be live or removed by a removal in effect; another identifier gives
   `E-GEOM-BODY-NOT-FOUND`. With no body, the query gives the dependants of each body that a removal in effect removed: the
   unresolved references of the Document. The query reads the Document only.
4. **The unresolved state (Dependants).** A joint, a group and a requirement read the bodies that are live, so they need no new
   record: a joint whose end is not live places nothing (ADR-0193), and a group gives no live body for the member. A datum on a
   face of the chain keeps its last plane and gets the fault `W-DATUM-REFERENCE-FAILED`; a reference of a sketch to an edge or
   a vertex of the chain keeps its last points and gets `W-SKETCH-REFERENCE-FAILED`. The command gives the warning of each new
   fault, with the text of ADR-0051 item 6 and ADR-0052 item 8 and the reason "the body that holds the feature is removed".
   `DatumResolver` gives the same reason at each later rebuild, so the fault stays and gives no new warning, and a new datum on
   a removed face is refused with `E-DATUM-REFERENCE-INVALID`. A body built on the datum keeps its solid until an edit needs
   the datum.
5. **The rebuild and the undo.** The regeneration of ADR-0055 stops at a removed body: the body has no solid to rebuild, and
   its removal is not a fault (`Regeneration.End`). So an edit of a size or of a distance of a removed chain changes the record
   and builds no solid. An undo of the removal gives the body and its solid back, and the next resolution clears each fault.
6. **The preview (amends ADR-0187 item 6 and ADR-0218 item 1).** `DocumentFork` reads the dependants of each body that a
   removal of the commands removed, from the fork after the commands. The preview of a proposal gains the field `dependants`,
   an array of the entries of item 3, null for a failed preview. The comparison of two previews at an accept compares it. In
   the window the panel of the preview lists them in amber under "These become unresolved:", at most `PreviewRows` lines, and
   the label of Accept adds "· N become unresolved" after the count of the bodies that go.
7. **Saved files.** No field of an existing command changes. A file with a removal does not open in an engine before v0.543.
8. **The window (Window, Resolve).** "Remove" is on the ring of a selected body after "Hide", with the icon of a bin, and in the
   command line. A tap reads the dependants of the body. With none, the body goes at once. With dependants, the card of the
   removal opens in the place of the card "Status" (ADR-0240 item 5): "Remove {name}?", "These become unresolved:", one line
   for each dependant (at most eight, then "and n more"), and the buttons "Remove", "Remove with its joints" and "Cancel".
   "Remove with its joints" shows when a joint of the list goes with it: each joint that no group made (a joint of a group goes
   with its group, ADR-0235 item 6). It sends the `RemoveJoint` of each such joint and the `RemoveBody` as one group of
   commands, so one undo reverses the step (ADR-0188 item 5). A change of the selection closes the card.
   **A small ring (amends ADR-0122 item 1 and ADR-0131 item 1).** The ring takes "Remove" after the rules that make it
   smaller. When the ring with "Remove" keeps its inner radius and its segments stay in `RingSpan`, "Remove" is one segment
   more. Else "Remove" takes the place of "Dimensions", whose toggle the command line and the net of the views keep. A ring
   with no "Dimensions" gets no "Remove"; the command line keeps it. So each ring keeps the count and the layout that it had
   before this record. On a phone the ring of a box is "Move", "Hide", "Remove" and "Focus".
9. **The tree (Resolve).** The structure view lists the unresolved dependants under the rows of the bodies, under the title
   "Unresolved", each in the colour of a failed state. A joint that no group made, a group, a requirement and a dimension get
   "Remove", which sends `RemoveJoint`, `RemoveGroup`, `RemoveRequirement` or `RemoveSheetDimension`. A datum and a sketch get
   no button, because no command removes them; they keep their last place. The window reads the list again off the frame when
   the count of the log changes, as it reads the marks of the constraints.
10. **Determinism.** The command records an identifier. The dependants come from the log in its order. Nothing that writes to
    the log calls a transcendental function.
11. **The codes.** No new code. `E-GEOM-BODY-NOT-FOUND`, `W-DATUM-REFERENCE-FAILED` and `W-SKETCH-REFERENCE-FAILED` get a
    line "Since TASK-0559 also" in `docs/diagnostics.md`.
12. **The exception to the rule of a new command.** `CLAUDE.md` says that a new command changes no file outside
    `Design.Core/Commands/` and `Design.Core/Hosting/HandlerCatalog.cs` (ADR-0016). A consumer with no output also changes the
    readers of the consumers: `FeatureList`, `DatumResolver`, `Regeneration` and `DocumentFork`. ADR-0076 item 6 and ADR-0245
    item 4 give the same kind of exception. No host names the command, and `DispatchSurfaceGateTests` does not change.

## Consequences

- An agent removes the back panel of the shelf in a proposal, and the preview names the two joints and the dimension that
  become unresolved before the Accept. A person removes a body from the ring or the command line, and an undo gives it back.
- A datum and a sketch on a removed body stay unresolved until an undo, or until the person removes what uses them. No command
  removes a datum or a sketch yet.
- A ring with no room for one more segment has no "Dimensions": the ring of a phone, and the ring of an extrude on each
  display that the tests use. The net of the views and the command line keep the toggle. Row R50 makes a ring that turns,
  which gives room to each tool.

## Alternatives considered

- **A flag "removed" on the record of the body.** Simple, but each reader of the live bodies must learn it; a consumer uses the
  rules that exist.
- **A refusal while a body has dependants.** Safe, but an agent then needs many commands before the removal, and the preview
  cannot show what becomes unresolved.
- **"Remove" leaves a small ring first.** It keeps "Dimensions", but a phone then has no "Remove" on the ring. The owner chose
  that "Dimensions" makes room.
- **A ring that turns now.** It gives room to each tool, but it changes each ring and about 40 tests; row R50 gives it.

## History

- 2026-12-16 · TASK-0559 · Accepted with the four answers of the owner of 2026-12-15 and the answer of 2026-12-16 on a small
  ring. Amends ADR-0054 item 3, ADR-0122 item 1, ADR-0131 item 1, ADR-0187 item 6 and ADR-0218 item 1.
- 2026-12-16 · TASK-0560 · ADR-0247 item 2 amends item 3: a joint entry also names the live body at its other end, so the window
  writes "Joint fixed with Bas".
- 2026-12-17 · TASK-0561 · No decision changes. The window now gives the group of "Remove with its joints" to the texts of
  its steps, so its label of Undo counts the group as one step, as item 8 says. The run of R45 of 2026-12-17 found the error.
- 2026-12-18 · TASK-0567 · No decision changes. ADR-0251 moves the queue of the proposals to `Design.Core/Proposing/` and the
  parts of the desk that read it to `Client.App/QueueDesk.cs`, and the affects field names the new files.
- 2026-12-25 · TASK-1202 · `WindowUi.Card.cs` is gone, so it left the list of the affected files (ADR-0601).
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
- 2026-12-26 · TASK-0680 · No decision changes. The affects field follows the pieces of ADR-0310.
