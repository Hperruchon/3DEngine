# Roadmap

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

This document holds each track and each phase. A phase here is a candidate. When you select a phase,
it becomes a task in `tasks/`. The `status` field in the task file is the authority for the question
"did this phase ship". This document is the menu. It is not the ledger.

When a phase ships, add its line to "Shipped". Give the version and the task identifier. A phase
that is not in "Shipped" is pending.

`docs/CHARTER.md`, section "How to decide", says how a request enters this document: a clear order of the owner is
sufficient. An idea of an agent stays one line until the owner agrees.

## Shipped

The rows that were done before v0.598 left on 2026-12-25 (ADR-0293). `git show e4ded768:docs/roadmap.md` gives them. The number of a
row that left is never used again.

- P12 — SetBoxSize and SetCylinderSize rebuild the chain of a box or a cylinder; "Set size" opens from a selected face, and
  the status line says what the edit changed in the overlaps. v0.542, TASK-0558, ADR-0245.
- P0.247 — The gates of the repository and the slowest tests of the engine run on Linux only. v0.598, TASK-0614, ADR-0275.
- P0.248 — The long checks run their long part after the serial section of the session. v0.600, TASK-0616, ADR-0276.
- P0.249 — A command that does not commit releases each solid that its handler made. v0.601, TASK-0617, ADR-0277.
- P0.250 — The result of a query is a reference type, so a failed query gives no value. v0.602, TASK-0618, ADR-0278.
- P0.251 — A read of the session gets a view of the Document that the end of the section closes. v0.603, TASK-0619, ADR-0279.
- P0.252 — The tests of the judge hold a failed read of a test file and the steps of the workflow. v0.604, TASK-0620.
- P0.253 — A run of the relaunch on the S23 Ultra shows the fix of the crash at a start. v0.605, TASK-0621.
- P0.254 — The steps of the phone that waited run by adb on the S23 Ultra. v0.606, TASK-0622.
- P0.255 — The build output of the desktop holds no native file of a 32-bit runtime. v0.607, TASK-0623.
- P0.256 — The answers of the owner on the thirteen questions of the open findings. v0.608, TASK-0624.
- P0.257 — The missing tests of the open findings V84, V246, T209 and T207. v0.609, TASK-0625.
- P0.258 — On main the judge of the write set starts at the last commit that it passed (T32). v0.610, TASK-0626.
- P0.259 — The answers on E84 and V242: a broken journal and the read of the screws. v0.611, TASK-0627.
- P0.260 — The session owns its command bus, and the Document holds it with no static table (E24 part 2). v0.612, TASK-0628.
- P0.261 — The reserved markers IBRepOps and IFeatureIdMap leave Design.Contracts (C1). v0.613, TASK-0629.
- P0.262 — The order of assembly decides a convex prism in a passage before the sweeps (E262). v0.614, TASK-0630.
- P0.263 — The pause of the snapshot of a new subscriber is measured, and the snapshot stays under the lock (P1). v0.615, TASK-0631.
- P0.264 — The buffers of a mesh are in the memory of the device, and the desktop has a measure of its frames (V15). v0.616, TASK-0632.
- P0.265 — A gate follows each value that becomes a diagnostic code back to a registered code (T143). v0.617, TASK-0633.
- P0.266 — The owned kernel builds a body of MakeIndependent from the sketches and the datums at its step (R-0103). v0.618, TASK-0634.
- P0.267 — Each number of the outputs of a command and of the result of a query declares its unit (R-0053). v0.619, TASK-0635.
- P0.268 — The tap of computer use on Reject works, and R-0100 closes as not reproduced. v0.620, TASK-0636.
- R34 — The phone opens a project file through the document picker of Android, saves it with "Save" and "Save as...", and
  writes it at the pause and at the background; R-0056 closes. v0.621, TASK-0508, ADR-0205.
- P0.269 — The first pages for the owner exist, and the documents hold no known false sentence. v0.622, TASK-0637.
- P0.270 — The new charter of one page is in force, with its limits and the table of the old numbers. v0.623, TASK-0638, ADR-0288.
- P0.281 — The charter names no person and no company. v0.624, TASK-0639.
- P0.271 — The owner gave the go: the order of work, the tool of the two lanes and the rules of the run are in the repository.
  v0.625, TASK-0640, ADR-0289.
- P0.290 — The gate of the citations does not read the worktrees of other sessions. v0.626, TASK-0641.
- P0.291 — Two scheduled tasks of the Claude app start the sessions of the lanes again, with `lane.js due`. v0.627, TASK-0642.
- P0.292 — A merge waits for the quick check of the PC, and GitHub runs each test after the merge. v0.628, TASK-0643, ADR-0290.
- P0.272 — The plan, its sheets and the accepted mock-up are in the repository. v0.629, TASK-0644.
- P0.294 — Four lanes work at the same time, two for each list of rows. v0.630, TASK-0646, ADR-0291.
- P0.295 — The triangles of a hole follow a new size of a box or of a cylinder. v0.631, TASK-0647.
- P0.282 — The three programs that check our numbers have a pin and a checked download. v0.632, TASK-1200, ADR-0600.
- P0.276 — A folder starts the desktop with a double click, with no .NET on the PC. v0.633, TASK-1600.
- P0.273 — Projects that v0.622 wrote open at each test with the same design. v0.634, TASK-0800.
- P0.293 — The slow tests that the owner does not want are gone, and small tests hold their rules. v0.635, TASK-0645.
- P0.296 — Five rules make the run fast and stop work that is done two times. v0.636, TASK-0652.
- B2.0 — The expected answers of block B2: the units, five bad data sheets and a thin wall. v0.637, TASK-0649.
- B3.0 — The expected answers of the rounds and the chamfers. v0.638, TASK-0650.
- B4.0 — The expected answers of a hollow part. v0.639, TASK-0651.
- B6.0 — The expected answers of "Répéter" and "Miroir" exist before their code. v0.640, TASK-1201.
- S6.0 — The expected answers of a moving wire and of the power of a motion exist before their code. v0.644, TASK-1602.
- P0.283 — The test of the emulator waits before Back, so Android does not lose the key. v0.643, TASK-1601.
- S5.0 — The expected answers of parts, wires and box exist before their code. v0.642, TASK-1611.
- P0.284 — A gate finds the code and the documents that nobody uses. v0.641, TASK-0648, ADR-0292.
- P0.285 — The old documents left the repository, and `docs/INDEX.md` says where git keeps them. v0.645, TASK-0653, ADR-0293.
- P0.286 — Each project and each class has a name that says what it does. v0.646, TASK-0654, ADR-0294.
- S1.0 — The expected answers of the bars, the catch and the own motion exist before their code. v0.647, TASK-1610.
- P0.280 — The calculations share one project of values, and a gate holds the names of the register. v0.648, TASK-0655, ADR-0295.
- P0.274 — Each step of a saved project records the version of the app. v0.649, TASK-0656, ADR-0296.
- P0.277 — The texts of the window have one file for each language, and the first screen is in French and in English. v0.650, TASK-1603, ADR-0800.
- P0.275 — Each false answer of the present checks has a test that names it. v0.651, TASK-0801.
- S1.1 — Our own calculation has its module, and each force has one form. v0.652, TASK-1612, ADR-0801.
- P0.289 — The new window has a frame and its first piece, and a gate stops the growth of the old window. v0.653, TASK-1604, ADR-0802.
- B1.0 — The expected answers of the gaps, and the table of ranges read in the standard. v0.654, TASK-0658.
- S5.1 — The calculation of electricity has its module, and the wiring has no schematic. v0.655, TASK-0802, ADR-0400.
- P0.287 — One description for each kind of record, so a new kind needs one file and one line. v0.656, TASK-0657, ADR-0297.
- S1.2 — A bar has its laws, with a low side, a high side and a word. v0.657, TASK-1613.
- B1.1 — The function of the gap between two faces is saved, and one table gives its range. v0.658, TASK-0659, ADR-0298.
- S5.2 — The voltages and the currents of a circuit. v0.659, TASK-0803.
- B2.3 — The answer card shows near its part, and a person moves it and docks it. v0.660, TASK-1202, ADR-0601.
- P0.288 — One class for each step that makes a shape, so a missing part does not compile. v0.661, TASK-1203, ADR-0602.
- S1.3 — A lid catch and a clip have their laws, and we have our own sine. v0.662, TASK-1614.
- B1.2 — The app says if the gap of a function is good between flat faces, and what is a wall. v0.663, TASK-0660, ADR-0299.
- S5.3 — Each load and each wire of a circuit gets a word that holds inside the sides of its numbers. v0.664, TASK-0804.
- P0.278 — The messages, the reasons, the steps, the files and the start errors are in French and in English. v0.665, TASK-1204, ADR-0800.
- B2.1 — A project keeps its data sheets, and each body its material and its filling. v0.666, TASK-1205, ADR-0604.
- S2.1 — The motion of linked parts has its small maths, and a solver that refuses a weak system. v0.667, TASK-1615.
- B1.3 — The app says if the gap of a hole and its shaft is good, with the true radius. v0.668, TASK-0661, ADR-0299.
- B2.2 — A result is kept beside the project, and a long calculation can be followed and stopped. v0.669, TASK-1206, ADR-0605.
- P0.500 — The codebase review of 2026-12-25 is a record. v0.670, TASK-0806.
- B4.3 — An agent can read the thinnest and the thickest flat wall of a part. v0.671, TASK-0663, ADR-0302.
- B3.1 — A command makes a flat chamfer on the square edges of a body, and refuses each other edge with its reason. v0.672, TASK-0662, ADR-0301.
- B5.4 — The app has the data sheet of the PLA with the source of each number, and a body uses only the values of its filling. v0.673, TASK-1207, ADR-0604.
- P0.501 — A step, a check and an export have one rule for a body with a fault. v0.674, TASK-0807, ADR-0401.
- P0.502 — The phone keeps each work that is not saved, and it says when a save fails. v0.675, TASK-0665, ADR-0205.
- S5.4 — A fuse, a wire, a battery and a signal get a word that rests on their sheet. v0.676, TASK-0805.
- B6.1 — One function gives the places of a row of repeated shapes and the pieces of each copy. v0.677, TASK-1208.
- S2.2 — A shape has its volume, its centre and its inertia, and a mesh that is not one solid gives its reason. v0.678, TASK-1616.
- S7.0 — The expected answers of the ground, the shocks and the walk exist before their code. v0.679, TASK-0808, ADR-0402.
- S2.3 — A wanted motion of linked parts gives the effort of each motor and the force in each joint. v0.680, TASK-1618.
- S7.1 — One solver finds the pushes of all contacts, stops and motors at one instant. v0.681, TASK-0809.
- B1.4 — The app names the parts that touch or are near with no function. v0.682, TASK-0664, ADR-0303.
- B3.2 — A command makes a round on the square edges of a body, with a true cylinder in the STEP file. v0.683, TASK-0666, ADR-0304.
- S4.1 — A person touches a thin part and types a force, and the app says if the part holds. v0.684, TASK-1617, ADR-0803.
- P0.503 — The second codebase review of 2026-12-25 is a record. v0.685, TASK-0810.
- S2.4 — Linked parts move in time, and a motion that does not settle gives its reason and no number. v0.686, TASK-1619.
- B6.2 — A command puts a row of raised ribs on a flat face, and refuses a rib that is not whole. v0.687, TASK-1209, ADR-0606.
- B4.1 — A command makes a box or a cylinder hollow, and the walls keep their thickness. v0.688, TASK-1210, ADR-0607.
- S2.5 — A joint holds, slides and comes to its stop at the true instant. v0.689, TASK-1620.
- B3.3 — The rounds of one step meet at a corner: two on a mitre, three on an eighth of a ball. v0.690, TASK-0668, ADR-0304.
- B1.5 — The checks no longer say "good" for the known bad objects. v0.691, TASK-0667, ADR-0305.
- P0.504 — The word of a gap holds for the true round faces, in the two checks. v0.692, TASK-0811, ADR-0403.
- B1.6 — The window has the tool "Fonction" on the ring, and three counts for the gaps. v0.693, TASK-0669, ADR-0306.
- B1.7 — Three kept lids go from the scenario to the words on the screen, on the two sizes. v0.694, TASK-0670.
- B4.2 — A drawn contour becomes hollow with its rounds, and a sharp corner is said. v0.695, TASK-1211, ADR-0608.
- B2.4 — The walls stand in the one list of the checks, with a limit that has a measure and a source. v0.696, TASK-0671, ADR-0307.
- P0.505 — More rows can start while the window is made: a new row B3.5, fewer needs, and answers for four blocks. v0.697, TASK-1212, ADR-0291.
- S2.6 — A motor follows its order, or the calculation says why it cannot. v0.698, TASK-1621.
- B7.0 — The expected answers of "ready to make" are written, before their code. v0.699, TASK-1215.
- S3.1 — A person can type the mass of a body, and one query gives its mass, its centre and its inertia. v0.700, TASK-1622, ADR-0805.
- B5.0 — Box 1 and the hinge box exist as files that the program makes, with their answers and their first faults. v0.701, TASK-1213.
- S2.7 — An outside judge confirms the motion of the linked parts, and five motions hold their hash. v0.702, TASK-1624.

## Track 0 — Foundations

This track removes each condition that blocks other work.

