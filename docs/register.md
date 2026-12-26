# Deferred register

**Status: Accepted** — 2026-09-20, TASK-0015. It replaces `open-questions.md`.

This document holds each known problem, each open question, each accepted compromise and each
temporary mechanism. Each entry has a date of entry and a date of expiry. No entry can stay here
without a limit.

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section
"Language".

## The reason for this document

The Blender design document of the year 2000 listed a broken event system, a user interface that
nobody could configure, and no undo function. The document planned a release 2.5 to correct these
problems. Release 2.5 became stable in April 2011. Eleven years passed between the record of the
problem and the repair.

A record of a problem is not progress. A list with no expiry date becomes longer.

This repository had the same condition in September 2026. A workflow said "DRAFT — not yet executed", but it had run
successfully months before, and two questions from 2026-05-06 had no change. This register is the answer.

## The rules

1. Each entry must have an `opened` date and a `due` date. The gate fails if a date is absent.
2. If the `due` date passes, the build fails. This result is the meaning of a limit. It is not a
   reminder. It is a stop.
3. There are four exits. You must use one exit to make the gate pass again:
   - **Resolve** — correct the problem. Record the commit, the task or the ADR.
   - **Decide** — the entry was a decision, not a question. Write an ADR. Close the entry and
     point to the ADR.
   - **Accept** — keep the problem permanently. Give a reason in writing. Move the entry to the
     section "Accepted compromises". The entry stops to age. This exit is correct behaviour. It is
     not a failure.
   - **Extend** — give a new date, one time only. Give the reason. The gate refuses a second
     extension. Then you must use one of the three exits above.
4. A new entry has a cost. The maximum quantity of open entries is **15**. You cannot add entry 16
   until you close an entry. Growth is the failure condition. This limit controls growth. The limit
   was 20 until 2026-09-21.
5. A temporary thing must have an entry. These words in tracked source or documentation must have a
   register identifier, for example `R-0007`: `TODO`, `FIXME`, `HACK`, `XXX`, `DRAFT`, `interim`,
   `temporary`, `for now`, `bootstrap`. The gate fails if an identifier is absent. This rule finds
   the compromise that becomes permanent.
6. Do not close an entry to make the gate pass. Use one of the four exits above. Do not delete an open or an accepted entry.
   A cleaning (P0.285, then each codebase review) deletes the closed entries, and git keeps them (ADR-0293).
7. A number is used one time. Before a cleaning, write the highest used number of each block in the table below. A new entry takes
   a higher number of the block of its lane.

## The highest used numbers

| Block | Lane | Highest used number, 2026-12-25 |
|---|---|---|
| R-0001 to R-0105 | before the lanes | R-0105 |
| R-0106 to R-0299 | B | R-0116 |
| R-0300 to R-0499 | S | R-0301 |
| R-0500 to R-0699 | B2 | R-0501 |
| R-0700 to R-0899 | S2 | R-0703 |

## Default lifetimes

Select the class. The class gives the date. Use a different date only with a reason.

| Class | Lifetime | Use for |
|---|---|---|
| `risk` | 30 days | A problem that can cause damage soon, or that costs time now |
| `question` | 90 days | A decision that you do not need now, but that you will need |
| `debt` | 180 days | A known compromise in code that shipped |
| `interim` | 365 days | A mechanism that is temporary by decision |

## Entry format

```
### R-0000 · One line. State the problem. Do not state the repair.
- class: risk | question | debt | interim
- opened: YYYY-MM-DD
- due: YYYY-MM-DD
- extended: no
- refs: path:line, TASK-nnnn, ADR-nnnn
Give the problem and its cost in two or three sentences.
Exit: state the condition that closes this entry.
```

---

## Open

