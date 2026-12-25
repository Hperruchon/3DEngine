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
| R-0300 to R-0499 | S | R-0300 |
| R-0500 to R-0699 | B2 | R-0500 |
| R-0700 to R-0899 | S2 | R-0702 |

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

### R-0106 · A body with about 550 steps in one chain can stop the program
- class: debt
- opened: 2026-12-24
- due: 2027-06-22
- extended: no
- refs: `Design.Core/Features/KernelProjection.cs` (the method `Solid`), TASK-0647
The exact solid of a body comes from a method that calls itself one time for each step of the body. An agent measured about 3 KB of
the stack for each step on 2026-12-24, so about 550 steps fill it, and .NET then stops the program. No design has so many steps in
one body now. The measurement was not repeated.
Exit: the walk uses a list in place of calls, or the engine refuses the step with a message before the limit.

### R-0107 · A square bar in a round hole along another axis than X gets no answer from the check of the order
- class: debt
- opened: 2026-12-24
- due: 2027-06-22
- extended: no
- refs: `Design.Core/Queries/PrismPassage.cs` (the method `PrismOf`), TASK-0647
A box is a prism along each of its three axes, and `PrismOf` always takes the first one, X. When the box goes in a round hole
along Z, the quick rule does not apply, and the slow method can pass its limit of work. The answer is then `E-CHECK-WORK-LIMIT`: the
app says that it does not know. It never says "good" when this is false. An agent saw it with a bar of 3 mm × 3 mm × 6 mm.
Exit: the rule tries each axis of a box, and the bar in the hole gets its answer.

### R-0108 · A Union that holds an independent copy cannot rebuild when its other part changes
- class: debt
- opened: 2026-12-24
- due: 2027-06-22
- extended: no
- refs: `Design.Core/Features/Regeneration.cs` (the method `Evaluate`), ADR-0265, TASK-0647
`MakeIndependent` gives an instance its own shape. When this body is a part of a Union and the other part changes, the rebuild does
not know the step. The triangles stay as before, and the body gets a fault that names the step. The result is not silent.
Exit: the rebuild knows the step, and the triangles agree with the exact solid.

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

### R-0110 · The STEP file of a hole beside an edge can be wrong
- class: debt
- opened: 2026-12-25
- due: 2027-06-23
- extended: no
- refs: `Design.Core/Export/StepRings.cs` (`Part`), TASK-0666, ADR-0304 items 4 and 7
The first half of this entry, the check of the screws that read an outward round as a hole, is corrected by TASK-0667 (ADR-0305 item 3.3).
The true circle of a hole goes past its facets by 0.0012 of the radius, and more at a shallow groove. When an edge or the slope of a chamfer is
nearer than that, two sides of a plane face cross in the STEP file, and nothing says it. `RoundEdges` refuses this case beside its cut, but a file can hold a chamfer there,
and a hole can come after the cut.
Exit: the STEP export keeps the facets of a hole whose circle
crosses another edge, with a test of a chamfer beside a hole.

### R-0111 · The check of a screw passes a countersunk head in a hole with no countersink
- class: risk
- opened: 2026-12-25
- due: 2027-01-24
- extended: no
- refs: `Design.Core/Queries/CheckScrewsQueryHandler.cs` (`Check`), TASK-0667, ADR-0256 item 5, ADR-0305
The head of a countersunk screw is under the seat, and the check reads only the diameter of the hole. In a plain hole the true head stands out by
2.48 mm for the planted fault 4-C of `docs/design/objects.md`, and the check answers "pass". This word is false. A test of ADR-0256 holds it, so row B1.5 did not change it.
Exit: a countersunk head whose cone meets material is refused or undecided, and the fault 4-C has its word.

### R-0500 · Eighteen files of the engine ask if a body is a mesh file by the text of its kind
- class: debt
- opened: 2026-12-25
- due: 2027-06-23
- extended: no
- refs: `Design.Core/Commands/ImportStlCommandHandler.cs` (`MeshKind`), TASK-1203, ADR-0602
Eighteen files of `Design.Core` name `ImportStlCommandHandler.MeshKind`, and most compare the kind of a body with it. The question is about a body with
no exact solid, and not about a step. A second step that makes such a body must change each of these files, and no test names a forgotten one.
Exit: one member of the engine answers if a body has an exact solid, and a gate refuses another comparison with the kind.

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