| Phase | Content | Evenings |
|---|---|---|
| P0.247 | The gates of the repository and the slowest tests of the engine run on Linux only (the owner, 2026-12-20, Q1 A; ADR-0275). Track 0. Done at v0.598 (TASK-0614). | 1 |
| P0.248 | The long checks run their long part after the serial section of the session (finding E275 of the codebase review of 2026-12-18; the owner, 2026-12-20, Q2 A; ADR-0276). Track 0. Done at v0.600 (TASK-0616). | 1 |
| P0.249 | A command that does not commit releases each solid that its handler made (finding E21 of the codebase review of 2026-10-04, R-0033; the owner, 2026-12-20, Q3 A; ADR-0277). Track 0. Done at v0.601 (TASK-0617). | 1 |
| P0.250 | The result of a query is a reference type, so a failed query gives no value (finding E13 of the codebase review of 2026-09-30, R-0028; the owner, 2026-12-20, Q4 A; ADR-0278). Track 0. Done at v0.602 (TASK-0618). | 1 |
| P0.251 | A read of the session gets a view of the Document that the end of the section closes (finding E19 of the codebase review of 2026-10-04, R-0033; the owner, 2026-12-20, Q5 A; ADR-0279). Track 0. Done at v0.603 (TASK-0619). | 1 |
| P0.252 | The tests of the judge hold a failed read of a test file and the steps of the workflow (finding T37 of the codebase review of 2026-10-11). Track 0. Done at v0.604 (TASK-0620). | 1 |
| P0.253 | A run of the relaunch on the S23 Ultra shows the fix of the crash at a start (finding V141 of the codebase review of 2026-11-08). Track 0. Done at v0.605 (TASK-0621). | 1 |
| P0.254 | The steps of the phone that waited run by adb on the S23 Ultra (findings V29, V144 and V250). Track 0. Done at v0.606 (TASK-0622). | 1 |
| P0.255 | The build output of the desktop holds no native file of a 32-bit runtime (finding V88 of the codebase review of 2026-11-06). Track 0. Done at v0.607 (TASK-0623). | 1 |
| P0.256 | The answers of the owner on the thirteen questions of the open findings (all A, 2026-12-20). Track 0. Done at v0.608 (TASK-0624). | 1 |
| P0.257 | The missing tests of the open findings V84, V246, T209 and T207 (answer 11 of 2026-12-20). Track 0. Done at v0.609 (TASK-0625). | 1 |
| P0.258 | On main the judge of the write set starts at the last commit that it passed (finding T32, answer 1 of 2026-12-20, ADR-0280). Track 0. Done at v0.610 (TASK-0626). | 1 |
| P0.259 | The answers on E84 and V242: a broken journal after a failed cut, and the read of the screws (answers 2 and 8 of 2026-12-20). Track 0. Done at v0.611 (TASK-0627). | 1 |
| P0.260 | The session owns its command bus, and the Document holds it with no static table (finding E24 part 2, answer 3 of 2026-12-20, ADR-0281). Track 0. Done at v0.612 (TASK-0628). | 1 |
| P0.261 | The reserved markers IBRepOps and IFeatureIdMap leave Design.Contracts (finding C1, answer 4 of 2026-12-20, ADR-0282). Track 0. Done at v0.613 (TASK-0629). | 1 |
| P0.262 | The order of assembly decides a convex prism in a passage of another body before the sweeps (finding E262, answer 7 of 2026-12-20, ADR-0283). Track 0. Done at v0.614 (TASK-0630). | 1 |
| P0.263 | The pause of the snapshot of a new subscriber is measured, and the snapshot stays under the lock (finding P1, answer 6 of 2026-12-20). Track 0. Done at v0.615 (TASK-0631). | 1 |
| P0.264 | The buffers of a mesh are in the memory of the device, and the desktop has a measure of its frames (finding V15, answer 9 of 2026-12-20, ADR-0284). Track 0. Done at v0.616 (TASK-0632). | 1 |
| P0.265 | A gate follows each value that becomes a diagnostic code back to a registered code, and the code stays a string (finding T143, answer 5 B of 2026-12-20, ADR-0285). Track 0. Done at v0.617 (TASK-0633). | 1 |
| P0.266 | The owned kernel builds a body of MakeIndependent from the sketches and the datums at its step (register entry R-0103, ADR-0286). Track 0. Done at v0.618 (TASK-0634). | 1 |
| P0.267 | Each number of the outputs of a command and of the result of a query declares its unit, and the vocabulary gets volume (register entry R-0053, ADR-0287). Track 0. Done at v0.619 (TASK-0635). | 1 |
| P0.268 | The tap of computer use on Reject of the arc of a proposal works, and R-0100 closes as not reproduced (the owner, 2026-12-21). Track 0. Done at v0.620 (TASK-0636). | 1 |
| P0.269 | The first pages for the owner: `README.md`, what the program can do, and where the project is; the false sentences of the documents are corrected (the owner, 2026-12-22). Track 0. Done at v0.622 (TASK-0637). | 1 |
| P0.270 | The new charter of one page, which the owner validated on 2026-12-22, replaces the old one: ten promises, the page of the limits, the table of the old numbers, and the two gates that read the charter (the owner, 2026-12-23; ADR-0288). Track 0. Done at v0.623 (TASK-0638). | 1 |
| P0.281 | The charter names no person and no company: "Purpose" says that this is an open-source project where a person can learn (the owner, 2026-12-24). The numbers P0.271 to P0.280 belong to the new plan. Track 0. Done at v0.624 (TASK-0639). | 1 |
| P0.271 | The go of the owner of 2026-12-24: the order of work (`docs/design/order.md`) and its data, the tool of the lanes with its locks, the program of the scheduled task (P0.291 removed it), the decisions that another agent accepts during the run, and the rows of the order as milestones for the review gate (ADR-0289). Track 0. Done at v0.625 (TASK-0640). | 1 |
| P0.290 | The gate `AffectsCitationGateTests` leaves out `.claude/`, as four other gates do, so that it passes in a checkout that holds the worktrees of other sessions. Track 0. Done at v0.626 (TASK-0641). | 1 |
| P0.291 | The command `lane.js due` replaces `restart.js`: two scheduled tasks of the Claude app start the sessions of the lanes again, in place of a scheduled task of Windows (the owner, 2026-12-24, Q82; ADR-0289 item 6). The tool keeps the folder of each lane, reads the rows on main, and starts no row before P0.286 when P0.286 can start. Track 0. Done at v0.627 (TASK-0642). | 1 |
| P0.292 | The quick check `eng/quick-check/quick-check.js`: it runs the gates and the tests that the change touches at the same time, in about one minute, and a task merges when it passes. GitHub runs each test after the merge, and a push to a branch starts no run, except a branch `ci/<name>` (the owner, 2026-12-24; ADR-0290). Track 0. Done at v0.628 (TASK-0643). | 1 |
| P0.272 | The plan, its sheets and the accepted mock-up are in the repository (`docs/design/`), with each correction of the last review of the plan. An agent that reads only the repository finds its next row, its sheet and its stop rule. Track 0. Done at v0.629 (TASK-0644). | 1 |
| P0.294 | Four lanes in place of two: the lanes B and B2 take the rows of the boxes, S and S2 those of the calculation (the owner, 2026-12-24; ADR-0291). Two lanes of one list take different rows, and a row of a block that no other lane has open goes first. The lanes B2 and S2 start in the evening of 2026-12-24. Track 0. Done at v0.630 (TASK-0646). | 1 |
| P0.295 | The rebuild of a hole reads the new size of the box or of the cylinder. Before, the triangles kept the hole at its old height after `SetBoxSize` or `SetCylinderSize`, with no message, and a later edit of another part gave the body its first size again. Track 0. Done at v0.631 (TASK-0647). | 1 |
| P0.293 | The slow tests of whole objects, of parallel load and of wide comparisons leave (the owner, 2026-12-24). A test of less than one second holds each rule that lost its last guard. Track 0. Done at v0.635 (TASK-0645). | 1 |
| P0.296 | Five rules make the run fast (the owner, 2026-12-25; ADR-0291 item 6): what opens the way first, no answers far in advance, checks by the risk, small rows together, and no task or check that is not strictly necessary. The tool of the lanes holds the second one. Track 0. Done at v0.636 (TASK-0652). | 1 |
| P0.500 | The codebase review of 2026-12-25 examines `b096d4e7` at v0.667. It gives the state of the 26 findings that were open, and 29 new ones: 5 high, 12 medium and 12 low. Track 0. Done at v0.670 (TASK-0806). | 1 |
| P0.501 | One rule for a body with a fault, and a check that did not look does not pass. The findings E277 to E280, and E282, E283 and E286 in the check of the walls. Track 0. Done at v0.674 (TASK-0807). | 1 |
| P0.502 | The phone keeps each working file that its origin does not hold completely, and the start screen offers it. "Saved" comes only after a complete write, a failure shows its reason, and an automatic write never replaces a change of another program (findings V251, V252 and V253 of the codebase review of 2026-12-25; ADR-0205). Track 0. Done at v0.675 (TASK-0665). | 1 |
| P0.503 | The second codebase review of 2026-12-25 examines `fd40f981` at v0.682. It gives the state of the 31 findings that were open, and 10 new ones: 1 high, 6 medium and 3 low. Track 0. Done at v0.685 (TASK-0810). | 1 |
| P0.504 | The gap limit counts the true round faces, with one function for the two checks. The findings E290, E282 and E283, and a test for E292. Track 0. Done at v0.692 (TASK-0811). | 1 |
| P0.505 | More rows can start while the window is made: the answers of four blocks in place of three, seven far answers that the owner freed, the new row B3.5, and fewer needs for B6.3 and S3.1. Track 0. Done at v0.697 (TASK-1212). | 1 |

## Track P — The platform

| Phase | Content | Evenings |
|---|---|---|
| P8b | The container model. One document holds one part. An assembly holds references at a fixed version. | 5–8 |
| P10 | The sheet in the Document: commands for a sheet, its views (a direction as a matrix, and a scale) and the place of each dimension; ISO first angle by default and third angle as a choice of a sheet; the lines of a view are computed and not stored (ADR-0118 items 3 and 4; Q2 A and Q3 A of 2026-11-10). It changes the public shape of `Design.Contracts`: an ADR and a question to the owner first. After R22. The owner answered Q1 to Q8 on 2026-11-14 (ADR-0153), and the row has three parts. | 5–8 |
| P11 | Joints in the Document: connectors, a fixed joint, a pivot and a slider between two bodies of one part, in a kinematic tree with no solver; limits as a cosine and a sine; the states tight and loose; a refusal of a joint that closes a loop; a joint declares its two parts as an intended contact; a command places a body by two connectors one time. P11.0 is its ADR: it decides the model of a move from the measure of K10 (ADR-0126 items 2 and 3, ADR-0157 items 2 to 5, R-0070). On 2026-11-25 the owner answered Q1 A: P11.0 decides a model of placements. Each body keeps its shape in its own frame, and a joint or a move changes only a stored placement, a rotation matrix and a translation, so the exact numbers do not grow (K10a measured a numerator of 2576 digits after 150 turns). It changes the public shape of `Design.Contracts`, so its ADR comes in the same commit. P11.0 is done (row P11.0, ADR-0191, v0.458): 150 turns with `PlaceBody` give a numerator of 19 digits. Commands and queries for the AI. After K10 and K17. | 3–5 |
| P12 | The parametric loop: the missing edits that K10 found, and the checks that run again after a rebuild, in one window, with no STL and no manual history (capability 3). After K12 and K13, and after R37 (the owner, 2026-12-04, Q6 A, ADR-0207 item 7). It comes with the rows of the shelf, before the Spiderbot V6 (G12 item 1 A of 2026-12-06). Done at v0.542 (TASK-0558, ADR-0245): the commands `SetBoxSize` and `SetCylinderSize` change the size in effect, and the box or the cylinder and each step of its chain rebuild; `GetFeatures` gives the size in effect; "Set size" opens from a selected face of a box or a cylinder, live or consumed, with the diameter of a cylinder; after the edit the status line says what changed in the overlaps, as "Size set · 1 new overlap: Knob and Bracket". A cone, a sphere and a torus have no edit of their size yet. | 1–2 |
| P15 | The preview of a proposal (S11 of `e4ded768:docs/proposals/2026-11-10-gaps-to-the-render.md`): the host runs the commands of a proposal on a fork of the Document, with no change of the first Document or of its log, and gives the outcome of each command and four differences: the bodies, the state of the solver, the measures (K15) and the checks (K11). Its ADR gives the design of the second Document (R-0055, ADR-0157 item 8). After K11. The owner answered Q1 to Q5 of the third codebase review of 2026-11-21 with option A on 2026-11-22 (ADR-0185), and the row has two parts. | 3–5 |
| P22b | Mass in the export: `GetMassProperties` takes a closed mesh body (the volume, the centre and the six numbers of the inertia for a density of one, with + − × ÷ only, "exact for the mesh only"), and the export takes a density and writes the inertia of each link. The rows S2.2 and S3.1 of the plan calculate the mass, the centre and the inertia of a shape, a closed mesh included. The inertia in the URDF file waits until a person needs that file in another program. | 1–2 |
| P24 | Dropped on 2026-12-06 (G12 item 3 A): the row leaves the order until a real run of an external program needs a record. The row stays in the table, so that R37 and ADR-0207 keep their reference, and its text stays for that day; its names P13 and R37 are those of 2026-12-04. The record of a run of an external program: a command records the name and the version of the program, the SHA-256 of its input and of its result in the asset store (ADR-0044), and the requirement of P13 that the run answers, with a status. A client runs the program, and the engine starts no process (anti-objective 15). When it starts, it removes the non-goal "A record in the Document of a run of an external program" of the charter, and it amends anti-objective 5 (item 5 of section "Objectives for motion simulation and FEM" of `e4ded768:docs/proposals/2026-12-04-queue-motion-and-fem.md`). After P13 and R37. | to estimate |

