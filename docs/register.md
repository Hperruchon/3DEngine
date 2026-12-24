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
   was 20 until 2026-09-21. See the closed entry R-0016.
5. A temporary thing must have an entry. These words in tracked source or documentation must have a
   register identifier, for example `R-0007`: `TODO`, `FIXME`, `HACK`, `XXX`, `DRAFT`, `interim`,
   `temporary`, `for now`, `bootstrap`. The gate fails if an identifier is absent. This rule finds
   the compromise that becomes permanent.
6. Do not close an entry to make the gate pass. Use one of the four exits above. Deletion of an
   entry destroys the register.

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
- refs: `Engine.Core/Features/KernelProjection.cs` (the method `Solid`), TASK-0647
The exact solid of a body comes from a method that calls itself one time for each step of the body. An agent measured about 3 KB of
the stack for each step on 2026-12-24, so about 550 steps fill it, and .NET then stops the program. No design has so many steps in
one body now. The measurement was not repeated.
Exit: the walk uses a list in place of calls, or the engine refuses the step with a message before the limit.

### R-0107 · A square bar in a round hole along another axis than X gets no answer from the check of the order
- class: debt
- opened: 2026-12-24
- due: 2027-06-22
- extended: no
- refs: `Engine.Core/Queries/PrismPassage.cs` (the method `PrismOf`), TASK-0647
A box is a prism along each of its three axes, and `PrismOf` always takes the first one, X. When the box goes in a round hole
along Z, the quick rule does not apply, and the slow method can pass its limit of work. The answer is then `E-CHECK-WORK-LIMIT`: the
app says that it does not know. It never says "good" when this is false. An agent saw it with a bar of 3 mm × 3 mm × 6 mm.
Exit: the rule tries each axis of a box, and the bar in the hole gets its answer.

### R-0108 · A Union that holds an independent copy cannot rebuild when its other part changes
- class: debt
- opened: 2026-12-24
- due: 2027-06-22
- extended: no
- refs: `Engine.Core/Features/Regeneration.cs` (the method `Evaluate`), ADR-0265, TASK-0647
`MakeIndependent` gives an instance its own shape. When this body is a part of a Union and the other part changes, the rebuild does
not know the step. The triangles stay as before, and the body gets a fault that names the step. The result is not silent.
Exit: the rebuild knows the step, and the triangles agree with the exact solid.

## Accepted compromises

These are conditions that the project keeps permanently and by decision. They do not age.

### R-0095 · A pose check of mesh bodies holds the Document for about 40 s for each pose
- class: risk
- opened: 2026-12-06
- due: 2027-01-05
- extended: no
- refs: `docs/adr/0215-the-pair-check-of-a-sequence-of-poses.md` ("Bad" and "Next"), `Engine.Core/Queries/CheckPosesQueryHandler.cs`,
  `Engine.Core/DocumentSession.cs` (`Query`), TASK-0524, row R37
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
(ADR-0216). The owner accepts the cost, or a task changes the count (`docs/roadmap.md`, "Waiting for the owner"; TASK-0523).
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
  and 9, `docs/proposals/2026-11-15-assembly-and-agent-design.md` section 4,
  `docs/proposals/2026-11-15-plan-k10-the-first-assembly-row.md` section 3, TASK-0394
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
`docs/proposals/2026-11-21-the-bookcase-case-of-k10.md` gives the table and the numbers. The support of the lamp waits for
its sizes from the owner (K10b), and the ADR of P11.0 is not written, so the entry stays open.
Progress 2026-11-25: the owner answered Q1 A and Q2 A (TASK-0464). P11.0 decides a model of placements: each body keeps its
shape in its own frame, and a move changes only a stored placement, so the numbers do not grow. The owner gives the sizes of
the support of the lamp, and K10b builds it. The entry stays open until the ADR of P11.0 and the sizes.
Progress 2026-11-25: the owner chose stand-in sizes until a measure, and K10b (TASK-0466) builds the case with them
(`docs/proposals/2026-11-25-the-lamp-support-case-of-k10.md`). The entry stays open until the owner gives the measured sizes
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
(`docs/proposals/2026-11-25-the-lamp-support-case-of-k10.md`) are the sizes of the lamp case, and no measure of the real
support comes. ADR-0191 decided the model of a move on 2026-11-28, so no part of this entry stays open.

### R-0008 · The CLI argument parser is a placeholder
- class: interim
- opened: 2026-05-11
- due: 2027-05-11
- extended: no
- refs: `Engine.Cli/ArgParser.cs:3-5`
The parser reads `--param k=v` pairs. The file says that the wire-format task replaces it with
JSON input.
Exit: JSON input dispatch exists. Or: accept the parser permanently.
Accepted 2026-09-22 - TASK-0025, v0.26
The project keeps the parser. The convention `--param k=v` is normal for a command line. ADR-0016
gave type coercion and validation to `ParameterBinder`, therefore the parser splits text and makes
no decision about a value. JSON input on the command line would copy the HTTP surface and give
nothing that the HTTP surface does not give. The comment in `Engine.Cli/ArgParser.cs` no longer
says that a later task replaces the file.

### R-0038 · A commit that names the workflow file exactly can change the job that judges it
- class: risk
- opened: 2026-10-11
- due: 2026-11-10
- extended: no
- refs: `.github/workflows/ci.yml`, `docs/reviews/2026-10-11-codebase-review.md` findings T28 and T38, TASK-0063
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
- refs: `3DEngine.ImageTests/VulkanImageFactAttribute.cs`, ADR-0025 item 4, TASK-0076, R-0022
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
- refs: `3DEngine.Vulkan/GraphicsDevice.cs:377-379`, `3DEngine.Vulkan/Swapchain.cs:174`, `docs/reviews/2026-09-23-codebase-review.md` findings V1, V2 and V3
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
- refs: `3DEngine.Vulkan/GraphicsDevice.cs:149-170`, `3DEngine.Vulkan/GraphicsDevice.cs:636-639`, `docs/reviews/2026-09-30-codebase-review.md` findings V5, V6 and V7, R-0022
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
the phone comes from the monotonic clock. Part 6 stays: `Scene` and `Entity` of `3DEngine.Core` give `IList`, which a
second thread could change while the render loop reads it; only the render loop writes them today.
Accepted 2026-11-10 · TASK-0331 · the owner answered Q4 A of the codebase reviews of 2026-11-09: part 6 of V7 stays, because
only the render loop writes `Scene` and `Entity` of `3DEngine.Core`. V5, V6 and parts 1 to 5 of V7 are fixed.

---

## Closed

