---
id: 0288
title: The charter is one page with ten promises, the limits have their own page, and we write our own simulation
status: Amended
topic: Charter, simulation
date: 2026-12-23
supersedes: []
superseded-by: []
amends: ['0058', '0118', '0126', '0157', '0207', '0208']
amended-by: ['0289', '0295', '0614']
affects:
  - docs/CHARTER.md
  - docs/limits.md
  - docs/fr/charte.md
enforced-by: Design.Tests/Governance/ObjectiveReferenceGateTests.cs
notes: Phase P0.270, TASK-0638. The owner validated the text on 2026-12-22 and put it in force on 2026-12-23. Governance only.
---

# ADR-0288 — The charter is one page with ten promises, the limits have their own page, and we write our own simulation

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The charter of 2026-09-20 had 21 objectives, 16 anti-objectives, a list of deferred work and a scope test, in 309 lines. It mixed
promises, choices, limits and rules for agents. Some lines were reached, and some disagreed with the present stage.

On 2026-12-22 the owner validated a new text of one page in French. On 2026-12-22 and 2026-12-23 his answers changed it in five
places. On 2026-12-23 he said that the agents can use the new charter now.

Three of his answers change the direction of the work. We write the simulation ourselves (question 50 C and question 66). The
rounds of a part can meet in a square corner, with one radius for each step (question 74 A). Electricity is in the plan
(question 52).

## Decision

1. **The charter.** `docs/CHARTER.md` holds the purpose, ten promises, the choices of today and how to decide.
   The present stage left the charter on 2026-12-24, and `docs/fr/ou-on-en-est.md` holds it (TASK-0639, ADR-0614).
   `docs/fr/charte.md` holds the text that the owner validated, and it wins if the two differ. Only the owner changes them, with
   a date and a reason.
2. **The limits.** `docs/limits.md` holds each thing that the project does not do now, with its reason and the moment to read it
   again. It also holds what the promises do not hold yet, the rules of construction and the platforms. A limit is not a promise:
   a request of the owner is accepted by default, and a limit gives a question to him.
3. **The old numbers.** The table of their new places left the repository (ADR-0614, `docs/INDEX.md`, "The old documents"). A record in force
   that cites an old number keeps its text. If the old text and the new charter disagree, the new charter wins. A new text cites a
   promise or a limit.
4. **Our own simulation (amends ADR-0207 items 1, 8, 10 and 14, and ADR-0126 item 1).** We write the calculation of the motion,
   the ground, the shocks and the strength of the parts. No other program calculates a result of a simulation in the app. Free
   programs check our numbers, only in our tests. A result stays outside the log. Code of `Design.*` still starts no external
   program.
5. **The joints (amends ADR-0157 item 3).** The placement of the bodies by the joints still needs no solver, and a joint that
   closes a loop is still refused. The calculation of motion is a separate thing, and it is our own. A general calculation of the
   loops of joints stays refused.
6. **The references (amends ADR-0058 item 1).** Later, `Design.Core` can also reference the module of our own calculation, and that
   module references `Design.Values` only (ADR-0295 item 2). The first package that adds the module changes the gate in the same commit.
7. **The rounds (amends ADR-0157 item 15).** The rounds of a part can meet in a square corner, with one radius for each step. We
   write this calculation ourselves. Several radii at the same corner, and rounds on a free form, stay refused. The same answer
   opens the chamfers of edges that meet. A corner that is not square needs a question to the owner first.
8. **The platforms (amends ADR-0208 items 1 and 4).** The sentences of anti-objective 16 are in `docs/limits.md`, section "The
   platforms", with no change of meaning. `SupportedPlatformsGateTests` reads them there.
9. **The first package of each subject writes its own decision before its code.** The subjects are motion, strength, rounds, free
   forms and electricity, and each later subject of the same size. This record chooses no method, no name and no format for them.
10. **The code of the app started after the owner said that the whole plan is finished.** He said it on 2026-12-24, and he
    gave the go (ADR-0289). Before that date, only a task of documents, gates or planning could start (his answer B to
    question 59, 2026-12-23).
11. **Electricity (amends ADR-0118 item 1).** The components, the wires, the battery and the circuit board are in the plan for the
    machines (his answer to question 52). The first package of electricity decides the form of its drawing, also if it draws a
    schematic.

## Alternatives considered

- Keep the old charter and change only the lines that stop the work. The text then stays long, and a promise and a limit still look
  the same. On 2026-12-22 the owner took the new text.
- Keep the limits in the charter. The page is then no longer one page.
- Give new numbers to the old citations. It changes old records, and hundreds of passages cite the numbers.
- A free external program for the calculations, as ADR-0207 said. The owner wants to take ideas from what exists, to do better,
  and not to be blocked by a licence.

## Consequences

**Good:** One page says what cannot break. An agent knows when to ask the owner and when to continue. Each old citation still has a
meaning.

**Bad:** A simulation of our own is a large work. The old anti-objective 15 said "the work of many hundreds of people" for the
programs that it named. A wrong number of our own is a real risk. So each calculation needs cases with a known answer and a
comparison with a free program. The code of the app has comments and one message that name old sections of the charter. They stay
until a task can change that code (register entry R-0105).

**Next:** The roadmap gets the rows of the new plan.

## History

- 2026-12-23 · TASK-0638 · Accepted, from the answers of the owner of 2026-12-22 and 2026-12-23.
- 2026-12-24 · TASK-0640 · ADR-0289 amends item 10: the owner gave the go, so the code of the app can start.
- 2026-12-25 · TASK-0655 · ADR-0295 amends item 6: the module of our own calculation references `Design.Values`.
- 2026-12-25 · TASK-1223 · The roadmap and the table of the old numbers left the repository (ADR-0614).
