# Current state

What is built today. One short entry per shipped milestone. Reference ADRs by ID; do not restate decisions.

The entries before v0.598 left with TASK-0653: `git show e4ded768:docs/CURRENT-STATE.md`. Those from v0.598 to v0.681 left with
TASK-1218: `git show c22b41cf:docs/CURRENT-STATE.md`.

## v0.682 — The app names the parts that touch or are near with no function (B1.4, TASK-0664)

The window shows no change. An agent and a script see each two bodies that overlap, touch or are near with no function (ADR-0303).

- `CheckFits` refuses an overlap with no function. Two near bodies are "not verified", with their distance and the limit of the table.
- One line holds all the contacts. Each contact gives the text that `AddFit` takes with `rest`, or the reason why it cannot. One proposal can hold up to 16.
- A joint, a group and an intended contact do not make a contact good. A contact beside a function of the same two bodies is in the list too.
- The rule of a gap of `CheckInterference` is undecided when two bodies touch or overlap. This was a known false pass, and it is corrected.
- An edge, a point or a round face cannot take `rest`, so the answer of such a project stays "not verified".

Proofs, on Windows only. FIT-9, FIT-65, FIT-104 and FIT-105 have their answers. 52 planted faults of 52 made a test fail. The review of another agent looked four
times. It found 5 critical, 2 high, 3 medium and 4 low findings. The critical and high ones are ways to a false good word. Each finding is corrected. No other
agent read the last correction, which only gives more answers "not verified". A plate with ten holes and ten pins needs 6 to 9 seconds in a debug build. The app was not
started by hand. This task did not read a run of main. Tests: 74 more. New diagnostic codes: 0.

## v0.683 — A command makes a round on the edges of a body (B3.2, TASK-0666)

The window shows no change. An agent and a script can round the edges of a body (ADR-0304).

- `RoundEdges` takes a body, one or more edges and one radius. 3 mm on an edge of 30 mm removes 57.942 mm³ true, and 58.283 mm³ with facets. A new size of
  the body, undo, redo, and a save with an open make the same round again.
- The edge, its law and its refusals are those of the chamfer (ADR-0301). The two commands share one code, and only the section of the cut differs.
- The STEP file holds one true cylinder for each round. A round, a hole and a shaft of a turned body are true cylinders there too: before, each one was
  64 planes. When two cylinders meet on one line, the file has one of them as a cylinder and the other one as planes.
- An edge of a turned body is accepted. Until now a turn about a general axis made half of the edges fail with a false reason, for a chamfer too.
- `GetMassProperties` gives the true volume of a body with flat faces and rounds. With a hole beside a round it gives the volume of the facets, with its flag.
- A round is curved for each check, also when a cut leaves one facet of it. `CheckFits` gives "not verified" on it, and a screw refuses it as its hole.
- Not covered: two edges with a common corner, and an edge that ends at an earlier round (B3.3). `CheckScrews` can take a round on the axis of a screw as a
  hole, and the STEP file of a hole just beside a chamfer can have two sides that cross (R-0110).

Proofs, on Windows only. The cases of B3.0 for a round give their answers. The old projects open with the same design. A picture of a box with four rounds is
right. Each planted fault makes a test fail. The random judge of the task cut 5,502 edges and found no wrong one. That run came before the last correction.
The review of another agent found two high and three low findings. Its second look found one critical finding: the correction refused a chamfer that a file since v0.672
can hold, so the file did not open. The chamfer has its first law of the room again. The third look opened 1,208 such files with the same bodies. It found one medium and two low
findings: a round could be accepted although the true circle of a shallow groove in the end face came into it. The agent accepts ADR-0304 with the correction.
The app was not started by hand, and no phone ran it. This task did not read a run of main. Tests: 43 more. New diagnostic codes: none.
Open entries: one new, R-0110. Open findings: none.

## v0.684 — The app finds the thin bar in a part, and a tap says if it holds (S4.1, TASK-1617)

A person can ask « Ça tient ? » about a thin part, such as a clip or an arm of a lid (ADR-0803). The force comes first, then two taps: the place of the
force and the face that holds the part. The card says "good", "depends", "refused" or "not verified", with the reason.

- `CheckBending` gives the same answer to an agent. It finds the bar in the exact solid, its cuts, the bend and the largest stretch, and the largest force
  that is still good. It is query 40, and the window uses 14 of them.
- Only a thin bar with one held end gets a word. A plate, a tooth, a hole, a curve, a step and a thin base are "not verified".
- "Good" needs a round with a checked radius on each side of the foot, or one side that goes straight on along the body. A sharp corner, a step or a narrow gap
  within one thickness under the top gives at most "depends".
- With no material the answer is "not verified". With a filling that is not known, a part thicker than 2.4 mm is never "good".

Not covered: plates, compression and two held ends (S4.2), the check of a catch and a saved question (B5.6), and the whole part (S8). The app does not know the
direction of the layers of a print, so it uses the lower stiffness. The window has no way to give a material to a body: an agent does it.

Proofs, on Windows only. A judge compares the cuts with another calculation on random shapes, and another judge takes random true bars.
The pictures at 384 x 823 and at 1440 x 900 show each step, and two of them were looked at again at the end.
The review by another agent took four looks. The first three found five ways to a false "good", and each one is corrected with its tests. The fourth look tried
382 gaps beside a bar and has no finding. It did not try a wall that is a concave arc.
The app was not started by hand, and no phone ran it. This task did not read a run of main. Tests: 78 more. New diagnostic codes: 1,
`E-CHECK-FORCE-INVALID`. Open entries: R-0701 has a new line, about the corner of the arm of the lid. Open findings: none.

## v0.685 — The second codebase review of 2026-12-25 is a record (P0.503, TASK-0810)

A person sees no change. Four agents read the code of v0.682, and `docs/reviews/2026-12-25-b-codebase-review.md` holds what they found.

- Of the 31 findings that were open, 9 are fixed. All five high ones are in them.
- One new finding is high (E290). The gap limit of `CheckWallsAndGaps` and of `CheckInterference` says "pass" for round parts that touch, because it measures the 64 flat
  faces of a round part. `CheckFits` is correct there. The next task of lane S is its repair, P0.504, after B1.5 closes, because the two change the same files.
- Six new findings are medium. B3.2 already corrected one of them at v0.683 (E297: a chamfer refused half of the edges of a turned box).
- A chamfer, a round or a hole in the face of a joint moves the attached part, and no message says so (E298). The correction is a warning. To keep the part at its
  place changes old designs, so the owner decides it at the next stop.
- Two merges had doubled rows in the pages of the owner again (T221). This task removes them: one row in "où on en est", and three old rows beside their new
  ones in the list of the choices. No gate refuses them yet.
- `docs/limits.md` names E290 and E298 until their repairs.
- The review of 2026-12-20 stays in the repository. Its removal (`docs/design/order.md`, section 5.1) waits for the next cleaning.

Another agent read this record. It calculated E290 again and found two worse cases, a sphere and two cylinders. It found 2 medium and 3 low faults in the pages, and all are
corrected.
New tests: 0. New diagnostic codes: 0. Open findings at v0.682: 0 critical, 1 high, 15 medium and 16 low.
The run of `main` at fd40f981 (51787027102) is green.

## v0.686 — Linked parts move in time, and a motion that does not settle gives its reason and no number (S2.4, TASK-1619)

The app looks and works as before. No program uses this code yet: `CheckMotion` (S3.6) is the first one, and `unused-known-cases.txt` names it.

- `Design.Mechanics/Motion/MotionStep.cs` calculates one step from the efforts to the motion: the weight, the springs and the dampers of the joints, and any
  source of force (ADR-0801). A source can have a memory. It gives the forces, the works and the weakest state of the numbers that they come from.
- `Design.Mechanics/Motion/SettledMotion.cs` makes the step two times smaller until the wanted numbers do not change. At the limit of 32,768 steps in a second,
  it gives a reason and no number.
- A step is refused when a spring, a damper or a turn is too fast for it, when a force has no known value, when a number is too large, or when a part has almost
  no mass. A motion is refused when its energy, its efforts or its last change is not correct.
- The caller gives three things that the calculation cannot find: the instants of the sudden changes, the shortest time of a change that comes little by little,
  and the width of a zone that changes the force. A wrong one can give a false number.

The sheet `pieces-reliees` changes in 3.12: the limit of a turn (1/16 of a turn in a step), the limit of a damper, the instants, a force that never jumps at a
place, and the largest work of the weight in the check of the energy.

Proofs, on Windows only. MOT-01, 02, 03, 06, 07, 18, 19, 29, 30, 31, the fall of MOT-32, MOT-33 and AIR-09 have each answer. A judge in the tests moves the same parts
as separate points, with another method, and it agrees on random trees. The energy and the momentum stay when no force from outside works.
An agent read the whole row. It found 1 critical, 2 high, 1 medium and 3 low findings. The critical one was a false speed that settles, for a fast turn.
Its second look found 1 high and 2 low findings. The high one was a false number that settles, when a force jumps at a place. Each one is corrected, except one low finding.
A new test of arms in balance then found a false refusal by the energy check. The same agent read this correction with 1,800 random machines, and it found no false number.
Of 149 faults planted in the code, 147 made a test fail. One of the two others makes the tests run with no end. The other takes the check of the efforts out: no known input of the right code needs this check, and it finds other planted faults.

One fixed hash is in a unit test, and the pipeline compares it on three systems after the merge. Android : pas encore vérifié (S3.12). The app was not started by
hand. This task did not read a run of main. New tests: 37. New diagnostic codes: 0. Open entries: 8 of 15.
Open findings: 0 critical, 0 high, 0 medium and 1 low: when a force has no known value and is also too large or too stiff, the reason names the size and not the unknown value.
No number comes out in the two cases.

## v0.687 — A command puts a row of raised ribs on a flat face, and refuses a rib that is not whole (B6.2, TASK-1209)

The command `RepeatShape` exists for the agent and for the command line. The window has no button for it: this is row B6.4.

- The row follows the size of the body, an undo and an open. Its three modes are a largest pitch, a count, and a fixed pitch with a count.
- A rib stops before an opening of the face. `W-REPEAT-CUT` names the ribs that an opening cuts and those that a sloped edge makes short.
- The step is refused when a rib goes into another shape of the body, touches one with its top, or touches a wall with an edge only. The message names
  the ribs and gives a place.
- No command changes a row after it is made (B6.3). The groove, a second direction and `skip` come with B6.5.

Proofs, on Windows only. REP-3, 6, 16, 18, 19, 24 to 28 and 31, and the first four answers of REP-30, give their answers. A second calculation agrees on
21,000 random plates. Forty-three planted faults of forty-three make a test fail.

Another agent reviewed the row two times. The first review led to exact common planes for a rib and its wall, and to the refusal of a contact on an edge only.
The second one calculated REP-6 and REP-28 again, and its own program agreed on 1162 random bodies. It found no false acceptance, 2 medium and 2 low
findings. Two are corrected: the checks calculate each face one time, and a rib lower than 0.003 mm can end on a wall. A part of the first one stays: on a plate
with ten round holes, 23 ribs take 3 s and 60 ribs take 5 s, because the exact numbers of 10,000 small faces are slow. The target of 1 s is not met there.
Nobody else read these last corrections.

The phone was not measured, and the app was not started by hand. This task did not read a run of main. New tests: 28. New diagnostic codes: 7. Open entries: none.
Open findings: 0 critical, 0 high, 2 medium and 1 low, in the task and in `docs/limits.md`.

## v0.688 — A command makes a box or a cylinder hollow, and the walls keep their thickness (B4.1, TASK-1210)

The command `HollowBody` exists for the agent and for the command line. The window has no button for it: this is row B4.4.

- The person gives the thickness and the open faces. `keep` says if the outside stays, or if the body becomes the space.
- The walls keep their thickness after a change of size, an undo and an open. An impossible size keeps the last good shape with a fault, and a
  check of this body gives no answer.
- The volume of a cylinder comes from its two circles, not from their 64 facets.
- A closed space, two separate walls, a space that is too small, and a body that is not a whole box or a whole cylinder are refused with the reason.

Proofs, on Windows only. Each case of row B4.1 gives its answer: 104 x 64 x 32 mm outside with walls of 2 mm has exactly 32,992 mm3. A second
calculation with cells agrees on 800 random boxes. Sixteen planted faults of sixteen make a test fail.

Another agent reviewed the row and calculated HOL-H05 and HOL-H08 again. Its own program agreed on 272 hollow bodies. It found 4 low findings, and all are
corrected: a thin wall far from the origin is now refused, and the texts say three things that were not written. Nobody else read these corrections.

The app was not started by hand. This task did not read a run of main. New tests: 40. New diagnostic codes: 2. Open entries: none.
Open findings: none.

## v0.689 — A joint holds, slides and comes to its stop at the true instant (S2.5, TASK-1620)

The app looks and works as before. No program uses this code yet: the query of S3.6 calls it.

- A joint can have a dry friction, with one value at rest and one in motion, and two stops. A joint that holds has the speed 0 exactly.
- The step finds the instant of a turn, of a start and of a stop itself, and cuts itself there. A shock takes the speed of the joint, and the module gives its
  instant, its speed and its lost energy.
- An effort that passes the hold value between the two ends of a step, and comes back, also starts the joint.
- A friction or a stop that nobody knows gives no number. More than 8 cuts in a step, or an instant that the search does not find, gives a reason and no number.
- The time of each step comes from the start of its part. It added up before, and it could miss the instant of an order by a small error.

Section 3.8 of `docs/design/sheets/pieces-reliees.md` changed: how the step finds a start, what a cut cannot see, how the joints that hold are found, and why
the solver of S7.1 is a judge here and not a part of the step.

Proofs, on Windows only. MOT-04, 05, 17, 20, 21, 22 and 49 give their answers. A second calculation with another method agrees on 700 random machines, and the
program of the reviewer on 2,200 carts and machines and 1,800 peaks of a push. Of 166
planted faults, 130 make a test fail. The other 36 change only a rounding, the speed of a search, or a check that another check repeats.

Another agent reviewed the row and calculated MOT-20 and MOT-21 again. It found 2 high and 2 low findings: a joint stayed when it had to start, because the
rate of an effort left out the speeds; a peak between the two ends of a step was not seen; the time of the steps added up; and hits that come faster and faster
give no number. The first three are corrected. A test of this correction then found that an effort that changes its sign in the step hid its peak, and this is
corrected too. The second look found no critical and no high finding, and 1 medium one.

One fixed hash is in a unit test, and the pipeline compares it on three systems after the merge. Android : pas encore vérifié (S3.12). The app was not started by
hand. This task did not read a run of main. New tests: 44. New diagnostic codes: 0. Open entries: 8 of 15.
Open findings: 0 critical, 0 high, 1 medium and 1 low. Medium: when the peak of an effort is within 1e-4 of the hold value, or when a speed almost comes to 0, the
number can be the one of the other side. The query of S3.6 must calculate with the two limits of the friction. Low: joints that hit their stops again and
again, in a shorter and shorter time, give no number.

## v0.690 — The rounds of one step meet at a corner (B3.3, TASK-0668)

The window shows no change. An agent and a script can round the twelve edges of a box in one step (ADR-0304 item 10).

- Two edges of one `RoundEdges` with a common corner meet on a mitre. Three meet on an eighth of a ball with the radius of the step.
- A box of 100 x 60 x 30 mm with twelve rounds of 3 mm has 178,568.28 mm³ true. `GetMassProperties` gives this value and its centre.
- The STEP file holds 6 planes, 12 cylinders and 8 balls for this box. A mitre is one ellipse. When a later cut goes through one round, the rounds and
  balls that touch it stay planes, so the shell stays closed.
- The rounds and the balls follow a new size of the body, and a save with an open makes them again.
- A turned body with two or three edges at a corner goes to a STEP file. The file joins the corners that are one point of a double, when the solid stays the
  same. `ChamferEdges` had this fault since v0.672: the export refused such a body.
- A hollow in the ball refuses the step with `E-EDGE-NO-ROOM`, also when each round alone has room.
- Not covered: two radii at one corner, and an edge that ends at an earlier round. They are refused with their reason.

Proofs, on Windows only. The cases of B3.3 give their answers, and the old projects open with the same design. Twenty-five planted faults of twenty-five make
a test fail. A second calculation adds columns of matter in random boxes and gives the same volume and centre.
The app was not started by hand, no other program read the STEP file, and this task did not read a run of main. Tests: 33 more. New diagnostic codes: none.
Open entries: none new. Open findings: none.

## v0.691 — The checks no longer say "good" for the known bad objects (B1.5, TASK-0667)

Eight bad objects had the word "good", and one good object had the word "refused". Each one has its right word now (ADR-0305).

- A body with no measured wall is "not verified". A sharp edge of 60 degrees or less, a solid that holds by an edge or a point only, or
  a notch whose tip is at 0.01 mm or less from the other side, is never "good". This corrects the finding E291 of `docs/reviews/2026-12-25-b-codebase-review.md`.
- A screw holds with one whole turn of thread in one closed part of a hole. A tapped hole that is open on a side, and two screws that cross, are "not verified". Material beside the axis blocks its head or its shank. A round bar on the axis is no hole, which
  corrects the first half of R-0110.
- A tool needs a straight way from outside to its place. With no such way, the answer is "not verified".
- The order of assembly has a word: "pass", "undecided" or "fail". A part that slides with no gap, and a screw that cannot leave first, give "undecided".
- The rounding of a number does not make an overlap in this check any more.

Some good designs are "not verified" now: a wedge, a drawn slide with no gap, a tool that must come with a tilt, and a screw that a later part covers.
Not covered: a countersunk head in a hole with no countersink is still "good" (R-0111), and the calculation of the screws, the tools and the order (B5).
The gap of two round parts (E290) is the next task of lane S.

Proofs, on Windows only. Seven judges compare the rules with a second method on random objects. 50 planted faults of the code each made a test fail.
The app was not started by hand, and no phone ran it. This task did not read a run of main. Tests: 56 more. New diagnostic codes: none.

## v0.692 — The word of a gap holds for the true round faces (P0.504, TASK-0811)

`CheckInterference` and `CheckWallsAndGaps` no longer say "pass" for two round parts that touch (E290, ADR-0403). The app draws a round face with 64 flat faces, and the
two checks compared the limit with the gap of these faces. For a shaft of radius 100 the error is 0.12 mm.

- One function, `GapLimit`, gives the word of a gap for the two checks. "Pass" needs a true gap at the limit or above it, "fail" needs one below it, and each other pair is
  "undecided".
- The error goes with the face that is near. Two flat faces keep their word beside a large round face. The axis or the centre of a round face decides when it can.
- The error is larger at the sharp edge of a cut round part, and where a round comes out of a flat face at a small angle. The checks count it there (`CutRoundEdge`).
- A thin wall or a corner that the true hole removes gives "undecided", and not "fail".
- The item of `CheckWallsAndGaps` is now the pair with the worst word, and not the pair with the smallest drawn gap.
- A gap on its limit passes in `CheckInterference` too (E282).
- An excluded body has no gap check, and a function that names it does not count in `CheckFits` (E283). An overlap with it stays in the list of `CheckInterference`.
- A wall of 0.01 mm or less does not pass (E292). The row B1.5 corrected it, and a test now holds it.

What stays: the number of the gap is still the gap of the drawing, and an STL model has the word of its triangles. One false "pass" stays, and `docs/limits.md` names it:
a round surface that comes out of a flat face by less than its error, where the drawing is all inside. The wall limit beside a round hole still uses the drawn facets.

Proofs, on Windows only. Another agent looked at the row four times and found five false words, and all are corrected. It accepts ADR-0403. Its judge compared the last code with
about 7,400 random parts: one false "pass", which is the named one, and no false "fail". Only 12 of these parts were balls. Cones and tori had no random test.
One rule has no test of its own: at an inner edge, the rule of the corner gives the same distance in each case that we tried.
The app was not started by hand, and no phone ran it. The run of main at v0.689 is green on the three systems. Tests: 43 more. New diagnostic codes: none. Open entries: none new.
Open findings of `docs/reviews/2026-12-25-b-codebase-review.md` that this row closes: E290, E282, E283 and E292.

## v0.693 — The window has the tool "Fonction" and three counts for the gaps (B1.6, TASK-0669)

A person can now give the function of a gap in the window and read the answer of the check, on the PC and on the size of a phone (ADR-0306).

- "Fonction" is on the ring and in the command line. The person touches two faces and chooses one of eight functions. The window sends the same `AddFit` or
  `SetFit` as an agent. For four faces, the app shows the opposite faces that it found with their widths, and the person accepts them or touches them.
- The list says "Jeux :" with the counts of good, refused and not verified, then "Autres contrôles : pas lancés". The good count is green only when the check
  ended for this document and each line is good. A touch opens the lines, and a line opens its card.
- "Poser" gives a function to all the contacts in one group, and one Undo removes it.
- The words "all correct" went away from the status line and from the panel. This amends ADR-0229.

The window now sends 47 of the 81 commands and 16 of the 40 queries. "Lock the rotation", "never touch" and the removal of a function stay with the agent.
On a PC, a ring with no room does not show "Fonction" with no selected face. The command line has it.

Proofs, on Windows only. Twenty planted faults of the code each made a test fail. Eighteen pictures, nine on each size, were looked at on a low scale.
The app was not started by hand, and no phone ran it: row B1.7 does this. This task did not read a run of main. Tests: 65 more, and one of them needs a
Vulkan device. New diagnostic codes: none. Open entries: none new. Open findings: none.

## v0.694 — Three kept lids go from the scenario to the words on the screen (B1.7, TASK-0670)

Milestone 1 ends. A box and its lid now have three kept forms. The scenario harness checks each one (`LidCase`), and the tests of the window build the same
three lids. A gate refuses one file for two test projects, so the lid has two builders, and each side holds the same gaps.

- A lid of 62.87 mm in a slot of 63.2 mm: "2 bon", in green. The gap is 0.33 mm.
- A lid of 63.10 mm: "1 refusé", in red. The card says "Refusé. Trop serré de 0,04 mm".
- The good lid with no function: "1 pas vérifié". The window asks if the two parts rest on each other. It never says "good".

The scenario harness has a new kind of criterion, `FitsAre`, and three fixtures: "lid-good", "lid-rubs" and "lid-no-function" (ADR-0244).
The tests hold each French text of the list, on 1440 × 900 and on 384 × 823. The pictures showed one fault: on the phone, the card of a lid covered
the line "Autres contrôles : pas lancés". The card now leaves the counts free on these two sizes, and a test holds it.
On a smaller phone (360 × 740), the card docks and the counts do not show while it is open. On a phone on its side, the question of a contact covers them.

What stays: the words "Extrude · correct" stand in green above a lid that is refused (R-0112), and the old parts of the window are still in English.
**Not tried on the phone** ("Pas essayé sur le téléphone"): no phone was on the cable. Step 19 of `docs/android-test-sheet.md` gives the test.

Proofs, on Windows only. Eight planted faults each made a test fail. The app was not started by hand. This task did not read a run of main.
Tests: 12 more, and one of them needs a Vulkan device. New diagnostic codes: none. Open entries: R-0112. Open findings: none.

## v0.695 — A drawn contour becomes hollow, with its rounds (B4.2, TASK-1211)

`HollowBody` accepts an extruded contour with its arcs, and a box or an extrude with the rounds of its edges (ADR-0608, which amends ADR-0607). The command has no new field.