### R-0105 · A message of the app, comments of the code and four lines of the roadmap still follow the old charter
- class: debt
- opened: 2026-12-23
- due: 2027-06-21
- extended: no
- refs: `Engine.Api.Http/EngineSurface.cs:229-230`, `Engine.Api.Http.Server/Program.cs:9`, `Engine.Core/Export/StepExport.cs:93`,
  `Engine.Tests/Http/HostGuardTests.cs:18`, `3DEngine.Tests/IntentParityTests.cs:5`, `3DEngine.ImageTests/DesktopUiTests.cs:111`,
  `3DEngine.ImageTests/BodyActionsTests.cs:73`, `scripts/first-demonstration.js:1`, `docs/roadmap.md` (P22b, K22, "Waiting for the
  owner"), ADR-0288, TASK-0638
The refusal of an address other than localhost sends the person to the section "Target consumers" of `docs/CHARTER.md`, which does
not exist now. The comments name other old sections or numbers. In the roadmap, the row P22b, its line in the list "Next", the
words "After R24" of K22 and the run of MuJoCo still follow the old plan. No code of the app changes before the end of the plan.
Exit: the message names a section that exists, each comment names the new place, and the roadmap agrees with the new plan.
Closed 2026-12-24 · resolved · TASK-0644. The message names `docs/limits.md`, section "The rules of construction", each comment names
its new place, and the roadmap has the rows of the new plan.

### R-0056 · The phone opens and saves no project file
- class: question
- opened: 2026-11-09
- due: 2027-02-07
- extended: no
- refs: `docs/adr/0102-a-project-in-any-folder.md` item 9, `3DEngine.App/PhoneFiles.cs`, TASK-0316, TASK-0317
Since P9g the desktop opens and saves a project in each folder, but the phone has no document folder: `PhoneFiles`
refuses each save and each open, and the home screen of the phone shows "Import STL..." only. The document picker of
Android gives a content address, not a path. The owner put the phone out of the scope of P9g (Q4 A, 2026-11-08).
Exit: a phase gives the phone a project file through the document picker, or the owner accepts a phone with no project
file and moves this entry to the accepted compromises.
Progress 2026-11-26: the owner answered "give the phone project files" (TASK-0472). Row R34 does the exit.
Progress 2026-12-04: the owner answered Q1 A to Q4 A of the proposal of R34, and ADR-0205 records the model: a private
working file whose origin is the content address (TASK-0508). The entry closes when the owner runs step 13 of the test sheet.
Progress 2026-12-21: the run of step 17 on the S23 Ultra passed (Save as, Save, the write at the pause and in the
background, and Open project). ADR-0205 items 9 to 11 come from the run.
Closed 2026-12-21 · fixed · TASK-0508

### R-0100 · A tap of computer use on Reject of the arc of a proposal opens no list of reasons
- class: question
- opened: 2026-12-17
- due: 2027-03-17
- extended: no
- refs: `3DEngine.App/Ui/DesktopUi.Proposal.cs` (the tap of Reject and Accept), TASK-0561
In the run of R45 of 2026-12-17 the clicks of computer use on the Reject circle did nothing, many times and at two sizes of the
window. The clicks on Accept, on the buttons of the panel and on the rows worked. One tap of the mouse of the owner opened the
list. The cause is not known. A session that tests the window with computer use cannot reject a proposal.
Exit: a task finds the cause and makes the tap work for both, or the owner accepts it.
Closed 2026-12-21 · not reproduced · TASK-0636. On v0.619 computer use opened, closed and opened the reasons with three taps on
Reject, and "Wrong value" rejected; the code of the tap had no change since the run. The owner accepted the close.

### R-0053 · A query result and a command output give a number with no unit
- class: question
- opened: 2026-11-05
- due: 2027-02-03
- extended: no
- refs: `docs/adr/0060-unit-kind-in-the-command-schema.md` item 7, `docs/adr/0013-command-query-schema-declaration.md` item 2, TASK-0186
Since TASK-0186 each number parameter of a command declares its unit kind, but `Outputs` of a command and `Result`
of a query declare none. `CalibrateImage` gives `scale` and `GetBoundingBox` gives six lengths with no stated
meaning, so a client that shows them still holds the meaning in its own code. `GetFaces` gives an array, and the
areas inside it need the nested schema that ADR-0013 defers.
Exit: an ADR gives the units of results and outputs, with the nested schema or without it, or the owner accepts that a
client holds them.
Progress 2026-11-09: the owner chose the first exit: an ADR gives the units of results and outputs (TASK-0317). It changes
the public shape of `Engine.Contracts`, so a task of its own writes that ADR with the change.
Closed 2026-12-20 · fixed · TASK-0635. ADR-0287: each number of an output or a result declares its unit, and a gate holds it; a
number inside an object or an array waits for the nested schema.

### R-0103 · A move of a sketch point changes a body that MakeIndependent froze
- class: debt
- opened: 2026-12-18
- due: 2027-03-18
- extended: no
- refs: `Engine.Core/Features/KernelProjection.cs` (FrozenSolid), TASK-0581, ADR-0265
The owned kernel builds a body that `MakeIndependent` made from the steps before the step, but it reads the points of a sketch
and the frames of the datums as they are now. A `MoveSketchPoint` on the sketch of an extruded source after the step changes
the solid of the kernel of the frozen body, and the backend keeps the old shape under its geometry key.
Exit: the kernel reads the sketch and the datums of the state before the step, or the command refuses such an edit.
Closed 2026-12-20 · fixed · TASK-0634. ADR-0286: the bus records the sketches and the frames of the datums at the step, and the
owned kernel builds the frozen body from them.

### R-0027 · Six findings of the first codebase review have no task
- class: debt
- opened: 2026-09-30
- due: 2027-03-29
- extended: no
- refs: `docs/reviews/2026-09-23-codebase-review.md` findings E5, E6, V4, T2, C1 and P1, `docs/reviews/2026-09-30-codebase-review.md` finding E12
No task and no register entry named these findings until the second review. E5 is one line, and the
new finding E12 must be corrected with it: the binder refuses a whole number for a number field, so
the correction of E5 alone makes each HTTP request with a whole value fail. The open part of T2 is the
absent test for a backend that throws through the command bus.
Exit: each finding has a task, or it is corrected, or the owner accepts it and gives the reason.
Progress 2026-10-04: the third codebase review finds one part of C1 corrected: `Engine.Api.Http/Program.cs`
no longer cites the removed clamp. E5, E6, E12, V4, the open part of T2 and the other parts of C1
stay. P1 costs more, because the snapshot now also holds the session.
Progress 2026-10-06: TASK-0036 corrected the comment of `Engine.Api.Http/EngineHost.cs` that cited the
removed clamp, which is the last comment part of C1 (also listed in E24 of R-0033). The empty markers
and the flags that nothing reads stay.
Progress 2026-11-09: TASK-0319 fixed the Vulkan parts of V4: the log line of the instance gives the version of the
loader, the fallback to the old layers of LunarG and Google is gone, and `ISceneLoader` and `SampleSceneFactory`, which
nothing called, are gone. The other parts of V4 were fixed before (the exit code of a failed start, the results of Vulkan).
Progress 2026-11-09: TASK-0321 fixed E5 and E12 (a whole JSON number stays a long, an integer field gets the exact value
above 2^53, and a number field takes a long or an int) and the open part of T2 (`CommandBusBackendFailureTests`: a backend
that throws gives `E-GEOM-NATIVE-OP`, and the log, the bodies and the backend do not change). Open: E6 (a) the style of a
date and time, (b) the queue of the bus, (c) an unknown command outside the bus, (d) five event kinds that no code emits,
which ADR-0005 defines, so their removal is a contract change, (e) the command line that builds an empty Document; C1, the
two empty interfaces in `Engine.Contracts`; P1, the snapshot under the lock of the broadcaster.
Progress 2026-11-10: the owner answered Q2 B of the codebase reviews of 2026-11-09 (TASK-0331): the five event kinds of E6
(d) stay in ADR-0005 and in `/schema/events` as planned kinds, so E6 (d) is no longer open. E6 (a), (b), (c) and (e), C1
and P1 stay.
Progress 2026-11-28: TASK-0483 (P0.197) fixed E6 (a): a `"datetime"` value binds as UTC, a value with an offset gives its
instant in UTC and a value with no offset is UTC (ADR-0013, History). E6 (b), (c) and (e), C1 and P1 stay.
Progress 2026-11-30: TASK-0506 (P0.205) records two answers of the owner. E6 (b): "Change the ADR"; ADR-0006 sections 4 and 5
now give no `Cancellable` flag and no bounded queue, with the reason (ADR-0006, History); the part on the cache of section 7
was not checked. E6 (c) and (e): "Work on a file"; row P0.206 makes `apply` and `query` of the command line read and save a
document file through the bus. E6 (b) in the part of the cache, (c) and (e), C1 and P1 stay.
Progress 2026-12-01: TASK-0507 (P0.206, ADR-0204) fixed E6 (c) and (e): `apply` and `query` take `--file`, so a query finds
the bodies of the file and a second command builds on the first, and an unknown command name goes through the bus of the
command line and of `POST /commands`, with a `Seq` and the event `command.rejected`. E6 (b) in the part of the cache, C1 and
P1 stay.
Progress 2026-12-20: TASK-0613 checked the part of the cache of E6 (b): the code agrees with section 7 of ADR-0006 except
its words "applied command IDs", and section 7 now gives the true window. E6 is fixed. C1 and P1 stay.
Progress 2026-12-20: the owner took A for C1 and P1 (TASK-0624): `IBRepOps` and `IFeatureIdMap` leave `Engine.Contracts` with an
ADR; the pause of the snapshot is measured on a large scene first, and it leaves the lock only if it is long.
Progress 2026-12-20: TASK-0629 (P0.261, ADR-0282) fixed C1: `IBRepOps` and `IFeatureIdMap` are gone, and a test refuses an
empty public interface in `Engine.Contracts`. P1 stays.
Progress 2026-12-20: TASK-0631 (P0.263) measured P1 in a Release build: the snapshot of 5,000 bodies takes a median of 0.9 ms
(1,000 bodies: 0.29 ms; 100 bodies: 0.04 ms), and the first call, with the compile at run time, 10 ms. The pause is short, so
the snapshot stays under the lock of the broadcaster.
Closed 2026-12-20 · accepted · TASK-0631. E5, E6, E12, V4, T2 and C1 are fixed; P1 is measured and accepted.

### R-0089 · The order of assembly refuses one round pin in its hole by the limit of its sweeps
- class: question
- opened: 2026-12-04
- due: 2027-03-04
- extended: no
- refs: `Engine.Core/Queries/ExactSweep.cs` (`SweepLimit`), `Engine.Core/Queries/CheckAssemblyOrderQueryHandler.cs`, ADR-0200 item 5,
  ADR-0206 item 7, TASK-0493, finding E262 of the codebase review of 2026-11-29
Finding E262: one round pin in its hole of the command `Hole` needs 5,458,464 tests of the sweeps of `CheckAssemblyOrder`, 55
times the limit of 100,000, so the order of a part with a pin is refused with `E-CHECK-WORK-LIMIT`. Row K24 (ADR-0206) changed the
count of the pair check and not the count of the sweeps, which counts features and not tests of a tree.
Exit: a task measures the sweeps on the joined tiles and sets their limit, and the order of the pin of the test of E262 is given,
or the owner accepts the refusal.
Progress 2026-12-20: the owner took A (TASK-0624): a rule for a coaxial cylinder in a hole comes before the tests of the features.
Closed 2026-12-20 · fixed · TASK-0630. ADR-0283 decides a convex prism in a passage before the sweeps; the pin of radius 2.5 of E262
gets an order, and the pin of radius 3, whose facets go past the facets of the hole, stops at 0.

### R-0033 · Seven findings of the third codebase review in the engine and the hosts have no task
- class: debt
- opened: 2026-10-04
- due: 2027-04-02
- extended: no
- refs: `docs/reviews/2026-10-04-codebase-review.md` findings E18 to E24, TASK-0038
A sink that throws leaves a gap in the sequence, and nothing sends a reset (E18). A reference to the
Document or to the sink can leave the session (E19). A call back into the session blocks every client
(E20). A handler that fails after it changed the backend leaves an orphan solid (E21). A cancellation
from a handler is cached (E22). The bind guard reads one source of addresses (E23). E24 holds nine
small findings. E20 and E23 must be corrected before TASK-0038 ships, because the desktop host then
serves the surface while a person has a document open.
Exit: each finding has a task, or it is corrected, or the owner accepts it and gives the reason.
Progress 2026-10-04: the owner answered question Q4 of the review: a sink must not throw, by
contract, and a test holds each sink to it. That is the correction of E18. TASK-0047 records it.
Progress 2026-10-08: the fourth codebase review finds each of E18 to E23 open, and E24 open in seven
parts of nine (TASK-0035 and TASK-0036 corrected two). The order of the owner of 2026-10-08 puts the
corrections of E20 and E23 in the next task, before TASK-0037.
Progress 2026-10-08: TASK-0051 corrected E20 (a call back into the session throws at once) and E23
(the HTTP host checks each source of an address before the start and the bound addresses after it).
TASK-0038 now depends on TASK-0051. E18, E19, E21, E22 and seven parts of E24 stay.
Progress 2026-10-31: TASK-0140 corrects E18 by the answer Q4: `IEventSink` states that a sink must not throw, and
`Engine.Tests/EventSinkContractTests.cs` finds each sink of the engine and of the surface and tests it.
Progress 2026-11-09: TASK-0321 fixed E22 (only a cancellation of the caller is Cancelled, and a cancelled result is not
cached; a replay and an open treat another cancellation exception of a handler as a divergence and a failed open) and E24
parts 3, 4, 5, 6, 7 and 9 (the comments of the cache give 1,024 results; the heartbeat starts after the handshake; a client
that leaves before its frame ends quietly; the bind guard accepts only localhost, 127.0.0.1 and [::1], as the Host filter;
the Host filter reads the options of the container; the close code 1007 and the true order of the locks). Open: E19 in part
(the read of a session gives the live Document and the sink), E21 (an orphan solid; `IGeometryBackend` has no release, a
contract change), E24 part 2 (one bus for each Document) and part 8, which TASK-0044 accepted.
Progress 2026-12-20: the owner took A for E21 and E19 (TASK-0615, the codebase review of 2026-12-20): `IGeometryBackend`
gets a release, with an ADR, and a read of the session gets a read-only view of the Document, each in a task of its own.
Progress 2026-12-20: TASK-0617 (P0.249, ADR-0277) fixed E21: `IGeometryBackend.Release`, and the bus frees each solid of a
command that does not commit. Open: E19 in part, E24 part 2.
Progress 2026-12-20: TASK-0619 (P0.251, ADR-0279) fixed E19: a read of the session gets a view of the Document that the
end of the section closes, and the events with no `Append`. Open: E24 part 2.
Progress 2026-12-20: the owner took A for E24 part 2 (TASK-0624): the session owns its bus, and the static table goes.
Progress 2026-12-20: TASK-0628 (P0.260, ADR-0281) fixed E24 part 2: the Document holds its bus, the static table is gone, and only
the engine makes a bus.
Closed 2026-12-20 · fixed · TASK-0628. Each finding is corrected, or accepted (E24 part 8, TASK-0044).

### R-0104 · Step 9 of the test sheet of the phone expects a new document after a close from the recent apps
- class: question
- opened: 2026-12-20
- due: 2027-01-20
- extended: no
- refs: `docs/android-test-sheet.md` (step 9), ADR-0219 item 2, TASK-0622
On the S23 Ultra a close from the list of recent apps destroys the activity and keeps the process, so the next start takes the
same document. The sheet expects an empty scene. The owner must say if a close from the recent apps keeps the part or ends it.
Exit: the owner chooses, and the sheet or the program agrees with the choice.
Closed 2026-12-20 · answered · TASK-0624. The owner took A (answer 13): a close from the recent apps keeps the part, and step 9
of the test sheet says so.

### R-0036 · Fifteen findings of the fourth codebase review in the engine and the hosts have no task
- class: debt
- opened: 2026-10-08
- due: 2027-04-06
- extended: no
- refs: `docs/reviews/2026-10-08-codebase-review.md` findings E25 to E39, TASK-0019
A replayed Document can never get a command bus, so a load path cannot continue live (E25). After a
divergence the backend keeps its bodies, and a handler exception escapes the replay raw (E27, E28).
The version can go back through a cast of the log (E26). E29 to E39 are smaller defects in the replay,
the queries, `/schema/backend`, the exit codes and the backend selection.
Exit: each finding has a task, or it is corrected, or the owner accepts it and gives the reason.
Progress 2026-10-17: TASK-0067 corrected the open part of E36: each failure of the start of a host has a
documented exit code (5 for each failure other than codes 1 to 4), and no failure of the start crashes.
Progress 2026-10-31: TASK-0135 corrects E26 (the log is a read-only view), E29 (a cancelled replay throws
`OperationCanceledException`) and E32 (a query of a body that the backend does not hold gives `E-GEOM-NATIVE-OP`).
Progress 2026-10-31: TASK-0136 corrects E28 (an exception of a handler in a replay is a `ReplayDivergenceException`)
and E30 (the backend of a replay is required). E27 stays: its refusal needs a member of `IGeometryBackend` that tells
if the backend holds a body, which is a change of `Engine.Contracts` and needs the owner and an ADR.
Progress 2026-10-31: TASK-0137 corrects E37 (with no library, a misspelled name gives its own error) and E31 (the
comments of a repeated identifier, and the ".." of the message of a divergence). E25 stays: its correction needs a
decision on the handover of the bus of a replay, and an open of a document file is the load path today.
Progress 2026-10-31: TASK-0138 corrects E38 (the reason of a library that does not load gives a missing file or a
platform with no payload).
Progress 2026-10-31: TASK-0139 corrects E35 (ADR-0008 §9 lists `/schema/backend`, a gate holds the routes equal to
the list, and the endpoint gives the identity of the backend).
Progress 2026-10-31: TASK-0140 corrects E18 of R-0033, the only cause of E33; the next review judges E33 again.
Progress 2026-10-31: the owner accepts E25 and E27 (questions Q1 A and Q2 A of the codebase review of 2026-10-31 (b),
by the standing answer of 2026-10-31; TASK-0142 records it). E25: no production code replays a log, and the open of
a document file is the load path that continues live. E27: its refusal needs a change of `Engine.Contracts`, and
only a test or a script replays a log. E34 and E39 stay.
Progress 2026-11-09: a check found E33 fixed by TASK-0140 (a sink must not throw, and each sink is tested), as the codebase
review of 2026-10-31 (b) said. Open: E34 (the version of the backend is a constant, and the C API of Manifold gives no
version) and E39 (the hosts choose the backend in three places).
Progress 2026-11-30: the owner answered "One shared function" for E39 (TASK-0506, P0.205): row P0.206 gives the choice of
the backend of the command line, of the server and of the desktop one function in `Engine.Geometry.Manifold`. E34 and E39
stay until P0.206.
Progress 2026-12-01: TASK-0507 (P0.206, ADR-0204 item 6) fixed E39: `BackendChoice` in `Engine.Geometry.Manifold` is the one
choice of the backend of the command line, the server, the desktop and the phone (the finding named two copies; the
desktop and the phone held two more), and a test refuses a probe of the library outside that project. E34 stays.
Progress 2026-12-20: the owner accepted E34 (answer 10 A, TASK-0624): the Manifold C API gives no version, so `/schema/backend`
gives the pinned version.
Closed 2026-12-20 · accepted · TASK-0624. Each of the fifteen findings is fixed or accepted by the owner (E34).

### R-0028 · Nine new findings in the engine and the hosts have no task
- class: debt
- opened: 2026-09-30
- due: 2027-03-29
- extended: no
- refs: `docs/reviews/2026-09-30-codebase-review.md` findings E7, E9, E10, E11, E13, E14, E15, E16 and E17, TASK-0034, TASK-0038
A replay discards each result (E7). A subscriber that connects during a commit can lose an event or
receive it two times (E9). A second bus starts the sequence again (E10). A value that is not finite
enters the log (E11). A failed query returns a box of zeros (E13). The Manifold wrapper frees a caller
buffer with the C++ `delete` (E14). The host has no bind rule, no Origin check and no Host check
(E15). The request envelope ignores an unknown member (E16). TASK-0034 closes E9 and E10 when it adds
the tests that the review gives. E15 must be corrected before TASK-0038 ships, because the desktop
host then serves the surface while a person has a document open.
Exit: each finding has a task, or it is corrected, or the owner accepts it and gives the reason.
Progress 2026-09-30: TASK-0044 corrected E15. The host refuses an address that is not a loopback
address, a foreign Origin gets 403, and a foreign Host gets 400. The other findings stay.
Progress 2026-10-01: TASK-0034 corrected E9 and E10, and their tests pass. The first live `seq` after
a reset equals the snapshot version plus one, a second bus on one Document is refused, and the bus
refuses to move the version back. `Document.AdvanceVersion` still accepts a lower value, because
`Engine.Contracts` was outside that task; TASK-0035 modifies the file. E7, E11, E13, E14, E16 and
E17 stay.
Progress 2026-10-04: the third codebase review confirms E9 fixed and E10 fixed in part. Two parts
of E17 are corrected: the close status, which `docs/diagnostics.md` now gives as 1007, and the
subscriber that the handshake leaves, which a `finally` now disposes. E7, E11, E13, E14, E16 and
eleven parts of E17 stay.
Progress 2026-10-05: TASK-0035 corrected E7 (a replay stops at a divergence and names it), closed E10
(the version is the count of the log, and no code can set it), and corrected the replay part of E17 (a
replay applies each entry with no cache). E11, E13, E14, E16 and ten parts of E17 stay.
Progress 2026-11-09: a check found E11, E14 and E16 fixed by TASK-0115. TASK-0321 fixed the rest of E16 (a subscribe frame
with an unknown member closes with 1007 and `E-API-WS-INVALID-SUBSCRIBE`) and four parts of E17: HTTP 415 gives the error
envelope with `E-API-BAD-REQUEST`, a negative cursor gets a reset, and the command line writes UTF-8. Open: E13 in part
(`QueryResult<T>` of `Engine.Contracts` gives a struct of zeros on a failure; the hosts ask for `object`), and E17 parts
1 and 2 (they need new diagnostic codes), 3 (the text of a JSON exception and an unknown charset), 5 (the pump stops before
the close frame), 6 (no time limit on the subscribe frame) and 9 (a flag read as a command name).
Progress 2026-11-28: TASK-0481 (P0.195) fixed E17 parts 3, 5, 6 and 9: a refused body of `/commands`, `/queries` and
`/proposals` gives the place of the fault and no internal type, and an unknown charset gets HTTP 415; the pump sends the close
frame before it cancels, so a lagged client of Kestrel reads 1008 and `subscriber.lagged` (a run of the old order gave a broken
connection); a subscribe frame that does not come in 10 seconds gets 1007 and `E-API-WS-INVALID-SUBSCRIBE` (ADR-0005 section
5); an option in the place of a name is a usage error. Open: E13 in part, and E17 parts 1 and 2.
Progress 2026-11-28: TASK-0485 (P0.199) fixed the part of E17 where `QueryBus` gave `E-QRY-UNKNOWN` for a result of another
type than the caller asks for: the new code `E-QRY-RESULT-TYPE` holds that case. Open: E13 in part, and the part of E17 where
an exception of a handler, other than a cancellation, leaves the command bus; a rejection in its place changes the commit of
the bus (ADR-0006), so it needs the owner.
Progress 2026-11-30: the owner answered "Accept, keep it loud" for the last part of E17 (TASK-0506, P0.205): an exception
of a handler leaves the bus before the commit, so the Document stays correct, and a crash is a defect to correct (ADR-0006,
section 1 and History). Open: E13 in part.
Progress 2026-12-20: the owner took A for E13 (TASK-0615, the codebase review of 2026-12-20): `QueryResult` gives no
value when it has an error, with an ADR, in a task of its own.
Progress 2026-12-20 (TASK-0618, ADR-0278): `QueryResult<T>` takes a reference type only, so a failed query gives null and a
read of `Result` with no check does not compile. E13 is fixed.
Closed 2026-12-20 · fixed · TASK-0618. Each of the nine findings is fixed or accepted by the owner (E17, TASK-0506).

### R-0097 · The fixes of the phone in rows R46 to R48 have no run on the S23 Ultra
- class: question
- opened: 2026-12-06
- due: 2027-01-05
- extended: no
- refs: `docs/android-test-sheet.md` (steps 8, 13 and 14), `docs/adr/0219-the-phone-keeps-its-document.md`, TASK-0528
The job of the emulator proves the picker, the Home key and a destroy of the activity of row R46 at each run. The keyboard
of Android takes each Back key on the emulator (B4), so a start with CLEAR_TASK destroys the activity there, and no run tested
Back. The emulator runs Vulkan in software, and the S23 Ultra can give another order of the events of Android. Rows R47
and R48 change the size of the controls and the name of "Home", which only the owner can judge on the phone. The phone was
not on the cable during the session of R46 to R48.
Exit: the owner runs steps 8, 13 and 14 of the test sheet, and the steps of R47 and R48, on the S23 Ultra, and a task records
the result; or the owner accepts the proof of the emulator.
Progress 2026-12-06: R46 (v0.512), R47 (v0.515) and R48 (v0.516) are on `main`. The job of the emulator also proves a
destroy in the background, and gives the scale 2.625 and a window of 411 by 858 units. "Start" and the home view have no
run on a device; their tests run on the computer.
Progress 2026-12-19: the owner ran steps 8, 13 and 14 on the S23 Ultra with the APK of v0.594, and each one kept its
document. In step 13 Android destroyed the activity at the open of the picker, and after Back the home screen of "Start" had
no "Back to the document". TASK-0611 corrects it, and the owner saw the way back with the corrected APK. Steps 15 and 16
(rows R47 and R48) stay.
Closed 2026-12-19 · fixed · TASK-0612. The owner ran steps 15 and 16 on the S23 Ultra, and both passed: the controls
have their size and sharp letters, each tap hits its tool or key, and "Home" of the views frames the box. With TASK-0611,
steps 8, 13 and 14 passed too.

### R-0090 · No run of the phone gave the hash of the current probe
- class: risk
- opened: 2026-12-04
- due: 2027-01-03
- extended: no
- refs: `docs/CHARTER.md` (anti-objective 16), `docs/android-test-sheet.md` (step 10), ADR-0208 item 3, TASK-0512, finding C2
  of the council of 2026-12-04, finding V29 of the codebase review of 2026-11-29
Anti-objective 16 names android-arm64 as a platform that a person proves with the reference phone. Since the probe changed
last, no run on the phone gave its hash (V29). So no proof of android-arm64 holds for the current probe.
Exit: the owner runs step 10 on the S23 Ultra, and the ledger records the date and the hash. Or the owner accepts the gap.
Progress 2026-12-10: TASK-0540 (P11c1, ADR-0228 item 7) adds a step to the probe, so step 10 gives the new hash
`48d8591e…`. G11 A put the run after P11c1, so the run can start now.
Progress 2026-12-13: TASK-0543 (P11c2, v0.527) changed the probe again, so step 10 gives `3a9275e9…`. TASK-0548 (the codebase
review of 2026-12-13) found the old hash here and adds this line.
Closed 2026-12-19 · fixed · TASK-0610. The session installed the APK of v0.593 on the S23 Ultra (SM-S918B, Android 17)
and ran step 10: the line "3DEngine: determinism 3a9275e9f3e22cd82145ed5fdd19f41a38c07d7478e63aedf53a5bfb12de963d", the hash
of the three desktop runners and of the emulator in run 50515212909.

### R-0102 · The word "goes" on a removed body covers the summary of the proposal
- class: question
- opened: 2026-12-17
- due: 2027-03-17
- extended: no
- refs: ADR-0243, ADR-0246, TASK-0563
In the run of example 4 of R45 on v0.546 (1280 x 720 window), the word "goes" over the amber target "Fond" covered a part of
the first line of the summary of the agent ("Remove F… the selected panel"). The result of the run does not change.
Exit: a task moves the word or the summary so that neither covers the other, or the owner accepts it.
Closed 2026-12-18 · fixed · TASK-0576 · ADR-0260. The word moves up past each text and control of the proposal that it meets,
with a window test at two sizes.

### R-0101 · `GetJoints` gives "tight" for a joint whose body is removed
- class: question
- opened: 2026-12-17
- due: 2027-03-17
- extended: no
- refs: ADR-0246, TASK-0561
After the accept of RemoveBody of "Fond" in the run of R45 of 2026-12-17, `GetJoints` gave the two joints of "Fond" with
`"state": "tight"`, and their `parentBodyId` named the removed body. The window lists the same joints under "Unresolved". An
agent that reads only `GetJoints` sees two tight joints.
Exit: a task decides the state of such a joint in `GetJoints` with an ADR, or the owner accepts it.
Closed 2026-12-18 · decided · TASK-0575 · ADR-0259. `GetJoints` gets the field `unresolved` with each joint whose parent or
child is not a live body; the record keeps its state, and the guide of the agent names the field.

### R-0087 · The PDF and the DXF file of a sheet give no dimension line
- class: debt
- opened: 2026-11-29
- due: 2027-05-28
- extended: no
- refs: `Engine.Core/Export/PdfExport.cs`, `Engine.Core/Export/DxfExport.cs`, `Engine.Core/Drawing/DimensionLines.cs` (`Strokes`), ADR-0203 item 7, TASK-0504
Since R22d the SVG draws the extension lines, the dimension line and the arrows of each dimension whose length is true, and puts
its text beside the line. The PDF and the DXF file still write the text only, centred at the place of the dimension, so the three
files of one sheet do not show the same drawing.
Exit: a task writes `DimensionLines.Strokes` and `DimensionLines.TextPlace` in the PDF and the DXF file with a test, or the owner
accepts the difference.
Closed 2026-12-18 · fixed · TASK-0574 · ADR-0258. The PDF and the DXF file write `DimensionLines.Strokes` and put the text at
`DimensionLines.TextPlace`, with a test of each file.

### R-0099 · The review of a fork names no target, so "Remove this" on the fork shows no amber target
- class: question
- opened: 2026-12-17
- due: 2027-03-17
- extended: no
- refs: `docs/guides/agent-loop.md` section 13, `docs/guides/r45-the-shelf-with-the-agent.md` example 4, ADR-0243, ADR-0247, TASK-0561
The guide tells an agent to work on its fork and to ask for a review with `POST /fork/review`, whose body has a summary only.
In the run of R45 of 2026-12-17 the agent proposed RemoveBody of the selected "Fond" from its fork; the request with `targets`
gave E-API-BAD-REQUEST, so the window drew no amber target. Step 3 of example 4 asks for that target. The window test of
example 4 uses `POST /proposals` with targets, not the fork, so it passes.
Exit: the owner chooses: the review of a fork takes `targets` (a change of the surface with an ADR), or the guide tells an
agent to send a question with targets before the review, or the run sheet drops the amber target. R45 waits for the answer.
Closed 2026-12-17 · decided · TASK-0562 · ADR-0248. The owner chose "Fork review targets" on 2026-12-17: `POST /fork/review`
takes `targets` with the form and the checks of the targets of a proposal, and the guide gives the case "remove this".

### R-0098 · The joined pairs of the SIXpack are overlaps from crossings, and P11e makes such an overlap a fault
- class: risk
- opened: 2026-12-08
- due: 2027-01-07
- extended: no
- refs: `docs/adr/0225-one-tolerance-for-the-checks-of-an-assembly.md` ("Context", item 3), ADR-0210 item 2, ADR-0213 item 6,
  TASK-0537, rows K33 and P11e
At each pose of the walk of the SIXpack, 22 pairs that a joint joins are meshes whose triangles cross, so the check gives
`Overlapping` with the basis `Crossings`. At pose 0 their exact intersections have a mean thickness from 2.6e-8 mm to 0.0056 mm,
below the global length value of 0.01 mm, but the crossings give no thickness. The owner kept the rule of K27 on 2026-12-08,
because the exact intersection of one such pair took up to 37 s. Row P11e makes an overlap of a joint pair a fault, so the
walk of the SIXpack would then report 22 faults at each pose.
Exit: P11e decides a joint pair of meshes whose triangles cross before it makes such an overlap a fault, or the owner
accepts the faults.
Progress 2026-12-13: TASK-0548 (the codebase review of 2026-12-13, finding T216) moves this entry from the section
"Accepted compromises", where it had no line "Accepted", to the section "Open".
Closed 2026-12-14 · resolved · TASK-0552 · ADR-0239. The owner chose "No fault, marked" on 2026-12-14: a joint pair whose
class comes from the crossings of a mesh keeps `Overlapping` and `Crossings`, with no fault, because the crossings give no
thickness. Each other overlap of a joint pair is a fault, so the walk of the SIXpack does not report the 22 joined pairs.

### R-0083 · A joint keeps the connector frames of its AddJoint, and a joint of a consumed body places nothing
- class: debt
- opened: 2026-11-28
- due: 2027-05-27
- extended: no
- refs: `Engine.Core/Commands/JointResults.cs` (`Connector`), `Engine.Core/Commands/JointTree.cs` (`Below`), ADR-0193 items 2 and 6, TASK-0479
`AddJoint` reads the frame of each connector one time. A later change of the shape of the parent or of the child, for example a
new distance of an extrude, does not move the child, and the next command of the joint uses the old frame. A `Rotate`, a
`Translate` or a boolean consumes its body and makes a new body with no joint, so the joint of the consumed body stays in the
Document and places nothing, and the new body has no joint.
Exit: an ADR decides how a joint follows a change of the shape of its bodies and a body that a command consumes, and a task
implements it with a test, or the owner accepts the two cases.
Progress 2026-12-10: K32 (TASK-0539, ADR-0227) makes each joint follow the end of the chain of consumers of its two
bodies and read its connectors again after a change of their shapes, with the shelf of the row as a test. Closed.
Closed 2026-12-10 · resolved · TASK-0539 · ADR-0227. TASK-0552 adds this line, which the gate of finding T216 needs; the
entry had its exit in the line above only.

### R-0093 · The class of a joined contact at a turned pose depends on the rounding
- class: risk
- opened: 2026-12-05
- due: 2027-01-04
- extended: no
- refs: `docs/guides/agent-loop.md` (section 9, "A sequence of poses"), ADR-0185 item 10, ADR-0193 item 3, TASK-0519, row R37
Two bodies that a joint joins touch at their connectors. In the pose sequence of K28, after a turn of the joints, the preview
gave such a pair the class `Overlapping` with a volume of 1.6e-13 mm³, `Apart` with a gap of 2.2e-15 mm, or `Touching`, from
the rounding of the placements. The pair has `fault` false, so an agent that reads `fault` is correct, but the list of
changed pairs of a preview holds this noise, and an agent that reads the class is wrong.
Exit: R37 shows if the noise hides a fault of the SIXpack, and a task gives the check a tolerance for a joined contact, or the
owner accepts the noise.
Progress 2026-12-06: R37 (TASK-0525) found no fault of the SIXpack in its walk. The planning session proposes row K33, one
tolerance from the global length value for the class of a contact, as the task of the exit. On 2026-12-06 the owner
confirmed it: "Yes, K33 closes it". Row K33 closes this entry (TASK-0523).

Closed 2026-12-08 · resolved · TASK-0537 · ADR-0225. A gap of at most 0.01 mm and an overlap whose mean thickness is at most
0.01 mm are `Touching`, so the rounding of the placements no longer decides the class of a joined contact. The test of the
pose sequence asserts that no joined pair changes its state at its 20 poses. The joined pairs of the SIXpack are meshes whose
triangles cross, not noise of a turn: R-0098 holds them.

### R-0059 · The unit of the size of the window on the phone is not known
- class: question
- opened: 2026-11-10
- due: 2027-02-08
- extended: no
- refs: `3DEngine.Vulkan/Window.cs` (Extent), `docs/adr/0113-the-layout-at-each-phone-size-and-small-window.md` item 7,
  TASK-0336
The layout of ADR-0113 holds at sizes in the units of `SDL_GetWindowSize`. At its default resolution the S23 Ultra gives
1080 by 2316 if that size is in pixels, or about 384 by 824 if it is in points that do not depend on the density. In
pixels, a control of 44 pixels is about 2 millimetres high on that screen, and the test sizes do not include 1080 by 2316.
This session did not read the value on the phone or on the emulator; the numbers come from general knowledge.
Exit: a run on the S23 Ultra or on the emulator records the size that the window gives, and ADR-0113 adds that size to its
list, with a scale of the user interface if the size is in pixels.
Progress 2026-11-26: the owner asked how to install the app for this run (TASK-0472). The app writes no size of its window
to the log, so row R35 adds it first.
Progress 2026-12-03: TASK-0505 (R35) wrote the size to the log. On the S23 Ultra of the owner `SDL_GetWindowSize` gives 1440 by
3088, the same as the pixels, with a scale of the display of 3.75; the emulator gives 1080 by 2253 at 2.625. The units are
pixels, and ADR-0113 item 7 records the values. A control of 44 pixels is about 2.6 mm high on that phone. The scale of the user
interface of the exit is not done, so this entry stays open for it.
Progress 2026-12-06: the review of the phone (`docs/proposals/2026-12-06-owner-review-phone.md`, B3) shows the cost. A control of 44 pixels is about 2.2 mm
high at about 500 pixels per inch; the line of 2026-12-03 gave 2.6 mm in error. The home panel is about 420 by 170 pixels on a screen of 1440 by 3088. The setting "For touch" was on and does not
change it (TASK-0523). The owner answered "All A for Q1-Q6": row R47 is the task of the exit.
Progress 2026-12-06: TASK-0531 (R47, ADR-0221) gives the window of the phone the scale of the display, so its units are dp
(384 by 823 on the S23 Ultra), and adds those sizes to the layout tests of a phone. The entry closes when R47 merges.

Closed 2026-12-06 · resolved · TASK-0531 · ADR-0221. The window of the phone takes the scale of the display, so its
units are dp, and each target of a phone is at least 48 dp. Run 47718714854 on the emulator gave the scale 2.625 and the size 411
by 858 units. The owner checks the size of the controls on the S23 Ultra (R-0097).

### R-0096 · On the phone the app stayed black after a return from the background
- class: risk
- opened: 2026-12-06
- due: 2027-01-05
- extended: no
- refs: `docs/proposals/2026-12-06-owner-review-phone.md` (B1), `3DEngine.Android/PhoneHost.cs` (`AfterLostSurface`, `WaitForForeground`),
  `docs/adr/0073-the-phone-cuts-and-keeps-its-document.md`, row R14e3, TASK-0523
On the S23 Ultra at `main` `91027fcf` (v0.509), the Android picker of "Import STL..." and the Home button of the phone each
left the app black at the return (two of two tries), and only a force stop ended it, so the document was not seen again. The
log gives "the surface of the window is lost, so the engine ends as in the background" just after `onResume()`, and then no
line "in the foreground again", which row R14e3 (v0.212) promised; a probable cause, not tested, is in the review, section 6.
Exit: a task makes the phone keep its document through the background and the picker, with a test that proves it, or the
owner accepts the loss.
Progress 2026-12-06: the owner answered "All A for Q1-Q6" of the review of the phone. Row R46 is the task of the exit, first in
the section "Order" (TASK-0523).

Closed 2026-12-06 · resolved · TASK-0528 · ADR-0219. The next engine starts when the window has a surface again and no
background event is open, and not at a foreground event that SDL can drop. Run 47709728245 drew document 1 on the emulator
after the picker and after the Home key; the injection of the old wait (run 47706943608) failed after the picker. The owner
repeats the cases on the S23 Ultra (R-0097).

### R-0088 · On the phone, four new starts of the activity ended with "failed to create window"
- class: risk
- opened: 2026-12-03
- due: 2027-01-02
- extended: no
- refs: `3DEngine.Android/PhoneHost.cs` (Run, the constructor of Window), `docs/adr/0079-the-activity-may-start-again.md`,
  TASK-0505
In the first run of R35 on the S23 Ultra (2026-12-03, 23:47), the owner sent `am start` with the extra "measure" two times. The
surface of the first session was lost at 23:47:50 and its activity was destroyed. Then four creates of the activity in 5 s each
started a session that ended at once with "SDL: failed to create window: Android activity has been destroyed", and each activity
was destroyed. A new process then started and worked. The cause is not known: the log does not show what the person did, and no
second run did it again.
Exit: a run gives the steps that cause it and a task corrects the start of the session, or the owner accepts it.
Progress 2026-12-06: the review of the phone (`docs/proposals/2026-12-06-owner-review-phone.md`, B2) gives steps that give the same message. Press
Back in a part document, so that Android destroys the activity and the process stays; each later start from the launcher then
gives "SDL: failed to create window: Android activity has been destroyed" (20:38:42 and 20:38:58, process 17717). Only a
force stop gives a working start. The same cause as the case of 2026-12-03 is probable, but nobody tested it. A task must
still correct the start (TASK-0523). The owner answered "All A for Q1-Q6": row R46 is that task.

Closed 2026-12-06 · resolved · TASK-0528 · ADR-0219. SDL marks its events as destroyed at the destroy of the activity, and
only `SDL_Quit` clears the mark, so each session now ends SDL after its window. A session that ends at the destroy keeps its
document for the next session of the process. In run 47709728245 a start with CLEAR_TASK destroyed the activity on the
emulator, and the new activity drew document 1 in the same process; the injection with no `SDL_Quit` (run 47709731610)
failed there. The keyboard took each Back key on the emulator (B4), so Back on the S23 Ultra stays with R-0097.

### R-0094 · The answers on the interaction of the person and the agent wait for a record
- class: question
- opened: 2026-12-05
- due: 2027-01-04
- extended: no
- refs: `docs/proposals/2026-12-05-the-interaction-of-the-person-and-the-agent.md` (Q1 to Q5),
  `docs/proposals/2026-12-05-research-ai-interaction.md`, row P17b (branch `constraints-record`), ADR-0092, TASK-0521
An agent can still change the Document of a person with `POST /commands`, and the person can answer a proposal only with
Accept or Reject. The owner took A for Q1 to Q4 on 2026-12-05. A second check (section 6 of the proposal) corrects Q3 A and
Q4 A and asks Q5, the unit of review for a long task (row P27); the owner took Q5 A on 2026-12-06. The due date is 30 days
and not 90, because P17b comes before R37 in the order of ADR-0212 item 11 of `constraints-record`.
Exit: a task records the answers Q1 to Q5 and the corrections of section 6 in an ADR and the
roadmap. Or the owner rejects the model,
and the entry closes with that reason.

Closed 2026-12-06 · resolved · TASK-0522 · ADR-0214. The owner took A for Q1 to Q4 on 2026-12-05 and A for Q5 on
2026-12-06. ADR-0214 records the answers and the corrections of the second check, and the roadmap has the rows P26, R43 and
P27. The new text of P17b waits for the merge of `constraints-record`.

### R-0091 · The measure of the robot parts asks four questions
- class: question
- opened: 2026-12-04
- due: 2027-03-04
- extended: no
- refs: `docs/proposals/2026-12-04-the-measure-of-the-robot-parts.md` (section 5), `Engine.Tests/Assembly/RobotPartsProbeTests.cs`,
  ADR-0206 items 3 and 4, ADR-0207 items 2 and 5, TASK-0514
The measure of P0.209 found four points. 5 of the 17 Spiderbot files are refused as open because of triangles of zero area
(Q1). The message of `E-MESH-UNSUPPORTED` then says "do not close a solid" (Q2). The Spiderbot body is above the count of pieces
(Q3). A test of an overlap of two meshes takes from 0.39 to 1.69 ms, not 30 to 80 µs, so one SIXpack check is refused after
83.4 s (Q4).
Exit: the owner answers Q1 to Q4, and a task records the answers in the roadmap and, where an answer needs one, in an ADR.
Closed 2026-12-05 · resolved · TASK-0516. The owner answered Q1 A to Q4 A on 2026-12-05. Q1: the owner gives a new export of
the Spiderbot files later. Q2: row P0.213 corrects the message of `E-MESH-UNSUPPORTED` for a triangle with no plane, after K27.
Q3: the limit of 40,000 pieces does not change now. Q4: no new row; K27 gives the class of a mesh pair from the crossings of
the triangles (ADR-0210), and one check of the 7 SIXpack files gives a class for each pair with 143,903 tests in 3.3 s to 5.5 s.

### R-0079 · The layout test skips a tool of the ring under a panel as a control that the panel scrolls out of view
- class: debt
- opened: 2026-11-26
- due: 2027-05-25
- extended: no
- refs: `3DEngine.ImageTests/ResponsiveLayoutTests.cs` (`Faults`, `Scrolled`), ADR-0113 item 1, ADR-0163 item 4, TASK-0469
`Faults` skips each item in the columns of a panel and below it, a tool of the ring too, and it reads the middle of an item, not
its target. With no skip for a tool of the ring, the state Proposal fails at 360 by 560 to 512 by 560 and at 360 by 640: Hide,
Focus and Dimensions are under the rows (16, 280, 344, 368 at 360 by 560). Until TASK-0469 the skip also hid "Show hidden" on the
status line at 640 by 360. At 844 by 390 the target of "Show hidden" of a ring of five or six meets the status line
(483, 326, 828, 374) by about 17 pixels, and its middle does not.
Exit: a task makes `Faults` check each tool of the ring by its target with no skip, and corrects each fault or records it in an
ADR, or the owner accepts these cases.
Progress 2026-11-30: the owner answered "Fix it" (TASK-0506, P0.205). Row P0.207 does the exit: `Faults` checks each tool
of the ring by its target with no skip, and each fault is corrected or recorded in an ADR.
Closed 2026-12-04 · resolved · TASK-0510. The owner answered "Fix it" on 2026-11-30. `Faults` checks each tool of the ring by its
target with no skip. The new check found nine cases, and each one is corrected: the rows while a proposal waits on a portrait
display (ADR-0131 item 1), the ring of the part and a window below its centre, the ring of a body that turns away from the
windows (ADR-0113 item 5), the open images beside the ring (ADR-0172 item 4), and the width of the window of the row of a cut.

### R-0061 · The cost of the edge lines on the phone is not measured
- class: question
- opened: 2026-11-10
- due: 2027-02-08
- extended: no
- refs: `docs/adr/0109-the-edges-of-the-body.md` item 5, `3DEngine.Vulkan/EdgeLines.cs`, TASK-0333
ADR-0109 measured the edge lines on the computer of the owner only: no change of the frame time at 1440 by 900, and about
0.5 s to find the edges of a mesh of one million triangles at the upload. The phone draws the same lines and finds the same
edges on a slower processor. This session did not run the APK with the lines.
Exit: a run on the S23 Ultra or on the emulator records the frame time and the time of the upload of a large mesh, and
ADR-0109 adds them, with a lower limit of edges if they are too slow.
Progress 2026-11-26: the owner asked how to install the app for this run (TASK-0472). The app writes no size of its window
and no time of a frame to the log, so row R35 adds them first; the same run then gives the values of R-0059 and of this entry.
Closed 2026-12-03 · resolved · TASK-0505. A run on the S23 Ultra of the owner with the extra "measure" (step 12 of the test
sheet of the phone): a box and a cylinder with the box selected draw in a median of 1.3 ms (95th percentile 4.9 ms); an
octahedron of 297,992 triangles goes up in 109 ms, the search of its 2316 edges takes 949 ms on the thread pool, and the frames
with its lines take a median of 1.6 ms (95th percentile 4.0 ms). ADR-0109 item 5 records the values. The phone is fast enough,
so the limit of edges stays.

### R-0077 · A failed start of the renderer of the images leaks the objects that it made before the failure
- class: debt
- opened: 2026-11-24
- due: 2027-05-23
- extended: no
- refs: `3DEngine.Vulkan/ImageRenderer.cs` (the constructor), `docs/reviews/2026-11-23-codebase-review.md` (V234), TASK-0461
Finding V234 named `GroundPipeline`, `EdgePipeline` and `ImageRenderer`. TASK-0461 corrected the first two, whose start makes two
modules, a layout and a pipeline. The start of `ImageRenderer` also makes a layout of descriptor sets, a pool, a sampler and a
vertex buffer before its modules, so one failure leaks several objects; the correction is not the same small form. A start
fails only when the device fails, at the start of the window, and the process then stops.
Exit: a task makes each object of the start of `ImageRenderer` free on a failure, with a test that fails the start at each
object as `PipelineStartTests` does, or the owner accepts the leak at a failed start.
Progress 2026-11-27: finding V236 of the codebase review of 2026-11-25 named three more starts (TASK-0473). `RenderPipeline`
and `OverlayRenderer` now have the form of TASK-0461, with `PipelineStartTests`. `UiRenderer` makes a set layout, a pool and a
sampler before its modules, as `ImageRenderer` does, so this entry also holds it: the exit covers `ImageRenderer` and
`UiRenderer`.
Closed 2026-11-28 · resolved · TASK-0480 (P0.194). The starts of `ImageRenderer` and `UiRenderer` free each object at a
failure, in the form of TASK-0461. `A_Failed_Start_Of_A_Renderer_Of_The_Images_Or_Of_The_Interface_Frees_Each_Object_That_It_Made`
fails each start at each object, and gives 27 and 16 messages of the validation layer when the start frees nothing.

### R-0082 · A fork still pushes the kept solids of its source out of the cache of 64
- class: debt
- opened: 2026-11-28
- due: 2027-05-27
- extended: no
- refs: `Engine.Core/Features/KernelProjection.cs` (`Kept`, `KeptOrder`, `OfRecord`, `EndFork`),
  `docs/reviews/2026-11-25-codebase-review.md` (E243), TASK-0473
The kept solids of `OfRecord` have the key `(document.DocumentId, record.GeometryKey)` in one queue of `CacheSize` 64. Each fork
and each base of a preview adds its solids under its own identity, so they push out the solids of the first Document, and
`EndFork` does not remove them. P0.187 gave the kept booleans a store for each fork (E239); the kept solids keep the old form.
Only the cost changes: the next read of the first Document builds its solids again. No result changes. The owner chose on
2026-11-27 to land TASK-0473 with this finding in the register.
Exit: a task makes a fork read a solid of its source by its key, as `Boolean` does, and keep its own solids in a store that
`EndFork` removes, with the probe of E243 as a test (`IsKept(main, key)` stays true after one `DocumentFork`), or the owner
accepts the cost.
Closed 2026-11-28 · resolved · TASK-0480 (P0.194). A fork reads the kept solids of its source by their keys and keeps its own
solids in a store that `EndFork` removes. `A_Fork_Pushes_Out_No_Kept_Solid_Of_Its_Source` fails when the fork puts its solids in
the store of the Documents.

### R-0080 · The snapshot of the events and `CheckInterference` give the bodies in the order of a .NET `Dictionary`
- class: risk
- opened: 2026-11-26
- due: 2026-12-26
- extended: no
- refs: `docs/adr/0189-the-lists-of-the-sheets-and-of-the-bodies.md` (Context, Next), ADR-0012 section 6, ADR-0182 item 2,
  TASK-0471
`Document.Bodies` and `Document.Sheets` are the values of a .NET `Dictionary`. After a command removes a record, the next record
takes the free place, so the snapshot of `/events` and `CheckInterference` with no `bodyIds` give an order that a person or an
agent cannot predict from the log. The order is the same on each replay of one log with one runtime; a new version of .NET can
change it. Nothing of that order goes into the log. `GetSheets` and `GetBodies` (ADR-0189) give the log order.
Exit: a task gives the snapshot and `CheckInterference` the log order of ADR-0189 item 3, with its own ADR, or the owner
accepts the order of the collection.
Progress 2026-11-26: the owner answered "task fixes" (TASK-0472). Row K25 does the exit.
Closed 2026-11-28 · resolved · ADR-0192, TASK-0478 (K25). `LogOrder.Bodies` gives the live bodies in the order of the log, and
the snapshot of `/events`, `CheckInterference` with no `bodyIds` and `GetBodies` take it.
`A_Body_In_The_Free_Place_Of_A_Consumed_One_Comes_In_The_Order_Of_The_Log` fails when the snapshot or the check takes the order
of the collection.

### R-0081 · The mark of the reversal of a failed group in the log gives the field `GroupId` a new meaning on an `Undo`
- class: question
- opened: 2026-11-27
- due: 2027-02-25
- extended: no
- refs: `Engine.Contracts/Command.cs` (`GroupId`), `Engine.Core/DocumentSession.cs` (`ReverseGroup`), `Engine.Core/CommandBus.cs`
  (`Move`), ADR-0188 items 1 and 4, `docs/reviews/2026-11-25-codebase-review.md` (E242), TASK-0468, TASK-0473
The owner answered Q2 A of the review of 2026-11-25: the reversal of a failed group puts nothing on the redo list, and the log
marks it, so that each walker of the log agrees. Each walker sees an `Undo` after the steps of a group, also when the person
undoes an accept that applied, so a mark is necessary. The smallest mark is the group of the proposal on the `Undo` of the
reversal. That gives the field `GroupId` of `Engine.Contracts` a new meaning, which ADR-0188 item 4 refuses today, and a
version of the app before the change refuses such an entry at an open, so it cannot open a file of a later version.
`CLAUDE.md` ("Stop and ask") and the scope of TASK-0468 ask the owner before a new meaning of a field of `Engine.Contracts`.
Exit: the owner accepts the mark and its cost, or names another mark; TASK-0473 does it with an ADR in the same commit.
Closed 2026-11-27 · decided · ADR-0190, TASK-0473. The owner answered "All A" on 2026-11-27: the `Undo` of the reversal has the
group of the proposal, and an older app cannot open a file that holds one. The bus takes such an `Undo` from the session and
from the log only, and each walker of the log puts nothing on its redo list for it. `A_Redo_After_A_Failed_Group_Applies_Nothing`
fails when the reversal goes to the redo list.

### R-0078 · `A_Commit_That_Does_Not_Change_The_Result_Runs_One_Fork_And_Applies` can see the proposal still open
- class: risk
- opened: 2026-11-25
- due: 2026-12-25
- extended: no
- refs: `Engine.Tests/Http/ProposalAcceptTests.cs:183`, ADR-0188 item 6, TASK-0463, TASK-0465, TASK-0466
Run 45574730547 of `8fe3fe0f` (the close of R32a, which changed only its task file) failed on Ubuntu: the accept after a
NoOp commit gave the state "open", not "accepted" (line 195). The same commit passed on Windows and macOS, and the run of
the commit before it passed on each system. A preview that the commit starts can race the fork of the accept. A red run of
`main` stops each merge until a person runs it again.
Exit: a task finds the race and makes the test give the same answer in each run, or the owner accepts the risk.
Progress 2026-11-26: the owner answered Q3 A of the codebase review of 2026-11-25 (TASK-0469): keep the rule of ADR-0188 "Bad"
that an accept which names the preview before the last one applies nothing. P0.189 (TASK-0468) makes the test hold the fork, and
this entry closes then.
Closed 2026-11-27 · resolved · TASK-0468, v0.456. The test holds the fork of the version of the `NoOp` until the accept is
applying, so the accept reads the preview that the person saw as the kept preview, and the fork of the version 2 ends only
then. The order of the worker and the accept is now the order of the test, in each run. A release of the fork before the
accept reads it gives the state "open" in each run, as ADR-0188 "Bad" says (Q3 A of the owner).

### R-0075 · The HTTP surface has no query that lists the sheets, and none that gives the live bodies with their names
- class: question
- opened: 2026-11-21
- due: 2027-02-19
- extended: no
- refs: `docs/guides/agent-loop.md` section 12, `docs/CURRENT-STATE.md` entry v0.422,
  `docs/reviews/2026-11-21-c-codebase-review.md` (T190), TASK-0439, TASK-0449
Row P17 (TASK-0439) found two gaps when it wrote the guide for an agent. No query and no field of the snapshot gives the sheets
of the Document, so an agent learns a sheet only from the event `sheet.created` while it listens. No query gives the live bodies
with their names: the snapshot of `/events` gives them, and `GetFeatures` gives the identifiers with no name. Each new query is a
new shape of `Engine.Contracts`, so it needs an ADR and the owner.
Exit: the owner says whether to add the two queries; a task adds them with an ADR and the examples of the guide, or the owner
accepts the snapshot and `sheet.created` as the only sources.
Progress 2026-11-25: the owner answered Q5 A (TASK-0464): add the two queries. Row P21 does the exit, with an ADR and the
examples of the guide.
Closed 2026-11-26 · resolved · TASK-0471, v0.454. The query `GetSheets` gives each live sheet with its identifier, its name, its
paper, its orientation, its projection and the identifier of each view, and the query `GetBodies` gives each live body with
the fields of `GetBodyInfo`, each list in the order of the log (ADR-0189). Section 12 of the guide shows the two queries, and
its test sends them to a host. No file of `Engine.Contracts` changes: the shape that this entry called a new shape of
`Engine.Contracts` is a shape of the public surface, and the results are records of `Engine.Core/Queries`.

### R-0076 · On a landscape phone of 640 by 360 the first segment of a ring of six goes under the windows of the top left
- class: question
- opened: 2026-11-21
- due: 2027-02-19
- extended: no
- refs: `3DEngine.App/Ui/DesktopUi.Ring.cs` (`Layout`), `3DEngine.ImageTests/ResponsiveLayoutTests.cs` (state `SixSegments`),
  ADR-0113 item 5, ADR-0119 item 2, ADR-0184 "Bad", `docs/reviews/2026-11-21-c-codebase-review.md` (T189), TASK-0449
TASK-0449 added the ring of the part with six segments (New, Sketch, Bodies, Section, Images and Show hidden) to the layout test,
as finding T189 asks. At 640 by 360 pixels the inner radius is at its floor of 100, each segment keeps 46 pixels at that
radius (ADR-0119 item 2), so six segments span more than `RingSpan`, the span of four, and "New" goes under the windows of the top left (the test
measured its label at (352, 60, 397, 86) under the window (16, 56, 376, 114)). Each other size of the test holds the six
segments. The test leaves out only that fault of that size, with this identifier.
Exit: the owner says which rule gives way at 640 by 360 (the floor of the inner radius, the width of a segment, the place of the
ring, or the windows of the top left), and a task removes the exception from `ResponsiveLayoutTests`.
Progress 2026-11-25: the owner answered Q4 A (TASK-0464): the ring moves away from the windows of the top left, and each
segment keeps its 46 pixels. Row R32b does the exit.
Closed 2026-11-26 · resolved · TASK-0469, v0.452. The answer Q4 A of the owner of 2026-11-25 lets the place of the ring give way,
and the answer A of 2026-11-26 lets the labels side by side get smaller. When a target of a tool of the landscape ring of the
part meets a window above and left of its centre, the span turns down and the centre moves up or down, until no target meets a
window and no two labels meet (ADR-0113 item 5, ADR-0132 item 2). At 640 by 360 the ring of six has its centre 46 pixels
higher and its span turned 1.30 radians, and "New" is at (430, 156, 475, 182). Each segment keeps its angle of 0.42 radians:
that is 42 pixels at the inner radius of 100, not 46 as this entry said. `ResponsiveLayoutTests` has no exception, and with
the rule removed the case of 640 by 360 fails.

### R-0072 · On a portrait phone of 360 pixels with a sheet, "N hidden" on the path line still goes under "Views"
- class: question
- opened: 2026-11-21
- due: 2027-02-19
- extended: no
- refs: `3DEngine.App/Ui/DesktopUi.Fixed.cs` (`PathRow`, `PathFit`), `3DEngine.ImageTests/ShowHiddenTests.cs`, ADR-0100
  item 1, ADR-0138, ADR-0178 item 2, `docs/reviews/2026-11-21-codebase-review.md` (V225), TASK-0431
TASK-0431 gives the top bar and the path line the room left of "Views" and "Sheet" (finding V225), which is sufficient at 390
and 412 pixels. At 360 by 640 pixels with a sheet the path line has about 130 pixels, and the file name at its floor of 48
pixels (ADR-0100 item 1), its chevron and "2 hidden" need about 160: the test measured the part to 175 and "Views" from 170.
The floor of the file name, the gap of 12 pixels (ADR-0138) and the part on the path line (ADR-0178 item 2) cannot all hold.
Exit: the owner says which rule gives way at 360 pixels, and a task makes
`With_A_Sheet_The_Path_Line_And_The_Top_Bar_End_Left_Of_Views` pass at 360 pixels.
Progress 2026-11-25: the owner answered Q3 A (TASK-0464): at 360 pixels with a sheet, "N hidden" leaves the path line, and
the ring keeps it as "Show hidden". Row R32a does the exit.
Closed 2026-11-25 · resolved · TASK-0465, v0.449. The answer Q3 A of the owner of 2026-11-25 lets the part give way. Where the
room of the path line cannot hold the file name at its floor, its chevron, the gap and "N hidden", the part leaves the path
line, and "Show hidden" on the ring of the part is the way back (ADR-0178 item 2). The test passes at 360, 390 and 412
pixels; at 390 and 412 pixels the part stays. With the rule removed, the case of 360 pixels fails.

### R-0071 · On the sheet page the amber value of a proposed dimension is the value of the design, not of the proposal
- class: debt
- opened: 2026-11-21
- due: 2027-05-20
- extended: no
- refs: `3DEngine.App/ProposedSheet.cs`, `docs/adr/0177-the-proposal-of-the-agent-on-the-sheet-page.md` item 2,
  `docs/reviews/2026-11-20-codebase-review.md` (V222), TASK-0426
A proposal can hold PlaceSheetDimension for a value and a command that changes that value, for example SetExtrudeDistance.
The page shows the amber value as GetBodyInfo gives it now (ADR-0177 item 2), so it is not the value after the accept. The
review recommended the proposed number from `ProposedValues`; that changes ADR-0177 item 2, and no answer of the owner
covers it. An agent that proposes both in one proposal is not known today.
Exit: a task gives the amber value the proposed number, with a test and an amendment of ADR-0177 item 2; or the owner accepts
the value of the design.
Closed 2026-11-22 · resolved · TASK-0453, v0.437. The standing order of the owner of 2026-11-20 answered it with the correction
of finding V222 that the review recommended. `ProposedSheet.OfCard` gives the sheet of a card with the values that
its commands change (`ProposedValues.Of`, the last change of each source), and `ProposedSheet.Text` shows the proposed number of
a changed constraint or extrude. Four tests post a proposal to the desktop and hold that each amber value is the value of
GetSheet after the accept: a changed distance, a changed constraint, a change of another source, and two changes of one source.
ADR-0177 item 2 states the rule.

### R-0073 · No test holds the cost of the cut of a plate by a sphere in the owned kernel
- class: debt
- opened: 2026-11-21
- due: 2027-05-20
- extended: no
- refs: `Engine.Tests/Commands/CreateSphereAndTorusCommandTests.cs` (`A_Sphere_Cuts_A_Hole_Of_One_Name`), `Engine.Kernel/Bsp.cs`,
  ADR-0089 item 6, ADR-0173 item 4, TASK-0300, TASK-0435
TASK-0435 removed the limit of 300 s of the cut, because no time decides a test (ADR-0173 item 4). The cut takes about 10 s on
the computer of the owner and 64 s on a macOS runner, and took about 3 minutes before the filter of doubles of TASK-0289. Only
the hang limit of 2 minutes of the step "Test" stops that form now. A count of the exact signs of the tree is the work that the
time stood for, and it needs a change of `Engine.Kernel`, which the write set of TASK-0435 forbids.
Exit: a task of the kernel gives the count of the exact signs of a cut in a form that a test reads, and the test of the cut
holds that count below a bound; or the owner accepts the hang limit as the only guard.
Closed 2026-11-22 · resolved · TASK-0452, v0.436. `Bsp.ExactSignsOnThisThread` counts each side that the filter of doubles cannot
decide, beside `Bsp.SplitsOnThisThread`, and `A_Sphere_Cuts_A_Hole_Of_One_Name` holds 13,875,936 splits and 189,876 exact signs
below 1.5 times each count. The exact signs were a small part of the work: a probe found that the exact volume of the result,
a sum in the order of the polygons, took more than half of a subtract. The volume is now a sum in pairs with the same exact
value, and nine digests of polygons, tags and volumes are the same before and after. TASK-0452 gives the counts and the times.

### R-0031 · A gate can pass while its rule is broken
- class: debt
- opened: 2026-09-30
- due: 2026-12-24
- extended: no
- refs: `docs/reviews/2026-09-30-codebase-review.md` findings T3, T4, T5, T6 and T7, TASK-0039
Eight injected violations passed their gate on 2026-09-30. Examples: a reference from `Engine.Core` to
`3DEngine.Core` inside an `Include` with two paths, `double.Pow` in `Engine.Core`, a task with the
status `ready`, a register with an open code fence, and a change inside a merge commit. TASK-0039
tested that each gate can fail. It did not test the forms that a gate cannot see. The limit is
earlier than the class permits, because the code tasks start before that date and each one relies on
the gates.
Exit: each injected violation of the second review and of the third review fails its gate.
Progress 2026-09-30: TASK-0043 closed the holes of T3, T4 and T6, and the status and the fence parts of
T5. The `affects` parser, the reserve heading, the codebase review gate and the findings of T7 stay.
Progress 2026-10-04: the third codebase review finds T3 open in one part of three (a commit can name
a task that is `Done`) and T4 open in three parts of four (four forms pass the determinism gate, a
closed identifier passes the marker gate, and the dispatch gate reads two projects by name). The line
of 2026-09-30 said that TASK-0043 closed the holes of T3 and T4; it closed some of them. The review
adds T9 (the project file of the tests and a props file get past the gates), T10, T11 and two parts
of T13 to this entry, and the exit now names the injections of the third review too.
Progress 2026-10-04: TASK-0047 corrected T9: the project file of the tests, each `Directory.Build`
file, the cut-off and each workflow are gate files, and the dependency gate and the x86 gate read each
file that MSBuild reads. It corrected the open part of T3: a task that is `Done` before a commit and
after it governs nothing. It corrected the part of T11 for the task file, which the gate now reads at
the commit. Each change failed on an injection first. T4 (three parts), T5, T7, T10, the rest of T11
and two parts of T13 stay.
Progress 2026-10-08: the fourth codebase review adds T14, T16, T17, T23, T25 and the comment part of
T24. The worst is T14: a module initializer in a test file can clear the variable that the write-set
gate reads, so the commit judges itself. Question Q1 of that review asks where the check must run.
T15 is corrected in the review (the write set of TASK-0038), and TASK-0049 corrected T18 to T22.
Progress 2026-10-08: the owner answered Q1 of the fourth review with option A: the dynamic write-set
check runs as a program in `eng/` that the pipeline builds from `main`, outside the test assembly.
TASK-0053 holds it, and TASK-0038 depends on it, because TASK-0038 permits `Engine.Tests/**`.
Progress 2026-10-09: TASK-0053 corrected T14. The judge `eng/write-set-check` runs from a build of
`main`, and a local run of the pipeline steps failed the injection of the review and a commit that
changed the judge. The workflow still comes from the judged commit, so a task that names
`.github/workflows/ci.yml` exactly can change the job; a branch protection on GitHub closes that.
Progress 2026-10-09: run 37963719832 on a branch that was never merged proved the judge in the pipeline.
The same run found a new hole: the job "Contract-touched-needs-ADR" passed a commit that changed
`Engine.Contracts/Document.cs` with no ADR. On the first push of a branch the job compares the range
from the cut-off commit, and an ADR changed somewhere in that range, so the job passes each new
branch. A later push and a push to `main` compare from the previous tip and are not affected.
Progress 2026-10-09: the codebase review of 2026-10-09 corrects the line above: a later push and a push
to `main` are affected too, because the job checks a range and not each commit; one ADR change in the
range lets a contract change with no ADR pass (T26). The review adds T26 to T35, three of them high:
a program named `git` in the checkout replaces git for the judge (T29), a root commit or a merge
carries any change past the judge (T30), and the attack class of T14 is open for the other gates
(T31). TASK-0057 holds T26 and T28 to T35, and TASK-0058 holds T27.
Progress 2026-10-10: the owner answered the questions of that review. Q1, yes: the owner protects
`main` on GitHub against a force push, which closes one path of T28 when it is set. Q2, option A: the
judge refuses four calls under `Engine.Tests/` (T31), in TASK-0057.
Progress 2026-10-10: TASK-0057 corrected T26, T29 to T35 and the parts of T28 in the code: the judge
runs git by a full path, fails a commit with no parent, judges a merge against its first parent,
refuses the four calls, holds the contract rule for each commit, and comes from `main` or the job
fails. Tests run the real judge on scratch repositories. The workflow still comes from the judged
commit; the branch protection of the owner closes the force push. T4, T5, T7, T10, T13, T16, T17,
T23, T24 and T25 stay.
Progress 2026-10-10: TASK-0058 corrected T27: the process test of a port key asserts that no address
was bound, and an injected bind before the refusal failed it.
Progress 2026-10-11: the codebase review of 2026-10-11 corrects the line of 2026-10-09 that says a
branch protection on GitHub closes the case of a task that changes `.github/workflows/ci.yml`. It does
not: a protection against a force push leaves a commit that edits the workflow free to change the job
of the same run (T38); question Q2 of that review gives the options. The review also finds T31 open
again (six bypasses of the four texts), a lost rule of the judge for a merge (T36), tests that do not
hold each rule (T37), and two smaller gaps (T39, T40). TASK-0061 holds T36 to T40; question Q1 holds
T31.
Progress 2026-10-11: the owner answered Q1 and Q2 of that review. Q1, yes: TASK-0064 moves the gates
that read the repository into a program that the pipeline builds from `main` (T31). Q2, option A: the
condition of the workflow file is accepted, in entry R-0038 under "Accepted compromises" (T28, T38).
Progress 2026-10-11: TASK-0061 corrected T36, T37, T39 and T40. A merge is judged on each file that
differs from each parent and on each file that differs from its first parent and that no commit of
its second parent changed; the two forms of T36 failed the old rule and fail the new one. T31 stays
with TASK-0064.
Progress 2026-10-12: TASK-0064 corrected T31 for the fourteen gate classes that read only files of the
repository. The program `eng/repo-gates` compiles them from a build of `main` and reads the judged
checkout as data. The escaped attribute and `AppDomain.SetData` of the review passed the marker gate
as a test and failed it from the program. When the judged commits change a source of the program, its
gates come from the judged commit, with the condition of R-0038. `DispatchSurfaceGateTests`,
`SchemaEndpointGateTests` and `ReplayDeterminismGateTests` run engine code, so they stay in the test
process, and the attack class still reaches them; the four-text refusal of the judge stays as their
second line. T4, T5, T7, T10, T13, T16, T17, T23, T24 and T25 stay.
Progress 2026-10-12: the codebase review of 2026-10-12 finds that the checks from `main` still take
inputs of the build from the judged checkout: a `global.json` chooses the SDK that builds the judge and
the gates (T41), and files that are not gate files switch the gates to the judged commit and control its
packages (T44). A merge can undo a change of `main` with no judgement (T42). T41 is a defect of the step
of TASK-0064. The review also adds T43, T45, T46 and T47, and finds T31 fixed in part. TASK-0066 holds
T41 to T47.
Progress 2026-10-12: TASK-0066 corrected T41 to T47, and the part of T16 that skipped an import with a
property. Each build of a program of `main` runs outside the judged checkout, each input of a build is
a gate file, the judge answers the switch of the gates, a merge is judged against the automatic merge
of its parents, the determinism gate binds each call with Roslyn, the dependency gate refuses an import
that it cannot resolve, and the runner fails on a form that it cannot run. T4, T5, T7, T10, T13, T17,
T23, T24 and T25 stay.
Progress 2026-10-12: the codebase review of 2026-10-13 corrects the line above: T24 was fixed, and the
line listed it as open. It finds that four kinds of file that are not gate files can take `Engine.Tests`
out of the step "Test" with a green run (T48, high), that the determinism gate and the dependency gate miss
forms that MSBuild evaluates (T49, T50), that a rename carries a change into a gate file through a clean
merge (T51), and two small gaps (T52, T53). TASK-0073 holds T48 to T53.
Progress 2026-10-14: TASK-0073 corrected T48 to T53. Each input of a build that chooses the projects of a
run is a gate file, and the step "Test" fails below a floor of executed tests. The judge reads a merge with
no detection of renames. The determinism gate and the dependency gate refuse each form of the review, and
21 test cases hold those forms. The runner refuses an `async void` check, and two reviews may share a
date. T4, T5, T7, T10, T13, T17, T23 and T25 stay.
Progress 2026-10-17: the codebase review of 2026-10-17 finds the fixes of T48 to T53 held for their forms,
and new forms: two files that are not gate files can leave no test in `Engine.Tests` with a green run
(T54, high), the gates read MSBuild names with case (T55, high), and T56 to T61. T31 is worse through T54.
TASK-0078 holds T54 to T61.
Progress 2026-10-17: TASK-0078 corrected T54 to T61. A gate refuses a shadow of an attribute or of `Assert` of
xUnit, each test project has an exact count with one result file, the gates read MSBuild names with no regard
to case and refuse a wildcard reference, the determinism gate binds each name of the log path, the runner fails
an async lambda that returns void, the workflow reads the repository only, and the review gate checks the
declared ledger version. T31 stays open in part: the three gates that run engine code stay in the test process.
T4, T5, T7, T10, T13, T17, T23 and T25 stay.
Progress 2026-10-28: the codebase review of 2026-10-28 finds the fixes of T54 to T61 held for their forms, and
new forms: a test framework of xUnit in a file that is not a gate file makes each failed test pass with the exact
count (T62, high), a project under a `bin/` folder hides from the dependency and determinism gates (T63), the gate
of the UI library reads text (T64), and T65 to T67. T31 is worse through T62. TASK-0088 holds T62, and TASK-0089
holds T63 to T67. T4, T5, T7, T10, T13, T17, T23 and T25 stay.
Progress 2026-10-28: TASK-0088 corrected T62. The gate refuses in each test project each point where a file can
give xUnit a framework, a runner, a sink, an order or a discoverer, and a product type with a name of xUnit where
a test sees it. T31 stays open in part: the three gates that run engine code stay in the test process.
Progress 2026-10-28: TASK-0089 corrected T63 to T67. A reference must name a project that the dependency gate reads,
the gate of the UI library reads names, XML and imports, an archived ADR needs its file and its status, a product
task with no roadmap row is a problem, and the runner refuses a discarded task. T4, T5, T7, T10, T13, T17, T23 and T25
stay, and T31 stays open in part.
Progress 2026-10-28: the second codebase review of 2026-10-28 finds new forms. A test framework in a `bin/` folder
inside a test project (T68, high) and an alias in the project file of `3DEngine.Tests` (T69, high) each make each
failed test pass with the exact count. T70 to T75 and T77 are medium or low. T31 is worse through T68. TASK-0097
holds T68 and T69 before K2, and TASK-0098 holds the rest after K2. T4, T5, T7, T10, T13, T17, T23 and T25 stay.
Progress 2026-10-28: TASK-0097 corrected T68 and T69. The test framework gate reads each source that MSBuild compiles
and the project file of each test project, and the judge names those project files as gate files. T31 stays open in
part.
Progress 2026-10-30: TASK-0107 corrected T80 to T87 for their forms. It found a new form that no gate reads: MSBuild
reads each `Directory.Build.rsp` above a project at the command line, and a `/p:TargetName=` or `/p:AssemblyName=` in
it sets the property for each project. A probe build outside the repository gave `Engine.Tests.dll` from such a
file. No such file is in the repository. The next codebase review gives it a
finding. T31 stays open in part.
Progress 2026-10-30: TASK-0114 corrected T89 to T95 for their forms. PendingTasks still does not see a task that waits
for a signal that nobody gives with a type other than TaskCompletionSource, for example a semaphore. T31 stays open in
part.
Progress 2026-11-09: a read-only check found T4 (determinism part) and T13 parts 1 and 2 fixed, and the form of
PendingTasks with a semaphore fixed by TASK-0123 (T100, T103). TASK-0320 fixed T4 (marker part) and T13 part 3 (the marker
gate accepts only the identifiers of open and accepted entries, and reads `nuget/.gitignore`), T5 (quotes and brackets of
`affects`), T7 (the columns "Amends" and "Amended by" of the index; `previous: none` for the first review only), T10 (the
exact heading of an entry, and a repeated field), T13 part 4 (each reader of the two tests of concurrency ran), T17 (a third
package in the folder feed), T23 (the path of a Windows runner) and the response file (`*.rsp`). Each change failed on an
injection first. Open: T4 dispatch part (the dispatch gate does not read the desktop host). For the owner to accept: the clock
of the register gate (T7), the case of a path on Windows (T7; the Linux job fails on it), the provenance of the native
binaries (T23; a checksum pins each binary), the local mode of the write-set check (T25; the pipeline judges each commit),
and the three gates that run engine code in the test process (T31).
Progress 2026-11-10: the owner answered Q1 A of the codebase reviews of 2026-11-09 (TASK-0331): the five parts above are
accepted. Open: T4, the dispatch part. The entry closes when the dispatch gate reads the desktop host.
Progress 2026-11-22: TASK-0451 ran each form that the second review and the third review injected, or read in the code of a
gate, again on the gates of `28dcc1c9` (v0.434), one form at a time, with a script that restores each file byte for byte (the
table is in TASK-0451). Five forms of 35 passed their gate: the desktop host `3DEngine` and the phone host `3DEngine.Android`
named a command (T4, the dispatch gate read three projects by name), a TODO with no identifier in a script of `eng/` or in a
project file (T13, the marker gate read C# and four kinds of configuration file only), and a measure row of a review with an
empty value (T7, the review gate looked for the name of the measure only). TASK-0451 corrected the three gates, with tests, and
each of the 35 forms now fails its gate.
Closed 2026-11-22 · resolved · TASK-0451, v0.435. Each injected violation of the second review and of the third review fails
its gate. The dispatch gate reads each host of the classes of the dependency gate, the marker gate reads each tracked script,
shader and MSBuild file, and the review gate requires the value of each measure. The five parts that the owner accepted on
2026-11-10 stay accepted; they are conditions, not injections.

### R-0069 · A read of a sheet with three views of a sphere takes about 5 s
- class: debt
- opened: 2026-11-15
- due: 2027-05-14
- extended: no
- refs: `Engine.Core/Queries/GetSheetQueryHandler.cs`, `Engine.Tests/Drawing/SheetViewTests.cs`
  (A_Read_Of_Three_Views_Of_A_Sphere_Gives_Its_Circles), `docs/adr/0155-the-views-of-a-sheet.md` item 7, TASK-0393
GetSheet computes the lines of each view at each read, with no cache (Q7 A). Three views of a sphere took 4.6 s and 5.1 s on
the computer of the owner, and the query holds the session for that time, so a command of the person or the agent waits.
Exit: a read of three views of a sphere takes less than 1 s, with a test, or the owner accepts the time.
Closed 2026-11-21 · resolved · TASK-0446. Each view built the B-Rep of the sphere again, about 1 s for each build. The read
now keeps the B-Rep of each body under the exact content of its solid (ADR-0155 item 7, amended), the five searches of `Brep.Of`
that read a whole list for each polygon use a dictionary or an index, and the result of GetSheet is the same, byte for byte. The
test counts one build for the first read of three views and none for the next read. On this computer (Release) a read
after a change of the sphere takes 0.44 s to 0.48 s, and a read with no change 0.11 s to 0.30 s. The first read in a new
process takes about 1.1 s, of which about 0.5 s is the start of the tiered compiler of .NET (0.65 s with
`DOTNET_TC_CallCountingDelayMs=0`); a host pays it once.

### R-0074 · The test host of Engine.Tests crashed on ubuntu-latest with no known cause
- class: risk
- opened: 2026-11-21
- due: 2026-12-21
- extended: no
- refs: `.github/workflows/ci.yml` (step "Test", `--blame-crash`), `docs/adr/0173-a-lost-runner-gets-one-automatic-re-run.md`,
  `docs/reviews/2026-11-21-b-codebase-review.md` (the failed runs of the weekend), TASK-0433, TASK-0435, TASK-0438
In attempt 1 of run 44869058349 (commit `14f93eb`) the test host of `Engine.Tests` crashed on ubuntu-latest in the step
"Test". The annotation named `TaskGovernanceGateTests.Each_Open_Task_Lists_Exactly_The_Adrs_Whose_Affects_Intersect_Its_Write_Set`
as the test that did not complete, and gave no cause; Linux kept no dump. The next run of the same code passed. A crash
stays red by ADR-0173, so a second crash stops a merge with no known repair. R-0062, closed on 2026-11-14, held crashes of
the image tests on the computer of the owner; no entry held this one. On 2026-11-21 the register holds 15 of its 15 open entries with this entry.
Exit: a crash dump of the step "Test" on Linux names the cause and a task fixes it; or thirty runs of continuous
integration on ubuntu-latest after 2026-11-21 end with no crash of the test host of `Engine.Tests`, and the entry closes
with their numbers.
Progress 2026-11-21 (TASK-0441): the two stops on Windows of the weekend were the hang limit of 2 minutes, and not a crash.
This stop can be the same: the test that did not complete took 38 to 100 seconds in four runs of the whole step on the
computer of the owner (100 seconds with each processor), and the step took 247 seconds against 115 to 123 seconds in the
other runs of ubuntu-latest of TASK-0441. Since TASK-0441 the annotation of a stop at the hang limit names the limit, so the next stop gives its kind.
Closed 2026-11-21 · resolved · TASK-0442. The stop was the hang limit of 2 minutes, and not a crash. The gate built a new
compiled regular expression at each comparison of a path pattern: 130,999 expressions for 429 patterns, 38 to 100 seconds
on the computer of the owner. That form, with a hang limit of 20 seconds, gave "Test host process crashed", named this
test as the running test, and wrote no dump. `TaskFiles.PathPattern` now builds each expression once, the gate takes
less than one second, and `PathPatternWorkTests` counts the expressions that the gate builds.

### R-0065 · The scenario of R20c in the window was not done, and a far plate has long lines
- class: risk
- opened: 2026-11-12
- due: 2026-11-26
- extended: no
- refs: `3DEngine.App/Ui/DesktopUi.Overlay.cs` (Dimensions), `docs/adr/0125-each-dimension-says-what-it-measures.md`,
  `docs/proposals/2026-11-10-ux-test-of-a-multi-part-project.md` (problems 3 and 4), TASK-0352
The scenario of improvement C is a person at 1280 by 720 with Dimensions on and "Cote gauche" selected: each label can
be read, no element covers it, and the person says in less than two seconds which value is of the panel and which is of
the whole. No person ran it; the tests drive the library, and a picture of a niche of nine boxes shows the plates. In
that picture "X 18 mm" of the panel moves about 150 pixels down to leave the other plates, so its extension lines cross
the model.
Exit: the scenario runs in the window and passes; or it fails, or the long lines confuse the person, and a task
corrects it.
On 2026-11-20 the session ran the scenario in the window (TASK-0427). The labels name what they measure ("Cote gauche · Z
800 mm" in the colour of the selection, "Overall · Z 2350 mm" in grey), but the history arc crosses the plate "Overall · Y
400 mm", and a dimension line crosses the label "Box" of the history arc. R20d corrects both.
Closed 2026-11-20 · resolved · TASK-0423 · ADR-0125. The stroke of the history arc is a cover for a plate, and each
text of the arc has the ground of the scene. `DimensionLabelsTests.No_Plate_Lies_On_The_Stroke_Of_The_History_Arc` measures
each plate from the arc in 96 views, and `Each_Text_Of_The_History_Arc_Has_The_Ground_Of_The_Scene_Behind_It` reads the
ground in the drawn vertices. The long extension lines of a far plate stay: the person reads each value (TASK-0427).

### R-0063 · The scenario of R20a in the window was not done
- class: risk
- opened: 2026-11-11
- due: 2026-11-25
- extended: no
- refs: `3DEngine.App/Ui/DesktopUi.Ring.cs` (RingTapAt), `docs/adr/0116-the-ring-takes-a-tap-only-on-its-labels.md`,
  `docs/proposals/2026-11-10-ux-test-of-a-multi-part-project.md` (problem 1), TASK-0341
The first acceptance criterion of TASK-0341 is a click in the window at 1280 by 720 on a copy of `Bibliotheque120.3de`:
select "Fond", zoom three steps, and click the module to the right under the band. The control of the window was refused
two times on 2026-11-11, and the owner was not at the computer, so the owner closed R20a on the tests and continuous
integration. The tests drive the library with simulated taps; they do not draw the window or pick a body on the GPU.
Exit: the scenario runs in the window, and the module is selected with no pad open; or it fails, and a task corrects it.
Closed 2026-11-20 · resolved · TASK-0427. The owner granted the control of the window on 2026-11-20, and the session ran the
scenario in the window at 1280 by 720 on a copy of `Bibliotheque120.3de` (v0.405). After three steps of the wheel no module
lay under the band, so the session zoomed eight steps in all. A click under the tile of Move, away from its icon and its
label, selected "Module 15 - volume indicatif" and opened no pad; a click on the icon of Move opened the pad of Move.

### R-0064 · No ring of the document, and no part of the hidden bodies on a portrait phone
- class: question
- opened: 2026-11-12
- due: 2026-11-26
- extended: no
- refs: `docs/adr/0124-the-selection-after-a-hide-and-the-hidden-bodies-in-the-status-line.md` items 2 and 4,
  `docs/proposals/2026-11-10-ux-test-of-a-multi-part-project.md` (improvement B), TASK-0351
Improvement B of the UX test of 2026-11-10 puts "Show hidden" on a ring of the document. No ring shows with nothing
selected, and its place on the screen is not decided: the centre of the scene, the path line, or the top bar. On a portrait
phone of 390 pixels the status line has 38 pixels of room right of Home, so the part "N hidden · Show" of ADR-0124 does not
show, and the way back is the panel. The owner decides the place of the ring of the document, and the place of the part on a
portrait phone.
Exit: the owner chooses, and a task gives the ring of the document or a place of the part on a portrait phone; or the owner
accepts the panel as the way back on a portrait phone, and drops the ring of the document.
Closed 2026-11-20 · decided · TASK-0427 · ADR-0178. The owner chose the path line on 2026-11-20 (the batch of the weekend).
ADR-0178 gives "Show hidden" on the ring of the part and the part "N hidden · Show" on the path line where the status line
has no room; R20e gives it.

### R-0068 · A view of a sheet takes an exact frame only, so no pictorial view exists
- class: question
- opened: 2026-11-15
- due: 2027-02-13
- extended: no
- refs: `Engine.Core/Drawing/SheetLayout.cs` (Frame), `docs/adr/0155-the-views-of-a-sheet.md` item 1, TASK-0393
AddSheetView takes nine numbers that give an exact frame with no tolerance (Q1 A of 2026-11-15). An isometric or another
pictorial view comes from a sine and a cosine, so its right and its up are not of one length in exact arithmetic, and the
command refuses it. A drawing often has one pictorial view.
Exit: a slice gives a pictorial view with a test, or the owner accepts the six standard views and the frames of whole numbers.
Closed 2026-11-18 · resolved · TASK-0400 · ADR-0164. The owner chose the frame of whole numbers as the pictorial view (ADR-0162
item 16), and the theory `SheetViewTests.A_View_Of_Any_Length_Gives_The_Curves_Of_The_Design` gives the view right (2, 2, −1), up
(−1, 2, 2) and toward the eye (2, −1, 2) with the ellipses of a cylinder at their exact half axes.

### R-0067 · P10 changes the contract, and its eight questions wait for the owner
- class: question
- opened: 2026-11-14
- due: 2026-12-14
- extended: no
- refs: `docs/proposals/2026-11-14-the-sheet-in-the-document.md`, `docs/adr/0118-the-2d-drawing-of-a-part.md` item 3, TASK-0386
After R22c (v0.369) each product row waits for P10, the sheet in the Document. P10 adds a collection, records, commands and
event kinds to `Engine.Contracts`, so its ADR and a question to the owner come first. The proposal gives Q1 to Q8, each with a
recommended option: the record of a sheet, the paper, the direction and the scale of a view, a dimension and a lost dimension,
the commands, and the source of a view.
Exit: the owner answers Q1 to Q8, and the first commit of P10 records the answers with its ADR.

Closed 2026-11-15 · resolved · TASK-0389 · ADR-0153. On 2026-11-14 the owner took option A for each of Q1 to Q8. ADR-0153
records the answers, and P10.1 adds the record of a sheet and its first three commands.

### R-0066 · Under 1024 pixels wide the arc of a proposal lies on the rows, and its lines on the tools of the ring
- class: debt
- opened: 2026-11-14
- due: 2027-05-13
- extended: no
- refs: `3DEngine.App/Ui/DesktopUi.Proposal.cs` (RightOfRows, ProposalArc), `docs/adr/0134-the-arc-of-a-proposal-right-of-the-rows.md`,
  TASK-0365
At 800 by 600 and 900 by 600 the ring of the arc cannot move right of the rows of the selected body and stay in the display,
so the arc stays on the ring of the body and lies on the rows. That ring is small, so the block of the command lines finds
no place free of the tools of the ring, and lies on "Move" or "Set distance". A tap on the plate then reaches a dim tool.
Exit: a slice places the arc and its lines on a small landscape display with no row and no tool under them, with a test;
or the owner accepts the compromise.

Closed 2026-11-14 · resolved · TASK-0388 · ADR-0152. At 800 by 600 and 900 by 600 the arc is right of the rows on a
smaller ring, and each rectangle of a proposal hides the tools under it; the theory of the place of the arc holds at six
landscape sizes with no exception.

### R-0060 · The command line shows "Ctrl K" on macOS, where the render gives "Cmd K"
- class: debt
- opened: 2026-11-10
- due: 2027-05-09
- extended: no
- refs: `3DEngine.App/Ui/DesktopUi.Command.cs` (CommandKeyText), `3DEngine.Core/Input/InputSamples.cs` (KeyModifiers),
  `docs/adr/0108-the-look-of-the-render.md` item 4, TASK-0332
The render and the designer brief give "Ctrl K or Cmd K". The input of the window has no modifier for the Command key of
macOS: `KeyModifiers` holds Shift, Control and Alt only. So the field opens with Control and K on each platform and
shows "Ctrl K"; a person on macOS does not get the key of the platform.
Exit: the input gives the Command key, the field opens with Command and K on macOS and shows "Cmd K" there, or the owner
accepts "Ctrl K" on each platform.

Closed 2026-11-14 · resolved · TASK-0385 · ADR-0150. On macOS the Command key gives the modifier of the shortcuts, so
Command and K open the field, and the field shows "Cmd K" there.

### R-0062 · The image tests crash the test host at times on the computer of the owner, in vkCreateDevice
- class: risk
- opened: 2026-11-10
- due: 2026-12-10
- extended: no
- refs: `3DEngine.Vulkan/GraphicsDevice.cs`, `3DEngine.ImageTests/GizmoImageTests.cs`, TASK-0340
On 2026-11-10 a run of `3DEngine.ImageTests` on Windows stopped after about 145 tests in 5 of 9 runs of one branch and in
1 of 6 runs of `main` 6e8d1a7: an access violation (0xC0000005) in `vkCreateDevice` of the driver, while several
classes created a Vulkan device at the same time. A crash stops the local proof of a change. The pipeline runs these
tests on Linux only (R-0040), so it does not see it.
Exit: a cause is found and fixed, or the tests that create a device run in one collection, and ten runs end with no crash.
Progress 2026-11-14: a run stopped after 131 tests (TASK-0377). Seven classes that create a device were in no collection.

Closed 2026-11-14 · resolved · TASK-0382. Each class that creates a device runs in the collection of Dear ImGui, and
`DeviceCollectionTests` holds the rule. Ten runs of 3DEngine.ImageTests in a row on the computer of the owner ran 706 tests each, with each test passed and no stop.

### R-0057 · No command turns a body, so a document built with y up stays on its side
- class: question
- opened: 2026-11-10
- due: 2027-02-08
- extended: no
- refs: `docs/reviews/2026-11-09-codebase-review.md` finding V158 and Q5, `Engine.Core/Commands/TranslateCommand.cs`, TASK-0331
The owner answered Q5 C on 2026-11-10: the Document records no up axis, and the entry hall shelf, built with y up, is
turned by commands. The commands move a body (`Translate`) but do not turn it, so neither the person nor an agent can set
the shelf upright now. A command that turns a body records a matrix or a quaternion (`CLAUDE.md`, determinism rule 2), so
it is a change of `Engine.Contracts` with an ADR.
Exit: a phase adds a command that turns a body, with its ADR, or the owner rebuilds the shelf with z up and closes the entry.
Progress 2026-11-10: the owner chose the first exit. TASK-0335 (phase K8) adds the command `Rotate` with ADR-0112.

Closed 2026-11-10 · resolved · TASK-0335 · ADR-0112. The command `Rotate` turns a copy of a body about the origin by a
quaternion; (1, 1, 0, 0) turns y to z. The owner turns the shelf in the file of the owner.

### R-0058 · On a portrait display of 360 by 780 the panel of the bodies covers Move of the ring
- class: debt
- opened: 2026-11-10
- due: 2027-05-09
- extended: no
- refs: `3DEngine.App/Ui/DesktopUi.Ring.cs`, `3DEngine.ImageTests/ProposalArcTests.cs`, TASK-0331
A probe of TASK-0331, with no proposal: at 360 by 780 with a selected extrude, the panel of the bodies ends at y 690, and the
middle of Move is at y 670, so a tap on Move gives nothing. At 390 by 844 the middle of Move is at y 734, below the panel.
No test of the ring runs at a portrait display this small.
Exit: the ring of a portrait display stays out of each panel at each display from 360 by 640, with a test, or the owner
accepts the limit.
Closed 2026-11-10 · resolved · TASK-0314 · TASK-0336 · ADR-0100 item 5 · ADR-0113. On a portrait display the panel ends 8
pixels above the ring (TASK-0314, v0.316). `ResponsiveLayoutTests` holds each tool of the ring out of each window at six
portrait sizes from 360 by 640 to 412 by 915, in four states; with the rule removed, the test fails.

### R-0048 · The licences of the native vision library in a distributed program have no decision
- class: question
- opened: 2026-10-31
- due: 2027-01-29
- extended: no
- refs: `docs/adr/0042-vision-library.md` item 6, `docs/adr/0047-contour-proposal.md` item 1, TASK-0155
The Windows payload of OpenCvSharp4 4.13.0.20260627 links zlib, libjpeg-turbo, libwebp, libpng, libtiff, OpenJPEG,
OpenEXR, Protobuf, Flatbuffers, Intel IPP ICV and Tesseract statically, and has a separate FFmpeg file under LGPL v2.1;
the macOS payload links FFmpeg statically. V3 proposes a contour with its own code, so no distributed program holds the
library. A phase that needs more vision than one contour needs the library in the desktop.
Exit: the owner decides if the desktop may hold the library and on which platforms, with or without the FFmpeg file,
and the phase that does it adds the notices of ADR-0042 item 6.
Closed 2026-11-09 · decided · TASK-0318 · ADR-0103. The owner answered "keep opencv separate and set it to v5": no
program that the project distributes holds the vision library; it stays in the spike `3DEngine.VisionTests`, now on
OpenCvSharp5 5.0.0.20261018. A later phase that needs vision in a program writes its own record with the notices of
ADR-0042 item 6.

### R-0024 · The render projection may need to read `Engine.Contracts`
- class: question
- opened: 2026-09-25
- due: 2026-12-24
- extended: no
- refs: ADR-0009 §2 and §4, ADR-0021, `docs/roadmap.md` phase R5, `docs/reviews/2026-09-23-architecture-challenge.md` concern 1
ADR-0009 §2 forbids a reference in each direction between the two kernels, and ADR-0009 §4 puts the
projection from events to render state in the host. The desktop host needs a graphics processor, so
a runner with none cannot test a projection that lives there. The architecture challenge recommends
this: a projection with no graphics code may read `Engine.Contracts`, and design truth never reads
render state. The owner did not decide it.
Exit: the owner decides before phase R5 starts, and ADR-0009 is amended or kept.
Closed 2026-11-09 · decided · TASK-0317 · ADR-0009. The owner keeps ADR-0009 as built: the projection from the events of
the engine to the render state is in the host library `3DEngine.App`, which reads `Engine.Core` and `Engine.Contracts`,
and `3DEngine.Core` reads neither. The image test runs that projection with lavapipe on Ubuntu (R-0040).

### R-0055 · An assembly records references to parts, and the engine does not resolve them
- class: question
- opened: 2026-11-06
- due: 2027-02-04
- extended: no
- refs: `docs/adr/0071-container-model.md`, `docs/CHARTER.md` non-goal "Multi-Document in one runtime", TASK-0202
Since TASK-0202 an assembly holds references to part files of the store at a fixed version. To show a reference, the
engine must read the part and replay its log next to the Document of the assembly. The charter lists "Multi-Document
in one runtime" as a non-goal, so P8b1 records the references and does not resolve them.
Exit: the owner decides if the engine may hold a second Document in one runtime to resolve a reference, or how else an
assembly shows its parts, and the charter or ADR-0071 records the decision.
Closed 2026-11-09 · decided · TASK-0317 · ADR-0071. The owner allows a second Document in one runtime to resolve a
reference of an assembly. `docs/CHARTER.md` no longer lists "Multi-Document in one runtime" as a non-goal; the work
arrives with its own ADR and its own task (R17 option C), as each deferred item does.

### R-0039 · No test calls the surface of the desktop host
- class: debt
- opened: 2026-10-11
- due: 2027-04-09
- extended: no
- refs: `3DEngine/DesktopSurface.cs`, `3DEngine/DesktopEngineHost.cs`, TASK-0062, findings E50, E52 and E54 of `docs/reviews/2026-10-11-codebase-review.md`
`DesktopSurface` is internal to the desktop program, and no test project references that program. The
port setting, the disposal of the session and the end of the window loop at a stop have no automatic
test. TASK-0062 corrected the three by reading and by one run of the executable before its window.
Exit: a test calls `DesktopSurface`, or the owner accepts the gap and gives the reason.
Progress 2026-10-16: TASK-0076 gave the program a test project, `3DEngine.ImageTests`, which tests
`SessionBodies` and `SceneRenderer` through the image test. No test calls `DesktopSurface` yet.
Closed 2026-11-09 · resolved · TASK-0194 and TASK-0317. Since TASK-0194 (2026-11-06) `DesktopSessionTests` runs
`DesktopEngineHost.RunSessions` with `DesktopEngineHost.Start`, which calls `DesktopSurface.Start`: the tests start with
`--port 0`, open the first file with no share after the next session to prove its disposal, and read the exit code 0 of
the end of the loop. TASK-0317 found it on 2026-11-09 and closes the entry.

### R-0020 · The platform list needs a study before objective 8 changes
- class: question
- opened: 2026-09-25
- due: 2026-12-24
- extended: no
- refs: `docs/CHARTER.md` objective 8 and anti-objective 16, `docs/reviews/2026-09-23-architecture-challenge.md` concern 4, R-0007
Objective 8 names Windows, Linux and macOS. Anti-objective 16 names x64 and arm64 for each. The
Manifold package covers `win-x64`, `linux-x64` and `osx-arm64` only. On 2026-09-25 the owner asked
for each platform, Android included, and added: "maybe we should check how to make it as simple as
possible". Android is not in the twenty objectives. A study must give the cost of each platform: the
native build, the runner, the Vulkan path, and the test from one computer.
Exit: the owner decides the platform list from the study, and objective 8 and anti-objective 16 agree
with it.
Closed 2026-11-05 · decided · TASK-0193 · ADR-0061. The Android order of the owner of 2026-11-05 makes Android a
requirement: objective 8 names Windows, Linux, macOS and Android, and anti-objective 16 adds Android on arm64, with
`android-x64` for the emulator of the pipeline only. The check of the libraries of 2026-11-05 gives the cost of the
platform: the binding of SDL, two native builds on GitHub Actions, and the emulator in the pipeline.

### R-0043 · The first click into the desktop window can reach the panel at a wrong place
- class: risk
- opened: 2026-10-28
- due: 2026-11-27
- extended: no
- refs: `3DEngine/Ui/UiInputRouter.cs`, `3DEngine.Vulkan/SdlInput.cs`, TASK-0101
In the visual check of K2b, a synthetic click into a window without the focus, with no motion before it, dragged
the panel once and turned the camera once. Clicks within one frame of a new pad also hit other keys. A hand moves
the mouse before a click, so a person may never see it, but a wrong button of a pad gives a wrong number.
Exit: a test of the order of the samples of a focus click explains it, and a change or a recorded reason closes it.
Progress 2026-10-30: TASK-0118 built a probe that logs each SDL event of the mouse and of the focus, each sample that
the router gives to the panel or to the intents, and each intent. A focus to another window gave one
`FocusLostSample` to both. Its click reached the window above the desktop, and the log held motions of a mouse that
the probe did not move, so the run stopped. The next run needs a time when nobody else uses the mouse.
Closed 2026-11-05 · resolved · TASK-0188. SDL 3.2.10 gives a press and a release at the last place of a motion:
`SDL_mouse.c` fills `button.x` from `mouse->x`, and a probe that moved no cursor got a press posted at (300, 200) at
(0, 299). `3DEngine.ImageTests/FocusClickTests.cs` gives that order to `SdlInput` and the panel: with the place of
the event the panel moves and the camera turns, the two faults of K2b. On Windows a press and a release now take the
place of the cursor (`Window.Cursor`), and the same order reaches the place of the click. Three injections each fail
a test. Linux and macOS keep the place of the event; no probe ran there.

### R-0052 · Two sessions can plan the same ADR number, and no gate sees it before a merge
- class: risk
- opened: 2026-11-05
- due: 2026-12-05
- extended: no
- refs: `Engine.Tests/Governance/AdrGateTests.cs:88`, TASK-0185, TASK-0186, ADR-0059
On 2026-11-05 the session that opened TASK-0186 planned `docs/adr/0059-unit-kind-in-the-command-schema.md` in its
write set, and K4c (TASK-0185) committed `docs/adr/0059-references-by-the-identity-of-a-face.md` 12 minutes later.
The merge of the two was clean and each gate passed, because `Each_Identifier_Matches_Its_File_Name_And_Is_Unique`
reads only the files that exist. The K4c session found the collision by reading, and a hand change gave ADR-0060 to
TASK-0186.
Exit: a gate fails when a task that is not Done plans to create an ADR file whose number another ADR file already
has, and an injection of the collision of 2026-11-05 fails it.
Closed 2026-11-05 · resolved · TASK-0187. `AdrGateTests.No_Open_Task_Plans_An_Adr_Number_That_Another_Record_Has`
reads the `create:` list of each task that is not Done. A planned ADR file fails when a file in `docs/adr/` or in
`docs/adr/archive/`, or an earlier plan, has its number with another name. The collision of 2026-11-05 passes each
gate before the change. After it, the collision, two plans of one number and a plan of an archived number each
fail the fact, and four mutations of the gate each fail a test.

### R-0051 · The desktop cannot show a model in millimetres that is larger than about 1000 mm
- class: risk
- opened: 2026-11-04
- due: 2026-12-04
- extended: no
- refs: `3DEngine.Core/Models/Camera.cs:26-27`, `3DEngine.Core/Models/Camera.cs:183-185`, finding V22 of the codebase review of 2026-10-17, TASK-0178, ADR-0056
The camera of the desktop keeps the default far plane of 1000 units, and `Camera.Frame` and `Zoom` hold the distance
at half the far plane, so the eye of a shelf of 1900 mm stays 500 mm from its centre and the far part of the model is
cut. TASK-0178 found it: its image test of the dimension overlay sets a far plane of 20000 to show the shelf whole.
`Camera.Frame` returns false for such a box, and `SceneRenderer.cs:82-86` writes a warning to the console only, so the
person sees no message in the window.
Exit: the far plane of the desktop follows the size of the live bodies, or the owner sets a fixed range of sizes, and
a test frames a box of 1900 mm whole.
Closed 2026-11-04 · resolved · TASK-0179. `Camera.FarPlaneFor` gives the far plane that holds a box: at least the
default, sixteen times the radius of the box and two times the distance of the eye. `SceneRenderer.Update` sets it
at each change of the bodies, before the first frame. `CameraTests` frames a shelf of 1900 mm whole, each corner in
the picture and in front of the far plane, for the aspects 16:9, 1 and 0.3 and far from the origin, and the image
test of the dimensions no longer sets a far plane itself.

### R-0050 · Parallel puts of the same new bytes still fail on Windows with "Access to the path is denied"
- class: risk
- opened: 2026-11-03
- due: 2026-12-03
- extended: no
- refs: `Engine.Core/Assets/AssetStore.cs:76-97`, `Engine.Tests/Assets/AssetStoreTests.cs:203-218`, TASK-0160, finding E120
The run 41612851491 on `main`, of the merge of v0.172, failed on windows-latest: in round 10 of
`Parallel_Puts_Of_The_Same_New_Bytes_Each_Give_The_Name`, six of eight puts gave `E-ASSET-WRITE-FAILED` with "Access to
the path is denied". The branch run of the same tree passed, and v0.172 did not touch the store. The cause is
inferred, not run: a move of the same name that runs at the same time can make the next move fail while the file
does not exist yet, and the fix of E120 catches a failure only when the file exists. A red run on `main` hides the
next real failure.
Exit: the parallel puts pass on Windows in each run, by a fix with a test that fails before it, or the owner accepts
the failure.
Closed 2026-11-03 · resolved · TASK-0172. A probe on Windows 11 showed that `File.Move` gives this message, with no
path, when it replaces a file that a reader holds, and that a read fails while another program holds the file with
no share. The put took a name that it could not read as damaged and replaced it, and each failed replace made the
next one. A put now replaces only a name with other bytes, and it reads the name again and waits after a failed
move, up to 12 moves. A test that holds the name for 100 ms failed before the fix and passes after it.

### R-0049 · The opening of a contour proposal uses a square, and the answer to Q3 named a cross
- class: question
- opened: 2026-11-02
- due: 2026-12-02
- extended: no
- refs: `docs/adr/0047-contour-proposal.md` item 2, `docs/reviews/2026-11-01-codebase-review.md` Q3, TASK-0162
The owner answered A to Q3 of the codebase review of 2026-11-01: an opening with a cross of 3 × 3. On 2026-11-02 the
session measured the cross: it removes the corner pixel of each rectangle, and the rectangle of 120 by 40 pixels of
`3DEngine.Tests/ContourProposalTests.cs` gave the quadrilateral (41.5, 30.5), (158.5, 30.5), (159.5, 68.5),
(41.5, 69.5). The reason of answer A is that the opening changes only parts that cannot be a wall of a solid. A square
of 3 × 3 keeps the four corners, and it removes the same spurs and necks of one and two pixels. TASK-0162 uses the square.
Exit: the owner confirms the square, or a task changes the opening to the cross and the tests of the rectangles.
Closed 2026-11-02 · resolved · TASK-0162. The owner confirmed the square: "square is fine, confirm R-0049".

### R-0023 · No gate compares the native output of one platform with another
- class: debt
- opened: 2026-09-25
- due: 2027-03-24
- extended: no
- refs: `Engine.Tests/ReplayDeterminism/ReplayDeterminismGateTests.cs`, `docs/reviews/2026-09-23-codebase-review.md` finding T1, anti-objective 16
The replay gate runs on the managed backend, and it compares no geometry value. Each runner compares
only with its own constants. A difference in the Manifold output between Windows, Linux and macOS
therefore passes. Anti-objective 16 requires the same result on each platform. The cost becomes real
when a saved document moves between platforms.
Exit: the repository holds a baseline of exact native outputs, such as the bits of a bounding box and
a hash of a mesh, and each runner compares its output with that baseline.
Closed 2026-10-31 · resolved · TASK-0156. The owner chose the form on 2026-10-31: each runner of the job "Gate"
replays one log with a cut, moves and an extrude of a solved sketch on the native backend and keeps the SHA-256 of the
bits of each mesh, bounding box and solved point, and the job "Compare the determinism hashes" compares the three. The
exit above asked for a baseline in the repository; the comparison of the runners in each run answers the title, and
it is the oldest entry that the work answers.

### R-0047 · The lag test of the events depends on the speed of the runner
- class: risk
- opened: 2026-10-31
- due: 2026-11-30
- extended: no
- refs: `Engine.Tests/Http/EventsEndpointLagTests.cs:53-79`, run 41214590078, TASK-0148
The slow subscriber overflows only when twelve posts arrive faster than its pump delay of 200 ms. In run 41214590078
on Windows, of a commit that changed documents only, no close came, and the read stopped at its limit of 10 s with
`OperationCanceledException`. A red run with no cause in the change costs a run and hides a true failure.
Exit: the test makes the overflow sure, for example with a pump that waits for a signal of the test, or the owner
accepts it with a reason.
Closed 2026-10-31 · resolved · TASK-0154. `SubscriberOptions.PumpGate` replaces the delay: the test holds the pump,
and four events overflow a channel of two on each runner. With a pause of 500 ms between the posts the old test failed
and the new one passed.

### R-0046 · An open of an earlier file and other input during a drag have no decision
- class: risk
- opened: 2026-10-30
- due: 2026-11-29
- extended: no
- refs: `docs/reviews/2026-10-30-b-codebase-review.md`, questions Q1 and Q2; TASK-0123; TASK-0124
The codebase review of 2026-10-30 (b) found that an open refuses a file in which a client sent a move again (E100),
because the guard of E95 also acts on an open, and ADR-0015 item 8 says that an open applies such an entry. ADR-0038
does not say what a wheel, a key of the camera, an undo or a hide does during a drag of the gizmo (V53). A decision
and the code disagree for E100, so the owner decides (`CLAUDE.md`, "Stop and ask").
Exit: the owner answers Q1 and Q2, and the first commits of TASK-0123 and TASK-0124 record the answers.
Progress 2026-10-30: the owner answered A to Q1 and Q2. TASK-0123 had its first commit before the answer, so its next
commit records Q1 A; the first commit of TASK-0124 records Q2 A and closes this entry.
Closed 2026-10-30 · resolved · TASK-0124. The owner answered A to Q1 and Q2 on 2026-10-30. The second commit of
TASK-0123 records Q1 A (E99, E100), and the first commit of TASK-0124 records Q2 A in ADR-0038 item 5 (V53).

The register keeps each closed entry. Do not delete an entry. Move it here and give the outcome.

Use one of these three lines:

```
Closed YYYY-MM-DD · resolved · commit <hash>
Closed YYYY-MM-DD · decided  · ADR-nnnn
Closed YYYY-MM-DD · accepted · the reason to keep the condition
```

### R-0045 · K0d has no decisions for an operand of another sketch and for the code of a failed step
- class: risk
- opened: 2026-10-30
- due: 2026-11-29
- extended: no
- refs: `docs/reviews/2026-10-30-codebase-review.md`, questions Q1 to Q3; `docs/roadmap.md`, row K0d; TASK-0116
The owner decided the first slice of K0 on 2026-10-30 (KQ1 to KQ4 A). The research of the codebase review of
2026-10-30 found three points that the answers do not decide: an operand of a `Subtract` that comes from another
sketch, the code of a failed step of the chain, and the future of `W-SKETCH-EXTRUDE-CONSUMED`. A wider meaning of a
code needs the owner (`CLAUDE.md`, "Diagnostic codes"). TASK-0116 stays Deferred until the answers.
Exit: the owner answers Q1 to Q3, and the first commit of TASK-0116 records the answers.
Closed 2026-10-30 · resolved · TASK-0116. The owner answered A to Q1, Q2 and Q3 on 2026-10-30. The first commit of
TASK-0116 records the answers in ADR-0039, which KQ4 A accepts, and in the rows of `docs/diagnostics.md`.

### R-0044 · K0b has no decisions for the rebuild of a solid after an edit of its sketch
- class: risk
- opened: 2026-10-29
- due: 2026-11-28
- extended: no
- refs: `docs/reviews/2026-10-29-codebase-review.md`, questions Q1 to Q6; `docs/roadmap.md`, row K0b; TASK-0104
The bus refuses a handle that it created before, an undo calls no backend, and a step holds no geometry, so a solid
cannot follow its sketch today. A rebuild changes the public shape of `Engine.Contracts`, which needs the owner and
an ADR. The codebase review of 2026-10-29 gives six decisions for K0b. K0b cannot start before the answers.
Exit: the owner answers Q1 to Q6, and the first commit of the K0b task records the answers.
Closed 2026-10-29 · resolved · TASK-0108. The owner answered A to each question on 2026-10-29. The first commit of
TASK-0108 records the answers, as `docs/templates.md`, section 7, requires: the roadmap rows K0b and K0c hold Q1 to
Q6. The ADR of K0b gives the contract, and the owner accepts it before the code.

### R-0042 · K2 has no decisions for its scope, its model and its datum
- class: risk
- opened: 2026-10-28
- due: 2026-11-27
- extended: no
- refs: `docs/reviews/2026-10-28-b-codebase-review.md`, questions Q1 to Q10; `docs/roadmap.md`, rows K2 and K0a; TASK-0095
The roadmap row of K2 names five entities and fourteen constraints, and no document gives the list. The sketch
model changes the public shape of `Engine.Contracts`, which needs the owner and an ADR. The second codebase review
of 2026-10-28 gives nine decisions for K2 and K0a, and one decision on the rule of the rules review (T78). K2 cannot
start before the answers.
Exit: the owner answers Q1 to Q10, and the first commit of the K2 task records the answers.
Closed 2026-10-28 · resolved · TASK-0096. The owner answered A to each question on 2026-10-28. The first commit of
TASK-0096, the next task, records the answers, as `docs/templates.md`, section 7, requires: the roadmap rows K2a,
K2b, K2 and K0a hold Q1 to Q9, and TASK-0098 holds Q10. The ADR of K2a gives the contract, and the owner accepts it
before the code.

### R-0041 · The desktop has no key for an undo or a redo
- class: question
- opened: 2026-10-28
- due: 2027-01-26
- extended: no
- refs: ADR-0031 item 11, ADR-0026 items 2 and 5, `3DEngine.Core/Input/InputSamples.cs`, TASK-0093
The desktop gives an undo and a redo through two buttons only. Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z need the keys Z
and Y in the input layer and two new intents, and each intent needs a touch gesture and a parity script. No
computer of the project has a touch screen. A person who uses the keyboard expects these keys in a CAD program.
Exit: a task adds the two intents with their keys and touch gestures and amends ADR-0026, or the owner accepts the
buttons alone and moves this entry to the accepted compromises.
Closed 2026-10-28 · resolved · TASK-0094. ADR-0032 item 9 gives Control and Z, Control and Y, and Control, Shift
and Z, with a tap of three fingers and a tap of four fingers, through the intent layer. Z and Y come from the key
code, so the letter of the layout counts.

### R-0025 · ADR-0015 describes the durability of a server and not a document file
- class: question
- opened: 2026-09-25
- due: 2026-12-24
- extended: no
- refs: ADR-0015 §5, ADR-0019, `CLAUDE.md` section "Scope clamps", objective 11, `docs/reviews/2026-09-23-architecture-challenge.md` concern 7
`CLAUDE.md` connects objective 11 to "a document that a person saves and opens". ADR-0015 has the
status `Proposed`, and its §5 limits persistence to one log file for each `engine-api-http` process,
with no open and no save by a person. Under ADR-0019 the desktop owns the session, therefore that
scope misses the product. The architecture challenge recommends a rewrite around a document file. The
owner did not decide it.
Exit: the owner accepts a rewritten ADR-0015, or refuses the rewrite and gives the reason.
Closed 2026-10-28 · decided · ADR-0015. The owner accepted the rewritten ADR-0015 on 2026-10-28 (KD4): the document
file is the command log in JSON Lines, which the desktop opens and saves. TASK-0091 builds it in the engine and the
server, and P8f in the desktop.

### R-0021 · The project has no decision on how to show the application
- class: question
- opened: 2026-09-25
- due: 2026-12-24
- extended: no
- refs: ADR-0003, ADR-0019, TASK-0033
On 2026-09-25 the owner said: "a browser client is not the main idea, we may need to rethink how to
show the app". TASK-0033 removes the Blazor pair, and the desktop window is then the only client that
draws. The means to show the application to a person is open: the desktop window only, a user
interface toolkit in the window, a remote view, or a recorded demonstration.
Exit: the owner decides, and a task or an ADR records the decision.
Closed 2026-10-27 · decided · ADR-0027. The owner chose decision KD1 of the decision sheet of 2026-10-27: text and
panels through Dear ImGui in the desktop window, drawn by a first-party renderer. TASK-0084 builds it.

### R-0001 · The preview SDK version prevents a build on a new computer
- class: risk
- opened: 2026-08-25
- due: 2026-09-24
- extended: no
- refs: `global.json:3-5`, `3DEngine/Documentation/Running.md:7`
`global.json` sets `rollForward` to `disable` for a preview SDK. A public feed does not supply
that SDK. A computer with only release SDKs cannot build the solution.
Exit: `global.json` gives a release version and uses `latestFeature`. Running.md agrees with
`global.json`.
Closed 2026-09-20 - resolved - TASK-0014, v0.16

### R-0003 · The replay determinism gate uses a different set of handlers
- class: risk
- opened: 2026-08-26
- due: 2026-09-25
- extended: no
- refs: `Engine.Tests/ReplayDeterminism/`, `Engine.Cli/Cli.cs:240-260`, `Engine.Api.Http/EngineHost.cs:36-50`
Seven positions in the solution register handlers. Therefore the determinism gate does not use the
set of handlers that the hosts use. The architecture depends on this one test.
Exit: the hosts and the tests use one handler catalog.
Closed 2026-09-20 - resolved - TASK-0016, ADR-0016, v0.18

### R-0004 · The dependency direction gate does not exist
- class: debt
- opened: 2026-08-25
- due: 2026-11-23
- extended: no
- refs: `CLAUDE.md`, `.github/PULL_REQUEST_TEMPLATE.md:16`, `docs/adr/0009-3dengine-core-peer-render-kernel.md:109`
`CLAUDE.md` lists this gate. No CI step examines project references. No test examines project
references. An agent in an unfamiliar area can break this rule, and no check finds the error.
Exit: a test reads each project file and verifies the rules. `dotnet test` runs the test.
Closed 2026-09-20 - resolved - TASK-0017, v0.19

### R-0006 · The ADR index does not record supersession or amendment
- class: debt
- opened: 2026-08-25
- due: 2026-10-24
- extended: no
- refs: `docs/adr/README.md:19,27`, `docs/adr/0004-engine-runtime-is-authority.md:38`, `docs/adr/0011-server-default-deployment-topology.md:23-25`, `docs/adr/0012-geometry-backend-wiring.md:193`
ADR-0011 contradicts the deployment default in ADR-0004, but the index gives no note. ADR-0012
contains Amendment 1, but the index does not give it. A person maintains this index by hand, and
it is now incorrect.
Exit: each ADR has front matter with reciprocal supersession. A tool generates the index. CI
verifies the index.
Closed 2026-09-20 - resolved - TASK-0017, v0.19
Note on the exit. The exit line asked for a tool that generates the index. The work used a test
that compares the index against the front matter instead. The protection is the same: drift fails
the build. The cost is much lower. TASK-0017, section Scope (out), records this decision.

### R-0012 · A branch contains duplicate identifiers
- class: risk
- opened: 2026-08-25
- due: 2026-09-24
- extended: no
- refs: branch `claude/happy-booth-1cef3f`
This branch contains a different ADR-0014, a different TASK-0012, a different TASK-0013 and a
different version v0.12. The main branch uses the same identifiers for different work. The branch
also contains a working engine hosting factory that nobody merged. The reference "ADR-0014" is
therefore not clear.
Exit: a person keeps the useful work and gives it new numbers. Or: a person records that the
project abandons the branch.
Closed 2026-09-20 - resolved - TASK-0018, v0.20
The project keeps the useful work and gives it new numbers. The hosting factory is merged, in an
adapted form. The persistence record is ADR-0015. The persistence task is TASK-0019. The duplicate
v0.12 label is recorded in the v0.20 ledger entry. The branch itself stays, because the owner
decides when to remove it.

### R-0013 · The renderer proposal exists only in a stash
- class: risk
- opened: 2026-08-25
- due: 2026-10-20
- extended: 2026-09-20 (milestone P0.5 salvages the branch and the stash together)
- refs: `stash@{0}`, file `docs/proposals/render-host-direction.md`
A large analysis of options exists in a stash. No commit contains it. The analysis disappears if a
person removes the stash.
Exit: a commit contains the file in `docs/proposals/`. Or: a person removes the analysis by
decision.
Closed 2026-09-20 - resolved - TASK-0018, v0.20
A commit holds `docs/proposals/render-host-direction.md`. The file came from the third parent of
the stash commit, where git keeps an untracked file. A header note records that two statements in
the analysis are out of date.

### R-0016 · Reduce the maximum quantity of open entries from 20 to 12
- class: question
- opened: 2026-08-27
- due: 2026-11-25
- extended: no
- refs: this file, rule 4
The limit is 20 to hold the entries from the architecture investigation. The limit controls growth.
A limit of 20 is too high to have an effect.
Exit: the limit becomes 12 after a person examines each imported entry. Or: 20 becomes the
permanent limit.

---
Closed 2026-09-21 - decided - the limit becomes 15
The owner chose 15 and not the 12 that this entry proposed. The register held 11 open entries on
that date. A limit of 12 gives one free slot, therefore the next new problem would force an exit
on an old one immediately. A limit of 15 gives four free slots. The limit has an effect and it
does not stop work. Rule 4 and `Engine.Tests/Governance/RegisterGateTests.cs` both give 15.

### R-0017 - No check verifies the write set of a task
- class: debt
- opened: 2026-09-20
- due: 2027-03-19
- extended: no
- refs: `docs/templates.md`, `tasks/TASK-0017-mechanical-governance.md:9-47`
Each task file declares a `writes` block with create, modify and forbid lists. Nothing reads that
block. An agent can change a forbidden file, and no check finds the error. The declaration is a
wish and not a rule.
Exit: a step in continuous integration compares the changed files against the write set of the
active task. A decision exists about a local hook.
Closed 2026-09-21 - resolved - TASK-0022, v0.22
`Engine.Tests/Governance/WriteSetGateTests.cs` reads the block. The job `write-set-gate` gives it
the list of changed paths. The hook before each commit is refused and not deferred: a person passes
a hook with one flag, and a hook needs an installation step on each computer. TASK-0022 records the
decision.

### R-0009 · The native build workflow says DRAFT
- class: debt
- opened: 2026-08-25
- due: 2026-10-24
- extended: no
- refs: `.github/workflows/build-manifold-native.yml:10`
The header says "DRAFT — not yet executed". The workflow ran successfully on the main branch, and
the repository contains its output. This comment gives incorrect information to the next reader.
Exit: the header agrees with the facts.
Closed 2026-09-22 - resolved - TASK-0017, v0.19; the entry moved here by TASK-0023
The marker gate of v0.19 found the false header and TASK-0017 corrected it. The Outcome of
TASK-0017 states that this entry is resolved, and nobody moved the entry. The register and the
repository now agree.

### R-0014 · The `.claude` directory is not in `.gitignore`
- class: question
- opened: 2026-05-06
- due: 2026-10-20
- extended: 2026-08-25 (imported from open-questions.md; the original lifetime had already passed)
- refs: this entry replaces OQ-0001
`git status` shows session metadata after each run.
Evidence 2026-09-20: the dependency direction gate must exclude this directory, because a worktree
under it holds a full copy of each project file. A stale copy shadowed the real one and the gate
reported a broken rule as satisfied.
Exit: `.gitignore` contains the directory. Or: the repository holds the directory by decision. Or:
accept the condition.
Closed 2026-09-22 - decided - `.gitignore` contains the directory - TASK-0023, v0.23
The directory holds settings, a transcript and a git worktree. Each one is host-specific and
regenerable. Nothing under it was ever tracked. A worktree under it held a full copy of each
project file and made the dependency direction gate report a broken rule as satisfied. The gate
keeps its filter as a second defence.

### R-0002 · CI never ran on Windows or on macOS
- class: risk
- opened: 2026-08-25
- due: 2026-09-24
- extended: no
- refs: `.github/workflows/ci.yml` (the three line numbers 11, 29 and 57 applied before v0.20)
Each job uses `ubuntu-latest`. A person verified the native geometry path on win-x64 by hand only.
The desktop host ran on Windows only. The project requires continuous verification on three
operating systems.
Progress 2026-09-20, TASK-0020: the workflow now uses a matrix of three runners and a smoke test
for CreateBox. The entry stays open until continuous integration reports a pass on each runner. A
local computer must not run the gate, therefore this session cannot close the entry.
Exit: the build, the tests and the headless smoke test pass on three runners.
Closed 2026-09-22 - resolved - TASK-0020, v0.24
Run 35786216373 reports a pass on ubuntu-latest, on windows-latest and on macos-latest. Each job
runs the build, each test, the smoke test for NoOp and the smoke test for CreateBox. The trigger
change of v0.23 made the report automatic: a push gives it and a person opens nothing.

### R-0005 · The native package has no licence notices
- class: risk
- opened: 2026-08-25
- due: 2026-09-24
- extended: no
- refs: `nuget/Engine.Geometry.Manifold.Native.3.5.2.nupkg`, `ADR-0014 §5`
The repository contains a binary file of 4.4 MB. Its nuspec file has no licence element. The
repository has no third-party notices file. ADR-0014 and TASK-0012 do not give a licence. ADR-0014
§5 also requires a checksum, but no checksum exists.
Exit: a file `THIRD-PARTY-NOTICES.md` lists each component and its licence. Checksums exist.
Closed 2026-09-22 - resolved - TASK-0024, v0.25
`THIRD-PARTY-NOTICES.md` names Manifold under the Apache License 2.0 and Clipper2 under the Boost
Software License 1.0, and it gives a SHA-256 value for the package and for each of the six distinct
native binaries. `Engine.Tests/Governance/NativePackageGateTests.cs` compares each value against
the file in both directions, therefore a checksum is a rule and not a decoration.

### R-0010 · The boundary document is not correct but the index calls it canonical
- class: debt
- opened: 2026-08-25
- due: 2026-10-24
- extended: no
- refs: `docs/architecture/engine-runtime-boundaries.md`, `docs/INDEX.md:5`
Nobody changed this document after the first ADR. It is older than ADR-0009 to ADR-0014. It gives a
`project.json` format that never existed. It says that Manifold is the V1 backend, but phase P7a
shipped a managed substitute. It lists CI gates that nobody built.
Exit: a person rewrites the document. Or: the document moves to an archive and `INDEX.md` points
to a different document.
Closed 2026-09-22 - decided - the document moves to an archive - TASK-0025, v0.26
The document is at `docs/archive/engine-runtime-boundaries.md` with a header that forbids its use.
`docs/INDEX.md` now points at the section "Authority diagram" in `CLAUDE.md`. A rewrite was the
other exit and it was refused: the content that is correct lives in that section and in the ADRs,
therefore a rewrite would give a second place for one decision.

### R-0011 · Two diagnostic codes have no source that emits them
- class: question
- opened: 2026-08-25
- due: 2026-11-23
- extended: no
- refs: `docs/diagnostics.md:17,26`
No inbound queue exists, therefore no code emits `E-CMD-BUS-BUSY`. The fallback backend removes
the need for `E-GEOM-BACKEND-INIT`. Reserved codes are correct. An unlimited quantity of reserved
codes makes the register unreliable.
Exit: a source emits each code. Or: each code becomes permanently reserved and gives a reason.
Closed 2026-09-22 - decided - each code is reserved permanently - TASK-0025, v0.26
`docs/diagnostics.md` gains a section "Permanently reserved codes" that names each code and gives
the reason. The section is an addition, because CLAUDE.md permits an addition to that file and
nothing else. `Engine.Tests/Governance/DiagnosticsReserveGateTests.cs` bounds the quantity at two.
The entry asked about two codes. The answer is a limit, because a decision about two codes returns
as the same question at the third one.

### R-0015 · The CLI escapes each apostrophe in JSON output
- class: question
- opened: 2026-05-06
- due: 2026-10-20
- extended: 2026-08-25 (imported from open-questions.md; the original lifetime had already passed)
- refs: this entry replaces OQ-0002
`JavaScriptEncoder.Default` writes each apostrophe as a Unicode escape. The output is correct JSON.
The tool `jq` reads it correctly. A person who reads the raw output sees noise.
`UnsafeRelaxedJsonEscaping` corrects this, but it escapes fewer characters.
Exit: the CLI uses the different encoder. Or: accept the output.
Closed 2026-09-22 - decided - the command line uses the relaxed encoder - TASK-0025, v0.26
`Engine.Cli/JsonRenderer.cs` uses `JavaScriptEncoder.UnsafeRelaxedJsonEscaping`. A person reads that
output in a terminal. The word Unsafe names one risk: a page that writes JSON into HTML with no
further encoding. `Engine.Api.Http` keeps the default encoder for that reason, because a browser
client can put a response into a page.

### R-0019 · Five documents describe a repository state that no longer exists
- class: debt
- opened: 2026-09-23
- due: 2026-10-23
- extended: no
- refs: `docs/adr/README.md:7-10`, `docs/adr/README.md:51-54`, `docs/INDEX.md:37`, `docs/conventions.md:61`, `docs/templates.md:231-236`, `Engine.Tests/Governance/AdrGateTests.cs:17`, TASK-0027
TASK-0027 found six statements that were true once. The ADR index says that ADR-0015 exists only on
a branch that TASK-0023 deleted, and its legend gives four statuses of six, while a comment in the ADR
gate says that the legend agrees with the gate. `docs/INDEX.md` names `docs/architecture/`, which does
not exist. `docs/conventions.md` links to that directory and cites a `CLAUDE.md` section by an old
name. `docs/templates.md` says that two gates exist; eleven gate classes exist. An agent reads these
files first, therefore the limit is 30 days and not 180.
Exit: each statement agrees with the repository, and a gate fails when `docs/INDEX.md` names a path
that does not exist.
Progress 2026-09-25: TASK-0032 corrected the two statements in `docs/adr/README.md`. The legend now
gives the six statuses, and the section about ADR-0015 on a branch is gone.
Closed 2026-09-26 - resolved - TASK-0039, v0.34
Each of the fourteen statements that the rules review of 2026-09-25 lists in section 3.5 is
corrected or removed. `Engine.Tests/Governance/DocumentPathGateTests.cs` fails when `docs/INDEX.md`
names a path that does not exist, and when a gate class has no row in the gate table.

### R-0026 · A commit that touches a task file gets all the permits of that task
- class: risk
- opened: 2026-09-25
- due: 2026-10-25
- extended: no
- refs: `Engine.Tests/Governance/WriteSetGateTests.cs` (the test `Every_Changed_File_Is_Inside_The_Write_Set_Of_A_Changed_Task`), TASK-0032
The write-set gate lets each task file that a commit touches govern that commit. On 2026-09-25 the
change list of TASK-0032 received `Engine.Core/CommandBus.cs` as an injection, and the gate passed.
The reason: TASK-0034, TASK-0035 and TASK-0037 are new in the same commit, and each one permits that
file. A commit that plans work can therefore also change code, and no check sees it. A second
injection, a file that no task permits, failed as it must.
Exit: the gate limits the permits of a commit to the task that does the work of the commit. Or: the
owner accepts the risk and gives the reason.
Closed 2026-09-26 - resolved - TASK-0039, v0.34
The write-set gate reads the task that the commit trailer names, and only that task governs the
commit. A commit with no trailer that touches several task files fails. The injection of this
entry, the change list of v0.32 plus `Engine.Core/CommandBus.cs`, fails with TASK-0032 named and
fails with no task named.

### R-0029 · An idle subscriber receives 1,025 heartbeat frames and not one
- class: risk
- opened: 2026-09-30
- due: 2026-10-30
- extended: no
- refs: `Engine.Api.Http/WebSockets/Subscriber.cs:117-132`, `docs/reviews/2026-09-30-codebase-review.md` finding E8
The heartbeat loop writes a frame and starts again with no wait. A run on the real host gave 1,025
heartbeat frames at second 30 for one idle subscriber. While the channel is full of heartbeat frames,
the next event does not fit and the host disconnects the subscriber as lagged. No test waits for a
heartbeat.
Exit: the loop waits one interval after each frame, and a test with a short interval counts the
frames.
Closed 2026-09-30 - resolved - TASK-0044, v0.37
The loop moves the time of the last send when it writes a frame, so it waits one interval before
the next one. The run of the review, one idle subscriber for 36 seconds, gives 1 heartbeat frame
at second 30. A test with an interval of 100 ms counts at most eleven frames in one second.

### R-0032 · A failed test in the pipeline has no name that a person without a sign-in can read
- class: risk
- opened: 2026-10-01
- due: 2026-10-31
- extended: no
- refs: `.github/workflows/ci.yml` step "Test", TASK-0044, TASK-0034
The log of a job needs admin rights: the endpoint of the job log answered 403 on 2026-10-01. The
annotations of a check run are public. Two runs failed in the test step with no name: Ubuntu on
2026-09-30 (v0.38) and Windows on 2026-10-01 (run 36920665584). In each case the suite passed many
times on this computer, so the session could only guess the test.
Exit: the step "Test" writes the name and the message of each failed test as a public annotation, and
an injected failure shows it.
Closed 2026-10-03 - resolved - TASK-0045, v0.40
The step "Test" writes a .trx file, and `eng/report-failed-tests.js` writes each failed test as a
public annotation. On the branch `r0032-injection-2026-10-03`, run 37102594075, an injected failure
gave an annotation with its name on each of the three runners. The check-run API returned it with no
sign-in. On Windows the same run also named a real failure, which TASK-0034 then corrected.

### R-0018 - The native package records the commit of the wrong repository
- class: debt
- opened: 2026-09-22
- due: 2027-03-21
- extended: no
- refs: the nuspec inside `nuget/Engine.Geometry.Manifold.Native.3.5.2.nupkg`, `THIRD-PARTY-NOTICES.md` section 3, `ADR-0014 §5`
The nuspec holds `<repository type="git" commit="718eab0684178e4fdf7ef419cc4ff26484008705" />`. That
commit is not a Manifold commit. It is a commit in this repository, dated 2026-07-04, with the
subject "Merge pull request #8 from Hperruchon/p7b-finish". The description in the same nuspec says
"Version tracks the pinned Manifold commit", therefore the package gives incorrect information about
the origin of its binary. A reader cannot tell which source produced the payload.
Exit: a new build records the Manifold commit. The packing step in
`.github/workflows/build-manifold-native.yml` reads the commit of the Manifold checkout and not the
commit of this repository.
Closed 2026-10-07 - resolved - TASK-0048, v0.45
The pin job resolves the Manifold reference to its commit, the build checks it out, and the pack step
records it with the Manifold address and no query to git. The nuspec of
`nuget/Engine.Geometry.Manifold.Native.3.5.2.1.nupkg` holds `commit="11235e6b8ebea2dbed8aec4285685aafd3d95667"`
and no branch, and `NativePackageGateTests` holds it equal to the commit of the notices.

### R-0035 · The native package names a build folder as the search path of its dependency on Linux and macOS
- class: debt
- opened: 2026-10-06
- due: 2027-04-04
- extended: no
- refs: `.github/workflows/build-manifold-native.yml`, `nuget/Engine.Geometry.Manifold.Native.3.5.2.nupkg`, `Engine.Geometry.Manifold/ManifoldGeometryBackend.cs`, TASK-0036
`libmanifoldc` stores `/home/runner/work/3DEngine/3DEngine/build/src` on Linux and
`/Users/runner/work/3DEngine/3DEngine/build/src` on macOS as the search path of `libmanifold`, and
not `$ORIGIN` or `@loader_path`. On another computer the system loader does not find the dependency,
so the native backend never loaded on the Linux and macOS runners: the native tests skipped and the
hosts took the managed backend. TASK-0036 found it, and it loads the dependency first by its full
path as a workaround. The rebuild needs a manual run of the build workflow, which needs a sign-in.
Exit: the build workflow sets `$ORIGIN` and `@loader_path`, the repository holds the rebuilt package
with its checksum, and the workaround in `ManifoldGeometryBackend.TryLoadNative` is removed.
Progress 2026-10-06: TASK-0048 holds the rebuild, with the status `Ready`. It also removes the two manual
steps of a rebuild, if the owner answers yes to its question Q1.
Closed 2026-10-07 - resolved - TASK-0048, v0.45
The build gives the search paths `$ORIGIN` and `@loader_path`, a step on macOS removes the absolute
entry, and a check in the build job fails on a path of the build machine. The package 3.5.2.1 replaced
3.5.2, the workaround in `ManifoldGeometryBackend` is removed, and run 37540059266 passed on the three runners
with no native test skipped. A push of the pin file or of the workflow starts a rebuild, and the
package arrives on a branch that git fetches with no sign-in.

### R-0037 · `/schema/events` gives the name of each event kind and not its payload fields
- class: question
- opened: 2026-10-08
- due: 2027-01-06
- extended: no
- refs: `Engine.Api.Http/Schema/SchemaTypes.cs:28`, ADR-0021 item 6, ADR-0008 §9, TASK-0037
TASK-0037 asks that `/schema/events` list `body.consumed` "with its payload field `bodyId`". Each entry
of the endpoint holds the kind only, and ADR-0021 item 6 says only that the endpoint lists the kind.
TASK-0037 followed the ADR. An agent or a client that reads the schema cannot learn the payload of any
event kind, and must read the ADRs.
Exit: the owner decides if each entry gives its payload fields. A yes needs an amendment of ADR-0008
§9 and a task; a no closes this entry with the reason.
Closed 2026-10-08 · decided · ADR-0008
The entry was a decision and not a question. ADR-0008 §9 already says that `/schema/events` gives
the event kinds and their payload schemas, so the code disagrees with the ADR. The exit line above is
false: no amendment is needed. On 2026-10-08 the owner confirmed the payload fields. TASK-0055 corrects
the code, after TASK-0054.

### R-0034 · The pipeline can hang for six hours, and three tests depend on timing
- class: risk
- opened: 2026-10-04
- due: 2026-11-03
- extended: no
- refs: `.github/workflows/ci.yml`, `docs/reviews/2026-10-04-codebase-review.md` findings T8, T12 and T13
No job has a time limit, and `dotnet test` has no limit for a hang, so a test that hangs holds a
runner for 360 minutes and gives no annotation (T8). The heartbeat test measures a gap on the client,
the collection "real host" runs beside the concurrency tests, and the deadlock test can skip its work
on a slow runner (T12). The Windows run of 2026-10-01 failed in a test of this kind.
Exit: each job has a time limit, `dotnet test` stops a hang and names the test, and each test of T12
is corrected or the owner accepts it.
Progress 2026-10-04: TASK-0047 corrected T8. Each job has a time limit, the step "Test" stops a test
after two minutes, and the report script names the test that did not complete. Run 37189044285 on a
branch that is never merged stopped an injected hang after about 130 s on each runner and named it.
The script also reads a stopped run, which is a part of T13. T12 and the other part of T13 stay.
Progress 2026-10-08: during TASK-0051 one local run of the full suite ended with "test run aborted",
and its output is lost. Twenty later runs passed, thirteen with `--blame-crash`, and no run made a
crash dump. The cause is not known. TASK-0051 added two tests that start the real host. A second abort
must be read with `--blame-crash`, and it adds a part to T12.
Progress 2026-10-09: the heartbeat test of T12 failed again, on Windows in run 37963719832: heartbeat 3
came 0 ms after heartbeat 2, and the interval is 100 ms. The commits of that run did not touch the
code of the test or of the host. The limit of this entry is 2026-11-03.
Progress 2026-10-10: two tests of T12 failed in one run, 37997004258, of a commit that changed two
documents only: the heartbeat test on Windows (heartbeat 2 came 1 ms after heartbeat 1), and on macOS
the deadlock test of `HttpConcurrencyTests` ("No command completed"). T12 failed in three of the last
four runs, so each merge now depends on a run without it.
Closed 2026-10-10 · resolved · TASK-0059, v0.55
Each part of the exit is met. TASK-0047 gave each job a time limit and a stop for a hang that names
the test. TASK-0059 corrected the three tests of T12: the heartbeat test counts the frames, the
deadlock test starts its clock after the host is up, and the collection "real host" runs alone. An
injected slow runner failed the old tests and passed the new ones. The abort of one local run of
2026-10-08 did not come back in at least 26 later runs; a second abort gets a new entry. The parts of T13 that
this entry held stay with R-0031.
