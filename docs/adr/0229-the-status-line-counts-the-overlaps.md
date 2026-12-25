---
id: 0229
title: The status line and the first row of the panel count the pairs of bodies that overlap with no joint between them
status: Amended
topic: Window, assembly
date: 2026-12-10
supersedes: []
superseded-by: []
amends: ['0093', '0100', '0108', '0124', '0127', '0188']
amended-by: ['0240', '0245', '0306', '0308']
affects:
  - Design.Core/Queries/CheckInterferenceQuery.cs
  - Client.App/OverlapCheck.cs
  - Client.App/SessionScreen.cs
  - Client.App/Ui/WindowUi.Fixed.cs
  - Client.App/Ui/WindowUi.Panel.cs
  - Client.App/Ui/Theme.cs
  - Client.App.Tests/OverlapStatusTests.cs
enforced-by: Client.App.Tests/OverlapStatusTests.cs
notes: R49. Q5 A of the review of the phone, B9, and item 5 of the review of the owner on the PC give the row; the owner took the recommended option of three questions on 2026-12-10.
---

# ADR-0229 — The status line and the first row of the panel count the pairs of bodies that overlap with no joint between them

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The status line says "all correct" or "N failed" (ADR-0093 item 3, ADR-0108 item 5). The first row of the panel says the same
(ADR-0100 item 4). The count holds the failed features only. So three boxes that overlap at the origin show "all correct". The
review of the phone (Q5 A), B9 and item 5 of the review of the owner on the PC ask for the overlaps in the status line.

`CheckInterference` (ADR-0182) gives the class of each pair of live bodies. Each joint of the Document makes its two bodies an
intended pair (ADR-0194 item 3), and a pair that overlaps and is not intended has `Fault`. K33 (ADR-0225) gives the class of a
contact with one tolerance. The check holds the serial lock of the session while it runs. With the full limit of work
(ADR-0206 item 3) a check of a large mesh assembly takes up to about 12 s, and a command waits for it.

On 2026-12-10 the owner took the recommended option of three questions:

- **Q1 A:** one state. "all correct" only with no failed feature and no overlap; else "2 failed · 3 overlaps", each count in
  red, and each part only when its count is above zero.
- **Q2 A:** the first row of the panel gives the same state, so the two never disagree.
- **Q3 A:** the window checks after each change of the bodies, on the thread pool, with a tenth of the limit of work. The line
  keeps the last count until the new one. A check that does not end gives "overlaps not checked" in a quiet colour.

## Decision

1. **The state (Q1 A, amends ADR-0093 item 3 and ADR-0108 item 5).** The state of the status line has two parts:
   - "N failed", when N live bodies have a fault, as before;
   - "N overlaps", when N pairs of live bodies overlap and no joint joins the two bodies ("1 overlap" for one pair).
   Each part shows only when its count is above zero, in this order, separated by " · ", and each is red (`#e85c5c`). With no
   part, the state is "all correct" in green. A hidden body counts, because a hide is a state of the client (ADR-0124).
2. **The first row of the panel (Q2 A, amends ADR-0100 item 4).** The second line of the first row gives the unit, the count of
   the live bodies, and the state of item 1, with the same parts and colours.
3. **The check (Q3 A, amends ADR-0127 items 1 and 3 and ADR-0188 item 8).** The host asks `CheckInterference` for each live
   body after each change of the bodies, the change that starts a new read of the lines of a flat view (ADR-0166 item 2). The
   check runs on the thread pool, one at a time, and the frame does not wait for it. Until a check ends, the state keeps the
   count of the last check that ended; before the first, the count is zero. A new document starts a new check. The check has
   a tenth of the full limit of work, 15,000 tests: about 1 s on the computer of the owner (ADR-0206 item 3), so a command
   waits 1 s at most. A check that does not end (`E-CHECK-WORK-LIMIT`, a body that it cannot read) gives the part "overlaps not
   checked" in the quiet colour `#8a939f`, in place of the count, and "all correct" does not show. In the panel that part is
   not red. To give the smaller limit, `CheckInterferenceQuery.WorkLimit` becomes public for a host in the same process. The
   schema of the query does not change, so a client of the surface still cannot give it (ADR-0188 item 8).
4. **The fit (ADR-0124 item 2).** The status line keeps the order of its fit: the whole line, else the line with no address,
   else with no agent, else the part of the hidden bodies alone. The state is longer, so a narrow room drops it sooner.
5. **No contract change.** The count is presentation (ADR-0007): the window reads it and sends nothing. The query, its schema
   and its answer do not change. P11e (ADR-0213 item 6) later makes an overlap of a joint pair a fault, and the count then
   holds it with no change of the window.

## Alternatives considered

- **A separate amber part (Q1 B).** "all correct" would keep its meaning for the features, and "3 overlaps" would follow in
  amber, as a warning. Two words of state could then disagree. The owner chose one state.
- **The status line only (Q2 B).** The first row of the panel would keep the failed features only, and the two would disagree.
- **The full limit (Q3 B).** A large mesh assembly would hold each command for up to about 12 s.
- **A check on a tap (Q3 C).** The line would say "Check overlaps", and the count would be old after the next change.

## Consequences

**Good:** three boxes at the origin show "3 overlaps", and the shelf of P11c1 shows "all correct". The person sees an overlap
with no query. The status line and the panel give one state.

**Bad:** a check holds the session for up to about 1 s after each change, so a command can wait that long. A large mesh
assembly gives "overlaps not checked" after each change, and that check still costs its second. The count is old until the
check ends.

**Next:** P11e makes an overlap of a joint pair a fault. A later row can let a tap on the part select the pairs.

## History

- 2026-12-10 · TASK-0541 · Accepted: the answers Q1 A, Q2 A and Q3 A of the owner of 2026-12-10. Amends ADR-0093 item 3,
  ADR-0100 item 4, ADR-0108 item 5, ADR-0124 item 2, ADR-0127 items 1 and 3, and ADR-0188 item 8. Shipped at v0.525.
- 2026-12-14 · TASK-0553 · ADR-0240 amends item 3: the check starts again after a change of a shape, a place or a joint, not
  after a hide, a rename, a requirement or a group (V242).
- 2026-12-15 · TASK-0558 · ADR-0245 item 8 amends item 1: after an edit of a size, the status line gives what the edit changed
  in the overlaps after the state.
- 2026-12-25 · TASK-0669 · ADR-0306 amends items 1 and 2: the words "all correct" go away. With no failed feature and no overlap,
  the state has no text.
- 2026-12-25 · TASK-0672 · Amended by ADR-0308: the count of the overlaps is in the top bar, and only when there is one.
