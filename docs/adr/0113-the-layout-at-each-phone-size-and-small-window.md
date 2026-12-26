---
id: 0113
title: The layout keeps each control in the display and free for a tap at each phone size and in a small window
status: Amended
topic: Clients, layout
date: 2026-11-10
supersedes: []
superseded-by: []
amends: ['0081', '0092', '0093', '0098']
amended-by: ['0108', '0114', '0163', '0172', '0221']
affects:
  - Client.App/Ui/WindowUi.cs
  - Client.App/Ui/WindowUi.Panel.cs
  - Client.App/Ui/WindowUi.Fixed.cs
  - Client.App/Ui/WindowUi.Command.cs
  - Client.App/Ui/WindowUi.Ring.cs
  - Client.App/Window/ProposalPanel.cs
  - Client.App.Tests/ResponsiveLayoutTests.cs
enforced-by: Client.App.Tests/ResponsiveLayoutTests.cs
---

# ADR-0113 — The layout keeps each control in the display and free for a tap at each phone size and in a small window

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-11-10 the owner asked for work on the responsive layout: the phone sizes and the small windows. A layout that
works on the desktop is not a fault. The window has one layout for a landscape display and one for a portrait display
(ADR-0093, ADR-0099, ADR-0100). Each record gave the place of its controls at one or two sizes, and no test read all the
controls at all the sizes.

A probe of TASK-0336 at v0.316 drew the window at eleven sizes in four states and found these faults:

1. On a portrait display of 390 pixels or less, rows of the panel went past its right edge: "Sketch on XY XZ YZ Face",
   the field of the filter with "Clear", "Hidden too", the name with "Rename", and the face with "Sketch on face".
2. On a portrait display the path line of ADR-0100 covered "AGENT IS WAITING" of ADR-0092 item 7.
3. At 640 by 360 the command line of ADR-0098 (300 pixels) overlapped the top bar and the panel.
4. At 640 by 360 the ring of a body (an inner radius of at least 160, ADR-0081) was higher than the display: the status
   line covered Hide, and at 844 by 390 the label "Sketch on face" went below the display.
5. At 640 by 360 the rows of the body covered the caption and the first line of a proposal in the ring.

## Decision

1. **The sizes and the rule.** The window keeps each control in the display, no control goes past the right edge of its
   window, no window covers a control of another window or a tool of the ring, and no two fixed windows overlap, at each
   of these sizes in pixels of the window: 360 by 640, 360 by 780, 384 by 824, 390 by 844, 393 by 873, 412 by 915
   (phones in portrait), 640 by 360, 844 by 390, 915 by 412 (phones in landscape), 768 by 1024, 1024 by 768 (a tablet),
   1280 by 720 and 1440 by 900 (windows). A control that its panel scrolls out of view is not a fault: its top is below the bottom of the panel, or its top is
   in the panel and its middle is at or below the bottom (ADR-0163 item 4). The minimum window of the desktop, 360 by 560,
   is a size too, and a second test applies the rule at each step of a resize (ADR-0163 items 2 and 4, ADR-0172 item 5). The sheet of a
   proposal may cover the panel (ADR-0092 item 7), but not a tool of the ring (ADR-0111 item 4). The test reads each
   control of the last frame through `WindowUi.ItemRectangles`. TASK-0510 (phase P0.207, register entry R-0079): the test
   reads each tool of the ring by its target of a tap (ADR-0116 item 1), with no skip of a control that a panel scrolls out
   of view: the target is in the display, and it meets no window and no rows. Each test applies the rule in the ten states of ADR-0172
   item 6.
2. **A row that does not fit (fault 1, amends ADR-0093 item 2).** A control of the panel stays on its line when it fits
   there; else it starts a new line. A field that a button follows (the filter and "Clear", the name and "Rename") is
   220 pixels wide when the line has room; else it is the room less its label and the button, and at least 120 pixels.
3. **"AGENT IS WAITING" on a portrait display (fault 2, amends ADR-0092 item 7).** When the word does not fit in the top
   bar, it goes under the path line of ADR-0100, and the panel starts under the word. TASK-0461 (finding V235): on a
   landscape display the word goes under the top bar when it does not fit there, and the panel starts under the word too.
4. **The command line on a narrow display (fault 3, amends ADR-0098 item 2).** The field is 300 pixels wide, or 30
   percent of the width of the display when that is less, and at least 200 pixels. On a landscape display the panel ends
   12 pixels left of the field.
5. **The ring on a short display (fault 4, amends ADR-0081).** On a landscape display the inner radius of the ring of a
   body is at most the half of the height between the top of the display and 8 pixels above the anchors, less the band
   and 16 pixels, and at least 100 pixels, as the ring of a sketch (finding V134). A ring that fits keeps its radius and
   its place, so the layout of the desktop does not change. TASK-0469 (phase R32b, the answers Q4 A of the owner of
   2026-11-25 and A of 2026-11-26): when the target of a tool of the landscape ring of the part meets a window above and
   left of its centre, the ring moves away from the windows. Each segment keeps its angle and the inner radius keeps its
   value. The span turns down from its start in steps of 0.01 radians, and at each step the centre moves up or down as
   little as it can, so that each target is under the windows above the centre and over the windows below it. The first
   step where each target is in the display and meets no window, and no two labels with their icons meet, gives the place.
   The labels side by side get smaller (ADR-0132 item 2). With no such step the ring keeps its place. A body ring does not
   move: its tools leave it (ADR-0119 item 2).
   TASK-0510 (phase P0.207, register entry R-0079, a choice of the session that the owner can change): a window below the
   centre, as the status line, also moves the ring of the part, and then the first trial is the place of Layout with no
   turn. The move up or down reads only the windows above or below a target that share its columns. A landscape ring of a
   body keeps its centre at the body: when the target of a tool meets a window or leaves the display, its span turns down
   in steps of 0.01 radians to the first step where no target meets a window, each target is in the display and no two
   labels meet; its labels keep their size. With no such step it keeps the place of Layout.
