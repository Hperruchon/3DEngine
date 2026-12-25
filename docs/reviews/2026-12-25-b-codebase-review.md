---
date: 2026-12-25
commit: fd40f981
ledger: v0.682
previous: 2026-12-25-codebase-review.md
---

# Codebase review — 2026-12-25, the second one

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The review examines `fd40f981` at v0.682 on `main`. Fifteen ledger entries follow v0.667, which the last review examined, and 11 of them are product milestones.
The range is `b096d4e7..fd40f981`.

Four agents read the code, each one a part: the checks, the commands and the saved data, the calculations, and the hosts with the gates and the documents. None of
them wrote this code. The session that wrote this file read the lines of each high and medium finding again. The evidence of a finding is of its reader.

## Summary

- **Of the 31 findings that were open, 9 are fixed.** The five high ones of the last review are all in them. **[Observed]**
- **One new finding is high.** The gap limit says "pass" for round parts that touch or go into each other (E290). `CheckFits` is correct there. **[Observed]**
- **The strong parts.** `CheckFits`, the exact kernel, undo, open, and the calculations agree with independent answers in each random run. **[Observed]**
- **The weak place of the engine is a rule that is written three times**, and what a new step does to the copies and the joints around a body. **[Observed]**
- **The weak place of the calculations is the entry of the small functions.** They trust the order and the sign of their numbers. **[Observed]**
- **The gates and the tools got none of the corrections of the last review.** Merges double lines again in the pages of the owner (T221). **[Observed]**
- **No new transcendental function is in the code of `Design.*`.** `DeterminismCallGateTests` passes. **[Observed]**
- **Open findings: 0 critical, 1 high, 15 medium and 16 low.** **[Observed]**

## Measures

Each review repeats these measures at its commit. The script gave the exact values of the last review at `b096d4e7` for the lines, the gate classes and the ADRs.

| Measure | Value | Method |
|---|---|---|
| Projects in the solution | 23 | `.csproj` lines in `3DEngine.sln`. The last review gave 22. |
| Production source lines | 92,628 (705 files) | Each tracked `.cs` and `.razor` file outside the four test projects. The last review gave 86,719. |
| Test source lines | 110,974: Design.Tests 72,652, Client.App.Tests 33,834, Client.Core.Tests 4,422, Client.OpenCv.Tests 66 | The four test projects. The last review gave 105,170. |
| Tests | 5,426 in the test list: 3,714, 1,304, 405 and 3 | `dotnet test --list-tests`. The last review gave 5,002. |
| Gate classes | 29 | Tracked files whose name ends in `GateTests.cs`. `eng/repo-gates` gives 755 runs of 214 checks, 0 failed, with the files of this task. The last review gave 29. |
| Build warnings (clean build) | 0 | `dotnet build 3DEngine.sln` in a new copy of the commit: 0 warnings, 0 errors. |
| Open register entries | 8 | Section "Open" of `docs/register.md`. The limit is 15. The last review gave 7. |
| ADRs | 303 in force: 129 accepted, 174 amended | The front matter of `docs/adr/`. None is proposed. The last review gave 297. |
| Findings: critical | 0 | Each finding that is open at this commit. The last review gave 0. |
| Findings: high | 1 | E290. The last review gave 5. |
| Findings: medium | 15 | E281, E282, E283, E284, E291, E292, E293, E294, E297, E298, V254, T221, T222, T223, T224. The last review gave 12. |
| Findings: low | 16 | V29, V249, E287, E288, E289, E295, E296, V255, V256, V257, V258, V259, T225, T226, T227, T228. The last review gave 14. |
| Lines in the rule files | 3,032 | The ten files of `docs/templates.md`, section 6, `wc -l`. The last review gave 2,990. |
| Sentences with "must" | 48 | `grep -o -w -i must` on the same files. The last review gave 47. |
| Sentences with "do not" | 60 | `grep -o -i -E '\bdo not\b'` on the same files. The last review gave 58. |

## Findings of the previous review

