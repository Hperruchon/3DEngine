# Annex: how an agent works alone from this plan

State: 2026-12-24, after the go of the owner (ADR-0289). The repository was read at d617d28f, v0.622. Since then `main` holds the new charter, the order of work and the tool of the lanes. Next free numbers: `order.md` section 4. Work only in the folder of your lane (`order.md` section 2, step 1).

Marks:
- **[HIS]** his answer.
- **[AGENT]** a technical decision, reversible. Note it in the list of choices.

The other files of the folder `docs/design/` win over this annex, each for its subject: `objects.md` for objects and their numbers, `registry.md` for names, `screens.md` for the window, `order.md` for the packages, the sheets for methods and cases. `README.md` gives the full rule. The newest words of the owner win over all.

## 0. What is decided

[HIS] 2026-12-23, 19:27Z:
- Q55: the seven lines of the goal are right for now.
- Q56: the proof of milestone 1 is right. Good gap = "bon". Too tight = "refusé", and the app shows where. No function = "pas vérifié".
- Q57: the verdict comes first in the present window. The new window comes at milestone 2.
- Q58, then « 4 files » on 2026-12-24 (ADR-0291): two lists at the same time, with two lanes for each list: the boxes, and our own motion calculation.
- Q59: **no code before the whole plan is finished.**
- Q60: the agent merges to `main` alone when all tests pass and another agent reviewed. This applies after his "feu vert". On 2026-12-24 he changed the condition: the merge rule of `order.md`, section 2 (ADR-0290).
- Q61: for a choice of taste that the plan does not hold, take the recommended answer, note it, and show it at the next big stop.
- Q62: if he is absent at a big stop, continue what does not depend on his trial.
- Q63: work with no pause, and start again after each usage limit. He may change this.

[HIS] 2026-12-23, 19:50Z:
- Q64 B: the plan is finished only when **everything** is detailed, up to the walking robot and the circuit board.
- Q65 A: he tries the mock-up before any code.
- Q66 yes. These words enter the charter: « Nous écrivons nous-mêmes la simulation : le mouvement, le sol, les chocs et la résistance des pièces. Aucun autre programme ne calcule un résultat de simulation dans l'app. Des programmes libres vérifient nos calculs, seulement dans nos tests. Raison : s'inspirer de ce qui existe, faire mieux, et ne pas être bloqué par une licence. »
- Q67 yes, but the air must be taken into account: no calculation of air now, a place for it in the design now, and its own step at the start of the drones.
- Q68 B: other people install the app after the first machine.
- Q69 B: the answer of the simulation opens in a card near the part. The person can move it and dock it at the right or at the bottom.
- Q70 B: box 1 has a small catch. The app must calculate if the lid falls or stays. No print is necessary for this answer.

[HIS] A general rule from Q70: **before you write "pas vérifié", ask if a simple calculation gives the answer.** If yes, do the calculation.

[HIS] Also decided: after an error the app shows where and why, and proposes corrections on demand (Q51). Electronics covers parts, wires, battery and circuit board (Q52). MuJoCo, CalculiX and KiCad judge our tests on the development PC only, never in the app (Q53). The first machine uses bought cards (Q54). The agent may rewrite a module alone if his projects still open and give the same drawing (Q49). He tries only at a few big stops (Q48). An agent stops for four things: a purchase, a deletion of data, a change of the charter, a new external component.

[HIS] 2026-12-23, 20:02Z: **F1 to F4 have the answer yes.** Q71 A = F1: an agent adds optional data to the saved files alone, when all test projects open with the same drawing. Q72 A = F2: the documents and the new charter are in force. Q73 A = F3: the gap rule with ten functions. Q74 A = F4: rounds that meet at a corner, with one radius, in our own code. 

[HIS] 2026-12-24, 07:37Z: **Q75 A.** The name is Demyr everywhere. The first Android package has a new identifier: the new app installs beside the old one, and he saves his projects one time to take them back. **Q76 A.** The free surfaces of a STEP file from other software become small facets, at 0.02 mm, and the app writes it. The original surface is lost, and the charter gets one sentence (row B19.11).

[HIS] 2026-12-24: **Q77.** The name can still change while he is the only user. **Q78 no:** he prints nothing if he does not need it; no row asks for a print or a measure. **Q79 yes:** at each visit a fresh agent reads the rest of the plan, and the lane corrects it. **Q80 yes:** the mock-up, with the rounding of one edge at a time, is the model of the new window. **Q81 yes:** he gave the go on 2026-12-24 (ADR-0289). **Q82 yes:** two scheduled tasks of the Claude app start the lanes again, in place of a task of Windows (ADR-0289 item 6). Also on that day: the names of the code (`registry.md` 2.1), the old documents and the old window leave the repository, a frame X Y Z, a tool for the camera and the light. Do not ask Q55 to Q82 again. The numbers Q83 and Q84 are used too. The next free question number is Q85.

## 1. Before the "feu vert"

**Done: he gave it on 2026-12-24.** This section is the record of what it needed. For the present rules, read section 2 and `order.md`.

Permitted: texts, drawings, test sheets, tables of cases, the mock-up, all outside the repository. Not permitted: code, commit, push, merge, download, purchase.