- The inside radius is the outside radius less the wall, and the outside radius is the inside radius plus the wall. Each arc and each ball keeps its centre.
- An outside radius that is not larger than the wall gives a sharp corner. The warning `W-HOLLOW-SHARP-CORNER` says the radius and the wall.
- The volume, the centre and the STEP file have the true arcs and balls.
- The walls are refused, with the reason, when they leave no space, when a side is too short, and when a round is on an edge of the open side and the wall is not thicker than it.
- A new size that makes the step impossible keeps the last good shape with a fault. Then the checks give no word "good".

What stays: a chamfer, a hole, a second body and a copy of an extrude are refused. An arc must touch its two neighbours with no corner. A new size that makes a corner sharp gives no new
warning. A box with twelve rounds takes one to three seconds, and up to 30 when it is turned before the hollow.
`CheckWallsAndGaps` stops at its work limit for a box with eight rounds, and gives no verdict. The window comes with B4.4.

Proofs, on Windows only. A second calculation, with distances and no contour, judged 556 random contours. 21 planted faults of the code each made a test fail.
The app was not started by hand, and no phone ran it. This task did not read a run of main. Tests: 42 more. Another agent accepts ADR-0608; its four low findings are corrected. New diagnostic codes: `W-HOLLOW-SHARP-CORNER`.

## v0.696 — The walls stand in the one list of the checks, with a limit and its source (B2.4, TASK-0671)

The list of the window is now "Contrôles :". It counts the gaps and the thinnest wall of each printed part (ADR-0307).

- A requirement can have a measure (`wall`) and a source. `CheckWallsAndGaps` then takes its value as the limit by itself, for the parts that it names, or for
  each printed part. An older file has neither field and opens with the same design. A named requirement
  with no measure keeps its rule, but near a round face its word can become "undecided".
- An estimate, an assumption and a failed test never give "good". They can give "refused". Beside a round face, the word holds for the true round.
  These rules are for a requirement with the measure. The wall of an STL body never gives "good" by such a limit.
- A wall of 1.0 mm for a limit of 1.2 mm: "Refusé. Trop mince de 0,20 mm", with the source of the limit. A touch on the line selects the part, and two red
  marks show the two points of the check on its two faces.
- With no limit, a part is "pas vérifié", with its thickness. A good lid is thus no longer all green before an agent gives the limit.
- "Extrude · correct" left the rows of a part, and R-0112 is closed. The text of a card has 17 pixels. No text goes under the bar of the open list, and on a
  screen that is too narrow the title of the counts leaves, so no word is cut.

What stays: marks for the walls and the gaps only, which the row permits. The window has no field for the limit: the agent gives it. The other checks
get their lines in their rows. Each command starts all the checks again (R-0113).

Proofs, on Windows only. Twenty-one planted faults each made a test fail. The pictures of the two sizes were read. The app was not started by hand, and no phone ran it.
This task did not read a run of main. Tests: 18 more, and one of them needs a Vulkan device. New diagnostic codes: none. Open entries: R-0113. Open findings: none.

## v0.697 — More rows can start while the window is made (P0.505, TASK-1212)

The owner asked on 2026-12-25 if work can go forward while the window is made. The plan and the tool of the lanes change, and the app does not (ADR-0291, items 6 and 7).

- The tool permits the answers of the first four blocks with work, in place of three. B3 and B4 have one row left each, and both rows wait for the window. So B5.0 can start.
- The owner freed seven far answers by name: B7.0 with no end, and B9.0, B10.0, B17.0, S8.0, S9.0 and S10.0 until 2026-12-27 at 09:00 UTC. In `lane.js next`, each other
  free row of the list goes before them.
- The new row B3.5 has the commands `SetChamfer`, `SetRound` and `RemoveFeature`. B3.4 keeps the window. B6.3 needs B3.5 and not B3.4. The plan has 339 rows.
- The typed mass (S3.1) needs S2.2 and not the judge of the motion (S2.7). S3.2 and S3.3 now name S2.7.

What stays: the number four is fixed. A block whose last row waits for a row that is not finished still keeps its place. The cases of B3.5 are in `edits.json`, which names them B3.4.

Proofs, on Windows only. `check.js` finds no fault in the new plan. Each planted fault of the number, of the names, of the end date and of the order made a test fail.
This task did not read a run of main. Tests: one more, and two changed. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.698 — A motor follows its order, or the calculation says why it cannot (S2.6, TASK-1621)

The app looks and works as before. No program uses this code yet: the query of S3.6 calls it.

- A joint can have a motor, with its line of effort and speed, its rotor, and a transmission that loses effort in the two senses. A motor that nobody knows gives no
  number. A voltage with no row in the data sheet has no word.
- An order goes to a place in a time, holds a place, or releases the joint. The motor follows it as far as it can.
- The calculation compares the motor with its rated effort, its protections and the lag that the person accepts. Without an accepted lag, the word is "depends".
- The runs use the low and the high value of each number that is not exact, in each combination. When two runs give different words, the word is never "good", and the
  calculation names the number that decides. With more than 10 such numbers, the word is "not verified".
- The caller gives the instants of the sudden changes of an outside force, and the shortest time of a push. The runs then see a push of 3 ms.
- A search gives the shortest time of a move and the largest rotor.

Sections 3.10, 3.13 and 4 of `docs/design/sheets/pieces-reliees.md` changed. The two runs of the first text, all numbers good together and all bad together, can miss
the bad side: each combination now has its run.

What stays for S3.6: one motor that drives several joints with a loss, an order that waits for a part or for a sensor, and a program with several motors. S3.6 must
read the times of the outside forces in the forces themselves. A caller that says that there are none can get a false "good".

Proofs, on Windows only. MOT-08 to 14, 23 to 26, 28, 32 (its motor), 35 to 42, 46, 48, 50 and DAT-101 to 103 give their answers. The search with a loss agrees with a list of
all the states on 9,000 random machines. A second way agrees with the words on random efforts and on all the corners of random numbers. Fifty planted faults each
made a test fail.

Another agent reviewed the row. It found 4 high, 4 medium and 2 low findings: a short push was not seen, the state of the numbers was lost, two runs were not
enough, and a peak of the effort fell between two points. The second look found 1 medium one: a release at the end of the program gave no word. All are
corrected, and each has a test.

One fixed hash is in a unit test, and the pipeline compares it on three systems after the merge. Android : pas encore vérifié (S3.12). The app was not started by
hand. This task did not read a run of main. New tests: 74. New diagnostic codes: 0. Open entries: none new. Open findings: none.

## v0.699 — The answers of "ready to make" exist before their code (B7.0, TASK-1215)

`Design.Tests/Making/Cases/` holds 33 cases: M7-1 to M7-30, DAT-112, DAT-116 and FIT-106. They have 409 answers, each with its formula, and 105 planted
errors. No code reads them yet. The rows of B7, and B8.4, read them and must not change them.

- The 117 widths IT6 to IT14 were read in ISO 286-1:1988, and the general tolerances in ISO 2768-1:1989. Both were read in the free Indian copies of the standards.
- The present edition of ISO 1173 is 2001. Its text is not free, so the sizes of the bit and of its socket keep the mark "edition 1975".

A second agent calculated 274 numbers and 60 words apart, before it opened the cases. All the numbers agree, and 59 words. The last word is "not-verified" on a
press of a pin, and the rule of the sheet gives it. The review found four planted errors that did not follow from their fault, and one false "good".

The sheet had two false "good", and this row corrected them. At layers of 0.16, a groove of 2.44 is at the middle of a layer: "depends". For the slanted lip
(M7-29, row B8.4) the class counted for the widths and not for the heights: with IT11 at layers of 0.08 it is "depends", and with IT9 it is "good".
`docs/design/order.md` still has the old "bon" in the line of B8.4, and this row could not change that file.
The planted error "two different bands" of M7-5 changed no number, so the case has one more pair that shows it.

What stays: section 7.8 of the sheet gives two words for a pocket of IT11, and the case keeps "refused". IT14 has no width at 1 mm or less. The data sheets of
the makers in DAT-112 were not read again. The exact texts of M7-17 and M7-27 come from the rules of the sheet.

Proofs: a script compared each number with the sheet, and each planted error misses its answer. No test was added. This task did not read a run of main.
New diagnostic codes: none. Open findings: none.

## v0.700 — A person can type the mass of a body, and one query gives its inertia (S3.1, TASK-1622)

`SetBodyMass` keeps the mass that a scale gave, in grams, with its low side, its high side, its state and its source. `GetInertia` gives the mass, the centre
in mm and the inertia in kg.m2 (ADR-0805). The point of the inertia is the centre of mass, and its axes are those of the document.

- A typed mass wins over a calculated one, and `massFrom` says which one it is. With no material and no typed mass, the answer is `not-verified`, with no number.
- A material gives the density. With the filling `full`, the answer has a low side, a typical number and a high side. With a percent, it has the two sides only.
  With no filling, the low side is 0.
- A move keeps the typed mass. After another change of the shape, of a known material or of a known filling, the number stays, but its state is `supposed`.
- A union has no typed mass. An instance uses the mass of its source, until it has its own.
- `reasons` says each thing that is not sure. Only an empty list says that each number is sure.
- The mass is two optional fields of `MakingRecord`. Each kept old project keeps its bytes and its design.

What stays: the inertia supposes the same matter at each place, and `reasons` says it for a print. The low side holds when each place has at least the typed
filling. A volume from flat facets can be a little too small. The window has no place for the command and the query: an agent uses them.

Proofs, on Windows only. MOT-15 gives its answer from a material and from a typed mass, before and after a turn. A second calculation with exact decimal numbers
agrees on 40 random bodies. 39 planted faults each made a test fail. Another agent accepts ADR-0805. It found 3 medium and 2 low findings, and all are
corrected: a moved body with a fault had a sure mass, a supposed density gave no reason, and the material of an instance removed the mass of its source.
The app was not started by hand, and no phone ran it. This task did not read a run of main. New tests: 32. New diagnostic codes: `E-MAKING-MASS-INVALID`.
Open entries: none new. Open findings: none.

## v0.701 — Box 1 and the hinge box exist as files, with their answers (B5.0, TASK-1213)

`Design.Tests/Objects/Cases/` holds box 1, the hinge box and a thick bar. The tests make each one with the commands of today. The app does not change.

- Two agents calculated each size and each answer apart, before the program saw a file. The program finds the same volumes, sizes, walls and gaps.
- The first set of faults of `docs/design/objects.md` is there: 13 for box 1 and 6 for the hinge box, with two controls: one stays good, and one depends. Ten faults get
  their word or a new line today. The other ones name the row that brings their word.
- `today.json` holds each word of a good file that is not "good", with its row. When a row is done, a test fails until its words left that list.
- Box 1 today: one touch "undecided" (its function judges it), the order stops at its work limit (B5.1), the travel stops at the bump (B5.5).
- The hinge box today: the pin in the base "not verified" (B11.16), 31 pairs beside a round face and two edge contacts "not verified" (B5.8), three kinds
  of touch "undecided", the order (B5.1), and the travel, which counts the closed rim as a contact (B5.11). No screw is in the two objects, so the
  checks of a screw and of a tool have nothing to judge.
- DAT-106 to DAT-110 give the catch with the sizes of the made part. A bar of 10 mm filled at 10 % gets "not verified" and no number.
- Three numbers of `objects.md` and one count of `order.md` were wrong. They are corrected.

What stays: no row names the lines that go to B5.8 here: round faces, edge contacts, tipping, balance, the bag, and the smallest size of a bought part. The travel of the two good files stops at a contact, so it proves nothing before B5.5 and B5.11.

Proofs, on Windows only. Planted errors in the files each made a test fail. Another agent calculated two cases again and found four medium and four low findings.
All are corrected. The app was not started by hand, and no phone ran it.
This task did not read a run of main. New tests: 31. New diagnostic codes: none. Open entries: R-0114, a pressed pin can be refused because of the direction
of its round step. Open findings: none.

## v0.702 — An outside judge confirms the motion of the linked parts (S2.7, TASK-1624)

`eng/mujoco-judge` runs MuJoCo 4.2.0 on this PC, at the pin of ADR-0600. It writes `eng/judges/cases/motion/results.json`. A normal test compares our motion
with these numbers. The quick check and GitHub do not run the judge. `Design.Mechanics` and the app do not change.

- Our numbers agree with the judge in the 16 machines: at most 0.1 % on an effort and 1 % on a free motion. Each case runs at two steps, and a result that
  changes too much with the step is "not decided". An absent program, or another version, gives "not run".
- MuJoCo has another friction, softer stops and no loss in a gear. A block that holds is thus judged by the formula only. Section 8 of
  `docs/design/sheets/pieces-reliees.md` gives the cases, the differences, what goes into the hash and the times.
- Five motions hold their hash (case MOT-34). The tests read them on Windows here. GitHub reads them on the three systems after the merge.
- Speed on this PC, in Release: 12, 45 and 88 microseconds for one step of 1, 2 and 18 joints. Three seconds of motion take 0.02, 0.04 and 2.7 seconds.
  Not tried on the phone.
- The gate of the unused code (ADR-0292) counts a program of a judge as a judge: an item that only a judge uses is refused.

What stays: 200 random machines were compared by hand. 144 agree, 53 differ and 3 are not decided. Of the 22 worst, run again with a stiffer stop, 17 agree,
3 differ less and 2 are not decided. 34 were not run again. R-0702: with 8 cuts of a step, 8 of 100 random machines get a reason and no number.
`Design.Tests/Mechanics/Cases/MOT-34.json` still says that the sheet does not give the content of the hash. The sheet gives it now. This row cannot change
that folder, so the next row that opens the file corrects it.

Proofs, on Windows only. Eight planted errors in the module each make a test fail. Another agent calculated two cases and seven more motions again, and found
four low findings. Three are corrected, and the fourth is the sentence of MOT-34. The app was not started by hand, and no phone ran it.
This task did not read a run of main. New tests: 36. New diagnostic codes: none. Open entries: R-0702. Open findings: none.

## v0.703 — The third codebase review of 2026-12-25 is a record (P0.506, TASK-1218)

A person sees no change. Three agents read the change from v0.682 to v0.702. `docs/reviews/2026-12-25-c-codebase-review.md` holds what they found.

- No finding is critical or high. Of the 32 findings that were open, 6 are fixed, and E290 is in them.
- Four functions of the motion can give a false "good" (E300 to E303): a supposed mass, a hold at the end, a protection below the rated effort, and a gear. Nothing
  in the app calls them yet. They need their correction before `CheckMotion` (S3.6) gives a word.
- A hollow that keeps the inside moves a jointed part, and no message says so (E299). It is the fault of E298, and larger.
- Three false or lost sentences are corrected. The window uses 17 queries and not 16. The page of the owner says again that the calculation finds the pushes of the ground.
- The records before v0.682 left: 84 entries of this ledger, 82 tasks, two reviews, R-0112 and the old rows of the roadmap. `docs/INDEX.md` says how to open them.

The app was not started by hand, and no phone ran it. The run of `main` at c22b41cf (51834437138) is green.
New tests: 0. New diagnostic codes: 0. Open findings at v0.702: 0 critical, 0 high, 15 medium and 17 low.

## v0.704 — A chamfer and a round change, and a step leaves the body (B3.5, TASK-1214)

An agent changes the edges and the size of a chamfer or of a round, and takes a step out of a body. The later steps follow (ADR-0609).

- `SetChamfer` and `SetRound` hold the full new list of the edges and the new size. A state that cannot be is refused with the reason of the first command, and
  the step keeps its state.
- `RemoveFeature` takes out a `Hole`, a `ChamferEdges`, a `RoundEdges`, a `RepeatShape` or a `HollowBody`. The step stays in the history with the state
  `removed`, and the body keeps its identifier. B6.3 uses the same command for a repeat.
- `E-FEATURE-NOT-REMOVABLE` refuses a step whose face has a reader: a later step, a joint, a screw, a fit or a requirement. The message names the reader.
  An edge stays in the list of a chamfer or of a round when a joint, a screw, a fit or a requirement names its face.
- A step on a body of `MakeIndependent` changes and leaves too. Before, each edit after such a body gave a fault. The rebuild now makes the kept shape again.
- When a later step cannot follow, the change applies and the body gets its fault, as for the size of a box.
- `GetFeatures` gives the size and the edges in effect of a chamfer and of a round.

What stays: the window has no place for the three commands (B3.4), and its list of the steps shows a removed step as each other one. Two radii at one corner stay
refused. A person cannot put a removed step back, except with an undo.

Proofs, on Windows only. RND-31 to RND-35 and RND-57 to RND-60 give their answers. A second project without the step agrees with each removal, for the volume, the
box, the centre and the flag of the true circles. Thirty-two planted faults each made a test
fail. The review found that each change after a `MakeIndependent` gave a fault, and that an edge could leave under a joint with no word. The two are corrected.
A test of P0.501 made its body with a fault from the old error of `MakeIndependent`. Its backend now loses the triangles of an operand.

The eight old projects open with the same design. This task did not read a run of main. New tests: 35. New diagnostic codes: `E-FEATURE-NOT-REMOVABLE`.
Open entries: none new. Open findings: none.

## v0.705 — The window has five spaces, one bar of tools and "Plus" (B2.7, TASK-0672)

The new window shows for the first time (ADR-0308). The pieces are `SpaceBar.cs`, `SpaceTools.cs`, `TopBar.cs`, `PartsList.cs` and `ViewControls.cs`.

- Dessiner, Assembler, Animer, Vérifier and Fabriquer. A PC has them in the top bar, and a phone along the bottom. Vérifier opens the list of the checks, and
  Fabriquer the list of the parts. The device keeps which lists are open.
- One bar gives the tools of the space: 8 places on a PC, 5 on a phone. "Plus" gives each other tool, with a field that looks in the five spaces.
- Each command of the window has one home, and a test holds it. A tool that does not exist is not drawn. A tool that waits is quiet and says for what.
- Back of Android and Escape close one thing at a time, then go to Dessiner. On the start screen, Back does not close the app.
- The ring of a part with no selection, the path line, the old panel and the four lines of the state left. The top bar says only what does not hold or is not known.
- The gate of the texts refused a correct piece when it did not know the type of one value. It now follows the values of that call only.
- The line that says what depends on a part is now in the two languages.

What stays: the ring, the gestures, the keys of the spaces and the eye of each line are row B2.8. A selected body, a sketch, a sheet, a section, an image and a
proposal still show the older parts, in English. On a phone they can lie over the part. Animer has no tool yet.

Proofs, on Windows only. Sixteen planted faults each made a test fail. The pictures of the four sizes were read. The app was not started by hand, and no phone ran it.
This task did not read a run of main. Tests of the window: 1330, which is 62 fewer, because the older parts left with their tests. New diagnostic codes: none.

## v0.706 — The expected answers of the strength of a whole part exist before their code (S8.0, TASK-0812)

`Design.Tests/Mechanics/Cases/Solid/` holds 20 files: the cases 23 to 39 and 41 of `docs/design/sheets/resistance.md`, the clamp, and the clamp with a thin
back. Case 40 is a real measure and has no file. No code of the calculation exists yet. Each answer says if it is a formula, a published value, a calculation
with no outside judge yet, or a rule.

- Two agents calculated 71 numbers apart, each one with its own program. The 71 agree inside their tolerances. CalculiX judges the largest ones in S8.13.
- The sheet is wrong two times, and the files keep the calculated numbers. Three agents agree on the second one, and two on the first one.
  - Case 36: the movement with no grid error is 0.2194 mm, not 0.2182 mm. The grids of the sheet do not cut each brick of the thin walls in two, and their
    error bar does not contain the answer. The file adds three grids where each brick is cut in two. Row S8.3 must use such grids.
  - Case 27, free lid: the factor is 1.042, not 1.146. The law takes 1.7, so no word changes.
- `ExpectedCaseFiles.cs` holds the rules that the files of the ground and of the solid share.

What stays: nobody calculated the turned bar in a grid again (case 29), or the error of 0.13 (case 25) and the 64 sides (case 30). Their files say so. The sheet
`resistance.md` still has its two wrong numbers: this row cannot change it.

Proofs, on Windows only. Eighteen planted faults in the files each made the test fail. Another agent calculated six cases again and found two medium and eight
low findings. All are corrected. The app was not started, and no phone ran it. This task did not read a run of main. New tests: 1. New diagnostic codes: none.
Open entries: none. Open findings: none.

## v0.707 — A machine moves on the ground, with contact and a free base (S7.2, TASK-1623)

`Design.Mechanics/Ground/` has `GroundMachine`, `GroundStep` and `GroundRun`. No query and no window uses them before S7.12.

- A group of linked parts can be free: its first part has six speeds more. The turn moves with one step of a quaternion, `UnitQuaternion.Turned`, which S11.7
  uses again.
- A corner or a ball touches a plane with no edge: the floor, a floor that moves, or a face of a part. The pushes, the friction of the joints and the motors
  are in one solve.
- The step finds the instant when a point comes to its plane, also when the point goes in and comes out in one step.
- `GroundRun` calculates three times or more, with smaller and smaller steps. A number that did not settle, an unknown value, or an energy with too large an
  error gives no number. The word is then "pas vérifié".
- A landing has no bounce, so a run with a landing gives no number before the shocks of S7.9.

The cases GND-01, 02, 07, 09, 11, 32 and 34 have their answers. The long ones run in `eng/long-cases`. Section 6 of `docs/design/sheets/sol-chocs-marche.md`
has the rules that changed.

What stays: the stops, the springs, an outside force and an order that jumps go to S7.12. The shapes go to S7.3. A free body that turns fast can touch the floor
by less than 0.1 mm with no landing (3 of 175 random bodies). R-0702 does not change: this row does not touch the cuts of the step of the held machines.
`Design.Tests/Mechanics/Cases/MOT-34.json` still has its old sentence on the hash.

Proofs, on Windows only. Each planted error of the task makes a test fail. Two rules have no test of their own: the correction of a point that carries no load, and
the check that a run with a fault gives no number to the comparison. Another agent calculated GND-07 and GND-34 again and ran thousands of random machines. It
found three high, one medium and one low finding, and each one is corrected. It tried the third correction before this task took it, and nobody read
the final text of that correction again. Android : pas encore vérifié (S3.12). This task did not read a run of main. New tests: 31. New
diagnostic codes: none. Open findings: E295, low, in `LinkedParts.cs`, a file of this row. The last review gives it to S3.6. The check refuses the bodies of 43 tests of the
motion and the motors, and one of these tests holds a fixed hash. S3.6 must give those bodies an inertia that a body can have.

## v0.708 — A row of ribs changes, leaves and follows (B6.3, TASK-1219)

An agent changes a row of ribs after its command, and removes it. The row and the later steps run again (ADR-0606 items 11 and 12).

- `SetRepeat` holds the whole new row: the section, the size, the direction, the mode, the pitch, the count, the margins and the clearance. The row stays on its face.
- A row that cannot be is refused with the reason of `RepeatShape`, and the row stays as it was.
- `E-FEATURE-NOT-REMOVABLE` refuses a change that takes out a face with a reader: a joint, a screw, a fit or a requirement.
- `RemoveFeature` takes out a row. A second row then takes the free place.
- After a new size with no room, or after the loss of its face, a row keeps its last solid and has a fault. Each check of this body is refused until a change repairs it.
- `GetFeatures` gives the numbers of a row in `values`, and its shape, its section and its mode in the new field `choices`.

What stays: the window has no card for a row (B6.4). A row does not move to another face. A joint on a face of a later step can lose this face with no word
(R-0115), as after `SetBoxSize`. The change of a row makes it two times: 0.28 s for 60 ribs, against 0.18 s
for its first command.