- **V29** — Open in one part. The pinch of step 6 has no run on the phone. **[Observed]**
- **V249** — Open. The arrow of a face and the dialog "Export STEP..." have no run in the open app. **[Observed]**
- **E277** — Fixed. TASK-0807. `Design.Core/HistoryKinds/StepFollow.cs:58`. A copy made before or after the fault has the fault too. **[Observed]**
- **E278** — Fixed. TASK-0807. `CheckWallsAndGapsQueryHandler.cs:181`. 142 incomplete searches on random chips gave no "pass". E291 is a near case. **[Observed]**
- **E279** — Fixed. TASK-0807. `UnreadBodies.cs`. **[Observed]**
- **E280** — Fixed. TASK-0807. The two exports give `E-GEOM-BODY-FAULTED`. **[Observed]**
- **E281** — Open. `AddInstanceCommandHandler.cs:78`, `AddPatternCommandHandler.cs:104`. R-0300 is in the same place. **[Observed]**
- **E282** — Fixed in the walls (TASK-0807), open in `CheckInterferenceQueryHandler.cs:146`. TASK-0807 left it to B1.4, and B1.4 did not do it. **[Observed]**
- **E283** — Fixed in the walls (TASK-0807), open in `CheckFitsQueryHandler.cs:111` for a function, and in the default list of `CheckInterference`. **[Observed]**
- **E284** — Fixed for `MotorRow` (TASK-0805), open for `Design.Core/HistoryKinds/RecordKinds.cs:55`. **[Observed]**
- **E285** — Fixed. TASK-0805. The same fault is in four other functions: E294. **[Observed]**
- **E286** — Fixed. TASK-0807. `CheckWallsAndGapsQueryHandler.cs:194`. **[Observed]**
- **E287** — Open. `Design.Values/FitTable.cs:100` and `docs/design/registry.md`, sections 11.1 to 11.3. **[Observed]**
- **E288** — Open. `Design.Mechanics/Bars/Catch.cs:15`. S3.4 takes it. **[Observed]**
- **E289** — Open. `testdata/projects/` did not change, and `ChamferEdges` is in no kept project either. **[Observed]**
- **V251** — Fixed. TASK-0665. A refused write shows "Not saved", and the work is offered after a kill. No run on a phone. **[Observed]**
- **V252** — Fixed. TASK-0665. A change of the PC stays, and the work of the phone stays too. No run on a phone. **[Observed]**
- **V253** — Fixed. TASK-0665. A torn file gives the notice "Damaged file", and nothing writes over it. No run on a phone. **[Observed]**
- **V254** — Open. `Client.App/Window/AnswerCard.cs` did not change. **[Observed]**
- **V255** — Open. The history also shows the raw words "ChamferEdges", "Extrude", "Hole" and "Union" to a French person (`HistorySteps.cs:119`). **[Observed]**
- **V256** — Open. `Client.App/ShapeChanges.cs:28`. **[Observed]**
- **V257** — Open. `Design.Cli/ArgParser.cs`. **[Observed]**
- **V258** — Open. `Client.App/PhoneFiles.cs:56, 83`, `ProjectFiles.cs:128`. **[Observed]**
- **T221** — Open, and it came back. The page of the owner had two rows "Notre calcul du mouvement" and a cut sentence after two merges. This review removes them. No
  gate refuses them yet. **[Observed]**
- **T222** — Open. `DeterminismCallGateTests.cs:41`. The list of today is complete. **[Observed]**
- **T223** — Open. `eng/write-set-check/Judge.cs`. **[Observed]**
- **T224** — Open. Eight entries from v0.671 to v0.682 say that no run of `main` was read. The runs of 95b19fda, a3ac1705 and fd40f981 are green. **[Observed]**
- **T225** — Open. The gates did not change. **[Observed]**
- **T226** — Open. `@design` lacks `Design.Values` and `Design.Mechanics`. **[Observed]**
- **T227** — Open in part. `docs/limits.md` is correct. The other files still have the old sentences. `docs/fr/ce-que-l-app-sait-faire.md:3` says v0.621, and the page
  holds functions of v0.682. **[Observed]**
- **T228** — Open. `eng/quick-check/quick-check.js`. **[Observed]**

## 1 Current architecture

The authority diagram of `CLAUDE.md` holds. `DependencyDirectionGateTests` passes. The range changes these parts. **[Observed]**

- **Results beside the project.** `Design.Core/Analysis/` runs a long calculation, and `Persistence/ResultStore.cs` keeps its answer (v0.669).
- **The motion and the ground.** `Design.Mechanics` has the inertia, the linked parts and the contact solver. No command or query calls them yet.
- **The faults of a body.** `BodyFaults.cs` and `UnreadBodies.cs` hold one rule for the steps, the checks and the exports (ADR-0401).
- **The phone keeps its work.** `PhoneFiles.cs` keeps each part with no complete write (ADR-0205).

## 2 Patterns in use

