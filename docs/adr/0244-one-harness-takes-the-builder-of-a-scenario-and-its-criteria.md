---
id: 0244
title: One harness takes the builder of a scenario and its criteria as data
status: Accepted
topic: Tests, scenarios
date: 2026-12-15
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Tests/Scenarios/ScenarioHarness.cs
  - Design.Tests/Scenarios/ScenarioFixtures.cs
  - Design.Tests/Scenarios/ScenarioReport.cs
  - Design.Tests/Scenarios/ScenarioHarnessTests.cs
  - Design.Tests/Assembly/SixpackCase.cs
  - Design.Tests/Assembly/BookcaseCaseTests.cs
  - Design.Tests/Assembly/LidCase.cs
  - Design.Tests/Governance/DependencyDirectionGateTests.cs
  - Design.Tests/Hosting/DispatchSurfaceGateTests.cs
  - Design.Tests/EventSinkContractTests.cs
  - eng/scenario-run/Program.cs
  - eng/scenario-run/ScenarioRun.csproj
enforced-by: Design.Tests/Scenarios/ScenarioHarnessTests.cs
notes: P28. G12 item 5 A of 2026-12-06 (ADR-0213 item 14). The owner answered four questions on 2026-12-15.
---

# ADR-0244 — One harness takes the builder of a scenario and its criteria as data

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The roadmap has three scenarios of real objects: the bookcase of the owner with the panels of its open case (K10a, the shelf of
the review of the owner on the PC), the support of the lamp (K10b) and the SIXpack (R37). Until P28 each one had its own test
class, its own copy of the helpers that read a box, and its own save and open. The review of the roadmap of 2026-12-06 found
this, and the owner took G12 item 5 A: "A scenario harness takes a builder and its criteria as data, so the shelf, the lamp and
the SIXpack are fixtures." Row P28 does it, before R45.

On 2026-12-15 the owner said "start" and answered four questions:

- **The form of the criteria.** "Records of data": each fixture is a builder and a list of typed criteria.
- **The old tests.** "Move into the harness": the tables become data of the fixtures, and only the special tests stay.
- **The SIXpack.** "Fixture that needs files": it reads the STL files of the owner and skips where they are absent.
- **The reach.** "Tests and a program" (not the recommended "Tests only"): a program builds one fixture and prints each
  criterion.

## Decision

1. **A scenario.** A scenario has a name, its row, a builder and a list of criteria. The builder sends commands through a
   `DocumentSession` and gives the handle of each body that a criterion names, by its name in the scenario. The harness
   (`ScenarioHarness.Run`) builds the Document in a new session on a new backend, checks each criterion in the order of the
   scenario, and gives one outcome for each: the text of the criterion, pass or fail, and a detail. One failure does not stop the
   next criterion. A builder that fails gives one failed outcome with its message, and the harness checks no criterion. The
   harness does not assert: a test asserts that each outcome passes, and the program prints them. A scenario that reads the
   robot files of the owner says so, and its builder takes their folder from the setting `ENGINE_ROBOT_FILES`.
2. **The kinds of criteria.** Each kind is a record of data, and the harness holds the one check of each kind:
   - `BodiesAre`: the builder gives exactly these names, and the Document holds exactly their bodies; with `DocumentNames`,
     the name of each body in the Document is its name in the scenario;
   - `BoxIs`: the box of a body, exactly, or each bound to a tolerance in mm (a curved body gives the box of its facets);
   - `LowestAt`: an envelope, the lowest point of the box of a body is at a height or above;
   - `PairIs`: the pair check of two bodies gives a class, the pair is intended or not, and it is no fault;
   - `JointCountIs`: the count of the joints of the Document;
   - `NoFault`: the check of the Document as it is (`CheckPoses` with one empty pose) finds no fault, with a list of intended
     pairs and a margin;
   - `FitsAre`: `CheckFits` gives a word for the Document, and exactly these lines, each with its function, its word, its reason and
     its total gap (TASK-0670);
   - `SaveAndOpen`: a save and an open give the same body records, the same box of each body and the same version, with no
     warning. The harness checks it last.

   A new kind is a new record and one new case of the check. A criterion is data, so a fixture holds no code of a check.
