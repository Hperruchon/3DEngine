# Current state

What is built today. One short entry per shipped milestone. Reference ADRs by ID; do not restate decisions.

The entries before v0.598 left with TASK-0653: `git show e4ded768:docs/CURRENT-STATE.md`. Those from v0.598 to v0.681 left with
TASK-1218: `git show c22b41cf:docs/CURRENT-STATE.md`. Those from v0.682 to v0.835 left with TASK-1708:
`git show 19c18f5a:docs/CURRENT-STATE.md`.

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

## v0.851 — The records with a historic use only left the repository (P0.539, TASK-1708)

The owner ordered on 2026-12-26: a file with a historic use only leaves the repository, when git holds it and nothing active needs it.
157 closed tasks, seven codebase reviews, 154 ledger entries (v0.682 to v0.835), the closed entries of the register and the run sheet of 2026-12-16 left. `docs/INDEX.md`, section "The old documents", gives the commit `19c18f5a`.
The last review, the ledger from v0.836 and the tasks of these entries stay, because the gates read them. Each decision stays: a search found no decision that another one replaces in full.
The task also puts one test of the current of a machine in the list of the slow tests, because it takes 5 to 12 seconds.

## v0.852 — The boxes stop 1 ran, and it does not pass (B5.9, TASK-1702)

A fresh agent wrote a second set for box 1 and the hinge box: one good version and six faults each, before the first run on the code of v0.844.
Faults: 12 of 12 are "refusé" with the right word and parts, and no fault is "bon". The number is right for 11 of 12 as drawn, and for 12 of 12 with the lid commands.
Good objects: box 1 as drawn is "refusé", because a drawn catch is a rigid bump. The hinge box has one "pas vérifié" too many. The stop asks for a correction, then a new second set. `done.json` does not hold B5.9.
`eng/scenario-run box-1-set-2 [--commands]` and `hinge-box-set-2` give the lists. The judge changed after the first run: it rounds to 6 decimals and names only the parts that block.
The kept old projects open with the same design. `CrossPlatformProbe.cs` did not change. The page is `docs/fr/arret-boites-1.md`.
Android : pas encore vérifié. Local result on Windows. New diagnostic codes: none. Open entries: R-0201.

## v0.853 — The two good boxes of the stop have no wrong answer (P0.536, TASK-1705)

A drawn catch is "pas vérifié" in `CheckTravel` and `CheckAssemblyOrder`, never "bon", and the reason names « Tenu par un cran » (ADR-0859).
The overlap must be free at rest, at most 1.125 mm deep and 10 mm long, and free again after it. Each other overlap stays "refusé". Fault 1-E gives 82 mm.
A far round face raises no doubt on the gap of a pocket. The gap of the bits of the hinge box is "bon".
Four expected lines of the drawn good box 1 changed to "pas vérifié". The two boxes of set 2 have 0 wrong answers. With the lid commands, box 1 keeps its four old differences.
The review found a false "good" of the order, before the merge: a sweep past its limit opened a way. It is corrected, and a second look found nothing.
Local result on Windows. New diagnostic codes: none. Open entries: R-0201, which waits for a new second set.
R-0709 and R-0711 closed: `docs/limits.md` names both cases, as their exits ask.
The run of GitHub of `1eebb81d` (v0.851) is green on Windows, macOS and Linux. Its job of the write set is red for `5dd9ce4a` only, a commit with no task (`docs/design/order.md`, section 2, step 14).
`done.json` now holds S6.6, which its own closing left out.

## v0.854 — The test of a stopped calculation stops it at its start (P0.540, TASK-1709)

The job of Windows on GitHub was red at `d879f9d9` (v0.853). `CheckStrengthTests` waited for a first partial answer before the stop, and the calculation ended first. The test now stops the calculation as soon as it runs. The app does not change.
The test passed 16 runs of 16 on Windows, four at a time, with 2, 4, 8 and 28 processors. The proof on GitHub is the next run.
The job of macOS did not start in that run, because GitHub had no free computer.

## v0.855 — Boxes stop 1, the third set of the two boxes (B5.9, TASK-1710)

Set 3 has new numbers. Its answers were frozen in ee30d81c before the first run and before a look at the calculation code.
Result: 12 of 12 faults refused with the right parts and number, 0 "good" on a fault, 0 good objects refused. The drawn catch is "not-verified", as foreseen.
Two answers changed after the run, both my errors: the lid weight of box 1 (0.2723395, rounded too early) and the tolerance of the lid volume of the hinge box (0.6, a 64-sided round loses 0.516).
Open fault, not corrected: the good wall of 1.8 mm of fault 2-F is "not-verified" (R-0201, item 3). No false "good".
Limit: with `--commands`, six numbers follow the shape of the tool and have no hand calculation. Fault 1-C does not exist there, because the tool makes its own notch.
Limit: the phone was not tried, nothing was printed. R-0201 stays open for question 3 of the owner and for item 3.
Proofs: 15 runs of set 3, the 2 good objects again after the corrections, SecondSetTests 10, governance 1024. No product code changed, so no review.

## v0.856 — One run on the floor has the same bits on each system, and its time on the PC is measured (S7.16, TASK-1711)

`SameBitsTests` hashes a walk of 1 s of the robot with six legs: each place, speed, contact force and motor effort. It has one expected hash.
The orders of the test robot used the angle functions of the system, which can give other bits on another system. They now use `PlaneAngle`. The app does not change.
The walk of 4 s at 1000 steps each second (GND-27) takes 2.3 s on the PC, the median of five runs (2.2 to 2.6 s). The goal of 10 s holds, so the run does not go to the background.
Local result on Windows, the same hash in Debug and in Release. The run of GitHub after the merge is the proof on macOS and Linux.
The emulator did not run, because this PC has none. The speed on the phone is not measured: the probe and the phone wait for S7.17.

## v0.857 — Machines stop 1: no fault of a carriage or of an arm gets "good" (S3.12, TASK-1713)

- Two sets of faults, answers committed before the run. First run: 7 of 10 and 9 of 17 right, zero false "good", each good machine accepted.
- Nine expected answers changed after that run (four shares, three texts, two stricter words). One arm was added. Now 10 of 10 and 18 of 18.
- The probe holds the motions 6, 12, 19, 21 and 25 of case 34. No product calculation changed.
- `docs/fr/arret-machines-1.md` is the page, and `docs/fr/exemples/chariot-en-retard.3de` is the example. `MachineStopTests` follows the page.
- Limits: no real phone, no joint of the owner's project, no shock on a stop, about 9 s of calculation for 0.5 s of motion.
- The card gives the share of the average motor, and a weak motor of the same box uses more. The page asks the owner about it.
- Open: this stop is the last one of its group, so the reading of section 7 of `docs/design/order.md` is due in its own task.

## v0.858 — Ten faults of the making by a fresh agent, and the margins of box 1 (B7.11, TASK-1718)

A fresh agent wrote 19 cases for the check of the making and committed them before the first run (`MakingFaultsTests`).
First run: 10 of 13 faults and 2 of 3 good parts. The other gaps had no material, and the app correctly said "not-verified".
The inputs were corrected, and "no material" became a case. Now 14 of 14 faults and 3 of 3 good parts. No expected answer of the 19 changed.
No false "good" was found. An overhang, a bridge and a small foot are information (section 7.7): the word stays "good".
Smallest margins of box 1: sides of the lid 0, height of the lid 0 (both at errors of class IT11), stretch of the catch 2.6 %.
With the desktop printer of the library, the two gaps are "depends".
Older tests already prove the five other faults of M7-11 (layer 0.20, new name, old file, pocket 6.74, mirrored part); the task file names them.
The owner said yes on 2026-12-27: a hook drawn by hand stays "not-verified" (R-0201, item 2).

