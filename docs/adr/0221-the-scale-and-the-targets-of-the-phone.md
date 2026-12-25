---
id: 0221
title: The window of the phone takes the scale of the display, and each target of the phone is at least 48 dp
status: Accepted
topic: Clients, layout
date: 2026-12-06
supersedes: []
superseded-by: []
amends: ['0113', '0175']
amended-by: []
affects:
  - 3DEngine.Android/**
  - 3DEngine.App/NativeThreeDEngine.cs
  - 3DEngine.App/PhoneMeasure.cs
  - 3DEngine.App/Ui/DesktopUi.cs
  - 3DEngine.App/Ui/DesktopUi.Density.cs
  - 3DEngine.Vulkan/Window.cs
  - 3DEngine.Vulkan/SdlInput.cs
  - eng/android/smoke-emulator.sh
enforced-by: 3DEngine.ImageTests/PhoneTargetTests.cs
---

# ADR-0221 — The window of the phone takes the scale of the display, and each target of the phone is at least 48 dp

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The review of the phone of 2026-12-06 (`e4ded768:docs/proposals/2026-12-06-owner-review-phone.md`, B3) found that the controls of the
phone are too small for a finger. Row R35 measured the cause (ADR-0113 item 7, R-0059): on Android, SDL gives the size of
the window in pixels. The S23 Ultra gives 1440 by 3088 at a scale of the display of 3.75, so a control of 44 units is 44
pixels, about 2.2 mm at about 500 pixels for each inch. The emulator of the pipeline gives 1080 by 2253 at a scale of 2.625.

The owner answered Q2 A: row R47 gives the window the scale of the display, the text grows with it, and each touch target
on a phone is at least 48 units, so at least 48 dp (density-independent pixels, the points of Android). The row also
asks what the densities "Compact" and "For touch" of ADR-0175 give on a phone.

The options for the units:

- **A.** The scale of the user interface is the scale of the display. A unit is 1 dp. The S23 Ultra gives 384 by 823 units,
  and the controls of a phone get 48 units in the layout.
- **B.** The scale is the scale of the display times 48/44, and the layout keeps 44 units. The S23 Ultra then gives 352 by
  755 units, narrower than the smallest phone of ADR-0113 item 1 (360), and the text also grows by 48/44.

A keeps the sizes of the layout tests and the dp of Android. **Recommended: A.**

## Decision

1. **The units of a phone.** `Window.UiScale` is the number of units of SDL in one unit of the user interface. The phone
   host sets it at each time in the foreground, before the engine starts (`PhoneMeasure.UiScale`): when the size of SDL is
   the size in pixels, the scale is the scale of the display (`SDL_GetWindowDisplayScale`); otherwise it is 1. `Extent`,
   `SafeInsets` and the place of a mouse (`SdlInput.Translate`) divide by it, to the nearest unit for `Extent`. A finger is
   a fraction of the window, so it needs no change. `PixelExtent` and the swapchain keep the pixels, and the frame gives
   the ratio of the two to Dear ImGui (`DisplayFramebufferScale`), as on a display of a high density. The S23 Ultra gives
   384 by 823 units and the emulator 411 by 858. Each other host keeps the scale 1.
2. **The targets of a phone.** `DesktopUi` gets the flag `phone`. With it, each control is at least 48 units high
   (`LeastControlHeight`), and each target is at least 48 units on each side (`TargetSize`): the target of a tool of the
   ring, the chip of a value, a node of the history, a row of a selected body, the path line, the pad, the home screen and
   each list. The vertical frame padding is 11 units, so a button with one line of text of 26 units is 48 units high. The
   text keeps 26 units, so it is 26 dp on a phone. The desktop keeps 44 units and a padding of 9, and its images do not
   change.
3. **The letters.** The atlas of the fonts draws each letter at the pixels of the display (`RasterizerDensity` is the scale
   of item 1), so a letter of 26 units is sharp at 3.75. A text keeps its size in units. The atlas of the S23 Ultra is
   2048 by 2048 pixels (16 MiB in RGBA), eight times the pixels of the atlas of the desktop.
4. **The densities on a phone (amends ADR-0175 item 1).** A phone starts "For touch", as before, and its rows of the
   structure view are 48 units high. "Compact" keeps rows of 30 units on a phone too: a person can choose them for the pen
   of the S23 Ultra. Each other control of a phone keeps 48 units in both densities.
5. **The amendment of ADR-0113 item 7.** The units of the layout on a phone are dp, not pixels. The layout rule of ADR-0113
   item 1 holds for the interface of a phone at 384 by 823, 411 by 858, both in landscape, and 360 by 640.
6. **The tests.** `PhoneTargetTests` holds items 1 to 5: the scale, the height of a control, the atlas, the layout rule
   and a target of at least 48 units in each direction for each control of the home screen, each tool of the ring and each
   field and key of the pad. `SdlInputTests` holds the division of the place of a mouse and the units of a length. The job of
   the emulator reads the scale from the log, and fails when the scale is 1 on a display with another scale.
7. **The choices of the session.** The owner can change each one: option A for the units, the text at 26 units, "Compact"
   with rows of 30 units on a phone, and the scale read at each time in the foreground, not at each frame.
8. **No contract change.**

## Consequences

**Good:** a control of the phone is 48 dp, about 9 mm on the S23 Ultra, where it was 2.2 mm. The text is 26 dp and sharp.
The layout of a phone is in the units that the layout tests already cover.

**Bad:** a phone shows fewer rows than before, because each row is 48 units of a screen of about 823 units. The text of 26
dp is large for a phone; a smaller text is a change of ADR-0027 item 6 that this record does not make. The scale does not
follow a change of the scale of the display while the program is in the foreground. The S23 Ultra did not run this
record yet (R-0097).

**Next:** the owner checks the size of the controls on the S23 Ultra (R-0097). Row R14g gives each region its form on a
phone, in these units.

## History

- 2026-12-06 · TASK-0531 · The record, with the recommended options as choices of the session (rules of the run of R46 to R48).
