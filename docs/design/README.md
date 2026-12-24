# Read this first

Date: 2026-12-24. For each agent that develops alone, and for each person who wants to know what comes next.
This folder is the complete plan of the app. The owner gave the go on 2026-12-24 (ADR-0289), so the code follows this plan. Older planning texts outside this folder are history: do not work from them.

The names on this page are relative to `docs/design/`. `CLAUDE.md` and each name that starts with `docs/` or `eng/` are relative to the root of the repository.
`plan.md`, `pages/` and the pages `five/*.page.md` are in French, because the owner reads them. The other files are in English, and they give the texts of the window in French.

## Read in this order

1. `CLAUDE.md`, section "Workflow": how a session starts and ends. This page does not repeat it.
2. This page.
3. `order.md`, sections 1 to 7: the lanes, the rules of the run, the locks, the gates, the stops. One time, complete. At each new session, read its section 2, "Start of a session", again.
4. `registry.md`, sections 1 to 3: rules of names, projects, the common value.
5. Then take your row in `order.md` section 8. Read only what the row names: sections of a sheet, of `annex.md`, `objects.md` or `screens.md`.
6. Before you give a name to a command, a query, a record, a code or a file: `registry.md`. Before you draw something: `screens.md`.

## Which file answers which question

| Question | File |
|---|---|
| What do I do next? What does it need? When is it done? What do I keep if it fails? | `order.md` |
| Which files can more than one lane change? When do I stop? When does the owner try? | `order.md`, sections 2, 5, 6, 7 |
| How large is box 1, the hinge box, the handle, the rail, the clamp? How does the catch work? Which faults are planted? | `objects.md` |
| What is the name of this command, record, code, project, unit or folder? How do I join two words of an answer? | `registry.md` |
| Where is this tool? What does the card show? Which gesture, colour, text, size? | `screens.md` |
| How does the window look and move? | `mock-up/index.html`: open it in a browser. It holds the library three.js r179 with the text of its MIT licence, in the same file. `screens.md` wins where the two disagree |
| How do the screens look that the mock-up does not draw (wiring, board, floor, catch, assembly)? | `drawings/dessins.md` and its ten pictures |
| What did he decide? What are milestones 1 to 5 and 8? The gap table | `annex.md` |
| Which method, formula, case and planted error? | `sheets/` |
| Was a rule tried in the real engine? | `notes/` |
| What was promised to him, in French? | `plan.md` and `pages/` |
| Where do the values of materials, motors, orders and screens come from? | `five/` |
| What did the review of the plan find, and what is corrected? | `review-2026-12-24.md`: 171 findings, each one with its state |
| The rows as data, and the test of their order | `lane/`, with `node docs/design/lane/check.js`. `node docs/design/lane/render.js` makes `order.md` from `lane/order.template.md` and the data. Change the data or the template, never `order.md` by hand |

This table is a summary. The column "Source" of the row in `order.md` decides which sheet you read.

| Sheet | Rows |
|---|---|
| `nervures-fabrication` | B6, B7, B8.4 |
| `forme-libre` | B9, B10 |
| `vis-montage` | B11 |
| `autres-fabrications-et-air` | B15, and the place of the air in S1.1, S2.4, S3.11 |
| `resistance` | B5.4 to B5.7, B5.10, S1, S4, S8 |
| `pieces-reliees` | S1, S2, S3, S4.4 |
| `electronique` | S5, S6 |
| `sol-chocs-marche` | S7 |
| `circuit-imprime` | S9, S10 |
| `installation-et-assistant-tel` | B16: other people install, assistant on the phone |
| `plus-de-formes` | B17: turn, sweep, join, sketch tools, named sizes |
| `step-couleur-liaisons` | B18 colour, B19 STEP file, S11 two joints |
| `faits-a-confirmer` | P0.282 (the three judges), the table of the gap (B1.0, B1.1, B1.4), the judge CalculiX (S8.13), and values for B5.4, B7.1, B11.2, S2.6, S3.2, S5.4, S5.7, S7.5 |

