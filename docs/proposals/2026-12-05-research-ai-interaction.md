# Research: how a person and an AI agent work together in the window of a CAD tool

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

TASK-0521 (P0.215) wrote this report on 2026-12-05. It is research and planning only. No product code, ADR, roadmap row or
guide changes. The short proposal that follows from it is `docs/proposals/2026-12-05-the-interaction-of-the-person-and-the-agent.md`.

## 0 Summary

- The repository already has the strongest part of a good model: a proposal that stays out of the log, a preview on a fork,
  an accept that applies only the result that the person saw, and one step of undo for the whole proposal. No shipped tool in
  the survey shows proposed CAD geometry over the model before the commit (section 3.2).
- The weak parts are the answers of the person and the second door. The person can only accept or reject, with no reason and
  no edit. An agent can still change the Document with `POST /commands`, and nothing in the window says that it did.
- The research agrees on four points. Make undo the main safety net and confirm only what is costly to reverse. Let the
  person answer with more than yes or no. Show the target and the effect, not a persuasive text. Mark who changed what.
- The proposal gives one model, "one door, two answers, two pointers, visible effects", with three rows and four questions.
  Five reviewers with no earlier context checked the first version, and the proposal records what they changed.

## 1 Method and limits

- Four research agents of this session searched the web on 2026-12-05, one for each theme: human-computer interaction (HCI)
  principles, shipped products, suggestion and review interfaces, and pointing and CAD agents. Each agent wrote its notes in
  the shared notes folder of the planning sessions (`ai-interaction-topic1-hci.md` to `ai-interaction-topic4-reference-cad.md`),
  outside the repository.
- "Opened" in this report means that a research agent read the page or the PDF text in this session. The fetch tool gives a
  summary of a page by a small model, so a paraphrase is one step away from the page text. "Abstract" means that only the
  abstract was read.
- The main session checked three claims again by itself: Horvitz principles 5 and 8 (from the PDF text), the Onshape merge
  and its undo, and the figures of Mozannar et al. Each check confirmed the claim. The other claims rest on the notes of the
  agents and were not checked again.
- Many pages of autodesk.com, ptc.com, helpx.adobe.com, canva.com and the ACM Digital Library refused the fetch (HTTP 403).
  Section 7 lists each source that the agents found and could not open. This report gives no claim from those sources.
- Some sources are from 2026. They are recent and not yet peer reviewed in all cases; the report says so where it matters.

## 2 What the repository has today

Each line names a file that this session read on `main` at `f69339a3`, or on the unmerged branch `constraints-record`.

| Part of the loop | What exists | Evidence |
|---|---|---|
| A proposal outside the log | `POST /proposals` with a summary of at most 120 characters and 1 to 16 commands; a queue of 8 open proposals; no route accepts or rejects | ADR-0092 items 1 to 3; `docs/guides/agent-loop.md` section 7 |
| A preview of the result | A fork of the Document replays the log and the commands; it gives the bodies added, removed and changed, the solver state, the measures and the checks | ADR-0185 items 2 to 10 |
| The preview in the window | Dashed amber lines of each new shape, the switch "Before, After, Both", a panel with the measures, the solver and the checks that change | ADR-0187 items 4 to 6 |
| The accept | The accept applies only when the result equals the preview that the person saw; else it holds the proposal with `W-API-PROPOSAL-RESULT-CHANGED` and shows the new preview | ADR-0188 item 6; guide section 8 |
| Undo | One proposal is one group in the log (`groupId`) and one step of undo, also after a save and an open | ADR-0188 items 1 to 3; `Engine.Contracts/Command.cs` |
| The text of a step | The window gives the summary of a proposal of two or more commands as the text of its step, in the session only. A proposal of one command, and each step after an open, show the text of the command; the Undo shows the text of the last step only | `3DEngine.App/StepTexts.cs` (`ExpectGroup`, `Seed`); `3DEngine.App/NativeThreeDEngine.cs` line 782 |
| Reject | The window calls `Reject(Guid id)`; no reason travels | `Engine.Api.Http/Proposals.cs` line 240; `3DEngine/HostedSession.cs` line 44 |
| A direct change | `POST /commands` applies a command at once. The guide says "Do not change the Document of a person with `POST /commands`", in text only | guide section 1, third rule; `Engine.Api.Http/Endpoints/CommandsEndpoint.cs` |
| Who changed it | No command records its author (ADR-0092, Context), except that `groupId` marks the commands of an accepted proposal (ADR-0188 item 1). The window shows "agent connected" while a client listens to the event stream | ADR-0092 Context; ADR-0188; `3DEngine.App/Ui/DesktopUi.Fixed.cs` line 322 |
| The selection | A state of the client (ADR-0007). The agent does not see it | ADR-0007, table "Permitted ephemeral state" |
| Planned: the context of the person | A message at each change of the selection, `GET /context`, targets of a proposal, a proposal with targets and no command as a question | ADR-0212 item 8 of `constraints-record`, rows P23 and R39 (branch `constraints-record`) |
| Planned: the propose-first rule | Row P17b adds the rule to the guide | row P17b (branch `constraints-record`) |

