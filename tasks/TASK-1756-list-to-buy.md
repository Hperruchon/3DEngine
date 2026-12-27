---
id: 1756
title: The list to buy, with its one CSV writer, on the PC and on the phone
status: Done
phase: B11.8
opened: 2026-12-27
depends-on: []
governed-by: [0262, 0263, 0267, 0884, 0889]
writes:
  create:
    - Client.App/CsvTable.cs
    - Client.App/Window/ShoppingTool.cs
    - Client.App/WindowDispatch.Shopping.cs
    - Design.Core/Queries/GetShoppingListQuery.cs
    - Design.Core/Queries/GetShoppingListQueryHandler.cs
    - Design.Tests/Queries/ShoppingListTests.cs
    - docs/adr/0889-the-list-to-buy-counts-each-copy.md
    - tasks/TASK-1756-list-to-buy.md
  modify:
    - Client.App.Tests/StartScreen.cs
    - Client.App/ProjectFiles.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/AppWindow.cs
    - Client.App/Ui/WindowCommands.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Client.App/WiringNotice.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - docs/adr/0262-an-instance-of-a-body.md
    - docs/adr/0263-a-pattern-of-a-body.md
    - docs/adr/0267-the-bookcase-scenario.md
    - docs/adr/README.md
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
---

# TASK-1756 — The list to buy, with its one CSV writer, on the PC and on the phone

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

A person sees which screws, nuts and bought parts the design needs, with the copies counted, and saves the table.

## Acceptance criteria

- [x] C24: one rail gives 4 screws, two rails 8, three rails 12. The clamp gives 1 screw M6 x 60 and 1 nut, or the missing nut.
- [x] The list opens in "Fabriquer" on the PC and on the phone, and its button writes the CSV beside the project.

## Progress

- 2026-12-27: query, screen and writer are complete.

## Outcome

Status: Done · the commit that closes this task · v0.904

## Method

Self-review: the page with real lines, on the two layouts, showed that the counts and the names were not drawn. The common test
of the screens reads the data of a line and not its drawing, so it did not find this. The lines now show them, and the
saved table was read back.