The plan is ready when each line is true:
1. F1 to F4 have an answer. Done: yes to all four.
2. Each milestone from 1 to 15, and each level from 1 to 6, has an order, a proof with numbers and a stop rule. Sections 4 to 13 give them for milestones 1 to 10 and levels 1 and 2. The sheets in `sheets/` give them for ribs, making, free form, screws, linked parts, ground, walk, bending, FEM, electronics, circuit board, wood and CNC.
3. He did the five small tasks of the mock-up, without help, on the PC and on the phone. Each place where he hesitates is a defect of the mock-up. Correct it, then freeze it.
4. The mock-up shows the card of Q69, moved and docked, on both devices.
5. The five test sheets are merged with their corrections, and box 1 has its catch. A second agent calculated them again. The four missing sizes are in `objects.md`: knob pocket 6 deep; hinge knuckles 8 + 8; rail joint 10 long, T form; bevel 14 high and hook lip 13 high.
6. Each row of the gap table is confirmed in two public tables, or marked "à confirmer".
7. A copy of the plan, the sheets, the research pages and the sources of the mock-up exists outside the temporary folder of the session. That folder can be erased.
8. Two fresh agents read only the plan and find no question that stops the work.

Then ask for the "feu vert" one time. This message must also name:
- the downloads of MuJoCo 4.2.0, CalculiX 2.24 and KiCad 10.0.9. Address, checksum, size and folder: `sheets/faits-a-confirmer.md` 1.2. Text of the message: `order.md` section 3. PC only. ngspice has no yes;
- the words that the plan is finished: `CLAUDE.md` forbids each code before them;
- the right that he lends for the time of the run: another agent accepts a new or changed decision, on the three conditions of `order.md` section 3;
- the five lines of `docs/limits.md` that the go opens: `order.md` section 3;
- one folder that holds copies of his old projects;
- if he wants, the folder with the parts of his robots. Without it nothing stops;
- the rights of the sessions, which he sets himself, and a PC that stays awake;
- the scheduled restart.

**First hour after the "feu vert", with him present [AGENT].** Do each action one time that can ask for a click: push, start of the app, `adb`, scheduled restart, merge. He answers each prompt. If time is left, he starts the installer of KiCad by hand (`order.md` section 3). An agent never widens its own rights. If a prompt blocks the work later, keep the finished branch in a queue, write it on the page, and take a package that does not need this action.

## 2. Rules of the run [AGENT]

**Order in a lane.** Take the first package whose needs are done. If a lane of each list needs the same thing, the boxes go first.

**One package** = one session = one branch. Steps:
1. Another agent writes the expected answers in an "answers" task and commits them first. There is one answers task for each milestone.
2. The programmer writes the code in its own task. This task has the folder of its answers in `forbid`. One task cannot write and forbid the same path (`WriteSetGateTests`, "No_Task_Forbids_A_Path_That_It_Also_Writes"), so the two tasks stay separate. One branch can hold commits of both, because the judge reads the task line of each commit. If an expected answer looks wrong, a third agent calculates it again: `order.md` section 2, step 8.
3. Put an error in the code on purpose. A test must fail. Restore the code from a saved copy.
4. Run the tests, `eng/write-set-check` and `eng/repo-gates`. If a test disappears by decision, put the field `removed-tests` in the task file (ADR-0886).
5. Push the branch. While a check or a review runs, take another package whose needs are done, on a second branch from `main`. Never build on a branch that is not merged.
6. A fresh agent reviews the change. It must read each changed check, calculation and file format.
7. Merge: the merge rule of `order.md`, section 2.
8. Update the ledger, "où on en est" and "choix faits sans toi" (`docs/fr/choix-faits-sans-toi.md`).

**Never:** merge against the merge rule of `order.md`, section 2; lower the count of the tests; change an expected answer in the task that writes the code; write "bon" for something that was not checked; change a project of the owner; treat a recommendation as his approval.

**Four lanes** (`order.md` section 1). Each lane has its own worktree. The blocks of numbers of each lane are in `order.md` section 4. No gate asks for numbers without a hole, and `docs/adr/README.md`, "Adding an ADR", names the blocks. Take the version v0.nn only at the merge. The second lane to merge takes `main` first, takes the next version, and follows the merge rule of `order.md`, section 2, again. A merge commit needs its TASK line. A merge with a conflict needs more: `order.md` section 2, steps 13 and 14.

Shared files: `order.md` section 5 gives the common lists, the groups of files with a lock, and the files of one lane.

**Names of the phases.** Track B = boxes, track S = calculation, P0.nn = preparations. The review gate counts the rows of the tracks R, K, V, P, B and S. It does not count P0.nn, and it does not count a row that ends in `.0` (`CodebaseReviewGateTests`, ADR-0289 item 8). Keep the limit of 15. The codebase review starts when 12 rows are counted (`order.md` section 6). A big stop has no review of its own.

**Failure.** First failure: change the method. Second failure: a fresh agent tries another way one time. Then park the package: write what was tried, the smallest failing case and the question. Take the next independent package. A smaller result that is merged with its tests makes the package done, and the packages that need it start: `order.md` section 2, "A failure".

**One package stops** for a purchase, a deletion of data, a change of the charter, or a new external component. The one sentence of row B19.11 is no such change: he accepted it (Q76 A). Write the question on the page. Continue elsewhere.

**Everything stops** only if:
- an old project does not open or changes its drawing on `main`;
- `main` is red for a real fault;
- no independent package is left in the lanes.

For the first two, repair or revert the merge first. For the third, send one message with at most five questions and run `lane.js wait` in each lane (`order.md` section 2), so that no session starts for nothing.

**A false "bon" on `main`** goes before all other work.

**Where to write to him.** In `docs/fr/ou-on-en-est.md`, section "Ce qui attend l'auteur", one part for each list. Send one message in the project thread at a big stop, or when everything stops. Send nothing for small pieces. The page is the channel that always works: it holds the complete question. A session with no tool for the thread writes the page only. When he answers, write his words and the date on the page. Then run `lane.js visit` for a stop, or `lane.js resume` for another answer (`order.md` section 2).