Proofs, on Windows only. REP-2 after a new size and REP-21 with its removals give their answers. A project that has the last row from its first command gives the same polygons,
after random changes, removals and undos. A count by hand gives the same volume. Twenty-five planted faults each made a test fail. The review made
960 random edits with no wrong solid. It found that a joint on a rib under a roof could lose its face with no word. This is corrected.

The eight old projects open with the same design. This task did not read a run of main. New tests: 15. New diagnostic codes: `E-REPEAT-NOT-FOUND`, `E-REPEAT-ID-IN-USE`.
Open entries: R-0115, a joint on a face of a later step can lose this face with no word. Open findings: none.

## v0.709 — A body has a process and a direction down, and the app has the data sheets of the ways to make a part (B7.1, TASK-1216)

`SetBodyProcess` says how a body is made and which side of it is down (ADR-0610). `GetMaking` gives the two values of each body and the numbers of each process.

- The direction is fixed to the matter of the part. A move, a turn and a union keep it on the same side of the matter, and each length above 0 is permitted.
- A union of two bodies with two processes, or with two directions, has none. The app never chooses in the place of the person.
- An instance uses the values of its source, until it has its own. With its own direction, it follows a turn of its source.
- The data sheets have a second family, `process`. Its list `errors` says how much a made size can be wrong, for each range of sizes.
- The app brings six processes: the print before and after a measure, two machinings, the bought part and the other way. The last two have no number.
- The app brings five more materials: PETG Basic, PETG HF, 6082-T6, S235JR and C24. The two PETG have their own limits (DAT-112).
- The two values are optional fields of `MakingRecord`. Each kept old project keeps its bytes and its design.

What stays: no check reads the errors yet (B7.2). A copy with a mirror has no direction (B7.6). The grades of a desktop print and of a common shop are our
choices, and only a measure replaces them. No PETG has a side contraction, because its maker gives none. The window has no place for the command.

Proofs, on Windows only. The first part of M7-27 stays after a hole, a union, a change of a size, a save and a replay. A second calculation with quaternions
agrees with the direction after moves and turns. 41 planted faults each made a test fail. Another agent accepts ADR-0610, calculated M7-27 and DAT-112 again
and read the numbers of the sheets again. The grades of a print come from the abstract of a study, C24 from a book, and ISO 2768-1 from its Indian copy. It found
two low findings, and both are corrected: two parts in one place could lose their direction, and one limit of PETG Basic was rounded too high.
The app was not started by hand, and no phone ran it. This task did not read a run of main. New tests: 39. New diagnostic codes: `E-MAKING-DOWN-INVALID`.
Open entries: none new. Open findings: none.

## v0.710 — The movement of a held solid comes from bricks with 27 nodes and a direct solver (S8.1, TASK-0813)

`Design.Mechanics/Solid/` gives the movement of each node of a part that is held and pushed, and the force of each support. A part is a grid of straight
lines, and a brick is full or empty (`Grid.cs`). `Element27.cs` has the stiffness of a brick, `Front.cs` solves the equations, and `HeldSolid.cs` checks.

- The cases SOL-23, SOL-24 and SOL-34 pass. The grid of SOL-23 gives the same bits with 1, 4 and 16 threads, and a test holds their hash (SOL-39).
- There is no number when a piece of the part is not held, when two bricks touch at an edge or a corner only, or when the rounding is too large.
- The last reason is not in the sheet. Its section B4 says "held nowhere" for a pivot that is too small and for forces that do not balance. The code first
  counts the free movements of each piece. After that, these two faults come from the rounding of a very thin part, and this part is held.
- The program stops on the count, before the pivots. Thus no test reads the line of SOL-34 about the smallest pivot of a free cube.

What stays: no program calls the solver, and the app shows nothing. The kinds of supports and loads and the text for the person are S8.2, the error of the grid is
S8.3, stress is S8.6, and memory, speed and the stop are S8.9. A bar with one brick in its thickness was measured. When it bends, it has a number at a length
of 120 times its side, and none at 150 times. When it is pulled, it has a number at 500 times, and none at 1000 times.

Proofs, on Windows only. A second way, with sums over points of Gauss and a dense solution, gives the same movements on 24 random parts. An even stress gives
the exact movements on uneven bricks. 17 planted faults each made a test fail. Another agent calculated SOL-24, SOL-34 and the grid of SOL-23 again with its own
program, and the hash stays with each group of processor instructions off. It found one medium and three low findings, and all are corrected.
No phone and no emulator ran the hash. This task did not read a run of main. New tests: 15. New diagnostic codes: none.
Open entries: none. Open findings: none.

## v0.711 — The expected answers of "pull the shape" (B9.0, TASK-1220)

`Design.Tests/FreeForm/Cases/` holds one file for each case C1 to C19, C28 to C33, C35 and C37 to C40 of `docs/design/sheets/forme-libre.md`.
Each file has its inputs, its answers with a tolerance and a formula, and its planted errors. There is no code and no test yet.

- A new program of this row calculated the numbers from the rules of the sheet. It agrees with the sheet, with one exception.
- The exception is C17. The wall over the pockets is 6.032 and not "at least 6.09". The old number was at x = 90, and the pockets start at x = 89. The answer stays "good".
- The area of C12 is 227.13 mm2 on the mesh. The 228 of the sheet is on the ideal surface.
- C18 is a handle with six pockets only. With its recess, the waist of 30.0 leaves 1.0997, so the whole handle is refused. The sheet said "good" with no word on the recess.
- C35 measures the radius on level 6. The mesh of rule R1 gives 3.07, and the same Pli.
- C9 with no limit and C9 with a stopped search give "not-verified". C33 with no number gives "depends".
- C28 has no hash: the first code gives it. The 0.100 of the old wall rule, a planted error of C9, comes from the sheet, and nobody ran the old rule here.

A second agent calculated C8 to C14, C16 to C18, C30 and C33 with its own program: 59 numbers and 19 words agree. It had seen two numbers before (C12 and C17). It found
one high finding (the recess of C18), two medium and four low findings, and each one is corrected. C30 is by formula, not on a mesh. Android : pas encore vérifié. This task did not read a run of main.
New tests: none. New diagnostic codes: none. Open findings: none.

## v0.712 — The order check ends for box 1 and for the hinge box (B5.1, TASK-1217)

`CheckAssemblyOrder` now looks for the first place where a move can make a shared volume (ADR-0611). Before, it looked at each touch of the move.

| Object | Tests before | Prism | Search | Intersections | Time |
|---|---|---|---|---|---|
| Box 1, sharp, with its catch | 59,714,976 | 0 | 2,792 | 164 | 0.3 to 0.8 s |
| Box 1 with fault 1-C (closed front) | not measured | 0 | 2,966 | 173 | 0.3 to 0.4 s |
| Box 1 with no catch, rounds of 2.4 mm, 670 tiles | not measured | 43 | 4,369 | 26 | 1.9 s |
| Box 1 with no catch, rounds of 1.3 mm, 1,216 tiles | not measured | 29 | 7,027 | 26 | 1.9 s |
| Hinge box, 13 bodies | above 130,812 | 10,348 | 81,843 | 1,938 | 4.3 to 7.0 s |
| Hinge box with fault 2-F (closed pin) | not measured | 8,721 | 77,454 | 1,965 | 3.8 to 6.0 s |
| Limit | 100,000 | 100,000 | 200,000 | 100,000 | |

The PC was loaded at 68 to 99 % during the times. The travel of a slider keeps its way and its limit.

- Fault 1-C: the lid cannot move, in `+x` at 0 mm. The box with no catch and the box with rounds say "complete".
- Fault 2-F: the closed pin cannot leave the knuckle. A free pin leaves it.
- The good box 1 now says "fail": the stiff catch stops the lid at 0.565 mm. The good hinge box says "fail" because its pin is pressed in. Before, the check said nothing.
  B5.5 and B5.8 remove these two words, and `today.json` holds them.

What stays: fault 2-F has the same lines as the good hinge box until B5.8, so only two smaller tests separate them. The rounds of `objects.md` 4.1, with three radii at one
corner, cannot be made today (`E-EDGE-CORNER`), so the rounded boxes here have other rounds. The answers of the phone are not measured (B11.1).

Proofs, on Windows only. The old way and the new way judged about 9,650 random pairs in six directions: no false "free". In two cases the new way stops at
0 where the old one said "free", at the limit of the rounding. Twelve planted faults each made a test fail. Two others change only the speed, and no word.
Another agent accepts ADR-0611. It compared 48,480 stops with its own exact way and found no difference. It found one medium and one low finding, and both are corrected:
an overlap of bodies above 1e77 mm was "a rounding", also before this task, and two sentences of the ADR were too strong.
The app was not started by hand, and no phone ran it. This task did not read a run of main. New tests: 26. New diagnostic codes: none.
Open entries: none new. R-0114 stays for B5.8. Open findings: none.

## v0.713 — One script writes the closing lines of a row (P0.507, TASK-1222)

`eng/lane/close.js <row> <TASK-nnnn> <text file>` takes the next free version after the last entry of `origin/main`. It writes the entry of the ledger, the two
lines of `docs/roadmap.md`, the version of `docs/fr/ou-on-en-est.md`, the status of the task and, for a row of the plan, `done.json`. A second run replaces
the lines of the same task. When a place is missing, no file changes. `docs/design/order.md`, step 14, names the script.

Proofs, on Windows only: four tests, and three planted faults, each found by a test. The script closed this row again after a real rebase. New tests: 4. New diagnostic codes: none.
Open entries: none. Open findings: none.

## v0.714 — The gap between made parts has its word (B7.2, TASK-1221)

`CheckMaking` says if two parts go together after they are made (ADR-0613). It takes the drawn gap of `CheckFits` and the errors of the process of each part.
The calculation is in the new block `Design.Making`.

- Each line gives the gap between the best parts and between the worst parts, the size that decides, and how wrong each size can be.
- A value that is absent gives "not verified", and the line names it. The function `press` has its interval and no word.
- A face that hangs in a print at a gap has its own line. The object test of box 1 now asks it.
- `processId` compares another way to make a part, and it changes nothing in the project.

What stays: a height of a print has no word before B7.3, and a tilted gap has none. The window has no place for the query. With the sheet `desktop-print`, almost each gap is "depends"
until the printer is measured (B7.9).

Proofs, on Windows only: the cases of the row, 4000 random pairs with 25 choices of sizes and no false "good", a second way with `CheckFits`, and five planted faults.
Another agent reviewed the row: 1 high, 1 medium and 1 low finding, all corrected. A typed limit in the sheet of a printer made its parts bought ones, and a
limit with a condition gave its place to a grade. Each one could give a false "good".
The finding E287 is corrected in the register of names. The app was not started by hand. This task did not read a run of main.
New tests: 26. New diagnostic codes: none. Open entries: none new. Open findings: none.

## v0.715 — Fewer documents and lighter rules (P0.508, TASK-1223)

The owner decided lighter rules on 2026-12-25 (ADR-0614).

- Five documents left: the roadmap, the old plan, the review of the plan, the table of old numbers and the test sheet of STL.
  Git keeps them: `docs/INDEX.md`, section "The old documents".
- `docs/INDEX.md` has one line for each folder.
- A review by another agent is for a calculation, a gap or clearance, and the form of saved projects. Planted faults are
  for a calculation, at most five. A row needs a short task file and a short entry. An ADR is for a real choice.
- The review counter reads the phase in each heading. It refuses a phase with an unknown form. `ShippedGateTests` left.
- `close.js` does not write the roadmap.

The task file lists what moved from the roadmap. The app does not change.

## v0.716 — A long press opens the ring, and the keys follow the tools (B2.8, TASK-0673)

The older rings and the arc of the steps left the window (ADR-0309). A long press or a right click opens the ring of the tools.

- Each tool has one direction in the ring, and one key on the keyboard. The bar shows the key.
- A pull that makes a new collision warns and goes on. "Arrêter au contact" stops the pull of a pivot at the first new contact.
- "C'est voulu" keeps a pair. The pair then says "pas vérifié" and never "bon".
- Two taps show one part alone. A hidden part leaves a sign, and each line of the parts has an eye.
- The cards of a joint, a place and a removal are new pieces, and their texts are in the two languages.

What stays: the command field shows English hints until row B2.9. The rows of values of a body stay until B2.12. The steps of a body come back with B2.18.
A slider and a free pull do not stop at a contact. A pair with an STL part is "pas vérifié". On the phone, a number on the card of a check can break after its comma.

Proofs, on Windows only: the tests of the pieces, and pictures of the two sizes. By the rule of the owner of 2026-12-25, a window row has no reviewer and no planted fault.
Nobody tried the ring on a phone, and the app was not started by hand. This task did not read a run of main.
New diagnostic codes: none. Open entries: none new. Open findings: none.

## v0.717 — The hash of the ground starts from the same bits on each system (P0.509, TASK-0815)

The runs 51843911420, 51846691803 and 51847673357 of `main` were red on macOS: the hash of `GroundStepTests` (S7.2) was another one there. The fault was in the
test. Its scene finds the pose of the robot with `Math.Acos` and `Math.Atan2`, and their last bit can differ between systems. The test now rounds the pose to 1e-9 rad.

Proof, on Windows: one last bit in one result of `Math.Acos` gives exactly the hash of macOS, C6DEC57F358AB45E. Thus the calculation of the ground gave the same
bits there, and it did not change. The next complete run of `main` must show macOS green: this task did not wait for it.
New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.718 — A person can say where a solid part is held and pushed, and a bad question gets its reason (S8.2, TASK-0814)

`Design.Mechanics/Solid/Loads.cs` takes the supports and the loads of a part, and gives its movement and the force of each support, or one reason. A held face is
now a bed of springs, 10000 times as stiff as a layer of its smallest brick. The springs replace the held nodes of row S8.1, thus the hash of its solver is new.

- The supports are "fixe" (also for "collé au sol"), "posé" and "axe", which only push. A part can turn and slide on an axis.
- The loads are a force with a moment that is spread over a face, and a list of pressures for a later calculation of the air.
- The case SOL-34 passes with its text. For SOL-33, a force on one point gives no answer, and a brick beside a support gives no stress.
- The sums of the forces and the moments agree with the typed loads within 1e-6, or there is no number.
- Each reason has one sentence in French and in English. "Tenue nulle part" is for a part with no support. A part that can still move has another sentence.

What stays: no program calls this, and the app shows nothing. The grid has flat faces only, thus "axe" always gives a reason until the round holes of S8.4, and
the cosine pressure of a pin is for S8.4 too. A part that only lies on a table has no number, because nothing stops it from sliding. The error of the grid is
S8.3, and forces from a motion are S8.8. A thin blade that peels from a table needs up to 162 solutions, thus it is slow.

Proofs, on Windows only. A bar with a moment and a bar with a pressure move as the exact formula says. A plate on three pads, a plate that lifts from its fourth
pad and a bar with a pad under its end agree with the balance or the beam formula. Of 29 planted faults, 28 made a test fail. The other one is the limit of
the last check of the sums, a second net behind the check of S8.1. Another agent reviewed the code two times. It found four high faults: an axis that pulled, a
rounded edge that passed as an axis, separate points that passed as a face, and a plate that nobody could hold on its rim. All are corrected.
New tests: 20. New diagnostic codes: none. Open entries: none. Open findings: one low, in the task file.

## v0.719 — A project keeps a motor, a spring and a transmission, and a joint can wait (S3.2) (S3.2, TASK-1626)

- **What exists.** `MotorRecord`, `SpringRecord` and `TransmissionRecord` in `Design.Contracts/Mechanics`, with an add, a set and a remove command for each,
  and the queries `GetMotors`, `GetSprings` and `GetTransmissions`. Their word is `depends` or `not-verified`, never `good`. The new code is `E-MOTOR-INVALID`.
- **The joint that waits.** `AddJoint` and `SetJointState` take the state `waiting`. Such a joint places nothing and closes no loop. `CheckTravel`,
  `CheckPoses` and `CheckEnvelope` name it in `waitingJoints`. They name in `transmissions` each transmission that they do not follow. A travel with no contact
  then has no `free`.
- **The sheets.** `sts3215-12v` has its numbers from the document of the maker, and two agents read them. `sts3215-7v4` names no exact model, so
  its word stays `not-verified` (DAT-104).
- **The review.** Two high findings and one medium finding, each corrected with a test: a planar joint that came back silenced a later pivot, a travel said
  "free" with a transmission that it did not follow, and a slider took the transmission of another joint for its motor.
- **Not here.** S3.6 calculates with these records. S5.5 adds the component of a motor. S5.7 brings the other servos. A spring between two points waits.
- **Not verified.** The checks ran on Windows only. Nobody opened the app by hand or used the phone. No test has a joint that waits in a group.
- **Known limit.** A pose that gives each linked joint a value is checked as it is given, also when the values do not agree with the ratio.

New tests: 14. New diagnostic codes: `E-MOTOR-INVALID`. Open entries: none. Open findings: none.

## v0.720 — Balls, wheels and round feet touch the floor as true circles (S7.3, TASK-1625)

`Design.Mechanics/Ground/GroundShapes.cs` gives a ball, a wheel and a cylinder their true touching place. No flat side of a file holds a round part.

- A round edge touches at its lowest point. When its whole circle is within 0.01 mm of the plane, it lies flat, and the load goes on some of its 64 spots.
- A part that falls flat makes a landing. `GroundRun` gives no number there before the shocks of S7.9.
- Nobody knows how the load goes around a flat round end. When the friction depends on it, `GroundRun` gives no number (`MotionFault.Twist`). This occurs when
  the end turns while it slides, near the friction limit with a twist, or when the part or a linked part also touches at another place with a friction.

What stays: no program calls this. A disc that wobbles fast near flat gives no answer. A block that turns while it slides has the same doubt about its four
corners (S7.2), and nobody proved that its number is right. A machine that stands on two flat round feet with a side force has no number.

Proofs, on Windows only: GND-05, 06, 08, 10 and 42 pass, the long ones in `eng/long-cases`. A disc that rolls on a circle agrees with its formula. For random
cylinders, the pushes explain the change of the two momenta. Five planted faults were each seen. Another agent looked two times and found one high, one medium and
low findings. The high and the medium one were numbers that the choice of the spots decided. They are corrected; nobody looked again at the last correction.
New tests: 33. New diagnostic codes: none. Open entries: none. Open findings: two low, a few more answers "no number" near a limit.

## v0.721 — The fourth codebase review of 2026-12-25 is a record (P0.510, TASK-1226)

`docs/reviews/2026-12-25-d-codebase-review.md` examines `d4d44563` (v0.719). No finding is critical or high. 15 medium and 19 low findings are open.

- **Fixed:** E287 and E293.
- **New:** E305 (medium): a joint that waits hides a crossing of two meshes in `CheckInterference`. E306, V260 and V261 are low.
- **Larger:** E298 and E299. Four more commands move an attached body with no message.
- E300 to E303 wait for S3.6.

`docs/limits.md` names E305 and E306. The order for this row named it P0.509, but TASK-0815 has that name, so this row is P0.510. The app does not change.

Not verified: nobody started the app or the phone, and most states are read and not run. This task did not read a run of main. New tests: 0. New diagnostic
codes: none. Open entries: none. Open findings: the list is in the review.

## v0.722 — A project keeps its motions and their orders (S3.3, TASK-1627)

- **What exists.** `MotionRecord` in `Design.Contracts/Mechanics`, with `AddMotion`, `SetMotion`, `RemoveMotion` and the query `GetMotions`. `OrderText` reads
  the orders: one JSON text with eight codes. Each number is a decimal text and comes back as it was typed.
- **The exception.** An angle that is an input of a calculation is a decimal text in degrees with its full turns (ADR-0808, rule 2 of `CLAUDE.md`). It
  places no body.
- **What is missing.** `GetMotions` names each joint and each held body that is gone, and each joint that lost one of its bodies. It gives no word.
- **Corrected: E305 of the last review.** A joint that waits no longer hides a crossing of two meshes in `CheckInterference`, `CheckPoses` and
  `CheckWallsAndGaps`. It also refuses no intended contact now. Only a project of v0.719 or later can hold such a joint.
- **The review.** One medium and two low findings, each corrected. `Missing` was empty for a joint that lost its driven body.
- **Not here.** S3.4 gives the numbers and S3.6 the word. The floor is S7.5. V261 (low) stays open until the window shows a motor.
- **Not verified.** The checks ran on Windows only. Nobody opened the app by hand or used the phone.

New tests: 33. New diagnostic codes: `E-MOTION-NOT-FOUND`, `E-MOTION-INVALID`, `E-MOTION-ORDER-INVALID`, `E-MOTION-NO-HOLDER`. Open entries: none. Open findings: none.

## v0.723 — « Join » and « Hole » are in the new window (B2.5, TASK-0674)

What exists now:

- The tool « Join » shows a card with three ways: « Join », « Cut » and « Keep common ». One touch on another part sends `Union`, `Subtract` or `Intersect`.
  A choice of another part in a list does the same.
- The tool « Hole » takes one touch on a plane face, then the diameter and the depth. A depth of 0 goes through. The key is T.
- The older row « Cut with » left the window. The window now sends 50 of the 99 commands.

What stays: the touch of « Hole » does not snap to a centre. On the phone, the card of « Join » can lie over parts.

Proofs, on Windows only: touch and mouse tests that compare the sent command, and pictures of the two sizes. Nobody tried the two tools on a phone.
Another agent reviewed the code two times: six findings, all corrected.
New diagnostic codes: none. Open entries: none new. Open findings: none.

## v0.724 — The calculation says if a machine stands, and the friction that it needs (S7.4, TASK-1628)

What exists now:

- `MachineStand.Stands` in `Design.Mechanics` gives a word for a machine that does not move: does it tip, does it slide, does each foot touch. With
  it come the margin before it tips and the friction that it needs. The motors of the legs are compared with their limits.
- The division of the load between more than three feet is not known. The word is "good" only if the machine stands for each possible division.
- A foot that touches along a face or an edge can carry at its middle. A twist on it gives at most "depends".
- An unknown friction, a foot in the air or two floors give no "good".

What stays: the calculation of a motion with shocks. The app shows nothing yet: the code waits for a later row (`unused-known-cases.txt`).

Proofs, on Windows only: seven cases of GND, and a judge that draws divisions of the load for random machines. It found no fault in the "good" words of
40 000 machines on the last rule. Five planted faults are each seen. Another agent reviewed the code two times: eleven findings, all corrected.
The last three corrections had no third look. Nobody opened the app.

New tests: 23. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.725 — « Repeat » is in the new window, and each printed part has its STL file (B2.6, TASK-0675)

- « Repeat » (key G): one touch on a plane face, then the width, the height and the pitch. It makes raised ribs along the longest side of the face, with no margin. It sends `RepeatShapeCommand`.
- The STL export writes one file for each printed part. A part with another role has no file. The phone opens one dialog for each part.
- The card of « Join » is small: one line, the three ways in one row and a cross.
- A review by another agent found a wrong rib direction for a turn that is not of length one, two faults of the export lines and a pad that stayed at a sketch. All are corrected.
- Open: the number pad can lie over the part. On a round face the direction is arbitrary. No test ran the export dialogs of a phone.
- Open: `Ribs` is slow on a plate with many round holes: 4 to 5 s for 9 holes and 16 s for 16 (Debug build, loaded PC). This fault is not of this row.

## v0.726 — CheckMaking says if each part goes on the plate of its printer, and if its thinnest wall is thick enough (B7.4, TASK-1224)

