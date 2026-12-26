---
id: 0800
title: The texts of the window are in one file for each language
status: Accepted
topic: Clients, language
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0091', '0102']
amended-by: []
affects:
  - Client.App/Texts/**
  - Client.App/StepTexts.cs
  - Client.App/Client.App.csproj
  - Client.App/Ui/LibraryContext.cs
  - Client.App/Window/StartSheet.cs
  - Client.Desktop/DesktopSurface.cs
enforced-by: Design.Tests/Governance/WindowTextGateTests.cs
notes: Row P0.277, TASK-1603. Part W5 of docs/design/annex.md, section 3.
---

# ADR-0800 — The texts of the window are in one file for each language

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The window has its texts in the code, in English. The owner reads French, and the plan wants French first (`docs/design/screens.md`,
section 2.6). Milestone 2 replaces each present screen, so a translation of these screens is lost work. The atlas of the fonts has Latin-1
only: œ, the curved apostrophe and the three dots are absent.

## Decision

1. **One file for each language.** `Client.App/Texts/fr.json` and `en.json` hold a flat list of keys and texts, in alphabetical order.
   A key has the form `<area>.<name>`. The assembly holds the files, so the PC and the phone have the same texts.
2. **One way to a text.** The code calls `WindowTexts.Get` with a key that is a constant of the source. A task that adds a key adds its
   text to each file in the same commit.
3. **The language.** The window takes the language of the system. If this language has no file, the window is in French.
4. **A choice for one run.** The setting `Desktop:Language` of the desktop takes `fr` or `en`. The choice that a person makes in the window
   and that the device keeps is not made yet (R-0700).
5. **A missing key fails a test.** The gate reads each key of the code and each file. If a key is missing at run time, the
   window shows the key itself, and never an empty control.
6. **The atlas (amends ADR-0091 item 2).** Each font has Latin-1, œ, Œ, the curved quotes and the three dots. A test reads each character of the
   language files in each font. A text with another character adds it to the atlas in the same commit.
7. **No literal text in a drawing call.** The gate follows a text that a call of Dear ImGui draws, back through the code of `Client.App`. A list
   gives the old places, and it can only become shorter. A piece of `Client.App/Window/` has no old place. A unit such as "mm" is a
   text too: it comes from the document or from a language file.
8. **The first screen (amends ADR-0102 item 5).** The question before a change of project says "Save as…", "Continue without saving" and "Back to
   the part", and the same in French. "Continue without saving" replaces "Discard", because the journal stays. "Back to the part"
   replaces "Cancel", because « Annuler » means undo only. What each answer does does not change.

9. **A text outside the window (P0.278).** `WindowTexts.Say` gives the text of a key in the language of the window, with its values in
   the places {0} and {1}. `ReasonTexts` gives the sentence of a diagnostic code, and `StepTexts` the name of a step. The code stays the same
   in each language. The French sentence says what the code means, and the English one is the message of the design side until P0.279.
   A test refuses a code or a command with no sentence.

## Alternatives considered

- **A resource file of .NET (`.resx`).** It gives a satellite assembly for each language and a generated class. The plan names JSON files.
- **A class with one constant for each key.** The compiler then finds a wrong key. But each new text changes one more shared file,
  and four lanes add texts. The gate finds the same fault.
- **A search for each literal text in the folder of the window.** It refuses the names of the items that a test reads.

## Consequences

**Good:** a new screen is in French and in English on its first day. A forgotten text fails before the merge.

**Bad:** until B2.15 the window has two languages on a French system: the question is in French and the rest is in English. The gate does not
follow a text from outside `Client.App`: a message of the design side has its French sentence from its code (item 9). It
also does not follow a function that the code keeps in a variable, the variable of a query, a list that `Array.ForEach` gives
to a function, and a text that a method writes into an argument. Two calls that share a method can give a line of the list that nobody draws.

**The rest:** P0.278 moved the texts outside `Ui/`. `TASK-1204` lists the texts that wait for a screen of milestone 2, with the row of each one.

## History

- 2026-12-25 · TASK-1204 · Item 9 added: the messages, the reasons and the steps. Another agent reviewed the change.
- 2026-12-25 · TASK-1603 · Accepted during the run (ADR-0289): another agent reviewed the record and the change.
- 2026-12-25 · TASK-0673 · No decision changes. The affects field follows the pieces of the window of ADR-0309.
- 2026-12-26 · TASK-0677 · Row B2.10 removes the old start page. The affects field names the start sheet.
