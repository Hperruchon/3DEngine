# CLAUDE.md

You work in a 3D Engine solution. This file gives your position and the rules that each session
must know. `docs/INDEX.md` gives the purpose of each file. `docs/CHARTER.md` gives the purpose, the
ten promises and how to decide. `docs/fr/ou-on-en-est.md` gives the present stage. `docs/limits.md` gives what the project does not do now.

## Language

Write all documentation in Simplified Technical English (ASD-STE100). Write session replies in the
same language. The rules are:

- Write short sentences. Use a maximum of 20 words for an instruction. Use a maximum of 25 words
  for a description.
- Give one instruction in one sentence.
- Use the active voice.
- Use the present tense if you can.
- Do not use contractions. Write the two words in full.
- Do not use idioms, metaphors or slang.
- Use the same word for the same thing each time.
- Use "must" for a requirement.
- Use a vertical list for a sequence of steps.
- Use a maximum of three words in a noun cluster.
- Define an abbreviation at its first use.

Write for a reader who is not you. The owner reads the work three months later.

The pages in `docs/fr/` are for the owner and are in plain French. `README.md` is in French and in English.

A search with ripgrep does not read `tasks/` or `docs/reviews/` (`.ignore`). Name the folder in the search when you need a record.
The old records left the repository. `docs/INDEX.md`, section "The old documents", gives the commit that holds them.

## Workflow

A session starts in this order:

1. Read this file.
2. Read the last entry in `docs/CURRENT-STATE.md`. It is the authority for "does X exist".
3. Take your lane: `node eng/lane/lane.js take B`. The lanes are B, B2, S and S2. Then take the first row of your lane that
   `docs/design/order.md`, section 2, permits. `node eng/lane/lane.js next B` prints it. A session with no lane takes a
   free lane first: `node eng/lane/lane.js take <lane>`. If no lane is free, it takes no row.
4. Read the ADRs in `governed-by` of that task. Do not read the other ADRs.
5. Read `docs/CHARTER.md` and `docs/limits.md` when you do not know if a request is in scope.

The owner said on 2026-12-24 that the plan is finished, and he gave the go (ADR-0289). `docs/design/order.md` gives the
order of the rows, the four lanes and the rules of the run. Two sessions never work in one lane: before each commit, each
push and each merge, run `node eng/lane/lane.js mine <lane> <session>`. If it fails, stop at once.

The charter says if you can act. This file says where. The relevant ADR says how. The ledger says
what exists. Find the minimum information.

A session ends only in these conditions:

- `docs/CURRENT-STATE.md` has a new entry. An entry of the ledger is permanent, with two exceptions that the owner gave on
  2026-12-24: the rename of P0.286 changes old names in old entries, and a cleaning row removes old entries. Git keeps each
  one. To correct an entry, add a new entry.
- The status in the task file agrees with the work.
- The build passes and the tests pass.
- You registered each new diagnostic code.
- You put each open question in `docs/register.md` with a date and a time limit.
- The task reviewed its own diff before the merge, and its block "Method" has the line "Self-review:".

A codebase review is due when more than thirty product milestones (tracks R, K, P and V, and each row B or S of
`docs/design/order.md` that does not end in `.0`) follow the last review, or when the owner
asks for one. The build fails when it is late. A medium or low finding gets no task of its own. The section "Findings of the previous review" of the last review lists each open finding. A task
that changes the file of an open finding corrects it. `docs/templates.md`, section 7, gives the form and the
order of its findings. When evidence shows that the charter, a limit or
the plan needs a change, report it to the owner. Do not change the charter or a limit without the owner.

An old record cites an objective or an anti-objective by its number. `docs/INDEX.md`, section "The old documents",
gives the commit of the table of their new places.

## Authority diagram

```
Design.Contracts             Client.Core
(design truth)               (render-side scene kernel)
     │                              │
     ▼                              │
Design.Core                         │
(CommandBus, Document,              │
 events, queries)                   │
     │                              │
     └──────────────┬───────────────┘
                    ▼
                 Clients
    Design.Cli, Design.Api.Http.Server, Client.Desktop, …
```

