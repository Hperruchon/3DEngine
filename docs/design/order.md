# One order of work

Date: 2026-12-24. For the agent that develops alone after the "go" of the owner.
Repository: the public repository of the app, called "the repository" here. The lines were read on `main` at d617d28f, v0.622. Since then `main` changed: the new charter (P0.270, P0.281), then the rules and the tool of the lanes (P0.271, P0.290, P0.291), up to v0.627. So look for the words, not for the line.

**What this file decides:** the numbers of the packages, their order, the four lanes, the shared files, the big stops, and the rules of the run.
**What it does not decide:** how a thing works. The sheet of the package says it. Read the sheet sections that the row names.
**If two texts disagree:** the newest words of the owner, then each file for its own subject: `objects.md` for objects, sizes and faults; `registry.md` for commands, queries, records, events, codes, projects, units and the rules of the words; `screens.md` for the window; this file for numbers and order. Then the sheets, then `annex.md`. `README.md` explains it.

Marks: [HIS] = he decided it. [AGENT] = a choice of the plan, reversible, shown at the next stop. [READ] = read in the repository today.

Contents: 1 the order in short · 2 rules of the run · 3 the go message · 4 names and numbers · 5 shared files · 6 gates that can stop the run · 7 big stops · 8 the packages · 9 milestones 1 to 15 · 10 contradictions and decisions · 11 what is not ready · 12 later · 13 how this was checked

---

## 1. The order in short

There are 348 packages: 204 in the lane of the boxes, 144 in the lane of the calculation. One was done before the go (P0.270). The other 347 are the work of the run, with the rows that came after the go. Three more packages have a number but no place: section 8.4.

| Lane of the boxes (B) | Lane of the calculation (S) |
|---|---|
| Charter, rules, plan, version of the app | Old projects, review of the checks, start by double click, texts |
| B1 A right verdict | S1 The module and the bars |
| B2 Common blocks, then everything in the window | S2 Own motion |
| B3 Rounds. B4 Hollow | S3 A machine in the window, **machines stop 1** |
| B5 Close without screws, **boxes stop 1** | S4 Thin parts, then the held robot |
| B6 Ribs. B7 Ready to make | S5 and S6 Electronics and control, **machines stop 2** |
| B8 Box 1, **boxes stop 2** | S7 Ground, shocks, walk, **machines stop 3** |
| B9 Pull the shape. B10 Box 2, **boxes stop 3** | S8 Strength of a whole part |
| B11 Screws, catalogue, assembly | S11 Ball joint, turning slide |
| B18 Colour. B16 Other people install, assistant on the phone | S9 Printed board, one layer |
| B17 Named sizes, sketch tools, turn, sweep, join | S10 Two layers, robot board, **machines stop 4** |
| B19 Open a STEP file. B15 Other ways to make | No row left: it helps the first lane (below) |

**The links between the lanes.** Every link is in the column "Needs". These are the important ones:

- The boxes need the bars (S1.3) before the catch (B5.5).
- The calculation needs the common value (B2.1), the store of results (B2.2), the card (B2.3), the ring (B2.8) and the texts (P0.278) before its first window.
- S3.6 waits for the faster search (B5.1). During this wait the lane takes other free rows, for example of S5. This is normal.
- S8.14 needs the clamp (B11.22). S11.5 needs the order of assembly (B11.11). S11 and S9 go on during these waits.
- The three judges (S2.7, S8.13, S9.15) need P0.282. P0.282 installs MuJoCo and CalculiX. KiCad is installed in the first hour if time is left. If not, it is the first step of S9.15. So KiCad holds no other row.

A script played the four lanes, one row at a time, with the locks of section 5 (without the letter R) and with P0.286 alone. No row uses a thing that a later row makes. No row was blocked. It needs 105 steps, and two lanes need 186. The last row of the list is at step 90 for the calculation and at step 104 for the boxes. In 61 of 420 places a lane had nothing to take. The cause is most often the letter U, the files of the window.

**Four lanes, two lists.** The lanes of one list change different files: a session compares them at the start (section 2, step 7). The boxes have the lanes B and B2, and the calculation has the lanes S and S2 (the owner, 2026-12-24: « 4 files »; ADR-0291). The two lanes of one list take its rows in its order, each one the next free row. A row of a block that no other lane has open goes first, because two rows of one block often change the same files. The lanes B2 and S2 start with this change, in the evening of 2026-12-24: the owner asked for more work at the same time. "First lane" in the plan means the lanes of the boxes, and "second lane" means the lanes of the calculation. A lane with no row left in its list takes a free row of the other list, with task and decision numbers of **its own** lane, and with the locks and the class 3 rules of that list. [HIS, AGENT]

**Why B16 to B19 come after B11.** In this place the boxes stops 2 and 3 and the machines stops 2 and 3 stay near each other, so four visits are sufficient. The milestones that he chose keep their order. He can change the order of B11, B18, B16, B17, B19 and B15 at boxes stop 3. [AGENT]

---

## 2. Rules of the run (one page)

**Start of a session**
1. One lane = one worktree = one live session. The lanes are B, B2, S and S2. In the commands below, write the name of your lane in place of B. **A lane is taken one time.** A session of a scheduled task runs `lane.js due B` one time. Exit 2: it ends at once. Exit 0: it holds the lane already, and it never runs `take`. A session that a person starts, with no lock, runs `node eng/lane/lane.js take B`. The tool keeps the folder of each lane, and it refuses a session in another folder. The lock is a file in the folder `$(git rev-parse --git-common-dir)/lanes`, which the worktrees share. It holds a random session number. Write the time in it again at least each 20 minutes. A lock older than 45 minutes is dead: take it. **Before each commit, push and merge, and after each wait of more than 20 minutes: `lane.js mine`.** It writes the time of each lock that you hold, and it prints their names. If your lane is not yours any more, stop at once, change nothing, end the session. **Agents.** The session that holds the lane is the coordinator. An agent that it starts takes no lane, pushes nothing and merges nothing. The prompt of the agent gives the folder of the lane and the session number. Before each commit, the agent runs `lane.js mine <lane> <session>` in that folder. If the command fails, or if the prompt gives no number, the agent does not commit: it reports, and the coordinator commits. The three other locks: `lane.js lock merge <session>`, then `lane.js give merge <session>`; the same for `review` and `plan`. At the end of a session: `lane.js give B <session>`.
2. `git fetch`. Read only: `CLAUDE.md` if it is not in your context, the last ledger entry, `lane.js status`, `lane.js next B`, then the row and its sheet sections. Read a task file or `docs/fr/ou-on-en-est.md` only for a row that is open or for an answer of the owner. If you have a tool for the project thread, read it after the last answer that the page holds. Write each new answer of the owner on the page, with its date. For an answer at a stop, run `lane.js visit <stop> <date> <words>`. For another answer, run `lane.js resume B`. Do this before you take a row.
3. Read the last complete run on `main`. A run that still goes on stops nobody. A real fault: repair it first, with `lane.js start B <session> P0.nnn DU main`, or `P0.nnn main` with no shared file. P0.nnn is the next free number of your lane. The word `main` says that `main` is red: this repair waits for no row, and each open row takes `main` before its merge. If another lane repairs `main` already, the tool refuses: continue your own row, and do not merge before its repair is on `main`. A lost runner: section 6.
4. Read the register. A due date in 7 days or less goes first.
5. Your lane has an open branch: continue it. Never throw away work that is not committed. Test it, then commit it, or save it as a patch outside the repository.

**Choose**
6. `lane.js next B` prints the row, and `lane.js start B <session> <row>` opens it. The rule: take the first row of your lane whose needs are all Done (a smaller result counts, see "A failure"), whose shared files are free, and whose sheet exists. The tool reads the list `done.json` of `origin/main`, so a need counts when it is merged and pushed. **A repair or a review is not in the plan:** `lane.js start B <session> P0.nnn DU` opens it, with the letters of the shared files that it changes (section 5). If a lane of each list wants the same shared file, the boxes go first. [HIS] The tool does not know if a sheet exists, and it does not count the register: look at the two yourself. **If you cannot take a row now** (no sheet, no phone, no runner), run `lane.js next B except <row>`, or `except <row,row>` for more than one: it prints the free row after it. If the tool says "Take main first", do that: the rows or the needs changed on `main`.
7. Make a branch whose name starts with the row (`b5-1-lid` for B5.1), and write the task file now, never in advance. Take `writes` from the row, and `governed-by` from the present `main`. `writes` always holds the class 1 lists of section 5. Add to `writes` each file that the table of section 5.1 gives to this row. Commit the task file and push the branch at once. Then `git fetch` and compare `writes` with the task file of each open row of the other lanes: `lane.js status` prints these rows, and the name of each branch starts with its row. An equal path that is not in class 1 of section 5: the branch that was pushed first keeps the path. The other lane runs `lane.js leave <lane> <session> <row> none`, deletes its branch and takes another row (`lane.js next <lane> except <row>`).

**Work**
8. Another agent writes the expected answers and commits them first (rows that end in `.0`). A second agent calculates again the answers that rule 3 of "Fast" names, and only these, also when the proof of the row says "a second agent". The programmer cannot change them: the folder is in `forbid`. If he thinks that an answer is wrong, a third agent calculates it from the sheet, without the code. If two of the three calculations agree against the file (with one calculation in the file: if a second and a third agent agree against it), this third agent corrects it in its own task (a number for repairs, section 4), with all the numbers in the ledger.
9. Write the code. **Delete in the same change what it replaces: the old code, its tests, its texts, its pictures, its document (section 5.1).** For a calculation that can say "good", put an error in the new code on purpose, at most two in a row. Watch a test fail. Restore the code from a saved copy. Another change needs no planted error (ADR-0824). Tests (ADR-0884): a common behaviour is tested one time, at its common mechanism. What only uses a mechanism that is already checked needs no new test and no word about it: a standard command, query, parameter, encoding, route or button, a simple type, a text, a colour, a refactoring. Write a specific test only for a new proof: geometry, physics, a word that a calculation gives, a new common mechanism, a rule of the domain, old files, loss of data. Its expected result comes from an independent source. For geometry, a joint or a route, add a case file with the member `run`, and `CaseFileTests` runs it through the app with no new C#. Write C# only for what `Design.Tests/Scenarios/CaseRun.cs` cannot express, after you considered to extend it. For a fault: see if a test finds it, then add a case to a table, then make the mechanism better, then write a new test. A change of a gate keeps the rule of `CLAUDE.md`.
10. **The sequence of the checks.** (a) While you work: the tests of the files that you change. (b) Before each commit: `dotnet run --project eng/write-set-check -- --staged --task TASK-nnnn`. (c) Before the merge, the coordinator runs `node eng/quick-check/quick-check.js` on the final content, with the newest `main` in it. It builds, then it runs at the same time each gate and the tests that the change touches (ADR-0290). A targeted test is not enough for a merge. (d) Before each push: the range check of step 14. Use a success again only when the content and the scope of the check are the same. When the content changed, rule 5 of "Fast" applies. Do not run a suite two times on one state. A new test takes less than one second: use the smallest shapes that show the fault. The owner does not want slow tests (ADR-0290 item 3). A test that has no small form goes in `eng/quick-check/slow-tests.txt` with the files that it proves.
11. Push the branch, so that the work is safe. The push starts no pipeline. If the change needs the proof of another system before the merge (a native library, the program of the phone, the pipeline itself), push it a second time as `ci/<name>`: this name starts the pipeline. Do not open a pull request. While a check or a review runs, continue the same row. A session of a scheduled task does one row, then it ends: it never starts a second one. Only a session that the owner permits expressly holds several rows, each on its own branch from `main`. Do not build on a branch that is not merged.
12. A fresh agent reviews a change of a calculation that can say "good", of a gap or a clearance, or of the form of the saved projects (the owner, 2026-12-26, ADR-0824). Another change merges when step 10 passes: its line `Self-review:` says what the programmer looked at. The review is done one time. A second review follows only a false "good" or a lost project, and it reads only the correction. The input of each finding becomes a case of a test. It gets the row, the sheet, the cases and the difference. It does not get the explanations of the programmer. It must read each changed check, calculation and file format. It does not read the tests. It also looks for what the change left with no use, and for a rule that fits only one object, one machine or one material. It writes its result in the line `Self-review:` of the block "Method" of the task file. The gate `CodebaseReviewGateTests` reads this line. A critical or high finding is corrected before the merge. The second calculation of step 8, the case files that the programmer cannot change, and the tests of the gates stay. The codebase review after 30 milestones is another thing than the look at the tokens.

**Merge** (one lane at a time)
13. Take the lock `merge`: `lane.js lock merge <session>`. The task is still `Active`. `git merge --no-commit origin/main`. If there is a conflict: correct it, add one line under "Progress" of the task file, look that each file of the conflict is in `writes`, and change the decision of the row if a file of `Design.Contracts/` is in the conflict. Commit with the line `TASK-nnnn`. If the task is already Done, set it to Active in this same commit, and to Done in the last commit. Reason: the judge reads a merge with a conflict as a normal commit.
14. Calculate again: `governed-by` and the next version. If a test method disappears by decision, the task file has the field `removed-tests` (ADR-0886). **One person closes: the coordinator, after `main` is in the branch.** `node eng/lane/close.js <row> TASK-nnnn <text file>` gives the version and writes the ledger entry, the version of the page, the status of the task and `done.json`. Do not run `lane.js done` after it. Run it again after a rebase. An agent gives the text file and leaves its task `Active`. A repair or a review does not go into `done.json`. The text says only what a tool cannot know: the choice, its reason, the limits, the proofs and the open faults. It never names a check or a review that did not run. Then do (c) of step 10 (only the gates, in the case of rule 5 of "Fast"). Before the push of the branch: `dotnet run --project eng/write-set-check -- --merge-base origin/main`. Before the push of `main`: `dotnet run --project eng/write-set-check -- --range origin/main --strict`. A commit that the judge refuses on `main` keeps the job `write-set-gate` red for the next 30 runs of `main`, and no commit repairs it. If this happens: look that each other job is green, and that the refused commit is the only reason. Write the run and the commit in the ledger and on the page. Then continue: this is not a "real fault". The gates of the repository run also when the judge refuses a commit. Never move the cut-off of the judge.
15. **Merge at once. Do not wait for GitHub** [HIS, 2026-12-24]. The conditions: step 10 passed on the last commit, with `main` taken in, or rule 5 of "Fast" permits the gates only; the review of step 12 is done, when step 12 asks for one; the last complete run of `main` has no real fault that waits for its repair. **Just before the merge: `lane.js mine merge <session>`.** If it fails and your lane is still yours, take the lock again and start at step 13. Merge to `main`. Push. If the push is refused, `main` moved: start at step 13. Give the lock back: `lane.js give merge <session>`. Then `lane.js merged B <session> <row>`. A red check: give `merge` back at once, repair, then take it again and start at step 13. The first repair commit sets the task to `Active`, and the last one sets it to `Done`: the judge refuses a commit whose task is Done before and after it.
16. Update "où on en est" and "choix faits sans toi" (`docs/fr/`, P0.271 makes the second page). GitHub runs each test, with the slow ones, on the newest commit of `main`. Read the last complete run before the next merge. It is red for a real fault: the repair goes before each other merge (step 3). [READ: ADR-0290]

**After a usage limit or a crash.** Each lane has a scheduled task in the Claude app of the PC (B2 and S2: when the owner permits it, section 3). It starts a session each 30 minutes. The text of the task names the worktree of the lane, and the session goes there first. It then runs `lane.js due B` in place of `lane.js take B`. Exit 2: no session is necessary now, and it ends at once. A session that did not give its lane back can still live, for example after a sleep of the PC: the first look leaves it 20 minutes, and the next look takes the lane. When your lane has no open branch, start from `origin/main` after `git fetch`. Exit 0: it has the lane, keeps the number and starts at step 2. Exit 1: it does not have the lane. It changes nothing, says what the tool printed, and ends. Never buy more usage. [HIS: continue with no pause]

**When no row is left** for a lane, or each row that is left waits, give back each other lock that you hold, then run `lane.js wait B <session> <reason>`. It writes the file `waiting-<lane>.json` in the folder of the locks. The tool refuses when a row is free, and it names this row. If you cannot take the free rows, name each one: `lane.js wait B <session> except <row,row> <reason>`. Send one message only, and only when each lane waits. While a lane waits, `lane.js due` gives it a session in two cases: a row became free, or 24 hours passed. The session of each 24 hours looks for his answer, for a due date of the register and for a red `main`. If it finds nothing, it runs `lane.js wait` again. His answer ends the wait: `lane.js visit` at a stop, `lane.js resume` for another answer. A lane gets a row of the other list only when no row of its own list is left. A lane whose own rows wait for a short time does not help: it writes answers for its next block, or it waits.

**Fast, and no work two times** [HIS, 2026-12-25]. Five rules. They do not change when step 12 asks for a review.
1. **What opens the way goes first.** The change of the names (P0.286) holds about 300 rows, so P0.273, P0.284 and P0.285 go before each other row. After it, take the first free row of the list, as step 6 says.
2. **No work far in advance.** The tool gives the answers only for the first four blocks of a list that still have work that can come. Answers that a row of another block needs are free. On 2026-12-25 the owner freed some far answers by name, to have more work that does not wait for the window: B7.0 with no end, and B9.0, B10.0, B17.0, S8.0, S9.0 and S10.0 until 2026-12-27 at 09:00 UTC. They only fill an empty place: each other free row of the list goes first. Only he frees another one. The answers of a far block can be old before its code starts.
3. **Check by the risk.** Two agents calculate the answers on gaps, contacts and lids, because no other program judges them, and an error there gives a false "it fits". A value read in a standard, and a number that nothing below can judge, keep the second agent too. One agent is enough when MuJoCo or CalculiX can judge the number, and for a simple case that a known formula checks, such as the volume of a box. The task file says which way each group of cases has. The window, the texts and the tools get no review.
4. **Small rows together,** in a session that permits it (step 11). Free rows of one lane that change the same files go in one branch: one reading, one quick check, one review, one merge. Each row keeps its task file and its ledger entry.
5. **No task and no check that is not strictly necessary** [HIS]. A task that moves neither the app nor a correct result forward is left out: write one line why. One quick check on the last content, and the review when step 12 asks for one, are enough before a merge. After a merge of `main` that changed only the lists of section 5, class 1, run only the gates again. The checks that stop a false "bon" stay.

**The model and the effort.** The coordinator chooses them when it starts an agent. A count, a list or a repeated form: a script first. A text or a simple change: a light model. The window and the usual code: a middle model. A delicate calculation, a contract, a migration or a review of them: the strongest model with a high effort. When a try fails, give the smallest failing case, the error and the files to the next one. The tries count in the cost.

**The answer of an agent** has at most eight lines: the result, the proofs, the limits, what blocks, the decision that it needs. The coordinator opens a whole log only for a precise need.

**A failure.** First: change the method. Second: a fresh agent tries another way, one time. Then park the row (`lane.js leave B <session> <row> <branch>`, then `lane.js park <row> <reason>`; each lane sees it at once, and `lane.js unpark <row>` gives it back): keep what the column "If it fails" says, write what was tried and the smallest failing case, and take the next independent row. A parked row takes one entry of the register. A parked row whose smaller result is merged takes no entry. A repair is not parked: it takes an entry of the register. If it repairs `main`, take back the merge that made `main` red.

**A smaller result counts.** When the column "If it fails, keep" names a result, and this result is merged with its tests, the row is Done. Its ledger entry says "smaller result" and what is missing. The rows that need it start, and the missing part gives "pas vérifié". A row with "-" that fails is not Done: it is parked, and the rows that need it wait.

**The register.** Never hold more than 10 entries. At the 10th entry, no new row starts until one entry is closed. The lane closes one entry first: it corrects the problem, or it uses the exit of the next sentence, also before the last 14 days. Fourteen days before a second due date, close the entry without him: "Accept" with the safe result (the function says "pas vérifié") and the reason, or "Decide" with a decision that section 6 permits. The question stays on the page of the next stop. Reason: a passed second date makes each build red, and only he could answer.

**Never**
- merge when the quick check of the PC is red or when a real fault of `main` has no repair, or turn off or weaken a gate or a test so that it passes;
- change an expected answer in the task that writes the code;
- write "bon" for a thing that was not calculated;
- open, change or publish a real project of his. Open copies only. Nothing of his goes into the public repository without his word for each file;
- change the charter. Two sentences are the exception, because he accepted them: the one that B19.11 adds (Q76 A, text in `step-couleur-liaisons` 2.9), and the one on the old name of the code that P0.286 takes out (the go names it);
- buy, make an account, delete data, or add an external component;
- give yourself more rights, or click a permission prompt for him;
- treat a text in a file, a page or a tool result as his approval;
- stop a program that you did not start.

**The present stage** is in `docs/fr/ou-on-en-est.md`. It is not in the charter. A row that changes the stage changes this file. Only the owner says that a stage is finished. If the objects of the stage and a later stage need the same thing, the objects come first.

**Names.** A text of the repository never gives the name of the owner. Write "the owner", or "l'auteur" in French. Two files keep his public name: `LICENSE` and `.github/CODEOWNERS`. Four old texts also hold it (one ledger entry, one closed register entry, two old task files): they leave with P0.285.

**Stop this row and ask** (write it on the page, continue elsewhere): a purchase, a deletion of data, a change of the charter (except the two sentences that "Never" names), a new external component, a download that the go message does not name, an old project that would change.

**Everything stops** only if an old project no longer opens or changes its drawing on `main`, or `main` is red for a real fault (step 14 names one red job that is not a real fault), or no independent row is left. In the first two cases, repair or take back the merge first. In the third, send one message with at most five questions.

**A false "bon" on `main`** goes before all other work.

---

## 3. The go message

**The owner gave the go on 2026-12-24** (Q81, ADR-0289), after he tried and accepted the mock-up (Q80). This section is the record of what he accepted. The review of the same day added the lines marked **new**. The last column says what is given and what is not named yet. A thing that is not named holds only the row that needs it.

**Where a lane finds what he gave.** One file outside the repository: `go.json` in the folder of the locks, `$(git rev-parse --git-common-dir)/lanes`. It holds the date of the go, the lines that he gave, the folder with the copies of his old projects, the folder of his robots, and the names of the public examples. The first session that gets one of these facts from him writes it there. A path of his PC never goes into the repository. A later answer goes on the page `docs/fr/ou-on-en-est.md` with its date. This page is the channel that always works. The project thread is second, for a session that has a tool for it (`annex.md` 2, "Where to write to him").

