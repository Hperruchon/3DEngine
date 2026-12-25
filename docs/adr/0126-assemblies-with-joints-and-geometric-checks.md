---
id: 0126
title: Assemblies with joints and their geometric checks have a date after P10c, and a load check follows them
status: Amended
topic: Charter, assembly
date: 2026-11-12
supersedes: []
superseded-by: []
amends: []
amended-by: ['0157', '0191', '0207', '0288']
affects:
  - docs/CHARTER.md
enforced-by: Design.Tests/Governance/ObjectiveReferenceGateTests.cs
---

# ADR-0126 — Assemblies with joints and their geometric checks have a date after P10c, and a load check follows them

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The charter listed "Assemblies" and "Simulation and analysis" as non-goals. On 2026-11-12 the owner asked for a work package
"design and validate an assembly with the AI", after the current queue and the 2D drawing track up to P10c, with the tilting
support of a light as the reference case. On that project a view at 45 degrees showed neither the collisions during the turn
nor the absence of a real locking link, so several variants were made again.

The proposal `e4ded768:docs/proposals/2026-11-12-assembly-with-ai.md` gives what exists at `main` bf864f0, the phases, their order and
their acceptance. Two facts of that study shape this record:

- No command gives a revolve, a union, a fillet, a hole or a thread, so the reference case may need features that the engine
  does not have.
- A mesh body from an STL file takes no edit (ADR-0083 item 4), so the parametric loop works on native parts only.

On 2026-11-12 the owner answered seven questions, D1 to D7.

## Decision

1. **The charter (D1).** Objective 11 changes: assemblies of the bodies of one part with joints, and the geometric checks of
   their motion (interference, gap, travel and envelope), have a place in the roadmap after P10c. Objective 16 changes: a
   load check of a printed part follows the assembly work. The list of the non-goals no longer names assemblies, and the
   non-goal "Simulation and analysis" excepts the geometric checks and the load check of this record. ADR-0207 adds three
   changes. Objective 11: a body of an assembly can be a mesh body, and the engine computes no force and no time.
   Objective 16: a free external program computes a simulation from an export file of the engine. The non-goal also
   excepts the poses of a motion. ADR-0288 item 4 changes this: we write the calculation of forces, of time and of strength
   ourselves, and `docs/charter-numbers.md` gives the new place of objectives 11 and 16.
2. **One part Document (D2).** The parts of a mechanism are bodies of one part Document, and a joint connects two bodies. An
   assembly of several part files (ADR-0071) stays later work.
3. **A move is a `Rotate` (D3).** A joint moves a body with `Rotate` commands (ADR-0112), one at the end of a drag or of an
   apply, and never one for each frame. The ADR of P11 studies the effect on the log first: the identity of a part through
   the chain, the turn about an axis that is not through the origin (ADR-0112 item 9), the length of the log, and the rule
   that the check of a travel is a query that writes nothing.
4. **The guarantee of a travel (D4).** The check samples the angle with a margin: at each sample the gap between two bodies
   must be more than the largest movement of a point of the bodies that turn before the next sample, so no contact between
   two samples is missed. The first contact angle is found to a stated tolerance, and the report states the step, the
   radius and the tolerance. A pair of parts whose contact is intended, as the two parts of a joint, is exempt
   (ADR-0157 item 5).
5. **Requirements in the Document (D5).** A requirement or an assumption is an entry of the Document: text, value, unit, its
   references, and a status: measured, estimated, to verify physically, or verified physically with a date and a result.
6. **The role of a body (D6).** An attribute of a body in the Document says that it is a part to print, a context volume, or
   excluded from an envelope.
7. **The print export (D7).** One STL file for each chosen part, in millimetres, after a check that its mesh is closed and has
   no degenerate triangle. A 3MF export comes later.
8. **The order.** After P10c the roadmap holds K10 (the reference case and its missing features); K15 (measures), K16
   (union and intersection) and R26 (the section view), then K11 (the pair check) and P17 (the guide for an agent); P15,
   P16 and R25 (the preview of a proposal and its accept); K17 (connectors), P11 (joints), P18 (groups), R23 and R27,
   with P13 (requirements) at the same time as P11; K12 (the travel), P14 (roles and print export), K13 (the envelope),
   P12 (the parametric loop) and R24 (the end-to-end scenario); then the rows of the later stages, and K14 (the load
   check) after R24 (ADR-0157 item 11). Each phase opens its task, and its ADR when it changes the Document or the
   contract, at its start.
9. **No code in this record.** The record changes the charter, the roadmap and the index of the ADRs only.

## Consequences

**Good:** the reference case becomes a test that a computed check passes, not a view that a person reads. The AI uses the
same commands and queries as the window.

**Bad:** the work is long, about 16 to 24 evenings before the load check, and it starts after P10c. A `Rotate` for each move
adds a body to the log for each move. The reference case may need features that come first.

## History

- 2026-11-12 · TASK-0353 · The record, with the answers D1 to D7 of the owner of 2026-11-12.
- 2026-11-12 · TASK-0353 · Shipped at v0.338.
- 2026-11-15 · TASK-0394 · ADR-0157 amends items 4 and 8: a pair whose contact is intended is exempt from the check of a
  travel, and the measures, the pair check and the preview of a proposal come before the joints.
- 2026-11-28 · TASK-0474 · ADR-0191 amends item 3: a joint moves a body with `PlaceBody`, an absolute placement, and not with `Rotate`.
- 2026-12-04 · TASK-0511 · ADR-0207 amends item 1: the charter words of objectives 11 and 16 and of the non-goal for motion, simulation and FEM.
- 2026-12-23 · TASK-0638 · ADR-0288 item 4 amends item 1: we write the calculation of forces, time and strength ourselves.