### R-0109 · The package of Manifold still has its old name in the code
- class: debt
- opened: 2026-12-25
- due: 2027-06-23
- extended: no
- refs: `eng/manifold-native/README.md` (section "The new name of the package"), `Design.Tests/Governance/ProjectNamesGateTests.cs`, TASK-0654, ADR-0294
Run 51720785900 built `Design.Geometry.Manifold.Native` 3.5.2.3 on 2026-12-25 from the same source, and its binaries of Windows and Linux
have other machine code than 3.5.2.2. The runners have newer compilers: GCC 15.2 in place of 13.3, and the Microsoft linker 14.52 in place
of 14.51. The binaries of macOS and Android have the same bytes. With the two new files of Windows, the determinism hash is the same and
53 tests pass, on one PC. Nobody ran the new files of Linux, and they need a
newer library of C++ (`CXXABI_1.3.15` in place of `1.3.9`), so an older Linux can refuse them. The code thus keeps `Engine.Geometry.Manifold.Native` 3.5.2.2, and a
reader finds two names for one thing.
Exit: another agent or the owner accepts the new binaries, a task follows the steps of the section "The new name of the package", and `PermittedPackage` is not in the gate any more.

### R-0700 · A person cannot choose the language in the window
- class: debt
- opened: 2026-12-25
- due: 2027-06-23
- extended: no
- refs: `Client.App/Texts/WindowTexts.cs`, `docs/design/annex.md` (section 3, W5), `docs/design/screens.md` (the page « Réglages »), ADR-0800, TASK-1603
The plan asks for a small choice that the device keeps. No row of `docs/design/order.md` names the page « Réglages » with its part « Langue ».
TASK-1603 did not add the choice to the present start page, because B2.10 replaces this page. The window has the language of the system.
Exit: a row of milestone 2 makes the choice, and the device keeps it.

### R-0701 · The round of box 1 and the usual clip are outside the range of our law
- class: debt
- opened: 2026-12-25
- due: 2027-06-23
- extended: no
- refs: `Design.Mechanics/Bars/Catch.cs`, `docs/design/sheets/resistance.md` (A5), `docs/design/objects.md` (sections 3.2 and 3.4), TASK-1614
The round of box 1 is drawn at exactly half of the arm width. A round that is made smaller is outside the range of the factor 1.3, so "breaks" becomes
"ça dépend" and not the expected "bon" (B5.5, B5.6). A clip with a tooth on its arm has no law, so B5.10 gets "pas vérifié". The case STR-15 says
"refused" for the clip with the undercut 1.5, and our exact bar gives 17.6 N for a tooth, below the 22.2 N of the hand.
Exit: B5.5 draws a larger round or B5.6 has the factor for a smaller one, and B5.10 draws the slope on the other part or has the law of a tooth.
Progress 2026-12-25: TASK-1617 found that a bar with one round corner has a factor of 1.31 to 1.37 for a radius of half of the thickness. Each arm of the
lid has one corner, and `Bar.CornerFactor` in `Catch.cs` is 1.3. `CheckBending` uses 1.4. B5.6 must take 1.4 for such an arm before it says "good".
Progress 2026-12-26: TASK-1639 calculated this point again. The factor 1.31 to 1.37 is for a given force, and the law of the arms has a given overlap with the force of a perfect
clamp. The real end gives way, so the largest factor is 1.29 in the range of the law, and 1.3 stays. The reviewer
calculated it in a second way, a plane calculation with a real round and a given overlap: 1.08 for box 1, 1.20 at L/t 17.2 and 0.94 at 6.25. So 1.3 is the high side.
The smaller round and the tooth of B5.10 stay open.

### R-0702 · Two joints that hit their stops in turn often get no number
- class: debt
- opened: 2026-12-25
- due: 2027-06-23
- extended: no
- refs: `Design.Mechanics/Motion/MotionStep.cs` (`MostCuts`), `docs/design/sheets/pieces-reliees.md` (sections 3.8 and 8.1), TASK-1624
Two linked joints that hit their stops in turn hit more and more weakly, without an end. A step has at most 8 cuts, so the motion gets "pas vérifié". The word is safe,
but 8 of 100 random machines got it. With 200 cuts, the 8 machines settled and agreed with MuJoCo. Two of them needed a smaller step.
The corrections of the floor in P0.530 do not change it: its cause is the count of the cuts in the motion with no floor.
Exit: a step can end such hits with a rule that the outside judge confirms, or the row S3.6 says to the person why there is no number.