**No macOS runner.** No merge waits for the macOS job (ADR-0290). A big stop needs it green. `order.md` section 6 gives the rule. The workflow runs the lost job again one time. If it fails again only for this reason, make a new run with an empty commit: `git commit --allow-empty -m "New run of the pipeline"`, then push. Do not touch a task file: the judge refuses a commit that names a task that is Done before and after. Try at most three times, one hour apart. Then continue with the next package. At the start of each later session, try one more empty commit.

**Restart.** Each lane has its scheduled task in the Claude app of the PC. The task starts a session each 30 minutes, and the session runs `lane.js due` first: `order.md` section 2, "After a usage limit or a crash". A session that wakes up looks first if the lock is still its own (`lane.js mine`). If not, it stops at once. Each session reads: `CLAUDE.md`, the last ledger entry, "où on en est", then its task file. If the PC or the app is off, the work starts again later. Never buy more usage.

**Phone.** Use it when `adb` finds it. If not, use phone-size image tests and the emulator, and write "pas essayé sur le téléphone". A package can merge. A big stop is not passed without the phone. Only a stop row or a proof row changes the determinism probe, one time each (`order.md` section 5, letter H), because a changed probe needs the real phone (`docs/roadmap.md`, "The rules", item 3). A proof row with no phone waits: it is not parked, and the lane takes the row after it.

**Reports.** One page for each big stop: the score, one picture for each milestone on PC and phone, the choices made without him (first those that say what is good or bad), the new data in saved files, what is not verified, and at most five questions.

**Speed.** An answer in less than 1 s needs no sign. Above 1 s, show the text of `screens.md` 2.5. Above 10 s, the check runs in the background and can be cancelled. Measure the median of five runs. A slow check never blocks the drawing. If it reaches its work limit, the answer is "pas vérifié".

**Words with one meaning.**
- *Jeu*: the total of both sides.
- *Bon*: calculated and checked. *Mesuré* needs a real object and is never mandatory.
- *Refusé*: there is a proof. "No path found" is not a proof.
- *Ça dépend*: a value is missing or has a low and a high, and the answer changes between them. The app names this value.
- *Pas vérifié*: no calculation or no function yet. The app says what is missing.
- *Périmé*: an input changed after the result.
- The drawing and the making have two separate answers. The making is "pas choisie" until milestone 7.

## 3. First packages, before milestone 1

`order.md` section 8 gives the exact packages and their numbers. A later package (milestone 2 or after) links the assistant on the phone. Until then the field of the phone runs tools and values, and shows « L'assistant n'est pas relié. Tous les outils marchent sans lui. »

**W0. The rules enter the repository.** Three packages:
- **W0a.** Done in `main` (v0.623, with later corrections). The one-page charter with the words of Q66 and with the rounds of F4; a page of limits; the table of the old numbers. The old objective numbers still resolve (`ObjectiveReferenceGateTests`).
- **W0b.** Done in `main` (v0.625, ADR-0289). Another agent accepts a decision text, as F1 answers for added data, and as the go message says for the others; the common files of the lanes and their locks; the letters B and S; the French page of the choices; scripts in Node.js only; the data of the rows in `docs/design/lane/`.
- **W0c.** The plan, this annex, the sheets, the pages and the accepted mock-up (`docs/design/`). One roadmap row for each row of `order.md`: `ShippedGateTests` needs it. Correct the row P22b, the row K22 ("After R24") and the line that gives the MuJoCo run to the owner. The repository is public: nothing private goes in.
- Proof: one planted violation makes each changed gate fail. `eng/repo-gates` passes. A fresh agent that reads only the repository names the next package and its stop rules.

**W1. Old projects open at each test.**
- Write the bookcase and the lamp as `.3de` files with v0.622. Compare bodies, names, places, volumes, boxes, joints and faults with a stored reference on three systems.
- A setting names his folder on the PC. Open copies only. They never go to the public repository without his word for each file.
- If a project already fails at v0.622, store "known failure", tell him, and repair it before milestone 1 if the other files do not change.
- Proof: remove one command handler; the test fails and names the file and the step.

**W2. Each step records the version of the app.**
- Add the optional field `app` beside `backend`. The host gives it: last ledger version, short commit, and a mark if files are not committed. Example: `v0.622+d617d28f`. A session with no host writes nothing, so the probe does not change.
- Proof: an old file opens with no byte changed. The v0.622 build opens a new file: one manual run, recorded in the ledger. The determinism hash does not change.

**W3. A fresh review of the print checks:** gap, wall, screw, tool, order.
- The reviewer plants at least two faults for each check, thus at least ten, before it runs the code. It also runs the good objects of `objects.md` 3, 4 and 5. A good object that is refused becomes a test with the mark "known false refusal".
- End: the list is complete. Each planted fault that passes becomes a test with the mark "known false pass". Milestone 1 removes the marks and must reach zero.

**W4. Double-click start.** Publish a Windows folder with a shortcut, with no console window (`Client.Desktop/Client.Desktop.csproj` has the line `<OutputType>Exe</OutputType>`, so it builds a console program today).
- Proof: it starts from a copy outside the repository with no `dotnet` on the path, and opens a `.3de` file. A start failure shows a message. No 32-bit file is present. This folder is for him. Installation for others comes after the first machine (Q68).

**W5. Texts out of the code.** Three packages: the mechanism with one screen, the other screens, English.
- One file for each language. Follow the language of the system if its file exists. If not, French. A small choice on the start page is stored on the device, not in the project.
- The window makes error sentences from the diagnostic code. Engine messages stay in English.
- The font atlas holds Latin-1 only. Add œ, Œ, the curved apostrophe and the three dots.
- Proof: a missing key or a literal text in a drawing call makes a test fail. No text is cut at PC and phone size.

