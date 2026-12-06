# The review of the phone, 2026-12-06

**Status: recorded with no correction of the owner, and answered (section 9; TASK-0523).** On 2026-12-06 the owner said "Yes, run it": the planning
session ran the phone review itself through `adb` (screenshots, taps, swipes and the log). The owner then said "Commit and
map it", with no change to the text. The owner can still add what only a person can judge: the feel of the touch, the size
of the text, and the purpose of the phone. The review of the PC is
`docs/proposals/2026-12-04-owner-review-pc.md`; this review uses its item numbers.

## 0 The run

- Device: the Samsung Galaxy S23 Ultra (SM-S918B), connected with USB.
- Program: `main` at `91027fcf` (v0.509), built with `dotnet build 3DEngine.Android` (0 warnings, 0 errors), installed with
  `adb install -r` at 20:30:31.
- Method: `adb exec-out screencap`, `adb shell input tap` and `input swipe`, and `adb logcat` with the filter of
  `docs/android-test-sheet.md` section 2. A tap is an exact point, not a finger, so this run cannot judge how easy a target
  is to hit with a thumb.
- Tasks, from a sheet that the planning session gave the owner in the conversation:
  1. Start the app, and import an STL file with "Import STL...".
  2. Build a shelf of two sides and one board with Box and Move, and give each body a name.
  3. Join the board to one side.
  4. Show a dimension, hide a body and show it again, and look for the overlap check.
  5. Turn the view, use the views, and select a body.
  6. Use Undo and Redo, and leave the app and come back.
- Time: 20:32 to 20:40. The run did not try a pinch, the landscape position, the three-button navigation or the probe.
- Evidence: the log lines and the times below. The screenshots stay in the scratchpad of the planning session, outside the
  repository, and a reboot can delete them. The run deleted three screenshots that showed private screens of the phone.

## 1 Overall

The modelling core works on the phone: three boxes, two moves, a rename, the dimensions, Hide, the views, Undo and Redo
all gave the correct result. The phone is not yet usable by a person, for two reasons:

- A return from the background left the app black in two of two tries, and Back then stopped each new start (section 3,
  B1 and B2). After each case only a force stop gave a working app, so the document was not seen again.
- Each control is about 2.2 millimetres high, because the layout uses pixels on a display with a scale of 3.75 (B3).

## 2 What works well

- **The number pad.** A box and a move take their values from a number pad of the app, with Next, Apply and Cancel. The
  screen keyboard is not necessary, and an expression such as `sqrt(` is possible.
- **The ring.** New, then Box, Cylinder, Cone, Sphere and Torus; on a body Move, Hide, Focus and Dimensions. Each tap gave
  the expected step.
- **The dimensions.** They name the body and the axis ("Board · X 400 mm"), the overall size ("Overall · X 436 mm"), and the
  size and the thickness in the rows. This answers a part of PC item 8.
- **The selection.** A tap on a row selects the body: an orange outline, the axes of the move, and its name at the lower
  left.
- **The views.** "Views" gives Top, Front, Left, Right, Back, Bottom and 3D, and "Compact" or "For touch". Front gave a
  correct front view. A swipe of one finger turns the view.
- **Undo and Redo.** Both gave the correct state.

## 3 Faults and observations