### R-0710 · The lag of a motor that arrives late can have an error above its estimate
- class: debt
- opened: 2026-12-26
- due: 2027-06-24
- extended: no
- refs: `Design.Mechanics/Motors/FollowedOrder.cs`, `Design.Mechanics/Motion/SettledMotion.cs`, `MotorWordTests`, TASK-1686
The motor starts to brake at the limit of a step, so the lag stays near one false number for several halvings. In 25 of 7913 random arms the error is above the estimate
of P0.532, up to about 0.6 degree. The motor is above its limit, so "good" is not possible. "Refused" in place of "it depends" is possible just at the limit of the person.
A run with 5.5 times more steps shows the error, and it is too slow.
Exit: the order of the motor brakes in the same way with each step, or the start of the brake is an instant of the grid.

### R-0113 · Each command starts all the checks of the window again
- class: debt
- opened: 2026-12-25
- due: 2027-06-23
- extended: no
- refs: `Client.App/ShapeChanges.cs`, `Client.App/FitChecks.cs`, `Client.App/WallChecks.cs`, TASK-0671, ADR-0306, ADR-0307
`ShapeChanges` leaves out the events of a sheet, of a requirement and of a group, because they change no shape (finding V242). But the session also sends
`command.applied` for each command, and that event counts. A new note on a sheet thus starts the check of the gaps and of the walls again. No word is
wrong, but the counts show "…" for no reason. A new wall limit must still start the walls again (`A_New_Limit_Starts_The_Walls_Again`).
Exit: a command on a sheet starts no check, and a new wall limit starts the walls.

### R-0504 · A gap can be « refusé » when one short limit is measured and the other one is typed
- class: debt
- opened: 2026-12-26
- due: 2027-06-24
- extended: no
- refs: `Design.Making/MadeGap.cs`, `Design.Core/Queries/MadePart.cs`, TASK-1660, ADR-0613, ADR-0827
With `outsideLow` -0.5 measured and `outsideHigh` 0.5 typed, a lid of 20 mm is refused. The same two limits, both measured, give « ça dépend ». The code reads the pair as the limits of
a seller. No bad object becomes good.
Exit: a pair with one measured limit refuses a gap only when its whole interval is outside the range.

### R-0704 · Two corners at one place in double stop the reading of a shape
- class: debt
- opened: 2026-12-26
- due: 2027-06-24
- extended: no
- refs: `Design.Mechanics/Ground/SolidShape.cs` (`EdgeOf`), TASK-1658
The exact kernel can give two corners that are one place in double: a ball joined to a cylinder does. The edge between them has no direction, and `SolidShape` throws. `CheckStance`
reads the faces beside a wheel with no edge, so it does not throw. In `CheckMotion` this ball stops earlier with "not verified". Nobody knows if another body can throw there.
Exit: `SolidShape` leaves out such an edge or gives a word for it, with a test.

### R-0127 · The time of a frame with the shadow is not measured on the phone
- class: question
- opened: 2026-12-26
- due: 2027-03-26
- extended: no
- refs: `Client.App/SunLight.cs` (`ShadowPace`), TASK-1675, ADR-0838
The phone was not connected when the row B7.12 was made. The rule of 16 ms protects the phone, but nobody saw the shadow there.
Exit: a run on the phone gives the time with one part and with a machine, and a picture that someone looks at.

### R-0706 · MuJoCo cannot judge a bounce with much friction
- class: question
- opened: 2026-12-26
- due: 2027-03-26
- extended: no
- refs: S7.11, TASK-1672, `docs/design/sheets/sol-chocs-marche.md` section 8
A box that bounces on a corner with a friction of 0.2 differs by 7 % from MuJoCo. With 0.05 or no friction the difference is below 2 %. A ball that slides in its bounce has a closed formula: 1.522 m/s at a
friction of 0.2. Our run gives it. MuJoCo gives 1.547 to 1.895 m/s, and its softness of the friction decides the number. So the fault is on the side of MuJoCo for the ball, and probably for the box.
The second way of S7.9 (`GroundShockJudgeTests`) holds our shocks with friction.
Exit: a judge that is not MuJoCo compares the box that bounces with a friction of 0.2, or the owner accepts the second way of S7.9.