W1 and W2 come before each change of the saved file. W1, W3 and W4 can start before W0 under the present rules. W5 starts after P0.286.

## 4. Milestone 1: a right verdict

Order: answers task, then M1a record and commands, M1b gap of flat faces, M1c hole and shaft, M1d pairs with no function, M1e the known false passes, M1f window, M1g pictures and phone. `order.md` gives the exact rows.

**Data.** A record holds the function, two faces, an optional opposite pair and, if typed, the minimum, the maximum and their source. Commands add, change and remove it. It stays apart from the intended contact of ADR-0254. Both decisions skip a touching pair today. Row B1.2 amends ADR-0252 item 4. Row B1.4 amends ADR-0253 item 2.

**Two taps, four faces.** The app looks for the opposite parallel face on each body, and shows both widths before the accept. No face, or more than one: it asks for a tap. It never chooses silently. "Poser", a hole with a shaft, and a one-sided "ne jamais toucher" need two faces.

**Answers for the drawing.**
- Bon: the gap is in the range and nothing overlaps.
- Refusé: too tight, too wide, or overlap. Show the place and the difference in mm.
- Pas vérifié: no function, no opposite face, lost face, imported STL, faces not parallel, axes not in line, work limit, row to confirm.
- A value past a limit by 0.000001 mm or less counts as on the limit. The value 0.01 mm is only for "touch" and for the score.

**Overlap and contact.** Overlap with no function: refusé. Overlap of a joint pair: refusé. Overlap declared as intended, with no function: pas vérifié, with its volume. A touch with no function: pas vérifié, also for a joint, a group or an intended contact. Group these in one line. One action, "Poser", shows the list and gives the function to all of them after one accept.

**"Serrer".** A gap above the range, or a tightening past the range: refusé. (The row "to 3" permits a gap of 0.004.) In the range: pas vérifié, because the hold is not calculated yet. Two printed parts have no range, because no verified value exists: a drawn gap above zero is refusé, and the rest is pas vérifié (`objects.md` 6.2) [AGENT]. Do not report its overlap as a fault.

**Parts with no function that are near.** Size = the largest side of the box of the smaller body. Distance = the maximum of H11/c11 for this size, 0.62 mm for 105 mm. Above 250 mm, H11/c11 of the standard: 0.94 up to 280, 0.97 up to 315, 1.08 up to 355, 1.12 up to 400, 1.24 up to 450, 1.28 up to 500 and for each larger size. Nearer than this: pas vérifié.

**Screw hold.** Zero: refusé. Above zero with no typed length: pas vérifié, with the length in mm and in diameters.

**Cases** for a slot of 63.2 mm, "glisser large", range 0.14 to 0.52 mm:

| Lid, mm | Total gap, mm | Answer |
|---|---|---|
| 62.87 | 0.33 | bon |
| 63.06 | 0.14 | bon |
| 62.68 | 0.52 | bon |
| 63.10 | 0.10 | refusé, too tight by 0.04 |
| 63.20 | 0 | refusé, too tight by 0.14 |
| 62.60 | 0.60 | refusé, too wide by 0.08 |
| 63.25 | -0.05 | refusé, overlap |
| 62.87, moved to one side | 0.33 | bon, with 0 and 0.33 shown |
| 62.87, no function | 0.33 | pas vérifié |
| 62.87, rests on top | 0.33 | bon for the sides, bon for "poser" |

Add: a hole and a shaft, an STL body, tilted faces, a face that a cut removed. Use the true radius for round faces. For a radius of 15 mm, the 64 facets are 0.018 mm inside the circle, which is as large as a precise gap.

**Also here:** a part in a group, a screw absent from the order, and a skipped STL answer "pas vérifié" and never "pass".

**Window.** Select a face, "Fonction" on the ring, tap the other face, choose. The words "all correct" go away. Write "Jeux :" ("Contrôles :" from B2.4, ADR-0307) and three counts of the same size. Under them: "Autres contrôles : pas lancés". Green only when refusé and pas vérifié are zero, and only for the gaps.

**Done when:** each case gives its answer to 0.01 mm on three systems; the function survives undo, redo, save, open and a size change; the return of the old skip makes the resting-lid case fail; no "known false pass" is left; the pictures of a good lid, a rubbing lid and a pair with no function exist on PC and phone size.

**Stop rule:** if one planted fault gets "bon", do not merge.

## 5. The ten functions and their ranges [HIS: Q73 A]

The size is the width of the slot or of the hole. Each direction uses its own size. Values are total gaps in mm.

| Function | Class | Extra check |
|---|---|---|
| Poser | none, gap 0 | the faces touch |
| Glisser précis | H7/g6 | gap in the whole travel |
| Glisser large | H11/c11 | gap in the whole travel |
| Tourner précis | H8/f7 | gap in the whole turn |
| Tourner large | H11/c11 | gap in the whole turn |
| Centrer | H7/h6 | axes in line |
| Entrer facilement | H11/c11 | a straight way in |
| Serrer | H7/p6, if one part is bought | hold, not calculated yet |
| Bloquer la rotation | own sheet, milestone 7 | example: bit in the nose, 0.040 to 0.156 |
| Ne jamais toucher | typed minimum | each position of the movement |

