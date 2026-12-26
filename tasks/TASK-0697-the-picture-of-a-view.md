---
id: 0697
title: The page Fabriquer writes a picture of a view
status: Done
phase: B7.8
opened: 2026-12-26
depends-on: [0695]
governed-by: [0009, 0289, 0292, 0317, 0817, 0824]
writes:
  create:
    - Client.App.Tests/ViewPictureTests.cs
    - Client.App/ViewPicture.cs
    - Client.Core/Imaging/Png.cs
    - tasks/TASK-0697-the-picture-of-a-view.md
  modify:
    - Client.App.Tests/Png.cs
    - Client.App.Tests/ProjectPathTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App/**
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/**
  forbid:
    - CLAUDE.md
    - Design.Contracts/**
    - Design.Core/**
---

## Context
A person who shares a part had only a screenshot, with the controls on it.

## Goal
One button gives a picture of 1920 x 1080 from a saved view, with its light, its shadow and no control.

## Scope (out)
The picture for the assistant (B16.12), and a picture of each part on the sheet of ADR-0817.

## Acceptance criteria
- [x] The picture equals the saved view, with its light and its shadow, within the limit of the picture tests.
- [x] It has no control, no selection and no section.
- [x] The button gives the file on PC and phone.

## Progress
- 2026-12-26: the picture, the button and the file.

## Outcome
Status: Done · the commit that closes this task · v0.835

## Method
Pictures of three views and of the page at 1440 x 900 and 384 x 823, read by eye.
Self-review: the view comes from the Document at the press, so a view that another person changed or removed is not an old one.
The review of the diff found one fault: a refused dialog replaced the bytes of the open one. It is corrected, with its case.
