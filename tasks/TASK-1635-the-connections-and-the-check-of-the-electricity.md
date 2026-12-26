---
id: 1635
title: A project keeps its connections, and the check of the electricity gives a word to each line
status: Done
phase: S5.6
opened: 2026-12-26
depends-on: [1634]
governed-by: [0004, 0007, 0008, 0012, 0013, 0016, 0018, 0019, 0021, 0028, 0029, 0031, 0033, 0037, 0045, 0060, 0072, 0083, 0089, 0112, 0114, 0127, 0129, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0188, 0190, 0191, 0193, 0194, 0195, 0197, 0198, 0200, 0201, 0203, 0211, 0215, 0220, 0223, 0226, 0227, 0231, 0232, 0235, 0236, 0237, 0239, 0240, 0242, 0245, 0246, 0247, 0249, 0250, 0252, 0254, 0255, 0256, 0259, 0262, 0263, 0264, 0265, 0275, 0288, 0289, 0291, 0292, 0297, 0298, 0299, 0301, 0302, 0304, 0307, 0400, 0401, 0604, 0605, 0606, 0607, 0608, 0609, 0610, 0613, 0616, 0800, 0805, 0807, 0808, 0810, 0812, 0813]
writes:
  create:
    - Design.Contracts/Wiring/ConnectionRecord.cs
    - Design.Contracts/Wiring/ElectricConditionsRecord.cs
    - Design.Contracts/Wiring/PinOrderRecord.cs
    - Design.Core/Commands/CableWires.cs
    - Design.Core/Commands/ConfirmPinOrderCommand.cs
    - Design.Core/Commands/ConfirmPinOrderCommandHandler.cs
    - Design.Core/Commands/ConnectPinsCommand.cs
    - Design.Core/Commands/ConnectPinsCommandHandler.cs
    - Design.Core/Commands/ConnectPlugsCommand.cs
    - Design.Core/Commands/ConnectPlugsCommandHandler.cs
    - Design.Core/Commands/DisconnectPinsCommand.cs
    - Design.Core/Commands/DisconnectPinsCommandHandler.cs
    - Design.Core/Commands/PinOrders.cs
    - Design.Core/Commands/SetConnectionCommand.cs
    - Design.Core/Commands/SetConnectionCommandHandler.cs
    - Design.Core/Commands/SetElectricConditionsCommand.cs
    - Design.Core/Commands/SetElectricConditionsCommandHandler.cs
    - Design.Core/Commands/WiringResults.cs
    - Design.Core/HistoryKinds/ConnectionKind.cs
    - Design.Core/HistoryKinds/ElectricConditionsKind.cs
    - Design.Core/HistoryKinds/PinOrderKind.cs
    - Design.Core/Queries/CheckElectricQuery.cs
    - Design.Core/Queries/CheckElectricQueryHandler.cs
    - Design.Core/Queries/GetElectricNetsQuery.cs
    - Design.Core/Queries/GetElectricNetsQueryHandler.cs
    - Design.Core/Wiring/ElectricCheck.cs
    - Design.Core/Wiring/ElectricLines.cs
    - Design.Core/Wiring/ElectricNets.cs
    - Design.Core/Wiring/ElectricSheet.cs
    - Design.Core/Wiring/PinSets.cs
    - Design.Core/Wiring/PowerCheck.cs
    - Design.Core/Wiring/PowerIsland.cs
    - Design.Core/Wiring/PowerParts.cs
    - Design.Core/Wiring/SignalCheck.cs
    - Design.Tests/Wiring/CheckElectricTests.cs
    - Design.Tests/Wiring/ElectricJudgeTests.cs
    - Design.Tests/Wiring/WiringCommandTests.cs
    - Design.Tests/Wiring/WiringProject.cs
    - docs/adr/0813-the-connections-and-the-check-of-the-electricity.md
    - tasks/TASK-1635-the-connections-and-the-check-of-the-electricity.md
  modify:
    - Client.App/StepTexts.cs
    - Client.App/Texts/ReasonTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
    - Design.Core/Commands/MechanicsResults.cs
    - Design.Core/Commands/RemoveComponentCommandHandler.cs
    - Design.Core/Data/DataSheetText.cs
    - Design.Core/Data/MechanicsValues.cs
    - Design.Core/DiagnosticCodes.cs
    - Design.Core/HistoryKinds/RecordKinds.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Electric/CircuitIsland.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Http/EventPayloadSchemaTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Persistence/OldProjectContent.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0812-the-electric-part-and-its-sheet.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/design/sheets/electronique.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - Design.Mechanics/**
    - Design.Tests/Data/Cases/**
    - Design.Tests/Electric/Cases/**
    - Design.Tests/Mechanics/Cases/**
    - testdata/**
---

# TASK-1635 — A project keeps its connections, and the check of the electricity gives a word to each line

## Context

The row S5.6 of `docs/design/order.md`. A project keeps its electric parts, but it does not know which pin joins which pin. ADR-0813 gives the decision.

## Goal

A person or an agent joins the pins of a project and gets a word for each question of its circuit. No absent value gives "good".

## Scope (in)

- Three records, six commands, and the queries `GetElectricNets` and `CheckElectric`.
- `RemoveComponent` removes and names the connections of its part.

## Scope (out)

- The window: S5.8. The fuse against its wire in a short circuit and the sum of the signal currents: S5.10. The paths: S5.13. The motion: S6.5.

## Acceptance criteria

- [x] The cases 8, 17, 18 and 45 pass through the commands.
- [x] The removal of a part names its connections, and a removed body changes no electric answer.
- [x] A free pin, a part with no sheet, an unknown value, two sources on one net and an order of pins that nobody confirmed each have a word, and none is "good".
- [x] Each kept old project opens with the same design and keeps its bytes.
- [x] Another agent accepts ADR-0813.

## Progress

- 2026-12-26 — The records, the commands, the queries, the check and the tests are written.
- 2026-12-26 — The codes, the texts and the documents are written.
- 2026-12-26 — The review found nine faults in the lines. All are corrected, with a test for each. Its second look accepted ADR-0813 and gave two low points, corrected too.

## Outcome

Status: Done · the commit that closes this task · v0.745

## Method

- Mechanical: the commands, the queries and the documents. The gates hold them.
- Judgement: what is "not-verified" and what is refused, in ADR-0813 item 9.
- Weakest: the check of a circuit of many blocked motors is slow on one weak source.

Self-review: three planted faults on the word. The judge or a case found two. The third one, a lost limit for a closed part, passed first, so a test was added.
