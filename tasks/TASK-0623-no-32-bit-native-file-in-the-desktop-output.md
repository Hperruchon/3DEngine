---
id: 0623
title: The build output of the desktop holds no native file of a 32-bit runtime
status: Done
phase: P0.255
opened: 2026-12-20
depends-on: [0622]
governed-by: [0025, 0275]
writes:
  create:
    - tasks/TASK-0623-no-32-bit-native-file-in-the-desktop-output.md
    - Directory.Build.targets
    - Client.App.Tests/BuildOutputRuntimeTests.cs
  modify:
    - tasks/TASK-0623-no-32-bit-native-file-in-the-desktop-output.md
    - tasks/TASK-0622-the-steps-of-the-phone-run-by-adb.md
    - Directory.Build.targets
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid: []
---

# TASK-0623 — The build output of the desktop holds no native file of a 32-bit runtime

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding V88 of the codebase review of 2026-11-06 (low): `Client.Desktop/bin/Debug/net10.0/runtimes/` holds `win-x86`, `linux-x86`,
`android-x86`, `android-arm` and `linux-arm`, from the packages of SDL and of Dear ImGui. CLAUDE.md, determinism rule 5, and
ADR-0061 item 5: no program ships a file of 32-bit x86. The phone part is fixed (the APK names `android-arm64;android-x64`).
On 2026-12-20 the owner asked for the findings of a desktop package ("1 and 2").

## Goal

No build output of the solution holds a native file of a 32-bit runtime, and a test fails when one comes back.

## Scope (in)

1. `Directory.Build.targets`: after each build, remove the folders of `win-x86`, `linux-x86`, `android-x86`, `android-arm`,
   `linux-arm` and `win-arm` from `runtimes/` of the output, also a folder that an earlier build left.
2. `Client.App.Tests/BuildOutputRuntimeTests.cs`: the output of the test project and of the desktop hold none of these
   folders, and hold `win-x64`.

## Scope (out)

- A package of the desktop (`dotnet publish`): none exists yet.

## Acceptance criteria

- [x] A clean build of `Client.Desktop` gives `runtimes/` with no folder of a 32-bit runtime.
- [x] With an empty `Directory.Build.targets`, both rows of the test fail; with the file, both pass.
- [x] The write-set check and `eng/repo-gates` pass, and continuous integration passes on the branch.

## Outcome

The output of the desktop holds `android-arm64`, `android-x64`, `ios`, `linux-arm64`, `linux-x64`, `osx`, `osx-arm64`, `osx-x64`,
`win-arm64` and `win-x64`. V88 is fixed.

## Method

The target removes folders after the build. A filter of the copied items needs an item that no gate reads
(`DependencyDirectionGateTests`), and a filter does not remove a folder that an earlier build left.

Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-20: the target, the test (2 rows, injection), entry v0.607. Records the green run of TASK-0622. Closed at v0.607.
- 2026-12-20: run 50619791797 of the branch (`09800a4c`) passed at attempt 1; merged to `main` at `4298815c` (TASK-0624).
