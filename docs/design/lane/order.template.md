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

There are {{ALL}} packages: {{NB}} in the lane of the boxes, {{NS}} in the lane of the calculation. One was done before the go (P0.270). The other {{TODO}} are the work of the run, with the rows that came after the go. Three more packages have a number but no place: section 8.4.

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

A script played the four lanes, one row at a time, with the locks of section 5 (without the letter R) and with P0.286 alone. No row uses a thing that a later row makes. No row was blocked. It needs {{STEPS}} steps, and two lanes need {{TWO}}. The last row of the list is at step {{LASTS}} for the calculation and at step {{LASTB}} for the boxes. In {{IDLE}} of {{PLACES}} places a lane had nothing to take. The cause is most often the letter U, the files of the window.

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

{{LEAVES}}
### 5.2 No case that fits only one object

A rule, a number or a name never depends on one object, one printer, one material or one phone. The review of 2026-12-24 found no such rule in the code. It found narrow places, and each one has a row: size of a cone and a ball (B2.16), order of assembly in six directions only (B11.10 and the case C10 of its sheet), the name "print" in a general check (B1.2), fixed limits of a calculation (P0.275, B5.1). A limit that is reached gives "pas vérifié" and its name.

---

## 6. Gates that can stop the run

Read in the repository at d617d28f, before the go. "Today" is the fact of that day, and P0.270 and P0.271 changed some of these places since then. "Rule" is the decision for the run.

| Gate | Today [READ] | Danger | Rule |
|---|---|---|---|
| Codebase review | `CodebaseReviewGateTests.cs`: red when **more than 30** product milestones follow the last review (15 until ADR-0823). Since P0.271 it counts the phases of the letters R, K, V and P, and the rows B and S of this file. The expression is `ProductPhase` in this gate, and `check.js` has the same one | A row `.0` and a row `P0.nn` do not count. One milestone already counts after the last review: R34 (v0.621) | Keep 30. Start the review when **{{REVAT}}** are counted, because the other lanes add rows while it runs: in the play at most {{MOST}} are counted when a review ends. With R34, the first review starts after the 22nd counted row of this file. The lane that merges the {{REVAT}}th counted row does the review as its next task. It takes the lock `review` first. In the play this gives {{REV}} reviews |
| Decisions of a task | `TaskGovernanceGateTests.cs`: `governed-by` = exactly the decisions whose files meet `writes` | A decision of another lane makes each waiting task file red | No task file in advance. Calculate it again after `main` is taken |
| Acceptance of a decision | `docs/templates.md` ("The owner accepts each change to a section") and `docs/adr/README.md`: the owner accepts each new decision and each change of a decision | About {{ADR}} rows write a decision. Each one would wait for him | [HIS: Q71 A] For data that is only added: another agent accepts when each test project opens with the same drawing. [HIS, by the go: line "Decisions" of section 3] During the run, another agent accepts each other new or changed decision when it breaks no promise of the charter, opens each old project with the same drawing, and adds no external component. When two decisions, or a decision and the code, disagree: take the choice that gives fewer "bon", write it in the decision, put it in the list for him. The owner alone still decides when the form of the saved files, the result of an old design or the role of the agent changes (charter, "How to decide", rule 2). The go message accepts the three changes of B16.2 (0223), B16.13 (0019) and B16.15 (0220). A decision that touches no saved data does not wait for P0.273. A decision that adds saved data waits for P0.273, because `CLAUDE.md` asks for the test of the old projects. P0.271 changes the texts. The list goes on the page of the next stop |
| Decision with no test | `AdrGateTests.cs`: at most 1 decision that no test holds | The second one is red | Each decision names its test |
| Stop and ask | `CLAUDE.md`: stop when the public shape of `Design.Contracts` changes | Each row with the letter D would stop. It also stops when two decisions disagree, or a decision and the code | P0.271 writes the exception of Q71 A and of the row above |
| Write set | The judge comes from `main`. It reads each commit of a branch. A gate file must be named exactly. A Done task permits nothing | A wrong commit stays red, also after a correction. A new rule of the judge helps only after a run of `main` that holds it passed the job of the write set | Check before each commit. After a wrong commit, make a new branch from `main`. P0.271 merges alone, before each row that uses it |
| Created file of a Done task | `WriteSetGateTests.cs`: a file that a Done task names under `create` exists | A row that deletes or renames this file makes the gate red | The same row corrects the `create` list of each task that names the file, or deletes this Done task. It names the task file in its `writes`. A file that one row makes and removes is under `modify` |
| New gate class | `eng/repo-gates` compiles each file `Design.Tests/Governance/*GateTests.cs` | A class that uses a type of the engine does not compile there | A new class there reads files as text and uses no type of the engine. It has its row in `docs/templates.md` section 5 |
| Contracts and decisions | A commit that changes `Design.Contracts/` changes `docs/adr/` too | Red commit | Put both in one commit |
| Tests | `eng/count-tests.js` compares the names; no file holds a number (ADR-0886) | A branch that removed a test fails without its field | Put the line that the tool prints in the task file. Never declare a removal that is not a decision |
| Register | `RegisterGateTests.cs`: at most 15 open entries. A passed due date makes **each** build red, in each lane. A risk lives 30 days, a question 90, a debt 180. One extension | A run longer than 30 days with an old risk | At most 10 entries, and section 2, "The register". Look at the dates at each start. A question for him is a "question" |
| Diagnostic codes | A new code is in `docs/diagnostics.md` in the same change. At most 1 reserved code | Red | Same commit |
| Time of the tests | A job "Gate" stops at 30 minutes for now (P0.534). One test longer than 5 minutes is stopped. `Design.Tests` needs about 20 minutes of processor time on 3 or 4 cores | {{ALL}} rows add tests | One row adds at most 5 s to the job on Linux, and a test above 3 s goes in `eng/quick-check/slow-tests.txt`. Longer cases run in the program `eng/long-cases/` (S7.0 makes it), on the PC, before the merge of the row and at each stop. The row commits its numbers, its time and the commit. Measure at each review. Above 12 minutes: a row makes the tests faster first |
| Pipeline | 7 jobs for each push to `main` or to a branch `ci/<name>`: Gate on 3 systems, Android app, emulator, comparison of the hash, write set. A push to another branch starts nothing. No merge waits for a run (ADR-0290). While one run goes on, only the newest push waits | {{MERGES}} merges. A red run can hold several merges | Read the run of the newest commit. To find the merge with the fault, look at the job that is red, then at the merges since the last green run |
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
| Machines 1 | S3.12 | {{MA}} | Finds why the carriage is late. Puts a motor on a joint of his own project | S4.1 to S4.3, S5, S6.0 to S6.7, S7.0 to S7.16 |
| Boxes 1 | B5.9 | {{BA}} | Opens and closes the two boxes, on PC and phone | B6, B7, B9.0 to B9.5, B9.8, B10.3 to B10.5, B11, B17.0, B17.18, B15 |
| Machines 2 | S6.8 | {{MB}} | Connects battery, card and motor. "Arrête quand le capteur touche" | S7.0 to S7.16, S8 |
| Boxes 2 | B8.2 | {{BB}} | Opens and closes box 1 in the app, reads the verdict of the catch, notes what is missing. No print is asked | B9, B10.3 to B10.5, B11, B18, B17.0, B17.18, B15 |
| Machines 3 | S7.17 | {{MC}} | Makes his robot walk on a normal floor and on a slippery floor | S8, S11, S9, S10 |
| Boxes 3 | B10.6 | {{BC}} | Pulls his own box 2. No print is asked | B11, B18, B16, B17 up to B17.19, B15 |
| Machines 4 | S10.9 | {{MD}} | Looks at the first board. He alone decides if he orders it | End of the run |

