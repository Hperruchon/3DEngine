---
id: 0676
title: The line « Bilan » and the command field that runs an order alone
status: Done
phase: B2.9
opened: 2026-12-25
depends-on: [0675]
governed-by: [0016, 0308, 0601, 0800]
writes:
  create:
    - Client.App.Tests/ClearOrderTests.cs
    - Client.App.Tests/CommandFieldTests.cs
    - Client.App.Tests/OrderRunTests.cs
    - Client.App/ClearOrder.cs
    - Client.App/FileCommands.cs
    - Client.App/OrderRun.cs
    - Client.App/PartSizes.cs
    - Client.App/Window/CommandField.cs
    - tasks/TASK-0676-bilan-and-command-field.md
  modify:
    - Client.App.Tests/AgentForkWindowTests.cs
    - Client.App.Tests/AgentRouteWindowTests.cs
    - Client.App.Tests/BarHand.cs
    - Client.App.Tests/CheckListTests.cs
    - Client.App.Tests/CollisionTests.cs
    - Client.App.Tests/CommandKeyTests.cs
    - Client.App.Tests/CommandLineTests.cs
    - Client.App.Tests/FieldKeysTests.cs
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/OverlapStatusTests.cs
    - Client.App.Tests/ProposalArcTests.cs
    - Client.App.Tests/RejectReasonTests.cs
    - Client.App.Tests/SpaceBarTests.cs
    - Client.App.Tests/SpaceToolsTests.cs
    - Client.App.Tests/TopBarTests.cs
    - Client.App.Tests/TypedValueTests.cs
    - Client.App.Tests/WaitingWordTests.cs
    - Client.App/BendingChecks.cs
    - Client.App/EdgeValues.cs
    - Client.App/FitChecks.cs
    - Client.App/OverlapCheck.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Ui/WindowUi.Fixed.cs
    - Client.App/Ui/WindowUi.Preview.cs
    - Client.App/Ui/WindowUi.Proposal.cs
    - Client.App/Ui/WindowUi.Sketch.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/AnswerCard.cs
    - Client.App/Window/CheckList.cs
    - Client.App/Window/SpaceBar.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/TopBar.cs
    - Client.App/Window/ViewControls.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Client.Vulkan/Window.cs
    - Design.Tests/Governance/window-old-files.txt
    - Design.Tests/Governance/window-text-known-places.txt
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - testdata/**
---

# TASK-0676 — The line « Bilan » and the command field that runs an order alone

## Motivation

Row B2.9 of `docs/design/order.md`. The window said nothing of the whole design, and its command field was in English and absent on a phone.

## Scope (in)

- « Bilan » under the name of the project: one word for all the checks, and one touch opens their list.
- The command field, on PC and phone, in French and English. It runs a tool, a value, a place of the answer card or a clear order.
- A clear order changes one size of one part, with commands that exist and no assistant.

## Scope (out)

- The order of an assistant, which waits for row B16.2, and the list « Ordres » of the space Animer.
- An order that moves or makes a part, except three sizes that make a box.

## Acceptance criteria

- [x] « Bon » only if each check ran on the present design and each line is good.
- [x] « socle plus large » and « de 100 à 140 mm » run at once, and one undo takes one back.
- [x] An order that fits two parts or two sizes changes nothing and asks which one.
- [x] The field gives the three places of the answer card to the keyboard.

## Outcome

Status: Done · the commit that closes this task · v0.737

## Method

Weakest: nobody tried the field with the keyboard of a real phone. `Client.Vulkan/Window.cs` asks for the keyboard again when the person starts to write.

Self-review: the pictures in French of the two sizes were read. An order ends the tool in hand, and a choice on a part that changed or left changes nothing. The texts that came from outside the language file were removed.

Review: no false « Bon ». Four findings, corrected: an order lost a sign that it did not know; an order changed the copies of a part with no question;
a known overlap of an imported mesh left « Bilan » (corrected, with no test); one sentence of `docs/limits.md`. The correction also found that a copy
that became independent showed the sizes of its old source as its own.
The second look gave two medium findings, corrected: a size that an equal side or an angle follows changed with no question, and « socle 3 plus large »
changed « Socle » when no part « Socle 3 » exists. Both ask first now.

## Progress

- 2026-12-26: opened on the branch `b2-9-bilan`, from main at v0.725. The two pieces, the reader of an order, their tests and the documents.
- 2026-12-26: the corrections of the review.
- 2026-12-26: the corrections of the second look.
- 2026-12-26: done, v0.737. The quick check ran on the last content.