## Track R — The renderer

Each phase ends with something that a person can observe.

| Phase | Content | Evenings |
|---|---|---|
| R12 | The escalated selection of faces and edges. It needs a stable identity of each face and each edge, so it comes after K4 (ADR-0041 item 5; the owner, 2026-11-02). | 4–6 |
| R14e | The Android host: a `net10.0-android` project, an activity that subclasses `SDLActivity`, the APK, the document picker for Open and Save, a new surface and swapchain after a loss, the pre-rotation, and a pause in the background. A box, a subtract and the cut on the S23 Ultra, and a test sheet for the owner. The row closes only after the test of the owner (ADR-0061 item 9). | 10–20 |
| R14f | The gate of Android: a job builds the APK at each push, a job runs the x86-64 emulator with software Vulkan and a smoke test, and the pipeline compares the hash of Android with the hashes of the desktop runners (ADR-0061 items 1 and 8). | 4–8 |
| R14g | The layout of the phone, inside the redesign of the desktop: each region of the redesign gives its form on the screen of the S23 Ultra (ADR-0061 item 9). The review of the phone of 2026-12-06 (`e4ded768:docs/proposals/2026-12-06-owner-review-phone.md`, B4 and B8) is an input: the keyboard at the start and not at a name, and "Show" in the status line. Row R47 holds B3, the size of the controls. | 8–15 |
| R16 | The redesign of the desktop and of the phone, from the designer brief of 2026-11-05 (the "mix" direction): the theme and the fonts, then the layout slice by slice, with no change of the contract (the owner, 2026-11-06, evening). | 20–40 |
| R17 | The selection of the document and of one body: the person sees where the selection is in the document, goes up to the document, and reviews one body alone. From the proposal `e4ded768:docs/proposals/2026-11-08-document-and-body-selection.md`; the owner accepted each recommended answer on 2026-11-08. The components of an assembly (option C) wait for the decision of the owner on the non-goals "Multi-Document in one runtime" and "Assemblies". | 3–5 |
| R18 | The look of the render "mix": the gaps between the window at v0.311 and the renders Mix 1 to Mix 4 of the designer brief, in slices S1 to S10 of the proposal `e4ded768:docs/proposals/2026-11-10-gaps-to-the-render.md`; the owner accepted each recommended answer on 2026-11-10. The preview of a proposal (S11, a dry run on a second Document) waits until R18i, and the author of a step (S12, a contract change) waits until after S11. | 12–18 |
| R20 | The UX test of a project of many pieces on 2026-11-10 (a copy of `Bibliotheque120.3de`, 19 bodies, 1280 by 720): seven problems and three improvements, in the proposal `e4ded768:docs/proposals/2026-11-10-ux-test-of-a-multi-part-project.md`; the owner took the three on 2026-11-10. | 4–6 |
| R20b | The actions on the model are on the ring: "Dimensions" is a segment with the state of a tool in use, the selection stays after a Hide, the status line shows "N hidden · Show", and the ring of the document has "Show hidden" (improvement B, problems 2 and 5). After R20a. The owner asked for the dimensions first on 2026-11-11, so the row has two parts. | 2 |
| R21 | The flat views in the window: a front, a top, a side and the other three views with no perspective, one tap each, and a return to the 3D view; Frame fills the free part of the scene (ADR-0118 item 2; Q5 A of 2026-11-10; problem 6 of the UX test). After R18. | 2–3 |
| R22 | The right dimensions on a flat view: the values of the design, each one time in a view where its length is true, a chain with one reference in parentheses, a separate form for a size that no constraint fixes and for a lost value, and the place of each dimension proposed by the agent (ADR-0118 item 5). After K9. It needs a search of the free parts of a sketch in the solver. | 3–5 |
| R24 | The end-to-end scenario of the tilting support of a light: the AI finds the contact of the knob with the arm, proposes a new value, runs the checks again, and shows the envelope within 60 mm; the physical load test has its own recorded result, with the criteria C1 to C11 of the design file (ADR-0126, ADR-0157 item 12). After each phase of the assembly work, and after R37 (the owner, 2026-12-04, Q6 A, ADR-0207 item 7). | 1–2 |
| R34 | The phone opens and saves a project file through the document picker of Android, which gives a content address and not a path (R-0056; the answer of the owner of 2026-11-26, "give the phone project files"). The home screen of the phone gets "Open project" and "Save" as the desktop has them (P9g). Its ADR decides how a content address takes the place of a folder; the ADR of R41 on the open of a project covers the phone, and R34 amends it (G12 item 6 A of 2026-12-06). Done at v0.621 (TASK-0508, ADR-0205): an open copies the content address to a private working file, "Save" and "Save as..." write it to the address, the background, the pause and the end write it too, and a content address shows the name that its provider gives. The run of step 17 on the S23 Ultra passed on 2026-12-21. It closes R-0056. | 2–3 |
| R38 | The structure view lists the constraints of each body: a child under each parent, the kind with the words "as placed" for a joint at the current place, and the free motions of the body; the ring of a body gets "Fix here" (a fixed joint at the current place to a body that the person picks next) and "Face on face" (the review of the owner on the PC, items 1 and 2; ADR-0213). The view shows each constraint with no selection (the owner, 2026-12-05, ADR-0213 item 13): a mark of its kind on the connector of the child, an outline of the face or the frame of the parent connector, and no mark on a body that no constraint holds; a selected body shows its free motions as arrows; a switch of the view hides the marks. Acceptance: a person tells a board that rests on another board from a board that a constraint holds, by a look at the view. Components and subassemblies still wait (the decision of 2026-11-08). After P11c2. R40 comes with it (G12 item 4 A of 2026-12-06). On 2026-12-11 the owner split the row and R40 into three tasks (Q1 A): R38a, the tree, the marks, the arrows and the switch; R38c, "Fix here" and "Face on face" on the ring; and R40. R38a, R38c and R40 have their own rows. | 2 |
| R38b | A drag of a body along its free motions in the window, with `SetJointValue`, and the status of P11d2 on request: each body free, partly fixed or fixed, and each constraint that fails, with its numbers (ADR-0213 item 4). After P11e. On 2026-12-14 the owner split the row into two tasks ("Two tasks"): R38b1 and R38b2, which have their own rows. | 1–2 |

## Track K — The kernel

The owned kernel gives identity. Manifold gives geometry. `docs/limits.md` holds the closed feature
boundary and each refused rung.

| Phase | Content | Evenings |
|---|---|---|
| K5 | Add the cylinder, the cone, the sphere and the torus. | 55–85 |
| K6 | STEP export for the analytic subset. | 6–12 |
| K7 | General extrude and revolve of a simple curve. **Optional.** Year two. | 40–65 |
| K9 | The edges of a view: the visible edges and the hidden edges of the live bodies seen along a direction, from the exact faces of the owned kernel, with the circle or the arc of a curved side and not its facets (ADR-0118 items 2 and 6). It needs an ADR on the feature boundary of the charter. After R21. | 4–6 |
| K10 | The reference case in the engine: the crossbar with its two fixing points, the bracket, the arm and the knob, and the volumes of the lamp, the housing and the cable, with the commands that exist, as a builder in `Design.Tests`; each missing feature (a revolve, the size of a primitive, a hole) gets its row; a test measures 150 turns of the arm for register entry R-0070; the bookcase of the owner is a second builder (ADR-0126, ADR-0157 items 2 and 12). After P10c. | 2–3 |
| K12 | The travel: a query checks a pivot from one limit to the other on a fork of the Document, sampled with a margin so that no contact between two samples is missed, with the intended contacts exempt, and gives the first contact angle to a stated tolerance; a slider gets one exact sweep (ADR-0126 item 4, ADR-0157 items 5 and 8). After K11, P11 and P15. | 2–3 |
| K14.0 | The ADR of the load check, with no code. It decides the method: stage 1 is a closed formula for one section of a part; stage 2 is our own calculation of the strength of a part, and a free program checks its numbers only in our tests (ADR-0288 item 4). The result gets the class "depends on data" (ADR-0157 item 7, ADR-0207). After P0.210 and R37. | 1 |
| K14 | The load check of a printed part (ADR-0126 item 1). The ADR of K14.0 decides the method. After R24 and K14.0. | to estimate |
| K15 | Measure queries in the engine, so that the window and an agent measure by one path: `GetMassProperties` gives the exact volume and the centre of a body; `GetDistance` gives the minimum distance between two bodies, faces, edges or vertices, with its two points; `GetAngle` gives the cosine and the sine between two faces (ADR-0157). First the bodies of plane faces, then the curved faces. After K10. | 2–3 |
| K22 | The flat chamfer of one edge between two plane faces (kernel boundary: flat chamfer). The rounds and the chamfers that meet in a square corner are open, and they get their own rows and their own ADR (ADR-0288 item 7). The rows of B3 of the plan replace this row. | to estimate |
| K29 | `CheckTravel` and `CheckEnvelope` take a closed mesh body, with the pair check of K24 and K27. Build it only if R37 shows that the travel of one joint is necessary beside K28 (ADR-0207). Its ADR amends ADR-0195 and ADR-0201. After R37. | 1–2 |

## Track V — Machine vision

The first domain extension. Its phases V0 to V3 are complete.

## The plan of the run

The owner gave the go on 2026-12-24 (ADR-0289). Each row here is one task of `docs/design/order.md`, section 8, which gives its order, its
needs, its files, its proof and what stays if it fails. This table gives only the number and the content, and `ShippedGateTests` reads
it. A row takes about one session. A session that adds a row to the plan adds its line here.

### Preparation — Preparations, first lane (first lane)

| Phase | Content | Milestone |
|---|---|---|
| P0.282 | The judges: pins, download, check of the checksum. MuJoCo and CalculiX are installed here. KiCad has only its pin and its checked file here: S9.15 installs it. Track 0. Done at v0.632 (TASK-1200). | preparation |
| P0.284 | A gate that finds what nobody uses: code that no program names, code that only a test names, a document with no row in `docs/INDEX.md`. Track 0. Done at v0.641 (TASK-0648). | preparation |
| P0.285 | The old documents leave the repository. Track 0. Done at v0.645 (TASK-0653). | preparation |
| P0.286 | The projects and the classes with an unclear name get their new name, one time, before the new functions. Track 0. Done at v0.646 (TASK-0654). | preparation |
| P0.280 | Project `Design.Values`: LowHigh, Units, DecimalText, Verdict, and one test of the names of the register. Track 0. Done at v0.648 (TASK-0655). | preparation |
| P0.274 | W2. Each step records the version of the app. Done at v0.649 (TASK-0656). | preparation |
| P0.287 | One general way to record a kind of data: one description for each kind, read by the command bus, the history, the file, the fork and the differences. Done at v0.656 (TASK-0657). | preparation |
| P0.288 | One place for each step that makes a shape: its shape, its rebuild, its line in the list, its volume and its planes. Done at v0.661 (TASK-1203). | preparation |

### B1 — A right verdict (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B1.0 | Answers: the 10 lids, hole and shaft, STL, tilted, lost face, the V hollow and the triangular hole of B1.2. The table of ranges is read in the standard (`faits-a-confirmer` 2). Done at v0.654 (TASK-0658). | 1 |
| B1.1 | M1a. Record of the function and its commands. Done at v0.658 (TASK-0659). | 1 |
| B1.2 | M1b. Gap of flat faces, two taps and four faces. Two faces make a wall only when their normals are at least 120 degrees apart, or when they are at their nearest place (`registry.md` 6). Done at v0.663 (TASK-0660). | 1 |
| B1.3 | M1c. Hole and shaft, true radius. Done at v0.668 (TASK-0661). | 1 |
| B1.4 | M1d. Near parts with no function, groups, "Poser" for all. Done at v0.682 (TASK-0664). | 1 |
| B1.5 | M1e. Remove each "known false pass" and each "known false refusal" of W3. Done at v0.691 (TASK-0667). | 1 |
| B1.6 | M1f. Window: "Fonction" on the ring, three counts. They are the first pieces of the new frame, shown inside the present window, not the movable card. Done at v0.693 (TASK-0669). | 1 |
| B1.7 | M1g. Pictures and phone, end of milestone 1. Not tried on the phone. Done at v0.694 (TASK-0670). | 1 |