## v0.859 — The test of a stopped motion asks for the stop from its own thread (P0.542, TASK-1719)

The job of Windows on GitHub was red at `d11d8b833` (v0.856): in `CheckMotionTests.A_Stop_Ends_The_Work_At_Once` the calculation ended before the stop. The test used a timer that needs a free thread of the pool, and the calculation uses the pool. The stop now comes from its own thread, one time. The app does not change.
The new form passed 16 runs of 16 on Windows with 1, 2, 4 and 8 processors. The old form did not fail here in 9 runs, so the cause is probable. The proof on GitHub is the next run.

## v0.860 — A lid that holds only by a clip gets its sizes and its two forces (B5.10, TASK-1715)

The closing "clip" cuts two arms with a window and a bump of the box. The answer gives the force to open and to close, low and high (ADR-0864). It uses the law, the sheets and the card of "Held by a catch". No saved field and no code is new.
The low side is one clip and the high side is two clips, because the lid can lie against one side.
In PLA, an arm of 34 x 10 x 2 mm with an undercut of 0.8 mm opens from 0.12 to 10.78 N and closes from 0 to 12.05 N: good by hand. The words for a fall and for the contents stay "depends".
The drawn clip of 10 x 2.4 x 10 mm with an undercut of 2.0 mm is refused by the force (at least 69.4 N against 22.2 N). Its line "breaks" is "depends", because the print errors can make the undercut smaller. "It breaks" for exact sizes is STR-15.
Limits: the sizes of the clip are fixed, a box that is too small is refused with a sentence, and an arm printed flat is "not verified". The check of the bar below the window uses the drawn sizes.
Proofs: `ClipTests`, two planted faults that it caught, and a second calculation of both clips by another agent, with no false "good".

## v0.861 — A motor that the person types gets a real answer (P0.543, TASK-1720)

The card of a typed motor now asks for the exact model, the spread between two motors, and each value that `CheckMotion` needs. The rare values are under « Plus ». The commands accepted these values before.
A typed motor can give « Bon », « Refusé », « Ça dépend » or « Pas vérifié ». A missing value is named and never invented. Without the spread, the answer is « Ça dépend ».
The motion card shows the share of the weakest motor beside the average one. `MotionCheck` has one more number, and no rule that gives a word changed. Thus no review and no planted fault.
Also corrected: « Jouer » gave no card when a part with a joint stayed selected (`Client.App/Ui/AppWindow.cs`).
Limits: typed springs and transmissions still have no two sides. Their best answer is « Ça dépend ».
Open fault: near the limit (stall torque 0.00005 N·m), the card says that the app has no sentence for the reason. Its cause is not known.
Proofs, local: build with no warning; governance and motion tests, 1196 passed; all window tests, 1746 passed and 1 failed. The failed case was an error of the new test. After its correction, the 36 tests of the drive card, the motion card and the texts passed. The pictures were read at 1440 x 900 and 360 x 640.

## v0.862 — The ribs, the repeats and the mirrors are judged with ten faulty parts and five good parts (B6.8, TASK-1717)

A fresh agent froze its answers before the first run (1528f5c09). No faulty part got "good" (0 of 10). The right word came 10 times of 10 and the right place 9 times of 10.
Two expected answers changed after the run: the place of the ribs into a shelf, and the measure of a plate that becomes too short. The five good parts are accepted, also after undo, redo, save and open.
One step with 72 ribs took 230 to 298 ms in a local Debug run on the PC. The time on the phone is not measured.
Task 3 of the mock-up has a new window test, on the PC and on the phone layout. It makes the ribs by hand. Task 4 waits for C9, the making list waits for milestone 7, and no window test corrects a gap.
The set found one fault: a person could not tap an outside wall of a hollow box to repeat ribs. TASK-1725 (P0.546) corrects it.
The row changes no product code.

## v0.863 — A tap finds each flat face that GetFaces names (P0.546, TASK-1725)

`GetFaceAt` refused the outside walls of a hollow box, because it asked for a datum after it had found the face. A wall that a hollow makes takes no datum (ADR-0607).
Now the face keeps its name and has no frame. The correction is in `FaceFinder`, one time, and two workarounds of the window go away.
A test takes a point on each flat face of a hollow box, then after a lid cut, a hole and a round. A point off each face gives the refusal.
The repeat tool makes ribs by hand on that wall, at the size of the PC and of the phone (`MockUpTasksTests`). No run on the phone.
The saved form does not change, and the tests of the old projects pass.
Limits: a sketch on such a wall stays refused, and a joint on such a wall has no test.

## v0.864 — The motion card says each reason of the calculation (P0.545, TASK-1724)

The motion card said that it did not know a reason. An example is « it depends on the stall torque » of a typed motor.
Each such reason of `CheckMotion` now has a text in French and in English. Four kinds of line of `CheckElectric` also have a title.
No calculation and no word changes.
Limits: the new test reads `MachineWords` only; a new reason written elsewhere can still have no text. The folded card cuts long sentences on a phone, as before.
Proofs: window test of the typed motor with 0.00005 N·m, test of the words of the machine, governance tests, window tests (local).

## v0.865 — A leg and a robot of 28 bodies get their word in the window (S4.4, TASK-0835)

- The card of a motion that a body holds says « Tenu par son socle, sans toucher le sol » when the answer has no line of the floor.
- The leg of cases MOT-25, 26, 27 and 50 has its words in the window: refused in 2.4 s, "depends" in 4.5 s and 5.7 s, good at rest, and the knee is first.
- A motor with no inertia of the rotor stays "not verified". Its line now has the largest inertia with which the weakest motor follows: 0.0279 kg.m2 for the knee in 4.5 s (MOT-50).
- A machine with 6 motors took more than 60 s, and the robot with 18 motors now takes about 20 s. A load run reads one motor and keeps the efforts of the parts for the next run (`KeptEfforts`).
- The method of `CheckMotion` has the number 9: a kept result is out of date one time. The words of the present tests did not change.
- `Transmission.Then` left, because no project puts two transmissions in line.
- Review by a fresh agent: no false "good". Three medium findings on the largest inertia are corrected, each with a case: the two sides of the efficiency, the limits that act at once, and two parts with one name.
- Limits: a motor that is too weak with each rotor has no sentence of its own, and a joint with more than three masses that have a range gets no number. MOT-28 gives an energy that the window does not show; its test stays in `MotorTests`. The test robot has its legs 10 mm farther out than the page, so no servo is in the trunk.
- "pas essayé sur son robot": `ENGINE_ROBOT_FILES` is not set. No run on a real phone, and the time there is not measured.

## v0.866 — The expected answers of the ball joint and the turning slide exist (S11.0, TASK-0836)

The cases JNT-1 to JNT-27 have one file each in `Design.Tests/Joints/Cases/`, before the code of the block S11: 185 answers and 67 planted errors.
Two agents calculated them apart, each with its own program, first of all JNT-25 and JNT-26. All the numbers and the words of the sheet agree, except one sentence of JNT-11.
The calculation found three rules of the sheet that could give a false "good", and the sheet is corrected:
- A cell of a travel was free with no look at the tolerance of the check. At 1.5 mm, a true gap of 1 mm was free (JNT-13).
- A ball got the facet distance of a cylinder. The one of a ball is two times larger (JNT-26).
- A shallow cup could say that it holds its ball, and the direction of its frame went into the material (JNT-10, JNT-12).
The list of the places that decide on a kind is older than the code, so S11.1 makes it again with a search.
The second agent then compared the files. It found that two planted errors of JNT-26 did not show, and the case has a small range now. One agent only calculated this range.
Limits: no code reads these files yet, and nothing here ran in the engine. The counts of cells come from two trial programs with simple shapes. The time of JNT-14 on the phone is not measured.