`CheckMaking` gives a list `parts`: one line for each part that a person makes. It has the word of the plate and the word of the thinnest wall. ADR-0615 gives the rules.

- **The plate:** the height, the outline, the closed corner, and a part at an angle. The rail of 440 mm is refused and its two halves are accepted.
- **The wall:** the thinnest wall of `CheckWallsAndGaps`, against the requirement of the person, and else against `minWall` of the process.
- **Not known:** an absent or unconfirmed value gives `not-verified`. A guess of the process gives `depends`. The size only is judged: no border has a place in the word.
- **Overhang:** it is information and changes no word. Row B7.10 gives the areas.

The review found seven errors, and each one is corrected with a test. Two were high: a round bar with a slanted top had a false `good`, and a torus stopped the query.

Proof: M7-10, M7-11, M7-12, M7-21 and M7-24, a second calculation for 20000 rectangles, and five planted faults.
Not verified: no part was printed, and nobody started the app. A slanted cut through a round face can give `not-verified` for a part that fits, and a torus that is too large is `not-verified` too. New tests: 12. New diagnostic
codes: none. Open entries: none. Open findings: none of this row.

## v0.727 — A box makes its own lid that slides, and the travel gives the place of its stop (B5.2, TASK-1225)

Three commands make a lid from a hollow box (ADR-0616): `CutForLid` makes the groove and the opening, `CreateLid` makes the lid, `SetLid` changes the values.

- From 100 to 140 mm the lid follows its box, and the gap stays 0.33 mm. The volumes are those of the good file of box 1.
- `CheckTravel` gives the first overlap of the two bodies of a joint by halving. The case 1-E gives 51.200 mm, with a travel of 104.8 and with one of 110.
- `E-LID-INVALID`, `E-LID-NO-ROOM` and `E-LID-NOT-FOUND` refuse a wrong value with its reason. `RemoveFeature` refuses the hollow under a lid.

What stays: the window (B5.3), the catch (B5.5), the hinge (B5.8), the clip (B5.10) and the rim (B5.13). A box with a round or a hole is refused. The upper limit of
the joint does not follow a longer box. With a thin layer along the way, the place can be up to 1 mm late or 0.05 mm early (`docs/limits.md`).

Proofs, on Windows only. A second calculation gives the same box and lid for 180 random boxes. Five planted faults each make a test fail. Another agent calculated the
volumes, 220 random sliders and 150 random pivots in its own way, and it accepts ADR-0616. One medium and two low findings are corrected. No agent read the
correction, but the random sliders and pivots ran again on it with the same results. Nobody opened the app.

New tests: 12. New diagnostic codes: three. Open entries: none. Open findings: none.

## v0.728 — A project gives the numbers of its machine (S3.4, TASK-1629)

- **What exists.** `MachineReader` in `Design.Core/Mechanics` follows the tight joints from the held bodies. It gives the parts, the masses, the joints, the
  motors, the springs and the transmissions in kg, m, s, N and rad.
- **The names.** `Machine.Findings` names each thing that the numbers do not show, with the best word that it permits (ADR-0809). A later row takes
  `Machine.Best` and cannot give a better word.
- **Corrected: E288 of the last review.** `FreeFall.Gravity` in `Design.Mechanics` is the one constant of the free fall.
- **The review.** Three looks gave five high, five medium and three low findings, each corrected. A gear limit, a value of another voltage and a loose joint could
  disappear with no word.
- **Not here.** S3.5 keeps the result. S3.6 calculates the motion and gives the word. No command or query uses the reader now.
- **Not verified.** Pas essayé sur son robot: `ENGINE_ROBOT_FILES` is absent. The checks ran on Windows only.

New tests: 30. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.729 — CheckMaking gives the surfaces in the air of each printed part (B7.10, TASK-1228)

Each printed part of `CheckMaking` has `inAir`: the area in mm2 that hangs in the air, and the reference of each face with its part of the area.

- **Information only:** it changes no word. A test compares the words with a surface in the air and with none.
- **Absent, not 0:** the direction down, the layers or the shape is not known.
- **The marks in the view do not exist.** The references are those of `GetFaces`, so row B7.7 can mark the faces.
- **Two large tori:** `CheckMaking` did not finish with two tori on one centre. The gap search is not the cause. The cause is the exact overlap test of `CheckFits`. One pair took 11 minutes. The limit of this test (ADR-0206) is not changed, because a new value can change a word. `docs/limits.md` says it.

Proof: the three areas of M7-16, a part at 45 degrees with different turns, and three planted faults.
Not verified: no part was printed, and nobody started the app. New tests: 4, and one of them is a part of an old test that took one second. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.730 — A kept result of a motion knows when it is out of date (S3.5, TASK-1631)

- **What exists.** `MachineReading` holds all that the calculation of a motion reads. `MotionInputs` makes the key of ADR-0605 from it, and the name of the kept file.
- **Out of date.** The proof changes a lead, a mass, a material, a size, a joint value, a stop, a loose joint, a motor sheet, a spring, an order, the method
  and a part that comes near. A new name keeps the result, and an undo gives it back.
- **Nothing forgotten.** A test changes each member of `MachineReading` and wants another key. A later input that the key does not have makes it fail.
- **The word.** `KeptResult.Verdict` never gives the old word of a result that is out of date.
- **The safe side.** A body that somebody adds, also far away, makes the result out of date, because the answer names it.
- **Not here.** S3.6 calculates the motion, gives the word and emits `W-MOTION-RESULT-NOT-SAVED`. No command or query uses the key now.
- **Not verified.** No other agent read the change. The checks ran on Windows only.

New tests: 6. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.731 — A body has its mirror, as a second part that follows it or as the other half of one body (B6.6, TASK-1227)

`MirrorBody` and `SetMirror` give the mirror of a body about a plane of the project, a datum or a flat face (ADR-0617).

- `new` makes a part that follows the shape of its source. It takes the role, the material, the filling, the process and the mirrored direction down.
  `notTaken` names the joints, the fits, the screws and the typed mass that it does not take.
- `joined` completes a half that touches the plane with a face. The result is one body, and its faces keep their names.
- `E-MIRROR-PLANE`, `E-MIRROR-EMPTY` and `E-MIRROR-APART` refuse a wrong mirror with its reason.

A record of a body has one more optional field, `Mirror`. Each kept old project opens with the same design.

What stays: the window has no mirror. The joined mirror of a sphere takes about 56 s, as a union of two spheres does. When the first form of a source is gone, a
mirror of its mirror cannot take another plane. A view draws the circle of a hole for one copy only (R-0116, an older fault).

Proofs, on Windows only. Two tests compare the result with a second way. Five planted faults each make a test fail. Another agent calculated the four cases by
hand, agreed, and accepts ADR-0617. Its three medium and two low findings are corrected. No agent read the correction. Nobody opened the STEP, STL or 3MF file of a copy.

New tests: 25. New diagnostic codes: three. Open entries: R-0116. Open findings: none.

## v0.732 — A solid part has the error of its movement, from three grids (S8.3, TASK-0816)

`Design.Mechanics/Solid/GridStudy.cs` answers one question on three grids. It gives the movement of the finest one and its error, or one reason and no number.
`Grid.Halved` cuts each brick in two. Three new reasons have a text in both languages: the grids are not one part, the grids do not
settle, and the part lifts from a piece of its support.

- **Decision (ADR-0404):** the error is about three times the last step. The rule of the sheet was too small for about one random plane part in thirteen.
- **Case SOL-36:** box 1 moves 0.2148 mm with an error of 0.0223 mm. Two grids run in the pipeline, and all of them in `eng/long-cases` (30 s, 13 GB of memory).
- **Judge:** two finer grids. 5 of 2402 and 1 of 3091 plane answers had an error that was too small, the worst one by a factor of 2.9. On 200 random solid
  parts, 126 had an answer and no error was too small.
- **Review:** two high findings and three low ones, all corrected. The error was too small for a part that partly lifts from its support, and a support that
  ended near a line was read at the wrong place. Both give a reason now. A second look closed them.

What stays: the error is an estimate and not a proof. Only 27 of 1105 random laid parts have an error now. The grid does not see a small gap in a support.
No program uses this yet: row S8.10 does. No outside program checked the error, and it ran on Windows only.
New tests: 30. New diagnostic codes: none. Open entries: none. Open findings: none in this row.

## v0.733 — A test of the kept results changes only the angle of its order (P0.511, TASK-0817)

The test `MotionInputsTests.A_Changed_Input_Makes_The_Kept_Result_Out_Of_Date_And_A_Name_Does_Not` (S3.5) failed about one time in ten. It changed each "30" of the
text of an order to "31", also a "30" inside the random identifier of the joint. The program then refused the order, and it was right. The test now changes only the angle.

The fault was in the test only, and no program changed. It ran on Windows only. New tests: 0. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.734 — A landing between two steps is never missed with no word (S7.6, TASK-1630)

What exists now:

- `GroundStep` looks along the way of each step with a limit of the acceleration of each gap. It finds a corner that goes in and comes out in one step.
- `GroundRun` compares the lowest gap of each point in each part of the motion between its runs. If one does not settle, there is no number.
- More than 4,096 tests in one step give no number, and more than 4,000,000 lowest gaps give none.
- A run with a halved step is not compared: the next run can be the same. A free body above about 400 to 800 rad/s thus gets no number.

What stays: the shocks (S7.9), part on part (S7.8), and the frictions between two runs (S7.12). A machine that passes nearer to the floor than the
error of the calculation gets no answer. A floor that shakes once in each step stands still for the calculation.

Proofs, on Windows only: GND-13, and a judge that compares random machines with steps 32 times smaller. In 4,500 machines, 1,807 land and none
of them got a number. After the corrections: 3,000 machines with several parts at 300 to 3,000 rad/s, and 27,200 with a formula, up to 40 s. None
that lands got a number. No test has the motion of 40 s: it takes 4 s. Each planted fault is seen. Another agent reviewed the code three times: three high faults of false numbers, all corrected. Two passes of a
point, two equal runs, and a motion of 40 s now give no false number.
Nobody opened the app.

New tests: 14. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.735 — A project keeps its floor and the shape of each contact (S7.5, TASK-1632)

What exists now (ADR-0810):

- `SetFloor` and `RemoveFloor` keep one floor: a height, a normal and the name of a surface. `SetContactShape` and `RemoveContactShape` keep the faces, the ball or the
  wheel of a body, and its surface. A copy uses the record of its source. When a step changes the shape, the answer says that the numbers are old.
- `GetFloor` gives the friction of each body on the floor. It comes only from the data sheet of the exact pair of surfaces. With no such sheet it is 0 to 1.0
  and "unknown", so a check says "not verified". The library has three new pairs: PETG on PETG, PLA on steel and PETG on steel.
- With a floor, a motion can have no held body. The key of a kept motion reads the floor and the contacts, so a changed floor makes the result out of date.

What stays: no calculation of a motion uses the floor of the project yet, so each such answer is "not verified". No list of the names of the surfaces exists. The
window shows no floor.

Proofs, on Windows only: case DAT-113, and a test that changes each member of the floor and of a contact in the key. Each kept old project opens with the same
design. Another agent reviewed the change with its own program. It found one critical fault, a project that did not open again, one medium and two low faults. All
are corrected, and it read the correction. Nobody opened the original papers of the frictions again.

New tests: 15. New diagnostic codes: four. Open entries: none. Open findings: none.

## v0.736 — The codebase review of 2026-12-26 is a record (P0.511, TASK-1230)

`docs/reviews/2026-12-26-codebase-review.md` examines `3ae97981` (v0.735). No finding is critical or high. 14 medium and 19 low findings are open.

- **Fixed:** E305 and E288.
- **New:** V262 (low): the export of several parts replaces files that the person did not name. `docs/limits.md` already says it.
- E300 to E303 wait for S3.6. No program gives a word from the stored floor before S7.12.
- The register has 15 open entries, and its limit is 15.

The app does not change.

Not verified: nobody started the app or the phone, and each state is read and not run. This task did not read a run of main. New tests: 0. New diagnostic
codes: none. Open entries: none. Open findings: the list is in the review.

## v0.737 — The line « Bilan » and the command field that runs an order alone (B2.9, TASK-0676)

The line under the name of the project says « Bon » only when each check of the list ran on the present state and gave "bon". Else it says « Refusé », « Pas vérifié » or
that the checks run. A touch opens the list. This corrects V260.

The command field runs a tool, or an order of one size of one part, with no assistant: « socle plus large », « de 100 à 140 mm ». One undo takes the order back. An order
that fits two parts or two sizes, that changes a copy too, that moves a linked size of a sketch, or that has a sign with no known meaning changes nothing before an answer.
The old command line of the window left. `docs/limits.md` gives the limits.

Another agent reviewed the word and the orders, and looked again at the corrections. It found no false "bon", one high fault (a lost sign), four medium and one low fault. All are
corrected. Nobody read the last correction again. No test covers the known overlap of an imported mesh in « Bilan ».

Not verified: the keyboard of a real phone, and the two other systems. New diagnostic codes: none. Open entries: none. Open findings: V254 stays open, the proposal waits for B16.2.

## v0.738 — Slanted and round faces cut the bricks of the strength calculation (S8.4, TASK-0818)

What exists now:

- `PulledDrawing` is a closed drawing that is pulled along the direction across it, with holes, several parts and any turn in the grid. `CutCell` gives its exact integrals in each brick.
- `Pieces` gives one copy of a brick for each piece of its material. Two pieces that touch at an edge or a corner only do not hold each other, also for whole bricks.
- A brick below 0.2 of its volume follows a fuller one beside it (ADR-0405). A wall with no fuller brick beside it gives the reason `TooThinForTheGrid`, in place of a number.
- The surface and the volume are added up before and after the cuts. If a face near a line of the grid is lost, the reason is `TooNearALine`.

Cases, on Windows only: SOL-25 (stress exact in a turned bar), SOL-26 (tongue 2.04 for 2.081, limit 2 %), SOL-28 (two leaves), SOL-29 in the plane (spread 0.18 % for 0.2 %),
and SOL-31 (tube, 98.5 to 101.8 MPa for 100). Judges with random shapes: about 2,500 solids with an even stress, and 350 pairs of
walls with a gap down to 1e-9 mm. No wrong number.

What stays: a wall or a neck thinner than a brick gives a movement that is far too small, up to 6,800 times, with no reason. So nothing may show the movement of a cut solid before
S8.5 finds such places. Also a solid that is not one pulled drawing, the error from three grids for a cut solid, and the choice of the first grid (S8.5). No outside program
checked it (S8.13), and no program uses it yet (S8.10).
Another agent reviewed the code three times: six high faults, four corrected and two stated above.

New tests: 25. New diagnostic codes: none. Open entries: none. Open findings: the two stated above, for S8.5.

## v0.739 — A project keeps its electric parts and their data sheets (S5.5, TASK-1634)

What exists now (ADR-0812):

- `AddComponent`, `RemoveComponent`, `RenameComponent`, `SetComponentBody`, `SetComponentSheet` and `SetComponentSetting` keep an electric part.
  `GetComponents` gives each part, its body and its sheet.
  The sheet has its connectors, its pins, its links and the table of a fuse. A wrong member is refused, with its name. A value with no source stays "unknown".
- A motor can name its electric part. The two then have one sheet, so no number has two places. A project with motors from before opens with the same design.
- A part stays when its body leaves. A copy, a mirror or an independent copy has no part. A union keeps the part of the first body.

What stays: no wire and no word of a circuit uses the parts of the project yet (S5.6). The sheet accepts a reversed pair of numbers, such as an empty voltage above
the full one. S5.6 must answer "not verified" for it. The window shows no part.

Proofs, on Windows only: each kept old project opens and keeps its bytes. A project opens again after each step on a body with a part. Another agent reviewed the
change with its own program: no critical or high fault, two medium and two low. Three are corrected, and ADR-0812, item 5, gives the last one to S5.6.

New tests: 55. New diagnostic codes: three. Open entries: none. Open findings: the reversed pair, for S5.6.

## v0.740 — A head with no countersink is refused, and a step that loses a face of a joint says so (P0.512, TASK-1231)

Four entries of the register close, and the finding E281 closes.

- R-0115: a change of a step is refused when a later step then loses a face that a joint, a screw, a fit or a requirement names. `Regeneration` is the one place
  that names what lost its face. The open of an old project refuses nothing.
- R-0111: `CheckScrews` reads the cone of a countersunk head. Without a countersink the word is fail. The word is undecided when the countersink is much wider than
  the head or beside it, when the head can go lower than its way, and when a round face is too near to know (ADR-0305).
- R-0116: a view keeps one curve for each body and each face name, so each copy has its circles.
- R-0300: a copy of a copy keeps its solid when the copy between them leaves. The code of B6.6 did it, and a test now holds it. E281: such a copy is also possible
  after a hole on the source.

What stays: the check does not calculate the depth of a head in a countersink that is too wide. `docs/design/objects.md` says 2.48 for the fault 4-C, and the head
stands out by 2.23.

Proofs, on Windows only. The room of the cone has a test with a second way. Another agent reviewed the first two repairs. Its one high and two medium findings are
corrected, each with a test. No agent read the correction. No test has a screw that loses its face.

New tests: 20. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.741 — The pictures of the command field are for Linux only, as each other picture test (P0.513, TASK-1636)

The picture test of B2.9 had the ordinary mark `Theory`, so it ran on the Windows and the macOS runners, which have no Vulkan driver. The runs 51872136880
and 51873532775 of main failed for this cause only. The test now has `VulkanImageFact` (ADR-0025 item 4), and it is one test for the two screens.

Proofs: the test passes on Windows with Vulkan. The run of main after the merge is the proof on the other systems.

New tests: none, one less. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.742 — A lid that slides can have a catch, and only a hook and its bump may overlap (B5.5, TASK-1229)

The step of the lid has a catch: two arms in the lid and two bumps in the groove of the box (ADR-0618).

- The sizes are those of `objects.md` 3.2, within 0.01 mm. `CheckWallsAndGaps` gives 1.6 mm for the box with its two bumps and for the lid.
- `CheckTravel` and `CheckAssemblyOrder` let the lid pass, and `catches` gives the touch and the depth of each side. Only the pair of a hook and its bump is
  left out, and at most 1.125 mm. A hook that another step moves, or a second part at the place of an arm or of a bump, is a contact.
- A bump with no hook and arms with no slit are refused with the reason. A lid and a box with no catch open with the same design.
- The card has the text for a lid with a catch, and for a lid with no catch, which can fall.

What stays: the word that says if the catch holds, and the arms that do not stay whole (B5.6); the window (B5.3). A lid that is a copy or a mirror has no catch
for the checks, so they say "stuck" (`docs/limits.md`).

Proofs, on Windows only. A second calculation gives the same touch and depth for six random catches in the six directions. Five planted faults: four made a test
fail, and a new test holds the fifth. Another agent put 168 random blocks near an arm and found no hidden contact.
It accepts ADR-0618. One high finding (a part near the lid made it "stuck") and two medium ones are corrected or declared. No agent read the last correction: the order
of assembly now follows the fixed joints, as the reviewer proposed, and a new test holds it.
Nobody opened the app.

New tests: 26. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.743 — The app opens on a sheet where one gesture draws a rectangle or a circle (B2.10, TASK-0677)

The app opens on a sheet with « Rectangle » in hand. One drag of a finger or of the mouse draws a rectangle or a circle, and the display shows its size. A person can type
the size after it. One undo takes the shape away. A second finger, Escape, a tap, a very small drag or a turn of the phone draws nothing.

Two examples open and move with no assistant: a linear axis and an arm. The example of the box with a lid is absent until row B5.3. « Ouvrir un fichier » is under the examples
and opens a project. An STL file enters by the command field. The old start page left with the code that only it used.

Task 1 with a second box that is cut out, and the file of task 5, run in the window at the two sizes. The scenario "box-cut-out" gives the same box by commands.
On a phone the list of the live sketches starts closed, because it covered the parts.

No reviewer, because no calculation, no gap and no form of a saved project changes (ADR-0614).

Not verified: a finger on a real phone, and the two other systems. New diagnostic codes: none. Open entries: R-0700 stays open. Open findings: none.

## v0.744 — A machine that hits the ground has a number, or a reason with no number (S7.9, TASK-1633)

A shock has a press, a return with the bounce, and a last press (sheet `sol-chocs-marche.md`, 6.5). The energy never rises. `ShockForce` gives a low and a high force.
Shocks at one instant run in three orders. A press with friction at two or more linked contacts also needs a proof that it has one answer. When an order changes a
number, or the proof is absent, there is no number, and the word is "ça dépend". `BounceRuns` runs both ends of an unknown bounce, and the word is never "bon".
The energy at which a lid opens when its box stops at once is also there (GND-44).

Limits. A rigid part that lands on four corners while it slides with friction has no number. A flat round foot that hits has none ("pas vérifié"). A run with many slow
bounces can take some seconds. No command uses the shocks: S7.12 connects them.

Proofs, on Windows only. The cases GND-14 to GND-21, GND-36, GND-44 and GND-45, and all the shocks of GND-20 in `eng/long-cases`. A second law checked 24,000 random
machines. 81 numbers agree with a run of small steps. No shock with a proof had a second answer from 40 starts. Five planted faults made a test fail.
Another agent looked two times. Its three grave findings (a flat rim, the weight in the force, a slow bounce) and its later ones are corrected. No agent read the last
correction, which holds the proof of one answer.

New tests: 30. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.745 — A project keeps its connections, and the check of the electricity gives a word to each line (S5.6, TASK-1635)

A project joins the pins of its electric parts with `ConnectPins` and `ConnectPlugs`, and it keeps the order of the pins that a person looked at (ADR-0813).
`GetElectricNets` gives the groups of pins. `CheckElectric` gives a word for each question: voltage, current, heat of a wire, protection, time of the battery, signals.
A free pin, a part with no sheet, an unknown value, two sources on one net and an order that nobody confirmed each have a line, and none is "good".
A part that leaves takes its connections away, and the answer names them.

Limits. The word of a fuse against its wire and the sum of the signal currents wait for S5.10. The heat of a linear regulator has a number and no judgement (S5.12).
A power pin with no highest current in its sheet has no line of current. No page of the window shows the answer (S5.8).

Proofs, on Windows only. The cases 8, 17, 18 and 45 pass through the commands. A second calculation gives the same words for random circuits. Three planted faults
are caught. The kept old projects open with the same bytes. Another agent accepts ADR-0813; its nine findings are corrected, and its two low points of the second look too. No agent read the last correction.

Not verified: the phone, and the two other systems.

New tests: 52. New diagnostic codes: E-WIRING-PIN-NOT-FOUND, E-WIRING-SAME-PIN, E-WIRING-EXISTS, E-WIRING-NOT-FOUND, E-WIRING-CARRIER, E-WIRING-LIMIT,
E-WIRING-INVALID. Open entries: none. Open findings: none.

## v0.746 — The sizes on the part and the sketch are in the new window, and « Percer » makes a hole of a circle (B2.12, TASK-0678)

Each size that the window gave is still read and changed on PC and phone, with the same commands. The height of a round part has its label too. Labels do not cover each other. A
label with no room goes above or below the part, with a line.

With a sketch in hand the bar has the tools of `screens.md` 2.2. The list of the constraints opens from « Contrainte ». « Percer » makes a hole through the part from a circle
that is drawn on it, and one undo gives the circle back. The scenario "circle-drilled" does the same by commands. `WindowUi.Sketch.cs` and `WindowUi.Values.cs` left.

On a phone, the rows of the details of a part are still in English and cover a part of the drawing until rows B2.11 and B2.15.