### B2 — Common blocks of the two lanes, then everything in the window (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B2.0 | Answers: list of units, five bad sheets, wall of 1.0 mm for 1.2 mm. Done at v0.637 (TASK-0649). | 2 |
| B2.1 | COMMON. One value with low, high, unit, state and source. One store of sheets (hash and text). All unit kinds in one time. The record `MakingRecord` with MaterialId and Filling (`full`, or a percent), `SetBodyMaterial`, `GetMaking`. Done at v0.666 (TASK-1205). | 2 |
| B2.2 | COMMON. Store of results beside the project, key, "périmé". The one calculation runner, with POST, GET and DELETE /runs. Done at v0.669 (TASK-1206). | 2 |
| B2.3 | COMMON. The card that moves and docks right or at the bottom. Done at v0.660 (TASK-1202). | 2 |
| B2.4 | List of all the checks (it becomes the list of Vérifier), marks on the part, wall requirement with measure and source. Marks for the walls and the gaps only. Done at v0.696 (TASK-0671). | 2 |
| B2.7 | The five spaces, the bar of eight slots (five on the phone), "Plus", Back of Android. | 2 |
| B2.8 | Ring, gestures and keys. A long press opens the ring and no longer hides a part. | 2 |
| B2.5 | Réunir (union, cut, common part) and Trou in the window. | 2 |
| B2.6 | Plain pattern in the window, one STL for each part. | 2 |
| B2.9 | "Bilan" under the name, and the field on the phone. It runs tools and values alone. | 2 |
| B2.10 | Start sheet with Rectangle and Cercle in one gesture. | 2 |
| B2.12 | The sizes on the part and the sketch, in the new window. | 2 |
| B2.11 | A sketch that sticks to the part. An outline drawn on a face takes the outside edges, the inside edges and the middle at 12 points, and it follows them. No constraint to write. | 2 |
| B2.13 | The proposal of the assistant and its preview, in the new window. | 2 |
| B2.18 | The history, and the marks of joints and screws, in the new window. | 2 |
| B2.14 | The page « Plan coté », the section and the images, in the new window. | 2 |
| B2.15 | The old window leaves. End of milestone 2. | 2 |
| B2.17 | The frame X, Y, Z: three axes in the corner, an origin that he can put on a face, and the place of the thing in hand. | 2 |
| B2.16 | Change the size of a cone and of a ball, as for a box and a cylinder. | 2 |

### B3 — Rounds and chamfers (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B3.0 | Answers of milestone 3. Done at v0.638 (TASK-0650). | 3 |
| B3.1 | Chamfer of one edge. Done at v0.672 (TASK-0662). | 3 |
| B3.2 | Round of one edge. Done at v0.683 (TASK-0666). | 3 |
| B3.3 | Corners with one radius, two edges and three edges. Done at v0.690 (TASK-0668). | 3 |
| B3.5 | Change and remove a chamfer and a round, by command. | 3 |
| B3.4 | Window, change and remove, end of milestone 3. | 3 |

### B4 — Hollow a part (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B4.0 | Answers of milestone 4. Done at v0.639 (TASK-0651). | 4 |
| B4.1 | Hollow a box and a cylinder. Done at v0.688 (TASK-1210). | 4 |
| B4.2 | Hollow a drawn contour, with its rounds. Done at v0.695 (TASK-1211). | 4 |
| B4.3 | Thinnest and thickest wall. Another agent than B4.1. Done at v0.671 (TASK-0663). | 4 |
| B4.4 | Window, change and remove, end of milestone 4. | 4 |

### B5 — Close without screws, then BOXES STOP 1 (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B5.0 | Answers, and the good files of box 1 and of the hinge box, with the first set of faults. All sizes, answers and faults from `objects.md`. The good files use the commands of today, `AddFit` and `SetBodyMaterial`. Done at v0.701 (TASK-1213). | 5 |
| B5.1 | 5a. The order check is fast enough for box 1, sharp and rounded, and for the hinge box. Measured on v0.624: 59,714,976 tests for the sharp box 1, limit 100,000. | 5 |
| B5.2 | 5b. The lid made from the box, and the slide. | 5 |
| B5.3 | Window of 5b: choose the closing, open and close on the screen. | 5 |
| B5.4 | COMMON. Data sheet of the PLA: density, stiffness, strain limit, strength, friction, one row "full" and one row "25 % filling or more", each low and high with its source. "Il manque la matière". Done at v0.673 (TASK-1207). | 5 |
| B5.5 | S22. Shape of the catch in the lid step. | 5 |
| B5.6 | S23. `CheckCatch`, saved question, result. | 5 |
| B5.7 | S24. Card of the catch, slider "Pencher la boîte". | 5 |
| B5.11 | 5d, first part. The travel of a hinge ends in seconds: a range of the turn is cut only where faces can meet. | 5 |
| B5.8 | 5d, second part. Hinge with a bought pin. | 5 |
| B5.12 | « Languette » in one tool: tap an edge of a wall or of an opening, and give thickness and height. The other part gets its groove, with the gap of the function. | 5 |
| B5.13 | Lid that is put on: a plate, and a rim that goes into the opening. With « Tenu par un cran » or free. | 5 |
| B5.9 | BOXES STOP 1. Frozen commit, second set by a fresh agent, score, page. | 5 |
| B5.10 | 5e. Lid that holds only by a clip. After the stop, so it does not hold it. | 5 |

### B6 — Ribs, patterns, mirror (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B6.0 | Answers. Done at v0.640 (TASK-1201). | 6 |
| B6.1 | Function of the row. Done at v0.677 (TASK-1208). | 6 |
| B6.2 | `RepeatShape`, raised rib, speed. Done at v0.687 (TASK-1209). | 6 |
| B6.3 | Change, remove, rebuild, undo. | 6 |
| B6.4 | Card of the repeat. | 6 |
| B6.5 | Groove, hole, grid, copies left out. | 6 |
| B6.6 | Mirror. | 6 |
| B6.7 | Outline and axis. It can wait. | 6 |
| B6.8 | End of milestone 6. The five tasks of the mock-up. | 6 |

### B7 — Ready to make (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B7.0 | Answers, with DAT-112 and DAT-116. Case M7-23 and the catch cases use `objects.md` 3.4. Done at v0.699 (TASK-1215). | 7 |
| B7.1 | `SetBodyProcess`, the fields ProcessId and Down of `MakingRecord`, sheets of the processes and of the other materials, with PETG Basic and PETG HF. | 7 |
| B7.2 | Gap with the making, `CheckMaking`, test of a surface in the air. The project `Design.Making` starts here. | 7 |
| B7.3 | Layers, start face, catch, line of the lip of box 1. | 7 |
| B7.4 | Plate, position, walls. | 7 |
| B7.5 | "Bloquer la rotation" and the bit handle. | 7 |
| B7.6 | Files. The one ZIP writer of the app starts here. A line of B7.4 or B7.5 that is missing says pas vérifié. | 7 |
| B7.7 | Page "Fabriquer". | 7 |
| B7.12 | Light and shadow in the drawing: one sun with a soft shadow on the parts and on the floor, and one light of the sky. | 7 |
| B7.13 | Tool « Caméra et lumière »: views with a name, lens or no perspective, direction and force of the light. | 7 |
| B7.14 | « Suivre cette pièce »: a saved view follows a part that moves. No row waits for it. | 7 |
| B7.8 | Picture 1920 x 1080, from a saved view, with its light. | 7 |
| B7.9 | Measuring piece. Never mandatory. | 7 |
| B7.10 | Surfaces in the air. Information, never a refusal. | 7 |
| B7.11 | End of milestone 7. Three smallest margins of box 1. | 7 |

### B8 — Box 1, then BOXES STOP 2 (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B8.1 | The agent draws box 1 with window commands only. Each lack becomes a new row before the stop. | 8 |
| B8.4 | Option « lèvre en biais à 45° » of the slide family. The app proposes it on the line « Affaissement de la lèvre ». Box 1 does not change. | 8 |
| B8.2 | BOXES STOP 2. Prediction: three risky sizes, margins, order. Files ready, if he wishes to print. No print is asked. | 8 |
| B8.3 | Result of a print of box 1 against the prediction. ONLY if he prints on his own wish. The agent never asks for it, and no row waits for it. | 8 |

### B9 — Pull the shape (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B9.0 | Answers C1 to C19, C28 to C33, C35, C37 to C40. | 9 |
| B9.1 | Measure Manifold, decision D1. | 9 |
| B9.2 | Smooth surface. | 9 |
| B9.3 | Free, pull, crease. | 9 |
| B9.4 | Exact zones last. | 9 |
| B9.5 | Walls, gap, mass, decision D2. | 9 |
| B9.6 | Tool on the PC. | 9 |
| B9.7 | Tool on the phone. | 9 |
| B9.8 | Export. | 9 |
| B9.9 | More forms and arms. | 9 |
| B9.10 | Proof of milestone 9. | 9 |

### B10 — Imported forms, text, box 2, then BOXES STOP 3 (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B10.0 | Answers C20 to C27, C34, C36. The sheet has no package for them. | 10 |
| B10.1 | Imported STL as a solid, decision D3. | 10 |
| B10.2 | Lighten. | 10 |
| B10.3 | Text and patterns on flat faces, decision D4. | 10 |
| B10.4 | Text on cylinders and free faces. | 10 |
| B10.5 | Bend, twist, taper, OBJ. | 10 |
| B10.6 | BOXES STOP 3. Box 2: the agent prepares one, he pulls his own. | 10 |
| B10.7 | Result of a print of box 2. ONLY if he prints on his own wish. As B8.3. | 10 |

### B11 — Screws, catalogue, assembly (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B11.0 | Answers C1 to C35, DAT-117 and DAT-118, and the list of the false "bon". Box 1 from `objects.md` 3. | 11 |
| B11.1 | Measure the work of the order check. | 11 |
| B11.2 | Families `fastener` and `tool` of `Design.Values/Library`, with their reader. No new project. | 11 |
| B11.3 | Real sizes in `CheckScrews`. | 11 |
| B11.4 | Hardware as data. | 11 |
| B11.5 | Hold: six modes, low and high. | 11 |
| B11.6 | Fixing as a group. | 11 |
| B11.7 | Nut pocket, insert, bearing seat, pin hole. | 11 |
| B11.8 | List to buy. The one CSV writer starts here. | 11 |
| B11.9 | Block `Design.AssemblyPlanning`. | 11 |
| B11.10 | Oblique directions and two moves. | 11 |
| B11.11 | Joint positions, turn, screw movement. | 11 |
| B11.12 | Zero gap and proofs of "refusé". | 11 |
| B11.13 | Hardware and STL in the order, `notVerified`. | 11 |
| B11.14 | Tool and hand. | 11 |
| B11.15 | Effort, weight, what falls. | 11 |
| B11.16 | Clip and press as steps. Cases with the catch of `objects.md` 3. | 11 |
| B11.17 | Plan of the person. | 11 |
| B11.18 | Window: Fixer, Catalogue, Liste d’achat. | 11 |
| B11.19 | Window Montage and player. | 11 |
| B11.20 | Exploded view and instructions. | 11 |
| B11.21 | Complete project with its STL files. It uses the ZIP writer of B7.6. | 11 |
| B11.22 | Proof of milestone 11: clamp and rail with their faults. | 11 |

### B18 — Colour or texture of a part (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B18.0 | Answers COL-1 to COL-11, by an agent that does not write the code. | more functions |
| B18.1 | LookRecord, SetBodyLook, GetLooks, events, code. | more functions |
| B18.2 | Plain colour for each drawn body. | more functions |
| B18.3 | Card Couleur and view Couleurs, PC and phone, same tool for the assistant. | more functions |
| B18.4 | Six textures. | more functions |
| B18.5 | Colours in the STEP export. | more functions |

### B16 — Other people install the app. The assistant on the phone (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B16.0 | Answers: another agent writes all cases and calculates [calc] again. | more functions |
| B16.1 | Identity, folders, version, copy of the old folder, newer project. The name becomes Demyr (his yes: Q75 A). First act: the line on installation in `docs/limits.md`. | more functions |
| B16.2 | First: port 5180 closed to web pages. Then the first way: guides, « Changements directs », « Demandes » and `GET /requests`, silent field. | more functions |
| B16.3 | Notices from shipped files. | more functions |
| B16.4 | Windows package, and the self-check of a package (sheet 2.12). | more functions |
| B16.5 | Android package. Identifier `app.demyr`. WAITS FOR HIM: his signing key. | more functions |
| B16.6 | Linux package. | more functions |
| B16.8 | Release draft. Waits for B16.5, so for his key. | more functions |
| B16.9 | Crash: writer, marker, card. | more functions |
| B16.10 | « À propos », then « Vérifier maintenant ». | more functions |
| B16.11 | First guide and trial by another person. End of subject 1. Waits for B16.5, so for his key. | more functions |
| B16.12 | Picture. | more functions |
| B16.13 | Keys, the door of 5181, forwarded checks on 5180. No tool yet. | more functions |
| B16.14 | Connector reads. | more functions |
| B16.15 | Connector proposes: owner of the copy, sender, runs. Then several ideas beside the part. | more functions |
| B16.16 | Page « Assistants », key card, sign. | more functions |
| B16.17 | Attack trial by a fresh agent that did not write the code: threat table and a test copy on this PC. | more functions |
| B16.18 | Real runs: this PC, keep awake, then from outside. End of subject 2. | more functions |

