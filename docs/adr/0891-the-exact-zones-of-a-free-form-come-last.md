---
id: 0891
title: The exact zones of a free form come last, and a check finds each lost face
status: Accepted
topic: Contracts, geometry, free form
date: 2026-12-28
supersedes: []
superseded-by: []
amends: ['0879']
amended-by: []
enforced-by: Design.Tests/FreeForm/UnfreedZoneTests.cs
notes: TASK-1760. Amends ADR-0879 item 8 - a cut, a hole and a union can follow a free base.
---

# ADR-0891 — The exact zones of a free form come last, and a check finds each lost face

## Context
A pull of a free form can go through an exact face or cut the part in two. The part must then never look good.
## Decision
1. The part is `((F + K) - V) + A`: the free skin, the kept matter, the exact cuts and the exact added matter. Manifold makes this join last.
2. A cut, a hole and a union can follow a free base. This amends ADR-0879 item 8. Each other step stays refused.
3. After the join, each exact face is found again. A lost part gives a refusal with a place. Only a cut that is shorter at an open end is accepted: "it depends", with its useful depth.
4. `KeepMatter` makes K from planes that move out by the thickness. The matter is never thinner than the thickness.
## Consequences
The log has one new command name and no new field. No old project changes: a step after a free base was refused before.
