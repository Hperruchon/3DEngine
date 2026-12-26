---
id: 0223
title: The route of an agent to its fork - the commands of an agent on the desktop go to its fork, and only the person opens and saves
status: Accepted
topic: Surface, agent, window
date: 2026-12-07
supersedes: []
superseded-by: []
amends: ['0019', '0092', '0214', '0220']
amended-by: []
affects:
  - Design.Core/DiagnosticCodes.cs
  - Design.Api.Http/DesignHost.cs
  - Design.Api.Http/AgentFork.cs
  - Design.Api.Http/Endpoints/CommandsEndpoint.cs
  - Design.Api.Http/Endpoints/QueriesEndpoint.cs
  - Design.Api.Http/Endpoints/DocumentEndpoint.cs
  - Design.Api.Http/Endpoints/AgentForkEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Client.Desktop/DesktopSurface.cs
  - Client.Desktop/DesktopSession.cs
  - Client.Desktop/DesktopHost.cs
  - Client.Desktop/HostedSession.cs
  - Client.App/SessionScreen.cs
  - Client.App/Window/ProposalPanel.cs
  - Design.Tests/Http/AgentRouteTests.cs
  - Client.App.Tests/AgentRouteWindowTests.cs
  - Design.Tests/Guides/AgentGuideExamplesTests.cs
  - Client.App.Tests/ProjectPathTests.cs
  - Client.App.Tests/StlOpenTests.cs
  - Client.App/LocalSessionHost.cs
enforced-by: Design.Tests/Http/AgentRouteTests.cs
notes: Phase P17b, TASK-0533. The owner took Q1 A of ADR-0214 on 2026-12-05 and G2 A on 2026-12-06 (ADR-0213 item 14), and said "Start P17b" on 2026-12-07. Items 2 and 3 hold the choices of the session that the row asks this record to make; the owner can change them.
---

# ADR-0223 — The route of an agent to its fork: the commands of an agent on the desktop go to its fork, and only the person opens and saves

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The desktop serves the surface on the Document of the person (ADR-0019 item 3). Until this record an agent could change that
Document with `POST /commands`, with no accept. The guide for an agent said "propose first", and agents broke that rule: a rule in
text only is a rule that an agent will break (`CLAUDE.md`, "Method").

ADR-0214 item 1 (Q1 A, 2026-12-05) gave "one door": while a write policy of the desktop is on, `POST /commands`,
`POST /document/open` and `POST /document/save` give HTTP 409 and tell the agent to propose. A start option turns the policy off
for one run, and the top bar then says "AGENT CHANGES DIRECTLY". The review of the roadmap changed the door (G2 A, 2026-12-06,
ADR-0213 item 14): the agent gets a fork of the Document that stays open (row P27, ADR-0220), and row P17b sends the commands of
an agent to its fork in place of the refusal. The row asks this record to decide where `POST /document/open`,
`POST /document/save` and a query of the agent go.

## Decision

1. **The commands of an agent go to its fork (amends ADR-0019 item 2, ADR-0092 item 2 and ADR-0214 item 1).** The host has a
   write policy, `DesignHost.CommandsToFork`. The desktop sets it, and `design-api-http` does not. While it is on:
   - `POST /commands` applies the command to the fork of the agent (ADR-0220), and never to the Document of the person. The
     first command opens the fork at the version of the Document, as `POST /fork` does. The answer is the result of the fork, with
     the same shape, the same refusals and the versions of the fork, as `POST /fork/commands` gives it. A name that no handler
     knows gets `E-CMD-UNKNOWN` from the bus of the fork, so the event goes to no client of the Document of the person.
   - Only the accept of the person changes the Document: the agent asks for a review with `POST /fork/review`. The route
     `POST /proposals` stays, for a short change.
   - A host with no fork cannot set the policy.
2. **A query of the agent reads its fork while one is open (the choice of the session).** On a host with the policy,
   `POST /queries` reads the fork while it is open, also in review, as `POST /fork/queries` does, so an agent that knows only
   `POST /commands` and `POST /queries` reads the result of its own commands. With no fork it reads the Document of the person and
   opens no fork. `GET /document`, `GET /events`, each export, each route of `/proposals` and `PUT /assets` keep the Document of
   the person.
3. **Only the person opens and saves the Document on the desktop (the choice of the session, as ADR-0214 item 1).** On a host
   with the policy, `POST /document/open` and `POST /document/save` give HTTP 409 with the new code `E-API-PERSON-ONLY`. An open
   replaces the Document of the person, and a save names the file of the person, so neither is a change that the person can
   accept as a proposal.
4. **The start option of a direct run (ADR-0214 item 1).** The setting `Desktop:AgentDirect` (true or false, false by default)
   turns the policy off for one run of the desktop: the commands of an agent change the Document directly, and an agent can open
   and save. The top bar then says "AGENT CHANGES DIRECTLY" in amber, with the dot of "AGENT IS WAITING", when no other word of
   the agent shows: "AGENT IS WAITING" and "AGENT IS WORKING · n commands" take its place. The tools do not dim, and no arc shows.
   A value that is not true or false stops the start with the exit code 2, as each other setting of the desktop.
5. **The charter line "No consumer has a privilege".** Each consumer of the surface keeps the same commands, the same queries and
   the same events. The host decides who commits without a review: on the desktop, the person in the window; on
   `design-api-http`, each client. So the line stays true and needs no new text (G2 A). The window gets no command, no query and
   no event that the surface does not give: its accept is the accept of a proposal of ADR-0092.

## Alternatives considered

- **The refusal of ADR-0214 item 1.** `POST /commands` gives HTTP 409 and tells the agent to propose. The agent then has no place
  to check its work, so the owner replaced it with the fork (G2 A).
- **`POST /queries` always reads the Document of the person.** An agent that sends `POST /commands` and then reads a body with
  `POST /queries` gets "not found" for the body that its command made. The route of the fork must give the agent its own result.
- **A save of the agent on the desktop.** A save changes no Document, but it gives the file of the person a new name and a new
  place, and the window shows the file. The person saves in the window.
- **A fork that opens only with `POST /fork`.** An agent that knows only `POST /commands` then gets `E-API-FORK-NOT-FOUND` for its
  first command. The first command opens the fork.

## Consequences

- Good: the rule "propose first" is mechanical on the desktop. An agent that does not know the fork still works on a copy, and
  the person sees its work as one proposal after `POST /fork/review`.
- Good: no change of `Design.Contracts`, of the log or of the replay. One new code.
- Bad: while its fork is open, an agent on the desktop reads the Document of the person only through `GET /document` and the
  events, not with a query. The fork follows each commit of the person (ADR-0220 item 3), so the fork is the Document of the person
  with the commands of the agent. A later row can add a route if an agent needs the query.
- Bad: the versions in the answers of `POST /commands` on the desktop are the versions of the fork, and `GET /document` gives the
  version of the Document of the person. The guide says so.
- Bad: a script that drove the desktop with `POST /commands`, `POST /document/open` or `POST /document/save` needs the setting
  `Desktop:AgentDirect`. Two tests of the desktop now give it.

## History

- 2026-12-07 · TASK-0533 · Accepted with the answers Q1 A of 2026-12-05 and G2 A of 2026-12-06 of the owner. Shipped at v0.517.
- 2026-12-18 · TASK-0567 · No decision changes. ADR-0251 moves the queue of the proposals to `Design.Core/Proposing/` and the
  parts of the desk that read it to `Client.App/QueueDesk.cs`, and the affects field names the new files.
- 2026-12-26 · TASK-0680 · No decision changes. The affects field follows the pieces of ADR-0310.