### B17 — Named sizes, sketch tools, turn, sweep, join (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B17.0 | Expected answers, by another agent, with its own program, before the code. | more functions |
| B17.18 | Reader of formulas. | more functions |
| B17.4 | Named sizes, records and links. | more functions |
| B17.15 | Change in one gesture, and window. | more functions |
| B17.3 | Smooth link and slot. First step: see the behaviour of `tangent` at a shared end in the engine. | more functions |
| B17.12 | Cut and extend. | more functions |
| B17.13 | Offset. First step: the solver accepts the copy, freedom 0. | more functions |
| B17.19 | Construction line. | more functions |
| B17.17 | One question for all steps that read a sketch. No behaviour change. | more functions |
| B17.1 | Full turn. The export counts the round faces that it writes as facets. | more functions |
| B17.8 | Part of a turn, change, window. | more functions |
| B17.9 | True curves in checks and STEP. | more functions |
| B17.2 | Sweep. The path with arcs uses `smooth` of B17.3; if B17.3 is parked, a joint within 0.000001 is still accepted. | more functions |
| B17.10 | Window, true volume and STEP of the sweep. | more functions |
| B17.11 | Join two outlines, and a plane at a distance. | more functions |
| B17.14 | Free curve. | more functions |
| B17.16 | PROOF. The agent makes four objects with the window only. | more functions |

### B19 — Open a STEP file (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B19.0 | Answers STP-1 to STP-28, and the small STEP files written by hand. | more functions |
| B19.1 | First act: the line on STEP import in `docs/limits.md`. Reader of the text: tokens, entities, texts, limits, stop. | more functions |
| B19.2 | Units, products and list of the content. | more functions |
| B19.3 | Solids with flat faces, exact corners, shape asset. | more functions |
| B19.4 | Round faces: cylinder, cone, sphere, torus, common edge chains, exact strips. | more functions |
| B19.5 | Command ImportStep, solid in the kernel, each place that treats a mesh apart. | more functions |
| B19.6 | Incomplete shapes: mesh, name, repair. | more functions |
| B19.7 | Assembly, instances, names, group of commands. | more functions |
| B19.8 | Colours of the file. | more functions |
| B19.9 | Window, phone, route, command line, assistant. | more functions |
| B19.10 | Damaged files, limits, memory. | more functions |
| B19.11 | Free curves and free surfaces of a STEP file, as facets. First act: one sentence in the charter (his yes: Q76 A). | more functions |
| B19.12 | PROOF of STEP. Second set of faults by a fresh agent, both devices. Files that he brings, if he brings some. | more functions |

### B15 — Other ways to make (first lane)

| Phase | Content | Milestone |
|---|---|---|
| B15.0 | Answers M1 to M31. | 15 |
| B15.1 | `Design.Making` learns the other ways. Optional fields for grain and stock on the record of B7.1. | 15 |
| B15.2 | Plate reader. | 15 |
| B15.3 | Flat rules, one `CheckMaking` for all ways. | 15 |
| B15.4 | Cutting DXF. | 15 |
| B15.5 | Window. Targets of 48, not 44. | 15 |
| B15.6 | Corner relief. | 15 |
| B15.7 | Boards, stock, movement of wood. Needs the sheets of milestone 7, not 12. | 15 |
| B15.8 | Wood screws and dowels. | 15 |
| B15.9 | Cut list and drill list. | 15 |
| B15.10 | Cut plan. | 15 |
| B15.11 | Milling: directions and set-ups. | 15 |
| B15.12 | Milling rules. | 15 |
| B15.13 | Bent sheet: reader and flat length. | 15 |
| B15.14 | Bend rules and flat DXF. | 15 |
| B15.15 | Many parts. | 15 |
| B15.16 | Proof of milestone 15. | 15 |

### Preparation — Preparations, second lane (second lane)

| Phase | Content | Milestone |
|---|---|---|
| P0.273 | W1. Old projects open at each test. Track 0. Done at v0.634 (TASK-0800), with generated files only: the folder of the owner has no name yet. | preparation |
| P0.275 | W3. A fresh agent plants at least ten faults in the print checks. It also runs the good objects of `objects.md` 3, 4 and 5. Done at v0.651 (TASK-0801). | preparation |
| P0.276 | W4. Double-click start. Track 0. Done at v0.633 (TASK-1600). | preparation |
| P0.283 | Find why the start on the emulator failed one time: « after the picker: the engine drew no frame in 60 seconds ». Run 51438539407, attempt 1. That commit changed no program. Track 0. Done at v0.643 (TASK-1601). | preparation |
| P0.277 | W5a. Texts out of the code: mechanism and one screen. Track 0. Done at v0.650 (TASK-1603). | preparation |
| P0.289 | The frame of the new window: separate pieces, each with its own class, its own state and its own test. The old window draws only what is not replaced yet. Track 0. Done at v0.653 (TASK-1604). | preparation |
| P0.278 | W5b. The texts outside the screens that milestone 2 replaces: messages, reasons, steps, files, start errors, phone. Done at v0.665 (TASK-1204). | preparation |
| P0.279 | W5c. English, one time, on the new window. | preparation |

### S1 — The module and the bars (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S1.0 | Answers: cases of M2, cases 1 to 22 of the bars, A1, A9 and A13 of `autres`, DAT-101 to DAT-105 and DAT-111. Done at v0.647 (TASK-1610). | 12 and 13, base |
| S1.1 | Decision and empty module `Design.Mechanics`, with the one form of a source of effort (weight, spring, motor, ground, air). Done at v0.652 (TASK-1612). | 12 and 13, base |
| S1.2 | Bar laws, with the low and high values and the words of `Design.Values`. Done at v0.657 (TASK-1613). | 12 and 13, base |
| S1.3 | Catch law of the side arms, clip law, tilt, sure mass, sudden stop. Own sine and cosine: merge the sine first, as its own commit. It is never parked with the catch. Done at v0.662 (TASK-1614). | 12 and 13, base |

### S2 — Own motion, levels 1 and 2 (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S2.1 | Small maths. The own sine exists since S1.3. No change of the probe here. Done at v0.667 (TASK-1615). | 13 |
| S2.2 | Inertia of a shape. The exact sum is in `Design.Core` with `Rational`; the module gets plain numbers, turns them and adds them. Done at v0.678 (TASK-1616). | 13 |
| S2.3 | Tree, needed effort, joint forces. Done at v0.680 (TASK-1618). | 13 |
| S2.4 | Step in time, springs, halving. A wind source of the test project moves a body with no change of the step. Done at v0.686 (TASK-1619). | 13 |
| S2.5 | Friction, stops, solver. Done at v0.689 (TASK-1620). | 13 |
| S2.6 | Motor, ratio, protection, low and high runs. Done at v0.698 (TASK-1621). | 13 |
| S2.7 | Outside judge (MuJoCo, PC only) and speed on PC and phone. Done at v0.702 (TASK-1624). The speed on the phone is not measured. | 13 |

### S3 — A machine in the window, then MACHINES STOP 1 (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S3.1 | Typed mass and density of a body. Query `GetInertia`. The test uses a test material: it does not wait for B5.4. Done at v0.700 (TASK-1622). | 13 |
| S3.2 | Motor, spring, transmission. Joint state "waiting". | 13 |
| S3.3 | Motion and its orders, stored form. | 13 |
| S3.4 | From a project to numbers. | 13 |
| S3.5 | Result of a motion in the store of B2.2. | 13 |
| S3.6 | Queries for agent and command line, contact line, cancel. `CheckMotion` runs in the runner of B2.2. The slices are inside it. S7.12 adds the ground. | 13 |
| S3.7 | Window: place a motor, a spring, a transmission. | 13 |
| S3.8 | Space Animer: play bar and the one list "Ordres". Pull a part, type a line, wait, undo. | 13 |
| S3.9 | Window: Jouer, card, curve. | 13 |
| S3.10 | Voir and Corriger, at most three proposals. | 13 |
| S3.11 | Item « air » of the line « Pas compté : … » and its high estimate. | 13 |
| S3.12 | MACHINES STOP 1. Carriage, arm with STS3215, then a joint of his own project. | 13 |

### S4 — Thin parts, then the held robot (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S4.1 | Sections of any solid, tap by hand, `CheckBending`. Done at v0.684 (TASK-1617). | 12, first half; 14, held robot |
| S4.2 | Plates, compression, thin zones. | 12, first half; 14, held robot |
| S4.3 | Several motors, comparison of two tests. | 12, first half; 14, held robot |
| S4.4 | Leg, then the test robot of 28 bodies of S3.4 held by its base. | 12, first half; 14, held robot |

### S5 — Parts, wires and box (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S5.0 | Answers of E1 to E4: cases 1 to 35 and 45 to 49, and DAT-114, 115 and 119. Done at v0.642 (TASK-1611). | step 7, electronics |
| S5.1 | Decision and empty module `Design.Electric`. Done at v0.655 (TASK-0802). | step 7, electronics |
| S5.2 | Solver. Done at v0.659 (TASK-0803). | step 7, electronics |
| S5.3 | Models, sign rule, missing number. Done at v0.664 (TASK-0804). | step 7, electronics |
| S5.4 | Fuse, short circuit, heat of a wire, battery. Done at v0.676 (TASK-0805). | step 7, electronics |
| S5.5 | Saved data 1: sheet and component. One sheet for a motor, shared with S3.2. | step 7, electronics |
| S5.6 | Saved data 2: connections, nets, `CheckElectric`. | step 7, electronics |
| S5.7 | The other sheets of the first 15, with `sts3215-c046` and `xl330-m288`. Reader A, then reader B alone. | step 7, electronics |
| S5.8 | Window on the PC. | step 7, electronics |
| S5.9 | Window on the phone, five touches. | step 7, electronics |
| S5.10 | List of connections, ready-made cable, Corriger. | step 7, electronics |
| S5.11 | Bodies of the components. | step 7, electronics |
| S5.12 | Plug access and heat of a closed box. | step 7, electronics |
| S5.13 | Saved data 3: path of a wire. | step 7, electronics |
| S5.14 | Clearance of a path. | step 7, electronics |
| S5.15 | Draw a path by hand. | step 7, electronics |
| S5.16 | Wiring picture and exports. | step 7, electronics |

### S6 — Sensors, moving wires, electricity in the motion, then MACHINES STOP 2 (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S6.0 | Answers of E5 to E7: cases 36 to 44 and 50. Done at v0.644 (TASK-1602). | step 7, control |
| S6.1 | Column "Programmer": the four folded lines under the list (Scène, Capteurs, Conditions, Essais), and the full list: group, repeat, wait with a maximum, output. The line Scène is absent until S7.13 brings the floor. | step 7, control |
| S6.2 | Sensors with names, in the orders. | step 7, control |
| S6.3 | Wire through a joint, calculation. | step 7, control |
| S6.4 | Wire through a joint, window. | step 7, control |
| S6.5 | Electricity with the motion, calculation. | step 7, control |
| S6.6 | Electricity with the motion, window. | step 7, control |
| S6.7 | Frozen commit. Fresh agent: ten faulty machines, three good. | step 7, control |
| S6.8 | MACHINES STOP 2. "Arrête quand le capteur touche". | step 7, control |

### S7 — Ground, shocks and walk, then MACHINES STOP 3 (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S7.0 | Cases as data with DAT-113, and the ADR of the method. Folder `Design.Tests/Mechanics/Cases/Ground/`, no new test project. The program for the long cases of all blocks starts here. Done at v0.679 (TASK-0808). | 14 |
| S7.1 | Contact solver. Done at v0.681 (TASK-0809). | 14 |
| S7.2 | Step with contact, free base. One quaternion step, which S11.7 uses again. | 14 |
| S7.3 | Shapes on the floor. | 14 |
| S7.4 | Does it stand? Friction needed. | 14 |
| S7.5 | Saved data: floor, contact shape. A pair of surfaces is a data sheet. | 14 |
| S7.6 | Search of the instant. | 14 |
| S7.7 | Real faces and edges of a part. | 14 |
| S7.8 | Part on part. | 14 |
| S7.9 | Shocks. | 14 |
| S7.10 | Repeated runs. | 14 |
| S7.11 | Judge MuJoCo. Same version and folder as S2.7. | 14 |
| S7.12 | `CheckStance`, and the ground in the query `CheckMotion` of S3.6. | 14 |
| S7.13 | Window: Scène, Sol, marks of the feet. | 14 |
| S7.14 | Test robot and walk. | 14 |
| S7.15 | Walk in the window, 60 runs, two kept runs. | 14 |
| S7.16 | Speed on the PC. The emulator only proves that the run ends. The real phone and the probe wait for S7.17. | 14 |
| S7.17 | MACHINES STOP 3. His robot walks on a normal floor, then on a slippery floor. | 14 |

### S8 — Strength of a whole part (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S8.0 | Answers: cases 23 to 39 and 41, and the clamp (3.25 and 16.56 MPa in the middle of the back). | 12, second half |
| S8.1 | Brick with 27 nodes, direct solver. | 12, second half |
| S8.2 | Supports, loads, refusals. | 12, second half |
| S8.3 | Three grids and the error. | 12, second half |
| S8.4 | Cut bricks, drawing pulled along one axis. | 12, second half |
| S8.5 | General solids. | 12, second half |
| S8.6 | Highest stress, sharp corners. | 12, second half |
| S8.7 | Layers of a print. | 12, second half |
| S8.8 | Forces from joints, contacts and motion. | 12, second half |
| S8.9 | Speed, memory, cancel. | 12, second half |
| S8.10 | `CheckStrength` in the runner and the store of B2.2. No own route. | 12, second half |
| S8.11 | Card, colours, bent shape, phone. | 12, second half |
| S8.12 | Buckling, compressed thin walls. | 12, second half |
| S8.13 | Judge CalculiX, PC only. | 12, second half |
| S8.14 | Proof of milestone 12: clamp, hook of the rail, one arm of the lid of box 1, with a fault set of a fresh agent. | 12, second half |