### R-0709 · Four corners of one face that slide and turn have no single load
- class: debt
- opened: 2026-12-26
- due: 2027-06-24
- extended: no
- refs: P0.530, TASK-1677, `Design.Mechanics/Ground/ContactSolver.cs`, `docs/design/sheets/sol-chocs-marche.md` (section 6.5)
A rigid face slides on four corners and turns at the same time. Three equations give four loads, so the friction that brakes the turn has many answers, 5 % apart. The solver takes another
split from step to step, and the runs end with `NotSettled`: "not verified". Two cases show it: a high box that rocks with the friction 0.8, and a flat foot that lands with a small turn.
Exit: the step takes one rule for the split, and the runs look at the two ends of the splits, or `docs/limits.md` names the case.

### R-0711 · A machine that walks with its motors has no "good"
- class: debt
- opened: 2026-12-26
- due: 2027-06-24
- extended: no
- refs: S7.23, ADR-0849, TASK-1692, `Design.Core/Mechanics/GroundScene.cs`
Nobody calculates the effort of a motor in a machine that moves on the floor: its slips and its shocks change it. A motor that is too weak changes the motion. So a walk with legs stays "it depends".
Exit: `CheckMotion` compares the effort of each motor on the floor with its sheet, for each friction, bounce and order of the shocks, or `docs/limits.md` keeps the limit.

### R-0714 · A field of the pad for the floor or for a drive cannot be emptied
- class: debt
- opened: 2026-12-26
- due: 2027-06-24
- extended: no
- refs: `Client.App/Window/FloorTool.cs:206`, `Client.App/Window/DriveTool.cs:341`, TASK-1701
The two tools read an empty field as "no value", but the pad refuses an empty field, so « Appliquer » does nothing. A person cannot take a value away.
Exit: the two tools give `MayBeEmpty` to such a field, and a test of the window empties one.

### R-0712 · The air on a machine on a floor has no estimate
- class: debt
- opened: 2026-12-26
- due: 2027-06-24
- extended: no
- refs: S3.11, ADR-0853, TASK-1697, `Design.Core/Mechanics/MotionCheck.cs`
A machine that stands, slides or walks on a floor can be "good", and nobody calculates the push of the air on it. The card names the air as not counted.
Exit: the runs on the floor have the high estimate of the air too, or `docs/limits.md` keeps the limit.

### R-0713 · The jobs "Gate" need more than 20 minutes on Windows and macOS
- class: risk
- opened: 2026-12-26
- due: 2027-01-25
- extended: no
- refs: P0.534, ADR-0856, TASK-1699, `.github/workflows/ci.yml`
The two jobs stopped at 20 minutes before their last test, so nothing proved these systems. Their limit is 30 minutes now. The tests are faster on the PC, but the time on GitHub is not measured.
Exit: three complete runs of `main` need less than 15 minutes on each system, and the limit is 20 minutes again, or an ADR keeps 30 minutes.

## Accepted compromises

These are conditions that the project keeps permanently and by decision. They do not age.

### R-0095 · A pose check of mesh bodies holds the Document for about 40 s for each pose
- class: risk
- opened: 2026-12-06
- due: 2027-01-05
- extended: no
- refs: `docs/adr/0215-the-pair-check-of-a-sequence-of-poses.md` ("Bad" and "Next"), `Design.Core/Queries/CheckPosesQueryHandler.cs`,
  `Design.Core/DocumentSession.cs` (`Query`), TASK-0524, row R37
The query `CheckPoses` took 205 s for 5 poses of the SIXpack walk, and a query holds the serial lock of the session. While it
runs, a command of the person in the window waits; a query of 20 such poses holds the Document for about 14 minutes.
Exit: R37 measures the walk with the corrected order of the legs, and a task makes one pose of the SIXpack faster or runs the
query outside the lock, or the owner accepts the cost.
Progress 2026-12-06: R37 (TASK-0525) measured the walk with the order of the firmware: 5 poses took 244 s. A check of 17 poses
of two bodies, the U bracket of leg 0 and the leg of leg 2, took 145 s: about 8.5 s for one moved mesh body and one pair. The
session did not measure which part of that time is the build of the solid and which part is the check of the pair.
Accepted 2026-12-06 · TASK-0523 · the owner answered "A for R-0092 and R-0095". A pose check of the SIXpack holds the
Document for about 40 s, and a command of the person waits. The guide tells an agent to send a few poses in one query
(`docs/guides/agent-loop.md`), and the section "Next" of ADR-0215 keeps the ways to make a pose faster.