No reviewer, because no calculation, no gap and no form of a saved project changes (ADR-0614).

Not verified: a finger on a real phone, and the two other systems. New diagnostic codes: none. Open entries: none new. Open findings: none.

## v0.747 — An outline drawn on a face sticks to the edges of the part (B2.11, TASK-0679)

An end of a rectangle, a circle or a line within 12 points of an outside edge, an inside edge or the middle of the face takes this place and keeps it. The nearest one
wins. The drawing shows it during the gesture, with « collé à 4 bords ». A tongue of 104 x 2 mm on the wall of a box becomes 144 x 2 when the box goes to 144. A size
typed by hand frees the end where the gesture ended. One undo takes the whole gesture. An edge that leaves keeps the outline. The scenario "outline-sticks" does the
same by commands. No new command.

The centre of a circle on the middle takes the place, and it does not follow the part. An edge that the solver cannot hold gives a loose outline. The window says both.

Corrected on the way: since B2.10 a refused gesture left a half-made outline, because its undo had a group and the bus refused it. The rows of the details of a part are
in the language of the person, with its decimal mark. They still cover a part of the drawing on a phone (B2.15).

No reviewer, because no calculation, no gap and no form of a saved project changes (ADR-0614).

Not verified: a finger on a real phone, and the two other systems. New diagnostic codes: none. Open entries: none new. Open findings: none.

## v0.748 — The travel of a hinge ends in seconds, and "free" is only a proof (B5.11, TASK-1637)

`CheckTravel` turns a pivot by cells of the turn (`TravelCells.cs`, ADR-0619), and no more by steps as long as the smallest gap.

- The good hinge box is free from 0 to 110 degrees: 143 cells, 15,849 distances, less than 0.5 s for the cells and less than one second for the query on the PC.
- 2-C touches at 5.04 degrees with a gap of 0.0099 mm: 138 cells, 14,506 distances. A pin of 8 mm inside a knuckle with no hole is a contact at the start.
- One travel has at most 100,000 cells and 1,000,000 distances. Above a limit `free` is absent, and the new field `verifiedTo` gives the value that is proved.
- A body that lies on another one at a limit of the pivot, as a closed lid, may touch it there if it goes away in at most 1 mm of travel.

What stays: the two bodies of a joint can overlap by a mean thickness of up to 0.02 mm with no word, and faces in one plane can overlap in less than 1 mm of travel (`docs/limits.md`). The shape of the hinge is B5.8. The slider
keeps its samples.

The review found two critical faults and one high fault in the first version: two bodies with faces in one plane had a false "free". They are corrected, and its second look
accepts the change. It then found that wide round faces were very slow. That is about 4 to 5 times faster now, and still 3 to 4 times slower than the old steps (ADR-0619). In more than 200,000 random
hinges, no contact is missed outside the declared limits.

New tests: 18. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.749 — Any closed solid cuts the bricks of the strength calculation, and three grids give its error (S8.5, TASK-0819)

What exists now, in `Design.Mechanics/Solid/` (ADR-0406):

- `ClosedSolid` takes any closed surface of triangles, with any turn, holes, cavities and more than one part. `PulledDrawing` left. `FlatSides` makes one flat side again from the
  rounded corners of an imported part. `SolidFault.TooRough` says that the corners are too rounded.
- `GridStudy.Of` chooses its three grids for a solid, and gives the movement with its error. It cuts the bricks in two again when a wall is too thin or when three grids are not orderly.
- `ThinMaterial` looks for walls and necks that are thinner than a brick. The turned fin and the turned neck of ADR-0405 have a reason in place of a number that is too small.
- The caller gives a limit of memory. A calculation above it has the reason `TooLarge` before the solver starts.

Cases, on Windows only. SOL-29 with a turn in three directions holds. SOL-30 holds for its growth and for the mean stress of the inside face. **The stress at one point does not hold
the 2 % of SOL-30**: it is up to 5.1 times the tolerance off, so it has the reason `StressAtOnePoint`, and row S8.6 must solve it. 50 turned solids keep volume and first moments to 1e-10.
Judge of 200 random solids: 129 had an error, and no step to one finer grid was above it. With 2 GB, 30 of 41 random parts had an answer.

What stays: no program uses it (S8.10), and no outside program checked it (S8.13). The search for thin places does not see a pin of 3 or 5 sides; later checks refused the 12 that
were tried. A sharp edge below 15 degrees and small letters in relief give no number. `docs/limits.md` and ADR-0406 name the shapes that had no judge.

A second agent looked two times. First look: one high fault (each turned part with rounded corners had a reason and no number), one medium and three low. Second look: two high faults and
two low. A small triangle that is not on its own plane cut a brick with no end, and the program stopped; this fault was older. A triangle whose corners moved to one place gave an exception; the
first correction made it. All are corrected, or written in ADR-0406. The agent tried the last two corrections itself. It did not see the limit of 300 cuts in one brick, `TooManyFaces`: a
brick with more than about 1000 faces also filled the stack. After it, 1092 bars with a cut corner and 48 boxes gave no crash, and 56 fins and necks as thin as the rounding had a reason.
Not judged by that agent: 2 of the 5 turns of SOL-29, crossed notches, holes near a face, curved walls of many triangles, walls 10 to 20 degrees aslant, and fins that are a wedge.

New tests: 44. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.750 — A part touches the floor and a fixed part with its real faces, edges and corners (S7.7, TASK-1638)

`RealShape` reads the shape of a body: from the engine for a body of the project, from the mesh for a file. `SolidStep` finds its contacts with the rules of section 6.6 of the sheet
`sol-chocs-marche.md`.

- A cube slides over a hole, a ball falls through a hole or stays on it, and three turned cubes stand on a slope (GND-37 to GND-40).
- The real shape and the typed shape of one part give the same word. A typed wheel has its side now, as a real cylinder has.
- A file that looks round asks the person before it gives a word (GND-43).
- A face that the method does not know gives no number, with its name.

Limits: section 6.6 of the sheet lists the round faces that are not known. A file with several pieces has no number. A mesh with many tiles has no time limit. No program uses this code before S7.12.
Two of ten random falls of the older rows went from "not settled" to a number. No number that existed changed.

Proofs, on Windows only: 3,000 random machines, with no number that hides a depth above 5 micrometres. A dense sample of 204 random parts: no place is lower than the shape. Four of five planted
faults are caught, and the fifth one cannot occur now. The test of a stop in `CalculationRunnerTests` counts steps, and no clock can make it fail.

The review found two critical faults: a typed wheel went through a rail, and through a thin plate, with a number. Both are corrected. No agent read the correction of the second one.

New tests: 41. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.751 — The second codebase review of 2026-12-26 is a record (P0.514, TASK-1641)

`docs/reviews/2026-12-26-b-codebase-review.md` examines `ea5285a3` (v0.750). No finding is critical or high. 13 medium and 18 low findings are open.

- **Fixed:** E281 (v0.740) and V260 (v0.737).
- **New:** none.
- E294 has callers now, and each one gives safe numbers. S5.10 must correct it. E300 to E303 wait for S3.6.
- The register has 11 open entries, and its limit is 15.

The app does not change.

Not verified: nobody started the app or the phone, and each state is read and not run. This task did not read a run of main. New tests: 0. New diagnostic
codes: none. Open entries: none. Open findings: the list is in the review.

## v0.752 — The proposal of the assistant is a card near the part, and the work goes on while it waits (B2.13, TASK-0680)

A proposal shows on one amber card near the part, or at the bottom of a phone. The person accepts it, refuses it with one touch, or asks a change with a reason or with words.
"Avant", "Après" and "Les deux" change the view. The card says the changes in words, in both languages, and folds to one line. After the answer one sentence says what changed, with "Annuler".

Nothing stops while a proposal waits. An edit by hand calculates the preview again. If the edit makes an order impossible, the card says it, and an accept changes nothing.
"Accepter" stays usable with a warning. A result that is not calculated is never "no fault". The answer of a part folds under the proposal, so no card covers "Accepter": finding V254 is closed.

The arc of the older window left, with `WindowUi.Proposal.cs`, `WindowUi.Preview.cs` and the tests of the arc. ADR-0310 amends eleven decisions about it. The tests of the four examples of R45 pass.

No reviewer, because no calculation, no gap and no form of a saved project changes (ADR-0614).

Not verified: a finger on a real phone, a real agent that sends the proposal, and the two other systems. On a phone the open list of reasons covers the parts. New diagnostic codes: none.
Open entries: R-0501, a new size of a removed part is accepted and changes nothing. Open findings: none.

## v0.753 — A kept project holds each kind of record (P0.515, TASK-1643)

`testdata/projects/machine-and-electrics.3de` is new. The commands of v0.751 wrote it. It holds a lid with its catch, a motor, a spring, a
transmission, a motion, the floor, a contact shape, a mirror, a fit, two electric parts, their connections, the order of the pins and the electric
conditions. The test of the old projects opens it and compares its design. No existing project and no saved form changed.

A new test fails when a kind of record of `RecordKinds` is in no kept project. A new kind gets its member in `OldProjectContent` and its line in
the test, or its line in the list of exceptions with a reason. The list is empty. This corrects finding E289.

Proofs, on Windows only: a changed height of the floor in the project made the open fail, and a design with no floor made the new test fail.
The mirror and the lid are features of a body and no kind of record, so no test requires them.

New tests: 2. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.754 — The steps of a project show in « Histoire », and one switch hides the marks (B2.18, TASK-0681)

`HistoryList.cs` shows each step in effect of the project, the last one first. It is under the parts on a PC. On a phone it is a sheet of the
lower half that opens from the ⋯ menu, and it closes after a press. A press on a step selects its part or opens its sketch. A step whose thing
left, or that names no part, shows its text and does nothing. An undone step leaves the list.

`AssemblyMarks.cs` draws the marks of the joints, the constraints and the screws, and one switch hides them on both devices.
`WindowUi.Constraints.cs` is deleted. The step `NoOp` had no text of its own and now has one. The word "distance" of a step now comes from the
language files. The rows and the choices of this task are in `docs/fr/choix-faits-sans-toi.md`.

A test opens each kept project, with the one that holds each kind of record, and compares the list with the undo and the redo of the log. Another
test reads the commands in the code, so a new command with no text fails.

Not verified: a finger on a real phone, and Linux and macOS. No other agent reviewed the change: it changes no calculation (ADR-0614).

New tests: 17, and one picture test on Linux. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.755 — A project keeps the question of a catch, and the check says if the lid holds (B5.6, TASK-1639)

A project keeps the question "does the catch hold" with `AddStrengthCheck`, `SetStrengthCheck` and `RemoveStrengthCheck` (ADR-0814). `GetStrengthChecks` lists the
questions. `CheckCatch` finds the arms, the hooks and the bumps on the two solids, and gives a word with its reason to each line: the lid falls, a hand opens it, the
arms break, the gap, the things on the lid. The word is kept, and it is out of date after a change of each value that the check reads.

No material gives "not verified", and no filling gives "it depends". A cut arm, a slot behind the arms, a hook under 1.2 mm and a bump that is gone are never "good".
The factor 1.3 of the round stays: two calculations say that it is the high side (R-0701).

Limits. The check knows the catch with two equal arms only. The clip is B5.10. The card in the window and the tilt are B5.7. The softness of the held end is a calculation in
the plane of the lid, because the grooves hold the lid.

Proofs, on Windows only. The numbers of box 1 agree with `objects.md`, section 3.4. Five planted faults on the word are caught. A kept project,
`lid-and-its-question`, holds the new kind of record, and the older ones open with the same bytes. Another agent accepts ADR-0814 after two looks. No agent read the last
correction: the notch of the finger behind the arms of a shorter lid takes no word away (98, 90 and 80 mm).

Not verified: the phone, the two other systems, and a printed lid.

New tests: 28 (one opens the new kept project in the window test of B2.18). New diagnostic codes: E-STRENGTH-ID-IN-USE, E-STRENGTH-INVALID, E-STRENGTH-NOT-FOUND. Open entries: R-0701. Open findings: none.

## v0.756 — One query says if a motion can be done, with the weak motor and the contact on the way (S3.6, TASK-1640)

`CheckMotion` gives the word of a motion: each motor, each joint, each spring and the contact has its line, and the worst line is the word (`MotionCheck.cs`, `MotionContact.cs`, ADR-0815).

- The case 45 has its word: a strong motor is good, and a body on the way is refused with its place and its instant.
- A motor runs with each value at its two sides. A sheet with no side gets a spread of 10 %. One bad run and one good run give "depends".
- The query runs in the one runner (`POST /runs`), and it stops in less than 0.2 s. An agent finds a weak motor with it.
- A judge with the formulas of a slider agrees with the word of 250 random motors.

What stays "not verified": the floor (S7.12), a stepper, a motor that moves another joint through a transmission, and a contact with more than 400 places. A motor that is really late on a stiff
machine took 22 to 32 s for one order of 1.2 m in 20 s (`docs/limits.md`). `GetRequiredEffort` and `GetMotionResult` are not made: the lines and `GET /runs/{id}` give their content.

The review found two false words "good": the low side of a current was not used, and the contact missed a body when two joints turn in opposite ways. They are corrected, and its second look
accepts the change.

New tests: 49. New diagnostic codes: `W-MOTION-NOT-SOLVED`, `W-MOTION-STEP`, `W-MOTION-OUT-OF-RANGE`, `W-MOTION-NEAR-LIMIT`, `W-MOTION-RESULT-NOT-SAVED`. Open entries: none. Open findings: none. The findings E295, E296 and E300 to E303 are closed.

## v0.757 — The sheet page, the section and the images are pieces of the new window (B2.14, TASK-0682)

`DrawingPage.cs` holds the page of a sheet with its views, its section, its values, its files in PDF, SVG and DXF, and the pad of a new sheet.
`SectionControls.cs` holds the section of the view. `ImageControls.cs` holds the images, their scale and the contour. They do what the older window
did, on a PC and on a phone, and each text comes from the language files. `WindowUi.Sheet.cs`, `WindowUi.SheetPage.cs`, `WindowUi.Section.cs` and
`WindowUi.Image.cs` are deleted.

Three faults of the display are corrected. The line of a cut no longer shows over the buttons on a phone. A button that is on no longer cuts its
text. The page of the images no longer moves its buttons for one frame. A proposed view shows its name in the language of the window.

Not verified: a finger on a real phone, and Linux and macOS. No other agent reviewed the change: it changes no calculation (ADR-0614).

New tests: 12, and one picture test on Linux. New diagnostic codes: none. Open entries: none. Open findings: V262 stays open: its file, `ProjectFiles.cs`, does not change here.

## v0.758 — Two free parts that touch give a right number, or no number (S7.8, TASK-1642)

A part can now rest, slide and fall on another part that also moves (`SolidStep.cs`, `SolidTouch.cs`). Two parts that go through each other get no number.

- The 1,000 starts of the case GND-22 stop. The 150 thrown cubes of GND-41 rest or go over the side, with a correction of at most 7.4e-6 m.
- In 26,000 random pairs and piles of real parts, no number has a depth above 1e-5 m.
- When the shape is the reason, the two parts have their names in the answer.
- GND-37 and GND-39 take less than one second. Their long parts are in `eng/long-cases`.

What stays "not verified": about 1 % of the random pairs and 10 % of the aligned piles of three parts have no number, and some piles take 20 s or more. Two foils
thinner than 0.024 mm that start in each other keep a number (`docs/design/sheets/sol-chocs-marche.md`). No screen shows this before S7.12.

The two looks of the review found two critical and two high faults: parts that were in each other kept a number. They are corrected, each with a test. No agent read the last correction.

New tests: 39. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.759 — The test of the accept waits for the new preview of the card (P0.516, TASK-0821)

The run 51904091131 of main failed on Linux, and the same test failed one time on a PC with Windows. The test changed the drawing by hand and pressed
« Accepter » at once. When the new preview arrives, the warning line leaves the card, and on a computer the buttons move 26 pixels. The press then went to
« Changer ». `The_Person_Works_While_A_Proposal_Waits_And_Then_Accepts` now waits for the preview, as the other tests of its class do.

The movement of the buttons is a true fault of the window, and R-0301 holds it. This repair does not change the window.

Proofs, on Windows only: a probe in 12 windows of each screen found the old middle of « Accepter » on « Changer ». The run of main after the merge is the proof
on the other systems.

New tests: none. New diagnostic codes: none. Open entries: R-0301. Open findings: none.

## v0.760 — The marks of two joints in a test are no part of an identifier (P0.517, TASK-0822)

`A_Contact_Between_Two_Equal_Places_Is_Seen` replaced the text `joint:1` with the first identifier, and then `joint:2` with the second one. When the first identifier started
with 2, the second replacement damaged it, and the order was refused with `E-MOTION-ORDER-INVALID`. An identifier is random, so the test failed in 1 run of 16 on each system.
The marks now have the character `@`, which no identifier has. The calculation of the motion does not change.

Proofs, on Windows only: the failure of the quick check of S4.2 shows the two identifiers in one text. The class passes after the change.

New tests: none. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.761 — The app lists the thin zones of a part, and gives a bend and a buckling force only when a law covers them (S4.2, TASK-0820)

`GetThinZones` lists the flat thin zones of a body with their faces, their sizes and their held edges (`ThinZones.cs`, `Plate.cs`, ADR-0407). Box 1 gives four walls, one floor,
one lid and two arms. Each number is a low and a high side, and the answer has no word "good".

- A panel with four held edges has a bend when its short side is at least 10 thicknesses and thick material goes round it with its four corners.
- A bridge between two holders has a bend from 5 thicknesses. Its high side is an arm with one free end, because the other holder can hang on a soft link. When both holders are
  stiff, it is more than 50 times the bend with two held ends.
- A tongue and a bridge have a buckling force. If the material gives way first, there is no number.
- Above half of the thickness, a bend has the reason `large-bend` and no number.

What has no number: a zone with three held edges or with two adjacent ones, a tongue (use `CheckBending`), a hole, a step, a slope, a round corner, a side that is held in part, and a thin or
loose holder. Each one has its reason. A round wall and a wedge are not in the list. An empty list with `complete` false does not say that the body has no thin zone.

Proofs, on Windows only. STR-21 and STR-22 pass, and five planted faults are caught. A test also fails when one of the three small terms of the holders is 0. The high side of a bridge has a reason by energy, and 30,000 random springs for each of three widths stay
below it. For a panel the high side is a trial and not a proof: 210 random panels in bricks with 27 nodes reach 0.32 of it at most. 210 random bridges reach 0.84.

The review found bends that were too small when a holder was free, or hung on a soft link. They are corrected. The third look accepted ADR-0407. Its two medium findings and its low finding are
corrected, and these last corrections had no further look.

The numbers suppose one holder that is still at its two ends, or one side of the ring that is still and does not turn. The movement of the whole part is not in them (`holder-moves`). A
tray that is held below one corner only can move 10 times the high side.

Not verified: a printed part, Linux and macOS, and a body whose support is not at the ends of a holder.

New tests: 26. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.762 — CheckMaking counts the layers of a printed part (B7.3, TASK-1644)

A gap in height now has a word, from each printed height that the layers can give (ADR-0816). The answer has the gap for each usual thickness of the layers, and
it says when no height of the slot can work.

- The app names the face on the plate. When nobody chose one, it calculates it: the whole part on one side, the least surface in the air, then the largest face. It saves nothing.
- The lip in the air has its own line. It stays "not verified" until a person types the measured drop (`lipDrop`), and it gives the drop that is permitted.
- Each question of a catch has its line in `catches`. `CheckCatch` now uses the printed height of the arm, so the two queries give one word.

Limits: a file of triangles has no sure face on the plate. A round face that can come under the plate takes the word of each height away. A tilted gap has no word.

Proofs, on Windows only: the cases M7-8, M7-9, M7-23, M7-25, M7-28, DAT-116 and the box of M7-20. The face is compared with all sides on 3,000 random parts, and the word with
each printed height on 4,000 random gaps. Five planted faults.

The review found two high faults: a round face with no facet left on the body gave "good", and a tilted round bar with its low end cut away did too. It also found a medium
and a low one. The four are corrected, each with a test. No agent read the last correction.

Not verified: no screen shows this before B7.7, and no printed part was measured.

New tests: 22. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.763 — 60 runs of a motion give one word, and the number of threads changes no byte (S7.10, TASK-1646)

`RepeatedRuns` does 60 runs from one seed and gives the word, the word of each run and the range of the risk at 95 %. The word is never "good": 0 falls in 60 runs still permit 4.87 %.
A run with no answer has its number in the answer, and it makes the range wider on its two sides. A value that nobody knows gives the range 0 to 1.

`ParallelRuns` does the runs on more than one thread and stores each result at its run number (ADR-0811). `DeterminismCallGateTests` refuses each other start of parallel work in the log path.
A parallel sum in `GroundRun` passed each old gate, and it fails now. Four older files have a permission with its reason.

Proofs, on Windows only. GND-23, GND-24 and GND-48 pass. The bytes are the same with 1, 3 and 8 threads and with slices of 1, 4 and 40 steps. In `eng/long-cases`, 300 of 300 thrown cubes
rest on a side, with chi-square 7.5 (limit 15.09) and a largest gain of 1.2e-15 J. Three planted faults are caught. Another agent calculated GND-24 and GND-48 again with other throws and
found no critical and no high fault. Its findings are corrected, and no agent read these corrections.

Three slow tests of earlier rows take less than one second now (one takes 1.1 s when it is the first test of a program). They still catch the faults that they caught before.

Not done here: the changes of the friction, the place and the angle for each run, the slices of a long run in the app and the card (S7.12). `CLAUDE.md` does not have the line about parallel runs that
the plan asks for: the owner adds it.

New tests: 31. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.764 — The old window left, and an export asks before it replaces a file (B2.15, TASK-0683)

No file `WindowUi*` is left. `Ui/AppWindow.cs` takes the input and holds the frame, `Ui/LibraryContext.cs` holds the fonts, and
`Ui/WindowCommands.cs` gives the commands. New pieces hold the last functions: `NumberPad`, `SceneMarks`, `OuterSizes`, `LinePaper` and
`PartFold`. TASK-0683 lists each function of the old window and its new place. Two switches left with no place: "Compact rows" and "Touch rows".

The rows of values no longer cover the part on a phone. The sizes are on the part, and a small closed fold holds the name, the state and the
sizes in words. Each text of the window comes from the language files.

An export of STL, STEP or a drawing asks before it replaces a file that the person did not name: Replace, Choose another name, or Back.

The eleven decisions that governed only the old window left. `docs/INDEX.md` gives the commit that holds them. The list of its known faults
is deleted, and `WindowPiecesGateTests` judges the new head.

The window sends 54 of the 123 commands. `docs/limits.md` gives the row of each other command, or says that only the agent and old projects use it.

Another agent compared the two windows. Its medium finding is corrected: the export of a drawing asked nothing. Three low ones are corrected too:
the reason of a fault under the pointer, the free part below an open fold on a phone, and two questions that meet. One stays as it was: a name that
is typed and not applied goes with no word when the person presses elsewhere or a proposal arrives. The same is true for a number in an open pad.

Proof B passes in tests: task 1 with a box that is cut out, the change of space, and the STL file of task 5, on PC and phone size. The two kept
old projects with a picture, the lamp and the bookcase, open at both sizes.

Not verified: a finger on a real phone, and Linux and macOS.

New diagnostic codes: none. Open entries: none. Open findings: V262 is corrected.

## v0.765 — A lid turns on a bought pin, and a pressed pin leaves along its axis (B5.8, TASK-1645)

