---
id: 0248
title: The targets of the review of a fork
status: Accepted
topic: Agent, surface
date: 2026-12-17
supersedes: []
superseded-by: []
amends: ['0220', '0242']
amended-by: []
affects:
  - Design.Api.Http/AgentFork.cs
  - Design.Api.Http/Endpoints/AgentForkEndpoint.cs
  - Design.Api.Http/Endpoints/ProposalsEndpoint.cs
  - Design.Tests/Http/AgentForkTests.cs
enforced-by: Design.Tests/Http/AgentForkTests.cs
notes: R-0099. The owner chose "Fork review targets" on 2026-12-17.
---

# ADR-0248 — The targets of the review of a fork

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The guide for an agent says: work on your fork, and ask for a review with `POST /fork/review` (ADR-0220 item 5). That body
held a summary only. A proposal of `POST /proposals` can name targets, which the window draws in amber (ADR-0242 item 3,
ADR-0243 item 2). In the run of R45 of 2026-12-17 (TASK-0561), the agent took "Fond" from the selection of the person and
removed it on its fork. The review could not name "Fond", so the window drew no amber target, and step 3 of example 4 of the
run sheet failed (R-0099).

R-0099 gave the owner three options: the review of a fork takes targets; the guide tells an agent to ask a question with targets
before the review; or the run sheet drops the amber target. On 2026-12-17 the owner chose "Fork review targets". A question
before the review costs the person one more tap for each change, and a run sheet with no target drops item 4 of the review of
the owner on the PC ("identifies that panel reliably").

## Decision

1. **The targets of a review (amends ADR-0220 item 5 and ADR-0242 item 3).** `POST /fork/review` also takes `targets`, with the
   form and the checks of the targets of `POST /proposals`: 1 to 16 paths; each path has a live body of the Document of the
   person, and a face and an edge that `GetFaces` of that body gives now. The check reads the Document of the person and not
   the fork, because the window draws the targets on the Document. So a body that only the fork holds is not a target. A
   refused target gives HTTP 400 with `E-API-BAD-REQUEST` and `targets[i]: …`, and the fork stays `working`. The proposal of
   the review gives its targets in `targets`, empty for none. A review with no `targets` is the review of ADR-0220.
2. **The guide.** Section 13 of `docs/guides/agent-loop.md` gives the targets of a review and the case "remove this": read
   `selection` in the context, remove the body on the fork, and name it as the target of the review.

## Consequences

**Good:** an agent that works on its fork names the piece of the person, and the window draws it in amber before the accept,
with no other tap. The checks are the checks of a proposal, in one function.

**Bad:** the check is at the request. A commit of the person after the review can remove a target; the window then draws no
amber line for it, as for a proposal (ADR-0242 item 3). The body of the request has one more member to keep.

**Next:** R-0099 closes with this record. R45 needs a new run of example 4 in the window, because the desktop of the run of
2026-12-17 had no targets in a review.

## History

- 2026-12-17 · TASK-0562 · Accepted with the answer of the owner of 2026-12-17 to R-0099.