### R-0092 · A contact of two meshes costs more work after K27
- class: risk
- opened: 2026-12-05
- due: 2027-01-04
- extended: no
- refs: `docs/adr/0210-the-class-of-a-mesh-pair-from-crossings.md` (items 2 and 5, "Bad"), ADR-0206 item 3, TASK-0516, row R37
For a pair with a mesh body whose boxes share a volume, the check walks the contact for evidence of a crossing before the exact
path. The bracket and a mesh box flush on it count 7,843 tests in about 233 ms, against 158 tests in about 178 ms before K27. The time
changes little, but the count of work grows. An assembled robot has many contacts, so its check can pass the limit of
150,000 tests.
Exit: R37 measures the check of the assembled SIXpack, and a task changes the count or the order of the walk, or the owner
accepts the cost.
Progress 2026-12-06: R37 (TASK-0525) checked the five poses of the walk of the SIXpack, and no pair passed the limit of work
(ADR-0216). The owner accepts the cost, or a task changes the count (TASK-0523).
Accepted 2026-12-06 · TASK-0523 · the owner answered "A for R-0092 and R-0095". R37 checked the five poses of the walk of the
SIXpack, and no pair passed the limit of 150,000 tests (ADR-0216). The count of work grows, but the time changes little, so
the walk of the contact stays as it is.

### R-0070 · K10 waits for the sizes of the two validation cases, and the model of a move of a part is not decided
- class: question
- opened: 2026-11-15
- due: 2027-02-13
- extended: no
- refs: `docs/adr/0157-the-foundations-and-the-order-of-the-assembly-track.md` items 2 and 12,
  `docs/adr/0126-assemblies-with-joints-and-geometric-checks.md` item 3, `docs/adr/0112-a-command-turns-a-body.md` items 5
  and 9, `e4ded768:docs/proposals/2026-11-15-assembly-and-agent-design.md` section 4,
  `e4ded768:docs/proposals/2026-11-15-plan-k10-the-first-assembly-row.md` section 3, TASK-0394
Two open points block the assembly track. First, K10 builds the tilting support of a light from measured sizes, and the
bookcase `Bibliotheque120` as a second case (answers K1 and A12 of 2026-11-15); the sizes of the crossbar, of its two fixing
points and of the volumes of the lamp are not in a file of the repository, and the file of the bookcase is on the computer of
the owner. Second, ADR-0126 item 3 says that a joint moves a body with `Rotate` commands; a `Rotate` makes a new body, and the
owned kernel reads the nine doubles of a turn exactly, so many turns can make the numbers of a body longer and change its
shape by a very small amount. No test measured this. The owner chose to measure first (A2, option C). One entry holds both,
on the choice of the owner of 2026-11-15, because the register held 14 of its 15 entries.
Exit: the owner gives the sizes and a table of K10 holds them (or the owner chooses another case), and K10 measures 150 turns
of the arm (the time of a rebuild and of a replay, the size of the numbers, the change of one length), and the ADR of P11.0
decides the model of a move.
Progress 2026-11-21: TASK-0429 (K10a, v0.413) gave the measure with the bookcase, not with the arm. Module 1 of the
bookcase turned 150 times about a vertical axis through the point (-1700, -200, 0), by Translate, Rotate and Translate
(450 commands, an exact turn of about 0.9965 degree): 19 bodies stay; the 450 commands took 40 to 46 ms; a replay of the
507 commands took 17 to 19 ms; the first read of the solid of the owned kernel after the turns took about 2 s; a coordinate
of the owned kernel has a numerator of 2576 digits; each length changed by less than 1e-12 mm (`GetFaces`: 9.1e-13 mm).
`e4ded768:docs/proposals/2026-11-21-the-bookcase-case-of-k10.md` gives the table and the numbers. The support of the lamp waits for
its sizes from the owner (K10b), and the ADR of P11.0 is not written, so the entry stays open.
Progress 2026-11-25: the owner answered Q1 A and Q2 A (TASK-0464). P11.0 decides a model of placements: each body keeps its
shape in its own frame, and a move changes only a stored placement, so the numbers do not grow. The owner gives the sizes of
the support of the lamp, and K10b builds it. The entry stays open until the ADR of P11.0 and the sizes.
Progress 2026-11-25: the owner chose stand-in sizes until a measure, and K10b (TASK-0466) builds the case with them
(`e4ded768:docs/proposals/2026-11-25-the-lamp-support-case-of-k10.md`). The entry stays open until the owner gives the measured sizes
and the ADR of P11.0 decides the model of a move.
Progress 2026-11-26: the owner asked what to measure (TASK-0472). The list: the outer section, the shape and the wall of the
crossbar; the distance of the two fixing points, their hole and its thread, and their place on the crossbar; the diameter,
the length, the point and the means of attachment and the weight of the lamp head; the size and the place of the housing;
the diameter and the path of the cable and its smallest bend; the real range of the tilt and the direction of 0 degrees.
Progress 2026-11-28: ADR-0191 (P11.0, TASK-0474) decides the model of a move: a placement as data, set by the absolute
`PlaceBody`. The measure of K10a again with `PlaceBody`: a numerator of 19 digits after 150 turns (2576 with `Rotate`), and a
first read of the exact solid in less than 1 ms. The second point of this entry is done; the entry stays open for the measured
sizes of the support of the lamp.
Accepted 2026-11-30 · TASK-0506 (P0.205) · the owner answered "Accept stand-in sizes". The stand-in sizes of K10b
(`e4ded768:docs/proposals/2026-11-25-the-lamp-support-case-of-k10.md`) are the sizes of the lamp case, and no measure of the real
support comes. ADR-0191 decided the model of a move on 2026-11-28, so no part of this entry stays open.

