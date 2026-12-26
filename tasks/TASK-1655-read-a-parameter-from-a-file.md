---
id: 1655
title: Read a parameter from a file
status: Done
phase: P0.523
opened: 2026-12-26
depends-on: []
governed-by: [0016]
writes:
  create:
    - Design.Tests/Cli/CliParamTests.cs
    - tasks/TASK-1655-read-a-parameter-from-a-file.md
  modify:
    - Design.Cli/ArgParser.cs
    - Design.Cli/Usage.cs
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Contracts/**
    - CLAUDE.md
---

## Context
V257. Windows refuses a long argument. A data sheet can have 65536 bytes.

## Goal
Give a file path for a parameter and keep the text of the value.

## Scope (in)
- The parser, the help text and the tests of the command line.

## Scope (out)
- The rules for the content of a data sheet and the conversion of values.

## Acceptance criteria
- [x] A command accepts a data sheet of 65536 bytes from a file.
- [x] The error names the file and the cause for a missing file, excess size or invalid UTF-8.
- [x] A literal value can start with `@` or contain `=`.
- [x] The build and the tests of the change pass.

## Progress
- 2026-12-26: The search for `=@` found no use in tracked files.
- 2026-12-26: All six new cases failed with the old parser. All 49 command line tests then passed.
- 2026-12-26: The local program applied a data sheet of 65536 bytes from a path with spaces.

## Outcome
Status: Done · the commit that closes this task · v0.776

## Method
Mechanical: Split the pair at the first equals sign. Read at most four bytes beyond the text limit.
Judgement: Use `@@` for a literal initial `@`. Exclude the optional UTF-8 byte order mark from the limit.
Weakest: The search cannot check scripts outside the repository.
Self-review: I read the diff and checked the file size limit and the escape in the help text.