Two facts follow from the table:

1. Row P17b asks for a rule that section 1 of the guide already holds. The planning session reports that the review
   sessions changed the Document directly anyway. This session did not see those sessions, so it did not verify that report.
   A rule in text only is a rule that an agent breaks (`CLAUDE.md`, section "Method").
2. The owner review of 2026-12-04 (branch `constraints-record`), item 3, asks for "Accept, reject, and revise actions" and "a concise explanation". Revise
   does not exist. The explanation is the summary of 120 characters.

## 3 Findings of the survey

### 3.1 Act, propose or ask

- Horvitz (CHI 1999) lets a system do nothing, ask, or act, from the probability of the goal of the user and the expected
  cost and benefit of each choice. Principle 8: under uncertainty, "do less" but correctly, which saves costly undo.
  Principle 5: a dialog costs the attention of the user. https://erichorvitz.com/chi99horvitz.pdf (opened, checked again).
- Feng, McDonald and Zhang (2025) give five levels of autonomy of an agent: operator, collaborator, consultant, approver and
  observer. The level is a choice of design, apart from the capability. At the level "approver" the risk is a rubber stamp.
  https://arxiv.org/html/2506.12469v2 (opened).
- Magentic-UI (Microsoft, 2025) guards actions in three classes: always ask, never ask, and a judge for the middle. In a study
  of 12 persons, users found approvals of low-risk actions excessive and wanted a third answer beside approve and deny.
  https://arxiv.org/html/2507.22358v1 (opened).
- Warnings that come often lose their effect. Vance et al. (CHI 2017) measured habituation after the second exposure, and
  warnings that change their look resist it. https://www.cl.cam.ac.uk/events/shb/2017/vance1.pdf (opened). Akhawe and Felt
  (2013) measured click-through rates of about 10 % to 70 %.
  https://www.usenix.org/conference/usenixsecurity13/technical-sessions/presentation/akhawe (opened). Aza Raskin argues for
  undo in place of a warning. https://alistapart.com/article/neveruseawarning (opened).
- Anthropic reports that users accepted 93 % of the permission prompts of Claude Code, and calls it approval fatigue. This is
  data of a vendor, not peer reviewed. https://anthropic.com/engineering/claude-code-auto-mode (opened).
- Proactive help: Chen et al. (CHI 2025, 65 persons) found that proactive suggestions helped, but only 47 % preferred the
  frequent variant. https://arxiv.org/html/2410.04596v2 (opened). Pu et al. (CHI 2025, 18 persons) counted 12 % of
  interventions as disruptive, and the sense of ownership fell as proactivity rose.
  https://arxiv.org/html/2502.18658v4 (opened).

**For this repository:** a proposal is the right default for a change of the design, because a wrong change of geometry is
costly to find later. A confirmation for each small step will be ignored, so one proposal must carry one decision, and the
level of autonomy must be one visible setting (Amershi et al. G17, global controls).

### 3.2 How a change shows before the accept