## Which text wins when two differ

1. The newest words of the owner.
2. `review-2026-12-24.md` is a record. Each of its findings is applied or closed, so it wins over no text.
3. The file that owns the subject (for a value of its table 3.1, `sheets/faits-a-confirmer.md`):
   - objects, sizes, their right answers and faults: `objects.md`
   - names, data, units, rules of the words: `registry.md`
   - window, gestures, colours, texts, the card: `screens.md`
   - numbers of the rows, order, lanes, locks, stops: `order.md`
4. The sheet, for its method, formulas, cases and proofs.
5. `annex.md`.
6. `plan.md`, `pages/`, `five/`.

**A name in a sheet that `registry.md` does not hold is dead.** Use `registry.md` sections 14 and 17.

The charter of the repository, `docs/CHARTER.md`, stays above all of this for what the app is and is not. `docs/limits.md` holds the limits.
**The present stage is not in the charter.** It is in `docs/roadmap.md`, section "Order", "The stage", and in `docs/fr/ou-on-en-est.md`. A row that changes the stage changes these two files, never the charter.
If you find a difference, correct the losing text in the same commit and say it in the ledger entry. `order.md` section 5 names the files that the lock `plan` protects.

## Facts to know before the first row

- **The worst fault is a false "bon".** "Refusé" needs a proof. Without a calculation the word is "pas vérifié". But first ask if a simple calculation with a low and a high value gives the answer.
- **The old names of the sheets** (M7-3, S21, EL-06, PCB9) are only names inside the sheet. The numbers of the work are in `order.md`. The map is in `registry.md` section 14.
- **"Bon" needs a margin of 1.2** when the value that decides was measured on another object than his: `registry.md` 11.3. So box 1 is "bon" when it is printed full (hold 0.498 N for 0.184 N), and "ça dépend" when he does not say how he prints (0.188 N).
- **The answers of the owner**, with their question numbers and the next free number, are in `annex.md` section 0. Do not ask a question of this list again.
- **The choices that an agent makes for him** go in `docs/fr/choix-faits-sans-toi.md`.

## What is not ready

`order.md` section 11 is the list. In short:
- The owner accepted the mock-up as the model of the new window (Q80). A detail of a screen can change at each big stop.
- The go permits the three downloads, on the PC only. Row P0.282 does them. CalculiX has no published checksum.
- The start on the emulator failed one time and the cause is not known: row P0.283. The log of this run (51438539407, attempt 1) stays on GitHub until about 2027-01-06, and it needs a sign-in. Only the owner can keep a copy, if he wants. Without the log, the row goes on with its 20 starts.
- Three packages have a number and no place: B16.7 (Mac), B16.19 and B16.20. Each waits for a thing that only a person can give. No other row waits for them.
- B16.5, B16.8 and B16.11 wait for his signing key. No other row waits for them.
- The law of the side arms of box 1 has one author. Two programs give the same numbers. Row S1.0 gives the law to a second author, before S1.3.
- The low stiffness of the PLA (893 MPa when the filling is not known) comes from five bars of one printer. The margin of 1.2 is a choice, not a measure.

## The repository is public

Nothing private goes in: no name of the owner, no e-mail, no path under a user account, no name of his own projects. Write "the owner" in English and "l'auteur" in French. Only `LICENSE` and `.github/CODEOWNERS` keep his public name.

A search for private words finds some texts that stay on purpose:
- `C:\Outils-de-test`, the folder of the judges;
- the false path with "Paul" of case INS-C1;
- `%LOCALAPPDATA%`, `Users\` and `/home/` in `sheets/installation-et-assistant-tel.md`: the folder where the app installs itself, and the words that a test looks for.

"The planning scripts", "the research files", the sources of the mock-up (`src/`, `build.sh`, `tools/`) and a name that starts with `work/` are not in the repository. Such a name is only a proof of origin, never a file to look for.
