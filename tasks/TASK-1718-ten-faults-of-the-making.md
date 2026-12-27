---
id: 1718
title: Ten faults of the making by a fresh agent, and the margins of box 1
status: Done
phase: B7.11
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0613, 0614, 0615, 0824]
writes:
  create:
    - tasks/TASK-1718-ten-faults-of-the-making.md
    - Design.Tests/Scenarios/MakingFaultsTests.cs
  modify:
    - docs/**
    - eng/test-floor.txt
    - docs/fr/arret-boites-1.md
    - docs/register.md
    - tasks/TASK-1718-ten-faults-of-the-making.md
    - Design.Tests/Scenarios/MakingFaultsTests.cs
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1718 — Ten faults of the making by a fresh agent, and the margins of box 1

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal
Prove that the check of the making says no false "good", and give milestone 8 the three smallest margins of box 1.

## Scope (out)
No correction of the engine. No printed part.

## Acceptance criteria
- [x] Ten faults or more with the right word, place and number. No "good" on a fault.
- [x] The good parts are "good".
- [x] The sheet gives the three smallest margins of box 1.

## Method
- The agent calculated each answer from sections 7.4 to 7.7 of the sheet, and committed it before the first run. It did not read the code of the check.

- First run, on the frozen commit f1cc07ed2: 10 of 13 faults, 2 of 3 good parts, no false "good".
- The four other cases were gaps with no material: the app said "not-verified", as the sheet asks. The inputs now have a material. The case "no material" was added after the run. No expected answer of the 19 changed. The reader writes 0 and not -0.
- Last run: 14 of 14 faults, 3 of 3 good parts. An overhang, a bridge and a small foot are information (section 7.7): the word stays "good".
- Older tests already prove the five other faults of the list of M7-11, so they get no new case:
  - layer 0.20 on box 1: `LayersTests.The_Gap_In_Height_Of_Box_1_Has_The_Word_Of_M7_8_For_Each_Thickness` ("refused").
  - pocket 6.74: `LockTurnTests.A_Bought_Bit_In_A_Printed_Pocket` ("refused").
  - new name, and a file that is out of date: `MakingDialogsTests.The_Folder_Of_The_Pc_Gets_The_Files_And_Case_M7_18_Says_If_They_Are_Up_To_Date`.
  - project of an older version: `OldProjectTests.A_Project_Of_An_Older_Version_Opens_With_The_Same_Design`.
  - mirrored part: `MakingFilesTests.A_Mirrored_Copy_Of_M7_27_Has_Its_Own_File`.
- The owner said yes on 2026-12-27: a hook drawn by hand stays "not-verified". The page of the stop and R-0201 say it.

Self-review: the diff has one test file, one place in the sheet, the page of the stop, R-0201 and this file. The temporary probe of the margins is deleted.

## Outcome
Status: Done · the commit that closes this task · v0.858
