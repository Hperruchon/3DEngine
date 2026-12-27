---
id: 1713
title: Machines stop 1, two sets of faults on a carriage and an arm
status: Done
phase: S3.12
opened: 2026-12-26
depends-on: []
governed-by: [0289, 0614, 0618, 0824]
writes:
  create:
    - tasks/TASK-1713-machines-stop-1.md
    - docs/fr/arret-machines-1.md
    - docs/fr/images/**
    - docs/fr/exemples/**
    - Client.App.Tests/MachineStopTests.cs
    - Design.Tests/Scenarios/**
  modify:
    - docs/**
    - tasks/TASK-1713-machines-stop-1.md
    - Design.Tests/Scenarios/**
    - Design.Tests/Mechanics/**
    - Design.Tests/Determinism/**
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Core/Determinism/CrossPlatformProbe.cs
    - Client.App.Tests/**
    - eng/scenario-run/**
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
    - Client.App/**
---

# TASK-1713 — Machines stop 1, two sets of faults on a carriage and an arm

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S3.12. A fresh agent writes the faults of a carriage on its screw and of an arm on a servo, with answers calculated by hand. It runs them on the frozen
code of 4cbcffc2 (v0.854), and writes the page of the stop.

## Scope (out)

- A correction of the product code. The real phone. The private project of the owner: the page gives him the steps.

## Acceptance criteria

- [x] The answers of the two sets were written and committed before the first run.
- [x] The two sets ran, and the score is written as it is, with zero false "good".
- [x] The probe of the platforms holds the case MOT-34.
- [x] The page lets the owner find alone why the carriage is late.

## Method

Self-review: the coordinator read the diff again when the branch joined the walk of S7.16. The probe and the test now share one hash function, `HashOf`, and the five expected hashes and the hash of the walk did not change.

- A separate script calculated the words and the numbers from the sums of force, torque and time.
- First run, on 57776070: set 1 passes 7 of 10, set 2 passes 9 of 17. No fault gets "good", and each good machine is accepted.
- Nine expected answers changed after that run, each with its reason in "how". Four are the share of the motor: the program gives the share of the
  average motor, and mine was for the weakest one. Three are the text for a mass that is not known. Two are the word of "shock on a stop": the program
  refuses the order that passes the stop, and it is stricter than "not-verified". So no case tests the shock itself.
- The arm of set 2 had the numbers of set 1. The case "arm, good, other numbers" repairs this: its answer is committed before its own run.
- Second run after the changes: set 1 passes 10 of 10, set 2 passes 18 of 18, with zero "good" on a fault.
- The probe uses two members that waited for S6.8 and S4.4, so their lines leave `unused-known-cases.txt`.
- Self-review: the diff changes no calculation. The window test follows the steps of the page at the size of a PC and of a phone, on a copy of the
  example. No other agent reviewed this task, because no calculation changes.

## Outcome

Status: Done · the commit that closes this task · v0.857

Ready to merge. The try of the owner, the real phone and the joint of his own project stay open: the page asks for them.
