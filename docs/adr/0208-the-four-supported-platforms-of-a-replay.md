---
id: 0208
title: The four supported platforms of a replay and the proof of each one
status: Amended
topic: Determinism, charter
date: 2026-12-04
supersedes: []
superseded-by: []
amends: ['0061']
amended-by: ['0288']
affects:
  - eng/compare-determinism.js
  - eng/android/smoke-emulator.sh
enforced-by: Design.Tests/Governance/SupportedPlatformsGateTests.cs
notes: Phase P0.211, TASK-0512. Finding C2 of the council of 2026-12-04, and the answer C2 A of the owner on the same day.
---

# ADR-0208 — The four supported platforms of a replay and the proof of each one

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Anti-objective 16 said that a replay gives the same result on Windows, Linux and macOS, each on x64 and arm64, and on Android
on arm64: seven platforms. Objective 8 said that a gate verifies each one continuously (ADR-0061 item 1). The council of
2026-12-04 (`e4ded768:docs/proposals/2026-12-04-architecture-council.md`, finding C2, high) found these facts:

- `.github/workflows/build-manifold-native.yml` builds the native library for five runtime identifiers: win-x64, linux-x64,
  osx-arm64, android-arm64 and android-x64. A host stops when the native library does not load
  (`Design.Geometry.Manifold/BackendChoice.cs`), so win-arm64, linux-arm64 and osx-x64 cannot start.
- The job "Gate" of `.github/workflows/ci.yml` hashes the replay on three runners: win-x64, linux-x64 and osx-arm64. The
  emulator job hashes android-x64. No job hashes android-arm64, the ABI of the reference phone.
- ADR-0035 item 9 and ADR-0040 item 3 said that the pipeline proves x64 and arm64 on each desktop system.
- No gate compared the text of the charter with the pipeline.
- The write-set check did not protect `eng/compare-determinism.js` and `eng/android/smoke-emulator.sh`, which decide the proof.

The owner chose option A of the finding. The charter names only the platforms that the engine builds and proves. The phone is a
manual proof with a date.

## Decision

1. **The supported platforms are win-x64, linux-x64, osx-arm64 and android-arm64.** `docs/limits.md`, section
   "The platforms", and `CLAUDE.md` say so. Until ADR-0288 the charter held the sentences as anti-objective 16. This
   amends ADR-0061 item 1.
2. **The pipeline proves win-x64, linux-x64 and osx-arm64,** and android-x64 in the emulator. The build for android-x64 exists
   only for the pipeline.
3. **A person proves android-arm64** with the reference phone, by step 10 of `docs/android-test-sheet.md`. The ledger records
   the date and the hash. R-0090 holds the proof that is missing, with a date.
4. **`SupportedPlatformsGateTests` compares the lists.** It reads the section "The platforms" of `docs/limits.md` only
   (ADR-0288 item 8). It fails in these conditions:
   - the supported platforms of `docs/limits.md` and of `CLAUDE.md` differ;
   - the platforms that the pipeline proves differ from the runners of the job "Gate" or of `eng/compare-determinism.js`;
   - the job "android-emulator" does not run `eng/android/smoke-emulator.sh`, or the script does not compare android-x64;
   - a supported platform has no native build, or no proof by the pipeline or by a person;
   - the native build adds a platform other than android-x64;
   - the folders `runtimes/` of the native package in `nuget/` differ from the native build.
5. **The two scripts of the proof are gate files** of the write-set check (`Judge.IsGateFile`). A task names each one exactly
   to change it.
6. **A missing hash of the emulator fails the run.** The job "android-emulator" has no `continue-on-error`, and
   `eng/android/smoke-emulator.sh` fails when the program gives no hash (ADR-0074 item 4). The job "Compare the determinism
   hashes" then compares the three desktop runners and gives a warning, but the run is red because the emulator job failed.

## Consequences

**Good:** `docs/limits.md` states only what the pipeline and a person prove. A new runner or a new native build that it does not
name fails a gate.

**Bad:** win-arm64, linux-arm64 and osx-x64 are not supported. The proof on the phone is manual, so it can be weeks old.

**Next:** R-0090. A runner of arm64 for Windows or Linux, or an emulator of arm64, can add a platform with a new ADR.

## History

- 2026-12-04 · TASK-0512 · The answer C2 A of the owner. A review agent found that item 6 said that a failed emulator job gives a
  warning only; the run is red in that case, and item 6 says so.
- 2026-12-23 · TASK-0638 · ADR-0288 item 8 amends items 1 and 4: the sentences of the platforms moved from the charter to
  `docs/limits.md`, with no change of meaning.
