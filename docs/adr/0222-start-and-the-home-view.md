---
id: 0222
title: The control of the home screen is "Start", the net of the views has a home view, and the home screen goes back
status: Accepted
topic: Clients, layout
date: 2026-12-06
supersedes: []
superseded-by: []
amends: ['0083', '0127', '0138']
amended-by: []
affects:
  - Client.App/Window/StartSheet.cs
  - Client.App/Ui/WindowUi.Views.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App/Window/WindowAction.cs
  - Client.App/SessionScreen.cs
  - Client.App/WindowDispatch.cs
  - Client.App/SessionScene.cs
  - Client.App/ISessionHost.cs
  - Client.App/PhoneFiles.cs
  - Client.Desktop/DesktopDocument.cs
enforced-by: Client.App.Tests/StartAndHomeViewTests.cs
---

# ADR-0222 — The control of the home screen is "Start", the net of the views has a home view, and the home screen goes back

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The review of the phone of 2026-12-06 (`e4ded768:docs/proposals/2026-12-06-owner-review-phone.md`, B5) found that the control
"Home" beside "Frame" opens the home screen of the app over the model (ADR-0083, TASK-0259), not a home view. The home
screen has no way back to the document, and the Back key of the phone then leaves the app. The review of the owner on the
PC (`e4ded768:docs/proposals/2026-12-04-owner-review-pc.md`, item 8) asks for reliable front, top, side and home views.

The owner answered Q3 A: row R48 names the control for what it does, for example "Start", and the views get a home view, the
view of a new document. The ADR says if the home screen also gets a way back to the open document.

The net of the views (ADR-0138, ADR-0166, ADR-0167, ADR-0174, ADR-0175) has four rows of four cells, and each cell has a
control. The options for the place of the home view:

- **A.** A fifth row. The layout test of ADR-0113 failed with it at 640 by 360: the net went under the top bar.
- **B.** The cell of "3D" at the right of "Top" becomes "Home". The key 0 and the command "3D" keep the return to the view
  with perspective before the flat views (ADR-0137 item 2).

B fits at each size of ADR-0113 item 1. **Recommended: B.**

The options for the way back (B5):

- **A.** The home screen that "Start" opens has "Back to the document" first.
- **B.** No way back. A person taps "New part" or opens a file.

A gives the person a way back on each display. **Recommended: A.**

## Decision

1. **"Start" (amends ADR-0083, the desktop part of TASK-0259, and ADR-0127 item 4).** The control that opens the home screen
   says "Start". On a portrait display it is beside "Frame" on the row of the anchors, and on each display the command line
   holds the command "Start". It opens the home screen, as "Home" did. No control and no command has the word "Home" for the
   home screen.
2. **The home view (amends ADR-0138 item 1).** The cell at the right of "Top" in the net of the views says "Home". A tap
   gives the home view and closes the net. The home view is the view with perspective at the yaw of 135 degrees and the pitch
   of 30 degrees of a new document (ADR-0096, `SessionScene`), and the camera frames the bodies, as "Frame" does. The command
   line holds the command "Home view". The key 0 and the command "3D" give the view with perspective before the flat views,
   as before; the net no longer has a cell for it.
3. **The way back (B5).** The home screen that "Start" opens has "Back to the document" first, above "Open project...". A
   tap closes the home screen, and the document, the selection and the camera do not change. The home screen at the start of
   the program has no document behind it and no way back.
4. **The tests.** `StartAndHomeViewTests` holds items 1 to 3. `ViewControlsTests` holds the cell of the home view in
   the net at each size, and the layout test of ADR-0113 holds the open net in each state.
5. **The choices of the session.** The owner can change each one: the word "Start", the home view in the cell of "3D"
   (option B), the way back (option A) with the words "Back to the document", and no key for the home view.
6. **No contract change.** The controls and the camera are presentation (ADR-0007).

## Consequences

**Good:** the word of each control says what it does. A person gets the view of a new document with two taps, and the home
screen has a way back to the document.

**Bad:** the net has no cell for the return to the view with perspective before the flat views; a person who has no
keyboard gets the home view in its place, or orbits. On the phone, the Back key on the home screen still goes to the keyboard
or leaves the app (ADR-0219); "Back to the document" is the way back.

**Next:** the owner checks "Start", the home view and the way back on the S23 Ultra (R-0097).

## History

- 2026-12-06 · TASK-0532 · The record, with the recommended options as choices of the session (rules of the run of R46 to R48).
- 2026-12-13 · TASK-0551 · The code of this decision for the actions and the armed taps of the window moves from
  `SessionScreen.cs` to `WindowDispatch.cs` (ADR-0238), and the affects field names the new file. No decision changes.
- 2026-12-19 · TASK-0611 · Item 3 holds in a new engine of the same files too. The owner found on the S23 Ultra that the
  home screen of "Start" had no way back after Back in the picker of an STL file, because Android destroyed the activity
  and the new engine showed the home screen of a start. The files of the host keep `HomeBack`, and the affects field names
  the three files. No decision changes.
- 2026-12-26 · TASK-0677 · Row B2.10 removes the old start page. The affects field names the start sheet.