## v0.867 — The lip of a lid that slides can be slanted, so that it prints without a support (B8.4, TASK-1723)

Choice (ADR-0869): the optional field `lipRise` makes the lower face of each side lip a slope, and two ribs of the lid go under it. The window offers it on the card of a lip that hangs.
Reason: a flat lip hangs in the air when the box is printed. An absent `lipRise` is the flat lip of today, so box 1 and the old projects keep their design.
The gap is measured across the slope with the errors of the widths and the stairs of the layers. The hold counts the push of the slope on the arms.
Limits: the box is 0.83 mm higher. The gap is good with IT9 and layers of 0.08 mm, and it depends with IT11. A size that an agent changes without the window makes the check refuse until a size changes in the window.
Limit: a flat lid with a raised grip can give the reason "arm-shape" in place of "box-shape". Both are "not verified".
Proofs (local): the case M7-29, two planted faults, 34 random lids against a separate calculation, and a review by another agent with no finding.
Open: no test holds the three refusals of the ribs (too low, too high, no room). No print was made.

## v0.868 — The library has the sheets of the screws, nuts, washers, inserts and hexagon keys (B11.2, TASK-1731)

The families `fastener` (ten sheets) and `tool` (one sheet) use the reader of ADR-0604. ADR-0873 gives the form.
One sheet holds one standard or one model line of a maker, because each sheet names its source. The condition of a value is the size.
The reader refuses wrong corners, a wrong head, lengths that do not rise, and an insert with no maker or no model.
Limits: `SetDataValue` does not pass these rules. No calculation reads the sheets before B11.3, and `ScrewTable` did not change.
DAT-117 and DAT-118 are proved by the state of the value and by the refusal, not by a word of a calculation.
Proofs: `FastenerSheetTests`, the data tests, the governance tests and the write-set check. No reviewer: no calculation changed.
No sheet: bearings, pins, wood screws, the screwdriver and the hand.

## v0.869 — The nuts, washers, inserts and screws are data of the project (B11.4, TASK-1737)

Choice (ADR-0876): a piece of hardware is a new record with its sheet, its size and its place on a hole and a seat. The old screws keep their record, because an old project must open with the same design.
`GetHardware` gives the old screws and the new pieces in the order of the log. The role `bought` marks a body that is not printed. It stays counted and checked.
The review found a false corner after `Rotate`, and after `Translate` of a placed body. It is corrected with its three inputs as test steps. The second look accepted the ADR.
Proofs, local on win-x64: replay equal, an old project with `AddScrew` opens and counts its screws, a newer sheet does not change an old project. The governance tests pass.
Limits: a piece with no turn has an unknown corner. A pin and a bearing are refused until a sheet exists. A program from before this row does not open a project with hardware.
Limits: `CheckScrews` and `CheckToolAccess` read only the old screws. The kept project `hardware` was made by the present code.
Open: the sheet of the print export does not name a bought body (B11.8). `GetComponentBodySteps` still gives `context` to the body of a component.

## v0.870 — A cage of points gives a smooth surface with a mesh at one fixed level (B9.2, TASK-1730)

The new folder Design.Core/FreeForm has the cage, its refinement with creases, the limit places and the level rule R1. No command uses it before row B9.3.
Choice (ADR-0872): where one sharp edge ends, the limit place is calculated on the ring of the point, because the sheet gave no mask there and R1 freezes later.
Limits: a cage that points inward or crosses itself is not refused. A point more than 1e9 mm from the origin is refused. The estimate of the distance is information, not a proof.
Proofs: the cases C1 to C6; the estimate against a finer mesh for 3 to 24 edges at a point; the places and volumes of a separate program on a cage with mixed faces and creases.
A review by another agent gave 1 medium and 3 low findings, all corrected. The corrections had no second review.

## v0.871 — The expected answers for named sizes, sketch tools, turn, sweep and join are written before the code (B17.0, TASK-1732)

84 case files hold the inputs, the numbers with a tolerance, the words and the planted error of the sheet `plus-de-formes`.
They are in `Design.Tests/Features/Cases`, `Design.Tests/Sketch/Cases` and `Design.Tests/Sizes/Cases`.
Proof: each calculated number comes from two ways, by one agent, apart from the code of the app. No reviewer read the files.
Correction: the volume of TURN-24 is 4806.636760. The sheet had 4806.636759.
Correction: the constant of the gap of a turned shape was 0.0012045 in the sheet. It is 0.0012258, the value for the widest permitted step. With the old one TURN-23 could answer "bon" by error.
Open: the sheet gives no code for SKT-16 (a curve that crosses a line) and for SIZE-5 (7/2 in a count).
Limit: no test reads the files yet. The rows B17.1 to B17.19 read them. The registry already had the areas and the prefixes.

## v0.872 — The formulas of the named sizes are read with exact fractions (B17.18, TASK-1738)

`SizeFormula.Read` in `Design.Values` reads names, units, `min` and `max`. A fault has a code and a position. A bad text throws nothing.
The number pad keeps `Expression`: it calculates in doubles, with `sqrt` and `pi`, on the render side, and it has no names and no units.
The new code `E-NAMEDSIZE-COUNT` refuses a value that is not whole in a field that counts, for example 7/2.
Limits: 64 characters (an id counts as one), 200 sizes in one formula, 512 bits. No command and no window use the reader before B17.4.
B17.4 also compares the names (capitals, Form C) and holds the 200 sizes of a project.
Proofs: SIZE-3 to SIZE-6 and the bits and characters of SIZE-15, 2000 random sums against decimal numbers, two planted faults.
Open: `UnusedGateTests` does not see that only a test calls `SizeFormula.Read`, thus it does not remind B17.4.

## v0.873 — A size has a name, and a field of a step has a formula (B17.4, TASK-1739)

Choice (ADR-0878, amends ADR-0032 item 2): two new kinds of record hold the named sizes and the links. Each step holds the number that it used, and the formula is only a wish.
Reason: a replay gives the same bits, also when a later version of the reader gives another value. A size moves no part with no message.
A change of a size changes no part: `W-NAMEDSIZE-NOT-FOLLOWED` names each field that does not follow. A field with a formula takes only the number of its formula (`E-NAMEDSIZE-LINKED`).
Limits: 200 sizes, 1000 links, names of 32 characters; the kinds are length and number. Fits, floors, joints and motions take no formula. The window comes with B17.15.
Proofs: SIZE-7 to SIZE-10 and SIZE-12 to SIZE-15, the kept old projects and the new `named-sizes`, and two planted faults, on win-x64 only.
Review: one reviewer accepted the ADR and found no false "good". Its two inputs with a removed step are corrected and are test cases.
TASK-1738 (B17.18) merges with this task: its five codes are in `/schema/diagnostics` only with these commands.
Open faults: none known.

## v0.874 — The expected answers COL-1 to COL-11 for the colour and the texture of a part (B18.0, TASK-1733)

The files in Design.Tests/Look/Cases/ give the expected answers before the code of B18.1 to B18.5.
The numbers of COL-5, COL-6, COL-7 and COL-9 were calculated in two ways and agree with the sheet.
COL-11 differs from the sheet: a hole cannot change the box of a box part; the case uses a cut that keeps the longest side.
COL-4 reads the rule literally: a blue part united with a part with no colour gives no colour and I-LOOK-DROPPED.
COL-6: the planted fault with no rounding stops at exactly 0.10, so floating noise can hide it in a B18.2 test.
No test reads these files yet. No second agent calculated the numbers again.

## v0.875 — The record of a look, its command and its query (B18.1, TASK-1734)

