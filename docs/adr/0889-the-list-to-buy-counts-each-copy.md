---
id: 0889
title: The list to buy counts the hardware of each copy, and one writer makes each table
status: Accepted
topic: Assembly, clients
date: 2026-12-27
supersedes: []
superseded-by: []
amends: ['0262', '0263', '0267']
amended-by: []
enforced-by: Design.Tests/Queries/ShoppingListTests.cs
---

# ADR-0889 — The list to buy counts the hardware of each copy, and one writer makes each table

## Context

ADR-0262 item 1 and ADR-0263 item 1 give a copy the shape of its source, and no hardware. ADR-0267 says it for the bookcase. A person
who buys from the project would then buy the screws of one rail for two rails.

## Decision

1. The query `GetShoppingList` calculates the count from the project. A copy counts the hardware of its source again. The project keeps
   no record for it, so an old project does not change.
2. A screw through a clear hole with no nut and no thread gives the line "missing" for its nut. When the engine cannot say what
   holds the screw, the line says "unknown". No answer says that the list is complete.
3. A bought body of the catalogue gives one line for each kind, with its count.
4. `CsvTable` is the one CSV writer of the app. The wiring notice uses it. The next lists use it too.

## Consequences

- A tight hole counts as a hold. The engine does not know if a person taps it, so a nut can be absent with no word there.
- A copy that became independent has no source, so its screws are not counted until the person adds them.
- Each piece costs about half a second. The window reads the list away from the frame and shows « Vérification en cours ».
