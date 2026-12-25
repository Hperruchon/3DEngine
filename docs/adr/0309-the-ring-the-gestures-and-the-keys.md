---
id: 0309
title: A long press opens the ring of tools, each tool has one direction, and the keys follow the tools
status: Accepted
topic: Window
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0026', '0029', '0081', '0086', '0104', '0116', '0122', '0132', '0138', '0166', '0174', '0241', '0261']
amended-by: []
affects:
  - Client.App/BodyActions.cs
  - Client.App/DeviceSettings.cs
  - Client.App/FitCard.cs
  - Client.App/FitChecks.cs
  - Client.App/SessionScreen.cs
  - Client.App/TurnHandle.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App/Ui/WindowUi.Ring.cs
  - Client.App/Ui/WindowUi.cs
  - Client.App/Window/AnswerCard.cs
  - Client.App/Window/AssemblyMarks.cs
  - Client.App/Window/FieldKeys.cs
  - Client.App/Window/HiddenChip.cs
  - Client.App/Window/PartsList.cs
  - Client.App/Window/PlaceControls.cs
  - Client.App/Window/SpaceBar.cs
  - Client.App/Window/SpaceTools.cs
  - Client.App/Window/ToolRing.cs
  - Client.App/Window/WindowAction.cs
  - Client.App/Window/WindowFrame.cs
  - Client.App/WindowDispatch.cs
  - Client.Core/Gizmo/TranslateGizmo.cs
  - Client.Core/Input/InputSamples.cs
  - Client.Core/Input/IntentMachine.cs
  - Client.Core/Input/Intents.cs
  - Client.Vulkan/SdlInput.cs
enforced-by: Client.App.Tests/ToolRingTests.cs
notes: Phase B2.8, TASK-0673. ToolRingTests holds items 1 and 2, IntentParityTests holds items 1 and 4, SdlInputTests and FieldKeysTests hold item 3, and CollisionTests holds item 5.
---

# ADR-0309 — A long press opens the ring of tools, each tool has one direction, and the keys follow the tools

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`docs/design/screens.md`, sections 2.2 and 3.1 to 3.3, gives the ring, the gestures and the keys that the owner accepted with the mock-up.
The older window drew a ring around each selected body. That ring lay over the part, and a long press hid a part with no sign.

## Decision

1. **The ring.** A long press of 280 ms, or a right click, opens the ring at the finger and takes the part under it. A slide shows the tool, and the release starts
   it. A release with no slide leaves the ring open for a tap. A drag that moved first opens no ring. The rings of a body, of a sketch and of a part are gone.
2. **One direction.** A tool has one of eight directions, and keeps it in each state. A direction with no usable tool stays empty or quiet. The ring moves away from
   the edge of the display. At the second use of a tool of the bar that is also on the ring, the app says it one time. "Outils" of "Réglages" has "Barre et anneau" and
   "Anneau seul".
3. **The keys.** Space and Control and K open the field. A digit goes to the value in the hand, else to the field. Delete removes the selected part.
   The letters O, E, P, N and L take a tool, H hides, I shows one part alone, C opens the parts, and Shift and F opens the views. No letter works while a field has the keys. The
   keys 1, 3, 7 and 0 of the flat views, and L for "Lines", are gone.
4. **One part alone.** Two taps on a part show it alone, and two more give the others back. A hidden part leaves the line "1 pièce cachée, Tout montrer", and each line of the list has an eye.
5. **A collision.** The app warns and does not stop. Two parts that go one into the other have a red outline, and the check says "refusé". "C'est voulu" keeps the pair as one step of Undo, and
   "Signaler de nouveau" takes that back. A kept pair says "pas vérifié" and not "bon". "Arrêter au contact" is a setting of the device, off at the start. It stops a pull of a
   pivot at the first new contact, and changes no check. The active handle is cyan.

## Alternatives considered

- **Keep the ring around the part.** It covers the part on a phone.
- **Stop each pull at a contact.** A person must see how far two parts go one into the other.
- **Stop a slider and a free pull too.** The app has no calculation of their first contact. A stop at a wrong place is worse than no stop.

## Consequences

- The arc of the steps leaves the window until row B2.18. An open ring can cover the part on a phone on its side.
- A pair with an STL part stays "pas vérifié".

## History

- 2026-12-25 · TASK-0673 · Accepted: row B2.8.