| Size, mm | H7/g6 | H8/f7 | H7/h6 | H7/p6 (tightening) |
|---|---|---|---|---|
| to 3 | .002-.018 | .006-.030 | 0-.016 | -.004-.012 |
| 3-6 | .004-.024 | .010-.040 | 0-.020 | 0-.020 |
| 6-10 | .005-.029 | .013-.050 | 0-.024 | 0-.024 |
| 10-18 | .006-.035 | .016-.061 | 0-.029 | 0-.029 |
| 18-30 | .007-.041 | .020-.074 | 0-.034 | .001-.035 |
| 30-50 | .009-.050 | .025-.089 | 0-.041 | .001-.042 |
| 50-80 | .010-.059 | .030-.106 | 0-.049 | .002-.051 |
| 80-120 | .012-.069 | .036-.125 | 0-.057 | .002-.059 |
| 120-180 | .014-.079 | .043-.146 | 0-.065 | .003-.068 |
| 180-250 | .015-.090 | .050-.168 | 0-.075 | .004-.079 |

H11/c11: to 3: .060-.180; 3-6: .070-.220; 6-10: .080-.260; 10-18: .095-.315; 18-30: .110-.370; 30-40: .120-.440; 40-50: .130-.450; 50-65: .140-.520; 65-80: .150-.530; 80-100: .170-.610; 100-120: .180-.620; 120-140: .200-.700; 140-160: .210-.710; 160-180: .230-.730; 180-200: .240-.820; 200-225: .260-.840; 225-250: .280-.860.

A band includes its upper size. **All cells were read in the standard (IS 919 part 1:1993 = ISO 286-1:1988) and in at least one other table.** Limits and sources: `sheets/faits-a-confirmer.md` section 2. At B1.0 a second agent reads 20 cells again. One public table held a wrong cell. A row that is not confirmed answers "pas vérifié". From 250 to 500 mm, only H11/c11 has values (state `standard`, one source: `faits-a-confirmer` 2.4), and each other class answers "pas vérifié". Above 500 mm, each function answers "pas vérifié".

## 6. Milestone 2: everything in the window

**The old window leaves piece by piece, and nothing of it stays at the end of the milestone** [HIS, 2026-12-24; `order.md` 5.1]. "In the present window" below means: a new piece in the frame of P0.289, shown there. Part A, in the present window: a panel with all the checks, marks on the part, union, common part, hole, plain pattern, one STL for each part. Part B: the five spaces and the start sheet, from the accepted mock-up (`mock-up/index.html`); `screens.md` wins where the two disagree. Also the answer card, the Bilan, the ring, the bar of at most 8 slots (5 on the phone), the field on the phone, and the gestures and keys of `screens.md` section 3. This amends ADR-0026 item 3, ADR-0029 item 4, ADR-0138 item 3 and ADR-0166 item 3. The card is built here one time; all other lanes use it.

- Limits: a gap uses its function. A wall uses a requirement with two new optional fields: what is measured, and the source. No reference means all printed parts. With no value: the measure and "pas vérifié".
- Proof A: a part with one wall of 1.0 mm and a typed limit of 1.2 mm shows this wall, with its mark within 0.01 mm of the point of the check. A session by touch, one by mouse and one by agent give the same command list, without the identifiers.
- Proof B: task 1 of the mock-up, with a second box that is cut out (« Vider » comes at milestone 4, and then task 1 runs with it), the change of space and the file output of task 5 run as window tests, upright on the phone size and wide on the PC. The other tasks run when their tools exist: rounds at milestone 3, lid (task 2) at 5, task 3 whole at 6. Task 4 runs in the calculation lane with C9.
- Do not draw an empty tool. Each command with no place in the window has a line with its milestone.
- Each tool takes the space, the name, the slot and the ring direction of `screens.md` section 2.2. If the bar is full, it goes to « Plus ». A test fails if one tool has two ring directions.

## 7. Milestone 3: rounds and chamfers

Our own code. Order: chamfer of one edge, round of one edge, then corners with one radius at right angles [HIS: Q74 A].

- One step holds a list of edges and one radius. A tap on an edge that touches the list, with the same radius, extends the step. Two rounded edges at a corner join in a mitre. Three join in a ball.
- Each step has a set command and a remove command. This applies to milestones 3 to 6.
- Refuse with a reason: another radius at the same corner, a variable radius, a corner that is not square, an inside edge, an edge of a curved face, an STL.
- Chamfer proof: 1 mm on a 100 mm edge removes 50 mm3.
- Round proof: radius 3 mm on a 30 mm edge removes 57.942 mm3 for the true curve and 58.283 mm3 with 64 facets for each turn.
- Whole box proof: 100 x 60 x 30 mm with radius 3 mm on the 12 edges has 178,568.28 mm3 for the true shape. The facet value stays inside the facet error that the test calculates.
- The rounds follow a size change, undo, redo and open. The STEP file holds a true cylinder for a straight round.
- A new command also changes the feature list, the rebuild and the projection of faces. Follow the files of TASK-0558.
- Stop rule: if the corners fail two times, ship edges with no common corner and tell him. Never add a library without his yes.

## 8. Milestone 4: hollow a part

Accept a box, a cylinder, and an extruded contour of lines and arcs, with their rounds. Refuse the rest with a reason. The step holds the thickness, the open faces and the side that stays fixed.

- Proof: inside 100 x 60 x 30 mm, wall 2 mm, top open: outside 104 x 64 x 32 mm and exactly 32,992 mm3 of material. This is a calculation case, not box 1.
- Inside radius = outside radius minus the wall. If it is not above zero, the corner is sharp, and the app says that the material is thicker there.
- A later outside round is accepted, and the wall is measured again. Radius 3 mm on a wall of 2 mm with a sharp inside leaves 1.586 mm. The app warns and offers the inside round.
- A new measure gives the thinnest and the thickest flat wall. An agent that did not write the hollow step writes it. A box with one wall of 2.3 mm must be found.
- If a size change makes the step impossible: keep the last good shape, show the fault, and make the verdict "pas vérifié".