- Most shipped tools apply at once and let the person reject by undo or by a new prompt: Zoo Zookeeper
  (https://zoo.dev/docs/zoo-design-studio/features/ml-ai/revertible-ai-changes, opened), the Figma agent
  (https://help.figma.com/hc/en-us/articles/37998629035799, opened), SOLIDWORKS LEO
  (https://blogs.solidworks.com/products/solidworks/meet-the-solidworks-ai-design-companions, opened),
  Blender MCP (https://raw.githubusercontent.com/ahujasid/blender-mcp/HEAD/README.md, opened).
- A few tools hold a change for review. Figma Make keeps edits as pending changes until the person clicks Apply
  (https://help.figma.com/hc/en-us/articles/42009840449175, opened). The Framer agent lists its fixes and applies only the
  ones that the person approves (https://www.framer.com/academy/lessons/polish-your-page-with-agents, opened).
- Onshape shows a compare of two versions: base in blue, target in red, each feature same, changed, missing or moved
  (https://cad.onshape.com/help/Content/compare.htm, opened). A merge chooses Keep, Merge or Replace for each tab, with no
  choice of a single change in a tab; the Undo icon does not reverse a merge, and a message with a link to revert stays until
  the person closes it (https://cad.onshape.com/help/Content/merge.htm, opened, checked again).
- Generative tools show variants. Fusion generative design shows outcomes as thumbnails, a scatter plot and a table
  (https://help.autodesk.com/cloudhelp/ENU/Fusion-GenerativeDesign/files/GD-EXPLORE-OUTCOMES.htm, opened). Photoshop Generative Fill gives variations, and a mask combines parts of
  them (https://www.adobe.com/learn/photoshop/web/combine-variations-generative-fill, opened).
- In research, Side Views (Terry and Mynatt, UIST 2002) keeps previews of a command on screen and updates them when the
  document changes (https://perso.lisn.upsaclay.fr/mbl/FundHCI/papers/Terry-UIST02.pdf, opened). Chateau (Igarashi and
  Hughes, UIST 2001) takes the selection as a hint and shows suggested operations as thumbnails
  (https://cs.brown.edu/~jhughes/papers/Igarashi-ASI-2001/main.htm, opened). Parallel Paths (Terry et al., CHI 2004) keeps
  alternatives side by side, each with its history (https://hci.rwth-aachen.de/materials/conferences/CHI2004/1p711.pdf,
  opened).

**For this repository:** the preview of R25 (ADR-0187) is ahead of the shipped CAD tools in the survey. None of them shows the
proposed geometry over the model before the commit; Onshape compares only versions that exist. The preview of a removed body is
weak: "Both" draws it as the Document draws it, and only the line "N bodies go" names it (ADR-0187 items 4 and 6).

### 3.3 How the person answers

- Google Docs gives each suggestion its own Accept and Reject and a comment thread
  (https://support.google.com/docs/answer/6033474, opened). Word filters changes by reviewer and accepts all that show
  (https://support.microsoft.com/en-us/office/track-changes-in-word-197ba630-0f5f-4a8e-9a77-3712475e806a, opened).
- A GitHub review collects comments and sends them as one review; "Request changes" carries a comment; a mark "Viewed" on a
  file clears when the file changes (https://docs.github.com/en/pull-requests/collaborating-with-pull-requests/reviewing-changes-in-pull-requests/reviewing-proposed-changes-in-a-pull-request, opened).
- VS Code keeps or undoes agent edits for each change, each file or all, and a checkpoint restores files and conversation
  (https://code.visualstudio.com/docs/copilot/chat/review-code-edits, opened). Copilot accepts a suggestion word by word or
  line by line (https://code.visualstudio.com/docs/copilot/ai-powered-suggestions, opened).
- Claude Code lets the person edit the plan before the edits run, or keep planning with a note
  (https://code.claude.com/docs/en/permission-modes, opened). JetBrains AI has "Specify", which takes a new requirement and
  regenerates (https://www.jetbrains.com/help/idea/2024.1/use-ai-in-editor.html, opened).
- CADAM turns each detected dimension into a slider, and a slider changes the model with no new call to the model
  (https://github.com/Adam-CAD/CADAM, opened).
- Salerno et al. (2026, abstract) say to separate a rejection of one step from a rejection of the whole approach
  (https://arxiv.org/abs/2610.06047, abstract). He et al. (CHI 2025, 248 persons) found that plans that users edited were
  slightly worse on average, so an edit needs the same checks as the plan (https://arxiv.org/html/2502.01390v1, opened).
- No shipped product in the survey records a reason for a rejected AI change. The most is thumbs up or down (notes of topic 2).

**For this repository:** the person needs three answers beyond Accept: a reason with a reject, an edit of a value before the
accept, and a split of a large change. A part accept of a list of commands is harder than in text, because a later command
names the body of an earlier command (guide section 7, `<Milieu>`). A prefix of the list is well defined; a free choice of
commands is not.

### 3.4 Pointing both ways

- Bolt (SIGGRAPH 1980), "Put-that-there": the word "that" reads the place of the cursor at that moment, and the item that is
  addressed goes pale for a moment. Users waited for that sign before they went on.
  https://www.media.mit.edu/speech/papers/1980/bolt_SIGGRAPH80_put-that-there.pdf (opened).
- Oviatt, DeAngeli and Kuhn (CHI 1997): the pen and the speech carried different information; the pen mark usually came
  before the word "this" or "here". https://chi1997.acm.org/proceedings/paper/slo.html (opened).
- Clark and Brennan (1991): two partners need positive evidence that they have the same referent, for example "You mean this
  one?" with a gesture, then "Yes". https://collablab.northwestern.edu//CollabolabDistro/nucmc/ClarkAndBrennan-GroundingInCommunication-1991.pdf (opened).
- DirectGPT (Masson et al., CHI 2024): selected objects reach the model as identifiers; users were faster and wrote shorter
  prompts. The authors note that a highlight of the mentioned objects can differ from what will change, and propose to
  highlight the objects that will change. https://arxiv.org/html/2310.03691v2 (opened).
- GazePointAR (CHI 2024): participants wanted to see what the system thought they meant.
  https://arxiv.org/html/2404.08213v1 (opened). Madge, Purver and Poesio (2025): people seldom ask "which one?", and a
  language model asks it more often. https://arxiv.org/abs/2507.10445v1 (opened).
- Cheng et al. (Autodesk Research, CHI 2026): experts pointed with the mouse to tie feedback to an item, and designers want to
  control when the AI acts. https://www.research.autodesk.com/app/uploads/2026/04/lost-in-translation-chi2026.pdf (opened).
- Shipped: Zoo, the Figma agent, tldraw and Framer take the selection as context (notes of topic 2). tldraw writes that
  "agents can't point" and uses comment pins (https://tldraw.dev/blog/agents-cant-point, opened). No CAD tool in the survey shows its
  target to the person before it acts; the CAD agents of research check their own work after the action with renders
  (CAD-Assistant, https://arxiv.org/html/2412.13810; CADCodeVerify, https://arxiv.org/html/2410.05340; both opened).

**For this repository:** P23 and R39 (ADR-0212 item 8 of `constraints-record`) match this research. Two details are new. The pointing comes before the
words, so the agent must use the selection at the time of the message, not a later one. And the highlight must cover what will
change, which the preview of the bodies already gives.

### 3.5 History, undo and the marks of the actor

- Onshape shows who made each entry of the history and filters by "Modified by"; to remove one change in the middle, the
  person needs versions, a branch and a merge (https://cad.onshape.com/help/Content/Document/versions_and_history.htm, opened).
- The Figma agent has its own Undo for the last turn only, and the support answer says that a selective revert does not exist
  (https://forum.figma.com/ask-the-community-7/does-figma-ai-agent-support-undo-55401, opened; a forum answer, not documentation).
- Prakash and Knister (1994) let each user undo only their own changes, by a reorder of the operations and a test for
  conflicts, with rules for each kind of command (https://web.eecs.umich.edu/~aprakash/papers/undo-tochi94.pdf, opened).
  Myers and Kosbie (CHI 1996) show a history list where an earlier command can be undone or repeated, and an action that is
  not possible is grey (https://www.cs.cmu.edu/~amulet/papers/commandsCHI.html, opened).
- Mozannar et al. (CHI 2024): verifying suggestions took 22.4 % of the session time, the largest activity, and 34 % of the
  suggestions were accepted; many were accepted first and checked later (https://arxiv.org/html/2210.14306v5, opened, checked
  again). Gao et al. (2026): about 80 % of AI-assisted pull requests from persons who did not own the code merged with no
  explicit review (https://arxiv.org/html/2601.13754v1, opened).

**For this repository:** the log already holds the group of an accepted proposal (ADR-0188 item 2). So the window could mark
each step of an agent with no change of the log, but it has no list of steps today: it shows only the text of the next Undo
(`3DEngine.App/Ui/DesktopUi.Fixed.cs`). The summary of the step after an open needs a new member of the log. A
selective undo of one agent step under later steps of the person needs rules for each command; it is a later idea.

### 3.6 Trust and over-reliance

- Buçinca et al. (2021, 199 persons): cognitive forcing functions, such as "decide first, then see the AI", reduced
  over-reliance, but people liked them least. https://arxiv.org/pdf/2102.09692 (opened).
- Vasconcelos et al. (2023): explanations reduce over-reliance only when they make the check cheaper
  (https://arxiv.org/abs/2212.06823, abstract). Bansal et al. (2021): explanations raised acceptance whether the AI was right
  or wrong (https://arxiv.org/abs/2006.14779, abstract).
- A Microsoft synthesis (2024): show what helps the person verify, express uncertainty, and highlight the parts that are
  likely to need an edit; many mitigations together can backfire.
  https://microsoft.com/en-us/research/uploads/prodnew/2024/03/GenAI_AppropriateReliance_Published2024-3-21.pdf (opened).
- Amershi et al. (CHI 2019) give 18 guidelines. G9 (support efficient correction), G10 (scope services when in doubt), G11
  (make clear why the system did what it did) and G17 (provide global controls) apply here. G11 had one of the highest counts
  of violations. https://www.microsoft.com/en-us/research/publication/guidelines-for-human-ai-interaction/ (opened).
- Bainbridge (1983), "Ironies of automation": a person cannot monitor well an automation that is better than they are; put the
  checks on the effects, and let the automation fail in an obvious way.
  https://gwern.net/doc/sociology/technology/1983-bainbridge.pdf (opened).
- Makatura et al. (2023): GPT-4 confused axes and frames and brought back old errors when it revised; the person had to point
  out each error. https://arxiv.org/html/2307.14377 (opened). CADCodeVerify: a geometric check did better than a vision
  model that judged the renders. https://arxiv.org/html/2410.05340 (opened).

**For this repository:** the preview already shows effects (measures and checks from the kernel), not a text of reasons. That
matches the research. Two cheap additions follow: the Accept names the consequence, so that each accept looks different (Vance
et al.), and the panel says what the checks prove and what they do not check (ADR-0157 item 7 gives the class of each result).
The owner review asks the same: an overlap check "must not be presented as proof" of a sound assembly (item 1).

## 4 Candidates and their fit with the rules of the repository

"Contract" means `Engine.Contracts`; a change there needs an ADR in the same commit (`CLAUDE.md`, "Stop and ask"). "Surface"
means `Engine.Api.Http`. No candidate changes the replay or adds a transcendental call.

| # | Candidate | Source | Fit |
|---|---|---|---|
| C1 | The desktop host refuses the routes that change the Document or its file (`POST /commands`, `POST /document/open`, `POST /document/save`) | 3.1; P17b option A | A write policy that the desktop host gives to the surface. A new diagnostic code. Amends ADR-0019 item 2 and ADR-0092 item 2, and the guide. No contract change |
| C2 | A way for a development run to change directly: a setting with a notice for each direct change, or a start option of the desktop | 3.1 (undo over warnings); P17b option B | A notice with its own group gives `groupId` a new meaning (ADR-0188 items 1 and 4) and fails after an open. A start option needs no group and no mark |
| C3 | Reject with a reason: five reasons and a free text, given to the agent on the closed proposal | 3.3 | Surface (a member of the proposal) and window. No contract change |
| C4 | Edit a value of a command before the accept; the fork runs again | 3.3 (Claude Code, Figma Make, CADAM) | Surface and window. The accept matches the preview by the version of the Document only (`Engine.Api.Http/Proposals.cs` line 139), so an edit needs a revision in that key: it amends ADR-0185 items 5 and 7 and ADR-0188 items 6 and 9 |
| C5 | The agent marks a value as assumed, and the window shows it first | 3.6 (Microsoft synthesis) | Surface: an optional member of `POST /proposals` |
| C6 | Accept a prefix of the commands | 3.3 (Copilot) | Needs a second preview of the prefix. Later |
| C7 | Accept names the consequence; the panel says what the checks prove and do not check; a body that goes has its own outline | 3.2, 3.6 | Window only, from the preview and ADR-0157 item 7 |
| C8 | The steps of undo show the actor and the summary | 3.5 | The window has no list of steps today (`3DEngine.App/Ui/DesktopUi.Fixed.cs`, "Undo: text"). The mark "Agent" can come from `groupId`; the summary after an open needs a member of the log (contract, ADR) |
| C9 | The context of the person and targets of a proposal (P23, R39), with the selection at the time of the message | 3.4 | Already decided (ADR-0212 item 8 of `constraints-record`). The time of the selection is a detail of P23 |
| C10 | A question proposal answered with another piece | 3.4 (Clark and Brennan) | R39 plus the context message: "No", then a new selection, then "Yes" |
| C11 | Alternatives: the agent posts two or three proposals as one set, and the person picks one | 3.2 (Chateau, Parallel Paths, Fusion) | Surface: a set identifier; the window shows "1 of 3". Later |
| C12 | Selective undo of one agent step | 3.5 (Prakash and Knister) | Rules for each command kind; a large engine change. Later |
| C13 | A chat panel in the window | 3.4 (Gmeiner et al., Cheng et al.) | Large scope; the chat lives in the agent client today. Not now |

## 5 Ideas that nobody built yet

Each idea was not found in the pages that the agents opened. That is not proof that it does not exist.

1. **A question as a proposal.** The agent shows its target in the view with no command, and the person answers "yes, this
   one" or picks another piece (C10). R39 plans the first half.
2. **An accept that refuses a result that the person did not see.** ADR-0188 item 6 does this today. The survey found no other
   tool that compares the result at the accept with the preview.
3. **A reason that the agent reads.** A structured reason on a rejected proposal, kept with the proposal, so that the next
   proposal can answer it (C3).
4. **Assumed values first.** The agent marks the values that it guessed, and the window draws them so that the person checks
   them first (C5).
5. **A label of consequence on Accept.** The button says "Accept · 1 overlap" or "Accept · 2 bodies go", so that two accepts
   seldom look the same (C7).
6. **Alternatives in the same preview.** The switch "Before, After, Both" gets "1 of 3", and the person steps through
   alternatives on the same view (C11).
7. **A review list of accepted and unchecked steps.** The person marks a step of the agent as checked, and the mark clears when
   a later step changes the same body (from the "Viewed" mark of GitHub, 3.3).

## 6 Open questions

The proposal asks four questions with a recommendation:

- Q1: the door of an agent (C1, C2, and the inventive option D of the review: the host turns a direct command into a proposal).
- Q2: a reason with a reject (C3).
- Q3: the consequence before the accept (C7).
- Q4: the order of the rows.

The proposal leaves C4, C5, C6, C8, C11, C12 and C13 for later, as defaults that the owner can overrule.

## 7 Sources that the agents found and could not open

No claim of this report comes from these sources.

- Lee and See (2004), "Trust in automation": publisher HTTP 403, author copy with a certificate error.
- Parasuraman, Sheridan and Wickens (2000), levels of automation: IEEE page empty.
- Raskin, "The Humane Interface" (a book).
- Anderson et al. (CHI 2015) on habituation to warnings; Passi and Vorvoreanu (2022), full PDF.
- Oviatt, "Ten myths of multimodal interaction" (CACM 1999): HTTP 403. The report uses the CHI 1997 study instead.
- Bolt, ACM page (HTTP 403); the MIT copy opened.
- Autodesk Fusion Assistant pages (HTTP 403). Search snippets describe "Ask, Confirm, Execute"; the report does not use it.
- PTC Creo AI Assistant pages; helpx.adobe.com Generative Fill; canva.com Magic Edit; adam.new copilot.
- help.solidworks.com SmartMates (navigation only); the engineering.com article on Leo AI.
- Cursor documentation on accept by hunk and checkpoints (the links now redirect elsewhere).
- Berlage (1994), selective undo (HTTP 403); Yoon and Myers (ICSE 2015), full text.
- The full papers of Juxtapose and Design Galleries, and the results of Dream Lens (abstract only).
- The CADialogue journal page (time-out); Point and Instruct; three arXiv papers on the time of a clarification question.
- Solid Edge, Onshape agents beyond one blog post, and the Cambridge study of ChatGPT for collaborative CAD.

## 8 A second check of the latest work (2026-12-05, after the answers)

The owner took A for Q1 to Q4 and asked: is this the most interesting model, after the latest work? This section gives
the facts of a second search. Section 9 compares them with the model. Each item says what the session read.

### 8.1 Products

- **Agents act directly; the person undoes.** The Figma agent edits the file directly. Undo is in the chat and reverts
  the most recent change; for a comparison, the help page tells the person to duplicate the file
  (https://help.figma.com/hc/en-us/articles/37998629035799, read, no date). The tldraw MCP App draws directly; the person
  can edit the canvas, and the agent sees those edits (https://tldraw.dev/blog/text-is-not-enough, read, 2026-03-30).
  Zookeeper edits parametric CAD with incremental commands, sees the selection of the person, and can make "parametric
  variants on demand to compare options" (https://zoo.dev/docs/zoo-design-studio/zookeeper, read, no date). Adam edits
  the feature tree of Onshape and does not label its changes; the person reads the history and rolls back (search
  snippets only, not opened).
- **The agent is visible on the canvas.** Figma shows an animated indicator where a prompt runs; a tap opens its steps.
  The tldraw "Fairies" are visible characters, and several agents edit one drawing at the same time, "effectively
  blind" to each other (https://ai.engineer/talks/agents-on-the-canvas-in-tldraw, page read, the talk not watched).
- **The unit of review grows.** Cursor 3.0 (2026-04-02) runs many agents in parallel in worktrees, and `/best-of-n` runs
  one task on several models and compares the results (https://cursor.com/changelog/3-0, read). Forum posts say that the
  default moved from review per change to review per session, and that users ask for the review per change back (search
  snippets only). A Cursor staff reply says that parallel agents multiply the review work (snippet only).
- **CAD vendors plan agents as members of the team.** An Onshape blog (2026-09-16) says that an agent should have
  permissions that the owner can revoke, that a person should see what an agent changed, and that a person should
  restore the design to a point before the agent changes. It is a plan, not a product
  (https://www.onshape.com/en/blog/4-ways-ai-transforming-cad-cloud-native-advantage, read).

### 8.2 Research

- **Approval decays with use.** "Habituation at the Gate" (arXiv 2606.22721, full text read) follows 400 reviewers of
  11 429 reviews of pull requests by agents over seven months. Approval rose from 30.1 % to 36.8 %, requests for change
  fell from 11.2 % to 5.6 %, and comments per review fell by 22 %. The approval of pull requests by persons did not rise
  in the same period. The study is observational; it does not measure the quality of the code.
- **Attention is a budget.** "Oversight Has a Capacity" (arXiv 2606.08919, full text read) is a model with simulated
  reviewers, not a study of persons. A guard that asks about everything lets a flood of small actions through; a guard
  that asks about a part, by risk and by the load of the reviewer, holds longer.
- **Permission depends on scope, risk and reversibility.** "Let the Agent Do It?" (arXiv 2610.06047, abstract only;
  18 interviews and 115 answers to a survey) recommends: make a consequential action easier to review, make the
  reversibility clear, do not treat repeated approvals as a stable preference, and tell the rejection of one action from
  the rejection of the approach.
- **Persons edit while the agent works.** "When to Hand Off, When to Work Together" (arXiv 2603.02050 v4, the first
  quarter read) studies a Figma agent with 10 designers in each of two studies. Persons acted while the agent worked in
  31.8 % of 214 turns. A probe that did not know the context took the edit of the person as an error and reverted it.
  The second probe reads each edit of the person as feedback on the plan or as independent work.
- **Provenance records decisions, not regions.** "Who Shaped What?" (arXiv 2610.37469, first third read, 20 image
  editors) found that persons credit themselves for the direction and the AI for the details. A map of regions did not
  change that view. The authors recommend a record of who started a change and who decided each detail.
- **A design space for the UX of agents.** Cheng, Liang, Schoop and Nichols (IUI 2026, arXiv 2602.07283, first third
  read) list four groups: the query of the person, the explanation of the activity (plan, preview of the next step,
  status), the control of the person (stop, take over, revert, permission for a high impact), and the mental model of
  the person. Their summary says that a confirmation should scale with the impact.
- **A shared medium.** "Terminal Is All You Need" (arXiv 2603.10664, full text read, a poster of a CHI 2026 workshop, no
  study) asks for three properties: the agent works in the medium of the person, the history is inspectable, and the
  person joins at a low cost.
- An oversight study of eight tutors (arXiv 2610.16410, first quarter read) found that repetition and an unclear effect
  of an intervention hurt the work of oversight. It groups similar cases. The authors call the rest a problem of the
  oversight, not of the interface.
- Not opened: the 2026 papers MiXR (2605.09620), EZBlender (2601.07143) and AgentDSE (2606.21836); the Fusion MCP
  server; Autodesk Assistant pages; the claim of a news site that persons approve 93 % of the prompts of an agent.

## 9 The model against the second check

Three goldfish reviewers with no earlier context (zoom-out, inventive catalyst, design) read the model and section 8. Each
answer below is in at least two of the three reviews, except where the text says otherwise. The session checked the cited
lines on disk: `MostOpen = 8` and `MostCommands = 16` in `Engine.Api.Http/Proposals.cs`, the dim tools while a proposal
waits in ADR-0092 item 7, and "No consumer has a privilege" in `docs/CHARTER.md` line 21.

- **Where the model is ahead.** The products of 8.1 let the agent act and the person undo. The undo of this engine is
  linear, and persons edit while the agent works (31.8 % of turns). Under "act, then undo", the edits of the person get
  stuck under the steps of the agent. The door of P17b and the accept that compares the result with the seen preview
  (ADR-0188 item 6) protect those edits. None of the products of 8.1 gives that protection. (All three reviews.)
- **Where the model is too small: the unit of review.** A proposal holds 1 to 16 commands, and the queue holds 8. A long
  task such as R37 then sends many small proposals, which is the flood that 8.2 warns about, or it uses the start option,
  which reopens the second door for the largest change. A fork applies only the commands of its own proposal (ADR-0185
  item 2), so a proposal cannot build on a proposal that waits; this is an inference of the design review. While a
  proposal waits, the tools of the ring are dim (ADR-0092 item 7), so an agent that proposes all the time dims the tools
  of the person. The reviews propose two shapes: a draft that the agent fills and the person reviews once (design), or a
  stack of proposals where each names the one under it (inventive catalyst). The zoom-out review asks only that the size
  of a proposal is one decision of the person, not a count of commands.
- **Where the model is too small: attention.** The fixed line "Not checked: strength, supports, the order of assembly"
  is on every preview, so it is a warning that never changes, which habituates (zoom-out). A count that changes ("K not
  checked") keeps the signal. The inventive review adds: a second step only when the preview adds a fault or removes a
  body, and a count of the time to accept and of the share of rejects, so habituation can be measured.
- **Where the model is silent: the edit of the person while a proposal waits.** The agent gets no sign that the person
  changed a body that its proposal touches (`Proposals.cs`, `OnEvent` and `HeldLocked`). The guide can say now: an edit of
  the person is intent, never revert it (all three). An event that names the overlap can come later (design, inventive).
- **Not recommended by the reviews.** Option D of Q1 (a clean preview is accepted alone): "no fault" does not mean "the right
  value" (zoom-out). A review of a whole session before a list of steps exists (zoom-out).
- **Later.** A set of variants that the person chooses from (Zookeeper, `/best-of-n`; inventive). A mark "proposed by the
  agent, accepted by the person" with the reason, and "restore to before the steps of the agent" (Onshape, "Who Shaped
  What?"), written into R44 (inventive, design).
- **One open point.** The design review asks for a revision key now, always 0, to prepare R42. The session does not take it:
  a draft that freezes when the agent marks it ready keeps the key of the version, and CLAUDE.md says not to add an
  abstraction that a later change can add at a low cost.