### R-0702 · Two joints that hit their stops in turn often get no number
- class: debt
- opened: 2026-12-25
- due: 2027-06-23
- extended: no
- refs: `Design.Mechanics/Motion/MotionStep.cs` (`MostCuts`), `docs/design/sheets/pieces-reliees.md` (sections 3.8 and 8.1), TASK-1624
Two linked joints that hit their stops in turn hit more and more weakly, without an end. A step has at most 8 cuts, so the motion gets "pas vérifié". The word is safe,
but 8 of 100 random machines got it. With 200 cuts, the 8 machines settled and agreed with MuJoCo. Two of them needed a smaller step.
Exit: a step can end such hits with a rule that the outside judge confirms, or the row S3.6 says to the person why there is no number.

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

### R-0114 · The direction of a round step changes the word of a pressed pin
- class: debt
- opened: 2026-12-25
- due: 2027-06-23
- extended: no
- refs: `Design.Core/Queries/CheckFitsQueryHandler.cs`, `Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs`, `Design.Tests/Objects/Cases/hinge-box.json`, TASK-1213, row B5.8
The good hinge box is made two times, with the round steps drawn along -x and along +x. The solids are the same. Along -x, `CheckFits` says that the
pin in the base is "not verified, hold not calculated". Along +x, the same pair gets one more line: "refused, overlap", 0.83 mm3 at one end. The thinnest wall
of the lid also becomes "undecided". So a good object can be refused, and no bad object becomes good. The cause is not known. The good file draws along -x.
Exit: the two files give the same words, with a test that turns the round steps.

### R-0300 · A copy can lose its exact solid with no fault
- class: debt
- opened: 2026-12-25
- due: 2027-06-23
- extended: no
- refs: `Design.Core/Commands/InstanceFollow.cs`, `Design.Core/Commands/AddInstanceCommandHandler.cs`, TASK-0807
A copy that a person made from another copy reads that copy. When that other copy becomes independent or leaves, the owned kernel says "the source is gone",
and the copy has no fault, so the window says "correct". The checks refuse or say "undecided", so no answer is false. A review saw 12 such bodies in
700 random projects on 2026-12-25. The finding E281 of the review of 2026-12-25 is in the same place.
Exit: the copy reads the live end of the chain of its source, or it has a fault that says why.

### R-0115 · A joint on a face of a later step can lose this face with no word
- class: debt
- opened: 2026-12-25
- due: 2027-06-23
- extended: no
- refs: `Design.Core/Commands/FaceReaders.cs`, `Design.Core/Commands/SetRepeatCommandHandler.cs`, TASK-1219, ADR-0606 item 11, ADR-0609
A change of a step refuses to take out a face that a joint, a screw, a fit or a requirement names. It compares the faces of this step only. A later step
runs again, and it can then lose a face too. An example is a plate with two rows of ribs and a joint on the last rib of the second row. A change of the first
row can take this rib away. The command is applied, the joint has no face, and no message says it. `SetBoxSize`, `SetChamfer`, `SetRound`
and `RemoveFeature` have the same fault.
Exit: each command that starts a rebuild names the joint, the screw, the fit or the requirement that lost its face, with a test for a later step.

### R-0116 · A view draws the circle of a hole for one copy of a part only
- class: debt
- opened: 2026-12-25
- due: 2027-06-23
- extended: no
- refs: `Design.Core/Drawing/ViewEdges.cs`, TASK-1227
A view keeps one curve for each face name. A part and its copy have the same face names. The top view of a plate with a hole and of its
copy draws the two outlines, but the circle of one hole only. The fault is older than the mirror, and a plain copy has it too.
Exit: the view keeps one curve for each body and each face name, with a test on a part and its copy.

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
