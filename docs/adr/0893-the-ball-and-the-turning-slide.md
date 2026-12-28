---
id: 0893
title: A ball holds its turn as four numbers with a limit on its lean, and a turning slide holds a turn and a distance
status: Accepted
topic: Contracts, geometry, assembly
date: 2026-12-28
supersedes: []
superseded-by: []
amends: ['0193', '0231']
amended-by: []
enforced-by: Design.Tests/Joints/BallAndTurningSlideTests.cs
---

# ADR-0893 — A ball holds its turn as four numbers with a limit on its lean, and a turning slide holds a turn and a distance

## Context

ADR-0193 items 1, 4 and 5 and ADR-0231 item 1 give four kinds. A ball in a cup and a shaft that turns and slides have no kind.

## Decision

1. The kinds `ball` and `turning-slide` are added. `JointValue` gains `Turn`, `JointLimits` gains `TiltCos` and `Free`. A member with
   its default value is not written, so an old project keeps its bytes. The schema version stays 1.
2. The turn of a ball is a quaternion, recorded as given and not normalized. No turn means no rotation. Four zeros are refused.
3. The lean is the angle between the two axes z: cos = 1 - 2(x² + y²) / n, with n the sum of the four squares. `TiltCos` is in [-1, 1).
   The own turn is the pair (w² - z², 2wz). It needs a lean limit above -1, because it has no value at a lean of 180°.
   A lean or an own turn on its limit is inside, with a margin of 1/10⁹ on the cosine of the lean and on the sine of the own turn.
   Near a lean limit of 0° the margin is 0.0026°.
4. A turning slide has the connectors of a pivot. Its turn and its distance are two halves. A half with no limit is named by `Free`.
5. A face of a sphere is a connector of a ball only. The origin is its centre. The direction is the normal of the largest circle that
   ends the face, away from the face. A sphere with no circle takes the axis z of the part.
6. A ball or a turning slide can be the first parent of a body. A later parent stays planar. `CheckPoses`, `CheckEnvelope`,
   `CheckTravel` and the URDF export refuse the two kinds. A calculation of a machine with one of them is "not verified".

## Consequences

- The calculations use only +, -, × and exact fractions, so a replay gives the same result on each platform.
- S11.3 places the kinds in the window. Until then a ball has the mark of a pivot, and a turning slide the mark of a slider. S11.4 and S11.5 replace the refusals of the three checks.
- Rejected: three angles, because their result depends on their order, and a normalized turn, because it changes what was given.