A part has a colour and a texture in the project: `SetBodyLook` changes them, `GetLooks` reads them (ADR-0874).
The record is only added. A project with no look keeps its bytes, the schema stays 1, and no key of a result reads a look.
A union or an intersection keeps a value only if the two parts had the same value, and `I-LOOK-DROPPED` names what is lost.
Limits: the window has no card for the look (B18.3), and no row draws the texture now (B18.4).
Proofs: COL-1 to COL-4 and COL-10 in `LookTests`. The kept result, 0 out of date, is in `CalculationRunnerTests`.

## v0.876 — Each drawn part has its plain colour (B18.2, TASK-1735)

The picture shows the colour of the look, or of the material. With neither, it shows the usual colour. The kept part and the cap of a section show it too.
A colour near a sign (selection, proposal, good, refused) draws darker (COL-6). The project keeps the chosen colour.
The colour is in `sun.frag`. `mesh.frag` did not change, because only the depth pipeline uses it and it writes no colour.
Limits: a face in the shade of the sun is darker than COL-5. The bent shape of the load view keeps the usual colour.
Proofs: COL-5 off screen, COL-6, and the 1768 tests of `Client.App.Tests`. Pictures of three coloured parts and a refusal were looked at on the PC.
Open: the frame time of the window and the phone were not measured. Off screen, a look made no frame slower.

## v0.877 — Manifold keeps the exact points of a free form that it cuts (B9.1, TASK-1741)

D1 is accepted (ADR-0880): a free form is a mesh beside the kernel, and the kernel keeps the exact planes.
Reason: in 200 random cuts, each judged corner of a tool kept the same bits. The largest distance of a vertex to the plane of its face was 1.6e-12 mm.
Time on one Windows PC: median 25 ms to 15 180 triangles, 336 ms to 97 442 triangles.
`IProvenanceOps` names the source and the face of each triangle. `manifold_set_tolerance` loses them, so ADR-0880 forbids it.
Proofs: `ManifoldProvenanceTests` and the governance tests pass on Windows. `CrossPlatformProbe` makes the same calls, so its hash changed one time.
Limits: Linux, macOS and the emulator did not run. 182 corners on or near another surface were not judged. No command uses the capability yet.
The source of Manifold sets contraction off. The log of its build was not read.
Review: the coordinator read ADR-0880 and the new interface, and accepts them. A bad result of GitHub on another system opens the decision again.

## v0.878 — A page « Matières » lists, compares and gives the materials (P0.548, TASK-1727)

The window has a page of the materials. It opens from the tools and from the material of a part in « Fabriquer ». It has no price, no advice and no filter by properties.
Each value shows its unit, and its low and high side when the sheet gives them. A missing value shows « inconnu ». One press shows the source.
The comparison has one bar for each value, with no colour that judges. A long name is cut there.
A person makes his own material from a copy or from an empty sheet. A value that he does not type stays unknown. A typed number of a plastic is for the full plastic.
A held Enter key no longer loses a typed name (`AppWindow.cs`).
Limits: an own sheet has no edit after it is made, its friction is unknown, and a copy does not keep the list `sources`. The phone shows about two materials at a time.
Proofs: the window tests of the page at 1440x900 and 360x640, the whole window test project, the governance tests, and the write-set check.

## v0.879 — The library has thirteen more sheets of metals and wood panels (P0.549, TASK-1728)

The new sheets are S355JR, C45, 42CrMo4, 304, 316L, 6060 T66, 5754 H22, 7075 T6, CuZn39Pb3, Cu-ETP, titanium grade 5, birch plywood 18 mm and MDF.
Each number comes from a page that was opened on 2026-12-27, with its link and its condition. A number that no page gave is absent.
The strengths of the two panels are for a short load. A load that stays needs a smaller number, and the sheet says so.
Limits: no side contraction for 6060, 5754, the brass and the panels; no expansion for the panels; no sheet has the stretch for many loads, so the bending check still says that a value is missing.
Proofs: the library tests, the governance tests and the window tests (local). The list of materials is longer than the page « Fabriquer » and scrolls: its test now takes the first sheet.

## v0.880 — The library has twelve more plastics (P0.550, TASK-1729)

The library has the sheets of twelve more plastics, each number with its source, its link and its date.
Printed: ABS, ASA, TPU 95A, PC, PA6 with carbon fibre, PLA Pro and PETG with carbon fibre, all of Polymaker, which prints the two directions of the layers.
Plates and bars: POM-C, PA6 and PC of Ensinger, PMMA of PLEXIGLAS GS, PE-HD of SIMONA.
The PA6 with carbon fibre has its wet numbers as low sides: with water it keeps less than one third of its stiffness.
Limits: no maker gives the strain for many bends, so the bend and the catch stay "not verified". Only the PMMA has a side contraction. No print has an expansion.
The strength of the ABS has no low side: its sheet prints ± 92.7 MPa, which is an error.
On a phone, a finger now moves the longer list of materials (page « Fabriquer »); a test holds it. Proofs: tests of the data sheets, governance tests and window tests (local).

## v0.881 — A kind of a joint that the code does not know stops at each place (S11.1, TASK-0837)

Before the ball joint and the turning slide exist, each place that decides on a kind of a joint must decide on them. An unknown kind was inside each limit, had no free motion, or counted as a slider or as a fixed joint.
`JointKinds.Of` in `Design.Core/Commands/` takes one answer for each kind, and an unknown kind throws. A new kind is a new parameter there, so each place that did not decide does not compile. That is the reason for this form, in place of a test only.
The calculation of a motion has its own list of three kinds, and `JointKinds.Of` takes this list too.
32 files of `Design.Core` and 15 files of `Client.App` use it, or a `switch` whose last line throws. The list of the sheet was older, so the list comes from a search. A test does this search again.
The four kinds of today keep their answers. No saved file and no command changes.
Review by a fresh agent: no wrong answer for the four kinds. One medium finding is corrected: at eight places of the motion, each kind that was not a pivot counted as a slider.
Limits: `Design.Mechanics` itself is not changed, so S11.6 and S11.7 must decide there on each new kind. S11.2 adds the two kinds, so it must also change the places of `Client.App`, and its row does not name them. `CatchReading.cs` keeps its comparison, because the open branch of B8.1 changes this file. It looks for sliders only, and another kind gives a doubt.
The places that read a motor, a spring or a transmission with its data sheet have no test of their own with an unknown kind: the search and the compiler hold them.
Proofs: case JNT-09 on 25 places of the calculation and 10 places of the window, and two planted errors that four tests found (local).

## v0.882 — A person gives a colour to a part, and the view « Couleurs » shows each part in its own colour (B18.3, TASK-1742)

A selected part has the card « Couleur »: seven colours, another colour, the same parts in one undo, and the colour of the material again.
The view « Couleurs » gives each part a different colour on the screen and writes nothing in the project.
A refused or unchecked part keeps its outline, its mark and its sentence above the colour. `GetLooks` gives also the body that an instance repeats.
Frame time in the window of a release build, seven coloured parts, medians: without looks 4.9, 4.3 and 2.0 ms; with looks 2.3, 1.8 and 4.9 ms.
The second measure of a run is always the faster one and the PC was busy: this proves the limit of 16.7 ms, and not the cost of a look.
Proofs: the governance tests and all the window tests, local. Pictures looked at in 1440 x 900 and 360 x 640. No reviewer.
Limits: one part at a time. Part 8 of the view has the colour of part 1 until B18.4. On a phone on its side, « Couleurs » needs a scroll of the list.
Not tried on a real phone. Nobody looked at a picture of the proposal of `SetBodyLook` by the assistant.

## v0.883 — Ten faulty machines and three good ones for the motion with electricity (S6.7, TASK-1712)

