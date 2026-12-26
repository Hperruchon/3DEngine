---
id: 0220
title: The fork of the agent - a second session that stays open, its commands as the proposal, and the replay at each commit of the person
status: Amended
topic: Surface, agent, window
date: 2026-12-06
supersedes: []
superseded-by: []
amends: ['0092', '0185']
amended-by: ['0223', '0248']
affects:
  - Design.Core/Preview/DocumentFork.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Api.Http/AgentFork.cs
  - Design.Api.Http/Endpoints/AgentForkEndpoint.cs
  - Design.Api.Http/Endpoints/ProposalsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/DesignHost.cs
  - Design.Api.Http/DesignSurface.cs
  - Client.Desktop/HostedSession.cs
  - Client.App/SessionScreen.cs
  - Client.App/Window/ProposalPanel.cs
  - Client.App/Ui/WindowUi.Fixed.cs
  - Design.Tests/Http/AgentForkTests.cs
  - Client.App.Tests/AgentForkWindowTests.cs
  - Client.App/LocalSessionHost.cs
enforced-by: Design.Tests/Http/AgentForkTests.cs
notes: Phase P27, TASK-0529. The owner took G2 A and G12 A of the review of the roadmap on 2026-12-06 (ADR-0213 item 14), and said "Start new P27". Items 1, 3, 4 and 5 hold choices of the session about the routes, the codes, the limit and the bound; the owner can change them.
---

# ADR-0220 — The fork of the agent: a second session that stays open, its commands as the proposal, and the replay at each commit of the person

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0092 lets an agent propose from 1 to 16 commands, and the person accepts or rejects them in the window. ADR-0185 runs the
commands of a proposal on a fork of the Document for its preview, and frees the fork after each preview. So an agent that works
on a long task has two bad choices: it sends its commands to the Document of the person, or it sends many small proposals and the
person decides each one with no view of the whole. The agent also cannot check its own work before it asks the person.

ADR-0214 item 5 gave a draft: a proposal that the agent fills and then marks ready. The review of the roadmap by five agents with
no earlier context found that the draft gives the agent no place to check its work (G2). The owner answered G2 A on 2026-12-06
(ADR-0213 item 14): "the agent gets a fork of the Document that stays open (row P27). It sends normal commands and queries to its
fork and reads its own checks. Its log since the base is the proposal, and only the Accept of the person changes the Document of
the person. The fork replaces the draft of ADR-0214 item 5". G12 A adds: "P27 measures the time of its replay at each commit of
the person". Row P27 asks for a fork from a checkpoint only if the measure does not pass the limit.

## Decision

1. **The fork and its routes.** The host gives an agent one fork of the Document (`DesignHost.Fork`, class `AgentFork` in
   `Design.Api.Http`). The fork is a second `DocumentSession` with its own backend from the factory of ADR-0185 item 2. The routes:
   - `POST /fork` opens the fork at the version of the Document of the person: HTTP 201 with the state. When a fork is open, the
     route gives its state with HTTP 200.
   - `GET /fork` gives the state: `state` (`working`, `review` or `failed`), `baseVersion`, `version`, `proposalId`,
     `commands`, `failedIndex`, `failedCode`, `dropped` and `error`.
   - `DELETE /fork` closes the fork, HTTP 204. A proposal of the fork stays in the queue.
   - `POST /fork/commands` takes the body of `POST /commands`, and `POST /fork/queries` the body of `POST /queries`.
   - `POST /fork/review` takes `{ "summary": string }` and gives the proposal, HTTP 201 (item 5).

   The codes are new: `E-API-FORK-NOT-FOUND` (HTTP 404, no fork is open), `E-API-FORK-IN-REVIEW` (HTTP 409),
   `E-API-FORK-FULL` (HTTP 409) and `E-API-FORK-FAILED` (HTTP 500, the fork could not replay the log of the Document). A host
   with no factory gives HTTP 501 with `E-API-NOT-SUPPORTED`. `Design.Core` gives the public `DocumentFork.Open` and
   `DocumentFork.Close` for a fork that stays open; the caller owns the backend.
2. **The fork stays open (amends ADR-0185 items 2 and 5).** The fork of an agent lives from `POST /fork` to `DELETE /fork`, a
   failure of its replay, or the stop of the host. Its backend lives as long as it does. So the bound of ADR-0185 item 5 gets one
   more Document with a backend and at most 256 commands (item 4) for each host. The forks of the previews do not change.
   A replay (item 3) opens its new fork before it closes the old one, so that a replay that a request cancels leaves the old
   fork open: for that time the fork holds two backends, and a preview of the proposals can add one more (finding E270 of the
   codebase review of 2026-12-18 (b), TASK-0599).
3. **The replay at each commit of the person (amends ADR-0185 item 3).** The subscription of the fork marks it behind at each
   commit of the person and asks its worker for one replay. A burst of commits gives one replay. The replay copies the log
   inside a read, opens a new fork, and applies the commands of the agent again in their order. The first command that does not
   apply cuts the list: `failedIndex` and `failedCode` name it, as in a preview, and `dropped` holds it and each later command.
   The cut stays in the state until the next command of the agent. An edit of the person is intent (ADR-0214 item 2), so the
   agent builds on it.
   - **The measure (G12 A).** TASK-0529 measured the time of one replay at a commit of the person, with 40 commands of the agent,
     a Debug build, the native backend, one run on the computer of the owner: on the shelf (58 entries in the log) 2 ms; on the
     SIXpack of the owner (69 entries) 10 ms, and 14 ms for the open of the fork.
   - **The limit.** One replay with 40 commands takes less than 2 seconds. The measure is far below it, so the fork from a
     checkpoint is not built. `AgentForkTests` holds the limit on the SIXpack when its files are on the computer.
     Until TASK-0645 a test also held it on the shelf.
