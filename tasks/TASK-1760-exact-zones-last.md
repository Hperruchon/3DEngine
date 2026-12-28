---
id: 1760
title: The cuts and the holes of a free form stay exact
status: Done
phase: B9.4
opened: 2026-12-28
depends-on: [1740, 1741]
governed-by: [0028, 0289, 0292, 0824, 0879, 0880, 0891]
writes:
  create:
    - tasks/TASK-1760-exact-zones-last.md
    - docs/adr/0891-the-exact-zones-of-a-free-form-come-last.md
    - Design.Core/Commands/KeepMatterCommand.cs
    - Design.Core/Commands/KeepMatterCommandHandler.cs
    - Design.Core/FreeForm/**
    - Design.Core/Queries/GetUnfreedZonesQuery.cs
    - Design.Core/Queries/GetUnfreedZonesQueryHandler.cs
    - Design.Tests/FreeForm/UnfreedZoneTests.cs
  modify:
    - Design.Tests/Hosting/AllCommandsTests.cs
    - docs/**
    - Design.Core/**
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/**
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/FreeForm/Cases/**
    - Design.Tests/Assembly/**
---

# TASK-1760 — The cuts and the holes of a free form stay exact
## Goal
A free form takes cuts, holes and added matter that stay exact. Out of scope: a window (B9.6) and the checks of walls, clearance and mass (B9.5).
## Acceptance criteria
- [x] The cases C8, C12, C13, C14, C16 and C33 pass with the numbers of B9.0.
- [x] A form that goes through an exact face or cuts the part in two is refused with a place, and the body does not change.
- [x] A cut that is shorter at its open end gives "it depends" and its useful depth, never "good".
- [x] No old project changes, and the saved file has no new field.
## Method
- `MixedShape` makes the free skin, the kept matter, the cuts and the added matter. `ZoneCheck` reads the mesh of the part and finds each exact face again (ADR-0891).
- Judge: random boxes with cuts and pulls. The free base without cuts says, by a ray, if a point behind each exact wall is in matter. This way uses no part of `ZoneCheck`.
- Before the review, the judge gave no false word on the seeds 1 to 60 (16 of them were refused). Three seeds where a wall loses matter stay in the test.
- Planted faults: a lost face that is not seen, and an end of a cut that is not shortened. The first had no test with the first seeds, thus the seeds changed.
- Limits: a cut that is not a hole and that loses matter has no useful depth, only "it depends". A boolean step after the free base takes no free tool body.
- Review: the useful depth was too large when a pull moved a mouth of a through hole past the middle, thus a false "good". Each mouth is now one closed line. The six inputs of the review are a test.
- Second look: a plug that a later union puts into a cut left "good" and a depth. Such a cut now has no depth. A cut that ends in a pocket now has its depth. The inputs are rows of the same test.
Self-review: the diff was read again. The four gate failures (step interface, name of the mesh class, scenes of the write gate, size words) are corrected.
## Outcome
Status: Done · the commit that closes this task · v0.914