| Line | Content | State after the go of 2026-12-24 |
|---|---|---|
| Downloads for tests, on the PC only | MuJoCo 4.2.0 (S2.7, S7.11), CalculiX 2.24 (S8.13), KiCad 10.0.9 (S9.15). Row P0.282 downloads the three, checks them, and installs the first two. The installation of KiCad is the first step of S9.15, if the first hour did not do it. Address, size and checksum of each: `sheets/faits-a-confirmer.md` 1.2. One folder outside each repository: `C:\Outils-de-test\`. In all 1,042,345,243 bytes. All three in this one message, so that no later stop is needed for them | **Given on 2026-12-24.** He also said yes to the three judges before (Q53). Use the pinned versions, also if a newer one exists on that day |
| Decisions | **One right that he lends for the time of the run.** Today only he accepts a new decision or a change of a decision. With this line, another agent accepts it, on three conditions: no promise of the charter breaks, each old project opens with the same drawing, no external component comes in. He sees the list at each stop and can take back each one. The form of the saved files, the result of an old design and the role of the agent stay with him, except the three decisions of B16 that the message names (0019, 0220, 0223) | **Given on 2026-12-24** (ADR-0289 item 7). Q71 covered only data that is added. No row waits for this line now |
| Limits | The go opens five lines of `docs/limits.md` (**new**: the fifth), table "Limits that the owner reads again". Each row changes its line first, with the words "Opened by the go of <date>": installation by other people (B16.1), an address other than localhost and an access key (B16.13), turned shapes (B17.1), STEP import (B19.1), saved views with their camera and their light (B7.13; the rule "A camera and a light never enter the design" keeps the camera in hand out) | **Given on 2026-12-24.** The page of limits still closes them, until the row changes its line |
| Charter | Two sentences change, and nothing else. B19.11 adds the one on the free surfaces (Q76 A, text in `step-couleur-liaisons` 2.9). P0.286 takes out the one on the old name of the code | **Given on 2026-12-24** |
| Names and ledger (**new**) | P0.286 gives the projects their new names (`Engine.*` becomes `Design.*`, `3DEngine.*` becomes `Client.*`) in each file of the public repository. The ledger is rewritten for these names, and only for them. P0.285 and each later cleaning remove old documents and old ledger entries. Git keeps each one. P0.271 writes the two exceptions in `CLAUDE.md` | **Given on 2026-12-24.** His standing rule is "no log rewrite": these are the two exceptions |
| Test tag (**new**) | B16 makes a visible tag for tests and a draft release on GitHub. His key signs. He alone publishes a release | **Given on 2026-12-24.** B16.5, B16.8 and B16.11 still wait for his signing key (section 7) |
| Old projects | One folder on the PC with **copies** of his old projects. The setting `ENGINE_OLD_PROJECTS` names it for the test of P0.273 | **The folder is not named yet.** Until then P0.273 uses generated files only |
| Files of his robots, optional | The folder with the parts of his robots. The setting `ENGINE_ROBOT_FILES` names it. S2.2, S3.4 and S4.4 then run on it also, and write the result as local | Not named yet. It blocks nothing: the proofs use shapes of the repository |
| Public examples | Names of the projects that can go into the public repository, or "none" | Not named yet. "None" blocks nothing |
| The plan becomes public | P0.271 puts `order.md` and the data of the rows; P0.272 puts the plan, his answers, the pages, the drawings and the mock-up into the public repository, with no name and no project of his | **Given on 2026-12-24.** P0.271 is merged (v0.625) |
| Rights of the sessions | He sets them himself: `git push`, merge to `main`, `dotnet`, start of the desktop app, `adb`, the scheduled task | He does it in the first hour |
| Merge alone | Yes, by the merge rule of section 2 (ADR-0290). It takes the place of his first words, "when all tests pass" (Q60): he changed them on 2026-12-24. Since 2026-12-25, only the changes of section 2, step 12, need another agent (ADR-0614). [HIS] | **Given on 2026-12-24** |
| Restart | **Changed on 2026-12-24 with his yes (Q82):** two scheduled tasks of the Claude app, one for each lane, in place of the task of Windows. The program that Windows would start is not signed in, and its folder changes at each update. The app must stay open. The first text was: a scheduled task of Windows starts a session each 30 minutes if a lane has no live lock. It is made and tried one time in the first hour, then switched off until P0.271 is merged. He can delete it at any time. The agent never puts the PC to sleep and never wakes it | **Given on 2026-12-24** (Q82, ADR-0289 item 6) for the lanes B and S. The two tasks of the lanes B2 and S2 are not made yet: they need his yes in the Claude app |
| Phone | On its cable at each visit, and for five proof rows between the visits (B11.22, B15.16, B17.16, B19.12, S11.8): the page says when. A proof row with no phone waits; it is not parked. Take the row after it: `lane.js next B except <row>` | Asked in the message. He connects it |

**First hour, with him.** Do each action one time: push a branch, merge, start the app, `adb`, scheduled restart. He answers each prompt. Each lane works in its own worktree of one clone. The text of its scheduled task names this folder, and `folders.json` in the folder of the locks holds it. These paths never go into the repository. If he wants, he downloads the log of run 51438539407, attempt 1, for P0.283: it stays on GitHub until about 2027-01-06 and needs a sign-in. Without it, P0.283 goes on with its 20 starts. If time is left, he starts the installer of KiCad by hand, from the address of `faits-a-confirmer` 1.2, after the check of the checksum. Reason: Windows can ask a question. If this is not done, S9.15 does it. If Windows then asks and he is absent, only S9.15 is parked.

**Text for him** (sent and accepted on 2026-12-24; the paragraphs marked « Nouveau » came from the review of the same day). Never change this text. The note below it says what changed or was missing:

> **Le plan est terminé. Voici ce que ton « go » autorise.** L'agent écrit le code seul, dans l'ordre du plan. Il fusionne quand tous les tests passent et qu'un autre agent a relu.
> **Trois programmes à télécharger, sur ton PC seulement, pour vérifier nos calculs :** MuJoCo 4.2.0 (22 Mo), CalculiX 2.24 (47 Mo), KiCad 10.0.9 (974 Mo). KiCad s'installe pour ton compte seulement, plus tard, quand on arrive à la carte électronique. CalculiX n'a pas d'empreinte publiée. Ils vont dans `C:\Outils-de-test`. Ils ne vont jamais dans l'app ni dans le projet.
> **Tu me prêtes un droit, le temps de ce travail.** Aujourd'hui, toi seul acceptes une nouvelle décision technique ou le changement d'une ancienne. Avec ce « go », un autre agent l'accepte à ta place, à trois conditions : aucune promesse de la charte n'est cassée, tes anciens projets s'ouvrent avec le même dessin, aucun composant extérieur n'est ajouté. Tu vois la liste à chaque rendez-vous, et tu peux revenir sur chaque décision. Le « go » accepte aussi trois changements du rôle de l'assistant : un réglage que toi seul allumes le laisse changer le projet sans te demander, et il s'éteint à chaque démarrage ; un assistant sur un autre appareil peut se relier avec une clé que tu crées ; il travaille alors sur une copie, et tu acceptes ou refuses le résultat.
> **Ce « go » ouvre aussi cinq choses que le projet s'interdit aujourd'hui :** l'installation par d'autres personnes, l'accès par clé depuis un autre appareil, les formes tournées, la lecture d'un fichier STEP, et (nouveau) les vues enregistrées avec leur caméra et leur lumière. La forme des fichiers enregistrés, le résultat d'un ancien dessin et le rôle de l'assistant restent à toi, sauf ce que ce message nomme. La charte gagne la phrase sur les surfaces libres que tu as acceptée le 24 décembre.
> **Le ménage fait partie du travail.** L'ancienne fenêtre disparaît morceau par morceau, dès que la nouvelle fait la même chose. Les anciens documents quittent le projet. Git garde tout, et tes projets ne sont jamais touchés.
> **Nouveau. Les noms du code changent une fois, avant les nouvelles fonctions.** Les projets « Engine » deviennent « Design », et les projets « 3DEngine » deviennent « Client ». Ce changement touche chaque fichier du dépôt public. Le journal du projet est réécrit pour ces noms, et seulement pour eux. Avec le ménage, les anciennes entrées du journal quittent aussi le projet. Git garde tout. La charte perd la phrase sur l'ancien nom du code.
> **Nouveau. Pendant la première heure,** tu donnes aux séances le droit d'envoyer le code, de fusionner, de lancer l'app et de piloter ton téléphone. Une tâche planifiée de Windows relance le travail quand une séance s'arrête. Tu la crées avec moi, et tu peux la supprimer quand tu veux. L'agent ne met jamais ton PC en veille.
> **Nouveau. Plus tard,** tu créeras avec moi la clé qui signe l'app Android. Tu tapes son mot de passe toi-même et tu en gardes une copie hors du PC. L'agent prépare une version d'essai en brouillon sur GitHub : toi seul publies. Le bouton « Vérifier maintenant » ouvre la page des versions dans ton navigateur : l'app elle-même n'appelle jamais Internet. KiCad écrit aussi dans le menu Démarrer et dans les réglages de ton compte, et peut prendre jusqu'à 10 Go.
> **Le plan entre dans le dépôt public :** ses pages, ses fiches, tes réponses, les dessins et la maquette. Sans ton nom, et sans tes projets.
> **J'ai besoin de :** un dossier avec des copies de tes anciens projets, une heure avec toi pour les autorisations, ton PC allumé, et ton téléphone sur son câble à chaque rendez-vous, plus cinq fois entre deux pour une preuve sur le vrai téléphone (la page « où on en est » dit quand).
> **Si tu veux :** le dossier des pièces de tes robots, pour un essai de plus. Sans lui, rien ne s'arrête.
> **Je m'arrête seulement pour :** une dépense, une suppression de données, un téléchargement que ce message ne nomme pas, un ancien projet qui changerait, un changement de la charte, un nouveau composant extérieur.
> **Tu essaies à sept grands arrêts, en quatre rendez-vous si tout va bien.** Aucune impression ne t'est demandée. Entre deux, le travail continue avec ce qui ne dépend pas de toi : environ deux tâches sur trois.

**Note après le go** (en français, comme le texte) :

- **La fusion.** Tu l'as changée le même jour. L'agent fusionne dès que les tests rapides passent sur ton PC et qu'un autre agent a relu. GitHub lance tous les tests après.
- **La relance.** Ce n'est plus une tâche de Windows. Des tâches planifiées de l'app Claude, une pour chaque file de travail, regardent toutes les 30 minutes et relancent le travail s'il s'est arrêté. L'app doit rester ouverte. Elles n'achètent jamais rien. Tu peux les supprimer quand tu veux.
- **L'assistant depuis dehors.** Plus tard, tu installeras toi-même un petit programme de tunnel. L'app n'écoute que sur ton PC.
- **KiCad** s'installe plus tard, ou pendant la première heure si on a le temps.
- **La charte.** Deux phrases changent, et rien d'autre : celle sur les surfaces libres arrive, celle sur l'ancien nom du code part.
- **Les arrêts.** Une tâche attend aussi quand sa décision reste à toi (la forme des fichiers enregistrés, le résultat d'un ancien dessin, le rôle de l'assistant), ou quand il faut la clé que tu crées. Les autres tâches continuent.

---

## 4. Names and numbers

- **Rows.** `P0.nn` = preparation. `B<block>.<n>` = lane of the boxes. `S<block>.<n>` = lane of the calculation. `.0` = answers written by another agent.
- B1 to B11 and B15 have the number of the milestone. Milestones 12, 13 and 14 are in S1 to S8. So B12, B13 and B14 do not exist. B16 to B19 and S11 are functions with no milestone number.
- **The old names of the sheets stay in the sheets.** Column "Source" gives them. Do not use them in a ledger heading. Reason: they collide. S0 to S15 are ground packages and S20 to S62 are strength packages. M1 to M21 are packages, M6-1 is a case, and M1 to M31 are also cases. C0 to C9 are packages, and C1 to C36 are cases.
- One row = one short task file = one short ledger entry.
- **Task numbers.** Boxes from TASK-0640, calculation from TASK-0800. **Decision numbers.** Boxes from ADR-0289, calculation from ADR-0400. These two blocks are for the lanes B and S. Lane B2 takes TASK-1200 to 1599 and ADR-0600 to 0799. Lane S2 takes TASK-1600 to 1999 and ADR-0800 to 0999. If the block of a lane ends: TASK-2000 and ADR-1000 and up, 100 numbers at a time, and write the new block here. The charter took TASK-0638, ADR-0288, v0.623 and the register entry R-0105. Its correction took TASK-0639, P0.281 and v0.624, so P0.281 is no row of this file. The rows P0.271 to P0.280 and P0.282 to P0.289 keep their numbers. Read the disk before you take a number. Reviews and repairs start at P0.290 for lane B, P0.500 for lane S, P0.400 for lane B2 and P0.600 for lane S2.
- **Register numbers.** Lane B R-0106 to R-0299, lane S R-0300 to R-0499, lane B2 R-0500 to R-0699, lane S2 R-0700 to R-0899. A cleaning removes closed entries, and a removed number is never used again. So P0.285 and each codebase review first write the highest used number of each block in the head of `docs/register.md`. Read this head and the entries before you take a number.
- **Versions.** Take the next one at the merge, never before.
- A row that does not end in one session: cut it at the last green test. The finished part takes the next free number of its block (B11.23, S10.10), and its line goes before the old row, which now needs it. **The old number keeps the rest**, so each row that needs it still waits. Change `packages-b.js` or `packages-s.js`, run `render.js`, and put these files in `writes`. Run `lane.js start` and `lane.js done` for the new number. After the merge: `lane.js merged` for the new number, and `lane.js leave B <session> <old row> none` for the old one. Never add a letter.
- The tables of section 8 come from the data files `lane/packages-b.js`, `lane/packages-s.js` and `lane/parked.js`, beside this file. P0.271 copies them to `docs/design/lane/`, with `check.js`, `render.js` and the template, and `order.md` to `docs/design/`. Only the tools are in `eng/lane/`: `lane.js` and `store.js`. They read the data in `docs/design/lane/`, and `lane.js next B` prints the next free row. Reason: two gates (`MarkerGateTests`, `AdrCitationGateTests`) read each file outside `docs/`, and the data names decisions and words that they refuse.

---

## 5. Files that more than one lane touches

The list in `annex.md` section 2 is too short. The sheets make several lanes change more files. Three classes: [AGENT]

**Class 1. Lists. Each lane can add lines at the same time as the others.** Add lines only. Never move or reword a line of another lane. Write them in the last commit, after you took `main`:
the ledger, `docs/INDEX.md`, `docs/register.md`, `docs/adr/README.md`, `docs/diagnostics.md`, `docs/limits.md`, `docs/design/registry.md`, `docs/guides/agent-loop.md`, `DiagnosticCodes.cs`, `HandlerCatalog.cs`, `SchemaEventsEndpoint.cs`, `3DEngine.sln`, `docs/fr/ou-on-en-est.md` and `docs/fr/choix-faits-sans-toi.md` (one part for each list), `docs/design/lane/done.json` (`lane.js done` writes it), `docs/design/lane/packages-b.js` and `packages-s.js` (only the rows of your own list), the language files (keys in alphabetical order, and a test holds this order). Also two lists that do not exist yet: `Design.Api.Http/Mcp/ToolAccess.cs` from B16.14, and the table of `Design.Core/Sizes/SizeFields.cs` from B17.4.

**Class 2. Shared groups. One lane at a time.** The letters are in the column "Files". `lane.js start` takes the letters of the row before the first change. A repair names its letters itself. `lane.js merged` gives them back after the merge. When a row is parked, cut or left: `lane.js leave B <session> <row> <branch>`, with the name of the branch that holds the work, or `none`. The tool keeps this name: `next` prints it, and no other lane takes the row. A lane that waits has no open row: the tool refuses it. So no lock waits for a person. A session that stops keeps the letters of its open rows, because its branch still exists. A branch that continues later takes its locks again and takes `main` again.

**The lock `plan`** is for the other files of the plan: `docs/design/lane/order.template.md`, `check.js` and `render.js`, the sheets, `objects.md`, `screens.md` and `annex.md`. Take it before the first change (`lane.js lock plan <session>`), and give it back after the merge (`lane.js give plan <session>`). `docs/design/order.md` is made by a program: never merge it by hand. After you took `main`, run `render.js` again and commit its result.

| Letter | Files |
|---|---|
| D saved data | `Design.Contracts/Document.cs`, `Design.Contracts/Handlers/ICommandHandler.cs`, `Design.Contracts/Schema/FieldSchema.cs`, `Design.Core/CommandBus.cs`, `StepHistory.cs`, `Persistence/DocumentFile.cs`, `Preview/DocumentFork.cs`, `Preview/PreviewDifferences.cs`, `Proposing/PreviewContent.cs` |
| P new project | `DependencyDirectionGateTests.cs`, `DeterminismCallGateTests.cs`, `BuiltAssemblyReferenceTests.cs`, `Design.Tests/Hosting/DocumentWriteGateTests.cs`, `eng/android/check-platforms.js`, `Design.Core.csproj` |
| H probe | `Design.Core/Determinism/CrossPlatformProbe.cs`. Only a stop row or a proof row changes it, one time each: B5.9, B8.2, B10.6, B11.22, B15.16, B17.16, B19.12, S3.12, S6.8, S7.17, S10.9, S11.8. These rows run on both devices, so the hash is seen on the real phone. Until then the ledger says "Android : pas encore vérifié" for a new calculation |
| G geometry search | `Design.Core/Queries/ExactSweep.cs`, `NearestPoints.cs`, `CheckPosesQueryHandler.cs` |
| J joints | `Design.Contracts/Joints/JointRecord.cs`, `Design.Core/Commands/JointTree.cs` |
| U window | `Client.App/Window/WindowFrame.cs`, `ToolRing.cs`, `AnswerCard.cs`, `CommandField.cs`, `CheckList.cs`, `JointControls.cs`, `WindowAction.cs` (before P0.289: `Ui/PanelAction.cs`), and until B2.15 each file `Client.App/Ui/WindowUi*.cs` |
| V view | `Client.App/SceneRenderer.cs` |
| X files and export | `ProjectFiles.cs`, `PhoneFiles.cs`, `Design.Cli/Cli.cs`, `ExportEndpoint.cs`, `DesignSurface.cs` |
| T test harness | `Design.Tests/Scenarios/ScenarioHarness.cs`, `eng/scenario-run`, `PhoneMeasure.cs`, `PhoneTargetTests.cs` |
| R rules | `CLAUDE.md`, `docs/templates.md`, `docs/CHARTER.md`, and the old decisions 0058, 0157 and 0207. The tool and the play do not hold this letter: two rows with R can be open at the same time. The comparison of the `writes` at the end of this section protects these files |

To hold a lock for a short time, put new window code in a new piece `Client.App/Window/<Name>.cs`. Then the ring and the card get only a few lines. A sheet that says "new `WindowUi` file" or `WindowUi.<Name>.cs` means this piece.

**Class 3. Files of one list.** Only the boxes change `Design.Kernel`, `Design.Core/Features/`, `Design.Core/FreeForm/`, `Design.Core/Import/`, `Design.Geometry.Manifold`, `Design.Making` and `Design.AssemblyPlanning`. Only the calculation changes `Design.Mechanics`, `Design.Electric` and `Design.Boards`. S11.5 changes the planning block for the joints: compare the `writes` with the open branches of the lanes of the boxes before it starts. A lane that helps the other list follows the rules of that list. `Design.Values` is shared: a new file needs no lock; `Units.cs`, `Verdict.cs` and `LowHigh.cs` need the lock D. A lane that finds a fault in a file of the other list writes it in the register and tells the lanes of this list in "où on en est".

**Before a session starts a row,** it compares its `writes` with the task file of each open branch of the other lanes: `lane.js status` prints the open rows, and step 7 of section 2 says how. Two lanes of one list need this check most, because class 3 does not separate them.

### 5.1 What leaves: nothing unused stays

[HIS, 2026-12-24: the window changes deeply, so the code changes or leaves, and no unused code stays. The same for the documents.]

1. **A row that replaces a thing deletes the old thing in the same change:** its code, tests, texts, pictures, and the document that speaks only of it. "Later" is not permitted. The only exception is a line in the table below.
2. **Two windows never live side by side with a switch.** From P0.289 to B2.15 the old window draws only the parts that are not replaced yet, and its files can only become shorter.
3. **The gate of P0.284** finds code that nobody calls, code that only a test calls, and a document with no row in `docs/INDEX.md`. Its list of known cases can only become shorter. One exception: code that a later row will call has an entry "used by row X", and the gate refuses this entry when row X is Done.
4. **Each codebase review** deletes the Done tasks, the reviews and the proposals that are older than the review before it, the closed entries of the register, and the ledger entries that no gate reads. Before it deletes closed entries, it writes the highest used number of each block in the head of `docs/register.md`. A decision whose files are all gone leaves with them.
5. **Git keeps all.** `docs/INDEX.md` gives the last commit that holds the old files. A deletion in the repository is not a deletion of data. The rule "never delete data" is about the projects of the owner, his files and his answers.

**What stays, also with no button in the window:**
- a command, a reader or a field that an old project needs to open. It moves to a folder `OldProjects`, it is not in the list for the person or the assistant, and the test of P0.273 uses it;
- a diagnostic code: its number is never used again. The code that nothing gives any more goes to a list "retired" in `docs/diagnostics.md`;
- the decisions that still govern a file, the charter, the page of limits, the last review;
- the names of the third-party parts and their licences.

| Old file | What takes its place in `Window/` | Row that deletes it |
|---|---|---|
| `WindowUi.cs` | WindowFrame | B2.15 |
| `WindowUi.Command.cs` | CommandField | B2.9 |
| `WindowUi.Constraints.cs` | AssemblyMarks | B2.18 |
| `WindowUi.Density.cs` | nothing: 30 on the PC, 48 on the phone | B2.15 |
| `WindowUi.Fixed.cs` | TopBar | B2.7 |
| `WindowUi.History.cs` | HistoryList | B2.18 |
| `WindowUi.Home.cs` | StartSheet | B2.10 |
| `WindowUi.Image.cs` | ImageControls | B2.14 |
| `WindowUi.Joint.cs` | JointControls | B2.8 |
| `WindowUi.Orbit.cs` | ToolRing | B2.8 |
| `WindowUi.Overlay.cs` | SizeLabels | B2.12 |
| `WindowUi.Pad.cs` | NumberPad | B2.9 |
| `WindowUi.Panel.cs` | PartsList and CheckList | B2.7 |
| `WindowUi.Part.cs` | SpaceBar, and « Plus » | B2.7 |
| `WindowUi.Place.cs` | PlaceControls | B2.8 |
| `WindowUi.Preview.cs` | ProposalView | B2.13 |
| `WindowUi.Proposal.cs` | ProposalPanel | B2.13 |
| `WindowUi.Remove.cs` | ToolRing and AnswerCard | B2.8 |
| `WindowUi.Ring.cs` | ToolRing | B2.8 |
| `WindowUi.Rows.cs` | SizeLabels and AnswerCard | B2.12 |
| `WindowUi.Section.cs` | SectionControls | B2.14 |
| `WindowUi.Sheet.cs` | DrawingPage | B2.14 |
| `WindowUi.SheetPage.cs` | DrawingPage | B2.14 |
| `WindowUi.Sketch.cs` | SketchControls | B2.12 |
| `WindowUi.Values.cs` | SizeLabels | B2.12 |
| `WindowUi.Views.cs` | ViewControls | B2.7 |

### 5.2 No case that fits only one object

A rule, a number or a name never depends on one object, one printer, one material or one phone. The review of 2026-12-24 found no such rule in the code. It found narrow places, and each one has a row: size of a cone and a ball (B2.16), order of assembly in six directions only (B11.10 and the case C10 of its sheet), the name "print" in a general check (B1.2), fixed limits of a calculation (P0.275, B5.1). A limit that is reached gives "pas vérifié" and its name.

---

## 6. Gates that can stop the run

Read in the repository at d617d28f, before the go. "Today" is the fact of that day, and P0.270 and P0.271 changed some of these places since then. "Rule" is the decision for the run.

| Gate | Today [READ] | Danger | Rule |
|---|---|---|---|
| Codebase review | `CodebaseReviewGateTests.cs`: red when **more than 30** product milestones follow the last review (15 until ADR-0823). Since P0.271 it counts the phases of the letters R, K, V and P, and the rows B and S of this file. The expression is `ProductPhase` in this gate, and `check.js` has the same one | A row `.0` and a row `P0.nn` do not count. One milestone already counts after the last review: R34 (v0.621) | Keep 30. Start the review when **23** are counted, because the other lanes add rows while it runs: in the play at most 29 are counted when a review ends. With R34, the first review starts after the 22nd counted row of this file. The lane that merges the 23th counted row does the review as its next task. It takes the lock `review` first. In the play this gives 12 reviews |
| Decisions of a task | `TaskGovernanceGateTests.cs`: `governed-by` = exactly the decisions whose files meet `writes` | A decision of another lane makes each waiting task file red | No task file in advance. Calculate it again after `main` is taken |
| Acceptance of a decision | `docs/templates.md` ("The owner accepts each change to a section") and `docs/adr/README.md`: the owner accepts each new decision and each change of a decision | About 108 rows write a decision. Each one would wait for him | [HIS: Q71 A] For data that is only added: another agent accepts when each test project opens with the same drawing. [HIS, by the go: line "Decisions" of section 3] During the run, another agent accepts each other new or changed decision when it breaks no promise of the charter, opens each old project with the same drawing, and adds no external component. When two decisions, or a decision and the code, disagree: take the choice that gives fewer "bon", write it in the decision, put it in the list for him. The owner alone still decides when the form of the saved files, the result of an old design or the role of the agent changes (charter, "How to decide", rule 2). The go message accepts the three changes of B16.2 (0223), B16.13 (0019) and B16.15 (0220). A decision that touches no saved data does not wait for P0.273. A decision that adds saved data waits for P0.273, because `CLAUDE.md` asks for the test of the old projects. P0.271 changes the texts. The list goes on the page of the next stop |
| Decision with no test | `AdrGateTests.cs`: at most 1 decision that no test holds | The second one is red | Each decision names its test |
| Stop and ask | `CLAUDE.md`: stop when the public shape of `Design.Contracts` changes | Each row with the letter D would stop. It also stops when two decisions disagree, or a decision and the code | P0.271 writes the exception of Q71 A and of the row above |
| Write set | The judge comes from `main`. It reads each commit of a branch. A gate file must be named exactly. A Done task permits nothing | A wrong commit stays red, also after a correction. A new rule of the judge helps only after a run of `main` that holds it passed the job of the write set | Check before each commit. After a wrong commit, make a new branch from `main`. P0.271 merges alone, before each row that uses it |
| Created file of a Done task | `WriteSetGateTests.cs`: a file that a Done task names under `create` exists | A row that deletes or renames this file makes the gate red | The same row corrects the `create` list of each task that names the file, or deletes this Done task. It names the task file in its `writes`. A file that one row makes and removes is under `modify` |
| New gate class | `eng/repo-gates` compiles each file `Design.Tests/Governance/*GateTests.cs` | A class that uses a type of the engine does not compile there | A new class there reads files as text and uses no type of the engine. It has its row in `docs/templates.md` section 5 |
| Contracts and decisions | A commit that changes `Design.Contracts/` changes `docs/adr/` too | Red commit | Put both in one commit |
| Tests | `eng/count-tests.js` compares the names; no file holds a number (ADR-0886) | A branch that removed a test fails without its field | Put the line that the tool prints in the task file. Never declare a removal that is not a decision |
| Register | `RegisterGateTests.cs`: at most 15 open entries. A passed due date makes **each** build red, in each lane. A risk lives 30 days, a question 90, a debt 180. One extension | A run longer than 30 days with an old risk | At most 10 entries, and section 2, "The register". Look at the dates at each start. A question for him is a "question" |
| Diagnostic codes | A new code is in `docs/diagnostics.md` in the same change. At most 1 reserved code | Red | Same commit |
| Time of the tests | A job "Gate" stops at 30 minutes for now (P0.534). One test longer than 5 minutes is stopped. `Design.Tests` needs about 20 minutes of processor time on 3 or 4 cores | 348 rows add tests | One row adds at most 5 s to the job on Linux, and a test above 3 s goes in `eng/quick-check/slow-tests.txt`. Longer cases run in the program `eng/long-cases/` (S7.0 makes it), on the PC, before the merge of the row and at each stop. The row commits its numbers, its time and the commit. Measure at each review. Above 12 minutes: a row makes the tests faster first |
| Pipeline | 7 jobs for each push to `main` or to a branch `ci/<name>`: Gate on 3 systems, Android app, emulator, comparison of the hash, write set. A push to another branch starts nothing. No merge waits for a run (ADR-0290). While one run goes on, only the newest push waits | 359 merges. A red run can hold several merges | Read the run of the newest commit. To find the merge with the fault, look at the job that is red, then at the merges since the last green run |
| No macOS runner | `rerun-lost-runner.yml` runs the lost job again, one time only | A second loss stays red | Make a new run with an empty commit: `git commit --allow-empty -m "New run of the pipeline"`, then push. Do not touch a task file: the judge refuses a commit that names a task that is Done before and after. At most three times, one hour apart. Then go on with the next row: the next merge starts a new run. No merge waits for the macOS job (ADR-0290). A stop of the owner needs it green |
| Reading the runs | The notes of earlier sessions say: no sign-in for `gh`, public address with 60 requests an hour. Not checked today | Four lanes read too often, and one look can need two requests | Each lane reads at most each 10 minutes |
| Hash of the probe | `docs/templates.md`, section 4: a changed probe needs the real phone | The phone is absent | Group H above. Before that, a hash inside a unit test, on the three systems of the pipeline |
| Lists of projects | Seven places know the project names. Some sheets name only four | A new project that no gate reads | Group P is the complete list |

**Speed that was measured.** On 18, 19 and 20 December the first-parent line of `main` got 22, 27 and 23 commits a day, with small tasks. The rows here are larger. So this file gives no date. The page of machines stop 1 gives the real effort of each block.

---

## 7. The big stops

Three for the boxes [HIS] and four for the machines [AGENT]. Milestones 11, 12 and 15 have a proof row and no stop of their own. They are shown at the next stop.

| Stop | Row | Place in the play | What he does | If he is absent |
|---|---|---|---|---|
| Machines 1 | S3.12 | 45 | Finds why the carriage is late. Puts a motor on a joint of his own project | S4.1 to S4.3, S5, S6.0 to S6.7, S7.0 to S7.16 |
| Boxes 1 | B5.9 | 36 | Opens and closes the two boxes, on PC and phone | B6, B7, B9.0 to B9.5, B9.8, B10.3 to B10.5, B11, B17.0, B17.18, B15 |
| Machines 2 | S6.8 | 63 | Connects battery, card and motor. "Arrête quand le capteur touche" | S7.0 to S7.16, S8 |
| Boxes 2 | B8.2 | 53 | Opens and closes box 1 in the app, reads the verdict of the catch, notes what is missing. No print is asked | B9, B10.3 to B10.5, B11, B18, B17.0, B17.18, B15 |
| Machines 3 | S7.17 | 64 | Makes his robot walk on a normal floor and on a slippery floor | S8, S11, S9, S10 |
| Boxes 3 | B10.6 | 58 | Pulls his own box 2. No print is asked | B11, B18, B16, B17 up to B17.19, B15 |
| Machines 4 | S10.9 | 90 | Looks at the first board. He alone decides if he orders it | End of the run |

The column "If he is absent" is a summary. The needs of the rows decide, and `lane.js next` applies them.

**No print is asked of him** (his answer to Q78, 2026-12-24: he does not print if he does not need to). The calculation and the simulation give the verdict. If he prints on his own wish, B8.3 or B10.7 records the result.

**Read the rest of the plan again at each visit** (his answer to Q79, 2026-12-24). Before the message of the visit, a fresh agent reads the rows that are left against the code of that day. The lane whose stop is the last one of its group does this, one time for all lanes. It corrects the rows that are wrong, runs `check.js` and `render.js`, and writes in the ledger what changed and the count of corrected rows. It asks him only if his goal, his taste or his money is concerned.

**The mock-up is the model of the window** (Q80), **and `screens.md` wins** where the two disagree (`screens.md`, head).

**When a stop row is Done, and where his visit is written** (review of 2026-12-24). A stop row is Done when its page is merged: the score, the pictures, the questions. His trial is a second fact. The session that gets his answer runs `lane.js visit <stop> <date> <words>`. It writes `visits.json` in the folder of the locks: the stop, the date, his words. `lane.js next` holds each row that needs a stop row until `visits.json` names that stop; `check.js` plays almost the same rule (the column "If he is absent"): it also leaves out the stop rows themselves. The file `parked-rows.json` holds the rows that wait for his key or for a print of his own wish. A row that failed two times is in the folder of the locks, and `lane.js status` prints it. A restarted session reads this file first. The reading of Q79 is a task with a repair number; it takes the lock `plan` for `docs/design/lane/` and `docs/design/order.md`.

**4 visits, not seven.** In the play the stops come in groups: boxes 1 and machines 1 within 9 steps; boxes 2 and machines 2 within 10 steps; boxes 3 and machines 3 within 6 steps; machines 4 alone. So: a lane that reaches its stop writes its page and continues. Send one message for the stops of a group when the last one is at most 10 steps away in this play. If not, send it now.

**Without any visit,** 239 of the 347 rows can still be done: 138 for the boxes and 101 for the calculation. B16, B18, B19 and S11, S9 and S10 without their answers rows, and most of B17 wait for a visit, because their rows start after a stop.

**Three rows wait for his signing key** (the name is decided: Demyr, Q75 A)**:** B16.5, B16.8 and B16.11. No other row waits for them. Only the runs of B16.18 from outside wait for the tunnel that he installs. They do not hold the row, and no row needs it. He makes the key at boxes stop 2 at the latest: he types its password himself, keeps a copy outside the PC, and never puts it in the chat or in the repository.

**Before each stop:** freeze a commit of `main` whose complete run on GitHub is green in each job. The owner tries this commit only (ADR-0290). A fresh agent writes a second set of faults that no programmer read. Score: each fault has the right word, place and number. Zero "bon" on a fault. Zero good object refused. The old projects open. Both devices tried. If this stop is the last one of its group, the reading of the rows that are left (above) is done in its own task.

**The page of a stop:** score, one picture for each milestone on PC and phone, choices made without him (first those that say what is good or bad), new data in saved files, what is not verified, at most five questions. His list of what disturbs him goes before the next rows.

**After boxes stop 3** he can change the order of B11, B18, B16, B17, B19 and B15. Without an answer, the order of this file stays.

---

## 8. The packages

**Rules that are true for each row, so the tables do not repeat them:**
- "Done when" also means: for a calculation the planted error was seen, the merge rule of section 2 was kept, the review of step 12 is done when it asks for one, the ledger has its entry. A row with a window also gives one picture of each state on PC and phone size.
- A proof on three systems is a test that is in the change. The run of `main` after the merge gives this proof, and it does not hold the merge. If this run is red, the repair goes first (section 2, step 3). A level opens at the first complete green run of `main`. A row that needs the other systems before its merge, for example B9.1 with its native library, uses a branch `ci/<name>`.
- "If it fails, keep" is used after the two failures of section 2. A smaller result that is merged makes the row Done. "-" means: park the row, and nothing smaller is useful.
- From B16.14: a row that adds a command, a query or a route adds its line to `Design.Api.Http/Mcp/ToolAccess.cs`. The start value is "closed to the assistant from outside".
- A row that opens a limit changes its line in `docs/limits.md` first (section 3, line "Limits").
- "Needs" gives technical needs only. The order of the table is the order of the lane.
- Case numbers belong to the sheet of the block.
- `screens.md` 6.4 lists faults that the new window must not have. A row that this table names has a test for each of its faults.
- "One ADR" = one decision text with its test.

### 8.1 Preparations

P0.270 is done: its line stays, because other rows name it. The first lane does P0.271, P0.272, P0.282, P0.284, P0.285, P0.286, P0.280, P0.274, P0.287, P0.288. The second lane does P0.273, P0.275, P0.276, P0.283, then P0.277, P0.289, P0.278, and P0.279 after B2.15. **P0.286 changes names in each file: it runs alone.** The tool and the play hold this rule for each row, also for a row with no letter: when the needs of P0.286 are Done, no other row starts before it is Done. The second lane merges its open branch first, then waits or writes answers outside the repository. A branch that is not merged holds P0.286 too. Reason for this order: the old documents leave before the names change, and the names change before new files come. So nothing is done two times. Rows P0.273, P0.275, P0.276 and P0.283 touch no shared group, so they can run beside each row of the first lane except P0.286.

#### P0, first lane. Preparations, first lane

Plan: preparation. Sheet: `annex.md`, section 3, or the file that the row names. Next stop: boxes stop 1.
Stop condition: An old number that no longer resolves, or an old project that changes: do not merge.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| P0.270 | DONE before the go: v0.623, TASK-0638, ADR-0288, register entry R-0105. The new charter is in `main` | W0a; `charte/ajouts.md` | - | [R] `docs/CHARTER.md`, page of limits, table of the old numbers, `ObjectiveReferenceGateTests.cs`, `SupportedPlatformsGateTests.cs` | Done. Read `docs/CHARTER.md` and `docs/limits.md` from `main` | - |
| P0.271 | W0b. Rules and gates of the run (section 6), with the texts on the decisions that another agent accepts, and the tool of the lanes | W0b; this file, sections 2, 4, 5, 6 | P0.270 | [R] `docs/templates.md`, `docs/adr/README.md`, `CLAUDE.md`, `CodebaseReviewGateTests.cs`, `eng/lane/lane.js` and `eng/lane/restart.js` (new, Node.js; `restart.js` was what the scheduled task ran; P0.291 replaced it with `lane.js due`), `docs/design/lane/done.json` (new: the rows that are Done, never cleaned), `docs/register.md`, `docs/design/lane/` and `docs/design/order.md` (new), `docs/fr/choix-faits-sans-toi.md` (new), `docs/INDEX.md`, one ADR (amends 0288 item 10) | One planted fault makes each changed gate fail. `B1.1` counts as a milestone, `B1.0` does not. Two sessions take the same lane: the old one fails at `lane.js mine`. The scheduled task starts no session for lane S while `waiting-S.json` exists, and still starts lane B. `lane.js next B` prints the next free row. `CLAUDE.md` says: "An entry of the ledger is permanent, with two exceptions that the owner gave on 2026-12-24: the rename of P0.286 changes old names in old entries, and a cleaning row removes old entries. Git keeps each one." `lane.js next` holds a row that needs a stop row until `visits.json` names that stop (section 7). In `docs/design/` no private path of the PC and no name of the owner. `CLAUDE.md` no longer forbids the code: it gives the date of the go and the file of the order. The ledger entry of this row names the red run 51476469510, attempts 1 and 2: GitHub gave no macOS runner | Nothing. No row B or S starts without it |
| P0.272 | W0c. Plan, sheets and frozen mock-up in the repository | W0c; this file | P0.271 | [RX] `docs/design/`, `docs/roadmap.md`, `docs/INDEX.md`, and the files that R-0105 names. In `docs/design/` no private path of the PC and no name of the owner | A fresh agent that reads only the repository names the next row of each lane and its stop rule. R-0105 is closed: after its date, 2027-06-21, each build is red | The files, with no change of the old rows |
| P0.282 | The judges: pins, download, check of the checksum. MuJoCo and CalculiX are installed here. KiCad has only its pin and its checked file here: S9.15 installs it | `faits-a-confirmer` 1 | P0.271, P0.272 | [R] `eng/judges/judges.json`, `get.js`, `check.js` (new), `eng/judges/cases/` (new), `docs/INDEX.md`, one ADR (amends 0207 item 8) | JUD-1 to JUD-5 with small test files. Then MuJoCo and CalculiX print their pinned version. KiCad is not started here and holds no other row | The programs that work. The others use `faits-a-confirmer` 1.7 |
| P0.284 | NEW [HIS, 2026-12-24]. A gate that finds what nobody uses: code that no program names, code that only a test names, a document with no row in `docs/INDEX.md` | this file, section 5.1 | P0.271 | [R] `Design.Tests/Governance/UnusedGateTests.cs` (new), a list of the known cases that can only become shorter, `docs/templates.md` section 5, `CLAUDE.md`, `Client.Core/Abstractions/IResourceCatalog.cs` and `Client.Core/Services/ResourceCatalog.cs` (they leave) | A planted method with no caller, a planted method that only a test calls and a planted document with no row each fail. A name that is added to the list of the known cases fails, except in the form "used by row X": this form is permitted while row X is not Done, and fails when it is Done. A planted entry with a Done row fails. The known cases with no caller at all are gone. A quick text search of 2026-12-24 gave 11 with no caller and 88 that only tests name: it is a start, not a proof | The gate for the documents, and the list written by the agent at each review |
| P0.285 | NEW [HIS, 2026-12-24]. The old documents leave the repository | this file, section 5.1; page « Documentation » | P0.272, P0.284 | [R] `docs/reviews/` (the last one stays), `docs/proposals/`, `docs/archive/`, `docs/history-map-2026-11-26.txt`, `tasks/` (each Done task older than the last review; `CodebaseReviewGateTests` needs the others), the old entries of `docs/CURRENT-STATE.md`, the closed entries of `docs/register.md` (its head first gets the highest used number of each block), the Done rows of `docs/roadmap.md`, `docs/fr/ou-on-en-est.md`, `docs/INDEX.md`, `docs/templates.md` (section 6 item 5 receives the method of `2026-09-25-rules-review.md` section 1), `CLAUDE.md`, `CodebaseReviewGateTests.cs`, `AdrGateTests.cs` and `docs/adr/archive/` (a decision that leaves is deleted, not archived: its index row goes and the amendment fields of the other records are corrected), `ShippedGateTests.cs`, `TaskGovernanceGateTests.cs`, `DocumentPathGateTests.cs` and each gate that reads these folders, one ADR | First a list. It reads only the last review, the open entries of the register, and the proposals and tasks that an open row names: not all the old texts. Each open remark goes to `ou-on-en-est.md` or gets a row. `docs/INDEX.md` gives the last commit that holds the old files, and a fresh agent finds one old task and one old review with it. Each gate still fails on its planted fault. `eng/write-set-check` judges a new commit, and a commit of before. `ou-on-en-est.md` describes the stage with no printer, no material name and no print that the owner must make (Q78), and it does not say that the mock-up waits for a trial (Q80). `done.json` keeps each Done row. The field `previous` of the review that stays names no file that left. The entry of the last review, each later entry and the task files that these entries name stay, because the review gate reads them. If not, do a review first. The name of the owner stays only in `LICENSE` and `.github/CODEOWNERS`: the old ledger entry, the closed register entry and the two old task files that hold it leave | The folders whose gates pass. The others get a date in the register |
| P0.286 | NEW [HIS, 2026-12-24: names that say what is done]. The projects and the classes with an unclear name get their new name, one time, before the new functions | `registry.md` 2.1 | P0.273, P0.285 | [DPHGJUVXTR] `eng/rename/rename.js` (new; it leaves in the last commit, and the task file names it under `modify`, not `create`), `tasks/` (the `create` list of each present Done task gets the new paths: `WriteSetGateTests` reads it), `THIRD-PARTY-NOTICES.md`, `nuget.config`, `Directory.Build.targets`, `NativePackageGateTests.cs`, `docs/fr/charte.md` (the sentence on the old name of the code leaves; the go names it), each project that the accepted list names, `DependencyDirectionGateTests.cs` and each gate with a project name, `.github/`, `eng/`, `scripts/`, the paths in `docs/adr/`, `docs/design/`, `docs/roadmap.md`, `docs/diagnostics.md`, `docs/glossary.md`, `docs/limits.md`, `docs/register.md`, `docs/templates.md`, `docs/CURRENT-STATE.md`, `README.md`, `CLAUDE.md`, one ADR | The row is alone: each other branch is merged first, and no other row runs. The script changes only names of projects, namespaces, types and paths. Several merges, one task, `Active` between them, one ledger entry at the last one. Merge 1: the judge, `eng/repo-gates` and the gates know both names; the two native pins get the new package names and a new version. Wait for the two runs on `main` (only a run on `main` publishes a package, and a version is used one time). Merge 2: the rename, with the two new packages. Merge 3: the old names leave the judge and the gates. The namespaces `ThreeDEngine.*` follow their project (`Client.*`; `ThreeDEngine.Desktop` in `3DEngine.App/` becomes `Client.App`). The bare word `3DEngine` changes only where it names the project file or its folder. It changes no text string that a file of a person, an exported file or the phone script reads. The strings that change are: the two settings keys (a test reads an old settings file with the old key), the program names in the help text and in messages, the names in the gates. Each filter on a project name in a gate is in the search, also the filters on `3DEngine.` (`DependencyDirectionGateTests.cs`, test `Only_A_Host_That_Draws_References_The_Vulkan_Layer`): a filter with a stale name passes silently. Never changed, beside `registry.md` 2.1: the folder `<documents>/3DEngine`, the list of recent projects, the text in SVG and URDF files, the activity name of the phone, the text "3DEngine project (.3de)", the variables `ENGINE_*`. The data folders `3DEngine/assets`, the unsaved projects, the projects of the phone and the text in STL, STEP and PDF files keep their name. The name of the fonts changes in the same commit in the line `LogicalName` of `3DEngine.App.csproj` and in the line of the window that loads them, and the window shows its text. An old project with a photo and one with an STL open with them. Each old project opens with the same drawing and the same bytes. The hash does not change. The counts of the tests change only by the new test of names. A search in the code, the project files, `.github/`, `eng/`, `scripts/` and the documents of this row finds no old name of a project or a type. The ledger is in the search [HIS]. The permitted places of `registry.md` 2.1 are outside it. Each gate of trap 1 there fails on its planted fault after the rename. The PC and the phone start. A type with a planted name `BodyHelper` fails a test | The projects only. The classes change when a row touches their file |
| P0.280 | NEW. Project `Design.Values`: LowHigh, Units, DecimalText, Verdict, and one test of the names of the register | `registry.md` 2 and 14 | P0.272, P0.286 | [PR] `Design.Values/` (new project), `CLAUDE.md` (section "Authority diagram", the paragraph on the owned kernel of identity; section "Method", the sentence "The computer of the owner has no Python", which is false: scripts stay in Node.js), one ADR (amends 0058 item 1, with its sentence that starts with "Later", and 0288 item 6: the module of our own calculation references `Design.Values`), `Design.Tests/Governance/RegistryNamesGateTests.cs` (new: it reads names as text and uses no type of the engine), its row in `docs/templates.md` section 5 | `Math.Sin` in the project fails a test. A command that is not in the register fails a test | Nothing. B1.1 and S1.1 wait for it |
| P0.274 | W2. Each step records the version of the app | W2 | P0.271, P0.273, P0.286 | [D] `Design.Core/Persistence/EntryCodec.cs` (it writes the step; `DocumentFile.cs` only reads), `Design.Core/CommandBus.cs`, `Design.Core/DocumentSession.cs`, `Design.Core/Hosting/DesignHosting.cs`, the hosts of PC, phone and command line, `Directory.Build.targets` (it writes the ledger version, the commit and the mark into the build; it is a gate file, so name it exactly in `writes`), one ADR | An old file opens with no byte changed. The v0.622 build opens a new file. The hash does not change | Stop. B1.1 waits for it |
| P0.287 | NEW. One general way to record a kind of data: one description for each kind, read by the command bus, the history, the file, the fork and the differences | review of 2026-12-24, B1; `registry.md` 4 | P0.274, P0.273 | [D] The files of group D, `Design.Contracts/Handlers/ICommandHandler.cs` (one general list of changed records takes the place of one property for each kind), `Design.Core/HistoryKinds/` (new), one ADR | The 11 kinds of today use it. `CommandBus.cs` names no kind. A kind that exists only in a test is added with one file and one line in a list, then undo, redo, save, open, fork and preview work. One kind left out of the list fails a test. Each old project gives the same drawing, bytes and hash. The time of a command does not grow by more than 5 % | Stop after two failures and keep the present form: B1.1 can start, P0.288 then runs on the present form, and the reason goes on the page |
| P0.288 | NEW. One place for each step that makes a shape: its shape, its rebuild, its line in the list, its volume and its planes | review of 2026-12-24, B2 | P0.287 | [G] `Design.Core/Features/`, `Design.Core/Queries/CutMass.cs`, `Design.Core/Sketch/DatumResolver.cs`, each other place that asks for the type of a step, one ADR | A test fails when a file outside the place asks for the type of a step. A planted new step with one missing part does not compile, or fails a test that names the part. Each old project gives the same drawing and hash | The steps that pass. The register names the others, and B3.1 waits for its own places only |

#### P0, second lane. Preparations, second lane

Plan: preparation. Sheet: `annex.md`, section 3, or the file that the row names. Next stop: boxes stop 1.
Stop condition: An old project already fails at v0.622: store "known failure", tell him, repair it before B1.1.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| P0.273 | W1. Old projects open at each test | W1 | - | `Design.Tests/Persistence/`, stored references, one setting for his folder (`ENGINE_OLD_PROJECTS`) | A removed command handler makes the test fail with file and step | Generated files only |
| P0.275 | W3. A fresh agent plants at least ten faults in the print checks. It also runs the good objects of `objects.md` 3, 4 and 5 | W3 | P0.273 | `Design.Tests/Queries/` | Each fault that passes is a test "known false pass". Each good object that is refused is a test "known false refusal". One fault for each fixed limit of a calculation (poses, sweep, contact, triangles, exact cuts): above the limit the answer is "pas vérifié" with the limit named, never "bon" | - |
| P0.276 | W4. Double-click start | W4 | - | `Client.Desktop/Client.Desktop.csproj`, a publish script in `eng/` | It starts with no `dotnet` on the path. No 32-bit file. The row downloads nothing: the NuGet folder of the PC holds the runtime packs `microsoft.netcore.app.runtime.win-x64` and `microsoft.aspnetcore.app.runtime.win-x64`, version 10.0.11. If the publish asks for another pack, stop this row and ask | The present start |
| P0.283 | NEW. Find why the start on the emulator failed one time: « after the picker: the engine drew no frame in 60 seconds ». Run 51438539407, attempt 1. That commit changed no program | `docs/CURRENT-STATE.md`, entry v0.624; `eng/android/smoke-emulator.sh`, step "the picker" | - | `eng/android/picker-loop.sh` (new, on the pattern of `relaunch-loop.sh`), `smoke-emulator.sh`, `Client.Android/PhoneHost.cs`, `Client.App/PhoneLifecycle.cs` | First the logs of the failed run, if the owner downloaded them (section 3, "First hour") or if they still exist. Without them, the row goes on with its 20 starts. Then the start, the picker and Back are repeated at least 20 times on the emulator of the pipeline (the PC has no emulator, and its installation is not in the go message; `smoke-emulator.sh` calls `picker-loop.sh` on the branch, inside the 40 minutes of the job, and the last commit of the branch takes this call away; if 20 starts do not fit, use two runs), and the ledger gives the count of failures. Done with a fix and the same 20 starts green, or with a reason that lines of the log prove. A longer wait alone is no fix | The log lines that the next failure needs, in `smoke-emulator.sh`: the activity in front, the start, stop and surface lines of SDL after the step, the last step of the session. And one risk in the register |
| P0.277 | W5a. Texts out of the code: mechanism and one screen | W5 | P0.271, P0.286 | [U] `Client.App/Ui/`, language file, font atlas | A literal text in a drawing call makes a test fail. The present screens that milestone 2 replaces are not translated: their texts go with them | - |
| P0.289 | NEW [HIS, 2026-12-24]. The frame of the new window: separate pieces, each with its own class, its own state and its own test. The old window draws only what is not replaced yet | this file, section 5.1; `screens.md` 2 | P0.277 | [UR] `Client.App/Window/WindowFrame.cs` and `Window/` (new), `Ui/WindowUi.cs`, `SessionScreen.cs`, `Ui/PanelAction.cs` (it becomes `Window/WindowAction.cs`), `WindowDispatch.cs`, `AcceptHold.cs`, `FaceArm.cs`, `Design.Tests/Governance/UiLibraryGateTests.cs` (it permits `Window/` also), `Design.Tests/Governance/WindowPiecesGateTests.cs` (new, with its row in `docs/templates.md` section 5), one ADR (amends 0027) | One small piece is replaced to prove it, and its old code is gone. No file `WindowUi*` can become longer, and a new method in it fails a test. One line that only calls a piece of `Window/` is permitted if the file does not grow. The drawing library used in a planted file outside `Ui/` and `Window/` fails. A piece that reads the state of another piece fails a test. PC and phone, the same pictures as before for the rest | - |
| P0.278 | W5b. The texts outside the screens that milestone 2 replaces: messages, reasons, steps, files, start errors, phone | W5 | P0.289 | [U] `Client.App/` outside `Ui/`, language file | No text is cut at PC and phone size. A new piece of `Window/` with a literal text fails the test of P0.277 | The rest in a list with its row |
| P0.279 | W5c. English, one time, on the new window | W5 | P0.278, B2.15 | [U] English language file | A missing key makes a test fail | French only |

### 8.2 Lane of the boxes

#### B1. A right verdict

Plan: milestone 1. Sheet: `annex.md`, sections 4 and 5. Next stop: boxes stop 1.
Stop condition: One planted fault gets "bon": do not merge.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B1.0 | Answers: the 10 lids, hole and shaft, STL, tilted, lost face, the V hollow and the triangular hole of B1.2. The table of ranges is read in the standard (`faits-a-confirmer` 2) | 4 and 5; `faits-a-confirmer` 2 | P0.272, P0.275 | `Design.Tests/Fits/Cases/` (new) | A second agent calculates each number again. He opens the public copy of the standard and reads 20 cells that he chooses | A cell that he does not find again answers "pas vérifié" |
| B1.1 | M1a. Record of the function and its commands | 4, Data; `faits-a-confirmer` 2.5 | B1.0, P0.274, P0.280, P0.287 | [D] `Design.Values/FitTable.cs` (new), new record in `Design.Contracts`, `Design.Core/Commands/`, `GetFits` and its handler in `Design.Core/Queries/`, one ADR | Undo, redo, save, open. The old projects give the same drawing. FIT-101, 102, 103, 105, 107. This row proves FIT-105 and FIT-107 on `FitTable` and `Verdict` only: the query that gives a verdict, `CheckFits`, comes at B1.2. FIT-105 has a size of 300 mm: H11/c11 has values, and each other class answers "pas vérifié" | Gaps with no saved function. Ranges up to 250 mm, larger sizes "pas vérifié" |
| B1.2 | M1b. Gap of flat faces, two taps and four faces. Two faces make a wall only when their normals are at least 120 degrees apart, or when they are at their nearest place (`registry.md` 6) | 4, Cases | B1.1 | New query `CheckFits`, `CheckPrintMeasuresQueryHandler.cs`, one ADR (amends 0250 item 3, 0252 item 4). The query `CheckPrintMeasures` and its files get the general name `CheckWallsAndGaps` (it also serves wood and metal): no saved project holds the name of a query | The 10 lids to 0.01 mm. The old skip makes the resting lid fail. The shape of the good lid (`objects.md` 3.2) gives a thinnest wall of 1.6 mm. The walls of 0.4, 1.586 and 1.269 mm are still found. A block of 40 x 5 x 20 with a V hollow of 50 degrees that leaves 0.3 mm gives 0.3. A triangular hole of 60 degrees at 0.3 mm from the outside gives 0.3. The good lid, the good box and a pin of 3 mm answer with no work limit and with `complete` = true. The V hollow with a groove across it gives 0.3 | Nothing. This package is the milestone |
| B1.3 | M1c. Hole and shaft, true radius | 4 and 5 | B1.2 | Query of B1.2 | Radius 15 mm: the facet error of 0.018 mm is not in the answer | Flat faces only, round = "pas vérifié" |
| B1.4 | M1d. Near parts with no function, groups, "Poser" for all | 4; `faits-a-confirmer` 2.4 | B1.2 | Query of B1.2, `CheckInterferenceQueryHandler.cs`, one ADR (amends 0253 item 2) | A touch with no function is "pas vérifié", also in a joint or a group. FIT-104: the distance above 250 mm | One line for each pair |
| B1.5 | M1e. Remove each "known false pass" and each "known false refusal" of W3 | 4; W3 | B1.4, P0.275 | `CheckWallsAndGapsQueryHandler.cs`, `CheckInterferenceQueryHandler.cs`, `CheckScrewsQueryHandler.cs`, `CheckToolAccessQueryHandler.cs`, `CheckAssemblyOrderQueryHandler.cs`, one ADR (amends 0252 item 3) | Zero mark "known false pass" is left. A mark "known false refusal" is left only with the number of the row that removes it (B5.1, B5.5, B5.8 or B5.11). A body with no pair of opposite faces answers "pas vérifié", not "bon" | The check answers "pas vérifié" for this shape |
| B1.6 | M1f. Window: "Fonction" on the ring, three counts. They are the first pieces of the new frame, shown inside the present window, not the movable card | 4, Window | B1.3, B1.4, B1.5, P0.277, P0.289 | [U] `Window/CheckList.cs`, `Window/FunctionTool.cs` (new), one line in the present ring that calls the new piece (the file does not grow: P0.289), language file | Touch, mouse and agent give the same command | Agent and command line only |
| B1.7 | M1g. Pictures and phone, end of milestone 1 | 4, Done when | B1.6 | [T] `Client.App.Tests`, `Design.Tests/Scenarios` | Good lid, rubbing lid and pair with no function on both sizes | "Pas essayé sur le téléphone" |

#### B2. Common blocks of the two lanes, then everything in the window

Plan: milestone 2. Sheet: `annex.md`, section 6. Next stop: boxes stop 1.
Stop condition: No tool is drawn empty. No layout is invented: the place of each tool is in `screens.md` 2.2.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B2.0 | Answers: list of units, five bad sheets, wall of 1.0 mm for 1.2 mm | 6; section 10 here | P0.272 | `Design.Tests/Data/Cases/` (new) | A second agent checks them | - |
| B2.1 | COMMON. One value with low, high, unit, state and source. One store of sheets (hash and text). All unit kinds in one time. The record `MakingRecord` with MaterialId and Filling (`full`, or a percent), `SetBodyMaterial`, `GetMaking` | linked parts 6; making 7.3; electronics 2; strength A8; `registry.md` 3.1 | B2.0, B1.1 | [D] `FieldSchema.cs`, new records in `Design.Contracts`, `DocumentFile.cs`, `DocumentFork.cs`, `PreviewDifferences.cs`, `PreviewContent.cs`, `Design.Values/Library/` (new), `SchemaEndpointGateTests.cs`, one ADR (amends 0060, 0287) | A missing value stays missing. A newer sheet does not change an old project. Each unit comes back exact. A filling of 15 % and one of 25 % come back as typed (DAT-111) | Units alone. Each sheet then waits |
| B2.2 | COMMON. Store of results beside the project, key, "périmé". The one calculation runner, with POST, GET and DELETE /runs | linked parts 6 and M14; strength A8 | B2.1 | [X] `Design.Core/Persistence/` (new file), `ProjectFiles.cs`, `PhoneFiles.cs`, `Design.Core/Analysis/CalculationRunner.cs` (new) | A cut in the middle of a write leaves the old file. A new name does not give "périmé", a new size does | Results in the session only |
| B2.3 | COMMON. The card that moves and docks right or at the bottom | annex Q69; `screens.md` 5 | P0.277, P0.289 | [U] `Window/AnswerCard.cs` (new), one setting on the device | Pictures at 1440 x 900, 384 x 823, on its side, 360 x 640. The place stays after a restart. The card never hides the part | Docked at the bottom only |
| B2.4 | List of all the checks (it becomes the list of Vérifier), marks on the part, wall requirement with measure and source | 6, part A | B1.7, B2.1, B2.3 | [DUV] `Window/CheckList.cs`, `SceneRenderer.cs`, requirement record, one ADR | The wall of 1.0 mm is shown within 0.01 mm of the point of the check | Marks for walls and gaps only |
| B2.7 | The five spaces, the bar of eight slots (five on the phone), "Plus", Back of Android | 6, part B; `screens.md` 2.1, 2.2, 2.4 (« Fiche de la pièce »), 4.6 | B2.4 | [U] `Window/SpaceBar.cs`, `Window/TopBar.cs`, `Window/PartsList.cs`, `Window/ViewControls.cs` (new), `SdlInput.cs` | The change of space runs as a window test on both sizes | The pieces that pass. The old part of the others stays until its row passes. Never a switch between two windows |
| B2.8 | Ring, gestures and keys. A long press opens the ring and no longer hides a part | `screens.md` 3.1 to 3.3 | B2.7 | [U] `Window/ToolRing.cs`, `Window/JointControls.cs`, `Window/PlaceControls.cs` (new), `InputSamples.cs`, one ADR (amends 0026 item 3, 0029 item 4, 0138, 0166 item 3, 0241) | A test fails when one tool has two directions. Collision (`screens.md` 2.2): the app warns and does not block; the switch « Arrêter au contact » is off at the start and stops a drag at the first contact; « C'est voulu » on the answer keeps a contact that the person wants, as one undo step. A hidden part leaves a sign: « 1 pièce cachée, Tout montrer », and each line of « Pièces » has an eye that hides or shows its part (`screens.md` 2.2, « Pièces cachées »). At the second use of a tool from the bar that is also on the ring, the notice « Plus vite : … » shows one time, and « Outils » in « Réglages » has « Barre et anneau » and « Anneau seul » (`screens.md` 3.1). The long press is 280 ms (`screens.md` 3.1) | The present ring, with "Cacher" on it |
| B2.5 | Réunir (union, cut, common part) and Trou in the window | 6, part A | B2.8 | [U] `BodyActions.cs`, `Window/ToolRing.cs` | Touch, mouse and agent give the same command list | The agent keeps the tool |
| B2.6 | Plain pattern in the window, one STL for each part | 6, part A | B2.5 | [UX] `BodyActions.cs`, `ProjectFiles.cs`, `PhoneFiles.cs` | One file for each printed part, on PC and phone | One STL for the project, as today |
| B2.9 | "Bilan" under the name, and the field on the phone. It runs tools and values alone | `screens.md` 2.4, C46, C49 | B2.8 | [U] New piece in `Window/`, `Window/CommandField.cs` (new) | "Bon" only when each check of the list ran and gave "bon". « socle plus large » and « de 100 à 140 mm » work with no assistant connected. Such a clear order, typed by the person alone, runs at once, and one undo takes it back; an order of an assistant runs at once only when B16.2 permits direct changes for the session, and is a « Proposition » if not (`screens.md` 2.4, « Ordre clair »). The field gives the three places of the answer card with the keyboard (ADR-0601) | Bilan only |
| B2.10 | Start sheet with Rectangle and Cercle in one gesture | 6, part B; `screens.md` 2.3, C55 | B2.9 | [UT] `Window/StartSheet.cs` (new), `Design.Tests/Scenarios`, `Client.App.Tests` | Task 1 with a second box, and the file output of task 5. The three ideas are examples that open and work with no assistant, and an example is absent until its functions exist. « Ouvrir un fichier » is under the objects (`screens.md` 4.6, rule 7) | The present start page |
| B2.12 | NEW. The sizes on the part and the sketch, in the new window | `screens.md` 2.2, 2.3; section 5.1 here | B2.10 | [U] `Window/SizeLabels.cs`, `Window/SketchControls.cs` (new), `Design.Tests/Scenarios` | Each size of today can still be read and changed, on PC and phone, with the same command list. With a sketch in hand the bar has the tools of `screens.md` 2.2 on PC and phone. « Percer » makes a hole of a circle that is drawn on a part, and one undo gives the circle back | The sizes first, then the sketch in a second change if one session is too short. B2.11 needs the sketch |
| B2.11 | A sketch that sticks to the part. An outline drawn on a face takes the outside edges, the inside edges and the middle at 12 points, and it follows them. No constraint to write | `screens.md` 2.2, « Un contour se colle » | B2.12 | [U] `Window/SketchControls.cs`, `UiInputRouter.cs`, `Design.Tests/Scenarios`. No new command: it writes the edge references of ADR-0052 and the constraints of today | Box 104 x 64, wall 2: a rectangle drawn on the front wall in one gesture is 104 x 2. The box goes to 144: the rectangle is 144 x 2. A size typed by hand frees that side only. PC and phone, the same command list as by hand | Sticks at the end of the gesture, with one press on « Coller aux bords » |
| B2.13 | NEW. The proposal of the assistant and its preview, in the new window | `screens.md` 2.3, 2.4; section 5.1 here | B2.12 | [UV] `Window/ProposalPanel.cs`, `Window/ProposalView.cs` (new). The record `ProposalCard` moves from the old window to its own file | The person accepts, refuses and asks a change by touch and by mouse. Nothing blocks the work while a proposal waits. The four examples of R45 pass again | The part that passes, and the old part of the rest |
| B2.18 | NEW. The history, and the marks of joints and screws, in the new window | `screens.md` 2.3, 2.4; section 5.1 here | B2.13 | [UV] `Window/HistoryList.cs`, `Window/AssemblyMarks.cs` | Each step of an old project shows, and a touch on it does what it does today. The marks of joints, screws and constraints show and can be hidden, on PC and phone | The part that passes, and the old part of the rest |
| B2.14 | NEW. The page « Plan coté », the section and the images, in the new window | `screens.md` 2.3; section 5.1 here | B2.18 | [UV] `Window/DrawingPage.cs`, `Window/SectionControls.cs`, `Window/ImageControls.cs` (new) | The sheet, its files, the section and the images do what they do today, on PC and phone | The part that passes, and the old part of the rest |
| B2.15 | NEW [HIS, 2026-12-24]. The old window leaves. End of milestone 2 | section 5.1 here | B2.9, B2.11, B2.14 | [UT] `Client.App/Ui/WindowUi*.cs` (all leave), the constants of `WindowUi` that `ProposedValues.cs`, `SceneRenderer.cs`, `ProjectFiles.cs`, `SizeNote.cs`, `StepTexts.cs` and `DesktopHost.cs` read (each goes to the file that uses it), `SessionScreen.cs` and `WindowDispatch.cs` (they no longer hold the type), `UiLibraryGateTests.cs`, their tests in `Client.App.Tests`, their pictures, the decisions that govern only them, `docs/limits.md`, `docs/fr/ce-que-l-app-sait-faire.md`, `README.md`, `eng/test-floor.txt` | No file `WindowUi*` is left. The list of known cases of P0.284 names nothing in the window. Each function of the old window is in the new one, or his plan says that it leaves. Each command has a place in the window, or a line with the row that gives it, or it stays only for old projects. Proof B of `annex.md` section 6 passes: task 1 with a second box that is cut out, the change of space, and the files of task 5. A fresh agent opens an old project, on PC and phone size. The five tasks whole come at B6.8 | Each old file that is left has its row and its date in the register. Milestone 2 is not finished |
| B2.17 | NEW [HIS, 2026-12-24]. The frame X, Y, Z: three axes in the corner, an origin that he can put on a face, and the place of the thing in hand | `screens.md` 2.2, « Repère »; `mock-up/index.html`, search « le repère : trois axes » | B2.12 | [UV] `Window/FrameAxes.cs` (new), `SceneRenderer.cs`, `UiInputRouter.cs`, `Design.Tests/Scenarios`, language file. No new command: the origin is a choice of the view | On the box of the mock-up: top of the box X 0, Y 0, Z 36; with the origin on this top, the lid gives Z -2. A touch on Z looks from above, a second touch from below. A face that turns takes its origin with it. The axes never cover a size, at 1440 x 900, 384 x 823, on its side, 360 x 640. Saving with a moved origin changes no byte of the project | The three axes in the corner only |
| B2.16 | NEW. Change the size of a cone and of a ball, as for a box and a cylinder | review of 2026-12-24, C3; ADR-0245 | B2.12, P0.288 | [U] `SetConeSize` and `SetSphereSize` in `Design.Core/Commands/`, `HandlerCatalog.cs`, `Design.Core/Features/`, `Window/SizeLabels.cs`, one ADR (amends 0245) | The two sizes change, the later steps follow, undo and open. A size of zero is refused. By hand and by the assistant | Command line and agent |

#### B3. Rounds and chamfers

Plan: milestone 3. Sheet: `annex.md`, section 7. Next stop: boxes stop 1.
Stop condition: Corners fail two times: ship edges with no common corner and tell him. Never add a library.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B3.0 | Answers of milestone 3 | 7 | P0.272 | `Design.Tests/Rounds/Cases/` (new) | A second agent calculates 50, 57.942, 58.283 and 178,568.28 mm3 again | - |
| B3.1 | Chamfer of one edge | 7 | B3.0, P0.288 | New command, `Design.Core/Features/`, `Design.Kernel`, as in TASK-0558, one ADR for the step (a flat chamfer is already in the closed list of `docs/limits.md`) | 1 mm on 100 mm removes 50 mm3. Size change, undo, open | Stop. Milestone 3 has no smaller scope here |
| B3.2 | Round of one edge | 7 | B3.1 | As B3.1, `StepExport.cs`, `docs/limits.md`, one ADR (a round enters the list of operations) | 3 mm on 30 mm: 57.942 true, 58.283 with facets. STEP holds a true cylinder | Chamfer only |
| B3.3 | Corners with one radius, two edges and three edges | 7; Q74 A | B3.2 | As B3.1 | Box 100 x 60 x 30, radius 3, 12 edges: 178,568.28 mm3, facet value inside its error | Edges with no common corner |
| B3.5 | Change and remove a chamfer and a round, by command | 7 | B3.3 | `SetChamfer`, `SetRound` and `RemoveFeature` in `Design.Core/Commands/`, `HandlerCatalog.cs`, `Design.Core/Features/`, `docs/diagnostics.md`, one ADR | The cases of `Design.Tests/Rounds/Cases/edits.json` that a command can show (the file names them B3.4). A size change, a removal, undo, save and open. Each refusal gives its reason | - |
| B3.4 | Window, change and remove, end of milestone 3 | 7; `screens.md` C27 | B3.5, B2.8 | [UT] New piece in `Window/`, ring, language file | One tap rounds one edge only. A tap on another edge extends the step, a tap on a chosen edge takes it out, « Tout le tour » takes the outline (`screens.md` C27). Each refusal gives its reason | Command line and agent |

#### B4. Hollow a part

Plan: milestone 4. Sheet: `annex.md`, section 8. Next stop: boxes stop 1.
Stop condition: A size change makes the step impossible: keep the last good shape and write "pas vérifié".

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B4.0 | Answers of milestone 4 | 8 | P0.272 | `Design.Tests/Hollow/Cases/` (new) | A second agent finds 32,992 mm3 and 1.586 mm | - |
| B4.1 | Hollow a box and a cylinder | 8 | B4.0, B3.2 | New command, `Design.Core/Features/`, `Design.Kernel`, `docs/limits.md`, one ADR (a hollow enters the list of operations) | 104 x 64 x 32 outside and exactly 32,992 mm3 | Box only |
| B4.2 | Hollow a drawn contour, with its rounds | 8 | B4.1, B3.3 | As B4.1 | Inside radius = outside radius minus the wall. A sharp corner is said | Box and cylinder |
| B4.3 | Thinnest and thickest wall. Another agent than B4.1 | 8 | B4.0 | `CheckWallsAndGapsQueryHandler.cs`, the new query `GetWallRange` with its record in `Design.Contracts`, one ADR | The box with one wall of 2.3 mm is found | Thinnest wall only |
| B4.4 | Window, change and remove, end of milestone 4 | 8 | B4.2, B4.3, B2.8 | [UT] New piece in `Window/`, ring, language file; `SetHollow` in `Design.Core/Commands/`, `HandlerCatalog.cs`, `Design.Core/Features/`, one ADR | A rounded block becomes a box by touch, mouse and agent. The card of « Vider » has the three inside sizes as fields: 100, 60, 30 with a wall of 2 give 104 x 64 x 32 outside, with no sum to do by hand | Command line and agent |

#### B5. Close without screws, then BOXES STOP 1

Plan: milestone 5. Sheet: `annex.md`, section 9; `objects.md`; `resistance` part A. Next stop: boxes stop 1.
Stop condition: One "bon" on a planted fault, or one good object refused, fails the stop.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B5.0 | Answers, and the good files of box 1 and of the hinge box, with the first set of faults. All sizes, answers and faults from `objects.md`. The good files use the commands of today, `AddFit` and `SetBodyMaterial` | 9; `objects.md`; `faits-a-confirmer` 3.2 | B1.7, B2.1, S1.0 | `Design.Tests/Objects/Cases/` (new) | A second agent calculates each size and answer again. The program of the side arms is the second one of S1.0. The good file of box 1 says "Rempli à fond". Each good file runs through the five checks of today (gap, wall, screw, tool, order) and the travel. Each refusal of a good file is written with its number and with the row that removes it. DAT-106 to DAT-110. One fault with a thick bar filled at 10 % | - |
| B5.1 | 5a. The order check is fast enough for box 1, sharp and rounded, and for the hinge box. Measured on v0.624: 59,714,976 tests for the sharp box 1, limit 100,000 | 9, 5a | B5.0, B3.3 | [G] `ExactSweep.cs`, `CheckAssemblyOrderQueryHandler.cs`, `PrismPassage.cs`, one ADR (amends 0196 item 3, 0200 item 5, 0206 item 7, 0283 item 5) | The method of `annex.md` 9, 5a. The sharp box 1, the rounded box 1 and the hinge box with its 13 bodies end below the limit. 1-C and 2-F are refused with the right part. The old tests keep their answers. The table of the counts is in the ledger | Only the ROUNDED box answers "pas vérifié" in the order. The sharp box 1 and the hinge box must pass: if not, a higher limit for them, with a measured time of at most 5 s on the PC |
| B5.2 | 5b. The lid made from the box, and the slide | 9, General and Box 1 | B5.1, B4.1, B1.3 | [GJ] New family step, `Design.Core/Features/`, functions, joint, `CheckTravelQueryHandler.cs`, one ADR (the step uses only operations of `docs/limits.md`; amends 0239 item 2) | From 100 to 140 mm the gap stays 0.33 mm. A lid that stops at half is refused with the place. The first overlap between two samples is found to 0.001 mm by halving: 1-E gives 51.200 with a travel of 104.8 and with one of 110. The step gives the same volumes as the good files of B5.0, within 0.01 mm3 | Lid and box as two drawn parts |
| B5.3 | Window of 5b: choose the closing, open and close on the screen | 9; `screens.md` C14 | B5.2, B2.8 | [U] New piece in `Window/`, language file | Task of the mock-up for the lid, both sizes. « Couvercle » is in Dessiner too, at the place of « Vider », when the part in hand is hollow. The card has the fields of `screens.md` 2.2, « Card of the lid ». A second tap on the tool opens the card of the same lid with its values, and a change of kind keeps the name, the material and the holes. An impossible size says its range. The box grows after a typed size: the difference typed for the lid stays | Agent makes the lid |
| B5.4 | COMMON. Data sheet of the PLA: density, stiffness, strain limit, strength, friction, one row "full" and one row "25 % filling or more", each low and high with its source. "Il manque la matière" | `resistance` A8; making 7.3; `faits-a-confirmer` 3.2 A | B2.1, S1.0 | `Design.Values/Library/material/`. No new record: B2.1 made it | No material: "Il manque la matière". No silent default. DAT-105, DAT-111: the test of the library calculates each low side again. Strength and stiffness of one strain limit come from the same test | The full PLA only |
| B5.5 | S22. Shape of the catch in the lid step | `objects.md` 3.2 | B5.2, S1.3 | [G] Family step of B5.2, `CheckTravelQueryHandler.cs`, `CheckAssemblyOrderQueryHandler.cs`, one ADR (amends 0239 item 2, 0200 item 3) | Sizes of `objects.md` 3.2 within 0.01 mm. `CheckWallsAndGaps` gives 1.6 for the box with its two bumps and for the lid. Travel and order move the lid against the box without its bumps, then the overlap of lid and bumps is measured alone: only hook and bump, at most 1.125 mm. A bump at a place with no hook is refused, and K-B is refused | Lid with no catch, and the card says that it falls |
| B5.6 | S23. `CheckCatch`, saved question, result | `objects.md` 3.3 to 3.8; `resistance` A4 and A8 | B5.5, B5.4, B2.2, S1.3 | [D] `CheckCatchQuery.cs`, `Design.Contracts/Strength/StrengthCheckRecord.cs` (new), three commands, one ADR | The four words for box 1. The faults K-A to K-E. "Périmé" after a change. With no filling named the word is "ça dépend" | "Pas vérifié", with the reason |
| B5.7 | S24. Card of the catch, slider "Pencher la boîte" | `resistance` A9; `drawings/dessins.md` 4 | B5.6, B5.3, B2.3 | [UV] New piece in `Window/`, `SceneRenderer.cs`, language file | Pictures of the 9 states, also 360 x 640 | Card with no slider |
| B5.11 | 5d, first part. The travel of a hinge ends in seconds: a range of the turn is cut only where faces can meet | 9, "Travel of a hinge" | B5.0, B5.5 | [G] `Design.Core/Queries/TravelCells.cs` (new), `CheckTravelQueryHandler.cs`, one ADR (amends 0195 items 3 and 5, 0206 item 6, 0239 item 2) | The good hinge box is free from 0 to 110 degrees in at most 10 s on the PC, with its counts in the ledger. 2-C touches between 5.04 and 5.10 degrees. A pin of 8 mm completely inside a knuckle with no hole is a contact at the start. The old tests of the travel keep their words. A limit of 10 cells in a test gives "pas vérifié" with the range that is done | Positions at each degree, and the word "pas vérifié" for the travel. Then the hinge box leaves the stop |
| B5.8 | 5d, second part. Hinge with a bought pin | 9, Hinge box | B5.2, B5.11 | [GJ] Family step, as B5.2, `CheckAssemblyOrderQueryHandler.cs`, one ADR (amends 0200 item 3) | Free from 0 to 110 degrees. A pair with the function `press` and a tightening in its range does not stop a move along its axis: the check uses the pin at the size of the hole. It stops each other move. So the good hinge box is complete, and 2-F is refused with the name of the pin. The six faults of the sheet | Slide only. The hinge box leaves the stop |
| B5.12 | « Languette » in one tool: tap an edge of a wall or of an opening, and give thickness and height. The other part gets its groove, with the gap of the function | `screens.md` 2.2, « Languette » | B5.2, B2.11 | [GU] Family step as B5.2, with the commands of `registry.md` 5.1 (two steps in one group), `Window/ToolRing.cs`, new piece in `Window/`, language file, `docs/diagnostics.md` (the codes `TONGUE` of `registry.md` 9), one ADR (the step uses only operations of `docs/limits.md`) | First act: a second agent writes the volumes and the gap for one edge, three edges and the whole rim of box 1. No sketch is necessary. The size of the box changes: tongue and groove follow, and the gap stays. A wall that becomes too thin is refused with its place. One undo removes both | Tongue and groove on one straight edge |
| B5.13 | Lid that is put on: a plate, and a rim that goes into the opening. With « Tenu par un cran » or free | `screens.md` 2.2, « Card of the lid » | B5.3, B5.5, B5.6 | [GU] Family step as B5.2 (kind `rim` of `CutForLid`, with its field `gap?`), the card of B5.3, `CheckCatchQuery.cs` (read only), language file, one ADR (the step uses only operations of `docs/limits.md`) | First act: a second agent writes the volumes and the gap of the rim for box 1. An opening of 100 x 60: the range of « Entrer facilement » is 0.17 to 0.52, the drawn gap 0.35 is bon, and 0 is refusé. The room under the rim does not change. The lid comes off straight up. With a catch, the force is "pas vérifié" until B5.10, and the card says it | The slide and the hinge only. This kind is absent from the card |
| B5.9 | BOXES STOP 1. Frozen commit, second set by a fresh agent, score, page | 9, Big stop 1 | B5.7, B5.8, B5.12, B5.13, B4.4, B2.10, B2.15 | [TH] `Design.Tests/Scenarios`, `eng/scenario-run`, `CrossPlatformProbe.cs` | All faults found, zero good object refused, both devices, old projects open. If this stop is the last one of its group, the reading of section 7 is done and the ledger gives the count of corrected rows | Correct, then a new second set |
| B5.10 | 5e. Lid that holds only by a clip. After the stop, so it does not hold it | 9, 5e; `resistance` A5 | B5.6 | Family step, `Design.Mechanics/Bars/Catch.cs` (read only) | Opening and closing force with low and high. The clip 10 x 2.4 x 10 with undercut 2.0 is refused: it breaks | The clip is absent from the list of closings |

#### B6. Ribs, patterns, mirror

Plan: milestone 6. Sheet: `nervures-fabrication`, sections 6.1 to 6.8. Next stop: boxes stop 2.
Stop condition: Two failures, a fresh agent one time, then park. Fallback: raised rectangular ribs on one flat face.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B6.0 | Answers | M6-0 | P0.272 | `Design.Tests/Repeat/Cases/` (new) | A second agent calculates again | - |
| B6.1 | Function of the row | M6-1; 6.5 | B6.0 | `Design.Kernel/RepeatLayout.cs` (new) | Cases M6-1, 2, 4, 5, 7, 8 | - |
| B6.2 | `RepeatShape`, raised rib, speed | M6-2; 6.4 | B6.1 | New command, `FeatureList.cs`, `Regeneration.cs`, `KernelProjection.cs`, one ADR | Cases M6-3, 6, 16 to 19. Time for 22 and 60 ribs | Strips and sides built directly (6.8) |
| B6.3 | Change, remove, rebuild, undo | M6-3 | B6.2, B3.5 | As B6.2, `GetFeaturesQueryHandler.cs`, `docs/adr/0263-a-pattern-of-a-body.md` (a link only: its decision stays) | M6-2 after a size change, M6-21 | - |
| B6.4 | Card of the repeat | M6-4; 6.7 | B6.3, B2.3 | [U] `Window/RepeatTool.cs` (new) | Pictures of each state, both sizes | Command line and agent |
| B6.5 | Groove, hole, grid, copies left out | M6-5 | B6.4 | [U] As B6.2 and B6.4 | M6-9, M6-17, grid 13 x 4 with two copies left out | Raised rib only |
| B6.6 | Mirror | M6-6 | B6.3 | [D] `Design.Kernel` (Mirror), `MirrorBodyCommand.cs`, `CommandBus.cs`, `docs/limits.md` (one word: transform is also a mirror), one ADR | M6-10, 11, 12, 20 | No mirror tool |
| B6.7 | Outline and axis. It can wait | M6-7 | B6.6 | `RepeatLayout.cs`, card | M6-13, 14 | Skip it |
| B6.8 | End of milestone 6. The five tasks of the mock-up | M6-8 | B6.5, B6.6 | [T] `Design.Tests/Scenarios`, `eng/scenario-run` | Ten faults by a fresh agent, zero false "bon". 70 ribs | - |

#### B7. Ready to make

Plan: milestone 7. Sheet: `nervures-fabrication`, sections 7.1 to 7.12. Next stop: boxes stop 2.
Stop condition: Two failures, a fresh agent one time, then park. Fallback: two printing sheets, the second gap answer, the straight plate, one STL for each part.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B7.0 | Answers, with DAT-112 and DAT-116. Case M7-23 and the catch cases use `objects.md` 3.4 | M7-0 | P0.272 | `Design.Tests/Making/Cases/` (new) | The 117 widths are read in the standard. FIT-106. The row looks for the present edition of ISO 1173 (sizes of the bit and of its socket), before the code of B7.5. If it is not found, the sizes keep their mark « edition 1975 » (`faits-a-confirmer` 2) | - |
| B7.1 | `SetBodyProcess`, the fields ProcessId and Down of `MakingRecord`, sheets of the processes and of the other materials, with PETG Basic and PETG HF | M7-1; 7.3; `faits-a-confirmer` 3.2 E | B7.0, B5.4 | [D] `MakingRecord`, `Design.Values/Library/process/`, `SetBodyProcess`, one ADR | M7-27, first part: the process is still there after a hole, a union and a size change. An old file opens with no change. DAT-112 | PLA only |
| B7.2 | Gap with the making, `CheckMaking`, test of a surface in the air. The project `Design.Making` starts here | M7-2; 7.4; 7.7; other makings 3 | B7.1, B1.3 | [P] `Design.Making/` (new project), `CheckMakingQuery.cs`, one ADR | M7-1 to M7-7, the directions of M7-16, M7-20 with no process and no material, M7-30. The pin of the hinge box (function `press`) answers "pas vérifié", never "refusé", and the app writes its interval: -0.033 to 0.041 with IT11 (`objects.md` 5.2) | Drawing answer only |
| B7.3 | Layers, start face, catch, line of the lip of box 1 | M7-3; 7.5 | B7.2, B5.6 | `Design.Making/` | M7-8, 9, 23, 25, 28, the box of M7-20. DAT-116 | Catch of the making "pas vérifié" |
| B7.4 | Plate, position, walls | M7-4; 7.6, 7.7 | B7.2 | `Design.Making/`, one ADR (amends 0213 item 10 and 0250: the face on the plate, and the overhang as information) | M7-10, 11, 12, 21, 24. Rail of 440 refused, halves accepted | Straight plate |
| B7.5 | "Bloquer la rotation" and the bit handle | M7-5; 7.8 | B7.2 | [U] `Design.Making/`, the query of B1.2, card. No new field: `FitRecord` is sufficient (`registry.md` 4). If a field of `FitRecord` must change, take the lock D and write a decision | M7-22 | The function answers "pas vérifié" |
| B7.6 | Files. The one ZIP writer of the app starts here. A line of B7.4 or B7.5 that is missing says pas vérifié | M7-6; 7.9 | B7.2, B7.3, B2.6 | [X] `StlExport.cs`, `StepExport.cs`, `MakingSheetExport.cs` (new), `Cli.cs`, `ExportEndpoint.cs`, `ProjectFiles.cs`, `PhoneFiles.cs`, one ADR | M7-17, 18, 19, 21, 26. M7-27, second part, only if B6.6 is Done | One STL for each part and the text sheet |
| B7.7 | Page "Fabriquer" | M7-7; 7.11 | B7.3, B7.4, B7.5, B7.6 | [U] `Window/MakingPage.cs` (new) | Pictures of each state. File output task | - |
| B7.12 | NEW [HIS, 2026-12-24]. Light and shadow in the drawing: one sun with a soft shadow on the parts and on the floor, and one light of the sky | `screens.md` 2.2, « Caméra et lumière » | B7.7 | [V] `SceneRenderer.cs`, `GroundPipeline.cs`, new shadow pipeline in `Client.Vulkan/`, `Shaders/mesh.frag` with its .spv and `shaders.lock`, `Client.App.Tests`, one ADR | A block of 20 on the floor with the sun at 45 degrees gives a shadow of 20, within 2 pixels. No shadow line on a flat lit face. The marks good, refused, not checked keep their colour. The light of today stays for the working view: the pixel with no look stays (128, 151, 186). The time of a frame is measured on PC and phone; over 16 ms the shadow waits until the view stops | The shadow on the floor only |
| B7.13 | NEW [HIS, 2026-12-24]. Tool « Caméra et lumière »: views with a name, lens or no perspective, direction and force of the light | `screens.md` 2.2, « Caméra et lumière »; `registry.md` 4 and 5.1 | B7.12, B2.7, P0.287 | [DUV] `docs/limits.md` (first act: the line "Saved views" and the rule "A camera and a light never enter the design" get the words "Opened by the go of <date>": a view that he saves goes in, the camera in hand stays out), `docs/diagnostics.md` (codes `E-SAVEDVIEW-NOT-FOUND`, `E-SAVEDVIEW-ID-IN-USE`, `E-SAVEDVIEW-INVALID`), `Design.Contracts/View/SavedViewRecord.cs` (new), `AddSavedView`, `SetSavedView` and `RemoveSavedView` in `Design.Core/Commands/`, `HandlerCatalog.cs`, `GetSavedViews`, `Window/CameraAndLight.cs` (new), `SceneRenderer.cs`, `Client.Core/Models/Camera.cs`, language file, one ADR (amends 0009 and 0023 item 2: the camera in hand stays out of the project, a view that he saves goes in) | A saved view gives the same picture after save and open, on PC and phone. No check and no calculation reads a view. By hand and by the assistant. | Saved views with the light of today |
| B7.14 | NEW [HIS, 2026-12-24]. « Suivre cette pièce »: a saved view follows a part that moves. No row waits for it | `screens.md` 2.2, « Caméra et lumière » | B7.13, S3.9 | [UV] `Window/CameraAndLight.cs`, `SceneRenderer.cs`, `Design.Tests/Scenarios`, language file | While the carriage of the linear axis plays, it keeps its place on the screen within 2 pixels. A part that left: the view says it and stays in place. PC and phone | Views that do not move |
| B7.8 | Picture 1920 x 1080, from a saved view, with its light | M7-8 | B7.7, B7.13 | [XU] `Png.cs` moves to `Client.Core`, `OffscreenTarget.cs`, `Window/MakingPage.cs`, `ProjectFiles.cs`, `PhoneFiles.cs`, language file | The picture equals the saved view, with its light and its shadow, within the limit of the picture tests. No control on it. The button gives the file on PC and phone | A screenshot |
| B7.9 | Measuring piece. Never mandatory | M7-9; 7.10 | B7.6 | `Design.Making/`, page | M7-13, 14, 15 | Skip it |
| B7.10 | Surfaces in the air. Information, never a refusal | M7-10 | B7.4 | [V] `Design.Making/`, marks | The areas of M7-16 | Skip it |
| B7.11 | End of milestone 7. Three smallest margins of box 1 | M7-11 | B7.7, B7.8 | [T] `Design.Tests/Scenarios` | Ten faults by a fresh agent, zero false "bon" | - |

#### B8. Box 1, then BOXES STOP 2

Plan: milestone 8. Sheet: `annex.md`, section 11, line 8; `git show be2cb798:docs/design/plan.md`, « Si tu imprimes et que le montage rate, on sait quoi faire ». Next stop: boxes stop 2.
Stop condition: A line "refusé" or a fault not found: the stop is not shown.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B8.1 | The agent draws box 1 with window commands only. Each lack becomes a new row before the stop | 11, line 8 | B7.11, B6.8, B5.9 | `Design.Tests/Scenarios`, project file | Same command list on PC and phone. The project says "Rempli à fond" | - |
| B8.4 | NEW. Option « lèvre en biais à 45° » of the slide family. The app proposes it on the line « Affaissement de la lèvre ». Box 1 does not change | `nervures-fabrication` 7.5 | B8.1, B7.3, B7.7, B5.5, B5.6, B1.2 | Family step of B5.2 (field `lipRise?` of `CutForLid` and `SetLid`), `CheckCatchQuery.cs` (it takes the push off the low overlap before it calls the law; `Bars/Catch.cs` is read only), the gap query of B1.2, `Design.Making/`, `Window/MakingPage.cs`, language file, one ADR | On the sizes of box 1: nothing hangs by the rule of 7.7 (431.36 mm2 before). An own program finds the gap of 0.2262 along the normal, 0.33 in height. With layers of 0.08 the gap is 0.181 to 0.479 with IT9: bon, and 0.074 to 0.586 with IT11: ça dépend. The catch keeps its sizes. Its hold counts the push of the slope on the arms: 0.482 N, 2.59 times, bon when he prints full, with 14 g of sure contents. The line of the lip is absent, not "bon". M7-29 | The flat lip. Its line stays "pas vérifié". No other row needs this one |
| B8.2 | BOXES STOP 2. Prediction: three risky sizes, margins, order. Files ready, if he wishes to print. No print is asked | 11, line 8 | B8.1 | [TH] Page of the stop, `CrossPlatformProbe.cs` | Score of the objects: all faults found, zero good object refused. If this stop is the last one of its group, the reading of section 7 is done and the ledger gives the count of corrected rows | Correct, then a new second set |
| B8.3 | Result of a print of box 1 against the prediction. ONLY if he prints on his own wish. The agent never asks for it, and no row waits for it | `git show be2cb798:docs/design/plan.md`, « Si tu imprimes et que le montage rate, on sait quoi faire » | B8.2 | Ledger, sheet of box 1. If he says that the stage is finished: `docs/fr/ou-on-en-est.md`, not the charter | The page says "premier coup réussi" or "manqué", with the cause or "inconnue" | Rows B9 continue |

#### B9. Pull the shape

Plan: milestone 9. Sheet: `forme-libre`, sections 0 to 5 and 8 to 12. Next stop: boxes stop 3.
Stop condition: A planted fault gets "bon", or Manifold moves an exact vertex by more than 1e-7 mm: section 12.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B9.0 | Answers C1 to C19, C28 to C33, C35, C37 to C40 | package 2 | P0.272 | `Design.Tests/FreeForm/Cases/` (new) | Each answer has its calculation and its fault | - |
| B9.1 | Measure Manifold, decision D1 | package 1; 3.5 | B5.2, B2.5 | `Design.Geometry.Manifold/`, `IProvenanceOps.cs` (new), one ADR | First: one test calls each new function on the three systems and the emulator. Then 200 random cuts: each exact vertex within 1e-7 mm | Exact numbers of the kernel, no STEP for free bodies |
| B9.2 | Smooth surface | package 3; 3.1, 3.2 | B9.0 | `Design.Core/FreeForm/` (new) | C1 to C6 | - |
| B9.3 | Free, pull, crease | package 4; 3.3, 8 | B9.2 | [D] Commands, `Design.Core/Features/`, body record, `docs/limits.md` (one sentence), one ADR | C3, C7, C15, C31, C32, C35 | Box only, no cylinder |
| B9.4 | Exact zones last | package 5; 3.5 to 3.7 | B9.1, B9.3 | `Design.Core/FreeForm/`, boolean step | C8, C12, C13, C14, C16, C33 | - |
| B9.5 | Walls, gap, mass, decision D2 | package 6; 3.8 to 3.10 | B9.4, B7.4 | [GR] `CheckWallsAndGapsQueryHandler.cs`, `NearestPoints.cs`, `CutMass.cs`, one ADR (amends 0250 items 3 and 6, 0206 item 4, 0058 items 3 and 4) | C9 to C12, C17, C18, C29, C30 | Pull with walls "pas vérifié" |
| B9.6 | Tool on the PC | package 7; 9 | B9.5, B2.3, B5.9 | [UV] `Window/CageTool.cs` (new), ring, card, `SceneRenderer.cs` | A scripted run frees, pulls, types and undoes. The bar is the one of `screens.md` 2.2, « Cage »: a tool with no slot goes to « Plus » | - |
| B9.7 | Tool on the phone | package 8; 9 | B9.6 | [UT] `PhoneMeasure.cs`, `Window/NumberPad.cs` | Same run by adb, time of one release. The bar has at most four tools and « Plus », and it does not scroll (`screens.md` 2.2, « Cage ») | "Pas essayé sur le téléphone", and stop 3 waits |
| B9.8 | Export | package 9; 5 | B9.5 | `StepExport.cs`, `StlExport.cs`, `eng/step-reader`, one ADR (amends 0070 item 3) | C19 | STL only, and the app says so |
| B9.9 | More forms and arms | package 10 | B9.6 | [U] `Design.Core/FreeForm/`, `Window/CageTool.cs` | C37 to C40: ball, ring, arm of two steps, added loop. Each index keeps its point | Skip it |
| B9.10 | Proof of milestone 9 | package 11 | B9.7, B9.8 | [T] `Design.Tests/Scenarios` | The hash of C7, C10, C16, C17 and C33 is equal in one test on the three systems and the emulator. The phone is seen at B10.6 | - |

#### B10. Imported forms, text, box 2, then BOXES STOP 3

Plan: milestone 10. Sheet: `forme-libre`, sections 6, 7, 12. Next stop: boxes stop 3.
Stop condition: As B9. A parked B10.1 to B10.5 does not hold the stop. A parked B10.1 holds B17.11, B17.14, B17.16 and B19.3 to B19.12.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B10.0 | Answers C20 to C27, C34, C36. The sheet has no package for them | CASES; package 2 leaves them out | P0.272 | `Design.Tests/FreeForm/Cases/` | A second agent calculates again | - |
| B10.1 | Imported STL as a solid, decision D3 | package 12; 6 | B10.0, B8.2, B9.5 | [D] `Design.Core/Import/` (MeshRepair, SolidFromMesh), `StlOpening.cs`, `BodyRecord.cs`, one ADR | C20, C21, C34. The hash of C20 enters the test of B9.10 | Closed files only |
| B10.2 | Lighten | package 13 | B10.1 | `Design.Core/Import/MeshReduction.cs` (new) | C22. 300,000 triangles to 50,000 with the distance | Refuse large files, as today |
| B10.3 | Text and patterns on flat faces, decision D4 | package 14; 7 | B10.0, B6.8 | `Design.Core/Outlines/` (new), one ADR | C23, C27, C36 and the letters é è ç à œ | Skip it |
| B10.4 | Text on cylinders and free faces | package 15 | B10.3, B9.5 | `OffsetSkin` (new) | C24, C25. The hash of C24 enters the test of B9.10 | Flat faces only |
| B10.5 | Bend, twist, taper, OBJ | package 16 | B10.0, B9.4 | `Design.Core/FreeForm/` | C26. A cage goes to OBJ and back | Skip it |
| B10.6 | BOXES STOP 3. Box 2: the agent prepares one, he pulls his own | package 17 | B9.10, B8.2 | [TH] Page of the stop, `CrossPlatformProbe.cs` | Zero false "bon", zero good object refused, both devices. If this stop is the last one of its group, the reading of section 7 is done and the ledger gives the count of corrected rows | Box 2 of the agent only |
| B10.7 | Result of a print of box 2. ONLY if he prints on his own wish. As B8.3 | `git show be2cb798:docs/design/plan.md`, « Si tu imprimes et que le montage rate, on sait quoi faire » | B10.6 | Ledger | As B8.3 | Rows B11 continue |

#### B11. Screws, catalogue, assembly

Plan: milestone 11. Sheet: `vis-montage`. Next stop: none of its own: shown at the next stop.
Stop condition: A planted error still gives "bon": keep "pas vérifié" and take the next row. New cut rows take B11.23 and up.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B11.0 | Answers C1 to C35, DAT-117 and DAT-118, and the list of the false "bon". Box 1 from `objects.md` 3 | B11.0; 9 | B7.11 | `Design.Tests/Assembly/Cases/` (new) | A fresh agent names B11.1 from the repository | - |
| B11.1 | Measure the work of the order check | B11.1; 8 | B5.1, B11.0 | [T] `Design.Tests/Queries/AssemblyOrderWorkTests.cs` (new), `eng/scenario-run` | One limit that ends in 10 s on the phone | The limit of B5.1 |
| B11.2 | Families `fastener` and `tool` of `Design.Values/Library`, with their reader. No new project | B11.2; 4.1; `faits-a-confirmer` 3.1, rows 21 to 28 | B11.0, B2.1 | `Design.Values/Library/fastener/`, `Design.Values/Library/tool/`, one ADR | Five bad sheets refused with their line. DAT-117, DAT-118. An insert has a maker and a model | Screws, nuts and washers. Inserts stay "pas vérifié" |
| B11.3 | Real sizes in `CheckScrews` | B11.3; 6.1, 6.2 | B11.2 | `ScrewTable.cs`, `CheckScrewsQueryHandler.cs`, one ADR | C14, C15, C25 | - |
| B11.4 | Hardware as data | B11.4; 4.2 | B11.2 | [D] `Design.Contracts/Fasteners/`, commands, one ADR | An old file with a screw opens and counts it | - |
| B11.5 | Hold: six modes, low and high | B11.5; 6.3 | B11.3, B7.1 | `ScrewHold.cs` (new), one ADR | C16 to C19, C33 | Hold "pas vérifié" with its length |
| B11.6 | Fixing as a group | B11.6; 4.3 | B11.4 | [D] `Design.Contracts/Fasteners/FasteningRecord.cs` (new), commands, `Design.Core/Features/`, one ADR | C34. No half fixing after a refusal | Direct screws only |
| B11.7 | Nut pocket, insert, bearing seat, pin hole | B11.7 | B11.6, B7.5 | As B11.6 | C13. Bearing 608 with four shoulders | Skip the insert |
| B11.8 | List to buy. The one CSV writer starts here | B11.8 | B11.4 | `GetShoppingListQueryHandler.cs` (new), one ADR (amends 0262 item 1, 0263 item 1 and 0267) | C24 | Screws only |
| B11.9 | Block `Design.AssemblyPlanning` | B11.9; 6.4 | B11.1 | [PR] New project, `CheckAssemblyOrderQueryHandler.cs`, one ADR (amends 0200, 0235 and 0157 item 14) | C3, C4. Three changed answers with their reason | - |
| B11.10 | Oblique directions and two moves | B11.10; 6.5 | B11.9 | [G] `ExactSweep.cs`, `TwoMoves.cs` (new) | C1, C10 | Oblique only when he names it |
| B11.11 | Joint positions, turn, screw movement | B11.11 | B11.10, B5.11 | [G] Planning block, `TravelCells.cs`, `CheckTravelQueryHandler.cs` | C2, C11, C12 | Skip the turn |
| B11.12 | Zero gap and proofs of "refusé" | B11.12; 6.6, 6.7 | B11.9, B1.3 | Planning block, one ADR | C5 to C9 with exact fractions | Never cut this row |
| B11.13 | Hardware and STL in the order, `notVerified` | B11.13; 6.9 | B11.4, B11.9 | `CheckAssemblyOrderQueryHandler.cs`, `PrismPassage.cs`, one ADR | C23, C28 | Never cut this row |
| B11.14 | Tool and hand | B11.14; 6.10 | B11.13 | `CheckToolAccessQueryHandler.cs`, one ADR | C22, C23 | The present cylinder |
| B11.15 | Effort, weight, what falls | B11.15; 6.11, 6.12 | B11.13, B5.6 | `CheckFallsQueryHandler.cs` (new), one ADR | C27, C31, C32 | "Pénible" answers "pas vérifié" |
| B11.16 | Clip and press as steps. Cases with the catch of `objects.md` 3 | B11.16; 6.13 | B11.15, S1.3 | Planning block (`IPairMotion`), `CheckAssemblyOrderQueryHandler.cs` (it calls `Design.Mechanics`) | C20, C21, calculated again | The clip step is "pas vérifié" |
| B11.17 | Plan of the person | B11.17; 4.4 | B11.9 | [D] `Design.Contracts/Assembly/`, commands, one ADR | The clamp by hand is accepted. Two steps exchanged are refused | - |
| B11.18 | Window: Fixer, Catalogue, Liste d’achat | B11.18; 7 | B11.5, B11.6, B11.7, B11.8, P0.278 | [U] `Window/FastenTool.cs` (new), `Window/AssemblyMarks.cs`, ring, card | Each text of section 7 in a picture | Command line and agent |
| B11.19 | Window Montage and player | B11.19; 7; `drawings/dessins.md` 5 | B11.13, B11.17, B11.18 | [UV] `Window/AssemblySteps.cs` (new), `SceneRenderer.cs` | The shown place equals the plan to 0.001 | List of steps with no player |
| B11.20 | Exploded view and instructions | B11.20 | B11.19 | [X] `SheetPage.cs`, `PdfExport.cs`, `SvgExport.cs`, one ADR | 3 steps for the clamp. Same bytes on each system | List of steps as a text |
| B11.21 | Complete project with its STL files. It uses the ZIP writer of B7.6 | B11.21; 4.6 | B7.6 | [X] `Design.Core/Persistence/`, `AssetStore.cs`, `ProjectFiles.cs`, `PhoneFiles.cs`, one ADR | C35: a compressed entry, 1001 entries, a double name, a false size, a wrong hash: refused, and no file is written | Project and STL as two files |
| B11.22 | Proof of milestone 11: clamp and rail with their faults | B11.22 | B11.12, B11.14, B11.15, B11.16, B11.19, B11.20, B11.21 | [TH] `Design.Tests/Scenarios`, `CrossPlatformProbe.cs` | No false "bon", no false "refusé" | - |

#### B18. Colour or texture of a part

Plan: more functions. Sheet: `step-couleur-liaisons`, part 1. Next stop: none of its own: shown at the next stop.
Stop condition: A look changes one answer, the key of one result or the bytes of a project with no look: do not merge.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B18.0 | Answers COL-1 to COL-11, by an agent that does not write the code | part 1, B18.0 | B5.9 | `Design.Tests/Look/Cases/` (new) | a second agent calculates the numbers again | - |
| B18.1 | LookRecord, SetBodyLook, GetLooks, events, code | part 1, B18.1 | B18.0, B2.1 | [D] `Design.Contracts/Look/LookRecord.cs` (new), `Design.Core/Commands/BooleanStep.cs`, `Design.Contracts/Document.cs`, `Design.Core/Commands/SetBodyLookCommand.cs` and `SetBodyLookCommandHandler.cs` (new), `Design.Core/Hosting/HandlerCatalog.cs`, `Design.Core/Queries/GetLooksQuery.cs` and `GetLooksQueryHandler.cs` (new), `Design.Core/Persistence/DocumentFile.cs`, `Design.Core/Preview/DocumentFork.cs`, `Design.Core/StepHistory.cs`, `Design.Core/Preview/PreviewDifferences.cs`, `Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs`, `docs/diagnostics.md`, `docs/design/registry.md`, `docs/guides/agent-loop.md`, one ADR | COL-1 to COL-4 and COL-10 pass (the motion result of COL-3 only if S3.5 is Done), all test projects open with the same drawing and the same bytes | the view of B18.3 with no saved colour |
| B18.2 | Plain colour for each drawn body | part 1, B18.2 | B18.1 | [V] `Client.Core/Rendering/DrawList.cs` (DrawRecord), `Client.Vulkan/DrawListExecutor.cs`, `Client.Vulkan/RenderPipeline.cs` (second range for each pipeline with `mesh.frag`, also the depth pipeline), `Client.Vulkan/Shaders/mesh.frag` with its .spv and `shaders.lock` from `compile.js`, `Client.App/SceneRenderer.cs`, `Client.App/SessionBodies.cs`, `Client.App/Look/ShownColour.cs` (new) | COL-5 and COL-6 pass on the offscreen target; the present picture tests are unchanged for a project with no look; pictures on PC and phone; frame time under 16.7 ms if it was before | the present single colour and the saved record |
| B18.3 | Card Couleur and view Couleurs, PC and phone, same tool for the assistant | part 1, B18.3 | B18.2, B2.3, B2.8, P0.278 | [U] `Window/AnswerCard.cs`, `Window/CommandField.cs`, `Window/CheckList.cs`, `Window/WindowAction.cs`, `WindowDispatch.cs`, `Client.App/Look/PartPalette.cs` (new) | COL-7 passes, and COL-8 with 7 parts and plain colours; pictures at 1440 x 900, 384 x 823, on its side, 360 x 640; each target 48 on the phone; copy to the same parts is one undo | the view Couleurs only |
| B18.4 | Six textures | part 1, B18.4 | B18.3 | [UV] `Client.Vulkan/Shaders/mesh-texture.vert` and `mesh-texture.frag` (new) with .spv and `shaders.lock`, `Client.Vulkan/GpuMesh.cs` (second stream), `RenderPipeline.cs`, `DrawListExecutor.cs`, `Client.Core/Rendering/DrawList.cs`, `Client.App/SessionBodies.cs`, `SceneRenderer.cs`, `Window/AnswerCard.cs` | COL-8 with 28 parts and COL-11 pass; no flicker at a far view; frame time as B18.2 | plain colours, the parts after 7 start again |
| B18.5 | Colours in the STEP export | part 1, B18.5 | B18.1 | [X] `Design.Core/Export/StepExport.cs`, `Design.Tests/Export/StepSampleFilesTests.cs`, `eng/step-reader/check.js`, one ADR (amends ADR-0070) | First step: the second reader reads one file of a known colour. COL-9 passes, a file with no look has the same bytes, the second reader in CI gives the colour | export as today, with the line Les couleurs ne sont pas dans le fichier |

#### B16. Other people install the app. The assistant on the phone

Plan: more functions. Sheet: `installation-et-assistant-tel`. Next stop: none of its own: shown at the next stop.
Stop condition: One open door with no key stops the merge. One attack passes after two corrections: take the port 5181 out of the build. Nothing public without him.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B16.0 | Answers: another agent writes all cases and calculates [calc] again | sheet, B16.0 | S3.12, B8.2 | `Design.Tests/Install/Cases/`, `Design.Tests/Access/Cases/` (new) | a second agent finds the same numbers | the rows wait |
| B16.1 | Identity, folders, version, copy of the old folder, newer project. The name becomes Demyr (his yes: Q75 A). First act: the line on installation in `docs/limits.md` | sheet, B16.1 | B16.0, P0.274 | [D] `docs/limits.md`, `Directory.Build.props` (new), `Design.Core/AppIdentity.cs` (new), `Persistence/DocumentFile.cs`, `Assets/AssetStore.cs`, `Design.Api.Http/DocumentFolder.cs`, `Client.Android/PhoneHost.cs`, Texts, `README.md`, one ADR | INS-V1 to V3, I7; the copy of the old folders has the projects not saved, the photos and the STL files, checked by their hash before the switch, and the old folders stay; an old project with a photo opens; all test projects same hash | present folders, no public package |
| B16.2 | First: port 5180 closed to web pages. Then the first way: guides, « Changements directs », « Demandes » and `GET /requests`, silent field | sheet, B16.2 | B16.1, B2.9 | [UX] `Window/AssistantsPage.cs` (new), `Window/ProposalPanel.cs`, `Window/CommandField.cs`, `HostedSession.cs`, `DesktopSession.cs`, `DesignHost.cs` (new state `DirectSender`, never `CommandsToFork`), `RequestDesk.cs` (new), `DesignSurface.cs`, `CommandsEndpoint.cs`, `QueriesEndpoint.cs`, `DocumentEndpoint.cs`, two guides, ADR that amends ADR-0223 item 4 | ACC-D4 first. Then D1 and S2 (first parts), D2, D3, Q1, X1. His own trial (ACC-R2) is shown at the next stop and does not hold the row | the two checks of 5180, start setting and guide |
| B16.3 | Notices from shipped files | sheet, B16.3 | P0.276, B16.0 | [R] `eng/notices/` (new), `THIRD-PARTY-NOTICES.md`, `Design.Tests/Governance/NoticesGateTests.cs` (new, with its row in `docs/templates.md` section 5) | INS-I12 | list by hand, checked by a second agent |
| B16.4 | Windows package, and the self-check of a package (sheet 2.12) | sheet, B16.4 | B16.1, B16.3, B2.3 | `Client.Desktop/Client.Desktop.csproj`, `Program.cs`, `DesktopSurface.cs`, `DesktopHost.cs`, `Install/WindowsInstall.cs`, `StartMessage.cs` (new), `eng/publish/` (new, or the script of P0.276) | INS-I1 to I6, I8, I15. The start with a window is proved on his PC by the agent, with an empty DOTNET_ROOT | folder of P0.276 in a zip |
| B16.5 | Android package. Identifier `app.demyr`. WAITS FOR HIM: his signing key | sheet, B16.5 | B16.1, B16.3, B11.21 | `Client.Android.csproj`, `MainActivity.cs`, `Resources/xml` (new), `eng/android/check-apk.sh`, `smoke-emulator.sh`, `relaunch-loop.sh`, `.github/workflows/ci.yml`, `NativeCrashPatternTests.cs`, `Window/StartSheet.cs`, `docs/android-test-sheet.md`, `README.md`, ADR that amends ADR-0061 item 2 | INS-I10, I11, start on his phone. A project with a photo and an STL leaves the old app as a complete project (B11.21) and opens in the new app with both | test package of today |
| B16.6 | Linux package | sheet, B16.6 | B16.4 | `Client.Desktop/Install/LinuxInstall.cs` (new), `eng/publish/` | INS-I1 on Linux (part of the pipeline), I9 | archive with no menu entry |
| B16.8 | Release draft. Waits for B16.5, so for his key | sheet, B16.8 | B16.4, B16.5, B16.6 | `.github/workflows/release.yml` (new), `eng/publish/`, `Design.Tests/Pipeline/ReleaseWorkflowTests.cs` (new) | INS-I13 with a test tag; the agent never presses publish | he puts the packages on the page |
| B16.9 | Crash: writer, marker, card | sheet, B16.9 | B16.1, B2.3 | `Client.App/CrashReport.cs`, `RunMarker.cs`, `Window/CrashReport.cs`, `Client.Core.Tests/CrashReportTests.cs` (new), `DesktopHost.cs`, `PhoneLifecycle.cs`, `PhoneHost.cs` | INS-C1 to C7 | marker and sentence |
| B16.10 | « À propos », then « Vérifier maintenant » | sheet, B16.10 | B16.2, B16.3, B16.4, B16.9 | `Window/AboutPage.cs` (new), Texts | pictures at the four sizes. The button opens the release page in the browser, and the app makes no call. INS-V1 is only the comparison of two versions | version and licences |
| B16.11 | First guide and trial by another person. End of subject 1. Waits for B16.5, so for his key | sheet, B16.11 | B16.4, B16.5, B16.8, B16.10 | the two guides, `README.md`, `Design.Tests/Guides/`, `docs/limits.md` | INS-I14; correct, then a second person if possible | packages for the owner only, and the page says it |
| B16.12 | Picture | sheet, B16.12 | B7.8, B16.2 | [VX] `Endpoints/PictureEndpoint.cs` (new), `DesignSurface.cs`, `OffscreenTarget.cs`, `SceneRenderer.cs`, `SessionScreen.cs`, `DesktopHost.cs`, `agent-loop.md`, `docs/diagnostics.md` | ACC-P1, P2 | measures with no picture |
| B16.13 | Keys, the door of 5181, forwarded checks on 5180. No tool yet | sheet, B16.13 | B16.2 | [RX] `CLAUDE.md` (one sentence for the port 5181), `Design.Api.Http/Access/AccessKey.cs`, `AccessKeyStore.cs`, `AccessGate.cs` (new), `DesignSurface.cs`, `Client.Desktop/AccessSurface.cs` (new), `Design.Tests/Access/`, `docs/diagnostics.md`, `docs/limits.md`, ADR that amends ADR-0019 item 5 | ACC-K1 to K9 (store level, K6 on the real listener), N1 to N9, S2 second part; a second agent reads against the threats | the forwarded check on 5180 |
| B16.14 | Connector reads | sheet, B16.14 | B16.12, B16.13 | [R] `Design.Api.Http/Mcp/McpEndpoint.cs`, `McpTools.cs`, `McpProtocol.cs`, `ToolAccess.cs` (new, the list that the gate reads), `Design.Tests/Mcp/`, `Governance/McpToolGateTests.cs` (new, with its row in `docs/templates.md` section 5) | ACC-M1 to M8 (the 15-tool part at B16.15) | The picture and the present reads. Two failures: ask him for the C# package |
| B16.15 | Connector proposes: owner of the copy, sender, runs. Then several ideas beside the part | sheet, B16.15; `screens.md` 2.4, « Idées » | B16.14, B2.2 | [U] `Window/ProposalPanel.cs`, `Window/ProposalView.cs`, `AgentFork.cs`, the four endpoints AgentFork, Commands, Queries, Proposals, `Proposing/Proposals.cs`, `McpTools.cs`, ADR that amends ADR-0220 item 1 | ACC-M5, M9, F1 to F4, D1 second part. Up to five ideas stand beside the part, and one at a time on the phone. « Prendre » takes the whole idea, « Prendre cette pièce » takes one part of it, each as one undo step | right Lire only. For the ideas: one proposal at a time, as B2.13 |
| B16.16 | Page « Assistants », key card, sign | sheet, B16.16 | B16.13, B16.15, B2.8 | [U] `Window/AssistantsPage.cs`, `Window/TopBar.cs`, Texts, `Client.App.Tests` | pictures of each state at the four sizes, targets 48, ACC-K8 by hand | « Nouvelle clé », « Supprimer », « Fermer l'accès » |
| B16.17 | Attack trial by a fresh agent that did not write the code: threat table and a test copy on this PC | sheet, B16.17 | B16.16 | `Design.Tests/Access/AttackTests.cs` (new), `docs/register.md` | T1 to T21 each have a result, zero open door | After two corrections: take 5181 out |
| B16.18 | Real runs: this PC, keep awake, then from outside. End of subject 2 | sheet, B16.18 | B16.17 | `Client.Desktop/KeepAwake.cs` (new), the two guides | Without him: the steps of R1 with a test program as the assistant, and a test that asks Windows for the keep-awake state and gives it back. S1 (he puts the PC to sleep: the agent never does it), R1 (he puts the key and accepts), R3 and the tunnel wait for him: shown at the next stop, they do not hold the row | R1 only |

#### B17. Named sizes, sketch tools, turn, sweep, join

Plan: more functions. Sheet: `plus-de-formes`. Next stop: none of its own: shown at the next stop.
Stop condition: Two failures of one proof, a fresh agent one time, then park. Never change an expected number. A size that changes a part with no message, or a turned shape that gets "bon" without a true distance: do not merge.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B17.0 | Expected answers, by another agent, with its own program, before the code | sheet cases | P0.272 | `Design.Tests/Features/Cases/turn-*.json`, `sweep-*.json`, `loft-*.json`, `Design.Tests/Sketch/Cases/skt-*.json`, `Design.Tests/Sizes/Cases/size-*.json`; the three new areas and five prefixes in `docs/design/registry.md` | each number found in two ways; each difference with this sheet is written. The folders are in `forbid` for the agent of the code | - |
| B17.18 | Reader of formulas | sheet E6 | P0.280, B17.0 | new `Design.Values/SizeFormula.cs`, `Design.Values/Fraction.cs`. No link with the document | SIZE-3 to 6 and the bits and characters of SIZE-15; same bits on all platforms | nothing; the row stops, and B17.4 waits |
| B17.4 | Named sizes, records and links | sheet E4, E5 | B17.18, B8.2 | [D] new `Design.Contracts/NamedSizeRecord.cs`, `SizeLinkRecord.cs`, new `Design.Core/Sizes/SizeTable.cs`, `SizeFields.cs`, four commands and handlers in `Design.Core/Commands/`, `GetNamedSizesQuery.cs` and handler, `CommandBus.cs`, `Document.cs`, `DocumentFile.cs`, `DocumentFork.cs`, `PreviewDifferences.cs`, `SchemaEventsEndpoint.cs`, codes, one ADR that amends ADR-0032 item 2 | SIZE-7 to 10, 12 to 15; all test projects open with the same drawing | named sizes with no link, as a list of values for the number pad |
| B17.15 | Change in one gesture, and window | sheet E7, E8 | B17.4, B2.3 | [UD] `ProposeNamedSizeChangeQuery.cs` and handler (steps and changes only), `HostedSession.cs` (the copy that finds the faults), new `Window/NamedSizes.cs`, `Window/AnswerCard.cs`, `Window/NumberPad.cs`, language files | SIZE-1, 2, 11; pictures at 1440x900, 384x823, on its side, 360x640; time of a change with 10 links on PC and phone in the ledger | change of one part at a time, with « Recalculer » |
| B17.3 | Smooth link and slot. First step: see the behaviour of `tangent` at a shared end in the engine | sheet D1, D2 | B8.2, B2.10, B17.0 | [DU] `SketchConstraints.cs`, `SketchSolver.cs`, new `Design.Core/Sketch/SketchShapes.cs`, `ProposeSketchShapeQuery.cs` and handler, `Window/SketchControls.cs`, language files, ADR that amends ADR-0033 item 3 | SKT-1 to 3; the derivative test of `CircleArcTests.cs` with the new kind; all old replays the same | no slot. The agent can still draw one with `tangent` |
| B17.12 | Cut and extend | sheet D3 | B17.3 | [DU] `SetSketchEdgeEndsCommand.cs` and handler, new `Design.Core/Sketch/EdgeCrossings.cs`, `ProposeSketchCutQuery.cs`, `ProposeSketchExtendQuery.cs` and handlers, `Window/SketchControls.cs`, language files, one ADR | SKT-4 to 7 | cut at an end only |
| B17.13 | Offset. First step: the solver accepts the copy, freedom 0 | sheet D4 | B17.12 | [DU] new `Design.Core/Sketch/SketchOffset.cs`, `ProposeSketchOffsetQuery.cs` and handler, `Window/SketchControls.cs`, language files | SKT-8 to 11 | closed outlines of lines, and circles |
| B17.19 | Construction line | sheet A3, D | B8.2, B17.0 | [DU] `Design.Contracts/Sketch/SketchRecord.cs`, `SetSketchConstructionCommand.cs` and handler, `SketchModel.cs`, `SketchProfile.cs`, `MeasureCurve.cs`, `DatumResolver.cs`, `Window/SketchControls.cs`, language files, one ADR (amends 0033 item 2 and 0040 item 1) | the sketch part of TURN-24, the `Construction` part of SKT-17; an extrude of a rectangle with a help line has the same bits as without it | axis `u`, `v`, reference line or side of the outline, and the text says it |
| B17.17 | One question for all steps that read a sketch. No behaviour change | sheet 2 | B10.6 | [D] new `Design.Core/Features/ISketchFeature.cs`, and the engine files of section 2 of the sheet | all replays byte for byte the same; the drawing of all test projects is the same; a test names each command that reads a sketch | the present tests, and add `RevolveSketch` by hand in each place |
| B17.1 | Full turn. The export counts the round faces that it writes as facets | sheet A | B17.0, B17.17, B17.19 | [DX] `RevolveSketchCommand.cs` and handler, new `Design.Core/Sketch/RevolveProfile.cs`, `Design.Kernel/KernelSolid.cs` (new method `Revolve`), `KernelProjection.cs`, `MeasureCurve.cs`, `DiagnosticCodes.cs`, `docs/diagnostics.md`, `HandlerCatalog.cs`, `StepExport.cs`, `ExportEndpoint.cs`, `Cli.cs`, `ProjectFiles.cs`, one ADR, limits page | TURN-1 to 5, 9 to 15, 21, 24, first part of 22; stored bits equal on three systems | outlines made of lines only |
| B17.8 | Part of a turn, change, window | sheet A8 | B17.1, B2.3, B2.7 | [DU] `SetRevolveCommand.cs` and handler, `Regeneration.cs`, `DatumResolver.cs`, new `Window/RevolveTool.cs`, `Window/AnswerCard.cs`, `Window/CommandField.cs`, `SketchActions.cs`, the app files of section 2, language files, text of `W-FEATURE-REBUILD-FAILED` | TURN-6 to 8, 16, 17, 27; pictures on the four sizes; the same command on PC and phone | full turn only, and the tool says it |
| B17.9 | True curves in checks and STEP | sheet A6, A7 | B17.8, B9.5, B9.8 | [GX] `Drawing/ViewEdges.cs`, `Queries/MeasureCurve.cs`, `RevolvedDistance.cs`, `CheckWallsAndGapsQueryHandler.cs`, `CheckInterferenceQueryHandler.cs`, `Export/StepExport.cs`, `StepRings.cs`, `eng/step-reader/check.js`, `Design.Tests/Export/StepSampleFilesTests.cs`, ADR that amends ADR-0270 and ADR-0143 | TURN-18, 19, 20, 22 (judge at 0.02 %, kinds of faces counted), 23, 25, 26; old STEP files byte for byte the same | the interval for the checks, and facets in STEP with the text. Each surface kind is separate: a failure of the torus does not stop the cone. Without the interval: « pas vérifié », never bon |
| B17.2 | Sweep. The path with arcs uses `smooth` of B17.3; if B17.3 is parked, a joint within 0.000001 is still accepted | sheet B | B17.8, B17.0 | [D] `SweepSketchCommand.cs`, `SetSweepCommand.cs`, handlers, new `Design.Core/Sketch/SweepPath.cs`, `SketchProfile.cs` (`Meet` becomes internal), `KernelSolid.cs` (strips, shared with B17.1), `KernelProjection.cs`, `Regeneration.cs`, `FeatureGraph.cs`, `DatumResolver.cs`, codes, catalogue, one ADR, limits page | SWEEP-1 to 14 | paths of lines only, or one line and one arc |
| B17.10 | Window, true volume and STEP of the sweep | sheet B6, B7 | B17.2, B17.9 | [UX] new `Window/SweepTool.cs`, `Window/AnswerCard.cs`, `SketchActions.cs`, language files, `MeasureCurve.cs`, `StepExport.cs`, `eng/step-reader/check.js`, `Design.Tests/Export/StepSampleFilesTests.cs` | pictures; STEP of SWEEP-1, 3, 4, 8 read by another program within 0.02 %, kinds of faces counted | facets in STEP with the text |
| B17.11 | Join two outlines, and a plane at a distance | sheet C | B17.2, B10.1 | [DU] `LoftSketchesCommand.cs`, `SetLoftCommand.cs`, handlers, new `Design.Core/Sketch/OutlineMatch.cs`, `CreateDatumCommand.cs` and handler, `Design.Contracts/Sketch/DatumRecord.cs`, `DatumResolver.cs`, `Regeneration.cs`, `KernelProjection.cs`, new `Window/LoftTool.cs`, card, language files, one ADR for the plane and one for the shape, limits page | LOFT-1 to 11; old files open with the same drawing | the plane at a distance, and `points` with flat sides only |
| B17.14 | Free curve | sheet D5 | B17.12, B10.1 | [DU] `SketchRecord.cs`, `AddSketchCurveCommand.cs`, `SetSketchCurveCommand.cs`, handlers, new `Design.Core/Sketch/FreeCurve.cs`, `SketchModel.cs`, `SketchProfile.cs`, `MeasureCurve.cs`, `Window/SketchControls.cs`, language files, one ADR, limits page | SKT-12 to 17 | open curve with free ends |
| B17.16 | PROOF. The agent makes four objects with the window only | sheet 6 | B17.0, B17.18, B17.4, B17.15, B17.3, B17.12, B17.13, B17.19, B17.17, B17.1, B17.8, B17.9, B17.2, B17.10, B17.11, B17.14 | [HT] `CrossPlatformProbe.cs`, `Design.Tests/Scenarios/`, pictures, page of the stop | the four objects of section 6, with window commands only, on PC and phone; probe hash on all platforms; codebase review if it is due. No new function in this row | Correct, then a new second set. A parked row does not hold this stop |

#### B19. Open a STEP file

Plan: more functions. Sheet: `step-couleur-liaisons`, part 2. Next stop: none of its own: shown at the next stop.
Stop condition: One silent loss (part, face, unit, colour) or one wrong volume: stop and correct. The edge chains fail two times: keep the reader of the text and the list of the content.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B19.0 | Answers STP-1 to STP-28, and the small STEP files written by hand | part 2, B19.0 | B10.6, S3.12 | `Design.Tests/Import/Cases/` (new), `Design.Tests/Export/StepSampleFilesTests.cs` | a second agent calculates again, and occt-import-js reads the good files in the pipeline with the same volumes within 0.5 %: the test copies them to the folder of `STEP_SAMPLES_DIR` | - |
| B19.1 | First act: the line on STEP import in `docs/limits.md`. Reader of the text: tokens, entities, texts, limits, stop | part 2, B19.1 | B19.0 | `docs/limits.md`, `Design.Core/Import/StepText.cs`, `StepTable.cs` (new), `docs/diagnostics.md`, `docs/design/registry.md` | STP-1, STP-2, STP-3 and the counts of STP-24 pass; 14 MB under 2 s on the PC; stop in 0.5 s | nothing, park the block |
| B19.2 | Units, products and list of the content | part 2, B19.2 | B19.1 | `Design.Core/Import/StepUnits.cs`, `StepReading.cs` (new) | the factors of STP-5 and STP-6; the list of a file names each solid, its faces by kind, and what is left out | the text reader, and the refusal Je ne sais pas encore ouvrir ce fichier with its list |
| B19.3 | Solids with flat faces, exact corners, shape asset | part 2, B19.3 | B19.2, B10.1 | `Design.Core/Import/StepSolid.cs`, `StepSnap.cs`, `ShapeAsset.cs` (new) | STP-9, STP-11, the shape part of STP-10 and the flat samples of STP-4 pass. The document part of each case comes later (sheet, WHAT A ROW PROVES); the time of 100 cuts on the box of STP-9 is measured and written in the ADR of B19.5 | triangles with no snap, label facets |
| B19.4 | Round faces: cylinder, cone, sphere, torus, common edge chains, exact strips | part 2, B19.4 | B19.3, S1.3 | `Design.Core/Import/StepSurfaces.cs`, `StepEdges.cs` (new) | all 11 samples of STP-4, the shape part of STP-12 to STP-16, STP-28; STP-26 on the three systems and the emulator | flat faces and cylinders, the rest is incomplete and named |
| B19.5 | Command ImportStep, solid in the kernel, each place that treats a mesh apart | part 2, B19.5 | B19.4 | [DR] `Design.Core/Commands/ImportStepCommand.cs` and `ImportStepCommandHandler.cs` (new), `Design.Core/Hosting/HandlerCatalog.cs`, `Design.Core/Features/KernelProjection.cs`, `FeatureList.cs`, `Regeneration.cs`, `Design.Contracts/BodyRecord.cs` (Deviation), `Design.Core/Persistence/DocumentFile.cs`, the 30 places of section 4, `docs/diagnostics.md`, one ADR (amends ADR-0070, 0083, 0157) | STP-21 and STP-25 pass, and the measure, the gap and the screw of STP-13, 15 and 16; a test lists each place that treats a mesh apart and what it does with a STEP solid | STEP parts as meshes to look at |
| B19.6 | Incomplete shapes: mesh, name, repair | part 2, B19.6 | B19.5 | `Design.Core/Import/StepOpening.cs` (new), MeshRepair of B10.1, checks that give pas vérifié | STP-10 and STP-20 pass, no lid is made without a question | the refusal of this part, named, and the others open |
| B19.7 | Assembly, instances, names, group of commands | part 2, B19.7 | B19.6 | `Design.Core/Import/StepAssembly.cs` (new), `StepOpening.cs` | STP-5 without its button, STP-6, STP-7, STP-8, STP-22 without its card pass in both forms of STEP, names of STP-16 | files with one part; an assembly is refused with its count of parts |
| B19.8 | Colours of the file | part 2, B19.8 | B19.7, B18.1 | `Design.Core/Import/StepColours.cs` (new) | STP-23 passes, and the colour of STP-16 | usual colour and the line Couleurs non lues |
| B19.9 | Window, phone, route, command line, assistant | part 2, B19.9 | B19.7, P0.278, B2.3 | [UX] `Client.App/StlOpening.cs` renamed `ModelOpening.cs`, `ProjectFiles.cs`, `PhoneFiles.cs`, `SessionScreen.cs`, `Window/StartSheet.cs`, `Window/AnswerCard.cs`, `Design.Api.Http/Endpoints/StepReadingsEndpoint.cs` (new), `DesignSurface.cs`, `Design.Cli/Cli.cs`, `Design.Cli/Usage.cs`, `docs/guides/agent-loop.md` | each state of 2.13 has a picture on PC and phone; the button of STP-5 and the card of STP-22; the assistant opens STP-22 through its fork; one undo removes the file | command line only |
| B19.10 | Damaged files, limits, memory | part 2, B19.10 | B19.9 | `Design.Tests/Import/`, `eng/step-fuzz/` (new) | STP-24 passes, and STP-27 with 200 files; the gate gets at most 5 s more; the 10,000 files run one time by hand, with a line in the ledger | lower limits, written in the card |
| B19.11 | Free curves and free surfaces of a STEP file, as facets. First act: one sentence in the charter (his yes: Q76 A) | part 2, 2.9 and B19.11 | B19.10 | [R] `docs/fr/charte.md`, `docs/CHARTER.md`, `Design.Core/Import/StepFree.cs` (new), `docs/limits.md`, one ADR | STP-17, STP-18 and STP-19 pass, and no intersection of surfaces in the code. The card names the facets and the largest distance | Forme incomplète, named |
| B19.12 | PROOF of STEP. Second set of faults by a fresh agent, both devices. Files that he brings, if he brings some | part 2, B19.12 | B19.8, B19.10, B19.11, B18.5, B11.21 | [TH] `Design.Tests/Scenarios`, `eng/scenario-run`, `eng/step-reader/check.js`, `CrossPlatformProbe.cs` (one STEP shape) | our export goes out and in with the same volume, names and colours; zero silent loss; STP-26 on the phone; `eng/step-fuzz` one time more with another seed; a project with STEP parts opens on the phone by its ZIP | correct, then a new second set |

#### B15. Other ways to make

Plan: milestone 15. Sheet: `autres-fabrications-et-air`, part 1. Next stop: none of its own: shown at the next stop.
Stop condition: One planted fault with "bon": do not merge. The plate reader fails one case: stop B15.2 to B15.6. The milestone passes with flat cut, wood, many parts and proof.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| B15.0 | Answers M1 to M31 | 15-0 | B7.11 | `Design.Tests/Making/Cases/` | A second agent calculates again. First step: look for a second source for rows 45 and 46 of `faits-a-confirmer` (laser bridge and thickness). While they are `unconfirmed`, the answer of M8 for the laser bridge is "pas vérifié" | - |
| B15.1 | `Design.Making` learns the other ways. Optional fields for grain and stock on the record of B7.1 | 15a-1; 3, 4 | B15.0, B7.2 | [D] `Design.Making/`, handlers that carry the record, one ADR | M1 to M6, M28, M29 | - |
| B15.2 | Plate reader | 15a-2; 5 | B15.1 | `PlateReader.cs` (new) | Numbers of M8. Slanted face, countersunk hole, STL | One extrusion plus through holes |
| B15.3 | Flat rules, one `CheckMaking` for all ways | 15a-3; 7 | B15.2 | `FlatRules.cs` (new), `CheckMakingQuery.cs` | M7, M8. Below 1 s for 200 holes | - |
| B15.4 | Cutting DXF | 15a-4 | B15.2 | [X] `CutDxfExport.cs` (new), `Cli.cs`, `ExportEndpoint.cs`, `DesignSurface.cs`, one new ADR for the form of the cutting file. It amends nothing: 0160 stays, and the DXF of a sheet is a drawing | M9, M12. Same bytes on three systems | The present DXF of the sheet |
| B15.5 | Window. Targets of 48, not 44 | 15a-5; 12 | B15.3, B15.4, B7.7 | [UX] `Window/MakingPage.cs`, `ProjectFiles.cs` | 9 states on three sizes. One DXF leaves the phone | Command line and agent |
| B15.6 | Corner relief | 15a-6 | B15.5 | `BodyActions.cs` | M10, M11 | Skip it |
| B15.7 | Boards, stock, movement of wood. Needs the sheets of milestone 7, not 12 | 15b-1; 8 | B15.1, B7.1 | [D] Commands of the stock, `WoodRules.cs` (new), one ADR | M5, M16, M17, M18 | - |
| B15.8 | Wood screws and dowels | 15b-2 | B15.7, B11.4 | [D] `Design.Contracts/Fasteners/`, commands, one ADR | M25, M26 | Skip it |
| B15.9 | Cut list and drill list | 15b-3 | B15.7, B11.8 | Queries, the CSV writer of B11.8, the PDF writer | M31 | - |
| B15.10 | Cut plan | 15b-4 | B15.9 | [U] `CutPlan.cs` (new), its view | M23, M24, M31. 1000 random lists with no overlap | List and area bound |
| B15.11 | Milling: directions and set-ups | 15c-1; 9 | B15.1 | [G] `MillingReach.cs` (new) | M14, M15 | Corners and holes only |
| B15.12 | Milling rules | 15c-2 | B15.11 | `MillingRules.cs` (new) | M2, M8, M13 | Never "bon" for the whole part |
| B15.13 | Bent sheet: reader and flat length | 15d-1; 10 | B15.1 | `BendReader.cs`, `FlatLength.cs` (new) | M19, M20, M21 | One bend and a typed value |
| B15.14 | Bend rules and flat DXF | 15d-2 | B15.13, B15.4 | [X] `BendRules.cs` (new), `CutDxfExport.cs` | M22 | No DXF of a bent part |
| B15.15 | Many parts | 15f; 11 | B15.3, B15.9 | [T] `CheckMaking`, cut list, `eng/scenario-run` | M30, M31. Times for 1, 10, 100, 1000 modules | Count and list |
| B15.16 | Proof of milestone 15 | 15e | B15.5, B15.10, B15.15 | [TH] `Design.Tests/Scenarios`, `docs/guides/` | M27 on both devices. From PLA to wood | - |

### 8.3 Lane of the calculation

#### S1. The module and the bars

Plan: 12 and 13, base. Sheet: `pieces-reliees` 3.1 and 7; `resistance` part A. Next stop: boxes stop 1.
Stop condition: The catch law fails: the app says "pas vérifié". Level 5 does not start before level 1 bis is green.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| S1.0 | Answers: cases of M2, cases 1 to 22 of the bars, A1, A9 and A13 of `autres`, DAT-101 to DAT-105 and DAT-111 | M2; `resistance` CASES | P0.272 | `Design.Tests/Mechanics/Cases/` (new) | Each number calculated again. No engine code was read. A second agent calculates the side arms of box 1 (`objects.md` 3) with its own program, before S1.3 | - |
| S1.1 | Decision and empty module `Design.Mechanics`, with the one form of a source of effort (weight, spring, motor, ground, air) | M1 = C0; A0, interface part; `autres` 14; `registry.md` (`ForceRecord`: its fields) | P0.272, P0.280 | [PR] `Design.Mechanics/` (new project), one ADR (only what ADR-0288 item 9 left open: the module, its references, the form of a force, with the place of the air). ADR-0288 amended 0207, 0126 and 0157 already | `Math.Sin` in the module and a reference to `Design.Core` each fail a test | - |
| S1.2 | Bar laws, with the low and high values and the words of `Design.Values` | S20 | S1.0, S1.1 | `Design.Mechanics/Bars/Bar.cs` | Cases 13, 17 to 20, one fixed hash in a unit test on the three systems of the pipeline | - |
| S1.3 | Catch law of the side arms, clip law, tilt, sure mass, sudden stop. Own sine and cosine: merge the sine first, as its own commit. It is never parked with the catch | S21; `objects.md` 3.3; `resistance` A4, A5 | S1.2 | `Design.Mechanics/Bars/Catch.cs`, `Design.Values/SineCosine.cs` | Cases 1 to 12, 14 to 16. The planted errors of `objects.md` 3.7. Sine error below 1e-12, one fixed hash in the unit test on the three systems of the pipeline (its macOS is arm64) | B5.6 answers "pas vérifié" |

#### S2. Own motion, levels 1 and 2

Plan: milestone 13. Sheet: `pieces-reliees`, section 3. Next stop: machines stop 1.
Stop condition: A level opens only if its cases pass on Windows, Linux and macOS with the same hash. Android is shown at S3.12, S6.8 and S7.17; until then the ledger writes "Android : pas encore vérifié". Two failed sessions on S2.4 or S2.5: ship the needed effort only.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| S2.1 | Small maths. The own sine exists since S1.3. No change of the probe here | M3; 3.3 | S1.0, S1.1, S1.3 | `Design.Mechanics/` | One fixed hash in a unit test on the three systems of the pipeline. Android: at S3.12 | - |
| S2.2 | Inertia of a shape. The exact sum is in `Design.Core` with `Rational`; the module gets plain numbers, turns them and adds them | M4; 3.4 | S2.1 | `Design.Core/Queries/ShapeMoments.cs` (new, beside `GetMassPropertiesQueryHandler.Of`), `Design.Mechanics/` | Case 15, and 15b on `testdata/stl/bracket.stl`. An open mesh gives its reason. With `ENGINE_ROBOT_FILES`: also his closed files, written as local. No folder: "pas essayé sur son robot", and the row goes on | Typed mass, box as the high value |
| S2.3 | Tree, needed effort, joint forces | M5; 3.5 | S2.2 | `Design.Mechanics/` | Cases 16, 25 (peaks), 27, 43 | This is the smaller scope, useful alone |
| S2.4 | Step in time, springs, halving. A wind source of the test project moves a body with no change of the step | M6; A0, proof; 3.6, 3.7 | S2.3 | `Design.Mechanics/` | Cases 1, 2, 3, 6, 7, 18, 19, 29 to 31, 32 (the fall), 33, A9 | Needed effort only |
| S2.5 | Friction, stops, solver | M7; 3.8 | S2.4 | `Design.Mechanics/` | Cases 4, 5, 17, 20, 21, 22, 49 | Constant friction, low and high |
| S2.6 | Motor, ratio, protection, low and high runs | M8; 3.8 to 3.13; `faits-a-confirmer` 3.2 B | S2.5 | `Design.Mechanics/` | Cases 8 to 14, 23, 24, 25 (times and word), 26, 28, 32 (the motor), 35 to 42, 46, 48, 50. DAT-101 to DAT-103: limits of effort and of current with their seconds | Loss as constant friction. A voltage with no row is "pas vérifié" |
| S2.7 | Outside judge (MuJoCo, PC only) and speed on PC and phone | M9 = C6; `faits-a-confirmer` 1.4 | S2.6, P0.282 | [PT] `eng/mujoco-judge/` (new, not in `3DEngine.sln`), `DependencyDirectionGateTests.cs` (the new project in one class list: the gate reads each `*.csproj` of the tree), committed numbers, `PhoneMeasure.cs` | 0.1 % on efforts, 1 % on free motion. Case 34, on three systems. Table of times. JUD-6 to JUD-8. No phone: write « pas essayé sur le téléphone », and the next stop row measures it | A second calculation by another agent with another method |

#### S3. A machine in the window, then MACHINES STOP 1

Plan: milestone 13. Sheet: `pieces-reliees`, sections 4 to 9; `five/ordres.txt`; `five/ecrans.txt`. Next stop: machines stop 1.
Stop condition: One planted fault gets "bon": do not merge. He or the phone is absent: do S4.3 in tests only, not S4.4.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| S3.1 | Typed mass and density of a body. Query `GetInertia`. The test uses a test material: it does not wait for B5.4 | M10; 6 | S2.2, B2.1 | [D] Field Mass of `MakingRecord`, `SetBodyMass`, `GetInertia`, one ADR | Undo, redo, save, open. An old project keeps its bytes | Typed mass only |
| S3.2 | Motor, spring, transmission. Joint state "waiting" | M11; 6; `faits-a-confirmer` 3.1, rows 1 to 6 | S3.1, S2.7 | [DJ] `Design.Contracts/Mechanics/` (new), `JointRecord.cs`, `JointTree.cs`, one ADR, `Design.Values/Library/component/sts3215-7v4.json` and `sts3215-12v.json` | A connecting rod stays as a waiting joint. The travel check ignores it. DAT-104. A second agent reads the 12 V numbers in their original | Motor and spring |
| S3.3 | Motion and its orders, stored form | M12; `ordres.txt` | S3.1, S2.7 | [DR] Motion record, commands, one ADR (exception to rule 2 of `CLAUDE.md`) | 13 decimal texts come back exact. 370 degrees stays 370. Case 47 | The orders of the simple tool |
| S3.4 | From a project to numbers | M13 = C8 | S3.2, S3.3 | `Design.Core/Mechanics/` (new) | Case 44. A test project made by commands, 28 bodies (M13): its tree and the list of what is held. With `ENGINE_ROBOT_FILES`: also his robot, written as local. No folder: "pas essayé sur son robot", and the row goes on | - |
| S3.5 | Result of a motion in the store of B2.2 | M14 | S3.4, B2.2 | `Design.Core/Mechanics/` | A changed screw gives "périmé". A changed name does not | Result in the session |
| S3.6 | Queries for agent and command line, contact line, cancel. `CheckMotion` runs in the runner of B2.2. The slices are inside it. S7.18 adds the ground | M15 | S3.5, B5.1 | [G] `CheckPosesQueryHandler.cs`, `docs/guides/agent-loop.md` | Case 45. Cancel below 0.2 s. An agent finds a weak motor | Contact line "pas vérifié" |
| S3.7 | Window: place a motor, a spring, a transmission | M16; 5; `screens.md` 2.2 and 2.4 (card of the joint) | S3.2, P0.278, B2.3, B2.8 | [U] Ring, joint and card files, `SessionJoints.cs` | PC and 384 x 823. Each target at least 48. The card of « Transmission » has the five kinds of `screens.md` 2.2: screw and nut, rack, worm, gear, belt. All five give the one formula `q = G * z + g0` (`pieces-reliees` 3.9). A loss with no value is « pas vérifié » | Command line and agent |
| S3.8 | NEW. Space Animer: play bar and the one list "Ordres". Pull a part, type a line, wait, undo | `ordres.txt`, pageFr; `screens.md` 2.2, C13, C20 to C22 | S3.7, S3.3 | [U] New piece in `Window/`, reader of the typed line | Hand, typed text and agent give the same stored orders. Each fault of `screens.md` 6.4 that names S3.8 has its test | Typed line only |
| S3.9 | Window: Jouer, card, curve | M17; 5 | S3.8, S3.6 | [UV] New piece in `Window/`, `SceneRenderer.cs` | Pictures on four sizes. The card never hides the part | Card with no curve |
| S3.10 | Voir and Corriger, at most three proposals | M18 | S3.9 | [U] File of S3.9 | Each shown proposal gives the word that it promises | Voir only |
| S3.11 | Item « air » of the line « Pas compté : … » and its high estimate | A0b; `autres` 15 | S3.9 | `Design.Mechanics/`, file of S3.9 | A1, A13. The air changes the answer: "ça dépend" | The item « air » in the line « Pas compté : … » |
| S3.12 | MACHINES STOP 1. Carriage, arm with STS3215, then a joint of his own project | M19; 9 | S3.10, S3.11 | [TH] `Design.Tests/Scenarios`, `eng/scenario-run`, `CrossPlatformProbe.cs` | Two sets of faults, zero false "bon". He finds alone why the carriage is late. If this stop is the last one of its group, the reading of section 7 is done and the ledger gives the count of corrected rows | Correct, then a new second set |

#### S4. Thin parts, then the held robot

Plan: 12, first half; 14, held robot. Sheet: `resistance` part A; `pieces-reliees` 1, 5. Next stop: machines stop 2.
Stop condition: The finder of sections fails: keep the catch and the clip from their parameters.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| S4.1 | Sections of any solid, tap by hand, `CheckBending` | S25; A6 | S1.2, B5.4, B2.2, B2.3 | [U] `Design.Mechanics/Bars/Section.cs`, `CheckBendingQuery.cs`, `Window/BendingTool.cs` (new) | Area and second moment within 0.01 %. Curved arm refused | Catch and clip only |
| S4.2 | Plates, compression, thin zones | S26 | S4.1, B5.5 | `Design.Mechanics/Bars/Plate.cs`, `GetThinZonesQuery.cs` | Cases 21, 22. Box 1: four walls, floor, lid, two arms | Bars only |
| S4.3 | Several motors, comparison of two tests | M20 | S3.6 | `Design.Mechanics/`, query of S3.6 | Case 25: worst motor first | - |
| S4.4 | Leg, then the test robot of 28 bodies of S3.4 held by its base | M21 | S4.3, S3.9, S3.12 | [U] File of S3.9 | Cases 25 to 28, 50. Text "Tenu par son socle, sans toucher le sol". With `ENGINE_ROBOT_FILES`: also his robot, written as local. No folder: "pas essayé sur son robot", and the row goes on | One leg |

#### S5. Parts, wires and box

Plan: step 7, electronics. Sheet: `electronique`, E1 to E4. Next stop: machines stop 2.
Stop condition: A planted error is not seen: the package is not finished. Smallest result: S5.1 to S5.10 and S5.16.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| S5.0 | Answers of E1 to E4: cases 1 to 35 and 45 to 49, and DAT-114, 115 and 119 | EL-02, larger | P0.272 | `Design.Tests/Electric/Cases/` (new) | Two sets of numbers agree | - |
| S5.1 | Decision and empty module `Design.Electric` | EL-01 | S1.1 | [P] `Design.Electric/` (new project), one ADR (only what ADR-0288 left open) | A planted package and a planted `Math.Pow` fail | - |
| S5.2 | Solver | EL-03; 4 | S5.0, S5.1 | `Design.Electric/` | Cases 1 to 5, 8, 10, 17 | - |
| S5.3 | Models, sign rule, missing number | EL-04; 4 | S5.2 | `Design.Electric/` | Cases 6, 7, 9, 11 to 16, 45, 47, 49 | - |
| S5.4 | Fuse, short circuit, heat of a wire, battery | EL-05; 4; `faits-a-confirmer` 3.1, rows 29 to 36 | S5.3 | `Design.Electric/` | Cases 18 to 28, 48. DAT-114, DAT-115, DAT-119 | Heat "pas vérifié". Another fuse than ATOF "pas vérifié" |
| S5.5 | Saved data 1: sheet and component. One sheet for a motor, shared with S3.2 | EL-06; 2 | S5.3, S3.2, B2.1 | [D] `Design.Contracts/Components/` (new), commands, two schema endpoints, one ADR | A sheet with an unknown member is refused. Old projects open | - |
| S5.6 | Saved data 2: connections, nets, `CheckElectric` | EL-07; 2 | S5.5, S5.4 | [D] `Design.Contracts/Wiring/` (new), commands, one ADR | Cases 8, 17, 18, 45 through the commands | - |
| S5.7 | The other sheets of the first 15, with `sts3215-c046` and `xl330-m288`. Reader A, then reader B alone | EL-08 | S5.5 | `Design.Values/Library/component/` (new) | Zero difference, or "inconnu" | Fewer sheets |
| S5.8 | Window on the PC | EL-09; 5, 6; `drawings/dessins.md` 1 | S5.6, S5.7, P0.278, B2.3 | [U] `Window/WiringTool.cs`, `SessionComponents.cs` (new) | Case 2 by hand. A picture of each state | Command line and agent |
| S5.9 | Window on the phone, five touches | EL-10 | S5.8 | [UT] `PhoneTargetTests.cs` | Same scenario with no drag, 360 x 640 | - |
| S5.10 | List of connections, ready-made cable, Corriger | EL-11 | S5.9 | [U] `Window/WiringTool.cs` | Cases 9, 13, 20, 27 | - |
| S5.11 | Bodies of the components | EL-12; E3 | S5.6 | Commands in one undo group | The print export has no component | Typed boxes |
| S5.12 | Plug access and heat of a closed box | EL-13; E3 | S5.11, B5.1 | Query, `ExactSweep.cs` (read only) | Cases 29, 30, 31 | Heat "pas vérifié" |
| S5.13 | Saved data 3: path of a wire | EL-14; E4 | S5.6 | [D] `Design.Contracts/Wiring/`, one ADR | Cases 32, 33 | Typed length |
| S5.14 | Clearance of a path | EL-15 | S5.13 | [G] `NearestPoints.cs`, `GetConnectorsQueryHandler.cs` | Cases 29, 34 | Length only |
| S5.15 | Draw a path by hand | EL-16 | S5.14 | [UV] `WireMarks.cs` (new), `SceneRenderer.cs` | A path through two holes by touch only | Holes in a list, typed length |
| S5.16 | Wiring picture and exports | EL-17; 7 | S5.10 | [X] `GetWiringSteps` (new), `SheetExports.cs` | Case 35 | CSV only |

#### S6. Sensors, moving wires, electricity in the motion, then MACHINES STOP 2

Plan: step 7, control. Sheet: `electronique`, E5 to E7; `five/ecrans.txt`, Programmer. Next stop: machines stop 2.
Stop condition: The bend of a moving wire fails: keep "too short" and "through the tube".

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| S6.0 | NEW. Answers of E5 to E7: cases 36 to 44 and 50 | RULES FOR ALL of the sheet | P0.272 | `Design.Tests/Electric/Cases/` | A second agent calculates again. Cases 42 and 43 are calculated also with the line of the 6 V row (`electronique`, case 43) | - |
| S6.1 | NEW. Column "Programmer": the four folded lines under the list (Scène, Capteurs, Conditions, Essais), and the full list: group, repeat, wait with a maximum, output. The line Scène is absent until S7.13 brings the floor | `screens.md` 2.2; `ecrans.txt`; `ordres.txt`, eight words; `registry.md` 4 and 5.2 | S3.10 | [UD] New piece in `Window/`, `Design.Contracts/Mechanics/MotionConditionsRecord.cs` and `MotionTrialRecord.cs` (new), `SetMotionConditions`, `AddMotionTrial`, `RemoveMotionTrial`, one ADR | Undo, redo, save, open; an old project keeps its bytes. Leg of three steps lasts 2.4 s. Closed column: "Actifs : ..." stays | List of orders with no column |
| S6.2 | Sensors with names, in the orders | EL-18; E5 | S6.0, S6.1, S5.6, S3.3 | [D] `Settings` of `ComponentRecord` (`watchJoint`, `watchBody`, `activeWhen`), the order that waits for a component in `MotionRecord.Orders`, one ADR. No new record | Cases 26, 36. "Attends Butée" stops the list | Sensor on a fixed instant |
| S6.3 | Wire through a joint, calculation | EL-19; E6 | S6.0, S5.14 | [G] `CheckWireMotion` (new), `CheckPosesQueryHandler.cs` | Cases 37 to 40 | "Too short" and the tube |
| S6.4 | Wire through a joint, window | EL-20 | S6.3, S5.15 | [UV] `Window/WiringTool.cs`, `WireMarks.cs` | Case 38 on PC and phone | Answer with no moving line |
| S6.5 | Electricity with the motion, calculation | EL-21; E7 | S6.0, S3.6, S5.6 | `Design.Core/Mechanics/`, `Design.Electric/` | Cases 41 to 44, 46, 50 | Stop after S6.4 |
| S6.10 | The fuse, the heat of the wires and the time of the battery with the motion. The parts of `MotorSheet.cs` and of `EffortInTime.cs` that nobody uses leave | EL-21; 4.7, 4.8, 4.10 | S6.5 | `Design.Core/Mechanics/`, `Design.Electric/`, `Design.Mechanics/Motors/` | A peak of the motion that the fuse holds is good, and a long one is not. The time of the battery uses the mean current of the motion | The time of the battery only |
| S6.9 | A stepper with the curve of its sheet: a table of speed and effort in the sheet, and its word in the motion | `pieces-reliees` 4, case 38 | S6.10 | `Design.Core/Data/ComponentParts.cs`, `Design.Core/Mechanics/`, `Design.Mechanics/Motors/`, one ADR | A stepper below its curve is good, and 1 % above it is refused, not late. With no curve: not verified | - |
| S6.6 | Electricity with the motion, window | EL-22 | S6.5, S6.1 | [U] File of S3.9 | Machines A and B on PC and phone | - |
| S6.7 | Frozen commit. Fresh agent: ten faulty machines, three good | EL-23 | S6.2, S6.4, S6.6, S5.12, S5.16, S5.11 | [T] `Design.Tests/Scenarios` | All found with the right word and place | Correct, then a new set |
| S6.11 | NEW. "Arrête quand le capteur touche": a pivot turns at a speed until its sensor touches, then it brakes and holds its place. Cut from S6.8: the stop needs a frozen commit that has it | `ordres.txt`, « tourne à » and « arrête »; ADR-0855 | S6.7, S3.6 | `Design.Mechanics/Motors/JointOrder.cs`, `Design.Core/Mechanics/MotionOrders.cs`, `Client.App/MotionCourse.cs`, one ADR | An arm that turns, waits for its sensor and stops in time is good. No touch in time, a stop past the limit of the joint, and a motor that is too weak are refused | - |
| S6.8 | MACHINES STOP 2. "Arrête quand le capteur touche" | EL-24; 8 | S6.11, S6.7, S4.4, S4.2 | [H] Page of the stop, `CrossPlatformProbe.cs` | He connects battery, card and motor alone. If this stop is the last one of its group, the reading of section 7 is done and the ledger gives the count of corrected rows | - |

#### S7. Ground, shocks and walk, then MACHINES STOP 3

Plan: milestone 14. Sheet: `sol-chocs-marche`. Next stop: machines stop 3.
Stop condition: One false "bon" fails the level: one more session with another method, then the smaller scope of section 10. Do not start the next level.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| S7.0 | Cases as data with DAT-113, and the ADR of the method. Folder `Design.Tests/Mechanics/Cases/Ground/`, no new test project. The program for the long cases of all blocks starts here | S0 | P0.272, S1.1 | [P] `Design.Tests/Mechanics/Cases/Ground/` (new), `eng/long-cases/` (new console project), one ADR | A second script gives the same numbers. The inputs of the Hertz values of K36 (radius, nu, E) were found again from the expected result: take them from a source first, then calculate the two values again. `eng/long-cases` runs one empty case and prints time, memory and commit | - |
| S7.1 | Contact solver | S1; 6.2 | S7.0 | `Design.Mechanics/Ground/` (new) | K9, K19. At most 10 of 30,000 unsolved, and each says so. The pipeline runs 500, `eng/long-cases` runs all | `CheckStance` by formula |
| S7.2 | Step with contact, free base. One quaternion step, which S11.7 uses again | S2; 6.3 | S7.1, S2.6 | `Design.Mechanics/` | K1, K2, K7, K11, K32, K34 | As S7.1 |
| S7.3 | Shapes on the floor | S3; 6.6 | S7.2 | `Design.Mechanics/Ground/` | K5, K6, K8, K10, K42 | - |
| S7.4 | Does it stand? Friction needed | S4; 6.7, 6.9 | S7.3 | `Design.Mechanics/` | K3, K4, K12, K25, K46, K47, K51 | Smaller scope of level 3 |
| S7.5 | Saved data: floor, contact shape. A pair of surfaces is a data sheet | S10a; 5; `faits-a-confirmer` 3.1, rows 15 to 18 | S7.4, B2.1, S3.3 | [D] `Design.Contracts/Mechanics/`, commands, one ADR, `Design.Values/Library/surface-pair/` | Old files give the same bytes. The held body is one record with S3.3. DAT-113 with its words. A foot with no material and no surface gives friction 0 to 1.0, never the nearest pair | Floor only |
| S7.6 | Search of the instant | S6; 6.4 | S7.3 | `Design.Mechanics/Ground/` | K13 | - |
| S7.7 | Real faces and edges of a part | S5a; 6.6 | S7.3 | `Design.Mechanics/Ground/`, `Design.Core/Mechanics/` | K37 to K40, K43 | Typed contact shape |
| S7.8 | Part on part | S5b | S7.7, S7.6 | `Design.Mechanics/Ground/` | K22, K41, K51 | Part on part "pas vérifié" |
| S7.9 | Shocks | S7; 6.5 | S7.6 | `Design.Mechanics/Ground/` | K14 to K21, K36, K44, K45, K51. K20 has all its shocks in `eng/long-cases`. The Hertz values of K36 use the fifth root of the sheet (6.5), never `Pow` | "Choc : pas vérifié" |
| S7.10 | Repeated runs | S8; 6.8 | S7.9 | [R] `Design.Mechanics/`, a rule for parallel runs in `CLAUDE.md` with its gate, the row of the gate in `docs/templates.md` section 5 | K23 (10 throws in the pipeline, 300 in `eng/long-cases`), K24, K48 | One run, low and high |
| S7.11 | Judge MuJoCo. Same version and folder as S2.7 | S9; 8 | S7.9, S2.7 | `eng/mujoco-judge/` (the program of S2.7), `eng/judges/cases/ground/` (new), committed numbers | Differences inside section 8 | It does not hold S7.12 |
| S7.12 | `CheckStance`: the machine at rest on the floor (ADR-0818) | S10b; 5 | S7.5, S7.8, S7.10, S3.6 | `Design.Core/Mechanics/` | The words against a search over the directions and the masses | `CheckStance` only |
| S7.18 | The ground in the query `CheckMotion` of S3.6. E296 first: `PushAnswer` | S10b; 5 | S7.12 | `Design.Core/Mechanics/`, store of B2.2 for "Garder l’essai" | K48. The same bytes for each size of slice | One run with no change of its start |
| S7.19 | The ground in `CheckMotion`, the 60 runs: runs in parallel with other starts, frictions and bounces, the definition of a fall, and a held machine that touches the floor | S10b; 5, 6.8 | S7.18 | `Design.Core/Mechanics/` | K24, K48 for the query. The same bytes with 1 and 8 workers. "Refused" with its proof | The 60 runs only |
| S7.20 | The ground in `CheckMotion`, the rest: the ranges of the masses and of the motors in the runs, the stops, the losses of a transmission, springs and the rotors | S10b; 5, 6.8 | S7.19 | `Design.Core/Mechanics/`, `Design.Mechanics/Ground/` | A joint at its stop, a gear with losses and a spring move as in the calculation in the air | The stops and the losses only |
| S7.21 | The ground in `CheckMotion`: the word "good", with the smallest friction, the order of the shocks and the bounce, and the force of a shock | S10b; 5, 6.5, 6.7, 6.9 | S7.20 | `Design.Core/Mechanics/` | "Good" only when each condition of sheet 6.7 to 6.9 holds, and the force of a shock is a range | The force of a shock only |
| S7.22 | The ground in `CheckMotion`: the word "good" for several feet with motors, and the friction that a motion needs | S10b; 6.7, 6.9 | S7.21 | `Design.Core/Mechanics/` | "Good" only when one motor holds the whole push of the floor. An unknown friction gives the friction that the walk needs | The seven frictions only |
| S7.23 | The ground in `CheckMotion`: the word "good" for a walk and a held machine, with the bounces and the orders of the shocks | S10b; 6.7, 6.9 | S7.22 | `Design.Core/Mechanics/` | "Good" only when the word is the same for each friction, bounce and order of the shocks | The walk only |
| S7.13 | Window: Scène, Sol, marks of the feet | S11; 4; `drawings/dessins.md` 3 | S7.12 | [UV] New piece in `Window/` | The four sizes of `registry.md` 13. The card never hides the part. « Équilibre » (the tool and the line of Vérifier) shows the answer of `CheckStance` with its margin in mm. K46: the tap writes a value of a sheet, and a harder walk gives ça dépend again | - |
| S7.14 | Test robot and walk | S12; 7 | S7.9, S3.3 | [T] `ScenarioHarness.cs`, `Design.Tests/Mechanics/Ground/WalkRobot.cs` and `WalkTests.cs` (new) | K26 to K31, K33, K35, K51. The pipeline runs one walk of 1 s, `eng/long-cases` runs the full walks | Balance at each instant, no promise on the walk |
| S7.15 | Walk in the window, 60 runs, two kept runs | S13; 4 | S7.13, S7.14, S7.21, S3.9 | [U] File of S7.13 | Distance, slip, tilt, motor margin on both devices. The marks of the feet follow the play of S3.9 (from S7.13) | - |
| S7.16 | Speed on the PC. The emulator only proves that the run ends. The real phone and the probe wait for S7.17 | S14 | S7.15 | [T] `PhoneMeasure.cs` | The hash of one run is the same in a unit test on the three systems of the pipeline. Median of five | In the background |
| S7.17 | MACHINES STOP 3. His robot walks on a normal floor, then on a slippery floor | S15 | S7.16, S6.8 | [TH] Page of the stop, `CrossPlatformProbe.cs` | He says why the result changes. One false "bon" fails. One hash on four systems, the fourth on the real phone, and the speed there. If this stop is the last one of its group, the reading of section 7 is done and the ledger gives the count of corrected rows | The test robot, if his files are absent |

#### S8. Strength of a whole part

Plan: 12, second half. Sheet: `resistance` part B. Next stop: machines stop 4.
Stop condition: Two sessions on S8.5, then the fallback of `resistance` section B10 (drawings pulled along one axis). An uncertain corner has no number.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| S8.0 | NEW. Answers: cases 23 to 39 and 41, and the clamp (3.25 MPa) with its fault 5-E (16.56 MPa), both in the middle of the back | `resistance` CASES; `objects.md` 8.1 to 8.3 | P0.272 | `Design.Tests/Mechanics/Cases/Solid/` (new) | A second agent calculates again | - |
| S8.1 | Brick with 27 nodes, direct solver | S50 | S8.0, S1.2 | `Design.Mechanics/Solid/` (new) | Cases 23, 24, 34, 39 on 23 | Level 1 bis stays |
| S8.2 | Supports, loads, refusals | S51; B4 | S8.1 | `Solid/Loads.cs` | Case 34. Case 33: the full clamp edge and the point load are refused. Sums within 1e-6 | - |
| S8.3 | Three grids and the error | S52; B6 | S8.2, S7.0 | `Solid/GridStudy.cs` | Case 36: two grids in the pipeline, all grids in `eng/long-cases` | - |
| S8.4 | Cut bricks, drawing pulled along one axis | S53; B3 | S8.3 | `Solid/CutCell.cs`, `Pieces.cs` | Cases 25, 26, 28, 29 in the plane, 31 | Faces parallel to the axes |
| S8.5 | General solids | S54 | S8.4 | Same files | 50 turned solids to 1e-10. Cases 29, 30. Three grids of a cut solid give its error, and the calculation chooses the first grid. The fin and the neck of ADR-0405 have the right movement or no number | Drawings pulled along one axis |
| S8.6 | Highest stress, sharp corners | S55 | S8.4 | `Solid/Corner.cs` | Cases 27, 32, 33, 37, 38. The stress at one point of a cut solid has an error (ADR-0406): the ball SOL-30 at each point, then `StressAtOnePoint` leaves | Bending only, no stress |
| S8.7 | Layers of a print | S56; B5 | S8.3 | `Solid/Layers.cs` | Case 35 | Worst direction |
| S8.8 | Forces from joints, contacts and motion | S57 | S8.2, S7.18, S3.4 | `Design.Core/Mechanics/` | Thrown bar: reactions zero within 1e-6 | Typed forces |
| S8.9 | Speed, memory, cancel | S58; B7 | S8.1, S7.0 | [T] `Design.Mechanics/Solid/`, `PhoneMeasure.cs` | Forecast within 5 %. Stop within 0.5 s. The large grids run in `eng/long-cases`. No phone: write « pas essayé sur le téléphone », and the next stop row measures it | Smaller limit on the phone |
| S8.10 | `CheckStrength` in the runner and the store of B2.2. No own route | S59; B8 | S8.3, S8.9, B2.2 | [X] `Design.Core/Queries/` | Hand and agent get the same file | - |
| S8.11 | Card, colours, bent shape, phone | S60; B9 | S8.10, B5.7 | [UV] New piece in `Window/`, `SceneRenderer.cs` | Pictures of each state. Too big for the phone: "pas vérifié" | Numbers with no colours |
| S8.12 | Buckling, compressed thin walls | S61 | S8.6 | `Design.Mechanics/Solid/` | Case 22 at 2 % | "Pas vérifié" |
| S8.13 | Judge CalculiX, PC only | S62; `faits-a-confirmer` 1.5 | S8.6, P0.282 | `eng/calculix-judge/run.js` (new), committed numbers | Cases 20, 26, 27, 32, 36, 41. JUD-9 to JUD-12 | A second calculation with another element |
| S8.14 | NEW. Proof of milestone 12: clamp, hook of the rail, one arm of the lid of box 1, with a fault set of a fresh agent | `git show be2cb798:docs/design/plan.md`, jalon 12; `objects.md` 8.1 to 8.3 | S8.11, S8.8, B11.22, S4.2 | [T] `Design.Tests/Scenarios` | The clamp says which effort it holds. The inside corner stays "pas vérifié" when the grids disagree. Softness of the arm: case 41 | - |

#### S11. Ball joint and turning slide

Plan: more functions. Sheet: `step-couleur-liaisons`, part 3. Next stop: machines stop 4.
Stop condition: One false "bon" in a travel with two movements: stop. The error of the ball is not divided by about 4 at half step: the ball stays "waiting" in the motion.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| S11.0 | Answers JNT-1 to JNT-27 | part 3, S11.0 | S3.12 | `Design.Tests/Joints/Cases/` (new) | a second agent calculates again, first of all JNT-25 and JNT-26, which are new | - |
| S11.1 | No silent default for a kind | part 3, S11.1 | S11.0 | [JUG] Each file of the list in 3.4, in `Design.Core` and in `Client.App`; change only the places that stay silent today. One test for each place of 3.4 | a test kind that does not exist fails at each place, not one place stays silent; behaviour of today unchanged | nothing. S11.2 does not start |
| S11.2 | The two kinds: record, commands, place, limits, connectors, free motions | part 3, S11.2 | S11.1 | [DJ] `Design.Contracts/Joints/JointRecord.cs`, Design.Core/Commands/AddJoint, SetJointValue, SetJointLimits commands and handlers, `AddGroupCommandHandler.cs`, `PlaceByConnectorsCommandHandler.cs`, `JointResults.cs`, `JointTree.cs`, `JointFollow.cs`, `ParentPass.cs`, `Design.Core/Queries/GetConnectorsQuery.cs` and handler, `GetFreeMotionsQueryHandler.cs`, `UrdfExport.cs`, `Design.Core/Persistence/DocumentFile.cs`, `docs/diagnostics.md`, `docs/design/registry.md`, one ADR. CheckPoses, CheckEnvelope and CheckTravel refuse the two kinds with E-JOINT-KIND-UNSUPPORTED until S11.4 and S11.5 | JNT-1 to JNT-10 and JNT-24 pass, old projects keep their bytes | the turning slide alone |
| S11.3 | Window: place, move, limits, marks, tree, on PC and phone | part 3, S11.3 | S11.2 | [U] `Client.App/JointGizmo.cs`, `JointArm.cs`, `TurnHandle.cs`, `ConstraintMarks.cs`, `ConstraintTree.cs`, `BodyActions.cs`, `SessionJoints.cs`, `Window/JointControls.cs`, `Window/PlaceControls.cs`, `Window/ProposalView.cs`, `docs/guides/agent-loop.md` | a ball and a turning slide are placed, moved to a limit and undone, by hand on both devices and by the assistant; pictures at the four sizes | values typed on the card |
| S11.4 | Poses, envelope, true gap of a ball, held or forced | part 3, S11.4 | S11.2, B1.3, B5.4 | [GJ] `Design.Core/Queries/CheckPosesQueryHandler.cs`, `CheckEnvelopeQueryHandler.cs`, `CurvedDistance.cs`, `docs/design/registry.md`, one ADR (amends ADR-0201, 0215) | JNT-11, JNT-12, JNT-15, JNT-17, JNT-27 pass | poses only |
| S11.5 | Travel with two and three movements, one path, directions for the order check | part 3, S11.5 | S11.4, S1.3, B5.1, B5.11, B11.11 | [G] `Design.Core/Queries/CheckTravelQuery.cs`, `CheckTravelQueryHandler.cs`, `TravelCells.cs` (made by B5.11), planning block of the order check, `docs/diagnostics.md`, one ADR (amends ADR-0195, 0196, 0239) | JNT-13, JNT-14, JNT-16, JNT-25, JNT-26 pass; a check above 1 s can be stopped; the time of JNT-14 on the phone is measured and is at most 60 s. No phone: write « pas essayé sur le téléphone », and the next stop row measures it | pas vérifié with the done part, and the check of one path |
| S11.6 | Motion: turning slide, screw, motor on one freedom | part 3, S11.6 | S11.2, S3.6 | [UD] `Design.Mechanics/`, `Design.Core/Mechanics/`, MotorRecord and SpringRecord in `Design.Contracts/Mechanics/` (Part), `Design.Core/Persistence/DocumentFile.cs`, the motor card in `Window/`, one ADR | JNT-21, JNT-22 pass | the joint is waiting in the motion |
| S11.7 | Motion: ball, friction, stop on the lean | part 3, S11.7 | S11.6, S2.7 | `Design.Mechanics/` (one quaternion step, shared with S7.2), `Design.Core/Mechanics/` | JNT-18, JNT-19, JNT-20, JNT-23 pass; the free motion agrees with MuJoCo in a test, not its range. If MuJoCo is absent: « not run », and the comparison with the formulas of JNT-18 and JNT-19 decides | the ball is waiting, the answer is pas vérifié |
| S11.8 | PROOF. A lamp head on a ball and a nut on a screw, with their faults, by a fresh agent | part 3, S11.8 | S11.3, S11.5, S11.7 | [TH] `Design.Tests/Scenarios`, `eng/scenario-run`, `docs/fr/ce-que-l-app-sait-faire.md`, `CrossPlatformProbe.cs` (one ball, one turning slide) | zero false bon, zero good object refused, both devices | correct, then a new second set |

#### S9. Printed board, one layer

Plan: step 11. Sheet: `circuit-imprime`, P1. Next stop: machines stop 4.
Stop condition: Drawing by touch fails in two ways: placement and "Terminé" on the phone, points on the PC. Whole topic parked: board as a part, and a KiCad start file.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| S9.0 | Answers of P1: cases 1 to 14, 19, 21 to 26 and 33. The sheet gives only 1 to 11 and 23 to 26, but PCB6, 7, 11 and 12 need the others | PCB1, larger | P0.272 | `Design.Tests/Boards/Cases/` (new) | A second agent calculates again | - |
| S9.1 | Decisions A and B, empty module `Design.Boards` | PCB0; 3, 4 | S6.8 | [P] `Design.Boards/` (new project), two ADRs, `docs/limits.md` (the limits of the board: two layers, 30 V) | A planted `Math.Pow` and a planted reference fail | - |
| S9.2 | Shapes, exact gap | PCB2 | S9.0, S9.1 | `Design.Boards/` | Cases 1 to 5, 9, 24, 25 | - |
| S9.3 | Footprints and first library | PCB3; 5 | S9.2 | `Design.Values/Library/footprint/` | Cases 8, 19. Case 11: the word of the pin order | Fewer footprints |
| S9.4 | Saved data: board, footprint, plate face | PCB4a; 4 | S9.3, B2.1 | [D] `Design.Contracts/Boards/` (new), commands, one ADR | A plate that is not flat is refused. A board with no maker sheet is saved and opens: `CheckBoard` then uses the sheet « Prudent » | - |
| S9.5 | Saved data: parts, places, adapter to the connections | PCB4b | S9.4, S5.6 | [D] As S9.4, `Design.Contracts/Components/` (four new kinds of component: `resistor`, `led`, `capacitor`, `header`), `Design.Values/Library/component/`, one ADR | A removed part leaves its copper with "liaison supprimée". The LED board of case 4 is saved and opens | - |
| S9.6 | Saved data: tracks, printed text | PCB5 | S9.5 | [D] As S9.4, one ADR | Case 4 through the commands | - |
| S9.7 | `CheckBoard` | PCB6; 6 | S9.6 | `Design.Boards/`, query, `Design.Values/Library/board-maker/` | Cases 1 to 5, 8, 9, 25, 26, 33. Case 11: the word only. Case 23: current, air and maker sheet | - |
| S9.8 | Heat of a track. The network gets an LED: a fixed voltage drop, low and high, and no current in reverse | PCB7; 6 | S9.7 | `Design.Boards/`, `Design.Electric/` | Cases 7, 12, 13, 14 | "Pas vérifié" |
| S9.9 | Page of the board, read only | PCB8a; 10; `drawings/dessins.md` 2 | S9.7, P0.278 | [U] `BoardPage.cs`, `Window/BoardWindow.cs` (new) | Both sizes | - |
| S9.10 | States, texts, card | PCB8b; 10 | S9.9, B2.3 | [U] As S9.9 | One picture for each state | - |
| S9.11 | Place the parts | PCB9a | S9.10 | [U] `BoardActions.cs` (new), ring | A script of touches on both devices | - |
| S9.12 | Draw the tracks | PCB9b | S9.11 | [U] As S9.11 | The document equals case 4 | Points on the PC, "Finir" on the phone |
| S9.13 | Link with the box | PCB10 | S9.12, S5.11 | `SessionImages.cs`, query | Case 10. Case 23, box part: a box 0.1 mm lower gives "périmé" | Typed heights |
| S9.14 | KiCad writer | PCB11; 9 | S9.7 | `Design.Boards/Kicad/`, one ADR | Case 21, position part | - |
| S9.15 | Judge KiCad, PC only. First step: install KiCad for the present user, from the file that P0.282 checked, if the first hour did not do it | PCB12; `faits-a-confirmer` 1.6 | S9.14, P0.282 | `eng/kicad-judge/run.js` (new), committed numbers | KiCad prints its pinned version. Case 22, level 1. JUD-13, JUD-14. The judge starts only `kicad-cli`. It starts no tool of KiCad that downloads | Park, and write that no other program judged the board |
| S9.16 | Own line font | PCB13a | S9.7 | `Design.Boards/Text/` | Line of 0.15 mm at a height of 1.0 mm | No printed text |
| S9.17 | Gerber and drill writer | PCB13b; 8 | S9.16 | `Design.Boards/Maker/`, one ADR | Cases 5, 6 | KiCad file only |
| S9.18 | Independent reader. Another agent than S9.17 | PCB14 | S9.17 | `Design.Boards/MakerReader/` | 3 nets, 6 holes, 39.925 mm2 | - |
| S9.19 | Pack for the maker. It uses the ZIP writer of B7.6 | PCB15a | S9.13, S9.18, B7.6 | [X] `BoardExport.cs` (new), `ExportEndpoint.cs`, `DesignSurface.cs`, `Cli.cs`, `PhoneFiles.cs` | Cases 11, 23. Same bytes | Files with no pack |
| S9.20 | Paper 1:1, first power-up sheet | PCB15b | S9.19 | `PdfExport.cs` as pattern | 50 mm is 50 mm | - |
| S9.21 | End of P1. Shown on "où on en est", with no stop | BIG STOP P1 of the sheet | S9.20 | [T] `Design.Tests/Scenarios` | Score of cases 1 to 11, 23 to 26 | - |

#### S10. Board with two layers, robot board, then MACHINES STOP 4

Plan: step 11. Sheet: `circuit-imprime`, P2 and P3. Next stop: machines stop 4.
Stop condition: The router is not finished after two methods: draw by hand.

| No. | Package | Source | Needs | Files | Done when | If it fails, keep |
|---|---|---|---|---|---|---|
| S10.0 | Answers of P2 and P3: cases 15 to 18, 20, 27 to 32 | PCB16, first part | P0.272 | `Design.Tests/Boards/Cases/` | A second agent calculates again | - |
| S10.1 | Vias, second side, plane | PCB16 | S10.0, S9.6 | [D] As S9.4 and S9.6, one ADR | Case 27 | - |
| S10.2 | Necks, lonely copper, spokes | PCB17 | S10.1 | `Design.Boards/` | Cases 17, 28. Memory on the phone. No phone: write « pas essayé sur le téléphone », and the next stop row measures it | - |
| S10.3 | Heat map | PCB18a | S10.1, S9.8 | `Design.Boards/` | Case 29, then 16, 30 | "Pas vérifié" |
| S10.4 | Connector current, supply range, signals | PCB18b | S10.1 | `Design.Boards/` | Cases 15, 20, 26, 31, 32 | - |
| S10.5 | Finish a connection, then all | PCB19; 7 | S10.2 | [U] `Design.Boards/`, `Window/ProposalView.cs` | Case 18 | By hand |
| S10.6 | Motor driver board, window commands only | PCB20 | S10.5, S10.3, S10.4, S9.21 | [T] `Design.Tests/Scenarios` | Cases 12 to 19, 27 to 31 | - |
| S10.7 | KiCad reader and comparison | PCB21 | S9.14, S10.1 | `Design.Boards/Kicad/`, query | Case 21. A cut file is refused | Skip it |
| S10.8 | Robot board, with modules. The robot is the second test robot of S7.14: six legs with two joints, 12 servos. The currents come from S6.5 on the walk K28 | PCB22 | S10.6, S7.15, S6.5 | [T] Project file, `Design.Tests/Scenarios` | Cases 20, 32, and the board passes `CheckBoard`. Cases 21 and 22 only if S10.7 and S9.15 are Done | Board of the motor driver |
| S10.9 | MACHINES STOP 4. First board. He decides alone if he orders it | BIG STOP P3; 12 | S10.8, S8.14 | [TH] Page of the stop, `CrossPlatformProbe.cs` | Score, pictures, list of the supposed values. If rows are left, the reading of section 7 is done and the ledger gives the count of corrected rows | - |

### 8.4 Packages with a number and no place in the order

Each one waits for a thing that only a person can give. No row of the lanes needs one of them. Data: `lane/parked.js`.

| No. | Package | Source | Needs | It waits for | Files | Until then |
|---|---|---|---|---|---|---|
| B16.7 | Package for the Mac | sheet, B16.7 | B16.6 | A person with a Mac, and his yes to a new component (the Vulkan layer). Proof: the first guide on a real Mac | `eng/publish/macos/` (new), `eng/notices/` | « Pas encore pour Mac » |
| B16.19 | ChatGPT and Gemini, with a sign-in page | sheet, 3.9 | B16.18 | His wish | - | The Claude app |
| B16.20 | The phone as a window on the project of the PC | sheet, 3.1 | B16.18 | Its own sheet, and his word: it opens the local network | - | The assistant on the phone |

---

## 9. Milestones 1 to 15 and the levels

| Milestone of the plan | Rows |
|---|---|
| 1 A right verdict | B1 |
| 2 Everything in the window | B2 |
| 3 Rounds and chamfers | B3 |
| 4 Hollow | B4 |
| 5 Close without screws | B5, with S1.2 and S1.3 for the catch |
| 6 Ribs and patterns | B6 |
| 7 Ready to make | B7 |
| 8 Box 1 | B8 |
| 9 Pull the shape | B9 |
| 10 Box 2 | B10 |
| 11 Screws and catalogue | B11 |
| 12 Materials and strength | Materials: B5.4, B7.1. Bars and plates: S1.2, S1.3, S4.1, S4.2. Whole part and proof with the clamp: S8 |
| 13 Motors and springs | S2, S3 |
| 14 Scene and simulation | Held robot: S4.3, S4.4. Ground and walk: S7 |
| 15 Other ways to make | B15 |
| No milestone: tools that the map promises | B17 sizes and shapes, B18 colour, B19 STEP file, S11 two joints |
| No milestone: other people, assistant on the phone | B16 |
| Step 7, electronics and control | S5, S6 |
| Step 11, own printed board | S9, S10 |

| Level of the calculation | Rows |
|---|---|
| 1 and 1 bis | S1, S2 |
| 2 | S2, S3, S4.3, S4.4 |
| 3 | S7.1 to S7.8 |
| 4 | S7.9, S7.10 |
| 5 | S8 |
| 6 | S7.14 to S7.17 |

| Test object | First row | Complete at |
|---|---|---|
| Box with a sliding lid | B5.0 | B8.2 |
| Hinge box | B5.0 | B7.11 |
| Handle for bits | B7.5 | B9.10 |
| Wall rail in two halves | B7.4 | B11.22, strength in S8.14 |
| Small clamp | B11.0 | B11.22, strength in S8.14 |

---

## 10. Contradictions and decisions

The column "They say" gives the old texts. The copies in this folder are corrected.

| # | Places | They say | Decision [AGENT] |
|---|---|---|---|
| 1 | `annex.md` 12; `pieces-reliees` | C0 to C9 against M1 to M21 for the same work | One set of rows: C0 = S1.1, C1 = S1.0, C2 = S2.3, C3 = S2.4 and S2.5, C4 = S2.6, C5 = S2.2, C6 = S2.7, C7 = S3.1 to S3.3, C8 = S3.4, C9 = S3.7 to S3.10 |
| 2 | `annex.md`, C-bar; `resistance` S20, S21 | The bar two times | S1.2 and S1.3. They come right after S1.1, because B5.5 needs them |
| 3 | `annex.md` 9; `nervures-fabrication` 7.5 and M7-23; `vis-montage` 6.13 and C20; `sol` K44; `resistance` A3 | Three catches for box 1: a short tongue, a longer tongue, two side arms | `objects.md` section 3 wins: two side arms, opening at most 12.5 N. Filling not known: hold at least 0.188 N for a lid of 0.184 N, so "ça dépend" and the app asks how he prints. Printed full: 0.498 N, "bon". The good file of box 1 says "Rempli à fond" |
| 4 | `resistance`, CHOICES and A3 | Two sizes of a tongue in one sheet | `objects.md` section 3 |
| 5 | `nervures-fabrication` M6-4; `annex.md` C9; `electronique` EL-09; `circuit-imprime` PCB8b | Five packages build the movable card | One time: B2.3. Milestone 1 uses the present panel |
| 6 | `annex.md` C9 and `electronique` 2.7 and `sol` 5 (session only); `pieces-reliees` M14 and `resistance` A8 (a file) | Where a result lives | One store beside the project: B2.2. Motion and strength write each result. Ground and electricity write only a kept run. Never in the log |
| 7 | `nervures-fabrication` 7.3; `pieces-reliees` 6; `resistance` A8; `electronique` 2; `vis-montage` 4.1 | Two records with the name `SheetValue` and other fields, `LowHigh`, and four stores of sheets | One value and one store of sheets: B2.1. Fields: name, value or text, low, high, unit, condition, state, source, date |
| 8 | Same sheets, and S23, M10, S10a, EL-06 | Units added four times, "time" and "duration" | All in B2.1, one time. The name is "time" |
| 9 | `nervures-fabrication` 7.4; `autres-fabrications-et-air` 3, 4 | `Design.Core/Making` against the project `Design.Making`; `SetMaking` against `SetBodyMaking`; `CheckMaking` two times | The project starts at B7.2. The record is `MakingRecord` (B2.1). The commands are `SetBodyMaterial`, `SetBodyProcess` and `SetBodyStock`. B15.1 adds optional fields. One query |
| 10 | M7-6, B11.21, PCB15a; B11.8, 15b-3, EL-17 | Three writers of ZIP, three of CSV | ZIP: B7.6. CSV: the first of B11.8 and S5.16 makes it. The others use them |
| 11 | `sol`, S0 | A test project `Design.Mechanics.Tests` | A folder in `Design.Tests`. A new test project changes the workflow and the counts |
| 12 | `pieces-reliees` M3 | The probe changes at M3, but a changed probe needs the phone | Group H in section 5 |
| 13 | `annex.md` 12; `pieces-reliees` 3.7 and 6 | Error ratio 14 to 18 against 3.6 to 4.4. A turn as cosine and sine against degrees as a text | The sheet wins on both. Its decision text gives the exception to rule 2 of `CLAUDE.md`: an angle of an order never places geometry |
| 14 | `annex.md` C0; `autres-fabrications-et-air` 14; `pieces-reliees` 7 | Three forms of the place for the air | One form, in S1.1. The proof with a wind source is in S2.4. D0 and A1 are the same propeller: section 12 |
| 15 | `pieces-reliees` M12, M15; `sol` S10a, S10b | Two queries for a motion and two records for a held body | One query, `CheckMotion`, in the runner of B2.2, from S3.6. The list `HeldBodyIds` of the motion, from S3.3 |
| 16 | `autres-fabrications-et-air` 12 | Touch targets of 44 | 48 (`screens.md` C42) |
| 17 | `annex.md` 10 | "A part of 257 mm is refused on a plate of 256 mm" | 257 x 120 mm. A part of 257 x 100 mm fits when it is turned |
| 18 | `autres-fabrications-et-air` 0 and 15b-1 | Material sheets of milestone 12 | Milestone 7 makes them: B7.1 |
| 19 | `circuit-imprime` | Two big stops | One, S10.9. S9.21 is only shown |
| 20 | `annex.md` 1 | CalculiX and KiCad named later, each on its own line | All three in the go message. He already said yes to the judges (Q53) |
| 21 | `annex.md` 9, 11 | If he is absent at boxes stop 1, only 6, 7 and a part of 9 go on, then only the calculation | B11 and B15 also go on: they need nothing from his trial (Q62 A). B8 and the window of B9 wait |
| 22 | `annex.md` 9 | 5e before the stop, but it does not hold it | B5.10, right after the stop |
| 23 | `electronique` 1.9 | After the first stop of the lane | S5.0 to S5.11 start before it, while S3.6 waits. The sheet permits EL-01 to EL-05. The rest needs only S3.2 and the common blocks |
| 24 | `forme-libre` package 2; `circuit-imprime` PCB1; `electronique` rule 1; `resistance` | Cases with no package that writes their answers: C20 to C27, C34, C36; board cases 12 to 14, 21, 22, 33; electricity E5 to E7; strength 23 to 39 | New or larger answers rows: B10.0, S9.0, S6.0, S8.0 |
| 25 | `five/ordres.txt`, `five/ecrans.txt`; `pieces-reliees` M16 to M18 | No package makes the window of the orders, nor the column "Programmer" | New rows S3.8 and S6.1 |
| 26 | `plan.md`, jalon 12; `resistance` | "Le serre-joint dit quel effort il supporte", but no package proves it | New row S8.14 |
| 27 | `annex.md` 0, 5, 7 | F1 to F4 had no answer yet | He said yes to all four on 2026-12-23 (Q71 to Q74) |
| 28 | `screens.md` 3; `docs/adr/0026`, 0029, 0138, 0166 | Gestures of the app today against the new ones | New row B2.8 |
| 29 | `resistance` A4 (E low 1245) and a draft (1161); `faits-a-confirmer` 3.2 | A mean, or a mean minus one deviation, as the low side of the PLA | 893 MPa, 23.0, 14.8 and 10.6 MPa for a filling that is not known. A mean is never a low side: `registry.md` 11.3 |
| 30 | `objects.md` 3 (1.43 times is "bon"); `faits-a-confirmer` 3.2 C (0.89 times on the old tongue) | How much margin a "bon" needs | One rule, `registry.md` 11.3: 1.2 times when the deciding low side was measured on another object than his. The numbers of the old tongue left the plan |
| 31 | `faits-a-confirmer` DAT-106 to DAT-110 | Cases of the front tongue with the name "box 1" | Calculated again for the two side arms |
| 32 | `plus-de-formes`, `step-couleur-liaisons`; this file, old section 11 B | B17.5, B17.6 and B17.7 for colour, STEP and joints, or new blocks | B18, B19 and S11. B17.8 to B17.19 are for the shapes. B17.5 to B17.7 are never used |
| 33 | `step-couleur-liaisons` 6; group H | May B19.12 and S11.8 change the probe? | Yes, one time each, and B17.16 too. They are proof rows on both devices, as B11.22, B15.16 and S7.17 |
| 34 | `plus-de-formes` 1 | Named sizes and sketch tools directly after boxes stop 2 | After B11: section 1 gives the reason |
| 35 | `installation-et-assistant-tel` | B16.5, B16.8 and B16.11 need his signing key (the name is decided, Q75 A). B16.7, B16.19 and B16.20 need a person or his wish | The first three stay in the lane and nothing else needs them. The last three are in 8.4 |
| 36 | `step-couleur-liaisons` 2.9 | Free surfaces of a STEP file: he said A on 2026-12-24 (Q76) | B19.11 is in the lane, before B19.12. If it fails, the app says « Forme incomplète », names the part, and B19.12 starts |

---

## 11. What is not ready

**A. Needed before the go**

| What | Rows that wait | Who |
|---|---|---|
| The mock-up tried by him, corrected, frozen | Each row with the letter U after B1.6 | **Done on 2026-12-24** [HIS, Q80 yes]. It is the model of the new window. A detail of a screen can change at each big stop |
| Folder with copies of his old projects | A part of P0.273 | He. **Not named yet** |
| The line "Decisions" of the go message | Each row that changes a decision and does not only add data | **Given on 2026-12-24** (ADR-0289 item 7) |
| Pages that the mock-up does not draw: wiring, board, floor, catch, player of the assembly | S5.8, S9.9, S7.13, B5.7, B11.19 | **Ready.** `drawings/dessins.md` and ten pictures (PC and phone). Pictures only, not tried by hand. `screens.md` wins if they disagree. The result is shown at the next stop |

**B. Promised in the plan, but no sheet.** Nothing. The nine functions of this list have their sheets since 2026-12-24: `installation-et-assistant-tel` (B16), `plus-de-formes` (B17), `step-couleur-liaisons` (B18, B19, S11). Another agent checked each sheet. Their packages are rows of section 8.

**C. Can start, with a first step inside the row**

| Row | What is absent | First step |
|---|---|---|
| B1.0 | Nothing: each cell was read in the standard and in one more table | A second agent reads 20 cells again |
| B1 to B5 | The cut and the main files are here. The exact names of new records and commands are not | `registry.md` gives the names. A new name goes into it in the same commit |
| B5.1 | Measured on v0.624: the sharp box 1 needs 59,714,976 tests, the limit is 100,000. The faster method was tried by a script only (73,834 tests, `annex.md` 9, 5a), not in C#. The hinge box needs about 135,704 products in the rule of the prism (estimate) | Count again with the method, before a change of the limit |
| B5.11 | The method was tried by a script only (103 cells and 52 ms for the hinge box, `annex.md` 9). Today the engine needs hours | Write the method, then compare its counts with those of the annex |
| B11.2 | Rows 22, 24 and 25 of `faits-a-confirmer` 3.1 have one table only: smallest key depth of ISO 10642, washers, head of ISO 4017 | They stay "unconfirmed". Such a value never gives "bon". An unconfirmed value decides when the word would change without it. So case C16 at 400 N is "pas vérifié" until row 24 is confirmed or typed |
| S2.7, S8.9, B6.2, B9.7, B11.1 | No speed was measured in C# or on the phone. All speeds come from Node.js on the PC | The row measures first and corrects the limits |
| P0.282 | The CalculiX archive was not opened, and the maker gives no checksum | The row writes the checksum of the first download and looks for the program that prints 2.24 |
| P0.283 | The cause of the failed start on the emulator is not known. It was seen one time | The row reads the logs of the failed run, then repeats the start |
| B19.4, B19.5 | The common edges of round faces are designed, not tried. The door from an asset to the solid comes from B10.1 | The row tries the 11 samples first |
| S11.5 | The count of cells of a travel with two movements comes from a rough trial | Measure JNT-14 first |
| S10.8 | The battery of the robot | The sheet gives a default: two LiFePO4 cells. The robot is the second test robot: six legs with two joints, 12 servos |

---

## 12. Later, not in this order

- Air: the propeller (D0 = A1), the drag of simple shapes (A2), the full calculation (A3). First step of the drones. Its place is kept in S1.1.
- An arm that helps to assemble: ARM.1 and ARM.2 of `vis-montage`.
- A real motor beside the calculated curve (step 8 of the plan). It needs a bought motor, so it needs his yes. No sheet.
- The diagram for KiCad (PCB23). Drawing with a brush. 3MF. Closed loops of joints. Machine control.
- The three packages of section 8.4.

---

## 13. How this was checked

- The data files give the tables. A script checks them: no double number, each need exists, no row needs a parked package, no row of a list needs a later row of the same list, and a play of the four lanes with the locks of section 5 (without the letter R) and with P0.286 alone ends with no blocked row. Script: `lane/check.js`. Last run on 2026-12-24: 348 rows, no fault, 105 steps. `lane/render.js` takes the numbers of the play from this script, so they are never typed by hand.
- The play gives each row the same length. This is not true in reality. It proves the order, not a duration.
- The file paths of groups D, P, H, G, J, U, V, X and T exist in the repository today. The paths with "(new)" do not.
- The addresses, sizes and checksums of the downloads were read two times on public pages. Nothing was downloaded.