4. **The commands of the agent (amends ADR-0092 item 2).** The surface checks a command for the fork as it checks an envelope of
   a proposal, and the fork applies it as `POST /commands` does. The answer is the result of the fork. Only a command that the
   fork applied joins the list, with no expected version, because the accept applies the list as a group at the version of its
   result (ADR-0188 item 6). A command that the fork knows gives an earlier version and does not join. The fork holds at most
   256 commands. Each command of the fork has the group of the fork, so the bus refuses an `Undo` and a `Redo` with
   `E-CMD-GROUP-MOVE` (ADR-0188 item 4), as in the accept of a proposal: the commands of the fork are the proposal, and the host
   names no command (ADR-0016). The agent closes the fork and opens a new one to go back. The queries of the agent read the fork, also in review.
5. **The review and the window (amends ADR-0092 items 3 and 7).** `POST /fork/review` adds the commands of the fork to the queue
   as one proposal, with the summary of the agent, inside a read of the Document of the person. The proposal counts in the 8
   open proposals, and it holds the commands of the fork, so it can hold more than 16. Its arc, its preview, the label of R43 and
   its accept are those of each proposal: the accept is one `ApplyGroup` and one step of undo with the key of the version
   (ADR-0188 item 6). While the proposal waits or applies, the fork takes queries and no command, and it does not replay. When
   the person accepts, the list is empty and the fork replays on the new base. When the person rejects, when the agent withdraws
   or when the accept fails, the agent gets its list back. ADR-0248 item 1: the review also takes `targets`, with the form and
   the checks of the targets of a proposal against the Document of the person.

   While the fork is open and not in review, and no proposal waits, the top bar says "AGENT IS WORKING · n commands" in the
   place of "AGENT IS WAITING", in the colour of a quiet text, with the same dot. The tools do not dim, and no arc shows. When
   the word does not fit, it is "AGENT IS WORKING · n". The window reads the count with no lock (`AgentFork.Count`).
6. **The life of the fork.** The fork lives in the memory of the host, and it is lost when the desktop closes. The fork sends no
   event to a client, and the Document of the person, its log, its version and its events change only at the accept.

## Alternatives considered

- **The draft of ADR-0214 item 5.** The agent fills a proposal and marks it ready. The agent cannot check its work with a query
  before the review, so the owner rejected it (G2 A).
- **A fork from a checkpoint.** The fork keeps the state of the Document at its base and applies only the new commits of the
  person. It is faster for a long log, but it needs a copy of the state of a session. The measure gives 10 ms on the SIXpack, so
  the row does not ask for it.
- **The replay at the next request of the agent only.** It is simpler, but the count of the window then stays old until the agent
  asks again. The worker replays at the commit, and each request also replays when the fork is behind.
- **An `Undo` on the fork that removes the last command.** It is useful, but the row does not ask for it, and a later task can add
  it at a low cost.

## Consequences

- Good: the agent checks its work with the same queries as the person, and the person sees one proposal for one task.
- Good: no new event kind, no change of `Design.Contracts`, and no new field in the log.
- Good: the routes of the fork are a new door for each client of the surface, so the charter line "No consumer has a privilege"
  stays true. Row P17b sends `POST /commands` of the desktop to the fork.
- Bad: one fork for each host. Two agents share it. A later row can give a fork to each agent.
- Bad: a replay applies the whole log again. The measure is far below the limit today; a document with a much longer log can
  need the fork from a checkpoint.
- Bad: after a reject, the word "AGENT IS WORKING" comes back at the next request of the agent or the next commit, not at once.

## History

- 2026-12-06 · TASK-0529 · Accepted with the answers G2 A and G12 A of the owner of 2026-12-06 (ADR-0213 item 14). Shipped at
  v0.513.
- 2026-12-07 · TASK-0533 · ADR-0223 item 1 amends item 1: on the desktop `POST /commands` is the route of the fork and opens it
  at the first command, and `POST /queries` reads the fork while one is open.
- 2026-12-17 · TASK-0562 · ADR-0248 item 1 amends item 5: the review of a fork also takes `targets`.
- 2026-12-18 · TASK-0567 · No decision changes. ADR-0251 moves the queue of the proposals to `Design.Core/Proposing/` and the
  parts of the desk that read it to `Client.App/QueueDesk.cs`, and the affects field names the new files.
- 2026-12-19 · TASK-0599 · No decision changes. Item 2 states the second backend that a replay holds until its end (finding
  E270), and `AgentForkTests` holds the count.
- 2026-12-24 · TASK-0645 · Item 3: the test of the limit on the shelf is gone (ADR-0290 item 3).
- 2026-12-26 · TASK-0680 · No decision changes. The affects field follows the pieces of ADR-0310.