A fresh agent wrote thirteen machines and their answers, and committed them before the first run. No fault got the word "good" in either run.
Frozen answers: 6 of 10 faults with the right word and place, 0 of 3 good machines accepted. After the corrections of inputs and answers: 10 of 10, and 2 of 3.
TASK-1714 corrected the bend of a moving wire (R-0715, ADR-0863). Now 3 of 3 good machines are accepted.
The later scores are a weaker proof, because the agent saw the answers of the program. The task file names each change.
TASK-1721 corrected the fuse that a card alone opens. Now the thirteen machines have their right word, with no second word, and both criteria are met.
Proofs, local: the thirteen machines and the governance tests. This task changed no calculation, so it had no review.

## v0.884 — The bend of a moving wire finds the best shape (P0.541, TASK-1714)

`CheckWireMotion` said "it depends" on a good wire, because the search missed the best shape. The middle arc can now pass half a turn (ADR-0863). R-0715 is closed.
The word "good" also needs a shape whose parts do not cross. A review found two travels with a false "good"; both are a test now.
On 1600 random travels: 580 good, 364 before, and the 232 refused ones are the same. Some old designs go from "it depends" to "good".
Limits: 46 of these travels have a clean shape and stay "it depends". One travel takes about 20 ms, and 218 ms at worst.
Open: the shown radius can be too small (8.4 mm for 13.4 mm at one pose). The word is right there.
Proofs, local: 55 tests of the wire and of the machines, two planted faults, and two reviews. The false "good" of the first is corrected, and the second has no finding.

## v0.885 — A fuse that the card alone opens is refused with a motor in the circuit (P0.544, TASK-1721)

`CheckElectric` refuses a fuse when the least current of the circuit, with each motor at rest, already opens it. The text says so, with the place and the two numbers.
Reason: the machine is at rest with its power on before it moves, so this current is real.
Limits: with a second source, such as the output of a regulator, or with a missing number, this rule does not refuse. It never gives "good".
The two slow tests of the moving wire have their line in `slow-tests.txt`.
Proofs, local: four cases on the bound, the second source and the missing number, the thirteen machines of S6.7 with no second word, and the governance tests.
The change only makes a word stricter, so it had no review by another agent.

## v0.886 — The check of a screw reads the real sizes from the sheets (B11.3, TASK-1736)

`CheckScrews` reads the sizes of a screw from the `fastener` sheets and takes the worst side of each size (ADR-0875).
A missing size, an `unconfirmed` size, a typed size that breaks a rule and a head smaller than the standard give `undecided` with the reason, never `pass`.
The thread must hold on 2 d. A plastic with less gives `fail`, but not when a body on the way is unread. `CheckAssemblyOrder` gives the reason of the screw.
Old answers can change from `pass` to `undecided` or `fail`. ADR-0875 and `docs/fr/choix-faits-sans-toi.md` say it.
Limits: other typed sizes that break no rule are believed, also a smooth head (M4 from 7.00 to 7.22 mm). `CheckToolAccess` and `GetScrews` still use the nominal head.
Proofs, local on win-x64: 1223 tests of the changed files, the governance and the pipeline; 380 random screws against a judge before the corrections; four planted faults caught.
One review by another agent found a false `pass` (typed height of 0.5 mm), a wrong reason and a wrong `fail`. A second look found a false `pass` with a typed face wider than the smallest head. All are corrected with a test; nobody else looked at the last correction.

## v0.887 — A box or a cylinder becomes a free form that a person pulls and creases (B9.3, TASK-1740)

FreeBase, MoveCagePoints, SetCageCrease and UnfreeBase edit the base of a body, as a new size does (ADR-0879). GetCage gives the points, the faces and the edges.
The log holds the pulls and the creases as numbers. No record is added to the saved file, and the skin is made again from the log.
A cage that crosses itself, points inward or leaves the limits is refused with a reason. A new size that spoils the skin leaves the last shape with a fault.
Limits: only a box or a cylinder that no later shape step uses. Each exact step after it is refused until B9.4, and the checks say "not verified" until B9.5. No window until B9.6.
Proofs: the cases C3, C7, C15, C31, C32 and C35, save, open, undo and redo with the same bits, the governance tests and the write-set check.
Another agent reviewed the range one time: a pull after a too large size stopped with an exception, and two low findings. All are corrected, two with a test.
Open: the skin and its check take about 2 s in a debug build. The accesses, wires, exports and a repeat of a free body have no proof of their own.

## v0.888 — The names of the materials follow the language, and a phone shows more of them (P0.551, TASK-1745)

Each library sheet has a window text "material.name.m-<key>", in French and in English. The sheets do not change: projects hold copies.
A sheet that a person made keeps its name, also with the key of a library sheet.
On a phone the list and the choice take the whole height. The sheet and compare pages stay low. "Matières" has the icon "sphere".
Limits: messages and files of Design.Core keep the sheet name. "sphere" is also the icon of the new sphere, in the Draw space.
Proofs (local): one test for the names and for four sheets at 360x640; all window tests (1797), governance tests (1024); pictures at three sizes.

## v0.889 — The codebase review of 2026-12-27 is a record (P0.552, TASK-0838)

The review examines v0.881: 25 product rows follow the last one, and the plan asks for a review at 23. It changes no code.
It found no critical and no high finding. One new medium finding, E309: a bought part does not count in the mass of a machine. The balance then says "depends", but its line "what it can take" stays "good" with an angle that is too large. A run confirms it.
Four new low findings: V267, V268, V269 and T229. P0.551 corrected T229 before this merge.
E308, V266 and T226 are fixed. Open at v0.881: 8 medium and 18 low.
Two pages counted the commands of the window wrong. It sends 110 of the 149 commands and 51 of the 73 queries. The head of the register has the highest used numbers of today.
Limits: the review read by risk. It started no app and no phone, and it did not read the calculation of the free forms.
The job of the write set on `main` is red for `5dd9ce4a` only, a commit with no task (`docs/design/order.md`, section 2, step 14).

## v0.890 — A screw, its nut, its washers and its holes are one fixing (B11.6, TASK-1743)

`FasteningRecord` names the pieces and the holes of a fixing, because `GroupRecord` holds bodies only and a group of commands leaves no link (ADR-0881).
`SetHole` changes a hole and the body follows. A screw that no longer fits its holes is refused with the reason.
A head or a nut on the inner side, a turned screw and a thread hole closed toward the screw are refused. `SetHole` and `RemoveBody` alone warn with `W-FASTENING-NOT-JUDGED`.
Limits: the common axis, the thread length, the free length, the offset, the side of a washer and the strength are not judged. A sheet with no smallest head (ISO 10642, 7380-1, 4017) is refused.
Proofs: C34, the cases of `FasteningTests` and the kept old projects. A review and a second look found faults. They are corrected; no review read the last correction.
Open: the window comes with B11.18, and the pocket of a nut with B11.7.

## v0.891 — « Fabriquer » takes the filling, the plate and two limits (P0.547, TASK-1726)

Choice (ADR-0870): the catch is not « Bon » when the filling of the box is unknown, below 25 %, or without a value. The wall of the box carries the force of the catch.
An old project with no filling of the box changes from « Bon » to « Ça dépend » on the line of the hold. One field gives the word back.
« Fabriquer » has fields for the filling of each part, the plate, the smallest wall and the smallest gap. An empty field gives no word « Bon », and the app proposes no value.
A tap on a space closes the card of a tool. Before, each frame of the window took the focus back.
A review found two false words « Bon » of the smallest gap: a body that is not printed did not count, and an estimated limit was accepted. Each is corrected with its case. A typed limit replaces only a limit that was typed in « Fabriquer ».
Limits: the text of the smallest gap tells which limit it is. The errors of the printer have no field. Only undo empties a typed value.
Proofs: the tests of the catch, the page, the walls and box 1, the governance tests, the window tests, and the write-set check.

## v0.892 — Box 1 is drawn by hand and gives each word of the sheet (B8.1, TASK-1722)