### S11 — Ball joint and turning slide (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S11.0 | Answers JNT-1 to JNT-27. | more functions |
| S11.1 | No silent default for a kind. | more functions |
| S11.2 | The two kinds: record, commands, place, limits, connectors, free motions. | more functions |
| S11.3 | Window: place, move, limits, marks, tree, on PC and phone. | more functions |
| S11.4 | Poses, envelope, true gap of a ball, held or forced. | more functions |
| S11.5 | Travel with two and three movements, one path, directions for the order check. | more functions |
| S11.6 | Motion: turning slide, screw, motor on one freedom. | more functions |
| S11.7 | Motion: ball, friction, stop on the lean. | more functions |
| S11.8 | PROOF. A lamp head on a ball and a nut on a screw, with their faults, by a fresh agent. | more functions |

### S9 — Printed board, one layer (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S9.0 | Answers of P1: cases 1 to 14, 19, 21 to 26 and 33. The sheet gives only 1 to 11 and 23 to 26, but PCB6, 7, 11 and 12 need the others. | step 11 |
| S9.1 | Decisions A and B, empty module `Design.Boards`. | step 11 |
| S9.2 | Shapes, exact gap. | step 11 |
| S9.3 | Footprints and first library. | step 11 |
| S9.4 | Saved data: board, footprint, plate face. | step 11 |
| S9.5 | Saved data: parts, places, adapter to the connections. | step 11 |
| S9.6 | Saved data: tracks, printed text. | step 11 |
| S9.7 | `CheckBoard`. | step 11 |
| S9.8 | Heat of a track. The network gets an LED: a fixed voltage drop, low and high, and no current in reverse. | step 11 |
| S9.9 | Page of the board, read only. | step 11 |
| S9.10 | States, texts, card. | step 11 |
| S9.11 | Place the parts. | step 11 |
| S9.12 | Draw the tracks. | step 11 |
| S9.13 | Link with the box. | step 11 |
| S9.14 | KiCad writer. | step 11 |
| S9.15 | Judge KiCad, PC only. First step: install KiCad for the present user, from the file that P0.282 checked. | step 11 |
| S9.16 | Own line font. | step 11 |
| S9.17 | Gerber and drill writer. | step 11 |
| S9.18 | Independent reader. Another agent than S9.17. | step 11 |
| S9.19 | Pack for the maker. It uses the ZIP writer of B7.6. | step 11 |
| S9.20 | Paper 1:1, first power-up sheet. | step 11 |
| S9.21 | End of P1. Shown on "où on en est", with no stop. | step 11 |

### S10 — Board with two layers, robot board, then MACHINES STOP 4 (second lane)

| Phase | Content | Milestone |
|---|---|---|
| S10.0 | Answers of P2 and P3: cases 15 to 18, 20, 27 to 32. | step 11 |
| S10.1 | Vias, second side, plane. | step 11 |
| S10.2 | Necks, lonely copper, spokes. | step 11 |
| S10.3 | Heat map. | step 11 |
| S10.4 | Connector current, supply range, signals. | step 11 |
| S10.5 | Finish a connection, then all. | step 11 |
| S10.6 | Motor driver board, window commands only. | step 11 |
| S10.7 | KiCad reader and comparison. | step 11 |
| S10.8 | Robot board, with modules. The robot is the second test robot of S7.14: six legs with two joints, 12 servos. The currents come from S6.5 on the walk K28. | step 11 |
| S10.9 | MACHINES STOP 4. First board. He decides alone if he orders it. | step 11 |

### Parked rows of the plan

| Phase | Content | Milestone |
|---|---|---|
| B16.7 | Package for the Mac. It waits for: a person with a Mac, and his yes to a new component (the Vulkan layer). Proof: the first guide on a real Mac. | more functions |
| B16.19 | ChatGPT and Gemini, with a sign-in page. It waits for: his wish. | more functions |
| B16.20 | The phone as a window on the project of the PC. It waits for: its own sheet, and his word: it opens the local network. | more functions |

## Order

This section gives the current order (G10 A and G12 item 11 A of 2026-12-06): first what waits for the owner, then the
lists "Next", "Parked" and "Dropped", then the rules. A pending row that no list names has no place yet. The section
"History of the order" keeps each earlier order with its date. A session that changes the order changes these lists, and
adds a dated paragraph to the history.

### The stage

Small printed objects: boxes and tools. The stage ends when a chosen object goes together on the screen, as
the app predicted. No print is asked. Only the owner says that the stage is finished. At the same time, we start our own calculation of motion. If the two need the same thing, the objects come first.

Machines and drones come next, then the motion of the human body. A future stage never blocks the present stage. This text was in
the charter until 2026-12-24 (TASK-0639).

### Waiting for the owner

- The mirrored STL files of a robot of the owner (Q12 A of P0.210).

### Next

`node eng/lane/lane.js next B` prints the next free row of a lane. The lanes B, B2, S and S2 run at the same time (ADR-0291).
Each line below cites its promise (`docs/CHARTER.md`) or its old objective (`docs/charter-numbers.md`), or it says "Track 0".
`ObjectiveReferenceGateTests` holds it (P0.219, ADR-0288 item 3).

1. The preparations of the lanes: the rows P0.273 to P0.296. Track 0.
2. The lanes of the boxes: from a right verdict to box 1 and box 2, then the screws and the other functions. Promises 1 and 9.
3. The lanes of the calculation: the bars, our own calculation of motion and strength, the electronics, the ground and the boards. Promises 1
   and 9.

### Parked

- P22b and K29 — a measure must ask for each one (ADR-0207). K14.0, K14 and R24: the rows of S1, S4 and S8 replace the calculation.
  The robot of the owner is a measure only (G3 A).
- R42 and R44 — an edit of a value before the accept, and a list of the steps of undo (ADR-0214 item 7). No row yet.

### Dropped

- P24 — the record of a run of an external program, until a real run needs a record (G12 item 3 A).
- The draft for a long task of ADR-0214 item 5: the fork of the agent of P27 replaces it (G2 A).

### The rules

1. Track 0 comes first. Each phase in it removes a condition that blocks other work. The section "History of the order"
   gives the dated exceptions.
2. A link "After X" in a row is a technical need. An order preference is in this section only (G3 A of 2026-12-06).
3. A row that changes the probe of the determinism hash ends with step 10 of `docs/android-test-sheet.md` on the phone, and
   the ledger records the hash (G12 item 8 A of 2026-12-06).

The field `depends-on` of each task file holds the same order. `TaskGovernanceGateTests` verifies
that each dependency names a task.

## History of the order

Each paragraph below gave the order on its date. The section "Order" replaces them. Rules 2 to 4 of the earlier list describe
work that is done.

The rules and the dated order until 2026-12-06:

