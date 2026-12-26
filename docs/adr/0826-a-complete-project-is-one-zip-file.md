---
id: 0826
title: A complete project is one ZIP file, and only the bytes that the app writes open
status: Accepted
topic: Persistence, clients
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0044']
amended-by: []
enforced-by: Design.Tests/Persistence/CompleteProjectTests.cs
---

# ADR-0826 — A complete project is one ZIP file

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A `.3de` file names its STL files and images by their SHA-256, and the store of the account has their bytes (ADR-0044). On
another computer, such a project opens with missing parts. Sheet `vis-montage.md`, 4.6, asks for one ZIP file with both.
The ZIP file comes from outside, so a wrong one must do no harm.

## Decision

1. **The file.** `StoredZip` writes it: no compression, one date, names in order. It holds `assets/<sha256>` for each asset that the document
   names, then `project.3de`. The form of the `.3de` file does not change. An asset that the store does not have refuses the export.
2. **The limits.** 1000 files, 64 MiB for the document, 16 MiB for each asset (ADR-0044), 256 MiB for the ZIP file.
3. **The reader is strict, and it is ours.** It makes each head and the list at the end again with `StoredZip`, and compares the bytes. A file with
   another byte is refused with `E-IO-COMPLETE-REFUSED`. The sheet names the reader of .NET. That reader takes the list at the end and does
   not compare it with the heads, so two programs can see two projects in one file. It also holds a list with no limit.
4. **Two passes.** The first pass reads all, compares each hash with its name, and writes nothing. Then the document goes to a file `.new`, and the engine
   opens it with the assets of the ZIP file. Only then do the assets go to the store and the document takes its name. On a PC, the new
   project is beside the ZIP file with a free name. On a phone, it is work with no address. Nothing writes to the ZIP file.
5. **The window.** The action "Complete project..." writes the file. "Open..." takes `.3de` and `.zip`.

## Consequences

- A ZIP file that another program packed again does not open, also when its content is correct. The person opens the `.3de` file.
- If the disk becomes full in the second pass, correct assets can stay in the store. Their name is their hash, so they do no harm.
- The phone uses its save dialog. It has no share sheet.

## History

- 2026-12-26 · TASK-1659 · The record, with row B11.21.