A window test draws box 1 from an empty project at the size of the PC and of the phone. Both give the kept project Design.Tests/Scenarios/box-1.3de.
The test presses the real buttons for the new box, the hollow, the lid, the catch and the save. A person can thus reach them.
The volumes, travel, order, walls, plate and catch agree with the sheet. Five lines say « Bon » and none says « Refusé ». The smallest gap says « Pas vérifié », as the sheet expects.
P0.547 repaired the lacks 1, 3, 4, 5 and 6 of the table in the task file. The lack 2 stays open.
Limit: the process is given after the check of the catch. An unmeasured printer gives « Ça dépend » for the catch, and the sheet names no printer.
Proofs: the test at the two sizes, the governance tests, and the write-set check.

## v0.893 — The check of a screw gives the force that it holds, in six modes, with a low and a high side (B11.5, TASK-1744)

The check of a screw gives the force of each of the six modes of failure, and the weakest one decides (ADR-0882).
Only the low side of the hold against the high side of the load can say "good". A missing, unconfirmed or typical value never does.
Limits: a body with no material counts as plastic for the room under the tip, so an old project can go from "pass" to "undecided". A chamfered exit near the tip can give "undecided". A gap or a chamfer between the lid and the thread removes the high side of the lid.
Proofs: the cases C16 to C19 and C33; two planted faults caught; a second calculation outside the repository on 300,000 random screws, 0 differences, before the review (the calculation of the hold did not change after it).
A review by another agent found a false "pass" (material under the tip in a second hole or in another body) and two other faults. All three are corrected, each with a test. A second look found three more: another screw under the tip, an own sheet with the key of the metal (both a false "pass"), and a plate in the slot of a lid. They are corrected, each with a test that fails on the old code. No review followed this last correction.
Not checked: a cone at the bottom of the hole, the making tolerance of the hole, two close screws side by side, a truly rotated screw, other platforms.

## v0.894 — A pivot turns until its sensor touches, then it stops, and the motion gets its word (S6.11, TASK-0839)

`CheckMotion` follows « tourne à 90 °/s en 0,2 s », « attends Butée, au plus 2 s » and « arrête en 0,2 s » (ADR-0415). Before, such a list had no word.
The row is cut from S6.8. The stop of the machines 2 promises « Arrête quand le capteur touche », and it needs a frozen commit that has the function.
The turn is a place in time, so the lag, the contacts and the limits of the joint are judged as those of a move. The saved orders do not change.
A turn past a limit, a sensor that does not touch in time and a motor that is too weak are "refused". With no stop or no time, the word is "not verified", and the card says what to add.
The window plays such a turn with the longest wait, and it shows no place past the limit. `JointOrder.Times` left, because nobody used it.
The methods of `CheckMotion` (10) and `CheckStrength` (3) have a new number: each kept result is out of date one time.
Limits: a slider cannot stop at its sensor, and a released motor has no word. A late motor can still take half a minute. Not tried on the real phone.
A fresh agent reviewed the calculation and found no false "good". Its five findings are corrected: three wrong refusals of the window before the calculation, and two faults in a change of direction.

## v0.895 — Named sizes change in one gesture, and the person sees each part before (B17.15, TASK-1746)

The window has a page for the named sizes: make, change, link, detach and remove. A change is tried on a copy first.
The page names each part that changes and each new fault before the accept. One accept is one step of undo. « Recalculer » appears when a size does not follow.
A new query, ProposeNamedSizeChange, gives the commands of the parts. No ADR: ADR-0878 already gives the choice.
Proofs: SIZE-1, SIZE-2 and SIZE-11, and pictures at 1440x900, 384x823, 823x384 and 360x640.
Time with 12 links on the PC (debug build, PC busy): preview 120 to 165 ms, apply 28 to 45 ms. The phone is not measured.
Limit: a refusal that has no English sentence, for example of a shape, shows only its code in English.
No planted fault and no review by another agent: the prompt of the row asked for none.

## v0.896 — One test reads the declaration of each command and query, and a parameter declares its bound (P0.555, TASK-1749)

`AllCommandsTests` finds the commands and the queries by itself: catalog, wrong value, copy through the log, bound, undo and redo. A standard new command needs no line of test.
`FieldSchema` has the optional bounds `Above` and `AtLeast` (ADR-0885). `CommandBus` checks them with the same code as before (except an infinite `CreateBox`, now `E-GEOM-INVALID-PARAM`), and the schema endpoint shows them. No saved file changes.
The hand checks of these bounds and the tests that repeated them are removed. The copy of each parameter through the log showed no fault.
Proofs: planted faults in a declaration, in the catalog, in Encode, in the bus and in the binder each made a test fail. The kept projects open, undo and redo to the same design.
Limits: undo and redo do not cover the 44 commands that no kept project uses. The bounds of queries stay by hand. Encode and Create stay by hand, about 3,100 lines: no generator now.
En français : une commande ordinaire n’a plus besoin de son propre test. Un seul test lit ce que chaque commande déclare et le vérifie. Une taille nulle ou négative est refusée à un seul endroit.

## v0.897 — The tests are checked by their names, and no file holds their number (P0.556, TASK-1750)

`eng/test-floor.txt` is deleted. `eng/count-tests.js` compares the test methods of the source with the results of the run, and those of the base with those of the change. It names each method that did not run or that disappeared.
Reason: each merge changed the number by hand, two branches were in conflict on it, and a new number could hide a lost test (ADR-0886).
A removal is one field of the task file, `removed-tests: [Design.Tests.Making 12]`, and the tool prints the line. A new test asks for nothing.
Proofs: two removed methods, a class that is not discovered and a project with no result were injected in the old check and in the new one. The old one gave only numbers for the first two; the new one names each method. The reader agrees with `--list-tests` in three projects.
Limits: a row of data that leaves a theory is not seen. On GitHub the declared number is a maximum. The names need the standard indentation of the source. The new steps of `ci.yml` did not run on GitHub yet.
En français : personne ne tient plus le nombre de tests à la main. L'outil nomme chaque test qui n'a pas tourné ou qui a disparu, et retirer un test se dit en une ligne dans la fiche.

## v0.898 — A common behaviour is tested at its common mechanism (P0.557, TASK-1751)

ADR-0884 and step 9 of the plan give the new strategy of the owner. A standard command, query, route, button, text or colour needs no new test. A specific test is only for a new proof, with an expected result from an independent source.
The rules "one test for each line of the acceptance", "the tests are not longer than the code" and "a test file for each piece of the window" are removed. `WindowPiecesGateTests` no longer asks for the test file.
Proofs: the governance tests of the documents and of the pieces pass.
Limits: the old tests stay until P0.554 merges.
En français : la nouvelle règle des tests est dans le plan. Un comportement commun est testé une seule fois, et une fonction ordinaire ne demande plus de test.

## v0.899 — One test opens each screen of the window, and Back closes the camera card and the colour card (P0.558, TASK-1752)

Choice: one theory reads the command list of the window, so a new tool, page or card gets the common checks with no test code (ADR-0884).
Each case opens, draws, measures and closes a screen: 217 cases and one check of the pieces, 42 s, on a phone and a desktop, in French and English.
Faults corrected: Escape and Back did not close the camera card and the colour card. Colour chips and the name of a part were too small on a phone.
Proofs: injections of the old way Back, the old gap, a piece that nobody draws and a new card; each one fails. The check "opening writes nothing" had no injection.
Limits: 19 names of Client.App/Window are not reached, each with a reason. 438 of 4,782 lines that only deleted tests ran are covered again.
Open: « Cotes » stands two times in the command field of the PC project.
En français : un seul essai ouvre et ferme chaque écran. Un nouvel écran est vérifié sans nouvel essai. Échap et Retour ferment aussi « Couleur » et la carte de la caméra. L'essai ne vérifie pas les calculs derrière les écrans.