| # | What the run saw | Steps | Evidence |
|---|---|---|---|
| B1 | After a return from the background the app stayed black. The test sheet, step 8, expects the same document. | (a) "Import STL...", pick a file in the picker of Android; or (b) make a box, press the Home button of the phone, wait 5 s, open the app again. Taps and 15 s of wait did not help. | The log gives "the surface of the window is lost, so the engine ends as in the background" just after `onResume()` (20:33:28 and 20:39:42), and then no line "in the foreground again". Android reports the activity as resumed. |
| B2 | After the Back key, the app did not open again while its process lived. | Press Back in a part document, then open the app from the launcher, two times. | Each start gives "SDL: failed to create window: Android activity has been destroyed" (20:38:42 and 20:38:58), in the same process 17717. Only a force stop starts a working process. R-0088 has the same message from other steps. |
| B3 | Each control is about 2.2 mm high. The home panel is about 420 by 170 pixels in the middle of a screen of 1440 by 3088. | Start the app. | The log: "the window is 1440 by 3088 in the units of SDL_GetWindowSize and 1440 by 3088 pixels; the scale of the display is 3.75". A button is 44 pixels high: 2.2 mm at about 500 pixels per inch. The guide of Android asks for 48 dp, 180 pixels here. R-0059 named this risk. "For touch" is on and does not change it. |
| B4 | The screen keyboard opens at the start, where no text field is active, and covers half the screen. It does not open when a person taps the name of a body. | Start the app. Then select a body and tap its name. | The first screenshot shows the keyboard over the home panel. The name field takes text from `adb shell input text`, so the field works, but a person has no keyboard for it. |
| B5 | The button "Home" next to "Frame" opens the home screen of the app over the model, not a home view. The home panel has no way back to the document, and Back then leaves the app (B2). | In a part document, tap "Home" at the lower left. | `HomeAction` in `3DEngine.App/NativeThreeDEngine.cs` opens the home screen (ADR-0083, history line of TASK-0259). The PC review asked for "reliable front, top, side, and home views" (item 8). |
| B6 | A move changes the name and the kind of a body. "Box c2b7adc3" became "Solid 344af537" and went to the end of the list. | Select a box, Move, Apply. | The list before and after the move. A person cannot see which body is which (PC item 2). |
| B7 | After Hide, the selection goes to the next visible body, so a second tap on Hide hides that body too. | Select the board, tap Hide. | The board is hidden and a side panel is selected. This is the decided behaviour of ADR-0124 item 1, and its section "Bad" names the second hide. |
| B8 | A tap on "Show" in the status line opened the list of the panel, where "Show all" works. ADR-0124 item 3 says that the tap opens a list of the hidden bodies above the status line. | Hide a body, tap "Show" at the lower right. | The panel list opened at the upper left. The run did not check if the portrait case of R-0064 causes it. |
| B9 | The status line says "all correct" while the three new boxes overlap at the origin. "All correct" counts failed features only, so the line works as designed; a person can read it as a check of the whole design. | Make three boxes. | A new box starts at the origin, and nothing checks the overlap for the person (PC item 5). |

## 4 Missing on the phone

- **No joint for a box.** The ring gives "Joint" only to a mesh body (`3DEngine.App/Ui/DesktopUi.Ring.cs`, ADR-0212 item 1),
  and "Turn" and "Snap" leave a small ring. A person cannot join, turn or snap the shelf on the phone (PC item 1).
- **No project file.** The phone opens and saves no project (`PhoneFiles`; row R34). With B1 and B2, all work is lost at the
  first interruption (PC item 7).
- **No agent.** The session of the phone mounts no surface, so no agent can read or propose (row P29; PC items 3 and 4).
- **No overlap check** on the ring or in "Views" (PC item 5).
- **The home screen** has "Import STL..." and "New part" only. The test sheet said "Open file" and "No recent file"
  (corrected by TASK-0523).

## 5 The answers to the questions of the sheet

| Question | Answer of the run | The owner |
|---|---|---|
| 1 Do you hit the body or face that you mean? Does a control hide the model or take a tap that you meant for the model? | A tap at the centre of a control hit it each time. Most controls are 2.2 mm high (B3), and a thumb covers about 10 mm. | |
| 2 How is it to type values with the screen keyboard? | The number pad works well. Text needs a keyboard that does not open (B4). | |
| 3 Does the list of bodies show what is joined to what? | The list shows names and "correct", but no joint and no relation. A move changes a name (B6). | |
| 4 Did the board stay in its place? Can you see what is fixed? | No joint is possible on a box (section 4). | |
| 5 What did you try to open or save, and what happened? | Import blocks the app (B1). The phone has no project file. | |
| 6 Did you wait, or did the phone get hot? | Each step answered at once. The run cannot feel heat. | |
| 7 Can you read the text and tap the rows? Did you try landscape? | Portrait only in this run. A title bar of Android ("3DEngine") takes about 210 pixels at the top. | |
| 8 What is the phone for? | Not answered by the run. | |
| 9 How do you want to work with the agent from the phone? | Not answered by the run. | |

## 6 Not verified

- The cause of B1. A probable cause: the engine sees the lost surface only at its first render after `onResume()`, and
  then waits for a foreground event that came before (`PhoneHost.cs`, `AfterLostSurface` and `WaitForForeground`). Nobody
  ran a test of that.
- The cause of B2. The second create of the activity in the same process fails in SDL; the run did not read SDL. The same
  cause as R-0088 is probable, but nobody tested it.