`CutForLid`, `CreateLid` and `SetLid` have the kind `hinge`: the knuckles, their holes and the rim of the box and of the lid, with a bought pin (`HingeShape.cs`, `LidPair.cs`, ADR-0620).

- The good hinge box is complete, and its lid is free from 0 to 110 degrees.
- `CheckAssemblyOrder` opens the hole of a pair with the function `press` to the size of its pin, when the tightening is in its range (`PressedPins.cs`). The pin then
  leaves along its axis only. Each other move stays stopped.
- The pin between two closed ends (2-F) is refused with the name of the pin, and the six faults of the sheet are refused.
- The five sizes of a lid that slides are now optional in the saved step. An old lid opens with the same design and is saved with the same bytes. There is no new kind of record.

What the app does not say: that the weight keeps the lid closed, or that the bits fall (B11.15). A pair near a round face stops `CheckFits` (R-0200). A pin with a head less than about 1 %
larger than itself stays stuck, also when it can leave on the other side (`docs/limits.md`).

The review found one false "complete": a head that is 0.5 % larger than its pin left through the hole. It is corrected, and the second look accepts the change.

New tests: 30. New diagnostic codes: none. Open entries: R-0200. Open findings: none.

## v0.766 — The third codebase review of 2026-12-26 is a record (P0.518, TASK-1649)

`docs/reviews/2026-12-26-c-codebase-review.md` examines `8f4c46ff` (v0.764). No finding is critical or high. 8 medium and 16 low findings are open.

- **Fixed:** E289 (v0.753 and v0.755), E295 and E300 to E303 (v0.756), V254 (v0.752) and V262 (v0.764).
- **New:** V263, low. A typed name of a part that is not applied is lost with no word.
- The old window left, and each of its commands has a place in the new one. No old project opens with another design.
- S7.12 must correct E296 first. S5.10 must correct E294 first.
- The register has 13 open entries, and its limit is 15.

The app does not change.

Not verified: nobody started the app or the phone, and each state is read and not run. This task did not read a run of main. New tests: 0. New diagnostic
codes: none. Open entries: none. Open findings: the list is in the review.

## v0.767 — The worst motor of a motion is first with its instant, and two runs can be compared (S4.3, TASK-0823)

`CheckMotion` gives its worst line first, and the motors go from the worst one to the best one (`MotionCheck.cs`, ADR-0408). The line of a motor gives the instant of its worst
moment, and the first instant at which the motion asks more than the motor gives.

- The leg of the case MOT-25 is refused, with its knee first: it is too weak from the start. Before this change, the query needed 4.8 minutes in a debug build and said "not verified".
- A late motor has its own runs, in which the other joints do what their orders say. So a joint that falls does not disturb the check of the others.
- `GET /runs/{id}?against={other}` gives each word and each number before and after, for each query with a long form. It does not say which result is better.

Proofs, on Windows only: the peaks and the word of MOT-25 through the commands of an agent, and 120 random motors against the formula by hand, with no word that disagrees. Eight planted
faults are caught. Two of them needed a new test.

The review found no false "good". It found a false "refused" near a limit (high), a wrong name for the error of a lag, a self check that checked nothing, and a wrong first motor when
the sheet has no effort with no end (medium), and two texts (low). All are corrected with the cases of the reviewer. The second look accepts
ADR-0408.

What is missing: the leg of three steps takes about half a minute in a debug build, because each late motor has 15 runs or more. The phone was not tried. A motor that moves
another joint through a transmission stays "not verified". The card in the window comes with S3.9 and S4.4.

New tests: 16. New diagnostic codes: `E-API-RUN-COMPARE`. Open entries: none. Open findings: one, low, older than this row. The last calculation of a motion
can have an error of 1.6 times its margin, so a motor can be "refused" in place of "depends" in a band of 0.0034 degree at the limit. A task that changes `SettledMotion.cs` corrects it.

## v0.768 — The axes X, Y, Z, and an origin on a face (B2.17, TASK-0684)

`Window/FrameAxes.cs` draws the three axes at the bottom left, in each space. A touch on a letter looks along its axis, and a second touch looks
from the other side. Beside them is the place of the part, the face or the edge in hand, in the unit of the project, with its origin.

`AxesPlace.cs` calculates the axes of an origin and the place of a point from it. On a flat face, Z leaves the face. The menu of the numbers puts
the origin on the project or on the touched face, and shows it on the part. The origin follows its face when the part moves, turns or gets another
size. It is a choice of the view: the file of the project keeps each byte.

When there is no free place, the numbers leave first. Then the axes go beside the part. Tests at four window sizes, from 24 sides, find no size
under them. An open sheet, card or list on a phone hides them.

The open point of B2.15 is corrected. A press elsewhere, or a proposal that arrives, applies a typed number or name. A wrong one stays with its reason.

Five planted faults in the calculation: each one made a test fail. The author read the pictures at three window sizes.

Not verified: a finger on a real phone, and Linux and macOS.

New diagnostic codes: none. Open entries: none. Open findings: none new.

## v0.769 — The files to make the parts: one STL as it lies on the plate, its STEP and a sheet (B7.6, TASK-1647)

`design export make` and `GET /export/make` give the files (ADR-0817). Equal parts have one file, and the sheet gives the number to make.
`PrintPosition` lays each part on its face, with its lowest point at 0. The sheet says each word of `CheckMaking`, and "pas vérifié" for a line that nobody
calculated. A refused part keeps its files, with `_refuse` in their names. `StoredZip` is the one ZIP writer of the app, with no component.

An older shape gives an STL here. This changes ADR-0197 and ADR-0401 item 3 for these files only.

In the client, `MakingDialogs` writes a folder on the PC and one ZIP file on the phone. The device keeps the list of the files, so a part says if its file is up
to date. No button calls it before the row B7.7.

A second reader in the tests reads each STL, and its volume is the volume of the part. .NET reads the ZIP file.

Not verified: the real dialog of a folder, a phone, Linux and macOS. No slicer opened a file.

New tests: 14. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.770 — Does it stand? A query answers for a machine at rest on the floor (S7.12, TASK-1648)

`CheckStance` takes one body. The machine is this body and all that joints hold to it (`StanceCheck.cs`, `StanceReader.cs`, `StandPlaces.cs`, ADR-0818).

- The first line has the word, the limit and the reason. An example is "It stands: it tips when the floor leans 18.4 deg more. A push of 0.32 N tips it".
- "Good" needs a proof for each mass in its range and for a change of 0.1 mm and 0.1 degree. Near the limit, 60 runs give the range of the risk, and the word is "depends".
- A floor that nobody knows gives "it depends" with the friction that the machine needs. A body near, a spring, a shape or a mass that is not known gives "not verified".
- Each joint needs a motor that holds it for each mass in its range.

`CheckMotion` does not use the floor yet. This part is the new row S7.18, with E296, and S7.15 and S8.8 now need it.

The review found one false "it stands" and three false refusals. They are corrected, and each input is a test.

The push is at the mass centre only. The answer is not in the window yet (S7.13).

New tests: 23. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.771 — One question for a mesh body (P0.520, TASK-1651)

TASK-1651 closes R-0500. `ExactSolid.HasExactSolid` answers if a body has an exact solid. 23 files of `Design.Core` and 5 files of `Client.App` call it.
R-0500 said eighteen files of the engine: the count was not correct. `ExactSolidGateTests` refuses the name of the kind of the import step, and its text,
outside that step and the member. It failed with one old comparison put back. No behaviour, no word of an answer and no saved form changes. The member
answers about the record: an instance of a mesh body answers true, as before. Checks: the quick check and the write-set check, local.

## v0.772 — The library has the first real electric parts, and the check reads each number in its unit (S5.7, TASK-0824)

The library had two servos with no pins. It now has 19 parts with their pins: three STS3215, the XL330, the bus servo adapter, the Pico H, a driver of two motors, an angle
sensor, a limit switch, a battery of 5 cells, adapters of 5 V and 12 V, a regulator, fuses of 2, 3 and 5 A with their holder, a pair of XT30 and a wire AWG 20 (TASK-0824).

- Two agents read the documents of the makers, and neither saw the numbers of the other. Each printed number agrees. `LibraryPartsTests` compares the two readings.
- A number that the maker calls typical has the state "supposed", so it never gives "good". A number that is not printed is "unknown".
- `CheckElectric` read 420 mA as 420 A and 85 % as 85. An efficiency in % could give a false "good". Each number now goes into the unit of its key first (ADR-0813 item 9).
- A motor whose sheet names no exact model keeps its circuit at "not-verified". The STS3215 of 7.4 V is one: other versions with this name take more current.
- The maker of the STS3215 prints two opposite orders for the three pins of its plug. The plug is "not-verified" until a person looks at it.

Proofs, on Windows only: four planted faults, and small machines made of parts of the library. One of them has its numbers by hand. Another agent found two false "good", and each has a test now.
Its finding on the spread of the current of a motor counted the spread two times. A comment of the code was wrong, and it is corrected.

What is missing (smaller result, "fewer sheets"): the wires AWG 22 and AWG 28 and the cable of a servo, because no document prints their numbers. Most circuits stay "not-verified", because
the makers do not print the resistance of the contacts of their plugs. The phone was not tried. The window comes with S5.8.

New tests: 18. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.773 — A review follows thirty milestones, and a record lists no files (P0.522, TASK-1654)

A codebase review is due after thirty product milestones, not fifteen (ADR-0823, the owner). The plan starts it at 23 counted rows.

A record has no list of files: the field `affects` left 333 records, the template and the gates, and the front matter gate refuses it. `governed-by` of an open task must name records in force. `AffectsCitationGateTests` is now `AdrCitationGateTests`, and holds only that a cited record exists. `CLAUDE.md` has the new limit and rule 7 of determinism.

## v0.774 — A body with many steps gives its answers (P0.521, TASK-1653)

TASK-1653 closes R-0106 and R-0108. A long chain of steps filled the stack, and .NET stopped the program: 1500 moves of one box stopped it at a new size
of the box. `DeepWalk` continues the walk on a new stack after each 32 steps. The seven files with a walk that calls itself use it: the exact solid,
the rebuild, the mass, the hidden parts, the catch, the hollow and the lid. No calculation changes, and a short chain takes the same way as before.
A chain of 5000 moves takes a new size in less than 0.1 s. It is not a list, and there is no limit on the number of steps.
ADR-0822 gives the reason, and `DeterminismCallGateTests` names the file: the caller waits, so one thread works at a time.

R-0108 had no fault now: ADR-0609 item 7 corrected it on 2026-12-25. The tests now hold a Union, a Cut and a common part with an independent copy.

New tests: 15. New diagnostic codes: none. Open entries: none. Open findings: none.

## v0.775 — Most of the work of a row is its code (P0.525, TASK-1657)

The owner gave the split of the tokens: code 40 to 50 %, planted faults 5 %, less for tests and reviews (ADR-0824).
A row has one test for each line of its acceptance, at most two planted faults, and one look of a reviewer, only for a calculation that can say
"good", a gap or the saved form. A second look follows only a false "good" or a lost project.
Local on Windows: the quick check passes. No gate counts the lines of the tests.

## v0.776 — Read a parameter from a file (P0.523, TASK-1655)

TASK-1655 closes V257. On Windows, a short argument can now give a large data sheet.
Use `--param k=@path` for a UTF-8 file with up to 65536 bytes of text. Use `--param k=@@name` for the text `@name`.
The parser keeps line endings and skips an optional byte order mark. The binder still checks each value.
All six new cases failed with the old parser. The local build and all 49 command line tests passed after the change.
The local program applied a data sheet of 65536 bytes from a file.

## v0.777 — The buttons keep their place during a new preview (P0.524, TASK-1656)

TASK-1656 closes R-0301. On a computer, the proposal card now stands on its bottom edge and grows upwards, so its buttons keep their place when the
warning changes, with the details open or closed. One line stays free for the warning. A warning that does not fit scrolls.
The test compares all three buttons on the same proposal at 1440 × 900 and 384 × 823.
With one line kept, the four counts moved the buttons down 20 pixels on the computer. A long error moved them down 40 pixels.
Codex wrote the change. The review by Claude found two faults: a warning of more than one line, and the details open. Both are cases of the test.
The local build and the 81 tests of the proposal and its preview pass. Nobody looked at the card on a screen. A card with no free room above still takes another place.

## v0.778 — The sheet of an electric part gives its body (S5.11, TASK-0825)

The sheet of an electric part can have the list `shape`: boxes, cylinders and holes, in mm (ADR-0409, which amends ADR-0812). `GetComponentBodySteps` gives the commands of the body for
one proposal, which is one step of undo. The body has the role `context`, so the print export does not hold it. A real shape can take its place, and the wires stay.

Eight parts of the library have a shape: the three STS3215, the XL330, the 5 V regulator, the battery pack and the two adapters. Two agents read each size, and the test compares them.
The Pico H, the board TB6612 and the switch D2F have none: two readers did not find a printed height for them.

Not there: a body that `AddComponent` gets keeps its role and can be printed, as the guide says. The mass of a body with the role `context` is not in the mass of a machine.
Android : pas encore vérifié. The fork with more than 16 steps was not run. Nothing is in the window yet (S5.8).

## v0.779 — The check of a motion calculates a machine on its floor (S7.18, TASK-1652)

`CheckMotion` moves a machine that nobody holds: contacts, friction, shocks, real faces, and two of its parts that touch. It gives the largest tilt and the distance of each body (ADR-0821).
The result is smaller than the row: one run only, so the word on a floor is at most "it depends". The 60 runs with small changes, and "good", are the new row S7.19. Slices of 1 to 100000 steps give the same bytes (K48).
E296 of `docs/reviews/2026-12-26-c-codebase-review.md` is corrected: the answer of the contact solver has the state of its numbers.
The review found one false "good" (a given ball hid a held body in the floor) and seven smaller faults. All are corrected. `CheckStance` still does not name such a body: R-0703.
Local on Windows. Not verified: Linux, Arm, Android.

New tests: 29. New diagnostic codes: none. Open entries: R-0703. Open findings: none.

## v0.780 — Five known faults of the register are corrected (P0.519, TASK-1650)

The register had 13 open entries of 15. Five leave it, and no word of a bad object becomes good.

- R-0200: between two flat faces, a round face stops `CheckFits` only in the direction of the function, or when its true surface goes into the other body (`TrueRoundSpace.cs`, ADR-0299
  item 6.2). The ends of the knuckles and the ten bits of the hinge box have a word now.
- R-0114: slivers of about 5e-15 mm changed the word of a pressed pin with the direction of the drawing. They have no area, so they do not count.
- R-0110: the STEP file keeps the facets of a round face when its true circle crosses another edge (ADR-0304 item 8).
- R-0107: the quick rule of the order tries each axis of a box, so a square bar in a round hole gets its answer (ADR-0283 item 1).
- R-0501: a new size of a removed part is refused. An old project with such an order still opens with the same design (ADR-0246 item 5).

Another agent reviewed the check of the gaps. It found no critical and no high fault. Two medium ones are corrected: two true round sides could overlap in a line that says "good", and a
pin that is not in the middle got no word. No agent read these two corrections. Each repair has a test that fails without it. Proofs, on Windows only.

New tests: 13. New diagnostic codes: none. Open findings: none.

## v0.781 — The lid in the window (B5.3, TASK-0685)

« Couvercle » is in Assembler, and in Dessiner at the place of « Vider » when the part in hand is a hollow box with one open face. The card has « Glissière » and « Charnière »,
the sizes, the rim and the groove or the angle, and « Libre » or « Tenu par un cran ». A sentence gives the groove, the gap, the new walls and the new height before « Créer ».

A second tap opens the card of the same lid with its values. A change of kind keeps the name, the material and the holes. An impossible size says its range. After a new size of the
box, the difference that the person typed for the lid stays. « Ouvrir le couvercle » and « Fermer le couvercle » move it. The words of the gap, the travel and the catch come from the engine.

`LidPlan.cs` calculates the numbers of the card and the commands. `FeatureList` tells it the hollow, the cut and the moves of a part (ADR-0602). `LidArm.cs` makes the card, and `WindowDispatch.Lid.cs` sends the commands.
The start sheet has « Boîte à couvercle ». A part with no name shows « Pièce 1 » in place of an identifier, and its number never changes.

Proofs, on Windows only: the engine makes the lid of random boxes and of the ends of each range, and its triangles give the sizes of the card. Five planted faults: each one made
tests fail. The tests of the window run at the size of a computer and of a phone. The author read the pictures at three window sizes.

What is missing: the sizes on the lid itself (they are typed in the card); « Emboîté » (row B5.13). While a lid is open, the title can say « Refusé » (R-0502). A finger on a real phone was not tried.

New tests: 26. New diagnostic codes: none. Open entries: R-0502. Open findings: none new.

## v0.782 — Each motor of a motion gets its voltage (S6.5, TASK-0826)

`CheckMotion` has a second line for each motor that has a wire (ADR-0410). It gives the voltage of the motor, the voltage that its motion needs, the instant of the worst moment and the
currents. "Good": the weakest motors together, with hot wires and an empty battery, have enough. "Refused": the strongest motor alone does not. With a battery, the line can give the
lowest voltage that works. With no wire, no word changes, and the answer says that the voltage of the sheet counts.

Two calculations changed. The free current of a motor is its friction, so it helps a motor that brakes: the code of S5.3 had it against the torque, and the answer ELE-41 showed it. The
solver takes the wires and the loads in the order of their nets.

Another agent reviewed the calculation. It found a false "good" for a motor that brakes and has no free current in its sheet, and false words when two sources share a wire. A
second look found two smaller ones: a motor that sends current back, and a full battery. All ten findings are corrected, and no agent read the last correction. A circuit with a loop gives "depends" at best.

Not verified: a motor behind a regulator, a machine on the floor, and the phone. New row S6.9: the fuse, the heat of the wires and the time of the battery with the motion.
Proofs, on Windows only: ELE-41 to ELE-44, ELE-46, ELE-50, and 400 random machines. New tests: 19. New diagnostic codes: none. Open findings: none.

## v0.783 — CheckFits is fast again, and main can be green (P0.528, TASK-0827)

The run 51932101927 of `main` at v0.781 was red on Windows and on Linux: `ObjectFileTests` ran longer than 2 minutes. Since P0.519, one `CheckFits` of the hinge box took 29 s in place of 4 s,
because each round face looked at each flat face again, with exact numbers.

Each flat face is now prepared one time for each body. A box test with normal numbers and the space of the true surface go before the exact distance. They only leave out pairs that the
exact test leaves out too, so no word changes. Measured on the PC: 4.4 s for one check, and 48 s in place of 100 s for the whole test.

New tests: none, because the object files hold each word. New diagnostic codes: none. Open findings: none. The proof on GitHub comes with the next run of `main`.

## v0.784 — The faces beside a given wheel count in the check of the stance (P0.526, TASK-1658)

R-0703 is closed. `CheckStance` could say "good" for a machine with a body that goes into the floor beside its given ball or wheel. Each face that is not inside the ball or the wheel must
now be more than 1 mm over the floor. If not, or if nobody knows the faces, the word is "not verified" and the line names the body. The machine can also rock onto these faces.
The wheel of a file with more than one piece is always "not verified" (docs/limits.md). A crash of the reading of a shape is open as R-0704.
Another agent reviewed the calculation and found no false "good" on a real machine. No agent read the corrections after it. Proofs, on Windows only.

New tests: 11. New diagnostic codes: none. Open entries: R-0704. Open findings: none.

## v0.785 — « Bloquer la rotation » has a word, and an open lid is not a fault (B7.5, TASK-0686)

`CheckFits` and `CheckMaking` judge the function `lock-turn` for each two opposite flat sides (ADR-0311). The bit handle of M7-22 has its answers: good, depends and refused.
A shaft that can turn in the widest permitted pocket is never "good". Another number of sides, a round face or a part that is not straight is "not verified".
An open joint makes a gap "not verified", and the title does not say « Refusé » for an open lid. An overlap, and a fault of the closed lid, stay refused.

Proofs, on Windows only: a second judge turns each shaft in small steps. One planted fault made a test fail. The review found two false "good" (a small made shaft, an open joint) and two smaller faults. Each is corrected, with its test. What is missing: a field for the numbers in the window, and the free turn in degrees.
New tests: 19. New diagnostic codes: none. Open entries: R-0503 is new (a joint through a third body can still hide an overlap). R-0502 is closed.

## v0.786 — Sixty runs say if a machine falls on its floor (S7.19, TASK-1662)

`CheckMotion` makes 60 runs, with other starts, frictions and bounces, when a body can come down to the floor. The line "floor" gives the count of falls, the range of the risk and the first start that falls (ADR-0829).
Each run falls, and no mass and no motor has a range: "refused". All else: "depends", never "good". 1 and 8 workers give the same bytes. A held machine that touches the floor is calculated too.
The result is smaller than the row: the stops, the losses, the springs, the rotors, the ranges of the masses and "good" are the new row S7.20. A flat foot often has no answer, because the order of its shock is not known.
An own calculation of a ball that rolls agrees with 28 of 28 random cases. The review found no false "good" and four faults, for example a false "refused" with a range of mass; each one is corrected and has its test. Local on Windows. Not verified: Linux, Arm, Android, the time on the phone.

New tests: 13. New diagnostic codes: none. Open entries: none new. Open findings: none.

## v0.787 — A person can measure his own parts (B7.9, TASK-1660)

By the agent, `GetMeasuredErrors` draws a measuring piece, or turns 5 to 20 measured lengths into the commands of the errors of a process. No answer asks for it (ADR-0827).
`CheckMaking` reads the measured limits. A part above 50 mm needs its own measures: without them, the word is "depends" and not "good".

Another agent reviewed the calculation. It found false "good" words for long parts in two looks: each input is now a test. The last
correction had no third look.

What is missing: the page of the window. No real part was printed and measured. Proofs, on Windows only.

New tests: 23. New diagnostic codes: none. Open entries: R-0504. Open findings: none.

## v0.788 — One ZIP file holds the project and its STL files (B11.21, TASK-1659)

"Complete project..." writes one ZIP file with the project and each STL file and image that it names. "Open..." takes it on a PC and on a phone (ADR-0826).

- `CompleteProject.cs` uses the ZIP writer of B7.6. The form of the `.3de` file does not change. An asset that the store does not have refuses the export.
- The reader accepts only the bytes that the app writes. Case C35 holds: a compressed file, 1001 files, a double name, a false size or a wrong hash is refused with `E-IO-COMPLETE-REFUSED`, and no file is written.
- On a PC, the new project is beside the ZIP file. On a phone, it is work with no address. A ZIP file that another program packed again does not open.

Two planted faults of two made a test fail. Proofs, on Windows only. No person opened a complete project on a real phone, and no test ran its dialogs.

New tests: 25. New diagnostic codes: `E-IO-COMPLETE-REFUSED`. Open findings: none.

## v0.789 — A face covers only an edge that is on its plane (P0.527, TASK-1663)

In `CheckFits`, a flat face can stop a true round surface at an edge (`TrueRoundSpace.cs`). A polygon of the same name on another parallel plane does not count for this edge now.
This rule can only take a "good" away. No shape is known where the old rule gave a false "good". The test of the space fails without the rule. Proofs, on Windows only.

New tests: 2. New diagnostic codes: none. Open findings: none.

## v0.790 — The way of a plug and the heat of a closed box (S5.12, TASK-1661)