## 9. Milestone 5: close without screws, then big stop 1

Order: 5a the assembly check is fast enough for box 1, sharp and rounded, and for the hinge box; 5b the slide; 5c the bar formula, the data sheet of the material and the catch; 5d the travel of a hinge (B5.11), then the hinge with a bought pin (B5.8). Then « Languette » (B5.12) and the lid that is put on (B5.13): the stop B5.9 needs these two rows also. 5e: a lid that holds only by a clip. 5e does not block the stop.

5a: the limit is 100,000 tests today (`ExactSweep.cs`). Measured on v0.624: the sharp box 1 needs 59,714,976 tests. With no catch it needs 120,960, with the finger notch 443,520. So the check answers "pas vérifié" for each good box. Make the search faster before you raise the limit. The method:
1. Read the joined tiles of each face, as `CheckTravel` does, not the small solids of `MeasureTarget.SolidOf`. One direction then needs 357,880 tests.
2. For one direction, keep a pair of features only when their boxes meet across the direction and one lies ahead of the other in the move.
3. Do the exact test on the pairs that stay. A script counts 73,834 tests for the 12 moves of the sharp box 1, on triangles. Tiles need fewer.
4. A move that is free or stopped keeps its present answer. Only the number of tests changes.
5. The hinge box stops in the rule of the prism (`PrismPassage.cs`, 112,596 on v0.624), not in the sweeps. Join its tiles too, and count only the tiles whose box meets the box of the moving prism. A script estimates 135,704 products for the 13 bodies: so measure the time, and give this rule its own limit.

**General.** One step makes the lid from the box and creates the functions of its faces, also the end stop and the catch. The gap is the middle of the range. Later cuts and rounds run again after it. The checked positions are at most 1 mm apart, and the answer says that it checked positions.

**Box 1.** Inside 100 x 60 x 30. Side walls 3.2, groove 1.6 deep, so 1.6 remains. Floor, lid and lip 2.4. Groove 63.2 wide and 2.52 high. Lid 62.87 x 104.8 x 2.4. Outside 106.4 x 66.4 x 37.32. Volumes without the catch: 52.11 and 15.81 cm3. The lid stops at the end of the groove, opens to the front, and is out after 104.8 mm.

**The catch of box 1.** [HIS] It exists. [AGENT] Two side arms cut in the lid. Geometry, law, numbers, texts and faults: `objects.md` section 3. Printed full: hold at least 0.498 N for a lid of 0.184 N, "bon". The good file says "Rempli à fond". Filling not known: 0.188 N, too near, so "ça dépend" and the app asks how he prints. Opening at most 12.5 N, stretch at most 0.453 % for 0.465 %. The answer uses the five words of section 2. Not counted, and the card says it: wear, dust in the slits, a load of days. A box that falls on the floor is level 4. The travel check permits an overlap only at the two bumps, and only up to the calculated bend.

**Hinge box.** Ten bits and the pin are simple context bodies, drawn at their largest size. Base 80 x 36 x 15, lid 80 x 36 x 17.4, walls 2.4, pin 3 x 30, lid hole 3.113, pocket 6.49 wide and 12 deep, knuckle 13.795 in a slot of 14. Free from 0 to 110 degrees. The app says that the weight keeps the lid closed when the box stands, and that the lid opens and the bits fall when the open box is turned over. The pin in the base is "serrer", so its hold is "pas vérifié". The hole in the base knuckles is 2.989, because the bought pin goes from 2.986 to 3.000 (h8). An m6 pin also exists (3.002 to 3.008). In the lid hole of 3.113 ± 0.0375 (IT11 of the row "above 3 to 6" is 75 µm) the h8 pin is "bon": 0.0755 to 0.1645 for 0.070 to 0.220. The m6 pin gives 0.0675 to 0.1485: "ça dépend" (the hole of 3.113 is in the row "above 3 to 6").

**Travel of a hinge (B5.11).** Today `CheckTravel` takes a step from the smallest gap of all pairs. In the hinge box this is the gap of the pin in its hole (0.055). So one degree needs 20 positions and 132 s, and the whole turn of 110 degrees needs about 4 hours. The method, tried by a script:
0. Before the cells, do the overlap test of today for each pair at the lower limit, joint pairs included (ADR-0195 item 3, ADR-0239 item 2). The cells find only faces that meet. A body completely inside another one has no such face.
1. Join the triangles of each flat face into tiles. The ring of a tile is its least and its largest distance to the axis, and its length along the axis.
2. Keep a pair of tiles only when the two rings come nearer than 0.01 mm. The pin and its hole leave the search: their rings never meet.
3. A cell is a range of the turn. Start with the whole range. Test the pairs at the middle of the cell. A pair is free in the cell when its gap is above the largest move plus 0.01 mm. The largest move is the chord of half the range at the largest distance to the axis.
4. Cut a cell in two for the pairs that are not free. Only these pairs go down. Look at the lower half first, so the first contact is found first.
5. The two parts of the joint may touch: such a pair is free when the move is at most the gap plus 0.01. At a gap of zero, do the exact overlap test. An overlap above 0.01 is a contact.
6. Use only `+ - * /` and `sqrt`: the sine and cosine of a half range come from the square root.