- When B1 started. The ledger records no result of step 8 of the test sheet, so this run cannot say if B1 is new.
- A pinch, the landscape position, the three-button navigation, and the probe (R-0090).

## 7 The map of the review to the repository (planning session, 2026-12-06)

Each item goes to an open row, to a register entry, to a decided ADR, or to a question of section 8. A question asks the
owner for a decision that no row holds yet.

| # | Where it goes | Action of TASK-0523 |
|---|---|---|
| B1 | R14e3 (v0.212, ADR-0073) promised "the phone keeps its document through the background with a new engine at each return". This run shows that it does not. No row holds the fault. | Register entry R-0096. Question Q1. |
| B2 | Register entry R-0088 ("failed to create window"). Its exit asks for the steps; this run gives steps that give the same message. | A progress line of R-0088. Question Q1. |
| B3 | Register entry R-0059 (the scale of the user interface) and row R14g (the layout of the phone). | A progress line of R-0059; row R14g cites this review. Question Q2. |
| B4 | Row R14g. Section 5 of `docs/android-test-sheet.md` already names the keyboard at the start as a known limit. | Row R14g cites this review. |
| B5 | Decided: ADR-0083 makes "Home" the control of the home screen. The PC review (item 8) asks for a home view. | Question Q3. |
| B6 | No row. K32 gives a joint to the body that a `Translate` makes, but not its name. PC item 2. | Question Q4. |
| B7 | Decided: ADR-0124 item 1. | None. |
| B8 | ADR-0124 item 3 and row R14g. | Row R14g cites this review. |
| B9 | No row for the person. The checks (K12a, K19, K24) are queries for an agent. PC item 5. | Question Q5. |
| No joint for a box | Row P11c1: its acceptance is "a person fixes the panels of a shelf". The ring gives "Joint" to a mesh body only. | Question Q6. |
| No project file | Row R34. | None. |
| No agent | Row P29. | None. |
| The home screen labels | Step 1 of `docs/android-test-sheet.md` said "Open file" and "No recent file". | Step 1 corrected. |

## 8 The questions to the owner

- **Q1, B1 and B2.** A: a new row now, before R34 and R41. The phone keeps its document after the background, the picker
  and Back, and a test on the emulator proves each case. B: the fix goes in row R34, which needs the picker. Recommended: A.
  Each interruption loses all work, and R34 cannot pass while the picker blocks the app.
- **Q2, B3.** A: a new row now. The scale of the user interface comes from the scale of the display (3.75 here), so a
  control is 48 dp and not 44 pixels. B: it stays in R14g, which is 8 to 15 units. Recommended: A. No other row of the
  phone can pass its acceptance with controls of 2.2 mm.
- **Q3, B5.** A: the control is named for what it does, for example "Start", and the views get a home view (PC item 8). B:
  keep "Home". Recommended: A.
- **Q4, B6.** A: a body keeps its name and its place in the list after a `Translate`, a `Rotate` or a boolean, as K32
  keeps its joint. B: keep the new name. Recommended: A, in row K32.
- **Q5, B9.** A: the status line shows an overlap of two bodies with no joint between them, from the pair check. B: the
  checks stay queries. Recommended: A, after K33, which gives one class of a contact.
- **Q6, a joint for a box.** A: row P11c1 also puts "Joint" on the ring for each body, so that its acceptance works on the
  phone. B: the ring keeps "Joint" for a mesh body only. Recommended: A.

## 9 The answers of the owner

On 2026-12-06 the owner answered "All A for Q1-Q6". TASK-0523 records them in ADR-0213 item 15 and in `docs/roadmap.md`:

- Q1 A: row R46, first in the section "Order". It closes R-0096 and R-0088.
- Q2 A: row R47, after R46. It closes R-0059. Section 8 said that the scale alone gives 48 dp. It does not: a control
  is 44 units (ADR-0175 item 1), so row R47 also makes each touch target on a phone at least 48 units.
- Q3 A: row R48, after R47. The way back from the home screen to the document (B5) is not in Q3 A; the ADR of R48
  says if it comes.
- Q4 A: row K32 also keeps the name and the place of a body.
- Q5 A: row R49, after K33 and P11c1, in the lane of the constraints.
- Q6 A: row P11c1 also puts "Joint" on the ring for each body.
