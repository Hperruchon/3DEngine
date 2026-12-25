# The run of the owner for R45: the shelf with the agent

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

**Status: written 2026-12-16 by TASK-0560.** The row R45 of the order of that time closed at v0.547, after
the owner accepted the run (ADR-0247 item 1, TASK-0563). The four examples come from items 1 to 4 of `e4ded768:docs/proposals/2026-12-04-owner-review-pc.md`.
`Client.App.Tests/ShelfLoopWindowTests.cs` runs the same four examples with a scripted agent, on the window of the desktop
host with no screen. That test is not the proof: this run is.

## 1 What you need

- This computer, with the program built from `main`.
- A Claude Code session in the root folder of the repository. It is the agent. It talks to the window through the HTTP
  surface on `http://127.0.0.1:5180`, and it reads `docs/guides/agent-loop.md` first.
- About 30 minutes.

## 2 Start

1. Start the desktop with a new document:

   ```bash
   dotnet run --project Client.Desktop
   ```

2. Type this to the agent:

   > Read docs/guides/agent-loop.md. The desktop serves the document on http://127.0.0.1:5180. Work on your fork, and ask
   > for a review when a change is ready. Do not apply a command to the document of the person.

## 3 Example 1: fix the panels, keep the arrangement, move the whole

The words of the review: "arrange a shelf manually, fix its panels together, and retain the exact arrangement. Moving the
assembly should preserve all internal relationships."

1. Type this to the agent:

   > Make five boxes, each at the origin, with these names and sizes in mm: "Cote gauche" 18 x 400 x 800, "Cote droit"
   > 18 x 400 x 800, "Bas" 1164 x 394 x 18, "Haut" 1164 x 394 x 18, "Fond" 1164 x 6 x 800. Ask for a review.

2. Look at the preview. The five boxes are at one place, so Accept counts new faults. Tap Accept.
3. Move each panel to its place. Select the panel, tap "Move" on the ring, type dx, dy and dz, and apply:

   | Panel | dx | dy | dz |
   |---|---|---|---|
   | Cote gauche | -291 | 0 | 1000 |
   | Cote droit | 891 | 0 | 1000 |
   | Bas | 300 | -3 | 609 |
   | Haut | 300 | -3 | 1391 |
   | Fond | 300 | 197 | 1000 |

4. Fix the panels. For each line, select the first panel, tap "Fix here" on the ring, then tap the second panel:

   | Select | Tap |
   |---|---|
   | Bas | Fond |
   | Haut | Fond |
   | Cote gauche | Bas |
   | Cote droit | Bas |

5. Look at the structure view (no body selected). Each panel is under the panel that holds it, and each joint says "as
   placed". The status line shows no overlap.
6. Select "Fond", tap "Move", type dx 100, dy 0, dz 0, and apply.

**Pass when:**
- No panel moved at step 4.
- "Fond" has no constraint, and each other panel has no free motion.
- At step 6 the whole shelf moved by 100 mm, and each joint still holds (no "fails" in the structure view).

Tap Undo one time, so the shelf goes back.

## 4 Example 2: remove the back panel, see what depends on it, resolve it

The words of the review: "removing a back panel shows which shelves or constraints depend on it and lets the user resolve
those dependencies."

1. Select "Fond" and tap "Remove" on the ring. On a small window "Remove" is in the place of "Dimensions".
2. Read the card. It lists "Joint fixed with Bas" and "Joint fixed with Haut", with "Remove", "Remove with its joints" and
   "Cancel". Nothing changed yet.
3. Tap "Remove with its joints".
4. Look at the structure view. "Bas" and "Haut" have no constraint now. The two sides are still fixed to "Bas".
5. Select "Haut", tap "Fix here", and tap "Cote gauche".
6. Tap Undo two times.

**Pass when:**
- The card names the two shelves before anything changes.
- After step 3 "Fond" and its two joints are gone in one step, and no panel moved.
- After step 5 "Haut" is fixed again, and it did not move.
- After step 6 "Fond" and its two joints are back.

## 5 Example 3: the agent proposes, the person inspects before the accept

The words of the review: "an agent proposes a shelf arrangement; the user inspects its appearance, dimensions, and
interference results before accepting."

1. Type this to the agent:

   > Propose a middle shelf named "Milieu", 1180 x 394 x 18 mm, with its centre at (300, -3, 1000). Ask for a review.

2. Look at the preview. Use "Before", "After" and "Both". The panel of the preview lists "Milieu" with its volume and the
   line "Size 1180 x 394 x 18", and "Checks that change" with "Milieu" and each side "overlapping". Accept says
   "· 2 new faults".
3. Tap Reject. Choose the reason "Wrong value" and type "The shelf is 16 mm too wide."
4. Type this to the agent:

   > Read my answer to your proposal, and propose the shelf again.

5. Look at the preview again: "Size 1164 x 394 x 18", and each side and the back "touching". Accept has no count.
6. Tap Accept.

**Pass when:**
- At step 2 you see the shelf, its size and the two overlaps before the accept, and the Document did not change.
- The agent read the reason and the text of the reject, and its second proposal has the width of the opening.
- After step 6 "Milieu" is between the sides at z 1000.

## 6 Example 4: "remove this"

The words of the review: "selecting a panel and saying 'remove this' identifies that panel reliably and previews the
consequences."

1. Select "Fond" in the window. Do not say its name to the agent.
2. Type this to the agent:

   > Remove this.

3. Look at the window. "Fond" is the amber target of the proposal. The panel of the preview says "1 body goes" and lists
   under "These become unresolved:" the joints with "Bas" and with "Haut". Accept says "· 1 body goes" and
   "· 2 become unresolved".
4. Tap Accept.
5. Look at the structure view. Under "Unresolved" it lists the two joints, each with "Remove".

**Pass when:**
- The agent named "Fond" from the selection, with no name from you.
- The consequences show before the accept.
- After step 4 "Fond" is gone and the two joints show as unresolved.

## 7 Results

Write one line for each example, and give this table to the session that closes R45.

| Example | Pass or fail | What you saw that was not expected |
|---|---|---|
| 1 Fix and move | | |
| 2 Remove the back panel | | |
| 3 Inspect the proposal | | |
| 4 "Remove this" | | |