- **An independent judge for each calculation.** The calculations gave no false "good" in more than 100,000 random cases with ordered input. **[Observed]**
- **One rule, three handlers.** The rule of a limit, of an excluded body and of a round face is in `CheckFits`, `CheckWallsAndGaps` and `CheckInterference`. A row
  corrects one of them, and the others keep the old rule (E282, E283, E290). **[Observed]**

## 3 Review of the code

#### E290 · High · The gap limit passes for round parts that touch or go into each other · Observed

- **Where.** `Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs:158`, `CheckInterferenceQueryHandler.cs:146`.
- **What.** The two checks compare the gap of the 64 flat faces with the limit. The true circle is outside these faces, by up to 0.0012 x the radius, and
  a sphere by about 0.0024 x. The errors of the two parts add. `CheckFits` adds this depth since v0.682, and these two do not. No decision and no line of `docs/limits.md` says it for a gap. **[Observed]**
- **Evidence.** A shaft with a radius of 100 mm, turned by a half face, beside a flat plate, limit 0.07 mm. With a true contact the two say "pass" with 0.1205 mm.
  With a true overlap of 0.04 mm they say "pass" with 0.0805 mm. A radius of 15 mm with a true gap of 0.200 and a limit of 0.21 also passes. Two
  cylinders of 100 mm in contact pass a limit of 0.2 with 0.2409, and a sphere of 100 mm on a plate passes it with 0.2402. By hand,
  100 x (1 - cos(180°/64)) = 0.1205. `CheckFits` says "not verified" for the same parts. **[Observed]**
- **Correction.** Take the depth of the faces of the two bodies from the gap. When the limit is between the two values, the word is "undecided". **[Recommended]**

#### E291 · Medium · A body with no measured wall passes the wall limit · Observed

- **Where.** `Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs:181`, ADR-0401 items 4 and 6.
- **What.** Item 6 says that a check that measured nothing is undecided. Item 4 lets a body with no wall pass when the search is complete. **[Observed]**
- **Evidence.** A tetrahedron of 30 x 30 x 0.3 mm passes a limit of 1.2 mm with no value. 200 of 200 random small ones pass too. **[Observed]**
- **Correction.** No wall gives "undecided". The row B1.5 asks for this. **[Recommended]**

#### E292 · Medium · A wall of 0.01 mm or less passes the wall limit · Observed

- **Where.** `Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs:289`, `FlatWalls.cs:166`.
- **What.** Two parallel faces at 0.01 mm or less count as faces that touch, so the check leaves the wall out and says "complete". **[Observed]**
- **Evidence.** A box wall of 0.0099 mm gives "pass" with 3 mm, and one of 0.0101 mm fails. A plate of 20 x 20 x 0.005 mm passes with 20 mm. **[Observed]**
- **Correction.** Only two faces with a common edge or corner touch. Each other pair is a wall. **[Recommended]**

#### E293 · Medium · The ground solver stops with an error for some shocks · Observed

- **Where.** `Design.Mechanics/Ground/ContactSolver.cs:50, 114`, `Design.Mechanics/SymmetricSolver.cs:5, 21, 35`.
- **What.** The comment of the class says to make the matrix of the contacts with one `Solve` for each column. Its two halves then have another last digit, and the
  solver refuses such a matrix with an exception. ADR-0402 promises "not verified". No program calls the solver yet. **[Observed]**
- **Evidence.** A box on four corners: 1,134 of 20,000 random shocks stopped with "The matrix is not symmetric". With one half copied, all are solved. **[Observed]**
- **Correction.** The solver copies one half at its entry, and a test holds such a shock. S7.2 is the first caller. **[Recommended]**

#### E294 · Medium · Exchanged sides or a negative current give a false "good" in four functions · Observed

- **Where.** `Design.Electric/Signals.cs:16, 20`, `WireHeat.cs:36`, `Fuse.cs:61`.
- **What.** These functions trust the order and the sign of their numbers. It is the fault of E285 in other places. No program calls them yet. **[Observed]**
- **Evidence.** `PinVoltage(5, 0, 0, 3.3, 0)` is "good", and with 0 and 5 in order it is "refused". `NormalCurrent` with -20 A in a fuse of 5 A is "good", and with
  +20 A it is "refused". Air from 60 down to 20 degrees gives a low side of 62.9 above a high side of 33.8. **[Observed]**
- **Correction.** Refuse a low side above its high side. Use the size of a current. Add the currents of each direction apart. **[Recommended]**

#### E295 · Low · An inertia that no body can have is accepted · Observed