3. **The program.** `eng/scenario-run` builds one fixture on the native backend and prints one line for each criterion,
   "pass" or "FAIL" with its detail, and a last line with the count. The exit code is 0 when each criterion passes, 1 when a
   criterion fails, and 2 for a wrong use: no name, a name of no fixture, or the SIXpack with no folder of robot files. The
   option `--robot-files <folder>` comes before the setting. The program compiles the harness, the report, the fixtures and the
   builders of `Design.Tests`, as `eng/bookcase-compare` compiles the builder of the bookcase, so the program and the tests
   use one harness. The report (`ScenarioReport`) holds the logic, and a test runs it; `Program.cs` gives it the arguments,
   the console, the fixtures, the native backend and the setting. The program is a headless client with the rules of a client
   (the dependency gate, the dispatch surface and the sink of events). The pipeline builds it and does not run it.
4. **The fixtures.** `ScenarioFixtures` holds seven:
   - "bookcase" (K10a): 19 bodies with their names, the box of each body exactly, and a save and an open;
   - "lamp" (K10b): 7 bodies with their names, the box of each body (to 0.5 mm for a curved body), the mount within 60 mm
     under the crossbar, the class of each of its 21 pairs at 0 degrees, and a save and an open;
   - "bookcase-modules": the modules of the bookcase;
   - "sixpack" (R37), with the robot files: 28 bodies, 24 joints, and no fault in the Document as built, with the lid in the body
     and each cap around its front hip servo as the intended pairs and a margin of 5 mm;
   - "lid-good", "lid-rubs" and "lid-no-function" (B1.7): a box and its lid, with the words of `CheckFits` and a save and an open.
     `KeptLidTests` builds the same three lids and holds the words on the screen.

   The tables of the bookcase and of the lamp move from their test classes into the fixtures, apart from the builders, so a
   wrong size or place in a builder fails a criterion. The builder of the SIXpack moves from its test class into
   `SixpackCase`. The special tests stay in their own files: the 150 turns of a module of the bookcase and the intersections
   of the pairs of the lamp that the bound refused (until TASK-0645), and the walk, the proposals and the URDF file of the SIXpack.

## Consequences

- A new scenario of a later row (R45, the Spiderbot) is a builder and a list of criteria, with no new helper.
- The owner can run a fixture where the robot files are, and read each criterion: `dotnet run --project eng/scenario-run --
  sixpack --robot-files <folder>`.
- The fixtures of the bookcase and of the lamp, and the tests of the harness, move a body, so they need the native backend.
  In continuous integration they cannot skip. The SIXpack skips there, as before, because the robot files are not in the
  repository.
- A criterion of a kind that the harness does not know gives a failed outcome, not a pass.

## Alternatives considered

- **Named check functions.** Flexible, but each fixture holds code, and the owner asked for criteria as data.
- **A JSON file of criteria for each fixture.** The owner can read it without C#, but it is a new format to keep, and the
  program already prints each criterion in words.
- **Keep the old tests beside the harness.** The same tables are then checked twice, and a change of a table needs two edits.
- **Tests only.** It was the recommended option; the owner chose a program too, so a fixture can run where the robot files are.

## History

- 2026-12-15 · TASK-0557 · Accepted.
- 2026-12-24 · TASK-0645 · No test runs the fixture "lamp" now, and the two special tests of the bookcase and of the lamp (the 150 turns, the
  refused pairs) are gone (ADR-0290 item 3). The program `eng/scenario-run` still runs the fixture.
- 2026-12-25 · TASK-0670 · One more kind of criterion, `FitsAre`, and three fixtures of a lid.