`CheckPlugAccess` says if the plug of an electric part can leave in a straight line, and if it passes in a round hole. A sheet can give the place, the way and the size of a plug. `CheckBoxHeat`
gives the lowest and the highest air temperature of a closed PLA box from its watts and its walls. ADR-0828 gives the rules. A shape that is not one plain box gives "not verified".

Proofs, on Windows only: cases 29 to 31, two independent judges on random boxes, two planted faults. Another agent found two false "good" (a divided box, a pocket in a thick wall) and four smaller faults. Each one is corrected and is a test. No agent read the last two corrections.

What is missing: the window (S5.8), and a sheet of the library with the place of its plug. The formula of section 4.9 gives a temperature that is too low for a small box with thick walls. `docs/limits.md` gives the other limits.

New tests: 16. New diagnostic codes: none. Open findings: none.

## v0.791 — The page « Fabriquer » (B7.7, TASK-0687)

In the space « Fabriquer », the list of the parts is the page of the making. Each part has its word, its making and its material. A choice is one step of Undo, and
it brings the sheet of the library one time. The card says each reason of `CheckMaking`. The page makes the files of B7.6, and it says when a file is old.
The page calculates nothing: `MakingChecks` asks the queries off the thread of the frame. Without a making, the part is "not verified".

Proofs, on Windows only: one test with the mouse on a PC and by touch on a phone size, and pictures in both sizes. The real phone was not tried. What is missing: the face on the plate, the filling and a swipe on the phone.
New tests: 2. New diagnostic codes: none. Open entries: none new.

## v0.792 — The size of a cone and of a ball (B2.16, TASK-0688)

A cone and a ball take a new size, as a box and a cylinder do. The window, the field for an order and the agent change them, and each later step follows.
`SetConeSize` and `SetSphereSize` follow ADR-0245 (ADR-0313). The changed body is equal to a new body of that size. A torus keeps its size.
The page « Ce que l'app sait faire » said 59 commands and 22 questions for the window. The right numbers were 62 and 27, and they are now 64 and 27.

Proofs, on Windows only: the judge of the test is a new body of the new size. What is missing: the drag of a face of a cone.
New tests: 1. New diagnostic codes: none. Open entries: none new.

## v0.793 — An open joint counts through each chain of joints (P0.529, TASK-1668)

`CheckFits` knew an open joint only between its two bodies. A lid that enters its box by 3 mm was "good" while the slider of a third body was open (R-0503, now closed).
`OpenJoints.cs` follows each chain of joints between the two bodies. A body that no joint places is on the ground, and an excluded body still counts. `CheckMaking` takes the same word.
In a loop of joints, one open joint takes the word away, also when the two bodies did not move. A planar joint made from two faces does it too.
The review found one false "good", with an excluded body: corrected. Two planted faults of two made a test fail. Proofs, on Windows only, with the tests of the fits and of the making.

New tests: 12. New diagnostic codes: none. Open findings: none.

## v0.794 — The fuses, the wires and the battery in a motion (S6.10, TASK-0828)

`CheckMotion` has a line for each fuse and each wire that gets the current of a motor. It has a line for the battery when the project wants a time (ADR-0411). The motion starts again with no pause, and the
machine can also stay at its first or last place. A peak above the rating can be "good". A fuse that opens in one motion is "refused", and a battery only when pauses do not help. A hot wire is "depends".

A correction of S6.5: the least current of a motor came from the strong motor only. With a small torque, the weak one can take less. Each choice of the sheet counts now. When one motor of a circuit is late,
the other motors of this circuit are not "good" any more.

The row S6.9 is cut. The stepper stays in S6.9, because its curve needs a new table in the saved sheets. `MotorSheet.cs` and three functions of the limits of a motor leave: no program used them.

New tests: 11 cases. New diagnostic codes: none. Android: not verified yet. The proof on GitHub comes with the next run of `main`.
The review found a false "good" for a motion that starts after a long stop, and four smaller faults. All are corrected.

## v0.795 — The layers of a print count in the calculation of a whole part (S8.7, TASK-1666)

`Layers.cs` gives a whole part the stiffness of a print in a known direction. With an unknown direction it takes the softest even material, and the largest use of the strength over all
directions (ADR-0831). A strength that nobody knows or confirmed gives no number.

Case SOL-35 holds. Another agent calculated it again with its own program, and found no fault here. No program uses the code before S8.10. New tests: 11. New diagnostic codes: none. Open findings: none.

## v0.796 — The forces of a motion on one part, and a part that nothing holds (S8.8, TASK-1667)

`PartForces.cs` gives what the joints, the contacts and the air do to one part, at ten instants at most. `FreePart.cs` adds the forces of the mass, thus a thrown bar that turns has reactions
of zero within 1e-6 and the known inner force (ADR-0832). An unknown force or a shock gives no number. `CheckMotion` did not change.

The review found that an unconfirmed spring or friction did not reach the state of the forces, which could become a false "good" later. It is corrected, with a test case, and no agent read the
correction. "The same instants on two devices" follows from the operations: only Windows ran it. New tests: 6. New diagnostic codes: none. Open findings: none.

## v0.797 — Springs, stops, losses and ranges on the floor (S7.20, TASK-1664)

On the floor, `CheckMotion` now calculates the springs, the stops, the losses of the gears and the rotors of the joints. Each of the 60 runs draws its masses, its motors and its springs from their ranges (ADR-0830).
"Refused" needs that each run falls, and a range no longer stops it. The word is never "good": this needs another proof, and it is the new row S7.21. A machine that stands and hits a stop often gets no number.
Seven machines move as in the calculation in the air, within 2 mrad. The review found no false "good" and three faults, for example a lost "refused" of a spring; each one is corrected.
Local on Windows, and no full quick check on this branch. Not verified: Linux, Arm, Android.

New tests: 11. New diagnostic codes: none. Open entries: none new. Open findings: none.

## v0.798 — MuJoCo judges our motion on the floor (S7.11, TASK-1672)

The program `eng/mujoco-judge` has the mode `ground`. It calculates 16 motions of one free body on a flat floor, and `eng/judges/cases/ground/` keeps the numbers. Each one agrees with our run
within 5 % of the largest move and speed; the largest difference is 2.8 %. No code of the engine changed. A bounce with a friction above 0.1 is not compared: MuJoCo misses the closed formula there, and our run gives it (R-0706).

What is missing: the stops, the springs, the losses, the ranges, the motors and the walk. One box on its corner gets no number (R-0707). Proofs, on Windows only.

New tests: 19. New diagnostic codes: none. Open findings: none.

## v0.799 — A test robot walks on six legs (S7.14, TASK-1665)

A test robot with 18 motors walks in the calculation of the ground. It is an ordinary machine of parts, joints and motors. The cases GND-26 to 31, 33, 35 and 51 pass.
`Design.Tests` walks 1 s, and `eng/long-cases` runs the full walks of 4 s, in 2 to 14 s each. The engine did not change.
The word of a walk is in the test only: S7.15 and S7.21 bring it to the app. Finding: some sizes of step give no answer when the feet change (R-0708).
Local on Windows, and no full quick check on this branch. Not verified: Linux, Arm, Android.

New tests: 4. New diagnostic codes: none. Open entries: R-0708. Open findings: none.

## v0.800 — The card of the repeat (B6.4, TASK-0689)

« Répéter » opens one card: width, height, space or count, margin, a quarter turn, and three more fields under « Plus ».
The part shows the ribs before the create. A tap on a made row, or on its step, opens the same card and `SetRepeat` changes it.
The card tries the command on a copy of the project, off the frame. A refusal gives its reason and the count that has room.

Proofs, on Windows only: `RepeatToolTests`, and the pictures of each state on PC and phone size. Missing: the drag of the space and of the height,
the choice of another shape than a rib, and the full time of a long calculation (the card shows the seconds only).
New tests: 4. New diagnostic codes: none. Open entries: none new.

## v0.801 — The drawn path of a wire (S5.13, TASK-1669)

A project keeps the drawn path of one wire or of several wires. `SetWirePath` and `RemoveWirePath` change it, `GetWirePaths` reads it. The points stay on their parts. The length of the path, with its bends and its slack, replaces the
typed length in the electric check. An unknown length of the path stays unknown there. ADR-0834 gives the rules. The saved form only gets a new kind of record.

A correction of v0.790 (TASK-1661): the heat of a small box with thick walls now gives a temperature that is not too low.

Proofs, on Windows only: cases 32 and 33, each kind of step that moves a point, and the kept project `wire-and-its-path`. What is missing: the clearance of the path (S5.14) and the window (S5.8).

New tests: 6. New diagnostic codes: `E-WIRING-PATH-INVALID`. Open findings: none.

## v0.802 — The clearance of a wire (S5.14, TASK-1670)

`CheckWirePath` says if the wire of a path passes between the bodies: the free distance, the sharp edges, the bend radius, and the way of its plug along the wire. A body that nobody can read near the wire gives
"not-verified". A plug with no sure way, or a cable that is too short, gives "depends". ADR-0834, items 5 to 7, gives the rules.

Proofs, on Windows only: case 34, the hole of case 29, the scenes of the words, and 60 random boxes against points on the true arc. What is missing: the window (S5.8). `docs/limits.md` gives the other limits.

New tests: 27. New diagnostic codes: none. Open findings: none.

## v0.803 — Light and shadow in the drawing (B7.12, TASK-1675)

One sun gives a soft shadow on the parts and on a round floor of light, and the sky gives a soft light to the faces in the shadow (ADR-0838).
A face in the sun, a mark, an edge and a dimension keep their colour. `SunLight.Work` holds the direction, the force and the softness, for the row B7.13.
Over 16 ms for one frame, the shadow waits until the view stops. Three frames over 100 ms, one after the other, end it.

Proofs, on Windows only: a block of 20 has a shadow of 20 within 2 pixels, and an agent looked at 16 pictures. A frame needs 0.1 to 1.9 ms on the PC. The phone was not tried (R-0127).
New tests: 8. New diagnostic codes: none. Open entries: R-0127.

## v0.804 — A stepper keeps its place, or it is refused (S6.9, TASK-0829)

The sheet of a stepper has the table `curve`: its torque at each speed, for each voltage. `CheckMotion` gives a word with it (ADR-0412).
More than the curve is `refused`, and the reason says that the stepper loses its place. At most 10 % below the curve is `depends`. With no curve, or faster than its last speed, the word is `not-verified`.
The review found two false "good". One sheet can have a voltage two times, as "24 V" and "24.0 V"; a servo had the same fault. A servo beside a stepper on a driver was "good", but nobody calculates the current of that driver.

Each one is now `not-verified`.

Proofs, on Windows only: the case MOT-38, `CheckMotionTests` and `ComponentSheetTests`. Missing: a stepper on a floor, in `CheckStance` and in its circuit, and the resonance.
New tests: 12. New diagnostic codes: none. Open findings: none.

## v0.805 — A block becomes a box by its inside sizes (B4.4, TASK-0690)

`SetHollow` changes the wall, the open faces and the part that stays of a `HollowBody` step (ADR-0314). « Vider » is one card for the create and the change:
three inside sizes, the wall, « du dehors » or « du dedans ». A tap on a side opens it or closes it. 100, 60, 30 with a wall of 2 give 104 x 64 x 32 outside.
At a later round the card writes the true wall, and « Arrondir aussi l'intérieur » puts the round before the hollow. A size that breaks a later step says « Pas vérifié ».
On an upright display the part goes above the card. Milestone 4 is complete.

Proofs, on Windows only: `hollow.json`, a chain of changes against a new hollow, `HollowToolTests`, and the pictures on PC and phone size.
Two looks of a reviewer at `SetHollow`. Missing: a hollow with holes, and one wall of another thickness.
New tests: 33. New diagnostic codes: none. Open entries: none new.

## v0.806 — One tap rounds one edge (B3.4, TASK-0691)

« Arrondir » is in the bar and on the ring (key A), with one card for a round and a bevel. A tap on an edge adds it to the step, and a tap on a chosen edge takes it out.
« Tout le tour » takes the outline of the side in the hand, and « Les 4 coins » the four standing edges. At a round corner the card tells that the line comes too.
Another size at a corner that has one is refused with that reason. « Tout passer à » changes the whole step, and « Enlever » removes it. The history opens a step again.

Proofs, on Windows only: RND-31, 57, 58, 59 and 60 through the window (`RoundToolTests`), and the pictures on PC and phone size.
Missing: the handle that a person pulls for the size, and an edge that is not straight.
New tests: 12. New diagnostic codes: none. Open entries: none new.

## v0.807 — The wiring in the window (S5.8, TASK-1678)

The tool « Câbler » of the space « Assembler » adds an electric part from the library, puts its body in the scene, connects two pins, takes the length of a wire, and confirms the order of the pins of a plug.
Each part and each wire has its word, with the worst reason first. A wire holds also what its two ends say. The window calculates nothing.

Proofs, on Windows only: case 2 and a circuit that is good, each by hand in the test window at three sizes, and 42 pictures. What is missing: the ready-made cable, the list of the connections and « Corriger » (S5.10).

New tests: 7. New diagnostic codes: none. Open findings: none.

## v0.808 — The wiring on the phone (S5.9, TASK-1679)

Five touches and no drag make a wire at 360 x 640: a part, its pin, the other part, its pin, « Créer ». Each target has 48 units. The view moves up when the tool opens, so its sheet hides no part.

Proofs, on Windows only: `PhoneTargetTests`. Not tried on the real phone.

New tests: 1. New diagnostic codes: none. Open findings: none.

## v0.809 — The word "good" for a machine that stands on the floor (S7.21, TASK-1676)

`CheckMotion` can say "good" for a machine that nobody holds and that stands on the floor, and gives the friction that it needs. The lowest friction, both ends of each value with a range,
and a start 0.1 mm higher and turned by 0.1 degrees must all stand (ADR-0839). A shock has a force from a lowest one to a highest one, and its word is "it depends".
A walk, several feet, a held machine, and the bounces and the orders of the shocks have no "good" yet: row S7.22, and S7.15 waits for it.
Limits: a narrow machine, or a small one that moves a heavy arm far, is "it depends" also when it stands well. A factor 2 on the energy of the start is a choice.
Proofs, on Windows only: the closed forms, two planted faults, and a review that found eight faults in the proofs, each one now corrected.
New tests: 8. New diagnostic codes: none. Open entries: none new. Open findings: none.

## v0.810 — The fourth codebase review of 2026-12-26 is a record (P0.531, TASK-1680)

`docs/reviews/2026-12-26-d-codebase-review.md` examines `8f4c46ff..92939fea`, 43 entries. The reading found no false "good" and no old project with another design. Open: 8 medium and 15 low.
Fixed: E296, V257, V263. New, both low: the last calculation of a motion can have an error above its margin (E307, known since v0.767), and the card of a row replaces the change of an agent (V264).
S8.10 must show that the worst stress is at an instant that `PartForces` keeps. S5.10 corrects E294 first. The register has 11 open entries. The app does not change.

Not verified: no example, no app and no phone ran. No run of `main` was read. New tests: 0. New diagnostic codes: none. Open entries: none. Open findings: the list is in the review.

## v0.811 — The stress at one place has an error, and a sharp corner has no number (S8.6, TASK-1671)

`StressStudy` in `Design.Mechanics/Solid/Corner.cs` gives the stress at a place of a solid part with its error, and the highest stress of the part. A sharp inside corner, and a round form smaller than a brick, have a reason and no number. ADR-0835 gives the rules.

Proofs, on Windows only: cases 27, 30, 32, 33, 37 and 38, a judge at about 33000 places of balls and shafts, two planted faults.

What is missing: no program uses it before S8.10. That row decides what the app says beside a support, and if a small hole gets smaller bricks. The law of B6 for a sharp corner of printed PLA is not done.

A review in two looks found false numbers at shallow grooves inside one brick. They have no number now, and the grooves are tests.

## v0.812 — The card of the catch and « Pencher la boîte » (B5.7, TASK-0692)

« Le cran tient-il ? » in the card of a closed lid opens the answer card with each state of `resistance.md`, A9, and a slider that turns the drawing of the box: the lid stays, trembles or slides out. The slider is for an empty box. Without a number it does not show. The first question of a lid is one saved step. The line « Préparation des fichiers… » stayed after a cancelled dialog: corrected. `Catch.LockDegrees` waits for the row B5.10, which shows a clip.

Proofs, on Windows only: `CatchToolTests`, `MakingDialogsTests`, pictures at 1440 x 900, 384 x 823 and 360 x 640. The state of a stopped calculation has a test and no picture.

New tests: 10. New diagnostic codes: none. Open findings: none.

## v0.813 — The usual landings and the walk get a number (P0.530, TASK-1677)

A box that lands on a corner and sticks, a box that lands flat and slides, and a high box that rocks now have a number.
The walk of the test robot has the same distance with steps from 0.1 to 10 ms. The law of a contact holds at the end of the step.
The solver lets the contacts come in one at a time when its loop fails, and a third proof counts the corners of one face together.
Proofs, on Windows only: 19 motions against MuJoCo inside 5 %, 150 throws (GND-41), and a search for second answers.
Open: a flat face that slides and turns (R-0709), and two stops in turn (R-0702), which has another cause.
New tests: 11. New diagnostic codes: none. Open entries: R-0709. Open findings: none.

## v0.814 — The answers of the printed board with one layer exist before their code (S9.0, TASK-0830)

22 files in `Design.Tests/Boards/Cases/` hold the cases 1 to 14, 19, 21 to 26 and 33 of `circuit-imprime`: gaps, joints, holes, heat of a track, files for the maker and KiCad. No code uses them yet: S9.2 is the first row that does.

A second agent calculated them again with its own program: 145 of 145 numbers, 49 of 51 words and each planted error agree. It found no false "good". Its twelve findings are corrected: for example, a missing connection had no word, and a current did not say that it is exact.
Two choices: between 15 and 16 V the larger gap (0.25 mm) counts, and a gap in copper has no tolerance, not even 0.000001 mm.

Corrected in the sheet: the example of case 24 is 10 mm, not 20 mm, and the planted "+ 0.08" of case 8 shows on the LED only.
`done.json` did not have the row S5.14, which is merged since v0.802. It has it now.

Not verified: no KiCad ran, so the names of its faults come from the sheet, and nobody knows here if it checks the ring of a bare hole (S9.15). No maker read a file. The sheet of the DRV8871 was not opened again (S9.3).
The runs 51949588067 and 51955966314 of `main` are red only because GitHub gave no macOS runner. Each other job is green, and the comparison between the systems did not run.
New tests: 0. New diagnostic codes: none. Open findings: none.

## v0.815 — A motor, a spring and a transmission in the window (S3.7, TASK-1682)

The card of a joint has its transmission, its motor and its springs. The window sends the commands of S3.1 to S3.6 and calculates nothing. The five kinds of transmission give one ratio, and a loss with no value is « Pas vérifié ». A number that a person types is « Supposé » until he says its origin. Another motor keeps its place, and « Annuler » gives the old one back.

Proofs, on Windows only: `DriveToolTests` presses each target at three sizes, and 30 pictures. Not tried on the real phone. The window has no field for the direction of a spring, a second motor of a joint, or a chain of transmissions.

New tests: 12. New diagnostic codes: none. Open findings: none.

## v0.816 — The list of connections, the ready-made cable and « Corriger » (S5.10, TASK-1681)

The tool « Câbler » counts the refused connections, joins two plugs with one cable, and tries at most three corrections on a copy of the project. Each one shows its words before and after. None adds a refusal or a "not verified".

The check compares a fuse with each wire behind it, and adds the currents of the pins of a card. E294 is corrected: exchanged sides or a negative current never give "good".

Proofs, on Windows only: cases 9, 13, 20 and 27 in the test window, 18 pictures. Two reviews found five false "good"; each input is a test. Case 9 has no simple correction, and the page says so. Not tried on the real phone.

New tests: 37. New diagnostic codes: none. Open findings: none.

## v0.817 — "Good" for a machine on several feet, and the friction that a motion needs (S7.22, TASK-1683)

`CheckMotion` can say "good" for a free machine that stands on several feet with motors. One motor alone must hold the whole push of the floor, at its top speed and after its losses (ADR-0843).
When the friction of the floor is not known, or decides, the answer gives the friction that the motion needs, from 13 to 19 tried frictions. That number is never a "good".
A walk that lands or slips, a held machine, and the bounces and the orders of the shocks have no "good" yet: row S7.23, and S7.15 waits for it.
Proofs, on Windows only: the effort of one leg by hand, the closed form of a slide, two planted faults, and a review that found one false "good" (a motor that turns fast), now corrected.
New tests: 19. New diagnostic codes: none. Open entries: none new. Open finding (low): a run that stops at its first landing with an unknown friction gives no range of tried frictions; its word stays "not verified".

## v0.818 — The answers of the board with two layers and of the robot board exist before their code (S10.0, TASK-0831)

11 files in `Design.Tests/Boards/Cases/` hold the cases 15 to 18, 20 and 27 to 32 of `circuit-imprime`: driver limit, chip heat, necks of the plane, one connection, currents, layout, heat map, posts, signals and supply. No code uses them yet: S10.1 is the first row that does.

A second agent calculated them again with its own program: 92 of 92 numbers and 53 of 53 words agree. It found one false "good": the sheet read the heat of a post at the centre of the hole, where no plate is. The plate under the post is hotter, so the last good current is about 0.15 A, not 0.19 A. Its other findings are corrected also.
Two choices: a clock line is never "good", also when its rise time is known, and the word for the posts comes from the highest square that the post touches.

Corrected in the sheet: cases 16, 18, 28, 30 and 31, and two rules of section 6.

Not verified: no measure confirms the heat map. The sizes of the part bodies are supposed; they change only the low side. The high side of the chip leaves out about 3 K at 0.72 A (tracks, holes, spokes), and `PCB-16` says so for S10.3. No path with two layers and a via has a number.
New tests: 0. New diagnostic codes: none. Open findings: none.

## v0.819 — The calculation of a whole part has a memory limit, a progress and a stop (S8.9, TASK-1673)

`Front.cs` stores less and works on several threads. The forecast of the memory holds 5 %: 739 and 711 MB in use for a forecast of 737 MB, 430 and 440 MB for 445 and 457 MB.
A study stops at most 0.27 s after the order, and it tells how many of its three grids have an answer.

The large cases SOL-36, SOL-39 and SOL-58 pass in `eng/long-cases`. The phone did not run it ("pas essayé sur le téléphone"): the next stop row measures its memory. New tests: 1. New diagnostic codes: none. Open findings: none.

## v0.820 — The app answers how far a whole part bends, and a person and an agent get the same file (S8.10, TASK-1674)

The query `CheckStrength` reads a saved question of the kind `whole`: the held faces, and the forces or a motion (ADR-0837). It gives the bend with its error and one line for each unknown.
With a motion, a coarse grid compares each different instant and three grids study the worst one. No line says "good": the stress waits for S8.6, and the word for S8.14. The window comes in S8.11.

The review found a wrong bend (0.05 mm for 0.53 mm), a stop that was up to 5 s late, and two missing lines. Its second look found a long comparison with no progress, and no false "good". All are corrected.
New tests: 25. New diagnostic codes: `W-STRENGTH-MEMORY`. Open findings: none. Not verified: the phone.

## v0.821 — « Languette » and its groove in one tool (B5.12, TASK-0693)

`AddTongue`, `CutTongueGroove` and `SetTongue` put a tongue on one edge, on several edges or on the whole rim, and cut its groove in the other part with the gap of the function (ADR-0315). The two follow a new size of the box. A wall under 0.8 mm is refused with its place. In the window, « Languette » takes the edge, « Tout le tour », the two sizes, the other part and « Créer »; one undo removes the two steps.

