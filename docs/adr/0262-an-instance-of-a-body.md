---
id: 0262
title: An instance of a body has the shape of its source at its own placement, and follows each change of that shape
status: Amended
topic: Contracts, assembly
date: 2026-12-18
supersedes: []
superseded-by: []
amends: []
amended-by: ['0617']
affects:
  - Design.Contracts/BodyRecord.cs
  - Design.Core/Commands/AddInstanceCommand.cs
  - Design.Core/Commands/AddInstanceCommandHandler.cs
  - Design.Core/Commands/InstanceFollow.cs
  - Design.Core/Commands/PlaceBodyCommandHandler.cs
  - Design.Core/CommandBus.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Features/FeatureList.cs
  - Design.Core/Features/KernelProjection.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Queries/GetBodyInfoQuery.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Commands/InstanceTests.cs
  - Design.Tests/Persistence/DocumentFileTests.cs
  - Design.Core/HistoryKinds/StepFollow.cs
  - Design.Core/ShapeSteps/**
enforced-by: Design.Tests/Commands/InstanceTests.cs
notes: Row P20, first part P20a, TASK-0578. The owner answered Q0 to Q4 with "all a" on 2026-12-18. The session split the row in P20a and P20b.
---

# ADR-0262 — An instance of a body has the shape of its source at its own placement, and follows each change of that shape

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0157 item 1 gives the second stage of the assembly track: instances of a body inside one Document. Row P20 asks for a
source and its instances, each with a place and no geometry of its own, and a copy as a new source. The row says "After R24",
and its ADR decides the model with the result of P11.0. P11.0 gave the placement of a body (ADR-0191): a body has a shape in its
own frame and a placement, and each reader of the geometry applies the placement.

The owner answered five questions on 2026-12-18 with "all a":

- Q0 A: start P20 before R24, because the instances need no result of R24.
- Q1 A: an instance is a body record with a new optional field `Source` and its own placement, so each reader of the bodies
  sees it as a body.
- Q2 A: the commands `AddInstance` and `MakeIndependent`.
- Q3 A: an edit of the source changes each instance, at its own placement.
- Q4 A: a removed source leaves its instances, and they become unresolved, as the joints do after `RemoveBody` (ADR-0259).

## Decision

1. **The record (Q1 A).** `BodyRecord` gets the optional field `Source`: the identifier of the body whose shape an instance has,
   or null for a body with a shape of its own. An instance has the kind `Instance`, the geometry key of its source and its own
   placement. `GetBodyInfo` and `GetBodies` give the field `source`. The backend holds one solid for the source and its instances, so an instance has no geometry of its own. The owned
   kernel builds the solid of an instance from the solid of the live end of the chain of its source, in the frame of that body,
   and applies the placement of the instance; so do its curves and its map. The placement of the source is not a part of the
   shape of an instance.
2. **The command (Q2 A, first part).** `AddInstance` takes the identifier of a live body and the seven numbers of a placement, as
   `PlaceBody` takes them, and gives the new body the identifier of its command. The checks of the placement are the checks of
   `PlaceBody` (ADR-0191 item 3). An instance of an instance has the source of that instance, so each instance names a body
   with a shape of its own. The log holds the seven numbers and no angle (determinism rule 2).
3. **The follow (Q3 A).** After the handler of each command, in the same commit, the bus gives each instance the geometry key
   and the fault of the live end of the chain of its source, before the joints follow (ADR-0227 item 1), so the joints read the
   new shape. One Undo reverses the command and the follow together. A step that consumes an instance, for example a
   `Translate`, a `Rotate`, a boolean or a `Hole`, is refused with `E-INSTANCE-CONSUMED`: `PlaceBody` moves an instance and
   `RemoveBody` removes it. The refusal comes after the handler and before the log holds the command, so a step whose handler
   refuses first keeps its own code.
4. **A source that is gone (Q4 A).** When the chain of the source ends in a `RemoveBody`, or in a consumer that is not on a
   chain, the instance keeps its last geometry key and gets the fault `W-INSTANCE-SOURCE-GONE`. An Undo gives the record before.
   `AddInstance` refuses an instance with no live source as a source.
5. **The split of the row.** P20a holds items 1 to 4. P20b holds `MakeIndependent` (Q2 A, second part): an instance becomes a
   body with a shape of its own, which a later edit of its source does not change. The owned kernel builds each shape from the
   steps in effect now, so a frozen shape needs a step that the kernel can build again; P20b decides it in its own ADR.

## Alternatives considered

- **A list of instance records beside the bodies (Q1 B).** Each reader of the bodies must then read a second list.
- **Instances that keep the old shape (Q3 B).** Then an instance is a copy, and the row asks for a copy as a separate command.
- **Instances that go with their source (Q4 B).** A removal then removes bodies that the person did not name.
- **A follow in each handler.** The follow of the joints already runs in the bus after each command (ADR-0227 item 1); one
  more step there reaches each command, including a later command.
- **An instance that a step can consume.** The backend gives the new body the shape of the source at that step, but the owned
  kernel reads the source as it is now, so the two would differ after a later edit of the source.
- **`MakeIndependent` in this row.** See item 5.

## Consequences

**Good:** a part that a design uses several times has one shape. An edit of the source changes each instance in one step.

**Bad:**
- A Translate or a boolean of an instance needs P20b first.
- The window shows an instance as a body of the kind "Instance"; it has no mark of its source yet.

## History

- 2026-12-18 · TASK-0578 · Accepted.
- 2026-12-25 · TASK-0657 · No change of a decision. The code moved from the command bus to `Design.Core/HistoryKinds`, so `affects` names it.
- 2026-12-25 · TASK-1203 · The code of the steps is in `Design.Core/ShapeSteps/` (ADR-0602), so `affects` names it. No item changes.
- 2026-12-25 · TASK-1227 · ADR-0617 amends items 1 and 3: an instance can hold a mirror, and its geometry key is then its own key.