- **Where.** `Design.Mechanics/Motion/LinkedParts.cs:80`.
- **What.** One side of an inertia is never larger than the sum of the two others. **[Observed]**
- **Evidence.** The inertia (1, 1, 5) gives an effort of 5 with the state of a sheet. **[Observed]**
- **Correction.** Refuse it, with a margin for the rounding. **[Recommended]**

#### E296 · Low · Two answers of the motion do not carry the state of their numbers · Observed

- **Where.** `Design.Mechanics/Motion/MotorAtJoint.cs:14`, `Design.Mechanics/Ground/ContactSolver.cs` (`PushAnswer`).
- **What.** A mass that is supposed gives an effort with no mark. A comment gives this duty to the caller, and no caller exists. **[Observed]**
- **Evidence.** Read. **[Observed]**
- **Correction.** The first caller (S3.6, S7.12) has a test: a supposed mass never gives "good". **[Recommended]**

#### E297 · Medium · A chamfer refuses half of the edges of a box that a command turned · Observed

- **Where.** `Design.Core/ShapeSteps/SquareEdge.cs:174`.
- **What.** One test of a direction has no tolerance, and ADR-0301 promises one. The message says that two features have a face on one plane, and that is
  false. **[Observed]**
- **Evidence.** A box turned with `Rotate` about the three axes: 18 of 36 edges are accepted. The same turn with `PlaceBody`: all are accepted. With the correction, 1,000
  random projects gave the same answers turned and not turned. **[Observed]**
- **Correction.** Use `Behind`, as the other test of this line does. B3.2 did exactly this at v0.683, during this review. **[Observed]**

#### E298 · Medium · A chamfer, a round or a hole moves the part that a joint holds, and no message says so · Observed

- **Where.** `Design.Core/Commands/JointFollow.cs:28`, `JointResults.cs:79`.
- **What.** The place of a joint on a flat face is the centre of the area of this face. A step that cuts the face moves its centre, so the attached body moves.
  The rule is older than the range (ADR-0227). Promise 9 of the charter is "Nothing in silence". **[Observed]**
- **Evidence.** A small box is on a plate of 40 x 40 x 10 mm. A chamfer of 2 mm on one edge of the plate moves the small box by 1 mm, for each kind of joint. A hole
  of 5 mm moves it by 0.186 mm. Each command has no diagnostic. **[Observed]**
- **Correction.** The step gives a warning with each moved body and its distance. A joint that keeps its old place is better, but it changes the result of old
  designs, so only the owner can decide it. **[Recommended]**

#### V259 · Low · After "Save as...", nobody says that the first file is broken · Observed

- **Where.** `Client.App/PhoneFiles.cs:449`.
- **What.** A write that stops in the middle leaves a cut file. "Save as..." to another file then removes the notice. The work is complete in the second file. **[Observed]**
- **Evidence.** A run: the first file has 30 bytes, no notice stays, and to open it gives `E-IO-LOAD-FAILED`. **[Observed]**
- **Correction.** A notice that names the broken file and the new one. **[Recommended]**

## 4 The next planned task

E290 comes before the next product row of the lane that repairs it (`docs/templates.md`, section 7). The row B1.5 of lane B changes the same two handlers at the time of
this review, and it corrects E291.

1. **B1.5** closes first, in lane B.
2. **P0.504**, in lane S: E290, then E282, E283, E292 and the rest of E291, which are in the same files. **[Recommended]**
3. The first row that changes a file of another finding corrects it. S7.2 takes E293. The next row that changes `Design.Electric` takes E294. The next row that adds
   a step takes E298 and E281. **[Recommended]**

## 5 Research for that task

- E290: `RoundGap.FacetDepth` gives the depth, and `CheckFitsQueryHandler.cs:70` keeps it for each body. **[Observed]**
- E290: only a face that turns outward is nearer than its drawing. The true surface of a hole is farther, so its depth must not refuse a good hole
  (`CheckFitsQueryHandler.cs:77`). **[Observed]**
- E282: `FitTable.OnLimit` is the tolerance that the walls use. **[Observed]**
- E283: section 11.7 of `docs/design/registry.md` says that an excluded body has no check of the gap. **[Observed]**

## 6 Recommended approach

Write one function that compares a gap with a limit: it knows the depth of the round faces, the tolerance on the limit and the excluded bodies. The three checks call
it. A test gives the same pairs to the three, so that a later row cannot correct one of them only. **[Recommended]**

A random judge with round parts goes with this task. The present judges have boxes only, and E290 stayed hidden behind them. **[Recommended]**

## Questions for the owner

None now. The page of the owner says that the next stop will ask if a joint keeps its place when a step cuts its face (E298). Until then the correction is the warning.