### R-0008 · The CLI argument parser is a placeholder
- class: interim
- opened: 2026-05-11
- due: 2027-05-11
- extended: no
- refs: `Design.Cli/ArgParser.cs:3-5`
The parser reads `--param k=v` pairs. The file says that the wire-format task replaces it with
JSON input.
Exit: JSON input dispatch exists. Or: accept the parser permanently.
Accepted 2026-09-22 - TASK-0025, v0.26
The project keeps the parser. The convention `--param k=v` is normal for a command line. ADR-0016
gave type coercion and validation to `ParameterBinder`, therefore the parser splits text and makes
no decision about a value. JSON input on the command line would copy the HTTP surface and give
nothing that the HTTP surface does not give. The comment in `Design.Cli/ArgParser.cs` no longer
says that a later task replaces the file.

### R-0038 · A commit that names the workflow file exactly can change the job that judges it
- class: risk
- opened: 2026-10-11
- due: 2026-11-10
- extended: no
- refs: `.github/workflows/ci.yml`, `e4ded768:docs/reviews/2026-10-11-codebase-review.md` findings T28 and T38, TASK-0063
GitHub runs the workflow of the pushed commit. The judge comes from `main`, but the job that builds and
runs it comes from the judged commit, so a commit can change that job. A protection against a force
push does not change that.
Exit: a required review of `.github/workflows/**` on GitHub, or the owner accepts the condition.
Accepted 2026-10-11 · the owner answered question Q2 of the review of 2026-10-11 with option A
The project keeps the condition. A workflow file is a gate file, so only a task that names
`.github/workflows/ci.yml` exactly may change it, and the diff of each such commit shows the change of
the job. A required review needs pull requests, which changes how the owner merges, for a risk that
needs a deliberate act.

### R-0040 · The image test does not run on the Windows and macOS runners
- class: interim
- opened: 2026-10-14
- due: 2027-10-14
- extended: no
- refs: `Client.App.Tests/VulkanImageFactAttribute.cs`, ADR-0025 item 4, TASK-0076, R-0022
The images of `windows-latest` and `macos-latest` give no usable Vulkan device, so the image test skips
there by decision of the owner (question Q2 of the codebase review of 2026-10-13, D3). A defect of the
Vulkan layer that only Windows or macOS shows passes the pipeline. The computer of the owner runs the test
on Windows with a GPU, and no computer runs it on macOS.
Exit: a runner of Windows or macOS gives a Vulkan device and the pipeline requires the test there, or the
owner accepts Ubuntu alone and moves this entry to the accepted compromises.
Accepted 2026-11-09 · TASK-0317 · the owner answered "R-0040 accept: Ubuntu is enough"
The project keeps the condition. The pipeline runs the image test with lavapipe on Ubuntu, and the computer of the owner
runs it on Windows with a GPU. A defect of the Vulkan layer that only macOS shows can still pass.