## v0.900 — The old tests whose protection is somewhere else leave (P0.554, TASK-1748)

Choice (ADR-0884): a test leaves only when its protection is somewhere else. A comparison of the coverage chose what came back: loss of work, agent changes, refusals of the bus, events, saved changes, words of a calculation.
Test methods: Client.App.Tests 289 (was 1089), Commands 215 (305), Http 122 (238), Pipeline 35 (108). The gates, the calculations, the replay and the old projects keep the tests of the base.
Members that only a removed test used left the product code. 27 decisions say UNENFORCED (budget 28). The quick check runs Client.App.Tests in one part.
Limits: no test now for the optimised build of CI (ADR-0856), the time limit of the agent replay and some states of the preview queue. The common test of the screens is P0.558: it does not see a wrong result, so the wiring notice, the sketch, the actions on a body and the drawing page keep their tests.
Proofs on this PC: clean build with 0 warnings; governance and pipeline tests; command and HTTP tests; Client.App.Tests one time, before the last removal of three unused counters. No full quick check, no review.
En français : les anciens tests qui répétaient une protection déjà présente sont partis. Ceux qui évitent une perte de travail, un changement non accepté ou un faux « bon » restent. Un test commun ouvre chaque écran (P0.558).

## v0.901 — A tap is not lost when the list of the checks comes at the same time (P0.559, TASK-1753)

Fault found by GitHub on v0.900 (Windows), in FloorToolTests: the open list of the checks took the focus of the window when it came, and that ended the press on another button.
Change: the list waits until no button is held. One file, Client.App/Window/CheckList.cs.
Proofs on this PC: the test failed at least 9 times in 240 on one or two processors before the change, and 0 times in 200 after it.
Limit: the test sees the fault only when the answer comes during the tap. SaveNotice takes the focus in the same way; no fault was seen there.
En français : un appui sur un bouton pouvait se perdre quand la liste des contrôles arrivait au même moment. C'est corrigé.

## v0.902 — One test asks each calculation, and takes each fact away (P0.560, TASK-1754)

Choice: `EachCalculationTests` finds each calculation in the list of the queries and its arguments in 12 small or kept designs. No declaration in the product is necessary.
It checks: the same bits for the same question, a moved design, a free part far away, a fact not known, a wide interval, and the form of the answer (unit, reason, registered code).
Reason: a new calculation gets the common checks with no test code (ADR-0884). One that no design brings to "good" fails by its name.
Proofs: 61 cases pass in 58 s on this PC. Three planted faults were found: a stance that reads a far part, a plug with no known size, a bending that reads only the low force.
Limits: one fact at a time. The design moves but does not turn. `CheckStrength` is not reached, and 18 optional arguments are not given: both stand in lists, and a new one fails by its name.
The class stands in the slow list with `@design`. No product file changes and no old test leaves.
En français : un nouveau calcul reçoit les vérifications communes sans code de test à écrire.

## v0.903 — The common test of the screens compares each shown number and each shown "good" with the answers (P0.561, TASK-1755)

Choice: EachScreenTests records the answers of the queries of a screen. A number with a unit that no answer or parameter gives is a fault (ADR-0884).
It makes all answers good, opens the screen, and then makes none good: a "good" or an old number that stays is a fault. A new screen needs no change.
Proofs: a wrong factor in the fit card (2 cases), the word "not verified" forced to "good" (2) and an old answer kept by the Make checks (16) fail. 218 cases pass, also on 2 processors.
Limits: only "good" is compared, not the three other words. A mark without text, a calculation that never ends and a swapped field with the same number are not seen. A read outside the queries is not recorded. Sizes that the function tool and the hollow tool propose are excepted by name.
UiLibraryGateTests permits this one test file by its name (ADR-0027 item 8).
Open: the class takes 1 min 9 s to 1 min 59 s, above the 60 s that were asked. About 52 s are true calculations.
En français : l'essai commun compare maintenant chaque nombre avec unité et chaque « Bon » affiché avec les réponses des calculs. Il ne compare pas encore « Refusé », « Ça dépend » et « Pas vérifié ».

## v0.904 — The list to buy, with its one CSV writer, on the PC and on the phone (B11.8, TASK-1756)

`GetShoppingList` counts each screw, nut and bought part with its copies, and names each missing nut (ADR-0889). It opens in "Fabriquer", in the list "Plus", and its button saves a CSV beside the project.
The notice of the wiring and this list use one CSV writer, `CsvTable`. The older records 0262, 0263 and 0267 did not count a copy: a person who buys needs each copy.
Limits: the list never says that it is complete. A screw in a tight hole with no thread counts as held, so a missing nut is not named there. A screw that reaches the bottom of a blind hole gives "to verify". A copy that is made independent is a new part. The wrong size of a hole belongs to `CheckScrews`. The answer takes about 0.5 s for each piece.
Proofs: case C24 (rail 4, 8 and 12 screws; the clamp with and without its nut), the common tests of the queries and of the screens, and one look at the page with real lines on 1440 x 900 and 360 x 640, with the saved table read back.
Open fault: the common test of the screens reads the data of a line and not its drawing. It did not see that the counts were not drawn, and this was found by eye.

## v0.905 — The tests of the window end in time on a slow machine (P0.562, TASK-1757)

GitHub found on v0.903 two tests that failed on macOS because the machine is slow: `EachScreenTests` opened all the screens a second time in one test, and `NamedSizesTests` read the page before its answer came. The app has no fault there.
The last case of `EachScreenTests` now checks that each piece is reached, and the other test waits for both answers. A line of the window that is drawn whole and has other texts now stops the test (found by eye in B11.8).
Limit: the check of the pieces runs only when all the cases run together.
En français : deux tests trop lents sur les Mac de GitHub sont réparés, et un nombre qui ne s'affiche pas dans une ligne arrête maintenant le test.

## v0.906 — A long test that works is not stopped on a slow machine (P0.563, TASK-1758)

The macOS job of v0.905 stopped a test after 2 minutes, and no file names it. The probable one is `MachineStopTests`: one case takes 48 seconds on the PC of the owner. The limit of one test on GitHub is now 5 minutes (ADR-0173). No test is removed.
Limit: the cause is probable and not proved. The macOS run after the merge decides.
En français : un test long mais bon n'est plus arrêté trop tôt sur les Mac de GitHub.

## v0.907 — The app refuses the requests of web pages (P0.564, TASK-1759)

First act of the row B16.2 only (ACC-D4 without the switch); B16.2 stays open. Each request with an `Origin` that is not one loopback name gets 403 on each route, also a request with no `Origin` that says `Sec-Fetch-Site: cross-site`, and the save and the open refuse a body that is not JSON with 415 before `E-API-PERSON-ONLY`. The test takes the routes from the surface itself; two planted faults made it fail.
Limit: an old browser that does not send `Sec-Fetch-Site` keeps the gap for a plain GET, as an image of a page. The page cannot read the answer. A page that this PC serves on a loopback name passes.
En français : l'app refuse les demandes qui viennent d'une page web ; l'assistant et les programmes du PC continuent comme avant.

## v0.908 — The expected answers of the assembly, the screws and the clamp (B11.0, TASK-1761)

`Design.Tests/Assembly/Cases/` holds the answers C1 to C35, DAT-117, DAT-118 and the eleven false "good" of section 9, written before the code of B11.
Three cases of the sheet had wrong numbers and are corrected; no word changes: C5 (first angle 0.0043, not 0.0086), C6 (0.1012 and 0.0512 mm), C21 (6.858 MPa and 196.5 N, with the Poisson factor 0.37 of PLA, the worst side).
Another agent calculated C5, C6, C16, C17 and C21 again. Its six findings are corrected. Each planted error has a right answer with the same name.
Limits: one agent only calculated the other cases, and no test reads the files yet. C29, C34 and C35 give rules, not calculated numbers.

