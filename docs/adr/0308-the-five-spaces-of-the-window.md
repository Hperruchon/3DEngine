---
id: 0308
title: The window has five spaces with one bar of tools each, "Plus" for each other tool, and one order for Back
status: Accepted
topic: Window
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0080', '0093', '0098', '0100', '0124', '0127', '0138', '0174', '0175', '0178', '0229', '0307']
amended-by: []
affects:
  - Client.App/Window/SpaceBar.cs
  - Client.App/Window/SpaceTools.cs
  - Client.App/Window/TopBar.cs
  - Client.App/Window/PartsList.cs
  - Client.App/Window/ViewControls.cs
  - Client.App/Window/WindowFrame.cs
  - Client.App/Window/CheckList.cs
  - Client.App/Ui/Theme.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/DeviceSettings.cs
  - Client.App/SessionScreen.cs
  - Client.Vulkan/SdlInput.cs
  - Client.Android/PhoneHost.cs
enforced-by: Client.App.Tests/SpaceBarTests.cs
notes: Phase B2.7, TASK-0672. SpaceBarTests holds items 1, 2 and 8, SpaceToolsTests holds items 3 and 4, WindowFrameTests holds items 5 to 7, and TopBarTests, ViewControlsTests and PartsListTests hold item 6.
---

# ADR-0308 — The window has five spaces with one bar of tools each, "Plus" for each other tool, and one order for Back

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner accepted the mock-up on 2026-12-24. `docs/design/screens.md`, sections 2.1, 2.2, 2.4 and 4.6, gives the five spaces, their bars and Back.
The older window put each command on a ring in the middle of the view, and its state on four lines of text. Many commands have no place in the pages of the plan,
and many tools of the pages do not exist yet.

## Decision

1. **Five spaces.** Dessiner, Assembler, Animer, Vérifier and Fabriquer. A PC has them in the top bar. A phone has them along the bottom, 60 high.
2. **One bar.** A PC shows 8 places and a phone 5. A phone that is too small for 5 complete names shows 4. "Plus" takes the last place when a tool has no place. Each name is complete. Each place of a phone
   is at least 48 by 48.
3. **One home for each command.** One table gives the space, the picture, the name and the place of each command of the window. A tool with a place in the
   mock-up keeps it. Each other command stands in "Plus" of its space, with a field that looks in the five spaces. A test fails when a command has no home.
4. **No empty tool.** A tool that the app does not have is not drawn. A tool that exists and cannot act now is quiet, and a press on it says what
   it waits for. On a phone, the tools that can act come first. Animer has one line that says that it has no tool yet.
5. **Back and Escape are one order.** Each press closes one thing: an open menu, "Plus" or the sheet of the parts, then what the old window has open, then the
   space goes to Dessiner. On the start screen, Back does not close the app.
6. **The lists.** Vérifier opens the list of the checks, and Fabriquer opens the list of the parts. A person can close each one, and the device keeps that. The top
   bar has Back, the name with its menu, "Annuler" and "Rétablir". The controls of the view stand beside it, and a phone has them in one menu.
7. **The bars wait.** They leave a small display while the pad of numbers is open, and while a proposal waits on a display that is low or less than 696 high. The command
   line and the list of the steps do not show on a low display. The older parts keep out of the room of the bars.
8. **A sketch is a mode of Dessiner.** An open sketch goes to Dessiner, and its tools are in the bar. The ring of a sketch keeps "Constrain" only on a phone.
9. **What leaves.** The ring of a part with no selection, the path line, the panel of the parts, the net button, the four lines of the state, the name of the step
   beside Undo, the number of the log and the address of the agent. The top bar shows a state only when something does not hold or is not known. It never says "good".
   There is no switch between two windows. Each other old part stays until its row replaces it (`docs/design/order.md`, section 5.1).

## Alternatives considered

- **Draw the tools that do not exist yet, in grey.** The stop condition of phase B2 refuses it. A person cannot use them, and a grey tool must say what it waits for.
- **Leave the commands with no place out of the window.** A person would lose what works today.
- **One bar with a scroll.** A person does not see that a tool is out of the display.

## Consequences

- A command that the old ring still shows is also in the bar, until row B2.8.
- A phone in landscape has no command line. "Plus" and its field give the same commands.
- The old parts still have English names in a French window.

## History

- 2026-12-25 · TASK-0672 · Accepted: row B2.7. Shipped at v0.704.