1. Track 0 comes first. Each phase in it removes a condition that blocks other work. Two exceptions
   are on record: P0.23 to P0.25 must be done before R2 and before P0.22, which R5 does not need. P0.13 and
   P0.15 must be done before R2, because the tests of R2 need a serial read and a native backend
   that surely ran. P0.26 must be done before R3: the owner answered question Q1 of the codebase
   review of 2026-10-12 on 2026-10-12. P0.27 holds three low findings and has no place in the order. The
   codebase review of 2026-10-13 put P0.28 before R6 (question Q1, answered by the owner on 2026-10-14). P0.29 comes
   after R6, except the parts that R6 takes. P0.30 and P0.32 come before R7 (the owner answered
   questions Q1 and Q2, D7, of the codebase review of 2026-10-17 on 2026-10-17). The order of the owner of
   2026-10-27: P0.33, P0.32, R7, TASK-0040, then P0.31, whose findings are medium or low. The codebase review of
   2026-10-28 puts P0.34, which holds a high finding, before P8a, and P0.35 and P0.36 after P8a, by the rule of
   `docs/templates.md`, section 7. On 2026-10-28, after P8f, the owner put P0.36 and then P0.35 before P8c, because
   a defect of P0.36 can put a wrong rename into the document file.
   The second codebase review of 2026-10-28 puts P0.37 and P0.38, which hold high findings, before K2a, and P0.39
   and P0.40 after K2a, by the rule of `docs/templates.md`, section 7. On 2026-10-28, after K2b, the owner put P0.40
   before K3a and before P0.39, because findings E76 and V32 of P0.40 are risks to the data of the work after K2b.
   On 2026-10-29, after P0.40, the owner put K3a before P0.39.
   The codebase review of 2026-10-29 puts P0.41, which holds a high finding, before K0b, and P0.42 and P0.43 after
   K0b, by the rule of `docs/templates.md`, section 7.
   The second codebase review of 2026-11-03 puts P0.76, which holds medium and low findings, after R13, by the rule of
   `docs/templates.md`, section 7. On 2026-11-03 the owner gave the order "merge, fix E128 and E129, then R13", so
   P0.75, which holds two medium findings, comes before R13. The owner added R13 to the plan on 2026-11-03, after
   P0.75 and before P0.76. On 2026-11-04 the owner gave the order "merge when green, then fix R-0051", so P0.77 comes
   after R13 and before P0.76.
   The codebase review of 2026-11-05 puts P0.78 and P0.79, which hold medium and low findings, after the next
   product phase, by the rule of `docs/templates.md`, section 7. Q1 of that review asks for the next product phase.
   The codebase review of 2026-11-05 (b) puts P0.82, which holds a high finding, before the next product phase, and
   P0.83 and P0.84, which hold medium and low findings, after it.
   On 2026-11-05 the owner gave the Android order and a standing order for an autonomous run until 2026-11-08. The
   next product phase is R14a, so the order is P0.82, R14a, P0.83, P0.84, then R14b to R14f. R14g comes inside the
   redesign of the desktop.
   The codebase review of 2026-11-06 puts P0.85 and P0.86, which hold medium and low findings, after the next product
   phase, K6b, by the rule of `docs/templates.md`, section 7.
   On 2026-11-05 the owner answered A to Q1, the redesign of the desktop, and then, because the redesign is still work
   in progress, gave the order "Ok": P0.78 and P0.79 now, and then K4.
   On 2026-11-05 the owner answered the four questions of K4: the boolean first, a new project, one face for each
   curve of a profile, and the references by identity in a later slice. So K4a comes first, then K4b, then K4c.
   On 2026-11-05 the owner put P8h (TASK-0186) on the task list for a later session, from the module-declaration
   proposal of the desktop redesign. It comes after K4c, unless the owner gives another order.
   On 2026-11-08 the owner put R17a (TASK-0314) and R17b (TASK-0315) on the task list, from the proposal on the
   selection of the document. R17a comes after R16p (Q6 A), and R17b after R17a. They come after the slices of the
   redesign that the owner ordered before them on 2026-11-08, unless the owner gives another order.
   On 2026-11-10 the owner put R18 on the roadmap, from the proposal on the gaps to the render (Q1 to Q7 A). R18a
   (TASK-0332) and R18b (TASK-0333) come after P0.139, R17a and R17b, and they can run at the same time in two
   worktrees. R18c to R18j follow in their order; each opens its task when it starts. Each slice merges after green
   continuous integration, and its session sends its picture beside the render (Q7 A).
   On 2026-11-10 the owner asked for the responsive layout of the app, at the phone sizes and in small windows, after
   the close of R17a and before R18a and R18b. R19 (TASK-0336) does it; a layout that works on the desktop is not a fault.
   On 2026-11-14 R18j (TASK-0359) compared the window with the render at the other sizes of the brief; R18k to R18n follow
   in that order, under the recommended answers of the order of the owner of 2026-11-14 (Q1 A, Q2 A, Q3 B, Q4 A).
   On 2026-11-12 the owner put the assembly work on the roadmap (ADR-0126, answers D1 to D7), after the current queue and
   the 2D drawing track up to P10c: K10, then P11 and P13 (P13 can run with P11), R23, K11, K12, P14, K13, P12, R24,
   and K14 after them. Each phase opens its task, and its ADR when it changes the Document or the contract, at its start.

   On 2026-11-15 the owner answered the decisions of the design file of the assemblies and of the work with an agent
   (ADR-0157, which amends ADR-0126 item 8). After P10c: K10; then K15, K16 and R26, which can run at the same time, then K11
   and P17; then P15, P16 and R25; then K17, P11 (P11.0 first), P18, R23 and R27, with P13 at the same time as P11; then K12,
   P14, K13, P12 and R24; then P20, K21, P19, K18 and R28; then K19, K20, K22, R29 and P8b, each on its own decision, and
   K14 after R24. The model of a move of a part waits for the measure of K10 (R-0070).
   The codebase review of 2026-11-17 puts P0.162, which holds medium and low findings, after the next product phase, P10c,
   by the rule of `docs/templates.md`, section 7.
   On 2026-11-18 the owner answered the design file of the 2D views (ADR-0162, which amends ADR-0157 item 11). After P10c:
   P0.162; R30g beside R30a, R30b and R30c; then R30h; then R30d, R30e, R30f and R30i; then K10 and the rest of the order
   of 2026-11-15.
   The codebase review of 2026-11-18 comes after R30b (the order of the owner "review after R30b") and puts P0.165, which
   holds medium and low findings, after the next product phase, R30c, by the rule of `docs/templates.md`, section 7.
   The second codebase review of 2026-11-18 comes after the Section action of R30h (v0.396, the answer of the owner "Start
   the review"). It puts P0.166, which holds a high finding, before the next product phase, R30e, and P0.167, which holds
   medium and low findings, after R30e, by the rule of `docs/templates.md`, section 7. P0.165 can come before R30e.
   On 2026-11-19, after the merge of P0.169, the owner gave the order "start the left panel task, add the roadmap row". R31a
   (TASK-0419) comes now, and R31b after it; then the rest of the order of 2026-11-18. On 2026-11-20, after the merge of
   R31a, the owner gave the order "start R31b" (TASK-0420). On 2026-11-20, after P0.167, the owner gave the order "Yes, start
   R30f" (TASK-0422).
   On 2026-11-20 the owner ordered a run until 2026-11-22 09:00 and answered four questions. P0.170 (TASK-0427) records the
   scenarios of R20a and R20c and the answer on R-0064. R30f made the codebase review due, so it comes next; then R20d,
   because R-0065 is due on 2026-11-26; then R30i, R20e, and K10 with the bookcase as its first case (R-0070).
   The codebase review of 2026-11-20 (TASK-0425) puts P0.171 (TASK-0426), which holds medium and low findings, after the next
   product phase, R20d, by the rule of section 7; R30i comes after P0.171.
   The codebase review of 2026-11-21 (TASK-0430) comes after K10a and puts P0.172 (TASK-0431), which holds medium and low
   findings, after the next product phase. Its answer Q1 A (the standing order of 2026-11-20) makes K15 the next product
   phase, in a first slice for bodies of plane faces; K16 and R26 follow.
   The second codebase review of 2026-11-21 (TASK-0437) comes after K11 and puts P0.174 (TASK-0438), which holds medium and
   low findings, after the next product phase. Its answer Q1 A (the standing order of 2026-11-20) makes P17, the guide for an
   agent, the next product phase; R26 and K10b stay open.
   The third codebase review of 2026-11-21 (TASK-0448) comes after R26 and puts P0.180 (TASK-0449), which holds medium and low
   findings, after the next product phase. Its answer Q1 A (the standing order of 2026-11-20) makes P15 the next product
   phase with the design answers Q2 to Q5 A, and K15d alongside; the session starts K15d, and the owner starts P15.
   The codebase review of 2026-11-23 (TASK-0460) comes after P15b and puts P0.187 (TASK-0461), which holds medium and low
   findings, after the next product phase. Its question Q1 asks the owner if R25 comes before P16; Q2 to Q4 decide the design
   of P16.
   On 2026-11-23 the owner answered "all A" to Q1 to Q6 of that review and ordered "Start R25". Q1 A: R25 (TASK-0462) is the
   next product phase, and P16 comes after it with the answers Q2 to Q4 A, which its row records. So P0.187 comes after R25.
   On 2026-11-24 the owner ordered "Start P16": P16 (TASK-0463) comes after R25, with the answers Q2, Q3, Q4 and Q6 A.
   On 2026-11-24, after P16, the owner ordered "Start P0.187" (TASK-0461), with the finding V235 of the answer Q8 A.
   K15a (TASK-0432) starts before K10b: K10a is done, and the support of the lamp waits for the sizes of the owner
   (R-0070).
   On 2026-11-25 the owner answered "all A" to the open questions Q1 to Q7 and Q9 and to the three questions of P16, and
   ordered "Start P0.188" (TASK-0464). The new rows R32a, R32b, R33 and P21 come after P0.188 and before K17, in that order:
   each one is small, and three of them close a register entry. Then the order of 2026-11-15 continues with K17 and P11,
   P11.0 first on the model of placements of Q1 A. K10b waits for the sizes of the owner (R-0070).
   The same day the owner chose stand-in sizes for the lamp and ordered K10b after R32a (TASK-0466). K10b found the gaps
   K23 and K24; K24 comes before K12, because the travel of the pivot needs the pair check of the parts with holes.
   The codebase review of 2026-11-25 (TASK-0467) comes after K10b and puts P0.189 (TASK-0468), which holds medium and low
   findings, after the next product phase, R32b. Its question Q1 asks the owner if R32b stays next; Q2 to Q4 decide the
   corrections of E242, T197 and the bound of K24.
   On 2026-11-26 the owner answered "All A, merge it" to Q1 to Q4 of that review. Q1 A: R32b (TASK-0469) is the next product
   phase, and then R33, P21, K17 and P11; P0.189 comes after R32b. Q2 A and Q3 A decide the corrections of E242 and T197 in
   TASK-0468, and Q4 A goes to row K24.
   On 2026-11-26, after the merge of P21 (v0.454), the owner answered the open points: a rewrite of the history for V238
   ("Rewrite anyway"), project files on the phone (new row R34), ADR-0189 as it is, and a task for the order of R-0080 (new
   row K25). R35 gives the values of R-0059 and R-0061 in one run on the phone. The same evening the owner gave a standing
   order until 09:00 on 2026-11-27: P0.190 (TASK-0472) records the rewrite and the answers, then P0.189 (TASK-0468), then
   P11.0. K17 is done since v0.427 (TASK-0443), so the order of 2026-11-15 continues with P11; the sentences above that put
   K17 after P21 were false. R34, R35 and K25 come after P11.0 unless the owner moves them.
   On 2026-11-28 the owner gave a standing order until 09:00 on 2026-11-29 ("same as every previous week"). After P11.0
   (TASK-0474) the codebase review of 2026-11-28 (TASK-0475) puts P0.192 (TASK-0476), which holds the high finding E246, before
   the next product phase, and P0.193 (TASK-0477), which holds the medium and low findings, after it. Its question Q1 asks the
   owner if K25 comes before R34 and R35, because R34 and R35 need a check on the phone.
   The standing order of 2026-11-28 answers Q1 A and Q2 A of that review (TASK-0476): after P0.192, K25 is the next product
   phase, then P0.193, then R34 and R35.
   After P11a (TASK-0479) the second codebase review of 2026-11-28 (TASK-0487) finds no critical or high finding, so P0.201
   (TASK-0488), which holds the medium and low findings, comes after the next product phase, P11b. R34 and R35 follow, when
   the owner can check the phone. Its question Q1 asks the owner if a joint whose parent is not live still holds its child.
   The standing order of 2026-11-28 answers Q1 A (TASK-0489): such a joint does not hold its child; P0.201 does it with E254.
   After P0.201 the session did K12a (TASK-0490) and K12b (TASK-0491), the travel of a pivot and of a slider, before K24, against
   the order of 2026-11-25 above; it found that sentence only after K12b (P0.202, TASK-0492). The travel refuses each pair above the bound
   of work, as the pair check does, so the lamp case of K10b has no travel until K24. K24 stays the next row of track K.
   After P14 (TASK-0494) the third codebase review of 2026-11-28 (TASK-0495) finds no critical or high finding, so P0.203
   (TASK-0498), which holds the medium and low findings, comes after the next product phase. The lanes of K23 (TASK-0496) and
   R23 (TASK-0497) merge after the review. Its question Q1 asks the owner which role a boolean of two roles takes.
   After R23 (TASK-0497) the codebase review of 2026-11-29 (TASK-0501) finds no critical or high finding, so P0.204
   (TASK-0502), which holds the medium and low findings, comes after the next product phase. K24 waits for the answers of
   the owner to its questions; R27 is the next row of the window lane. Its questions Q1 and Q2 ask the owner how a hole on a
   turned body is measured and what a comma in a pad gives.
   On 2026-11-30 the owner answered the questions of K24, of R-0070 and R-0079, and of findings E6, E17 and E39 (P0.205,
   TASK-0506). A lane of the phone does R35, then R34, with the owner at the phone. The next rows: P0.206 and P0.207, then
   K24 with its answer.
   On 2026-12-01 the owner said "start P0.206" (TASK-0507). The next rows: P0.207, then K24.
   On 2026-12-04 the owner answered three questions of a planning session (TASK-0509, P0.208). Q1 A: a codebase review
   after more than fifteen product milestones or on the call of the owner, and a self-review of each task (`docs/templates.md`,
   sections 2 and 7). Q2 A: a council of review agents examined the architecture one time
   (`e4ded768:docs/proposals/2026-12-04-architecture-council.md`). Q3 A: the two hexapod robots of the owner become the test case
   after K24, with the new rows K26, K28 and P22a and the mesh bodies in K24. The high findings C1 and C2 of the council go
   into a task before the next product phase (`docs/templates.md`, section 7), and they wait for the owner. The proposed
   next rows, which wait for the answers to the questions of the proposal: P0.207, the task of C1 and C2, K24, K26, K28,
   then P22a. `e4ded768:docs/proposals/2026-12-04-queue-motion-and-fem.md` proposes more rows, the place of R24, P12 and P13, and the
   wording of the objectives for motion simulation and FEM, in its questions Q1 to Q13.
   On 2026-12-04 the owner ordered a session that finishes the queue alone. It did P0.207 (TASK-0510) and K24 (TASK-0493).
   Then the owner said "Merge P0.208" (TASK-0509, v0.493), so the rule of Q1 A applies: 4 product milestones follow the
   review of v0.484, and the limit is fifteen. The next rows: the task of C1 and C2, which waits for the owner, then K26,
   K28 and P22a.
   On 2026-12-04 the owner answered "C1 A, C2 A, Q1-Q13 all A" in the planning session. P0.210 (TASK-0511, ADR-0207)
   records Q1 A to Q13 A, and P0.211 takes C1 and C2 before the next product phase. The next rows: P0.211, P0.209 (the
   measure of the robots), K26, K27, P22a, K28, R36, then R37, the SIXpack from start to end. After R37: the Spiderbot V6,
   P22b, K29, K14.0, R24, P12 and P13 (Q6 A). Objective 13 (very large scenes) and track V stay directions with no new
   row (Q11 A).
   P0.209 (TASK-0514, v0.497) measured the robot files. Each SIXpack file gives a solid, and each of its pairs gets a class, but
   one check of its 7 files passes the limit of work; 6 of the 17 Spiderbot files give no solid. Its questions Q1 to Q4 wait for
   the owner (R-0091), and none of them stops K26. The next rows: K26, K27, P22a, K28, R36 and R37.
   K26 (TASK-0515, v0.498, ADR-0209) gives a connector on a mesh body: a mode and nine numbers in the frame of the STL
   file. The next rows: K27, P22a, K28, R36 and R37.
   K27 (TASK-0516, v0.499, ADR-0210) gives the class of a pair with a mesh body from the crossings of the triangles and one
   test of a point inside: one check of the 7 SIXpack files takes 3.3 s to 5.5 s. R-0092
   records that a contact of two meshes now costs more work. The owner answered R-0091 Q1 A to Q4 A, so
   P0.213 corrects the message of a triangle with no plane. The next rows: P0.213, P22a, K28, R36 and R37.
   On 2026-12-05 and 2026-12-06 the owner answered Q1 to Q5 of the model of the interaction of the person and the agent
   with A (R-0094). P0.216 (TASK-0522, ADR-0214) records them: P26, R43 and P27 from `main`, P17b after the merge of
   `constraints-record`, and both P17b and P27 before R37. The next rows: P26, R43, P27, P17b, then R37.
   On 2026-12-06 the owner answered "Finish now" to the question "Should I finish K28 step 2 and R37 now, or should R37 wait
   as ADR-0214 says?". ADR-0215 item 6 amends ADR-0214 item 6. K28 step 2 (TASK-0524, v0.507) adds the query `CheckPoses`.
   The next rows: R37, then P26, R43, P27 and P17b.
   R37 (TASK-0525, v0.508, ADR-0216) takes the SIXpack from the files of the owner to a URDF file. The next rows: P26, R43, P27
   and P17b, then the Spiderbot V6, P22b, K29, K14.0 and R24.
   P26 (TASK-0526, v0.509, ADR-0217) gives a reason with a reject. The next rows: R43, P27 and P17b, then the Spiderbot V6,
   P22b, K29, K14.0 and R24.
   R43 (TASK-0527, v0.510, ADR-0218) gives the consequence on Accept. The next rows: P27 and P17b, then the Spiderbot V6,
   P22b, K29, K14.0 and R24.
   The records of the constraints were made on the branches `owner-review-2026-12-04` and `constraints-record` and not merged.
   P0.217 (TASK-0523, ADR-0213) records the answers of 2026-12-05 to the review of the owner on the PC
   (`e4ded768:docs/proposals/2026-12-04-owner-review-pc.md`): "All A" to Q1 to Q7 of
   `e4ded768:docs/proposals/2026-12-05-constraints-shared-context-and-roadmap.md`, the joint at the current place kept, "All A" to C1
   to C6 of `e4ded768:docs/proposals/2026-12-05-the-constraints-of-an-assembly.md`, and the constraints in the view. The next rows:
   P26, R43, P27, P17b, P11c and R38, then R37. After R37: P11d, P11e, R38b, P23, R39, P25 and R41, with the shelf from start
   to end as the second scenario of the person and the agent; then the Spiderbot V6, P22b, K29, K14.0, R24, P12 and P13. K30
   comes after P13. R40 has no place in the order yet.
   On 2026-12-06 the owner answered "All A" to G1 to G12 of the review of the roadmap by five agents with no earlier context
   (`e4ded768:docs/proposals/2026-12-06-goldfish-review-of-the-roadmap.md`). P0.217 records them, and the lists of the section "Order"
   replace this list. `main` finished R37 before the answers, so G5 A does not split it, and G8 A and G11 A use the next rows.
   On 2026-12-06 the owner answered "All A for Q1-Q6" of the review of the phone (`e4ded768:docs/proposals/2026-12-06-owner-review-phone.md`).
   R46, R47 and R48 go first in the list "Now", and R49 follows P11c1 in the lane of the constraints.
   P0.217 merged `main` after R43 and became v0.511. P26 and R43 are done, so the lane of the agent starts with P25.
   On 2026-12-06 the owner said "Start new P27". P25 changes the contract and waits for the owner, so P27 (TASK-0529, v0.513,
   ADR-0220) came first in the lane of the agent and gives the fork of the agent. The lane of the agent is now P25, P17b and P29.
   R46 (TASK-0528, v0.512, ADR-0219) keeps the document of the phone. It merged after P27, which left v0.512 to it. The next
   rows: R47 and R48, after the codebase review that the gate makes due. The codebase review of 2026-12-06 (TASK-0530,
   v0.514) finds no critical or high finding, so R47 comes next. R47 (TASK-0531, v0.515, ADR-0221) gives the phone the scale
   of the display and targets of 48 dp. R48 (TASK-0532, v0.516, ADR-0222) names the home screen "Start" and gives the views
   a home view. The order of the owner of 2026-12-06 for R46 to R48 is done; the next row is P0.219.
   On 2026-12-07 the owner said "Start P17b". P17b (TASK-0533, v0.517, ADR-0223) sends the commands of an agent on the desktop
   to its fork. The lane of the agent is now P25 and P29, and the next row is P0.219.
   On 2026-12-07 the owner said "start P0.219". P0.219 (TASK-0534, v0.518) adds objective 21 to the charter, and R47,
   R48 and P0.219 leave the list "Now". The next row is P0.218.
   On 2026-12-07 the owner said "go". P0.218 (TASK-0535, v0.519) adds `ShippedGateTests` and leaves the list "Now". The
   next row is R41.
   On 2026-12-08 the owner said "Start R41". R41 (TASK-0536, v0.520, ADR-0224) makes "Open project..." show project files
   only and leaves the list "Now". The next rows: K33 in the lane of the constraints, and P25 in the lane of the agent, which
   changes the contract and waits for the owner.
   On 2026-12-08 the owner said "Start K33". K33 (TASK-0537, v0.521, ADR-0225) gives one tolerance of 0.01 mm. The owner chose
   the value and kept the rule of K27 for a mesh pair whose triangles cross, so the SIXpack part of its acceptance went to
   R-0098, which P11e decides. The next row of the lane of the constraints is P13a.
   On 2026-12-09 the owner said "Start P13a". P13a (TASK-0538, v0.522, ADR-0226) gives the Document requirements with a
   value, a unit, references and a status. The owner took the recommended option of its four questions. The next row of
   the lane of the constraints is K32.
   On 2026-12-10 the owner said "Start K32". K32 (TASK-0539, v0.523, ADR-0227) makes a joint follow a move and an edit of its
   bodies, and gives a body an origin for its shown name and its place. The owner took the recommended option of its three
   questions. The next row of the lane of the constraints is P11c1.
   On 2026-12-10 the owner said "yes" to P11c1. P11c1 (TASK-0540, v0.524, ADR-0228) gives a joint at the current place of the
   child, a connector from numbers on each body and "Joint" on each body. The owner took the recommended option of its four
   questions. The next row of the lane of the constraints is R49, and the run of the phone can start (R-0090).
   On 2026-12-10 the owner said "Start R49". R49 (TASK-0541, v0.525, ADR-0229) counts the pairs of bodies that overlap with
   no joint between them in the status line and in the first row of the panel. The owner took the recommended option of its
   three questions. The next row of the lane of the constraints is P11d1.
   On 2026-12-10 the owner said "Start P11d1". P11d1 (TASK-0542, v0.526, ADR-0230) proves the closed forms of several
   `planar` parents with tests, in an internal class with no caller. The owner took the recommended option of its two
   questions. The next row of the lane of the constraints is P11c2.
   On 2026-12-10 the owner said "Start P11c2". P11c2 (TASK-0543, v0.527, ADR-0231) adds the kind `planar` and the query of
   the free motions. The owner took the recommended option of its four questions. The next row of the lane of the
   constraints is R38, with R40.
   On 2026-12-11 the owner said "go". The owner split R38 with R40 into R38a, R38c and R40, and took the recommended option of
   four questions. R38a (TASK-0544, v0.528, ADR-0232) shows the constraints in the view. The next row of the lane of the
   constraints is R38c.
   R38c (TASK-0545, v0.529, ADR-0233) gives "Fix here" and "Face on face" on the ring. The next row is R40.
   On 2026-12-11 the owner took the recommended option of the three questions of R40. R40 (TASK-0546, v0.530, ADR-0234) gives
   the kind of each dimension. The lane of the constraints has no open row of R38 with R40 now.
   On 2026-12-12 the owner said "Start P18" and took the recommended option of its four questions. P18 (TASK-0547, v0.531,
   ADR-0235) gives the groups of bodies. The next row of the lane of the constraints is P11d2, after a codebase review.
   On 2026-12-13 the owner said "Start the review". The codebase review of 2026-12-13 (TASK-0548, v0.532) finds one high
   finding, E271: the follow of a boolean gives a body two parent joints or closes a loop. Its question Q1 waits for the owner,
   and a task of track 0 corrects E271 before P11d2.
   On 2026-12-13 the owner took Q1 A of the review and said "Start P0.220". P0.220 (TASK-0549, v0.533, ADR-0236) refuses a
   boolean that would break the tree of the joints. The next row of the lane of the constraints is P11d2.
   On 2026-12-13 the owner said "Start P11d2" and took Q1 B, Q2 A, Q3 B and Q4 A. P11d2 (TASK-0550, v0.534, ADR-0237) gives
   a body several parent joints. The owner chose a task of its own for finding V246, P0.221, before the next product row.
   On 2026-12-13 the owner said "Start P0.221" and took the scope "Actions and taps" and the seam "Real state, small port".
   P0.221 (TASK-0551, v0.535, ADR-0238) moves the dispatch of the window into a class that a test drives.
   On 2026-12-14 the owner said "Start P11e" and took "Overlap at samples", "No fault, marked" and "Keep it". P11e
   (TASK-0552, v0.536, ADR-0239) makes an overlap of a joint pair a fault and closes R-0098. The next row of the lane of the
   constraints is R38b.
   On 2026-12-14 the owner said "Start R38b", chose the drag of the body itself and the gizmo with locked axes, the unit rule,
   the card from the ring and the press on a selected body only, and split the row into R38b1 and R38b2. R38b1 (TASK-0553,
   v0.537, ADR-0240) gives the gizmo, the drag of a move and the card. The next row of the lane of the constraints is R38b2.
   On 2026-12-14 the owner said "Start R38b2". R38b2 (TASK-0554, v0.538, ADR-0241) gives the drag of the selected body itself,
   and completes R38b.
   On 2026-12-14 the owner said "Start P23" and took "Last one at subscribe", "Also PUT /context", "Check at the post" and
   "Close as accepted". P23 (TASK-0555, v0.539, ADR-0242) gives the context of the person and the targets of a proposal on the
   surface. The next row of the shelf is R39.
   On 2026-12-15 the owner said "Start R39" and took "On each change", "Amber outlines", "Summary + Yes" and "Scripted agent
   test". R39 (TASK-0556, v0.540, ADR-0243) gives the window part: the send of the context, the targets in amber and the card
   of a question. The next row of the shelf is P28.
   On 2026-12-15 the owner said "start" and took "Records of data", "Move into the harness", "Fixture that needs files" and
   "Tests and a program". P28 (TASK-0557, v0.541, ADR-0244) gives one harness for the scenarios and the program
   eng/scenario-run. The next row of the shelf is P12.
   On 2026-12-15 the owner said "Start P12" and took "SetBoxSize + SetCylinderSize", "From a selected face", "Show what the
   edit changed" and "Diameter". P12 (TASK-0558, v0.542, ADR-0245) gives the two edits of a size, "Set size" in the window and
   the note of the status line. The next row of the shelf is R45.
   On 2026-12-15 the owner said "Start R45", and chose "P25 first, then R45", because R45 needs a removal. The owner took
   "A consumer with no output", "All, datums frozen", "Card if dependants" and "Card + tree". On 2026-12-16 the owner chose
   that "Dimensions" makes room for "Remove" on a small ring, and asked for a ring that turns: row R50, with no place in the
   order yet. P25 (TASK-0559, v0.543, ADR-0246) gives `RemoveBody`, the dependants and their place in the window. The next
   row of the shelf is R45.
   On 2026-12-16 the owner took "Tests + run sheet", "Claude Code, real", "Small in R45, else row" and "Size row under
   volume". R45 (TASK-0560, v0.544, ADR-0247) runs the four examples in the window, names the other body of a joint, and gives
   the size of each body in the preview. R45 stays open until the owner runs `docs/guides/r45-the-shelf-with-the-agent.md`.
   On 2026-12-18 the owner ordered the session to work the list alone until 2026-12-20, and took "All a" for Q1 to Q5 of
   P13b and P19. P13b (v0.553, v0.554), P19 (v0.555) and K18 (v0.556) are complete. P19 added row R51, the drawing of a screw
   (ADR-0255 item 6), after K18; R51 (TASK-0573, v0.557, ADR-0257) completes it. The list "Next" then holds only rows that
   wait for the owner or for a measure.
   On 2026-12-18 the coordinator passed on the order of the loop: the rows with no place, R50 and then P20, in that order.
   R50 (TASK-0577, v0.561, ADR-0261) gives the ring that turns. The owner took "all a" for Q0 to Q4 of P20; P20a
   (TASK-0578, v0.562, ADR-0262) gives the instances, and row P20b keeps `MakeIndependent`. K21 (TASK-0579, v0.563,
   ADR-0263) gives the patterns, whose copies are instances. K20 (TASK-0580, v0.564, ADR-0264) gives the access of a tool.
   P20b (TASK-0581, v0.565, ADR-0265) gives `MakeIndependent`. R29 (TASK-0582, v0.566, ADR-0266) gives the drag of a face.
   R28 (TASK-0583, v0.567, ADR-0267) gives the scenario of the bookcase; P20 and K18 were complete, so it left the list "Parked".
   After R28 the list "Next" was empty. On 2026-12-18 the session asked the owner and started the recommended row while it
   waited: K6c (TASK-0584, v0.568, ADR-0268), the button of ADR-0070.
2. R2 blocks each later phase in track R. No mesh leaves the geometry backend today.
3. K4 needs K0, K1 and K2. Do not start K4 before the reference model exists.
4. The path to the milestone "CAD on one part" (the owner, 2026-10-27, KD2): R7b, R8a, R8b, the codebase
   review when its gate makes it due, P8a, P8f, P8c, R10, K2a, K2b, K3a, K0a, K0b, then K0c. R9 comes after the
   milestone. The owner answered the questions of the codebase review of 2026-10-29 on 2026-10-29, A to each: K0b
   splits into K0b, the engine and HTTP, and K0c, the desktop.
   The owner answered the questions of the second codebase review of 2026-10-28 on 2026-10-28, A to each: K2
   splits into K2a and K2b on the path, and the rest of K2 comes after the milestone with the rest of K3.
   `e4ded768:docs/proposals/2026-10-27-path-to-cad-decision-sheet.md` gives the analysis. A slice of a phase has a
   letter after its number (K0a, K0b, K3a), so that the review gate reads it as a phase of its track.

Phase R6 gave the first objective that the owner named: create a box, subtract a second box, and
observe the cut. P0.28 and R6 shipped it at v0.74, on 2026-10-16. The milestone "CAD on one part" (a sketch with
constraints, an extrude, and a solid that follows an edit of the sketch) was complete at v0.109, on 2026-10-29 (K0c).
Until TASK-0509 this paragraph called it the next milestone. The current test case is the assembly of row K24 and of
the rows of the order of 2026-12-04.

2026-12-19 (TASK-0610): the run of the phone of step 10 leaves the list "Waiting for the owner", because it gave the hash of
the current probe on the S23 Ultra and R-0090 closed. Row R46 still waits for the steps 8, 13 and 14 on the phone (R-0097).

2026-12-19 (TASK-0611): steps 8, 13 and 14 of the phone passed on the S23 Ultra, so the list "Waiting for the owner" names
steps 15 and 16 only. TASK-0610 left the line "Row R46 closes R-0088." under the files of the Spiderbot; TASK-0611 removes it,
because R-0088 closed at TASK-0528.

2026-12-19 (TASK-0612): steps 15 and 16 of the phone passed on the S23 Ultra and R-0097 closed, so the list "Waiting for the
owner" no longer names a run of the phone.

2026-12-23 (TASK-0638, ADR-0288): no code of the app starts before the owner says that the whole plan is finished, and the list
"Next" says so. Stage 2 of K14.0 is our own calculation of strength, and K22 no longer refuses the rounds. A later task writes the
rows of the new plan here.

## Not on a track

`docs/limits.md` holds each thing that the project does not do now, with the moment to read it again. An item
there has no phase. Only the owner opens it.
