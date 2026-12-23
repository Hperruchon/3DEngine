# Charter

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

The owner validated this charter in French on 2026-12-22. Five passages changed since then, from his answers, and the last table
gives them. [fr/charte.md](fr/charte.md) holds the French text. If the two texts differ, the French text wins, because it is the
text that he validated. "The owner" here is "l'auteur" there.

[limits.md](limits.md) holds the limits, and the list of what the promises do not hold yet.
[charter-numbers.md](charter-numbers.md) gives the new place of each number of the old charter.

## Purpose

The project helps a person to design, check, simulate and make what the person imagines, together with an agent. This can be
a box, a tool, a machine, an aircraft or a building.

It is a personal and open-source project, made outside all work for a company. It is separate from each application for 3D
printing. It must be useful, and it can also be a way to learn.

We do not build one single application. We build blocks: design, checks, simulation, making. Another program can use one
block without the others. The Demyr window is a program that joins them.

## The present stage

Small printed objects: boxes and tools. The stage ends when a chosen object goes together at the first attempt, as the app
predicted.

At the same time, we start our own calculation of motion. If the two need the same thing, the objects come first.

Machines and drones come next, then the motion of the human body. A future stage never blocks the present stage.

## Ten promises

A change that breaks a promise is refused. Promises 5, 8 and 9 do not hold everywhere yet: a list gives what is missing.

1. **One truth for each project.** What the person decides is a list of commands: the shapes, the assembly, the material, and
   later the motors and the scene. The picture and the measures are built again from this list. A result of a simulation stays
   apart.
2. **Only a command changes the design.** To look, to measure and to preview change nothing.
3. **All or nothing.** A command lands completely, or it does not land. An error never loses a file.
4. **Nothing invisible.** A result of a calculation never becomes a step of the design. An imported model or a result keeps its
   reference and its source: the design, the settings and the program that were used. If the design changes after that, the
   result gets the mark "out of date".
5. **An old file always opens**, and it gives the same design. If a change breaks this, the owner decides it, and the app says
   so when it opens the file.
6. **The same design everywhere.** One design builds again identically on Windows, Linux, Mac and Android. A simulation can vary
   a little from one device to another, and it says so.
7. **The agent proposes, the person accepts.** This is the rule in the window. The person can permit direct changes for one
   session, and the window shows it. A program with no window accepts its own commands.
8. **The same commands for all.** A person, a script and an agent use the same commands. What a screen shows works by finger
   and by mouse. The list names each command that has no place in the window.
9. **Nothing in silence.** The app can repair or convert a model, but it says so and keeps the original. Each result says if it
   is exact, estimated or measured, and it says what was not checked.
10. **Closed to the network.** No other device can control the app while no access key exists. To send a file at the request of
    the person stays permitted.

## The choices of today

They are good now, and they can change.

- The design and its picture on the screen stay apart.
- We write the simulation ourselves: the motion, the ground, the shocks and the strength of the parts. No other program
  calculates a result of a simulation in the app. Free programs check our calculations, only in our tests. Reason: to take ideas
  from what exists, to do better, and not to be blocked by a licence.
- The rounds of a part can meet in a corner, with one radius at a time. We write this calculation ourselves. We do not write a
  general calculation of surfaces.
- A standard that exists comes before an invented format.
- C# first. A library in another language is permitted. What other programs read changes its form only with a written decision.
- The work divides into pieces of one session, and it is easy to continue after a pause of three weeks.

## How to decide

1. The request breaks a promise: the session says which one, and it proposes another way. Only the owner can change the promise.
2. The request changes the form of the saved files, the result of an old design or the role of the agent. The session then writes
   a decision, and the owner decides. Information that is added to the files does not need the owner, on two conditions. Each test
   project still opens with the same design, and another agent has reviewed the decision. The owner sees the list at the next big
   stop. If an old project changes, does not open any more or loses information, the owner decides.
3. If not, a clear order of the owner is sufficient, and it enters the plan. A question or a wish is not an order.
4. The agent writes its own idea in one line. It does not build the idea without the agreement of the owner. A tool that the
   present object lacks is not an idea of the agent. The agent finds why the tool is missing, defines it completely, looks at
   similar apps, creates it and tries again. It stops only for an expense, a deletion of data, a change of the charter or a new
   external component.

## Change of this text

Only the owner changes it, with a date and a reason. The changes since 2026-12-22:

| Date | Change | Reason |
|---|---|---|
| 2026-12-22 | "How to decide", rule 4: a tool that the present object lacks is not an idea of the agent. | His answers of 21:40Z and 21:44Z: the agent looks for the cause and creates the tool. |
| 2026-12-23 | "The present stage": our own calculation of motion starts at the same time. | His answer B to question 58: two lanes at the same time. |
| 2026-12-23 | "The choices of today": we write the simulation ourselves. | His answer "yes" to question 66. The text gives the reason. |
| 2026-12-23 | "The choices of today": the rounds of a part can meet in a corner. | His answer A to question 74. Until then, a box kept sharp corners. |
| 2026-12-23 | "How to decide", rule 2: information that is added to the files. | His answer A to question 71: the agent continues alone when no old project changes. |
