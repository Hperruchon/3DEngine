---
id: 0838
title: One sun gives a soft shadow on the parts and on the floor, and a slow card waits with it
status: Accepted
topic: Clients, rendering
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: UNENFORCED (TASK-1748 removed its test)
notes: Row B7.12, TASK-1675.
---

# ADR-0838 — One sun gives a soft shadow on the parts and on the floor, and a slow card waits with it

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner asked for light and shadow in the drawing. The light of the parts followed the eye, and a part had no floor. The dimensions and the marks must stay easy to read.

## Decision

1. **One place.** `SunLight.Work` holds the direction, the force and the softness of the sun. The tool of row B7.13 changes these values only.
2. **The working light stays.** A face in the sun keeps its colour of before, so the pixel with no look stays (128, 151, 186). The shadow and the sky only make a face darker.
3. **The shadow.** The sun sees the parts in one picture of depths of 2048 by 2048. The shader looks for the parts between the point and the sun, then it makes the edge as wide as the distance asks:
   sharp at the foot of a part, soft far from it. A face that looks away from the sun has no line where the light ends.
4. **The floor.** It is a round place of light at the lowest height of the visible parts. It goes softly into the ground, and it does not draw when the eye is below it.
   It is a picture only: nothing calculates with it.
5. **The marks.** The accent of the selection, the colours of the signs, the edges and the dimensions take no shadow. Their pipelines did not change.
6. **A slow card.** The graphics card measures each frame that has the shadow. Over 16 ms, the shadow waits while the view or a part moves, and it comes back softly 0.25 s after the stop. Three frames
   over 100 ms, one after the other, end it until the next start. A card that cannot measure its time counts as slow.

## Alternatives considered

- **A shadow with one width of edge.** Refused: it is hard far from the part, or it does not touch the foot of the part.
- **The light of the corners, calculated from the picture (ambient occlusion).** Refused now: it puts a grey band beside each edge, and the dimensions are there.
- **A sun that follows the eye.** Refused: the shadow would move when the person turns the view.

## Consequences

Good: a part stands on something, and a person sees how high a lid is above its box.
Bad: a very thin part far above another gives a weak shadow, because the search has 24 places. On a large machine, one texel is about 1/2000 of the machine, so a small screw has a rough shadow.
On the PC, a frame needs 0.1 to 1.9 ms with the shadow and at most 0.3 ms without it, with 1 to 144 parts. The time on the phone is not measured (R-0127).

## History

- 2026-12-26 · TASK-1675 · Written.