Counts of the script for 0 to 110 degrees: 322,998 rings compared, 2,023 pairs kept, 103 cells, 8,840 distances, 52 ms in Node.js on the PC. The answer is free, as a second calculation at each half degree says. Fault 2-C: 112 cells, 8,670 distances, contact at 5.04 degrees. The faces touch at 5.095 degrees, and the check stops when the gap is 0.01. The limits are 100,000 cells and 1,000,000 distances. A limit that is reached gives "pas vérifié" with the range that is done, for example « Vérifié de 0 à 62 degrés ». S11.5 uses the same cells for two and three movements, and B11.11 uses them for a turn in the order.

**Proof.** The good lid passes. A lid with no gap, and a lid that stops at half of its travel, are refused with the place. After a change from 100 to 140 mm, the gap is still 0.33 mm and the lid is one part with its joint.

**Faults of the first set.** Box 1: lid 63.20 (gap 0); lid 62.40 (0.80 for at most 0.52); front wall raised, lid enclosed; groove 2.8 deep, wall 0.4 for at least 1.2; rib under the lid, x 50.8 to 52.0 and y 13.2 to 53.2 only, that stops the lid after 51.2 mm; width 60 to 80 and the lid does not follow (first périmé, then refusé, gap 20.33); the catch faults K-A to K-E of `objects.md` section 3.8. Control: the lid pushed to one side is "bon". Hinge: pocket 6.35; pocket 8 deep, bits enter the lid by 2.0; contact between 5.04 and 5.10 degrees; pin axis inside, blocked at the start; hole 3.00; pin enclosed.

**Big stop 1.** Freeze the code at a noted commit. Then a fresh agent writes the second set: for each object one good version and six faults, same kinds, other numbers. It runs the set with `eng/scenario-run` and commits it after the run. The set does not exist before, so no programmer can read it.

Pass:
- each fault has the right word, the right parts and the right number to 0.01 mm. "Pas vérifié" on a fault counts as not found;
- zero "bon" on a fault. One is enough to fail the stop;
- zero good object refused. A good object shows exactly the "pas vérifié" lines of its sheet;
- the old projects open.

His trial on both devices is a second fact. `lane.js visit` records it (`order.md` section 7).

If he or the phone is absent: the needs of the rows decide what goes on. The column "If he is absent" of `order.md` section 7 is the summary. Do not start milestone 8.

## 10. Milestones 6 and 7

**6. Ribs, patterns, mirror.** Proof: after a size change, all spaces between ribs are equal within 0.01 mm, both ends are equal, and no rib enters the slot. Default: the count changes and the spacing stays near the chosen value. Tasks 1, 2, 3 and 5 of the mock-up run here. Task 4 runs with C9.

**7. Ready to make.** One record for the material and one for the process, with a source for each value. The sheets of the other materials join the library. The record of B2.1 stays. The app gives two numbers: the drawn gap, and the worst case of the making. The answer for the making is bon, refusé or "ça dépend" with the value that decides. A typed limit wins over the default of the process. A part of 257 x 120 mm is refused on a plate of 256 x 256 mm. One STL for each part, with the version in its name, and one picture. The measuring piece exists here and is never mandatory. The function "bloquer la rotation" and the bit handle come here.

## 11. Milestones 8 to 15

**8. Box 1, big stop 2.** The agent designs the whole box with window commands only. The app writes the three most risky sizes, their margin and the order of assembly. A print is permitted when no line is "refusé" and each planted fault was found. "Ça dépend" does not block. No print is asked of him (Q78). If he prints on his own wish, compare the real catch with the calculated push. If it fails, follow the plan, "Si le montage rate".

**9. Pull the shape.** The code does not wait for a print. First write a decision on how a smooth cage is stored, with + - x / only. Proof: pull the outside; the slot, the inside and the gap are identical number for number; the wall check runs again and refuses a wall below its limit. The STEP file gives small facets, and the app says so.

**10. Box 2, big stop 3.** It does not wait for a print. The same proofs with the free form.

**11 to 15.** Screws and bought parts; materials and strength; motors; scene and walk; other ways to make. Their order is in `order.md`. He can change it at boxes stop 3. Their sheets are in `sheets/`. Known needs:
- 11: a source for the shortest screw hold. A second straight movement in the assembly search: the nut of the clamp goes up, then sideways. The nut pocket has its own rule: more than 10 mm to enter, less than 11.05 mm to stop its turn. A decision on a project file that holds its STL files.
- 13: the first machine with bought cards. After its big stop, a package makes the app installable by other people (Q68): install, help, feedback. A paid certificate or store account is a purchase, so it needs his yes.
- Drones: the first step is the choice of a calculation of air (Q67). Until then, the push of a propeller comes from a sheet or a measure.

**Missing tools.** The tool map gives the whole future role of each tool. Build only what the current object needs. When a tool is missing: find why, define the whole tool, look at similar apps, create it, try again. This is not an idea of the agent; it is in the plan.

## 12. The calculation lane

It starts after W0.

**C0. Decision and empty module** `Design.Mechanics`: it references only `Design.Values`, and no package. Plain numbers in, plain numbers out. Same result on each device, with our own sine and cosine. Add it to the lists of the dependency gate and of the determinism gate. A force is one general record, `ForceRecord`. `registry.md` section 2 gives its fields. Load, push and spring are the first sources (ADR-0801). The ground and the air use the same record later, with no change to the rest (Q67).

**Levels.** 1: one moving part with one motor, screw or spring. 1 bis: one bar. 2: linked parts. 3: ground. 4: shocks. 5: FEM. 6: whole machine. There is no contact before level 3.

**C1. Cases first,** by another agent, calculated again by a second one. g = 9.81 m/s2.