`Design.*` is the authority for design truth: the commands, the queries and the events that
operate on the Document. `Client.Core` is the render-side scene kernel. The two kernels do not
reference each other. A host that draws subscribes to `Design.Core` events and projects them into
`Client.Core` state (ADR-0009). `Design.Tests/Governance/DependencyDirectionGateTests.cs` holds
each dependency rule.

`Design.Kernel` is the owned kernel of identity (ADR-0057). It is on the design-truth side and
references no project. `Design.Core` references `Design.Contracts`, `Design.Kernel`, `Design.Values` and the calculation
blocks (ADR-0058, ADR-0295). `Design.Values` holds the values, the units and the verdicts that the calculation blocks share.

The topology is the hybrid topology of ADR-0019 (TASK-0038, TASK-0054). `Design.Api.Http` is the
surface library: a host mounts the HTTP and WebSocket surface on a document session that it owns. Two
hosts mount it: the program `design-api-http` (`Design.Api.Http.Server`) and the desktop host
`Client.Desktop`, on 127.0.0.1 only. The surface library references `Design.Core` and `Design.Contracts`
only, and each client may reference it. Engine code knows nothing about HTTP and nothing about
processes.

## Determinism rules

A replay must give the same result on each supported platform: win-x64, linux-x64, osx-arm64 and android-arm64.
Promise 6 of `docs/CHARTER.md` gives the property, and `docs/limits.md`, section "The platforms", gives the proof of
each platform. These rules keep it.

The operations `+`, `-`, `*`, `/` and `sqrt` give one correct result on each platform. Code that uses
only those operations and comparisons is safe.

1. Do not call a transcendental function in code that writes to the log. This covers `Sin`, `Cos`,
   `Tan`, `Atan2`, `Asin`, `Acos`, `Exp`, `Log`, `Pow`, `Cbrt` and each `MathF` equivalent. The
   documentation for `Math.Pow` states that the result can differ between operating systems and
   architectures. `MathF` is worse, not better.
2. Do not store a rotation as an angle. A command records a matrix or a quaternion. If the interface
   uses degrees, the client computes the sine and the cosine, and the command records those numbers.
   Exception: an angle that is an input of a calculation, such as an order of a motion, is a decimal text in degrees
   with its full turns. It never places a body (ADR-0808).
3. Do not call `Math.FusedMultiplyAdd`. A documented defect gives an incorrect result on hardware
   without FMA3 support.
4. Do not call `MultiplyAddEstimate`, `MinNative`, `MaxNative`, `ShuffleNative` or
   `ConvertToIntegerNative`. Their guarantee covers one process only.
5. Do not ship a 32-bit x86 runtime identifier. This is a condition for determinism, not a packaging
   preference.
6. Do not put a tessellation in the Document. A tessellation is presentation. See ADR-0007.
7. Parallel runs are permitted. Each run is serial, its result is stored by its run number, and no sum depends on
   the order (ADR-0811).

`Design.Tests/Governance/DeterminismCallGateTests.cs` scans for the calls of rules 1, 3 and 4,
for the runtime identifier of rule 5 and for the parallel work of rule 7. Rules 2 and 6 need judgement.

## Diagnostic codes

Add each new `E-`, `W-` or `I-` code to `docs/diagnostics.md` in the same change. Do not remove a
code. Do not change the meaning of a code. Each code has a namespace.
`Design.Tests/Diagnostics/DiagnosticsRegistryGateTests.cs` reads each `Design.*` project.

## Stop and ask

Stop work and ask a question in these conditions:

- You must change the public shape of `Design.Contracts/**`: a new required field, a new name, a
  removed field, a new meaning for a field, a new event kind. A change needs an ADR in the same
  commit. The charter gives one exception ("How to decide", rule 2): information that is only added to the
  saved files does not need the owner, if each test project still opens with the same design and if
  another agent has reviewed the ADR. Put it in the list for the owner at the next big stop. The exception
  needs the test that opens the set of kept old projects. Until that test exists, ask the owner. If an old
  project changes, does not open or loses information, the owner decides.
  The go of 2026-12-24 gives a second exception for the time of the run (ADR-0289): another agent accepts each other new or
  changed decision, if it breaks no promise of the charter, if each old project opens with the same design, and if it adds
  no external component. The owner alone still decides when the form of the saved files, the result of an old design or the
  role of the agent changes. Write each such choice in `docs/fr/choix-faits-sans-toi.md`.
