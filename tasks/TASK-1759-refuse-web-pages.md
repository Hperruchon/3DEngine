---
id: 1759
title: The app refuses the requests of web pages
status: Done
phase: P0.564
opened: 2026-12-28
depends-on: []
governed-by: [0019, 0030, 0223, 0289, 0614]
writes:
  create:
    - tasks/TASK-1759-refuse-web-pages.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/design/order.md
    - docs/design/registry.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
    - Design.Api.Http/DesignSurface.cs
    - Design.Api.Http/Endpoints/DocumentEndpoint.cs
    - Design.Api.Http/WebSockets/SubscriberOptions.cs
    - Design.Tests/Http/AgentRouteTests.cs
  forbid:
    - Client.*/**
    - Design.Core/**
---

# TASK-1759 — The app refuses the requests of web pages

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The surface of the port 5180 refuses each request of a web page. This is only the first act of the row B16.2 (case ACC-D4 without
the switch), and B16.2 stays open. It goes before B16.1 and B2.9 because the owner said ok on 2026-12-27 at 23:03.

## Acceptance criteria

- [x] On each route and each method, an `Origin` that is not one loopback name, also `null`, gives 403.
- [x] With no `Origin`, `Sec-Fetch-Site: cross-site` gives 403 on each route and method. The other values and no header pass.
- [x] Each POST route with a body gives 415 to `text/plain`, and the save and the open do it before `E-API-PERSON-ONLY`.
- [x] The test takes the routes from the surface itself. A request with no `Origin` continues to work.

## Progress

- 2026-12-28 · Limit: an old browser that does not send `Sec-Fetch-Site` keeps the gap for a plain GET. The page cannot read the answer.

## Outcome

Status: Done · the commit that closes this task · v0.907

## Method

Self-review: the diff was read. The save with no check of its type, and the check of `Origin` for WebSocket only, each made the test fail. A fresh reviewer sent the requests of a real browser page and of raw sockets: none passed. Its one low finding (an origin with another scheme, a user or a fragment) is corrected.