| Level | Case | Answer |
|---|---|---|
| 1 | Fall from 1 m | 0.4515 s, 4.429 m/s |
| 1 | 0.5 kg on a level arm of 0.1 m | 0.4905 N.m |
| 1 | 1 kg on a spring of 100 N/m | 0.6283 s |
| 1 | Axis, 40 to 140 mm in 0.5 s: speed up, constant, down, three equal times | 90 mm at 0.25 s, 300 mm/s, 1800 mm/s2 |
| 1 bis | Aluminium bar 100 long, 10 x 2, 1 N at its end, 70,000 MPa | bends 0.714 mm, 15 MPa |
| 1 bis | Steel bar 1000 long, 10 x 10, pulled by 1000 N, 210,000 MPa | 0.0476 mm longer |
| 2 | Pendulum 1 m, small swing | 2.0061 s |
| 2 | Same, from 90 degrees | 2.3678 s |
| 2 | Block 40 wide, 200 high, on an edge that acts as a pivot | tips at 11.31 degrees |
| 3 | Same block, friction 0.3 | would slip only at 16.70 degrees |

The motor page of the plan gives more: STS3215, screw, springs, gear.

**Differences accepted.** Static: 1e-6 relative. C3 then C2: 1e-9. Error ratio at half step: 3.6 to 4.4 on a smooth case, 1.8 to 2.2 with a change of slip or a shock. Energy of ten free swings: 1e-6. Sine and cosine: 1e-12. MuJoCo: 0.1 % for a torque, 1 % for a free movement, nothing at a stop. The closed formula decides. C1 confirms these limits before code uses them.

**C-bar.** The bar formulas. The boxes need them for the catch at milestone 5, so do this package first after C1.

**C2.** The torque for a wanted movement. **C3.** The movement from the forces. **C4.** Motor line, ratio, two efficiencies, friction low and high, rotor inertia, protection. Play is only an error at the end of the arm. Delay, voltage drop and heat are "pas vérifié" here. **C5.** Mass, centre and inertia from a part, for a closed STL also. **C6.** Comparison with MuJoCo on the PC only; commit the numbers and the version. If the download fails, another agent writes a second calculation with another method.

**C7. Records** for mass, motor and orders. Only after C1 to C6 pass, and after the axis case and the leg case give the right numbers in a test. The mass is the exception: its record (S3.1) needs only C5, because a typed mass and `GetInertia` do not depend on the judge of the motion. An angle of an order is stored as the typed decimal text in degrees, with its full turns. It never places geometry. The decision text of the row gives this exception to rule 2 of CLAUDE.md. The eight words of the page "La liste d'ordres" are the start; its study of PLCopen and GRAFCET is done.

**C8. A project gives its numbers to the module.**
- Fixed or planar joint: held. Pivot or slider with no motor: free. Body with no joint: fixed to the world. Several planar parents are not a loop. A true closed loop is refused with a reason. A joint whose place fails: "pas vérifié". The answer lists what was held.
- Mass: a weighed value wins. A solid part uses its density. If the filling is unknown, run with no mass, half mass and full mass. All pass: bon. All fail: refusé. Else: ça dépend, « dis comment tu imprimes, ou pèse la pièce ». He can do the first with no measure (Q78). No material: "pas vérifié", never 0 g.

**C9. The window: "Animer".** It follows the accepted mock-up, and `screens.md` wins where the two disagree. The answer is a card near the part. The person moves it and docks it at the right or at the bottom. The app remembers the place on each device. The card must not hide the part that it names. Test it at 360 x 640 also, where the draft with a bottom band left 65 units for the view.

**Answers.** The five words of section 2, then the cause: "moteur trop faible", "trop lent".
- Up to 0.9 x the rated torque of the sheet (`registry.md` 11.3): bon for the effort. Above the high side of the smallest of stall, gearbox limit and protection: refusé. Between: ça dépend. An effort that he calls endless: refusé above 1.1 x the rated torque (`sheets/pieces-reliees.md` section 4).
- A late part shows its delay and "ça dépend" until he types the accepted delay.
- "Not arrived" is refused only if the distance is larger than the error of the calculation, which a second run at half step gives.
- An assumed value never gives "bon". Always write "calculé, pas mesuré". The only margins are those of `registry.md` 11.3.
- The result goes into the store beside the project (row B2.2), never into the log. It shows "périmé" when an input changes. A run with a floor or with electricity is a file only when he keeps it.
- Each proposal of "Corriger" passes the same check and shows its reserve.

**First big stop of this lane.** Two prepared machines: the carriage on its screw, and an arm of 150 mm with an STS3215. Then he puts a motor on a joint of his own project. Faults in two sets: weak motor, wrong gear, missing mass, closed loop, old result. Pass: zero false "bon"; each fault found with its part and its cause; he moves the carriage without help, says when and why it is late, and sees "périmé" after a change of the screw.

**After it,** in the order of the page "Simulation": leg and robot held in the air, electronics then control (second big stop), walk (third big stop), FEM, own circuit board. Each step has its sheet with cases in `sheets/`. A real motor beside the curve and an arm that helps to assemble come later, not in this order (`order.md` section 12). The machines have four stops: S3.12, S6.8, S7.17, S10.9 (`order.md` section 7).

**Stop rule.** If a level does not pass its cases, the app keeps the smaller scope and writes "pas vérifié". Do not start the next level. At the first big stop, give the real effort of levels 1 and 2 before any estimate of the ground, the shocks and the FEM.

## 13. What only he can give, and what to do meanwhile

- Names of old projects that can be public: use the generated files.
- Photos of his tools and stock: do not propose a bought part.
- The phone on its cable: section 2, "Phone".
- His signing key for Android: B16.5, B16.8 and B16.11 wait. The name is decided (Q75 A).
- His prints: nobody waits for them (Q78).