## v0.909 — The test of box 1 passes on each day (P0.566, TASK-1765)

The test compared a made project with a kept one of 2026-12-27, and the app writes the date of the day. The comparison now ignores the value of the date.
En français : le test de la boîte 1 ne dépend plus du jour.

## v0.910 — The assistant gets a picture of the part, row B16.12 (P0.565, TASK-1763)

`GET /picture` gives a PNG of the current view or of a standard view, with the open proposal in amber, without the panels of the window.
The row goes before its dependency B16.2, which is only partly done: the owner said ok on 2026-12-27.
Limits: the selection and a movement in progress are not in the picture. Meshes are made again for each picture, so a large project costs a long frame. `design-api-http` answers 501.
Proofs: 1184 of 1184 selected tests of Design.Tests. On the real program: current, front and iso in 25 to 47 ms, 82 ms with a proposal, the same bytes when the window is minimised, and an unchanged document hash.
Not checked on the real program: the late answer after 5 s (tested in a test host with 50 ms), and a section, colours, focus or images in the picture. No reviewer: no calculation that says "good" changes.

## v0.911 — The expected answers of the repair, the text and the bends (B10.0, TASK-1764)

`Design.Tests/FreeForm/Cases/` holds the answers C20 to C27, C34 and C36, written before the code of B10.1 to B10.5.
Two agents calculated the eight files with numbers apart from the product, and all numbers agree. Each planted error has one right answer with the same name.
Two lines of the sheet are completed: C20 has a corner at the origin; the twist of C26 gives 10,000 mm3 only for the true form, and with 8 x 8 x 64 cells 9,988.771, 10,009.222 or 9,998.996, by the rule of the diagonals.
Added: the mesh numbers of C21, a pair of meshes with the same vertices and a distance of 1.980 (C22), a shell that crosses itself with no open edge (C34), and a relief equal to the radius, which is refused (C25).
Limits: no test reads the files yet. C25 and C36 are rules, not calculated numbers; the wall word of C25 is not verified without a limit. C24 is for a true cylinder. C27 selects the place of the first dot, because the sheet does not give it.

## v0.912 — The ball and the turning slide, two new kinds of joint (S11.2, TASK-1762)

A joint can be a ball (three turns about one point) or a turning slide (a turn and a move on one axis). The record, the commands, the placement, the limits, the connectors and the free motions know the two kinds (ADR-0893).
A ball records the four numbers of its turn and no angle. Its limits are the cosine of its lean and, with a lean limit above -1, its own turn. A margin of 1e-9 accepts a value that is on its limit. The connector of a ball can be a part of a sphere.
The saved form only gets added fields: the kept old projects open with the same design and keep their bytes.
Limits: CheckPoses, CheckEnvelope and CheckTravel refuse the two kinds with E-JOINT-KIND-UNSUPPORTED until S11.4 and S11.5. The window shows the marks of a pivot and of a slider for them until S11.3.
Limit: a joint on a sphere of many flat pieces takes seconds.
Proofs: JNT-1 to JNT-10 and JNT-24 pass. The tests found the two planted faults in the limit of the ball. A reviewer calculated JNT-6 and JNT-7 again, accepted the ADR and found one low point, now written in the ADR.
Window tests: 871 passed. The 2 cases of BoxOneByHandTests failed only because box-1.3de keeps the date 2026-12-27; P0.566 (commit 85e1f8c6d) corrects that test.

## v0.913 — The test of the screens waits for the trial of a tool (P0.567, TASK-1766)

The screen « Creuser » failed sometimes on GitHub and on the PC: one size shows only when the trial of the tool ends in time. The test now waits for each trial, and the size of the inside that is not made yet stands in its list, as the size of the outside does. A failure gives its whole message.
En français : un test qui échouait par moments sur l'écran « Creuser » donne maintenant toujours le même résultat.

## v0.914 — The cuts and the holes of a free form stay exact (B9.4, TASK-1760)

The exact cuts and the added matter join the free skin last, and a check finds each exact face again (ADR-0891). A lost face is refused with a place.
A cut that is shorter at its open end gives "it depends" with its useful depth. `KeepMatter` records a thickness around a cut. No old project changes.
Limits: a cut with uneven ends, or with later matter in it, has no useful depth. There is no window (B9.6). Walls, clearance and mass wait for B9.5.
Proofs: C8, C12, C13, C14, C16, C33, a judge with a second way, two planted faults, and the kept old projects.
The review found a depth that was too large after a deep pull. The second look found "good" for a cut that a later union fills, and no depth for a cut that ends in a pocket. All are corrected, and the inputs are rows of one test. No reviewer read the last two corrections.

## v0.915 — One test runs the case files of the geometry, the joints and the routes (P0.568, TASK-1767)

`CaseFileTests` finds each case file with the member `run` and sends its commands, questions and requests to a real host over HTTP. The form is in the header of `CaseRun.cs`. No ADR: ADR-0884 gives the strategy.
It replaces 12 test methods: the refusals of web pages, of the open, of the save and of the picture, and the cases JNT-01 to JNT-10 and JNT-24. The reviewed answers did not change.
With no word in the file: a refusal leaves the content as it was, the saved project opens again with the same content, and each answer is used or has a reason.
Proofs: a lean limit with 1e-5 too much and an Origin `null` that passes each made converted cases fail. A fresh reviewer tried 27 wrong inputs, and its findings are corrected or stated.
Limits: a case cannot measure triangles, call a function inside the engine or wait for a window. The content is compared without the masses. A planted error of an answer in prose is compared by its text only.
JNT-10 takes 80 to 100 seconds, so it is a slow test. Open: `GetMassProperties` of a box with a spherical hollow did not answer in 90 seconds, in a debug build.

## v0.916 — The STEP export holds the colour of each part (B18.5, TASK-1768)

Each solid of a body with a saved colour, own or of its source, has a `STYLED_ITEM` with value / 255 at 9 decimals (ADR-0898, it amends ADR-0070).
The colour of a material and of a view is not in the file. No texture goes in: the window says it. The HTTP route and the command line do not.
The second reader (Open CASCADE) gives linear values, and `check.js` converts them. The note of COL-9 names another triple, but its answers agree.
Proofs: `check.js` read 13 local samples, one with a colour and an instance; a wrong colour in the list fails. The 12 samples with no colour have the same text, random identifiers apart.
COL-9 runs as a case file. A file with a colour has no kept reference, and no other program than Open CASCADE opened it.

## v0.917 — A ball and a turning slide in the window (S11.3, TASK-1769)

Choice: the ring, the arrow and the number pads of the pivot and the slider serve the two kinds; a turning slide has one pad for its turn and one for its travel, because a pad has one unit.
Proofs: 882 window tests and 929 governance tests pass on this PC. Seen in the desktop with the mouse: the ball placed, stopped at 30° (four sizes) and undone; the turning slide placed, stopped at 20 mm and undone (1440x900 and 412x915).
By the assistant over HTTP: both kinds placed and moved, a value past a limit refused with E-JOINT-LIMIT. The undo by the assistant was not tried.
Limits: not tried on the phone. The turn limit of the turning slide was not tried by drag. SetJointState has no place in the window. The travel checks of the two kinds wait for S11.4 and S11.5.
Open fault: R-0302, in some starts of the desktop each sphere gave the kind Curved, so the window refused the ball. The cause is not known. It never gives a false "good".
En français : une rotule et un pivot glissant se posent, se bougent et se limitent à la main dans la fenêtre ; pas encore essayé sur le téléphone.