### R-0007 · Native packages come from a local folder feed
- class: interim
- opened: 2026-07-04
- due: 2027-07-04
- extended: no
- refs: `nuget.config:9-11`, `nuget/.gitignore:1-4`, `TASK-0012 §6`
The configuration calls this feed an interim bootstrap. The publish step in the native workflow is
inactive. A person commits each package by hand.
Exit: a real feed exists. Or: accept this mechanism permanently and give the reason.
Accepted 2026-11-09 · TASK-0317 · the owner answered "accept local now, real feed beside it when someone else builds"
The project keeps the folder `nuget/` as the source of the native packages that it builds itself, Manifold and Dear
ImGui; nuget.org gives each other package. A real feed comes beside the folder, as a further source, when a person who
does not have this repository must build the project, and a `packageSourceMapping` then names the source of each package.

### R-0054 · The SDL of the pin of ppy.SDL3-CS is probably a development version
- class: question
- opened: 2026-11-05
- due: 2027-02-03
- extended: no
- refs: `docs/adr/0061-android-platform.md` item 5, `docs/adr/0017-first-party-vulkan-layer.md` item 4, TASK-0193
The native library of `ppy.SDL3-CS` 2026.1002.1 holds the string "SDL-3.5.0-ea7a2da". SDL gives an odd minor number
to a development version, so 3.5.0 is probably not a release; nobody verified that from SDL. The binding of today holds
SDL 3.2.10, a release. ADR-0061 pins 2026.1002.1, because it is the version that the check of 2026-11-05 built for
Android.
Exit: R14c pins a version of `ppy.SDL3-CS` whose SDL is a release, or the owner accepts the development version and
this entry moves to the accepted compromises.
Progress 2026-11-06: TASK-0195 read the native SDL of five versions of `ppy.SDL3-CS` from 2025.1205.0 to 2026.1002.1:
SDL-3.3.3-8e64411, then SDL-3.5.0 with four commits. Each one is a snapshot of the main branch of SDL, and none is a
release, so the first exit is not open; the decision is the owner's. R14c keeps 2026.1002.1.
Accepted 2026-11-09 · TASK-0317 · the owner answered "accept the snapshot"
The project keeps `ppy.SDL3-CS` 2026.1002.1 with its snapshot of SDL 3.5.0. No version of the binding holds a release of
SDL (TASK-0195), and the pin builds and runs on Windows, Linux, macOS and Android in each run of the pipeline. A later
change of the pin is a change of ADR-0061 item 5.

### R-0022 · Three Vulkan defects block the first render on Linux and on macOS
- class: debt
- opened: 2026-09-25
- due: 2027-03-24
- extended: no
- refs: `Client.Vulkan/GraphicsDevice.cs:377-379`, `Client.Vulkan/Swapchain.cs:174`, `e4ded768:docs/reviews/2026-09-23-codebase-review.md` findings V1, V2 and V3
V1: the host treats `VK_SUBOPTIMAL_KHR` as a failure and gives a semaphore back to the pool while its
signal is pending. V2: the special extent value `0xFFFFFFFF` passes the size check, and the fallback
reads the window size in logical units. V3: the instance and the device set no portability flag, so
a current loader on macOS does not list MoltenVK. The host only clears the screen today, therefore no
defect shows now.
Exit: each defect is corrected, with the check that the review gives for it, before the first render
phase that runs on Linux or on macOS.
Progress 2026-11-09: TASK-0319 found V1 fixed (a SUBOPTIMAL result is not a failure, and the semaphore goes back to the
pool on a failure only, `Presenter.cs`), fixed the rest of V2 (the swapchain takes the special extent only for
0xFFFFFFFF, and then the size of the window in pixels) and added the correction of V3 (the portability enumeration of the
instance and the portability subset of the device, when the loader and the device give them). The check of V3 is a job on
macOS that makes an instance and a device through MoltenVK; no runner of the pipeline has it, so V3 is not proved.
Accepted 2026-11-10 · TASK-0331 · the owner answered Q3 A of the codebase reviews of 2026-11-09: V1 and V2 are fixed, and
V3 is corrected in the code and is proved only when a window first runs on macOS. No runner of the pipeline makes a Vulkan
device on macOS, and a job with MoltenVK costs more than the check is worth before a phase runs there.