The column "If he is absent" is a summary. The needs of the rows decide, and `lane.js next` applies them.

**No print is asked of him** (his answer to Q78, 2026-12-24: he does not print if he does not need to). The calculation and the simulation give the verdict. If he prints on his own wish, B8.3 or B10.7 records the result.

**Read the rest of the plan again at each visit** (his answer to Q79, 2026-12-24). Before the message of the visit, a fresh agent reads the rows that are left against the code of that day. The lane whose stop is the last one of its group does this, one time for all lanes. It corrects the rows that are wrong, runs `check.js` and `render.js`, and writes in the ledger what changed and the count of corrected rows. It asks him only if his goal, his taste or his money is concerned.

**The mock-up is the model of the window** (Q80), **and `screens.md` wins** where the two disagree (`screens.md`, head).

**When a stop row is Done, and where his visit is written** (review of 2026-12-24). A stop row is Done when its page is merged: the score, the pictures, the questions. His trial is a second fact. The session that gets his answer runs `lane.js visit <stop> <date> <words>`. It writes `visits.json` in the folder of the locks: the stop, the date, his words. `lane.js next` holds each row that needs a stop row until `visits.json` names that stop; `check.js` plays almost the same rule (the column "If he is absent"): it also leaves out the stop rows themselves. The file `parked-rows.json` holds the rows that wait for his key or for a print of his own wish. A row that failed two times is in the folder of the locks, and `lane.js status` prints it. A restarted session reads this file first. The reading of Q79 is a task with a repair number; it takes the lock `plan` for `docs/design/lane/` and `docs/design/order.md`.

**{{VISITS}} visits, not seven.** In the play the stops come in groups: {{GROUPS}}. So: a lane that reaches its stop writes its page and continues. Send one message for the stops of a group when the last one is at most {{VISITGAP}} steps away in this play. If not, send it now.

**Without any visit,** {{ABSENT}} of the {{TODO}} rows can still be done: {{ABSENTB}} for the boxes and {{ABSENTS}} for the calculation. B16, B18, B19 and S11, S9 and S10 without their answers rows, and most of B17 wait for a visit, because their rows start after a stop.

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

{{P0}}
### 8.2 Lane of the boxes

{{B}}
### 8.3 Lane of the calculation

{{S}}
### 8.4 Packages with a number and no place in the order

Each one waits for a thing that only a person can give. No row of the lanes needs one of them. Data: `lane/parked.js`.

{{PARKED}}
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

- The data files give the tables. A script checks them: no double number, each need exists, no row needs a parked package, no row of a list needs a later row of the same list, and a play of the four lanes with the locks of section 5 (without the letter R) and with P0.286 alone ends with no blocked row. Script: `lane/check.js`. Last run on 2026-12-24: {{ALL}} rows, no fault, {{STEPS}} steps. `lane/render.js` takes the numbers of the play from this script, so they are never typed by hand.
- The play gives each row the same length. This is not true in reality. It proves the order, not a duration.
- The file paths of groups D, P, H, G, J, U, V, X and T exist in the repository today. The paths with "(new)" do not.
- The addresses, sizes and checksums of the downloads were read two times on public pages. Nothing was downloaded.
