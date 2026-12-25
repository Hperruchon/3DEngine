---
id: 0600
title: The pins of the three programs that check our numbers, and their checked download
status: Accepted
topic: Simulation, tests
date: 2026-12-24
supersedes: []
superseded-by: []
amends: ['0207']
amended-by: []
affects:
  - eng/judges/**
  - eng/mujoco-judge/**
enforced-by: Design.Tests/Pipeline/JudgeToolTests.cs
notes: Phase P0.282, TASK-1200. The owner permitted the three downloads in the go of 2026-12-24.
---

# ADR-0600 — The pins of the three programs that check our numbers, and their checked download

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

We write our own calculation of motion, strength and electric boards, and a free program checks our numbers, only in our tests
(ADR-0207 item 8, ADR-0288 item 4). Item 8 named MuJoCo as the first candidate and left the other programs to a later package. A
judge from another file or another version gives other numbers, and nobody then knows which side is wrong. The owner permitted
three programs, each with its version, in the go of 2026-12-24 (`docs/design/order.md`, section 3). Together they have 1.04 GB, and
one of them has no published checksum.

## Decision

1. **The three judges.** MuJoCo 4.2.0 checks the motion, CalculiX 2.24 the strength of a part, and KiCad 10.0.9 the electric board.
   `eng/judges/judges.json` holds the pin of each one: the address of its maker, the size, the SHA-256, where this checksum comes
   from, the licence, the SHA-256 of the unpacked program, and the way to ask it for its version.
2. **A new version** needs a new pin, the permission of the owner, and a new run of each case of that judge.
3. **A file that is not the pinned one is refused.** `eng/judges/get.js` compares the size, then the SHA-256, and only then it
   unpacks. A refused download leaves the disk. A file with a wrong signature or a wrong version stays, and each run refuses it again.
   The folder of the judge gets its name only when its program has the pinned SHA-256 and gives the pinned version.
4. **CalculiX has no published checksum.** The first download gives it: the program prints the value and stops, and a person or an
   agent writes it in the pin. This value proves that a later file is the same file. It does not prove the first one.
5. **The solver of CalculiX is `ccx_i4_static.exe`.** The archive has three solvers. The two others need a library of Intel that is
   not in the archive, and the owner did not permit another download.
6. **An installer is checked and not started.** KiCad also needs the valid signature of its maker. Row S9.15 adds its installation to
   `get.js`.
7. **A judge stays outside each repository**, in the folder that the setting `ENGINE_JUDGE_TOOLS` names. `get.js` refuses a folder
   inside a repository, also behind a link. No program, library or file of a judge is ever committed.
8. **A judge runs by hand, on the development PC only.** A program in `eng/` starts it; code of `Design.*` starts no external program
   (ADR-0207 item 1). Its numbers go into the repository with the program, the version, the SHA-256, the date, the case and the
   tolerance. The usual tests compare our result with these numbers. No usual test starts a judge, and no test is skipped because
   a judge is absent.
9. **An absent judge did not run.** `eng/judges/check.js` gives one line for each judge: "present", "absent", "wrong checksum" or
   "wrong version". Only "present" gives the exit code 0.

## Alternatives considered

- **A download in the pipeline.** Each run would then need 1.04 GB from three servers, and a server that does not answer would make
  the run red.
- **A package manager** (npm, conda or winget). It adds one more party between the maker and the PC, and it can choose another version.
- **The CalculiX of conda-forge.** It has a published checksum, and it needs six more packages.

## Consequences

**Good:** the rows S2.7, S8.13 and S9.15 start with a program that is checked. A committed number names the exact file that gave it.

**Bad:** the first file of CalculiX has no proof but the encrypted address of its author. A program that calculates wrongly is found
by the first case with a known formula, and a malicious one is not. A judge on one PC only means that no other computer can repeat
the numbers without the same download. `check.js` compares the program that gives the version, and not
each other unpacked file. The way to ask KiCad for its version is not tried before S9.15, which also pins its program.

**Next:** S2.7 and S8.13 use the judges that are on the PC. S9.15 installs KiCad.

## History

- 2026-12-24 · TASK-1200 · Accepted by another agent, on the conditions of ADR-0289 item 7. The owner permitted the downloads.
- 2026-12-25 · TASK-1624 · `affects`: the program `eng/mujoco-judge` that runs the judge of S2.7. No decision changed.