### R-0030 · The Vulkan layer continues with a null device and gives unpinned memory to Vulkan
- class: debt
- opened: 2026-09-30
- due: 2027-03-29
- extended: no
- refs: `Client.Vulkan/GraphicsDevice.cs:149-170`, `Client.Vulkan/GraphicsDevice.cs:636-639`, `e4ded768:docs/reviews/2026-09-30-codebase-review.md` findings V5, V6 and V7, R-0022
When no device is suitable, the host calls Vulkan with a null handle, and the process stops in native
code with no message (V5). Byte arrays and pointers from a `fixed` block go to Vulkan with no pin
(V6). Six smaller findings are in V7. The host only clears the screen on one computer today, therefore
no run shows a failure.
Exit: each finding is corrected before the first render phase that runs on a second computer. This is
the condition of R-0022 too.
Progress 2026-10-16: TASK-0076 corrected V5 and V6 in the split of the device. With no suitable device the
core throws with a message, and a device that presents must have the swapchain extension; each name
goes to Vulkan from native memory. The findings of V7 stay.
Progress 2026-11-09: TASK-0319 fixed parts 1 to 5 of V7: one queue family that draws and presents comes first, and two
families share the images of the swapchain; the surface format needs the colour space of sRGB; the desktop disposes its
window and ends SDL; the resets of a fence and of a command pool check their results; the time step of the desktop and of
the phone comes from the monotonic clock. Part 6 stays: `Scene` and `Entity` of `Client.Core` give `IList`, which a
second thread could change while the render loop reads it; only the render loop writes them today.
Accepted 2026-11-10 · TASK-0331 · the owner answered Q4 A of the codebase reviews of 2026-11-09: part 6 of V7 stays, because
only the render loop writes `Scene` and `Entity` of `Client.Core`. V5, V6 and parts 1 to 5 of V7 are fixed.

---

## Closed

The cleanings of TASK-0653 and TASK-1218 deleted the closed entries. `git show e4ded768:docs/register.md` and
`git show c22b41cf:docs/register.md` give them.

### R-0503 · A joint through a third body can hide an overlap of a function
Closed 2026-12-26 (Resolve): TASK-1668.
An open joint counts through each chain of joints between the two bodies, and also when the other body has no joint (ADR-0311).

### R-0502 · A lid that is open makes the state of the project « Refusé »
Closed 2026-12-26 (Resolve): TASK-0686.
A function between the two sides of an open joint is « Pas vérifié » (ADR-0311). A fault at the start of the joint stays refused.
### R-0301 · The buttons of the card of a proposal can move under the finger
Closed 2026-12-26 (Resolve): TASK-1656.
On a computer, the card grows upwards from its bottom edge, with the details open or closed. A long warning can scroll.
The test checks all three buttons on the same proposal at 1440 × 900 and 384 × 823.

### R-0500 · Eighteen files of the engine ask if a body is a mesh file by the text of its kind
Closed 2026-12-26 (Resolve): TASK-1651.
`Design.Core/ExactSolid.cs` answers if a body has an exact solid, and `ExactSolidGateTests` refuses another comparison with the kind.

### R-0108 · A Union that holds an independent copy cannot rebuild when its other part changes
Closed 2026-12-26 (Resolve): TASK-1653.
The commit b546fbb1 of 2026-12-25 (ADR-0609, item 7) corrected the rebuild. `MakeIndependentTests` now holds a Union, a Cut and a common part.

### R-0106 · A body with about 550 steps in one chain can stop the program
Closed 2026-12-26 (Resolve): TASK-1653.
`Design.Core/Features/DeepWalk.cs` continues each walk over the steps of a body on a new stack after 32 steps, so there is no list and no refusal.
`LongChainTests` holds a chain of 3000 moves with a new size, and the walks of the log with 12000. The rebuild had the same fault.