- You must add a diagnostic code, but you cannot register it in `docs/diagnostics.md`.
- The change alters replay determinism or the event order, an ADR is not clear about them or about serial
  commit, or two ADRs disagree. During the run, two ADRs that disagree on another subject do not stop the work: follow the
  rule of the last item of this list.
- The change crosses the authority boundary. An example is a client that reads internal state.
- A decision and the code disagree. Report both. The owner says which one is correct. Then the same
  task corrects the other. During the run, do not wait: take the choice that gives fewer results "bon", write it in the
  decision, and put it in `docs/fr/choix-faits-sans-toi.md` (ADR-0289).

A false statement about the repository is not a decision. Examples are a path that does not exist
and a count that is wrong. Correct it in the task that finds it, and say so in the ledger entry.

## Method

Each rule here came from an error in an earlier session.

- Read a file before you cite it. A statement in a prompt, or a copy of a file in your context, is
  a lead and not evidence. Report what you did not verify.
- While you work, run the tests for the file that you changed. Before each merge, and before a commit that ends a task, run the
  quick check and the write-set check:

  ```bash
  dotnet run --project eng/write-set-check -- --staged --task TASK-nnnn &&
    node eng/quick-check/quick-check.js
  ```

  The first command judges the staged change against the write set of the task, and `&&` stops the
  block at its failure. The second command builds, then it runs each gate and the tests that the change touches, at the same time.
  Another agent reviews a change of a calculation that can say "good", of a gap or a clearance, or of the form of the saved
  projects, one time (ADR-0824). Another change needs no such review. Merge when both commands pass, and after the review if the change
  needs one. Do not wait for GitHub (the owner, 2026-12-24; ADR-0290).
  GitHub runs each test on three operating systems and on the emulator after each merge. `.github/workflows/ci.yml` lists
  its jobs. This run is the proof on the other systems: read the last complete run before the next merge, and repair a real fault
  first. Report a local result as local.
- For each row, the minimum is a short task file and a short ledger entry. Write an ADR only for a real choice
  (ADR-0614).
- For a calculation that can say "good", plant faults and watch a test fail, at most two in a row. Another change needs no
  planted fault (ADR-0824). A change of a gate is the exception: a later item of this list gives its rule.
- Most of the work of a row is its code. Write one test for each line of the acceptance, with its cases in one table. The tests
  of a row are not longer than its code (ADR-0824).
- Run a command chain with `set -o pipefail`. A chain that ends in `tail` reports the exit code of
  `tail`.
- Count warnings with a clean build: `dotnet build 3DEngine.sln --no-incremental`.
- An absent tool gives an empty result, and an empty result is not evidence. Write a script in
  Node.js.
- When you change a gate, first inject a violation that no other rule permits and watch the gate
  fail. Then show what catches the violation after the change.
- End each commit message with the trailer line `TASK-nnnn`. The write-set gate reads it. Put one
  topic in one commit. `docs/templates.md`, section 3, gives the form.
- Do not do work outside the write set of the active task. Do not improve a thing that nobody asked
  you to improve; if you find a different problem, add a register entry.
- Do not leave code or a document that nobody uses: remove it in the same task. `UnusedGateTests` also refuses code that only a
  test uses (ADR-0292).
- Do not add an abstraction for a requirement that does not exist, if a later change can add it at
  a low cost. Add a property now if a later change must rewrite the log, rewrite each command
  payload, or migrate each saved document. Give the reason in an ADR.
- A new command changes no host. `DispatchSurfaceGateTests` fails when a host names a command or a query (ADR-0016). A
  command has its handler in `Design.Core/Commands/` and its line in `Design.Core/Hosting/HandlerCatalog.cs`. It can also
  change its contract, its records, its tests and its documents.
- The quality limit for work by an agent is higher than for work by a person. If the owner cannot
  understand the work well enough to keep it, the work failed.
- A rule in text only is a rule that an agent will break. Prefer a compile error, then a test, then
  a step in continuous integration, then text. `docs/templates.md`, section 6, gives the rule for
  rules.