Proofs, on Windows only: `TongueTests` with the case file of a second agent, two planted faults, `TongueToolTests`, and pictures at 1440 x 900 and 384 x 823.

New tests: 44. New diagnostic codes: `E-TONGUE-INVALID`, `E-TONGUE-NO-ROOM`, `E-TONGUE-NOT-FOUND`. Open findings: none.

## v0.822 — The wiring notice: one step for each wire, as PDF, SVG and CSV (S5.16, TASK-1689)

`GetWiringSteps` gives the wiring in order: the addresses, the minus wires, the plus wires, the signals, the motors, and the source last. The tool « Câbler » shows the steps, and a touch says that one is done. The files draw each plug from the side of the wire, and end with the list before the first power.

No line of the window breaks inside a number now, or between a number and its unit.

Proofs, on Windows only: case 35 in the kernel and in the test window at three sizes. Two agents that saw only the PDF wrote the 14 connections without a fault. The steps that are done stay on the device. Not tried on the real phone or on paper.

New tests: 12. New diagnostic codes: none. Open findings: none.

## v0.823 — A lag near its limit has a larger error (P0.532, TASK-1686)

Finding E307 is corrected. A motor that arrives late could have a false lag with a small last change, so a word near the limit could be wrong.
`SettledMotion` makes one more run with 11/32 of the steps when a number is above its margin. `FollowedOrder` leaves to a limit 10 times the last change, 5 times the gap to that run, or 2 margins.
`CheckMotion` shows this estimate. 531 machines keep their words, and their time goes from 5.6 s to 6.3 s. Proofs, on Windows only: 650 random arms against 16 times more steps, and a reviewer with 7913.
Open: in 25 of 7913 arms the error is still above the estimate (R-0710). The motor of such an arm is above its limit, so "good" is not possible. R-0702 has another cause.
New tests: 6. New diagnostic codes: none. Open entries: R-0710. Open findings: none.

## v0.824 — CalculiX judges our strength of a solid part (S8.13, TASK-1684)

The window shows no change. A person runs `eng/calculix-judge/run.js` on the PC, and CalculiX 2.24 does not run in a test (ADR-0600).

- 21 expected answers of the cases 17, 20, 26, 27, 31, 32, 36 and 41 agree with CalculiX, with two elements on three grids. JUD-9 to JUD-12 pass.
- On two fine grooves of 8 and 10 degrees and one round inside corner our stress is too small, and it says "not accurate" each time. No false "good", and no fault of S8.6.

Proofs, on Windows only. On these three parts we refuse, so they do not show that an accurate number of ours is right. Tests: 24 more. New diagnostic codes: 0.

## v0.825 — How far the loads can grow before a part goes out to the side (S8.12, TASK-1685)

The window shows no change: row S8.10 uses the number (ADR-0844). `BucklingStudy` gives the number for a held solid part, with all its thin walls.

- Case 22 holds at 2 %. A thin wall agrees with CalculiX at 2 %, and an angle with large bricks at 5 %.
- A second calculation proves that no easier way out was missed. A free part, a coarse grid or a large movement gives a smaller number or no number.
- Half of the number is for a real form, and a pressure loses one more quarter, because it turns with its wall.

Proofs, on Windows only. The review found no false "good", one number that was too large and three smaller faults; all are corrected, and no other agent read the corrections. Two planted faults made tests fail. Tests: 7 more. New diagnostic codes: 0.

## v0.826 — The floor and « Équilibre » in the window (S7.13, TASK-1688)

The space « Vérifier » has the tool « Équilibre »: a person sets the height, the slope and the surface of the floor, and reads the word of `CheckStance`, the margin in mm and the reason in plain words.
The scene shows the floor, the feet that touch, the line around them, the point below the mass centre, and an arrow at each foot that slides. The query `GetStanceMarks` gives these places (ADR-0846), and it gives no word.
One tap makes a round foot from a body, or says that the floor of the person holds enough.
The window cannot write the mass of a body yet. So a part that has only its material shows « Ça dépend », and never « Bon ».
The marks during the play are not made: row S7.15. S7.15 waits for S7.21 again, and S7.13 did not wait for S3.9.
Proofs, on Windows only: pictures on the four sizes. No try on a real phone.
New tests: 14. New diagnostic codes: none. Open entries: none new.

## v0.827 — The space « Animer », with its play bar and one list of orders (S3.8, TASK-1687)

The space « Animer » has a play bar and one list « Ordres ». A person types a line, waits, pulls a part and undoes.
The hand, the typed text and the agent store the same orders. A pull adds one order of 1 s at the end of the list.
Playing changes nothing in the project. With no speed, the bar plays at 40 mm/s or 90° each second, and says « pour regarder ».
A phone found one fault: a press on a line was lost when the sheet moved in the same frame. It is corrected.
Proofs, on Windows only: `OrdersToolTests` at three sizes, `OrderWordsTests`, `PlayBarTests`, and 15 pictures. Not tried on the real phone.
Open: the window makes one motion, and it does not play an order that waits for a sensor. The check of the motion is S3.9.
New tests: 41. New diagnostic codes: none. Open findings: none.

## v0.828 — Grooves, holes, a grid and copies left out in a repeat (B6.5, TASK-0694)

- `RepeatShape` and `SetRepeat` have the shapes `groove` and `hole`, a grid (`pitch2`, `count2`) and the copies left out (`skip`) (ADR-0316).
- The card of the repeat has these choices. A tap on a copy takes it out, and « Remettre » puts all back.
- The card gives the thinnest wall behind a groove. It warns below the limit of the project, also when the result is undecided.
- REP-9, REP-17 and REP-23 pass. An old project does not change: the new fields can be absent.
- One review by another agent: five findings, all corrected. A second tap on the same face no longer leaves the card with "Pas vérifié".
- Open: a round hole and the other sections. On a phone of 360 x 640 the card hides about half of the part.

## v0.829 — The tool « Caméra et lumière », with views that the project keeps (B7.13, TASK-0695)

The person keeps a view with a name, a lens in millimetres or no perspective, and a light with its force and its shadow. The view comes back the same after save and open, on a computer and on a phone.
The agent does the same with `AddSavedView`, `SetSavedView`, `RemoveSavedView` and `GetSavedViews`. No check and no calculation reads a view, and a test holds it (ADR-0317).
A lens counts on the short side of the picture. Thus a long part framed on the PC can go over the edge on an upright phone.
Proofs, on Windows only: the kept project `saved-views`, pictures in three sizes, and one review of the saved form. It found a light too short for the window, now refused. Not tried on the real phone.
ADR-0817 gave the picture of the sheet to B7.13. The row B7.8 does it, and the line is corrected.
New tests: 7. New diagnostic codes: 3. Open findings: none.

## v0.830 — Draw the path of a wire by hand (S5.15, TASK-1690)

The tool « Câbler » has the page « Dessiner le chemin ». A touch on a hole gives a point before it and one behind it, and a touch on a part gives one point above its side. A drag moves a point, and a long press opens its ring: move, clip, delete. The two ends come from the plugs. The page shows the length to cut and the word of `CheckWirePath`.

A path of a cable now gets its word in the window. Before, the window looked for it with the wrong id. `CheckPlugAccess` gives the place of the plug.

Proofs, on Windows only: a path through two holes by touch only, in the test window at three sizes, with pictures. Not tried on the real phone. With no plug place, there is no drawing.

New tests: 4. New diagnostic codes: none. Open findings: none.

## v0.831 — A lid that is put on: a plate, and a rim that goes into the opening (B5.13, TASK-0696)

`CutForLid` and `SetLid` have the kind `rim` (ADR-0318), with the added fields `rimDepth`, `rimThickness` and `gap`. The walls go up by the depth of the rim, so the space under it does not change.
One gap is on the four sides. With an opening of 100 x 60, « Entrer facilement » permits 0.17 to 0.52. A gap of 0.35 is "good", and 0 is "refused". The lid comes off straight up.
The card of the lid has « Emboîté ». `catch` = `arms` is only a word until B5.10: the card says that the force is not verified. In each card that scrolls, the bar no longer covers a button.
A second agent wrote the volumes and the gap first. A reviewer found one false "good": a plate that left a wall when the rim moved to one side. It is corrected, with its two sizes as tests.
New tests: 8. New diagnostic codes: none. Open findings: none.

## v0.832 — The window shows how a whole part bends and where it is loaded most (S8.11, TASK-1691)

`CheckStrength` gives the highest stress with its error and its place, or the reason that there is none. It never says "good". For a motion, it says that it looked at ten instants only.
"Toute la pièce" on the card "Ça tient ?" shows the bend, five colours and the bent shape with a slider. The colours compare places of one part, not a limit of the material.
The drawing is in the answer in memory only. A project and a kept answer do not have it. A part that is too large for the device is "pas vérifié".
Proofs, on Windows only: the formula of a bar, one reviewer for the stress, pictures at 1440 x 900, 384 x 823 and 360 x 640. Not tried on the real phone.
Not done: a section does not cut the bent shape, and a sharp corner has no button that shows it.
New tests: 2. New diagnostic codes: none. Open findings: none.

## v0.833 — A wire through a joint: long enough, not bent too much, and free, for the whole travel (S6.3, TASK-0833)

The query `CheckWireMotion` judges each section of a wire path between two clamps that one joint moves (ADR-0414).
It gives the missing length, the largest bend and the bodies that the wire can touch, with the angles of the joint.
It needs the free length of the wire. Without it, the word is "depends" at best. The life of the wire is always "unknown".
Clamps out of one plane and a second joint that moves give "depends". Several joints in one section give "not verified".
The review found no false "good". It found a locked joint that counted as a full turn, and it is corrected.
Local result on Windows. The window comes with S6.4. New tests: 35. New diagnostic codes: none. Open findings: none.

## v0.834 — « Jouer » asks for the word of a motion, and a card shows it (S3.9, TASK-1693)

In « Animer », « Jouer » plays the asked motion and asks `CheckMotion` at the same time. The one card of the window shows its word.
The card has one line for each motor, one for the contact between the parts, and what the calculation does not count.
While it calculates, the card has « Arrêter ». A change of the project makes the answer old, and only « Jouer » calculates again.
A reason that the window does not know is "pas vérifié". The project never changes when a motion plays.
Not done, and permitted by the row: a curve. The calculation keeps no point of it, so the asked and the calculated motion are not side by side.
Local result on Windows, with pictures at four sizes. Not tried on the real phone. New tests: 11, and 1 with pictures. New diagnostic codes: none. Open findings: none.

## v0.835 — The page Fabriquer writes a picture of a saved view, with its light and its shadow (B7.8, TASK-0697)

The button « Image » gives a PNG of 1920 x 1080 with no control on it. It takes the last view that the person chose in « Caméra et lumière ».
With no chosen view, or if that view is removed, it takes the view and the light of the screen. The message names the view.
A dialog that the system refuses no longer replaces the file that waits.
A window with the same short side shows the same pixels: fewer than 1 of 1,000 can differ. A section, a selection and a preview are not in the picture.
The PC and the phone use the same way as the other files. `Png.cs` is now in `Client.Core`.
Not done: the sheet of ADR-0817 has no picture of each part, and no row does it. Its line that named B7.8 is corrected.
Local result on Windows. Not tried on the real phone. New tests: 5. New diagnostic codes: none. Open findings: none.

## v0.836 — A wire through a joint, in the window (S6.4, TASK-1694)

The page « Dessiner le chemin » gives the answer of `CheckWireMotion`: the fault, its angle and the missing length, for example « À 180°, il manque 10 mm de fil. ».
A touch on the sentence shows the machine at that angle, with the refused part of the wire in red. A button plays the travel with the parts and the wire. The project does not change.
A person types the free length between the two clamps. The project does not keep it. Between the clamps the wire is a straight line.
Corrected (S5.15): after a move of the second part, a drag of a point in the window put its points on the first part.
Local result on Windows, with pictures at 1440 x 900, 384 x 823 and 360 x 640. Not tried on the real phone.
New tests: 4. New diagnostic codes: none. Open findings: none.

## v0.837 — A rigid machine that slides on the floor can be "good" (S7.23, TASK-1692)

`CheckMotion` says "good" for a machine that slides or lands, only when each friction, each bounce and each order of the shocks gives the same word (ADR-0849).
The machine must be rigid: each joint is fixed, it has no spring and nobody holds it. The way of each corner of each body must stay in the gap.
A machine that walks with its motors, and a held machine that presses on the floor, stay "it depends" (R-0711).
The review found one false "good" of the line of the floor: the top of a high body moved more than the gap. It is corrected, its input is a test, and the second look is sound.
Local result on Windows. New diagnostic codes: none. Open findings: none.

## v0.838 — The fifth codebase review of 2026-12-26 is a record (P0.533, TASK-1696)

`docs/reviews/2026-12-26-e-codebase-review.md` examines v0.809 to v0.836. It found nothing critical and nothing high.
One new medium finding, E308: the check of a tongue does not see a cut that comes after a move of the part, so it can accept a wall that is too thin. A run confirms it.
Two new low findings, V265 and V266. E294 and E307 are fixed. Open now: 8 medium and 16 low.
Corrected: `docs/limits.md` and `docs/fr/ce-que-l-app-sait-faire.md` had false counts. The window sends 105 of the 134 commands and 48 of the 67 queries.
Not examined: the app, the phone, and the runs of `main` on GitHub.
New tests: none. New diagnostic codes: none.

## v0.839 — The window plays the calculated motion of a machine on its floor (S7.15, TASK-0834)

`CheckMotion` gives the largest slip in one step, the part of each motor that a motion on the floor uses, and the places of the bodies and of the feet for each 10 ms.
The two new numbers are absent when the last two runs do not agree. The places are for the window only: no file and no client on the network has them.
In « Animer », the first « Jouer » plays the asked motion and calculates. The next one plays the calculated motion, with the marks of the feet: touches, slips with its mm, in the air.
The card gives the distance, the slip, the tilt, the most loaded motor and the count of the 60 runs. « Garder l'essai » keeps two runs beside the project, and the card compares them.
The word of a walk did not change: with motors it stays "it depends" (R-0711). « Accepter cet écart » is not made, because it changes no word.
Corrected: a card that grew with its answer could hide the part on a phone. The view now goes away from it.
Corrected (S8.11): the direct answer of `CheckStrength` also sent the drawing of the bent part to an agent. It is for the window only.
Local result on Windows, with pictures at 1440 x 900, 384 x 823 and 360 x 640, on a block that slides with an arm. The robot with six legs is not in a project yet, so its walk was not seen in the window. Not tried on the real phone.
The last run of `main`, 51994251393, has no failed test: its Windows job stopped at its limit of 20 minutes. The run before it needed 17 minutes, so the tests are near the limit.

New tests: 10. New diagnostic codes: none. Open findings: none.

## v0.840 — The tests are faster, and GitHub tests the optimised code (P0.534, TASK-1699)

The jobs "Gate" of Windows and macOS stopped at 20 minutes since v0.834, with no failed test. The limit is 30 minutes for now (R-0713).
`Design.Tests` needs 1,231 s in place of 2,188 s, and 983 s with the optimised code (4 threads, without the governance tests). A part of this gain comes from a quieter PC. The processor time is 1,818 s, 1,250 s and 828 s.
GitHub builds with `-p:Optimize=true` (ADR-0856). The local builds do not change.
Changed classes: `ObjectFileTests`, `SeveralMotorsTests`, `CheckMotionGroundTests`, `SolidStudyTests`, `HingeTests`. Nothing moved to `eng/long-cases/`.
Less is proved in two places: the motion of the leg stops at half of its step, and the grids are counted on a bar with no load.
Local result on Windows. The time on GitHub is not measured yet: read the next run of `main`.

New tests: none, and one double test left. New diagnostic codes: none. Open findings: none.

## v0.841 — The English texts are corrected, with four small corrections (P0.279, TASK-1698)

`Client.App/Texts/en.json` was read one time against `fr.json`, and 115 texts changed. "part" replaces "body", and "Touch" replaces "Tap".
`WindowTextGateTests` already refuses a missing text, so there is no new test. T226 is closed: `@design` has `Design.Values`.
Three comments no longer speak of the old window, and `docs/design/objects.md` gives 2.23 for case 4-C.
T228 stays open: the phone build adds 76 seconds on a first build, over the limit of one minute. V258 stays open: it is more than ten lines.

## v0.842 — « Voir » and « Corriger » on the card of a motion (S3.10, TASK-1695)

The card of a motion has two buttons. « Voir » goes to the instant of the first fault and takes the view to its place.
« Corriger » gives at most two changes: the same motion slower, at most 8 times, or another motor of the library.
The program calculates each change on a copy of the project. It shows only a change that gives « Bon ».
Nothing changes before « Appliquer ». One undo takes the change back.
Another ratio and a spring are not proposed. No motor of the library passes today, because its sheets do not give each value.
Local result on Windows, with pictures at three sizes. Not tried on the real phone. New tests: 3 (one is a picture).
New diagnostic codes: none. Open findings: none.

## v0.843 — A saved view follows a part that moves (B7.14, TASK-0698)

« Caméra et lumière » has the line « Suivre cette pièce » in the space Animer (ADR-0852). While a motion plays, the part keeps its place on the screen within 2 pixels, on PC and phone sizes. The hand still turns and zooms.
A saved view keeps the followed part in the project (`FollowsBodyId`, optional). Its values are for the part at rest. Each kept old project opens with the same design.
A part that left: the window says it one time and the view stays in place. A part that a hand pulls is not followed.
One review accepted the saved form, with two low findings, both corrected. The row also corrects the no-break space of five French texts of S3.10.
Local result on Windows, with pictures at three sizes. Not tried on the real phone. New tests: 4. New diagnostic codes: none. Open finding: at 384 x 823 the card of a motion calculation lies over the card « Caméra et lumière » until the person folds it.

## v0.844 — The air can take away the word "good" of a motion (S3.11, TASK-1697)

The card of a motion names the air in "Pas compté", with a high estimate of its force (`Design.Mechanics/Air`, ADR-0853).
`CheckMotion` calculates each motion again with four pushes of the air. If a push changes a "good" line, the word is "it depends".
Two motors of one source have the four pushes together. A run faster than its order proves no "good": a second guard, which changes no word today.
A machine on a floor keeps its words, and the card says that the air is not counted (R-0712). The method number of `CheckMotion` is 7.
Local result on Windows. New diagnostic codes: none. Open entries: R-0712. Open findings: none.

## v0.845 — The column « Programmer », with its conditions and its trials (S6.1, TASK-1700)

The column of the motion has four folded lines: Scène, Capteurs, Conditions, Essais. The list of orders has now a group, a repeat, a wait for a component with its maximum and an output on or off (ADR-0854).
`SetMotionConditions` keeps the gravity, the friction factors and the accepted delay of a project. The calculation counts them, and they are in the key of its result.
`AddMotionTrial` gives a name to a kept result. The numbers stay in the result file of S7.15. « Garder l'essai » writes both, and the third trial removes the oldest one.
A wait for a component and an output give « Ça dépend » until S6.2. A turn of n degrees and a released motor stay « not done yet » (S6.8).
The schema test of the event payloads failed since B7.14, because `FollowsBodyId` was absent. It is corrected here.
Local result on Windows, with pictures at the sizes of the window, but not at 800 x 1280 with the hand. Not tried on the real phone. New tests: 6.
New diagnostic codes: `E-MOTION-CONDITIONS-INVALID`, `E-MOTION-TRIAL-NOT-FOUND`. The review of this row is made with the one of S6.2.

## v0.846 — An order waits for a sensor that has a name (S6.2, TASK-1701)

« Attends Butée au plus 2 s » ends when the sensor touches. With no touch in time, the word is "refused" and the whole list stops at the maximum (ADR-0855).
A sensor is a component with four settings: `watchJoint`, `watchBody`, `activeWhen` and `touchAt`. There is no new record, and a motion with no wait keeps the key of its result.
Only `touchAt`, the instant that the person gives, can give "good", and the answer says so. A sensor on a joint or on a body stays "it depends". A sensor that is not connected is "refused".
The line « Capteurs » shows each sensor of the motion, and the pad sets its instant. The pad now accepts an empty field where a value can be absent: before, a condition of S6.1 could not lose its value.
Local result on Windows. Not tried on the real phone. New tests: 6. New diagnostic codes: none. Open finding: R-0714, two other tools have the same fault of the empty field.

## v0.847 — A new size of a tongue judges the wall after a move and a union (P0.535, TASK-1704)

Finding E308 is corrected. `SetTongue` follows the part of the tongue and the part of the groove through later cuts, moves, turns, unions and intersections. A thin wall gives `E-TONGUE-NO-ROOM` with the present place.
A later union that fills the groove also refuses the size. The review found this case.
A step that the check cannot follow, or a joined mirror with a change after it, gives the warning `W-TONGUE-NOT-JUDGED`. The size is stored, and the card says "not verified" (ADR-0315 item 7).
A stored command opens without the new judgement. The lip, the catch, the hinge and the box of the lid do not have this fault.
Not judged: a union that buries the tongue itself, and a separate copy of the part that is cut later.
Local result on Windows. New tests: 18 rows of one table. New diagnostic codes: `W-TONGUE-NOT-JUDGED`.

## v0.848 — An answer never covers the buttons of the camera on a phone (P0.537, TASK-1706)

The job of Linux on GitHub was red two times. A repetition of the test under load found two causes.
On a small display, the answer of a motion opened over the card « Caméra et lumière », and a tap on « Suivre » went to the answer. The answer now waits until that card closes (`Client.App/WindowDispatch.Motion.cs`).
The helper of the tests of the orders waited a fixed time for a reading beside the window. It now waits for the end of the reading.
The lost tap came back 51 times in 815 runs with the old code, and no time in three runs of 30 seconds with the new code. The proof on Linux is the next run of GitHub.

## v0.849 — One place for the common procedure, and a lower cost of the development (P0.538, TASK-1707)

The owner asked on 2026-12-26 for a lower cost of the development with the same quality. `docs/design/order.md`, section 2, holds the common procedure alone. `CLAUDE.md` keeps the invariants, the decisions of the owner and a short start for each role.
A scheduled session runs `lane.js due` one time, never `take`, and does one row. An agent verifies the lane with the number that its prompt gives before each commit. With no number, the coordinator commits.
There is one sequence of checks (step 10). One person closes with `close.js`, with no `lane.js done` after it (step 14). The coordinator chooses the model and the effort for each agent.
Five finished lines left the plan: the old rule on the order of the tasks, the corrected rule on a new command, and three lines on the checks of the plan before the go.
The profiles of the agents, the scheduled instructions and the measuring tools are local files. Git does not hold them.

## v0.850 — The current on the card of a motion (S6.6, TASK-1703)

The card of a motion shows, for each motor, the lowest voltage, the voltage that the motion needs and the highest current. It also shows the fuse, the heat of a wire and the time of the battery.
One line of the circuit is always on the card. The other ones are behind « Autres lignes » when there are too many. « Voir » goes to the instant and selects the part.
« Jouer » now gives the check the voltage of the sheet that is nearest to the one source (ADR-0858). Before, a motor with several voltages had no word.
Machine A is "good" for a slow motion and "it depends" for a quick one. Machine B is "it depends" at best. Its lever is shorter in the test, because the contact reads at most 400 places.
There are no curves of voltage and current: the answer of `CheckMotion` has none.
Local result on Windows, with pictures at 1440 x 900, 384 x 823, 823 x 384 and 360 x 640. Not tried on the real phone. New diagnostic codes: none. New tests: 20.