6. **The text of a proposal in the ring (fault 5).** The caption goes inside the ring when a fixed window covers its
   place above the arc, and the lines inside the ring start under a fixed window that covers the first line.
7. **The units.** The sizes are in the units of the window that the host gives the frame (`SDL_GetWindowSize`). This
   record does not know if the S23 Ultra gives pixels or points that do not depend on the density. Register entry
   R-0059 holds the question.
   TASK-0505 (phase R35) measured it: on Android the units are pixels. The S23 Ultra of the owner (2026-12-03) gives
   1440 by 3088 in the units of `SDL_GetWindowSize` and 1440 by 3088 pixels, with a scale of the display of 3.75 and a
   density of the pixels of 1. The emulator of the pipeline (run 46598333599) gives 1080 by 2253 at a scale of 2.625. So
   a control of 44 units is about 2.6 mm high on the S23 Ultra, and the sizes of item 1 are not the sizes of that phone.
   The scale of the user interface that this item asks for is not done; R-0059 holds it.
   ADR-0221 item 5 (phase R47, TASK-0531): the window of a phone takes the scale of the display, so the units of a phone
   are dp. The S23 Ultra gives 384 by 823 units and the emulator 411 by 858, and the rule of item 1 holds for the interface
   of a phone at those sizes, both in landscape, and at 360 by 640.

## Consequences

**Good:** one test reads each control at thirteen sizes in four states, so a new control that does not fit on a phone
fails the build. R-0058 closes: no tool of the ring is under a panel from 360 by 640.

**Bad:** on a narrow portrait display the panel is longer, because rows wrap, and the rows of a selected body are further
down in the scroll. The panel has no ground and covers the middle of the scene on a portrait display, so the body shows
under its rows; this record does not change that. The test does not cover the home screen, an active sketch, the pad or
the history arc; ADR-0172 item 5 adds them. At 640 by 360 the moved ring of the part has its last tools under its centre,
over the scene, and their labels are 0.50 to 0.73 of the size of the font (item 5, TASK-0469).

## History

- 2026-11-10 · TASK-0336 · The record, from the probe at v0.316 and the order of the owner of 2026-11-10.
- 2026-11-10 · TASK-0336 · Shipped at v0.317.
- 2026-11-10 · TASK-0332 · ADR-0108 item 4 amends item 4: the field of the command line is at most 400 pixels wide, not
  300.
  300.
- 2026-11-10 · TASK-0339 · ADR-0114 item 4 amends item 1: no two windows overlap, two panels included (finding T181).
- 2026-11-18 · TASK-0404 · ADR-0163 item 4 amends item 1: a control cut by the bottom of its panel is scrolled out of view,
  the minimum window of the desktop is a size, and a second test applies the rule at each step of a resize.
- 2026-11-18 · TASK-0418 · ADR-0172 item 5 amends item 1: the minimum window is 360 by 560, and each test has ten states.
- 2026-11-24 · TASK-0461 · Item 3 (finding V235, the answer Q8 A of the owner of 2026-11-24): on a landscape display with no
  room for "AGENT IS WAITING" in the top bar, the word is a line of its own under it, and the panel starts under the word, as
  on a portrait display (phase P0.187).
- 2026-11-26 · TASK-0469 · Item 5 (phase R32b, register entry R-0076, the answers Q4 A of the owner of 2026-11-25 and A of
  2026-11-26): the landscape ring of the part moves away from the windows of the top left, each segment keeps its angle, and
  its labels side by side get smaller. At 640 by 360 its centre goes up 44 to 46 pixels and its span turns down 0.94 to 1.30
  radians.
- 2026-12-04 · TASK-0510 · Items 1 and 5 (phase P0.207, register entry R-0079, the answer "Fix it" of the owner of
  2026-11-30): the test reads each tool of the ring by its target with no skip. A window below the centre moves the ring of
  the part, the move reads the windows in the columns of a target, and a landscape ring of a body turns away from the
  windows. At 844 by 390 the span of the ring of the part turns down 0.01 radians with five tools and 0.16 with six; at 640
  by 360 it turns down 0.52 with five and 0.77 with six, and its centre is at a height of 141 and 138 pixels. At 640 by 360
  with a selected face the ring of the body turns down 0.13 radians. The size of the moved labels was not measured again.
- 2026-12-03 · TASK-0505 · Item 7 (phase R35, register entry R-0059): the S23 Ultra gives 1440 by 3088 pixels in the units of
  `SDL_GetWindowSize`, with a scale of the display of 3.75; the units on Android are pixels.
- 2026-12-06 · TASK-0531 · ADR-0221 item 5 amends item 7: the units of a phone are dp (phase R47, register entry R-0059).
- 2026-12-26 · TASK-0680 · No decision changes. The affects field follows the pieces of ADR-0310.
