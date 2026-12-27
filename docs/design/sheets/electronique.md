# ELECTRONICS IN THE APP, FIRST PART (developer sheet)

State: 2026-12-23, repository `d617d28f`, v0.622. Nothing here is coded. No code before the "feu vert".

Each technical decision below is an agent decision and is reversible until a project file holds the data. If the repository and this sheet disagree about a fact, the repository wins and you write it in the ledger. If this sheet and the newest words of the owner disagree, his words win.

## 0. SCOPE

IN: bought components as sheets, their body in the model, connections between pins, wires with length, section and path, checks (voltage, current, heat, fuse, battery time, short circuit, polarity, pins), sensors with names, current during the simulated motion, wiring picture, PC and phone.

NOT IN: our circuit board (second part), charging, radio noise, motor noise, life of a wire, driving a real machine, legal conformity. Section 2.8 keeps the room for the board and for the air.

**Words.** Bon, refusé, ça dépend, pas vérifié, périmé, with the meaning of the annex:
- *Refusé*: there is a proof, or a rule of section 1.
- *Ça dépend*: a value is missing or has a low and a high, and the answer changes. The app names the value and gives its limit.
- *Pas vérifié*: no calculation exists, or nobody confirmed a fact (example: the order of the pins).

Order when lines meet: refusé, pas vérifié, ça dépend, bon. The worst line wins. The worst fault of this tool is a false "bon".

**Before you write "pas vérifié"**, ask if a low and a high value give the answer. Section 4.5 does this for each missing number.

**States of a value:** the nine states of `registry.md` 3.2. This sheet uses most `sheet`, `measured`, `supposed` and `unknown`. A supposed value never gives "bon". A limit with a proof (for example the weakest possible cooling) is not a supposed value.

## 1. DECISIONS AND REASONS

**1.1 Voltage limit: 30 V direct current, with the battery FULL and a supply at its highest tolerance.**
- Up to 30 V DC is the first class of a "limited power source" in the safety standard for electronic equipment: at most 8 A and 100 VA (source S1).
- It holds the common sources: 6 lithium cells full 25.2 V, 7 cells 29.4 V, 24 V supply +20 % 28.8 V. 8 cells 33.6 V is refused.
- Common blade fuses are rated 32 V DC, so one fuse family covers the range.
- The EU low voltage directive starts at 75 V DC. We stay far below.
- Above 30 V: refusé, with no button "continue anyway". 30 to 60 V can be opened later by a new decision. Mains is never opened.

**1.2 Low voltage is not low energy.** A 2-cell pack of 8.4 V with 0.14 ohm gives 60 A in a short circuit. A source that can give more than 8 A or 100 VA needs a protection near its plus pin. Calculation: amps = full voltage / low resistance; VA = full voltage squared / (4 x low resistance). For a supply: the highest current limit of its sheet.
- A battery with no resistance in its sheet always needs the protection.
- A pack with a protection circuit counts as protected if its sheet gives the trip current and the trip time.
- Wire between the pin and the fuse: at most 175 mm. From 175 to 1000 mm inside a closed box or a sleeve: ça dépend. Longer: refusé. Reason: the US rule for boats gives 7 inches, and 40 inches in an enclosure (S2).

**1.3 Batteries.** Permitted: a finished pack with a connector, a power bank by its output, AA or AAA cells of one kind (NiMH or alkaline) in a bought holder. The holder with its cells is one sheet. Refused: a loose lithium cell, two packs in series or in parallel, a charge calculation. A pack with no protection circuit is permitted, with one line "ça dépend" for the deep discharge, until a component with a cut-off voltage is in the circuit. The app never writes that a battery is safe.

**1.4 Mains.** A sealed adapter exists only by its low voltage output. It has no mains pin.

**1.5 One sheet for mechanics and electricity.** A servo is one component with one sheet. So the names are neutral: `Component...`. The motor record of package C7 holds a `componentId`. The first lane that arrives makes the shared sheet, the other uses it. One component moves at most one joint.

**1.6 One connection list is the truth.** A net (pins at the same potential) is calculated from it and never saved.

**1.7 New project `Design.Electric`.** It references only `Design.Values`, and no package. In `DependencyDirectionGateTests.cs` it gets its own rule: one permitted reference. Plain numbers in and out, only `+ - * /`, `sqrt` and comparisons. Reason: other programs can use it, and PC and phone give the same bits. It knows no "sheet" and no "body". `Design.Core` references it, as it references `Design.Kernel`. Reason: the checks are queries, so the agent, the command line, the PC and the phone get them from the one catalogue of handlers. If C0 chose another way for `Design.Mechanics`, use the way of C0 for both.

**1.8 No outside program.** Each network here has a hand answer. The program ngspice has no permission and is not necessary.

**1.9 Place in the plan.** This part belongs to the calculation lane (he chose two lanes, Q58). Numbers: the next free ones of that lane (TASK-0800, ADR-0400 and up). Order: after the first big stop of the lane. EL-01 to EL-05 need nothing from the motion, so take them earlier if the lane waits. The end of this part is the second big stop of the plan, "électronique puis contrôle".

**1.10 Permissions.** New optional data in project files: yes, the agent adds it alone (Q71 A). Change of the documents and the charter in the order of the plan: yes (Q72 A). Each change of `Design.Contracts` still needs its ADR in the same commit.

## 2. DATA AND COMMANDS

Parameters of commands and queries are flat in this repository. A list is one text.

**2.1 `DataSheetRecord`**, family `component` (registry.md 3.3): `Id` (identifier of the command), `Family`, `Key` (example `sts3215-7v4`), `Version`, `Name`, `Hash`, `Text` (the JSON), `Changes`. The text never changes; a correction of the library is a new version. A value that the person types or measures goes into `Changes` (`SetDataValue`). The project keeps its copy, so a library change never changes an old project.

Command `AddDataSheet` has one parameter `sheet`: a JSON text, at most 64 KiB, at most 120 pins. Unknown members are refused. Two sheets are equal when their canonical text is equal (sorted members, shortest exact numbers).

Members of a sheet (registry.md 3.3; `connectors[]`, `pins[]` and `links[]` belong to this family only):
- `format`, `family`, `kind`, `key`, `version`, `name`, `maker`, `reference`, `standard`, `edition`
- `kind`: battery, supply, regulator, motor, servo, stepper, driver, card, sensor, switch, fuse, wire, cable, connector. Row S9.5 adds four, as in `circuit-imprime`: resistor, led, capacitor, header. Before S9.5 they are refused
- `connectors[]`: `id`, `name`, `family`, `pinIds` in order, `viewSide` (mating or wire), `position`, `axis`, `up` (frame of the component), `plugBox` (length, width, height), `contactOhmMax`, `contactAmpMax`, `removable`
- `pins[]`: `id`, `number`, `name`, `role`, `connectorId`, `voltsMin`, `voltsMax`, `ampsMax`, `ampsMaxAll` (all pins together), `lowInMax`, `highInMin`, `lowOutMax`, `highOutMin`, `pullUpOhm`, `addressDefault`, `addressChoices`
- `role`: plus, minus, plusOut, digitalIn, digitalOut, digitalBoth, analogIn, pwmOut, sda, scl, uartTx, uartRx, servoBus, motorOut, none
- `links[]`: `fromPin`, `toPin`, `ohm`, `ampMax`: the current that goes through a component to the next one
- `values[]`: the form of `DataValue` (registry.md 3.1): `Key`, `Value`, `Low`, `High`, `Text`, `Unit`, `Condition`, `State`, `Source`, `Date`. A minimum is `Low`, a typical number is `Value`, a maximum is `High`
- `tables[]`: `key`, `columns[]` (key and unit), `rows[]`, `state`, `source`. In the list of keys below, `rows` is one table, and the words in brackets are its columns
- `shape`: boxes, cylinders, mounting holes, mass
- `sources[]`: `title`, `link`, `date`, `sha256`, `licence`, `readerA`, `readerB`

An absent value is not known, never 0. Keys for each kind (unit fixed by the key):

| Kind | Keys |
|---|---|
| battery | voltsFull, voltsNominal, voltsEmpty, ohmLow, ohmHigh, capacityAh (condition: amps), ampsLong, tripAmps, tripSeconds, cutOffVolts |
| supply | voltsLow, voltsHigh, ampsRated, ampsLimitMax, takesCurrentBack |
| wire, cable | ohmPerMetre20, coreMm2, coreDiameter, outerDiameter, insulationCelsius, bendRadius, twistMax, pinMap (only for a sheet with no `links`: ADR-0812) |
| fuse | amps, voltsMax, breakingAmps, ohmCold, voltsAtRating, rows (percent, longest seconds) |
| switch | ohmMax, ampMax, ampMin, voltsMax |
| motor, servo | rows (volts, stallAmps, stallTorque, freeAmps, freeSpeed), ratedAmps, ratedTorque |
| driver | ohmPath, ampsLong, ampsPeak, logicAmps, holdOffVolts |
| regulator | type (linear, switching), voltsOutLow, voltsOutHigh, ampsOutMax, dropVolts, efficiencyLow, ownAmps |
| card, sensor | amps or watts, low and high |

**2.2 `ComponentRecord`**: `Id`, `Name`, `SheetId`, `BodyId?`, `Settings`. Keys of `Settings`: `address`, `rowVolts`, `jumper`, `watchJoint`, `watchBody`, `activeWhen` (closed or open), `touchAt` (ADR-0855).

**2.3 `ConnectionRecord`**: `Id`, `ComponentA`, `PinA`, `ComponentB`, `PinB`, `Name?`, `Carrier`, `WireSheetId?`, `CableId?`, `LengthMillimetres?`, `Color?`. `Carrier`: `wire`, `cable`, `plug`. The value `board` is reserved and refused now.

**2.4 `WirePathRecord`**: `Id`, `ConnectionIds`, `Points`, `BendRadius`, `Slack`. A point: `bodyId`, x, y, z in the frame of the body, `clamp`. In the command, points are one text: `bodyId:x:y:z:clamp`, separated by `|`. A path is a line with a diameter. It is not a solid.

**2.5 `PinOrderRecord`**: `OwnerId` (a component, or the footprint sheet of a board), `ConnectorId?`, `Method` (`sheet`, `marking`, `meter`), `Date`, `Note`. A pin order that two readers read in the original sheet counts as `sheet` with no action. A battery plug of the JST PH family never counts as `sheet`, because makers use both orders. Only a person gives `marking` and `meter`.

**2.6 `ElectricConditionsRecord`**: `Ambient` (25 °C at the start, shown in each answer), `WantedMinutes?`, `BlockGroups` (motors that can be blocked together; at the start: all).

**2.7 Results** stay in the open session, outside the log and the document, as the motion results. A run that he keeps goes into the store of row B2.2. Each keeps its date and a hash of its inputs: sheets, connections, lengths, conditions, version of the module. Another hash shows "périmé".

**2.8 Room for later.**
- *Board.* Pins and nets do not name a body. A track will be the `Carrier` `board`. A pin can get an optional `pad`.
- *Air* (his answer Q67). Cooling is one function with the input `air`, which has only the value "calme" now. The load of a propeller is a typed torque with a source. A later calculation of air fills the same two places.

**Commands, each one undo step:** `AddDataSheet`, `RemoveDataSheet`, `AddComponent`, `RenameComponent`, `SetComponentSheet`, `SetComponentBody`, `SetComponentSetting`, `RemoveComponent`, `ConnectPins`, `ConnectPlugs`, `SetConnection`, `DisconnectPins`, `SetWirePath`, `RemoveWirePath`, `ConfirmPinOrder`, `SetElectricConditions`.

- `ConnectPlugs` joins two connectors with the pin map of a ready-made cable. Identifiers: `GeometryKeys.Derive(command, ...)`, as `PatternSteps.cs:17`.
- `RemoveComponent` also removes its connections and paths and names them in the result. The window asks with a card first. If a motor record uses the component, the motor record stays and shows "moteur retiré".
- `BodyId` is the origin identity of a body, as a screw holds it. If a later step removes the body, no other command changes: the queries say `bodyMissing`, and the electric checks stay valid.
- A wrong circuit is not an error. The command is accepted and the check says "refusé". Reason: a person must be able to draw a wrong circuit and see why.

**Queries:** `GetLibrary` and `GetDataSheets` (made by B2.1), `GetComponents`, `GetElectricNets`, `CheckElectric`, `GetWirePaths`, `CheckWireMotion`, `CheckPlugAccess`, `GetWiringSteps`.

`CheckElectric` gives `lines[]`: `kind`, the subject, `verdict`, `situation`, `value`, `low`, `high`, `limit`, `limitOf`, `unit` and the missing inputs (ADR-0813). The window makes its text from `kind` (S5.8). It writes nothing to the log.

**Library.** One JSON file for each sheet, embedded in `Design.Values` (`Design.Values/Library/component/<key>.json`), so each host has the same. The material sheets are beside it, in their own family. Text and numbers only, no picture of a maker.

**Unit kinds:** voltage, current, resistance, charge, power, temperature, time. B2.1 adds them all, one time (registry.md 10.1).

**Codes** (tokens `COMPONENT`, `WIRING`; a bad or a used sheet gives `E-DATA-SHEET-INVALID` or `E-DATA-IN-USE` of B2.1): `E-COMPONENT-NOT-FOUND`, `E-COMPONENT-ID-IN-USE`, `E-WIRING-PIN-NOT-FOUND`, `E-WIRING-SAME-PIN`, `E-WIRING-EXISTS`, `E-WIRING-NOT-FOUND`, `E-WIRING-CARRIER`, `E-WIRING-PATH-INVALID`, `E-WIRING-LIMIT`, `E-WIRING-INVALID`. A source above 30 V is a "refusé" of the check, not an error.

## 3. THE MILESTONES

| | What the person gets | Cases |
|---|---|---|
| E1 | A battery, two wires, a motor: the voltage that really arrives | 1 to 8, 45 |
| E2 | The whole machine in one list, the weakest point, fuse, pins, heat, time | 9 to 28, 46 to 49 |
| E3 | The components in the box, the plug in front of its hole, the heat of a closed box | 29 to 31 |
| E4 | A fixed wire with its path and its length to cut, and the wiring picture | 32 to 35 |
| E5 | Sensors with names, used by the orders | 26, 36 |
| E6 | A wire that crosses a joint | 37 to 40 |
| E7 | The current during the motion, and the instant when a part lacks voltage | 41 to 44, 50 |

Then the big stop (section 8).

## 4. THE CALCULATION

**4.1 Checks with no calculation, in this order**
1. A source above 30 V full: refusé.
2. A plus net joined to its minus net by conductors only: refusé, short circuit. Each switch counts as closed.
3. A component with a plus and no return: refusé.
4. Two sources on one plus net: refusé, unless the sheet says that the inputs are separated. Two sources with separate plus nets and a common minus are permitted.
5. A signal between two components with no common minus: refusé.
6. Two outputs on one net: refusé. Exception: sda, scl, servoBus.
7. The same address twice on one bus: refusé. New servos often have the same factory address. If the person typed other addresses, the wiring picture has a step "donne l'adresse 2 à ce servo, branché seul".
8. A bus sda or scl with no pull-up in any sheet: ça dépend. A switch on an input with no pull-up: ça dépend.
9. A motor or a coil on a digital pin: refusé, even with a small current. Reason: a motor sends energy back into the pin.
10. A switch used below its smallest current: ça dépend.
11. A connector whose pin order is not confirmed: pas vérifié for the polarity.

**4.2 Models**

| Part | Model |
|---|---|
| Battery | open voltage (full, nominal, empty) and a resistance (low, high) |
| Supply | voltage (low, high), resistance 0, current limit |
| Wire | `r20 * length * (1 + 0.00393*(T-20))`, for EACH wire, plus and minus |
| Contact, switch | low 0, high = sheet maximum |
| Fuse | low = cold resistance, high = voltage drop at the rating / rating |
| Blocked motor | resistance = smallest `volts/stallAmps` of its rows |
| Motor in motion | current from section 4.13 |
| Driver | resistance `ohmPath` between supply and motor |
| Switching regulator | input = constant power `Pout / efficiencyLow` |
| Linear regulator | input current = output current + own current; heat = `(Vin - Vout) * I` |
| Card, sensor | constant current or constant power |

A regulator output is solved first, then its input. Input below `Vout + dropVolts`: the output is lost and each part behind it fails.

**Spread.** If a motor sheet gives a tolerance, use it. If not, calculate two motors. **Weak motor:** torque -10 %, free speed -10 %, blocked current **+10 %**. **Strong motor:** torque +10 %, free speed +10 %, blocked current -10 %. Never move the three together: a motor that takes more current for the same torque is worse for the voltage. If a limit of the free current falls below 0, use 0. Reason: a servo sheet that gives a tolerance gives 10 %. Both ends agree: the answer is firm. If not: ça dépend.

**4.3 Solver.** One unknown voltage for each net, dense matrix, elimination in the fixed order of the nets (sorted by identifier). The matrix is symmetric, so no exchange of rows is necessary, and a pivot that is not above 0 proves that no stable voltage exists (S5.2). Group the nets into islands first. An island with no source: "pas alimenté", refusé for its parts. The minus pin of the first source of an island is 0 V. A source with resistance 0 fixes the potential of its plus net. A conductor of 0 ohm joins its two nets. A constant power P at the last voltage V0 becomes `I = 2P/V0 - P*V/(V0*V0)`. Start at the sum of the source voltages of the island, which no load can pass, at most 60 turns, stop below 1e-10 of this start (each turn squares the error, and a smaller step is below the rounding of a circuit with 1e-5 ohm). A negative voltage or a pivot that is not above 0 means that the line collapses: refusé. The pivots must keep one millionth of their value with no constant power: near the largest power, only the rounding decides if the loop settles. A failure to settle proves nothing: pas vérifié, never "bon". One load that falls gives the state "collapse" to all loads of its island, so S5.6 must find the cause before it names a part: take loads out until the rest is solved. If no load is the cause, name the sources or the wires.

**4.4 Compare.** Two values are equal when they differ by less than 1e-9 of the larger one. Reason: in binary, 3 x 4.2 gives 12.600000000000001. Equal to the limit is permitted. Show enough digits that a refused value never looks equal to its limit.

**4.5 Lowest voltage, highest voltage, highest current**

*Voltage at a load (S5.3).* When one number changes alone, a voltage goes only up or only down. So its lowest and its highest value are at a choice of sides.
1. An island is ordered when three things are true. Its wires and sources have no loop. Each one carries current in one direction only. For two of them, the loads of one hold the loads of the other, or they have no load in common. With two sources, no resistance can have a voltage below 0.
2. In an ordered island, the lowest voltage of a load has these sides. On its own way: high resistances, empty battery. Beside its way: low resistances, full battery. Each other load that can be on is on, with its largest current. The highest voltage has the opposite sides.
3. In another island, try each choice of the sides, at most 1,024. Wires that the same loads use count as one.
4. More choices, with one source and each load between its two sides: a careful limit. On the best way from the source to the load, each wire loses its high resistance times its careful sum. A line that passes this limit is "bon". A load that fails alone, with the low resistances and the empty battery, is "refusé". Between the two: "pas vérifié".
5. Each other case with more choices: pas vérifié.
6. Another load of constant power counts as a current. The largest one is its power over its own lowest voltage. The smallest one is its power over its own highest voltage. These voltages follow from each other: repeat until they stay, at most 60 times. The limit is proven, and with several strong loads it is more careful than the true lowest voltage.

Reason: the first rule of this sheet looked at the sign of each change, one number at a time. It stopped too early when two numbers need each other. Two packs with one shared minus then got a false "bon" of 0.25 V. A program with each choice judged 20 million circuits of small machines with the new rule and found no false word. The program of the reviewer judged 209 million.

*Current in a conductor.* Low = solver with battery full, low resistances, motors blocked. High = the sum of the loads whose current can go through it. Each one is at the full battery voltage with no loss, and a constant power is at its lowest voltage. With two loads in series or two joined sources, this sum misses a current, so there is no High. High below the limit: bon. Low above the limit: judged by section 4.6. Between: ça dépend. Two wires in parallel: each one must support the whole sum, because one contact can be loose.

*A number is missing.* Calculate with its best value (0 ohm, 0 mm).
- It fails: refusé.
- It passes: search the limit by 60 halvings and answer "ça dépend: bon si la batterie a moins de 0,57 ohm" or "bon si chaque fil fait moins de 3,7 m".
- Two or more numbers are missing on one line: name them, "pas vérifié".

**4.6 Verdict of a motor line**
- All motors of the group blocked, and the line passes: bon.
- One blocked motor alone fails, also with the best side of each number that nobody knows (a contact, the tolerance of a supply): refusé. The one battery of a load is not such a number: it is full, then empty. So a failure at one end is a proof (S5.3).
- In each other case the motion decides. Motion passes: ça dépend, with both numbers. Motion fails: refusé, with the instant. No motion yet: ça dépend.

This line speaks of the supply only. The line "mouvement" is separate, and is "pas vérifié" until E7 runs.

**4.7 Fuse. Six tests**
1. The normal current (root mean square of the motion, or the sum of the rated currents) is at most 75 % of the rating: bon. Above 110 %: refusé. Between: ça dépend. Reason: 75 % is the usual advice of makers; the table read here permits 110 % for 100 hours. A peak also counts (S5.4):
   - The heat of the fuse follows the square of the current, and a past current counts less than a present one. Take one current of the cycle as the level. Three parts add: the level, two times the mean of what is above it, and each peak above it as a constant current for its whole time. Each part is divided by the heat that the table permits for this time. Below 1 for one level: bon.
   - A peak is longer than the longest time of a row that it always reaches: refusé. Between: ça dépend.
   - A pause between two peaks removes no heat from this sum. Fault: forty peaks of 0.14 s with 1 ms between them are bon.
   - Warm air takes the same part from each current of the table.
2. The wire supports `1.35 * rating` for a long time (section 4.8). Reason: at 135 % the fuse can need 600 s.
3. Make a short circuit at the end of each wire, and at each place of its cable (S5.4). The code calculates two currents for each wire.
   - Smallest current of a wire: battery empty, high resistances, and each choice of the other loads. The high resistance of a wire is the one of a hot wire. The place of the fault that gives it can be in the middle of the cable, when a card or a second path takes a part of the current.
   - Largest current of a wire: battery full, low resistances, plus the other loads that use this wire. A motor that turns sends current back, and this current adds to the limit of a supply too.
   - A fuse at the source has the current of the wire that starts there, so this wire is the one to calculate.
   - A wire between two loads in series has no known largest current.
   - A supply gives at most its limit. With no limit in its sheet, no current is certain. With two sources in the same fault, no smallest current is certain.

   Wire time `t = (k*S/I)^2`, k = 115, S in mm2, up to 5 s. Above 5 s, the wire loses heat, so the word for a long time decides.
4. Between these two currents, look at each interval of the fuse table. Below the first row, the fuse never opens. The wire is slower to burn than the longest time of the row below, for each current: bon. The wire burns before the longest time of the row above, for each current: refusé. Between: ça dépend, "lis la courbe du fusible". Reason: a fuse curve is between its two rows. A straight line between them is above the curve, so it is no proof. Above the last row, nobody knows how early the fuse opens, so there is no "refusé".
5. The voltage limit of the fuse is at least the full voltage.
6. The breaking current of the fuse is at least the largest short circuit current.

Warm air: test 1 uses the current that the sheet permits at this air temperature. Between two rows of the sheet, "bon" uses the warmer row and "refusé" the colder one. Above the last row: pas vérifié. A fuse with no maker name can be each model of the list: the word holds for each one, or it is "ça dépend du fusible".

With no fuse (section 1.2 permits it), the wire must support the highest current of the source for a long time.

A fuse protects the wire. It does not protect a plug, a motor or a cell. Say it each time. If all blocked motors together open the fuse, give an information line with the time, not a verdict.

**4.8 Heat of a wire, low and high**
- `P = I*I*R` for each metre, I = the constant current that gives the highest temperature of the cycle (S5.4). A thin wire follows a long part of the cycle, so the root mean square of the whole cycle is too low. Example: AWG 28 with 6 A for 60 s, then 1 A for 540 s. The wire is two masses: the copper, and the insulation around it (S5.4). The copper alone cools too quickly between two peaks, so a calculation with the copper only can give a temperature that is too low. The low value uses the mean heat of the cycle.
- `rise = P * (1/(pi*D*h) + inside)`, D = outside diameter in metres. d = diameter of the **stranded** conductor, from the sheet of the wire. Never calculate d from the area of the copper: strands have air between them.
- Weakest cooling: `h = 0.0182/D + 4.0`. Strongest: `h = 0.0416/D + 23.4` W/m2K. Reason: two published correlations and radiation stay between them for D from 1 to 15 mm, air from 0 to 70 °C and a rise from 3 to 100 K.
- `inside` for the high value: `(D/d - 1)/(2*pi*0.16)`, which is always above the true drop in the insulation. For the low value: 0.
- Resistance grows with heat: `rise = A*(1 + a*(Ta-20))/(1 - a*A)`, `a = 0.00393`. If `a*A >= 1`, the value has no limit.
- N wires together: bundle diameter 1, 2, 2.155, 2.414, 2.701 times D for 1 to 5 wires, 3 for 6 or 7, 5 for 8 to 19. More: refuse. Add `N/(4*pi*0.026)` inside for the high value, because nothing in a bundle conducts less than still air.
- **A supply always has two wires.** With no path yet, count at least 2 wires together, or all wires of the cable.
- **Air:** the air of the room, or the high value of section 4.9 if the wire is in a closed box.
- Limit: the lower of the insulation and of the plastic that it touches (PLA: 54 for bon, 57 for refusé, `registry.md` 12.1). High value below: bon. Low value above: refusé. Between: ça dépend.
- A wire inside foam is not covered: pas vérifié. The same for a bundle outside 1 to 15 mm and for air outside 0 to 70 °C. When the low value has no limit, the word is refusé.

**4.9 Closed box.** The person taps the bodies that make the box. Area = sum of the outside faces (`GetFaces` gives each area). `rise = W/(U*area)`.
- High: `U = 1/(1/5 + t/0.13 + 1/8)`, t = **thickest** wall in metres, area of the inside faces without the face on the table (ADR-0828; it was the outside area). Reason: a thick wall lets less heat out.
- Low: `U = 1/(1/15 + t/0.25 + 1/15)`, t = **thinnest** wall, whole area.
- An opening is ignored, which is the careful side. Count the heat of cards, regulators, wires and motors inside: electric power minus mechanical power.

**4.10 Battery time.** `capacity / mean current`. High value: 100 % of the capacity. Low value: the row of the sheet at this current, times 0.8 for an old pack. With no row: 72 % (0.8 and 0.9), supposed, so at best "ça dépend". Always show both ends, and the share of the battery that the wanted time uses.

**4.11 Signal.** The minus wire carries the motor current, so the minus of a part rises by `I*R`. Test both directions and both signs: `lowOutMax + rise <= lowInMax` and `highOutMin - rise >= highInMin`. A pin never gets more than its `voltsMax` or less than its `voltsMin`, minus rise included.

**4.12 Path of a wire**
- Corner of radius r, c = cosine of the turn: tangent `r*sqrt((1-c)/(1+c))`, arc = r x turn. Refuse a corner with no room. Angle: `MeasureCurve.Angle` (`Design.Core/Queries/MeasureCurve.cs:212`).
- Bend radius: 10 times the diameter, 6 times at a supported exit (S3), or the sheet.
- The path starts at the connector, straight for the length of the plug.
- Length to cut = path + slack, rounded up to 5 mm. Slack at the start: 10 mm at each end, enough to redo a plug.
- Clearance: cut each arc into parts of at most 11.25 degrees. Free distance = distance of the line - half diameter - 0.00482 x r. Use `NearestPoints.cs`.
- In a hole: the wire passes AND the plug passes (diagonal of its box). If only the wire passes and the plug is removable: "Passe le fil, puis monte la prise".
- Sharp edge nearer than one diameter: ça dépend.

**4.13 Motor**

From one row (V, I_stall, T_stall, I0, w0):
- `Rm = V/I_stall`, `K = T_stall/(I_stall - I0)`, `Ke = (V - I0*Rm)/w0`.
- Current: `I = I0 + T/K`. For a supply current, use the size of T.
- **Voltage that the motion needs: `(I0 + T/K)*Rm + Ke*w`.** This gives the line of the sheet exactly. Do not leave out I0. The speed has the sign that it has relative to the torque, and the size of the result counts: the same work in the other direction needs the same voltage.
- I0 absent: it lies between 0 and `I_stall - sqrt(w0*T_stall/Rm)`. Above this value, the motor would give more power than it gets. Calculate both ends. If the sheet gives a larger I0, the sheet contradicts itself: inconnu.
- Between two rows: interpolate at the voltage of the motor. Outside the rows: supposed, so at best "ça dépend" (plan, page Moteurs). Below the lowest row, use the line of the lowest row (`faits-a-confirmer` 3.2 B).
- Supply current: high = I, low = I x duty, duty = needed voltage / voltage, at most 1.

**4.14 With the motion (E7)**
1. The motion gives torque and speed of each motor at each step, and at each corner of the movement (start and end of speeding up). A fixed step can miss the corner.
2. The network gives the voltage of each motor, with the high currents.
3. Voltage below the need: this motor is late. The place and the instant are the answer.
4. In the free motion (C3), the largest torque at voltage V is `K*(min((V-Ke*w)/Rm, I_stall) - I0)`. Repeat voltage and torque until the change is below 1e-9 V, at most 20 turns. If not, halve the step.
5. Factor the matrix one time and keep constant power loads as currents. Reason: 10,000 steps with 200 nets must stay possible on a phone.
6. Test full and empty battery. Give the lowest battery voltage that still works.
7. A motor that brakes on a source that takes no current back: ça dépend, "le freinage peut faire monter la tension".
8. No wiring in the project: the motion works with the sheet voltage, and one line says so.

**4.15 Wire through a joint.** L = free length between two clamps, c = straight distance.
- `L < largest c`: refusé. This is certain. One pivot: use the triangle and the straight position if it is in the range. Several joints: sample, and add `distance to the axis * step / 2` for each joint.
- Place: the wire always stays in the tube around the straight line with radius `sqrt(L*L - c*c)/2`. Tube plus half diameter touches no body: it cannot be caught. If it touches: ça dépend, name the body.
- Bend: search a shape "straight, arc, straight, arc, straight" of length L, with equal straight ends, and the shape of three arcs, also with a middle arc over half a turn (ADR-0863). Largest radius found at least 2 R, by a shape that does not cross itself: bon. From R to 2 R: ça dépend. No shape, and clamps in one plane at least 4 R apart: refusé if L is below the shortest path of radius R. Else: ça dépend. Reason: the natural shape of a wire is up to 1.65 times tighter than such arcs (1,500 shapes calculated).
- Twist: show degrees for each metre. Compare only with the sheet of the wire.
- Life: always "durée de vie inconnue".

**4.16 Functions of `Design.Electric`** (S5.2 to S5.4 chose other names: `docs/INDEX.md` gives the classes)**:** `Islands`, `Solve`, `Worst` (4.5), `CurrentRange`, `Limit` (missing number), `FuseCheck`, `WireTemperature`, `BoxRise`, `MotorConstants`, `MotorNeed`. Each takes and gives plain numbers and a state (ok, collapse, noSource, notSettled).

## 5. THE TOOL IN THE WINDOW

Name: **Câbler**, in the space "Assembler". The checks also appear in "Vérifier", the current in "Animer". The 3D view stays.

**Functions of the whole tool (milestone in brackets):** choose a component, fill or correct a sheet by hand, connect two pins (E1); connect a ready-made cable, list of connections, checks, conditions, Corriger (E2); place in the box (E3); draw a path, wiring picture, CSV, SVG, PDF (E4); name a sensor (E5); path through a joint (E6); current curve (E7).

**PC.** Left tree: a group "Composants". Column "Câblage": Composants, Branchements, Contrôles. Rows of 30 px. A long press or a right click on a component opens the ring: Placer N, Brancher E, Fiche S, Cacher NO. Supprimer is the key Delete and the menu of the part. The answer opens in a card near the part. The person moves it and docks it at the right or at the bottom (Q69). The app remembers the place on each device. The card never hides the part that it names.

**Phone.** Same words, same order, targets of 48 units, one area at a time.
1. Touch the component, then **Brancher**.
2. A list of its pins opens: name, role, free or used.
3. Touch a pin. Components with a matching pin light up. The others stay possible.
4. Touch the second component, then its pin.
5. A card shows wire, length, colour. **Créer**.
No drag. All of it also works from the list, without the 3D view.

**Start values of a new wire.** Wire: the thinnest sheet that passes. Length: 1.3 times the straight distance between the two connectors if both are placed, state `supposed`; else empty. A drawn path replaces it.

**Look.** In hand: cyan. Proposal: orange. Each state has its sign and its word, never colour alone. A wire has its real colour and always a label "B1 + vers M1 +".

**Path by hand.** Touch a face or a hole to add a point. The wire follows with round bends. Drag a point to move it. A long press opens its ring: Bouger, Attacher, Supprimer.

**Place a component.** One undo group makes the body from the shape of the sheet (existing commands for box, cylinder, union, cut), with the role `bought` (row B11.4; before that row: `context`), so it is never printed and it is in the list to buy. A real shape can replace it. The pins stay, and the person turns the new shape to match.

**Corriger**, on request only. Try, in this order: next thicker wire of the library, one wire for each motor, a smaller or larger fuse, a slower motion. Keep the first three that remove the "refusé" and add none. Each runs on a copy and shows before and after.

**The assistant** can propose a sheet, a wiring or a path as one proposal. Nothing waits for it. It cannot confirm a pin order by `marking` or `meter`.

## 6. STATES AND FRENCH TEXTS (one key each, outside the code)

| Place | State | Text |
|---|---|---|
| Câblage | vide | Aucun composant. Ajoute une batterie ou une alimentation pour commencer. |
| Câblage | vide 2 | 3 composants, aucun branchement. Touche un composant, puis Brancher. |
| Contrôles | en cours | « Calcul : 0,8 s sur 2 s. » Arrêter (`screens.md` 2.5) |
| Contrôles | erreur | Le calcul s'est arrêté. Rien n'est validé. Recalculer |
| Contrôles | périmé | Périmé. Tu as changé un fil. Recalculer |
| Contrôles | bon | Bon. Il arrive au moins 4,56 V au moteur. Ce geste en demande 3,14 V au plus. Calculé, pas mesuré. |
| Valeur absente | ça dépend | La fiche ne donne pas la résistance de la batterie. Bon si elle fait moins de 0,57 ohm. |
| Longueur absente | ça dépend | Bon si chaque fil fait moins de 3,7 m. |
| Tension | refusé | Refusé. La batterie pleine donne 8,4 V. Ce servo accepte 7,4 V au plus. |
| Limite | refusé | Refusé. L'app s'arrête à 30 V. Choisis une source plus basse. |
| Secteur | refusé | L'app ne calcule pas le 230 V. Prends un bloc tout fait et branche seulement sa sortie. |
| Lithium | refusé | L'app n'accepte pas une cellule lithium seule. Choisis un bloc fini. |
| Bloc sans protection | ça dépend | Ce bloc ne se coupe pas tout seul quand il est vide. Ajoute une coupure ou surveille sa tension. |
| Polarité | refusé | Refusé. Le plus et le moins du servo sont inversés. |
| Broches | pas vérifié | L'ordre des broches n'est pas confirmé. Regarde le repère sur la pièce, ou mesure. |
| Retour | refusé | Refusé. Il manque le fil du moins. |
| Masse | refusé | Refusé. La carte et le servo n'ont pas le même moins. |
| Court-circuit | refusé | Refusé. Ce fil relie le plus et le moins sans rien entre les deux. |
| Fusible absent | refusé | Refusé. Cette batterie peut donner 60 A dans un court-circuit. Mets un fusible près de son plus. |
| Fusible trop gros | refusé | Refusé. Le fil brûle avant le fusible. |
| Fusible | info | Si les 4 moteurs se bloquent, le fusible s'ouvre en 5 s au plus. Il protège le fil, pas la prise. |
| Prise | ça dépend | Bon pendant ce mouvement. Si les 4 moteurs se bloquent, la première prise reçoit 7,8 A pour 3 A. |
| Fil chaud | ça dépend | Ça dépend de l'air autour du fil. Entre 34 et 61 °C. Le PLA ramollit entre 54 et 57 °C. |
| Temps | ça dépend | Entre 2 h 38 et 3 h 40. La fiche ne dit pas la capacité à ce courant. |
| Broche | refusé | Refusé. 5 V arrivent sur une broche qui accepte 3,6 V. |
| Adresse | refusé | Refusé. Deux capteurs ont la même adresse, 0x36. |
| Trou | info | Le fil passe, la prise non. Passe le fil, puis monte la prise. |
| Fil court | refusé | Refusé. À 180°, il manque 10 mm de fil. |
| Fil libre | ça dépend | Le fil peut toucher le bras entre 100 et 130°. Ajoute une attache. |
| Durée | info | Durée de vie du fil : inconnue. |
| Mouvement | refusé | Refusé. À 0,07 s, il manque 0,8 V au dernier moteur. |
| Sans câblage | info | Mouvement calculé avec la tension de la fiche. Aucun fil n'est compté. |
| Capteur | refusé | L'ordre attend Butée. Ce capteur n'est pas branché. |
| Moteur | refusé | L'ordre utilise Moteur 2. Ce moteur n'est pas alimenté. |
| Pas compté | info | Pas compté : les parasites, les étincelles et les chutes de tension très courtes. |

## 7. THE WIRING PICTURE ("Notice de câblage")

One step = one wire. Each step shows the two components, the two connectors seen from the side of the WIRE with the pin numbers, the colour, the label, the length to cut, and one check. Our own simple drawings.

Order: addresses of the servos (each one alone), minus wires, plus wires, signals, motors, battery ALWAYS last.

Before the first power, with a multimeter:
1. No beep between plus and minus.
2. A beep on each wire, end to end.
3. Battery alone: the sign is right and the voltage is in the calculated range.
4. The card alone, with no motor.
5. One motor, then the others.

The step "Fait" stays on the device, not in the document. The page is complete with no test and says "calculé, pas mesuré". If a pin order is not confirmed, the step begins with a warning.

CSV: UTF-8 with a mark at the start, separator `;` in French. SVG and PDF by the way of `SheetExports.cs`.

## 8. BIG STOP

He sees, on PC and phone:
- machine A (case 50): four XL330 servos, 5 V adapter. 0.5 s bon, 0.25 s ça dépend, 0.2 s refusé;
- machine B (case 43): four STS3215 servos, one wire for each motor or in a chain;
- the wiring picture of both;
- a set of ten faults and three good machines that a fresh agent writes after the code is frozen.

Pass: each fault found with the right word and place, no good machine refused, zero "bon" on a fault. He wires one motor without help. Then the list of choices and at most five questions. The board waits for this stop.

## 9. LIMITS

At most 60 components, 200 connections, 200 nets. S5.3 measured it on the PC: one solve takes less than 1 ms. All words of a machine of 100 nets and 49 loads take less than 1 s, and of 200 nets and 58 loads about 4 s. The phone was not tried: the next stop row measures it. Above: `E-WIRING-LIMIT` with the numbers.

Speed: under 1 s no sign, above 1 s "calcul en cours", above 10 s in the background with Arrêter. Work limit reached: pas vérifié.

Not calculated, and said in the answer: coils, noise, sparks, start peak of a capacitor, ageing, cold battery, wet place, vibration.

## 10. STOP RULES AND SMALLER FALLBACK

- A planted error is not seen: the package is not finished. Do not start the next one.
- Two failures with two methods: park the package (annex, "Failure").
- Heat does not pass its published checks: keep voltage and fuse, heat = pas vérifié.
- Drawing by touch is too hard on the phone: choose the holes from a list and type the length.
- E6 bend fails: keep "too short" and the tube, bend = pas vérifié.
- E7 waits for C4, C7 and C8. If they are late: stop after E6.
- Two sources of a sheet disagree: keep both, state inconnu.
- Smallest useful result: E1, E2 and the wiring picture with typed lengths.

## 11. RULES OF THE REPOSITORY TO CHANGE

The charter is done in `main` (v0.623 and v0.624). Lines of the other files are for `d617d28f`.

- `docs/limits.md`, "Opened since 2026-12-22": electricity is in the plan. Components, connections, wires and the power check are in scope; the board keeps its later place. Only read it.
- `docs/limits.md`, "The rules of construction": each domain keeps its own model. KEEP. A component has a body, a connection has none, a wire path is a line attached to parts.
- `docs/CHARTER.md`, "The choices of today": forces, time and dynamics are our own calculation. Do not write a second text.
- ADR-0118 (`:22`, `:44`, `:70`): a new ADR amends its sentences on electrical schematics. ADR-0162 (`:92`) stays true; the wiring picture is a separate thing.
- ADR-0207 items 1 and 10 (`:43`, `:75`): amended by C0. EL-21 needs it.
- ADR-0058 item 1 (`:43`): amended one time, by P0.280. This part only adds `Design.Electric` to the list of the gate.
- ADR-0060 and ADR-0287: new unit kinds. A number inside a list declares no unit there (item 4), so each line carries its own `unit`.
- Gates: `DependencyDirectionGateTests.cs` (test at `:1216`, list at `:1208`), `DeterminismCallGateTests.cs:41-42`, `DocumentWriteGateTests.cs:43-44`, `BuiltAssemblyReferenceTests.cs:45`: add `Design.Electric`. It gets its own rule: one permitted reference, `Design.Values`, and no package.
- `docs/diagnostics.md:8`: tokens COMPONENT and WIRING, and each code.
- `CLAUDE.md`, section "Method", "A new command changes no host" (ADR-0016): done in `main` (P0.271). It permits the contract and the records of a command. New RECORD kinds also change the bus, as commit `4b72eccd` did for screws. Say it in the ADR.
- ADR-0197: role `bought`, added by B11.4. Before B11.4: `context`.
- `docs/roadmap.md`: one row for each milestone. `docs/INDEX.md`, `docs/adr/README.md`: new files.

## 12. CHOICES FOR THE NEXT BIG STOP (recommended answer taken)

1. Limit of 30 V with the battery full.
2. Name "Câbler", in "Assembler".
3. Finished packs, power banks and AA cells in a holder; no loose lithium cell.
4. Car blade fuses (32 V, easy to buy).
5. Red = plus, black = minus, always with a label.
6. Air of 25 °C at the start, shown and changeable.
7. 10 mm of extra wire at each end, rounded up to 5 mm.
8. All motors can be blocked together at the start; he can make groups.
9. First sheets around the servos STS3215 and XL330. No purchase.
10. "Fait" of the wiring picture stays on the device.
11. A wrong wiring can be drawn, then it is marked "refusé".

## 13. SOURCES

- S1. Limited power source, up to 30 V DC: 8 A and 100 VA; with a fuse up to 20 V: 5 A. https://www.belfuse.com/resource-library/blog/overview-of-limited-power-source-lps-requirements . Page read by a tool. It cites the older standard IEC 60950-1. The same limits in IEC 62368-1: not read.
- S2. Fuse within 7 inches, 40 inches in an enclosure: US 33 CFR 183.455(b), https://www.law.cornell.edu/cfr/text/33/183.455 . Current table: 183.425, 20 A for AWG 18 at 105 °C, factor 0.5 for 7 to 24 wires, no air temperature given. Both read by a tool. US public law.
- S3. Bend 10 and 6 times the diameter, slack, wire resistance (tinned, maximum at 20 °C): FAA AC 43.13-1B, paragraphs 11-117 and 11-118, table 11-9. US public document. Text read. A person must look at the table as a picture before its numbers enter a sheet.
- **Read since then in the makers' sheets** (`faits-a-confirmer` 3.1, rows 1 to 8 and 29 to 42): the servo with a second row at 6 V (2.0 A blocked, 0.13 A free, 1.618 N.m, 252.1 deg/s), its cut at 2 A for 2 s, the fuse with its times and its current in warm air, JST XH, Pico, RP2040, AS5600, wires. Where a line below says "search result", that sheet wins.
- STS3215: 4 to 7.4 V, 2.5 A blocked, 150 mA free, 19.5 kg.cm. https://docs.waveshare.com/ST3215_Servo . Read by a tool.
- XL330-M288: 3.7 to 6 V; 0.42, 0.52, 0.60 N.m; 1.11, 1.47, 1.74 A; 76, 103, 123 turns a minute; no free current. https://emanual.robotis.com/docs/en/dxl/x/xl330-m288/ . Read by a tool.
- NiMH: about 1.4 V with no load, less than 50 mOhm for a fresh cell. Energizer handbook NiMH02.01, text of the PDF read. 30 and 40 mOhm, 20 % tolerance: search extract of its AA sheets.
- Blade fuse ATOF: 32 V, 1000 A, 31.1 and 17.85 mOhm cold, 137 and 128 mV at 3 and 5 A: search extract. Table of times (110 % 100 h; 135 % 600 s; 160 % 50 s; 200 % 5 s; 350 % 0.5 s; 600 % 0.1 s): search result of an earlier agent. The sheet did not open today.
- k = 115 for copper with PVC, 70 to 160 °C, up to 5 s: search extracts, IEC 60364. The standard itself was not read.
- TB6612FNG board: 4.5 to 13.5 V, 1 A and 3 A for each motor. https://www.pololu.com/product/713 . Read by a tool.
- Search result only: JST XH (3 A, 10 then 20 mOhm), JST PH plugs with both pin orders, RP2040 pin limits, AS5600 address 0x36, XT30, limit switch, formulas for enclosures, EU directive from 75 V DC. EL-08 reads each original.
- Ideas only, no code and no picture: WireViz (GPL-3.0), Fritzing (GPL v3, pictures CC BY-SA).
- Cooling correlations and shortest path with arcs: published formulas, from memory, used only in our tests, never in the app.

## 14. WEAK POINTS

- Many values of bought parts come from a search summary. Until EL-08 reads the originals, they are not a sheet.
- The resistance of a real pack is not known. Machine B at 0.8 s has only 0.17 V left, so it can change sides with another pack. It tests our calculation.
- The straight motor line is a model. One sheet lost 36 % of its torque for 19 % less voltage. So a voltage outside the rows never gives "bon".
- The heat range is wide (up to a factor of 4). It is safe, but it often says "ça dépend" for thin wires.
- The tube of section 4.15 is certain but large. Many good designs need a clamp before they get "bon".
- The factor 2 for the bend is a calculated property of a soft new wire with no gravity, not a law. EL-19 repeats it with its own shapes.
- A card can restart from a very short voltage dip that the app does not calculate. The answer says so.
- Wiring and drawing by touch were never tried. A fallback exists.
- If a person confirms a wrong pin order, each check agrees with the error. Only a meter finds it.

# CASES
- GENERAL. An answers task for each milestone writes its cases before the code; a second agent calculates them again; the programmer cannot change them. The numbers below come from two separate programs, or from the second one only when marked NEW. Wire resistance used: AWG 18 20.440, 20 32.415, 22 53.150, 24 93.176 mOhm/m (tinned maximum), AWG 28 212.9 (plain copper). Core: AWG 20 0.5176, 22 0.3255, 24 0.2047, 28 0.0810 mm2. Outside: 1.9, 1.7, 1.45, 1.2 mm. Diameter of the stranded conductor: AWG 20 0.96, 22 0.76, 24 0.61, 28 0.38 mm; for case 24, AWG 18 has 1.21 and 2.3 outside. Tolerance of a network: 1e-9 relative, or half of the last digit shown.
- 1. Battery sag. 3.7 V, 0.1 ohm, 2 A: 3.500 V. Plant: forget the internal resistance (3.7 V).
- 2. Two wires. AWG 22, 0.5 m each, 2 A: 0.05315 ohm for both, 0.1063 V lost at 20 C, 0.1230 V at 60 C. Plant: count one wire (0.0531 V).
- 3. Twelve blocked motors of 3.4014 ohm on 5.0 V through 0.05296 ohm: 14.863 A, 4.213 V left, 11.70 W in the wire. Careful sum: 17.64 A, loss in the wire 0.934 V, so the motor gets 4.066 V. Plant: call the careful sum the solved value.
- 4. Constant power. 7.4 V, 0.5 ohm: 10 W gives 6.64788 V, 27 W gives 4.13589 V. Formula (E+sqrt(E*E-4RP))/2. Tolerance 1e-8 V. At 27.38 W, the largest possible, the answer must not be 'bon'.
- 5. Collapse. Same line, 30 W: no solution, refusé. Plant: keep the last value of the loop.
- 6. NEW. Motor constants of the STS3215 row (7.4 V, 2.5 A, 1.9123 N.m, 0.15 A, 312.5 deg/s): Rm 2.960 ohm, K 0.81374 N.m/A, Ke 1.27536 V.s/rad. The needed voltage must be 7.4 V on the whole line of the sheet: 312.5, 234.4, 156.3 and 0 deg/s at 0, 25, 50 and 100 % of the torque. Plant: leave out the free current. It gives 332.4 deg/s with no load.
- 7. Motor as a branch. 7.4 V, line 0.3 ohm, Rm 2.960, Ke 1.27536, duty 0.8, 3 rad/s: 7.24056 V, 0.66432 A in the motor, 0.53145 A from the source. Plant: take the motor current as the source current.
- 8. No return wire: refusé, 'Il manque le fil du moins'. Plant: treat it as 0 A and 'bon'.
- 9. Full battery. A lithium pack sold as 7.4 V gives 8.4 V full; the servo accepts 7.4 V: refusé. Plant: compare 7.4 V.
- 10. Exact limit. 3 x 4.2 V on a servo that accepts 12.6 V: permitted, although binary gives 12.600000000000001. Plant: strict comparison.
- 11. Limit of the app. 25.2, 29.4 and 28.8 V permitted; 33.6 V refusé. Plant: 8 x 3.7 = 29.6 V.
- 12. Machine B, one wire for each motor. Source 6.0 V 0.125 ohm; plus side 0.15 m AWG 20 + 0.040 ohm; minus side 0.15 m AWG 20 + 0.010 ohm; card 0.625 W at the main point; each servo 0.3 m AWG 22 + 0.020 ohm on each side; blocked servo 2.96 ohm. One: 5.502 V at the servo, main 5.636 V. Four: battery 6.469 A, main 4.805 V, servo 4.691 V, 1.585 A each. Tolerance 0.001.
- 13. Machine B in a chain (next links 0.2 m, 0.020 ohm at each contact group): battery 5.826 A, first servo 4.514 V, last 4.008 V, first plug 5.700 A for 3 A. Plant: check each plug with its own servo only.
- 14. Nearly empty, 5.0 V 0.25 ohm, four blocked: 3.427 V, chain last 2.964 V; the servo needs 4 V. One alone: 4.391 V. Answer 'ça dépend' with both numbers.
- 15. NEW. Regulator fed by the main point of case 12. It needs 5.3 V: one blocked 5.636 V passes, three 5.053 V and four 4.805 V fail: ça dépend. It needs 6.0 V: refusé. It needs 3 V: bon. Plant: keep 5 V at the output although the input is too low.
- 16. NEW. Sign rule. 1,600 random networks (1 or 2 sources, with and without loops), 150 random choices each: no lower voltage than the rule, tolerance 1e-9 V. Plant: 'all resistances high, all blocked'. It is beaten in more than half of the networks, by up to 0.09 V with one source and 0.63 V with two.
- 17. Two sources on one net, 0.1 ohm each: 5.1 and 5.0 V give 0.5 A, 5.1 and 4.0 V give 5.5 A from one to the other: refusé. Plant: average the voltages.
- 18. Reversed plug: the component sees -6.0 V: refusé. Plant 1: exchange pins 1 and 3 in the CABLE sheet. Plant 2: show the connector from the wrong side in the wiring picture.
- 19. Short circuit near the pack. 8.4 V, 0.14 ohm, 0.3 m AWG 20 each way: 52.68 A, wire time 1.277 s. 5 A fuse at 1054 %, at most 0.1 s: passes. Tolerance 1 % on the time.
- 20. Thin branch. Same pack, 1 m AWG 28 each way: 14.85 A, wire time 0.394 s. 10 A fuse (148 %, up to 600 s): refusé. 5 A (297 %): the straight line gives 2.1 s: refusé. 2 A (742 %, 0.1 s): this test passes. Plant: use the typical time.
- 21. NEW. Long overload at 1.35 x fuse, two wires together, air 25 C, PLA 54 to 57 C. 3 A fuse: AWG 20 27.7 to 40.0 bon, AWG 22 29.8 to 51.8 bon, AWG 28 50.5 to 218.9 ça dépend. 5 A: AWG 20 32.6 to 71.4 ça dépend, AWG 22 38.7 to 116.4 ça dépend, AWG 28 from 110.7 refusé. 10 A: AWG 22 from 89.9 refusé. Tolerance 1 % of the rise. Plant: count one wire only.
- 22. NEW. One AWG 22 wire, air 25 C: 3 A gives 26.9 to 32.0 C (correlation 29.1), 5 A gives 30.4 to 45.4 C (35.3). The correlation must fall inside.
- 23. NEW. One AWG 28 wire: 3 A gives 34.2 to 60.5 C (correlation 42.3): ça dépend against PLA; 1 A gives 26.0 to 28.5: bon. Plant: use the strongest cooling only, a false 'bon'.
- 24. NEW. Published check. US rule for boats: 20 A for AWG 18 with 105 C insulation. Air 30 C (assumed): our range 61.7 to 207.5 C holds 105, correlation 78.8 C. Weak check, because the range is wide.
- 25. NEW. Seven AWG 22 wires at 3 A: 31.9 to 71.2 C; one alone 26.9 to 32.0. Plant: use the diameter of one wire for the bundle.
- 26. Signal. 3 A in the shared minus: 0.5 m AWG 22 + 0.010 ohm raises it by 0.110 V, 1 m AWG 28 + 0.010 ohm by 0.669 V. Output low 0.5 V, input low limit 0.8 V (given for the case): 0.610 passes, 1.169 refusé. Plant: minus = 0 V everywhere.
- 27. Pins. Five outputs at 12 mA on a card limited to 50 mA in total: refusé. 5 V on a pin of 3.6 V: refusé. Two sensors at 0x36: refusé. Four new servos with factory address 1: refusé. A bus with no pull-up: ça dépend. EL-08 reads the limits again.
- 28. Mean and heat. 6 A for 1 s, 1 A for 9 s: mean 1.500 A for the battery, 2.121 A for the heat. 2.2 Ah: 158 to 220 min at 0.6 A, 79 to 110 at 1.2 A. 30 min at 0.6 A uses 13.6 %. Plant: use the mean for the heat.
- 29. Plug access. Housing 9.8 x 5.7 mm: diagonal 11.337 mm. Hole 12 passes, hole 10 refusé. Three wires of 1.7 mm need 3.663 mm, so the wire alone passes a hole of 4. Tolerance 0.001 mm. Plant: test the wire only.
- 30. Plug in front of its hole, a wall 5 mm behind it: the straight way out is blocked, refusé. No wall: bon. Plant: test only the final place.
- 31. NEW. "Boîtier fermé", wall 2, not box 1. (ADR-0828 changed the high side to the area of the space: bon to 1.13 W. The case file has both.) Closed box 100 x 60 x 30 mm, wall 2 mm, air 25 C. U 2.938 and 7.075 W/m2K, area 0.0156 and 0.0216 m2. 1 W: rise 6.5 to 21.8 K. 2 W: 13.1 to 43.6 K; a published formula gives 20.1, inside. PLA 54 to 57 C: bon to 1.32 W, refusé from 4.89 W, ça dépend between. Plant: 57 as the limit of bon (1.47 W). 31b: the same box with one wall of 5 mm: U high side 2.751, 1 W gives a rise of at most 23.3 K. Plant: the thinnest wall for the high side (21.8 K). Plant: room air for a wire in this box. AWG 22, two wires, 4.05 A: 29.8 to 51.8 C in air of 25 C, but 50.1 to 73.9 C in air of 45 C.
- 32. Path 100 mm, right angle of radius 10 mm, 50 mm: 145.708 mm. Length to cut 170 mm. Plant: 150 mm.
- 33. Path 80 mm, turn of 60 degrees of radius 15 mm, 60 mm: tangent 8.660, arc 15.708, total 138.387 mm. Plant: use the inside angle.
- 34. Clearance. Wire 1.7 mm, line 1.5 mm from a wall: 0.65 mm. An arc of radius 10 mm cut in 8 parts hides 0.048 mm. Plant: forget the radius of the wire.
- 35. Wiring picture. Battery last, each expected voltage has its range, one step for each servo address. Plant: battery first; pin 1 at the wrong side; a missing connection. Two readers rebuild the list from the pictures only and get the same list.
- 36. Orders. 'Attends Butée' with no such sensor: refusé. Its minus not connected: refusé. Sensor renamed: the order follows.
- 37. Joint. Clamps at 20 mm from the axis: 20.000 mm at 60, 28.284 at 90, 40.000 at 180 degrees. Tolerance 0.001 mm.
- 38. Trap of the middle. Joint from 90 to 270 degrees: both ends need 28.284 mm, the middle 40.000. A wire of 30 mm is 10 mm short. Plant: test the two ends only.
- 39. Free wire. Clamps 28.284 mm apart, wire 50 mm: up to 20.616 mm from the straight line; 40 mm apart: 15.000. Between samples of 5 degrees at 20 mm, 0.873 mm can hide; at 1 degree 0.175.
- 40. NEW. Bend. AWG 22 needs 17 mm. Clamps up and down, 60 mm apart: 79.407 mm of wire gives arcs of 17 mm, but the natural shape has 12.65 mm: ça dépend. 94.248 mm gives 30 mm: ça dépend. 80 mm apart with 118.814 mm gives 34 mm: bon. Clamps in line, 60 mm apart, 75 mm of wire: arcs 16.6, natural 12.8 mm: never bon. Property: over 1,500 random shapes the ratio is at most 1.65. Plant: 'length above the shortest path = bon'.
- 41. NEW. One STS3215 at 7.4 V lifts 200 g at 150 mm from level to vertical in 1 s, one third, one third, one third. Largest torque 0.3261 N.m. High current: peak 0.5508, mean 0.3765, root mean square 0.4062 A. Low: 0.3220, 0.1690, 0.1940 A (current from the size of the torque, rule 4.13). Tolerance 0.0005.
- 42. NEW. Voltage that this motion needs: 4.554 V in 1 s, 5.370 in 0.8 s, 5.962 in 0.7 s, 6.763 in 0.6 s, 7.906 in 0.5 s. So 0.5 s is impossible at 7.4 V, and 0.6 s is possible at 7.4 V but not at 6.0 V. Tolerance 0.001 V. Plant: look only at the torque.
- 43. NEW. MACHINE B IN MOTION. Four servos of case 41 together, network of cases 12 and 13. Margin at the last servo, one wire for each / chain. 6.0 V pack: 1 s +1.001 / +0.696; 0.9 s +0.633 / +0.322; 0.8 s +0.167 / -0.151; 0.7 s -0.440 / -0.769 (at the corner, 0.23333 s: 5.5220 V for 5.9622 V). 5.0 V, 0.25 ohm, 1 s: -0.285 / -0.590. With the weak and the strong motor of 4.2, 0.9 s: +0.076 to +1.077 / -0.286 to +0.808; 0.7 s chain: -1.510 to -0.173, "ça dépend": below 6 V the line of the motor is supposed, and a supposed value cannot prove "refusé" (`registry.md` 3.2). Plant: the blocked current stays at the value of the sheet: the weak side becomes +0.101 at 0.9 s, too high. Tolerance 0.001 V. At best 'ça dépend': the voltage at the servo is below 6 V, the lowest row of the sheet (`faits-a-confirmer` 3.2 B). The needs of cases 42 and 43 use the line of the 7.4 V row. The line of the 6 V row needs about 0.11 V less, so these margins are on the safe side. S6.0 calculates both cases also with the line of the 6 V row.
- 44. NEW. Time of the fault: case 43, chain, 0.8 s: at 0.267 s, the end of speeding up, not at the start where the current is largest. Plant 1: test only the largest current. Plant 2: a fixed step that misses this corner gives -0.148.
- 45. NEW. Missing value. Case 1 with a load that needs 3.5 V and no resistance in the sheet: ça dépend, 'bon sous 0,1 ohm'. Machine B, 1 s: limit 0.572 ohm, chain 0.437. Same load needing 3.8 V: refusé, because 0 ohm also fails. Plant: read an empty value as 0, a false 'bon'.
- 46. Same result everywhere. Cases 12, 13, 43 and 50 give the same bits on Windows, Linux and macOS, in a unit test. On the phone: in the probe, at S6.8. Plant: an order that depends on a hash table.
- 47. NEW. Largest current. Machine B, pack full 7.25 V 0.125 ohm, contacts and fuse 0 ohm, all blocked: first plug 2.049 A with one wire for each, 7.823 A in the chain. Careful sums 2.449 and 9.797 A. Plant: use the empty pack (4.215 A).
- 48. NEW. Fuse between the two ends. AWG 22, 5 A fuse, short circuit from 10 to 35 A. The ends pass (14.0 s for 5 s, 1.14 s for 0.1 s). At 17.5 A the wire supports 4.575 s and the row permits 5 s; the straight line passes: ça dépend. Plant: test the two ends only.
- 49. NEW. Two sources, common minus. Card of 0.5 A on a 5 V pack, shared minus wire of 0.1 ohm, motor of 3 A on the other pack in the opposite direction: card between 4.950 V (motor idle) and 5.250 V (motor on). Plant: 'all blocked' for the lowest voltage gives 5.250.
- 50. NEW. MACHINE A, THE GOOD ONE. Four XL330 on a 5 V adapter (4.75 to 5.25 V), main pair 0.5 m AWG 20 + 0.050 and 0.020 ohm, each servo 0.3 m AWG 22 + 0.020 ohm on each side, card 0.5 W, 3 A fuse. Each lifts 50 g at 60 mm over a quarter turn. Free current absent, limit 0.186 A at 5 V. All blocked, blocked current 10 % higher: 4.088 V for 3.7 V, plug at most 1.733 A for 3 A. Longest branch 3.767 m each way. Margin at 4.75 V, weak / strong motor of 4.2, with both ends of the free current of that motor: 0 and its own limit of 4.13 (0.186 A for the motor of the sheet at 5 V, 0.405 A for the weak one, 0 for the strong one): 0.5 s +1.334 / +2.439 bon; 0.25 s -0.695 / +0.304 ça dépend; 0.2 s -2.047 / -0.800 refusé, at 0.067 s. Tolerance 0.002 V.

# PACKAGES
1. RULES FOR ALL. One package = one session = one branch, in the calculation lane, with the next free numbers of that lane (TASK-0800, ADR-0400 and up). Needs common to all: the 'feu vert', W0, and C0 for the pattern of a module. F1 and F2 have his yes (Q71 A, Q72 A). Before the first code package of each milestone E1 to E7, an 'answers' task writes and commits its cases, and a second agent calculates them again. Each package ends with: its cases pass, its planted errors are seen, the merge rule of `order.md`, section 2, is followed, eng/test-floor.txt updated, ledger entry, French line in docs/fr/ce-que-l-app-sait-faire.md if a person sees something. Window packages also give one PC picture and one phone picture.
2. EL-01 Decision and empty module. New project Design.Electric, referenced by Design.Core. One ADR for this part. Files: 3DEngine.sln, Design.Core/Design.Core.csproj, Design.Tests/Governance/DependencyDirectionGateTests.cs, DeterminismCallGateTests.cs, BuiltAssemblyReferenceTests.cs, Design.Tests/Hosting/DocumentWriteGateTests.cs, docs/adr, docs/roadmap.md, docs/INDEX.md. Proof: a planted package reference and a planted Math.Pow in the module make the gates fail.
3. EL-02 Answers of E1 to E4: cases 1 to 35 and 45 to 49. Row S6.0 writes the answers of E5 to E7. Another agent than EL-03. New folder Design.Tests/Electric/Cases/. Proof: two sets of numbers agree within the tolerances.
4. EL-03 Solver: islands, matrix, elimination, constant power, comparison. Files: Design.Electric. Proof: cases 1 to 5, 8, 10, 17; planted: one wire counted, sign of a source, last value kept after a collapse.
5. EL-04 Models, sign rule, current range, limit of a missing number, verdict of a motor line. Proof: cases 6, 7, 9, 11 to 16, 45, 47, 49. Time for 200 nets measured on PC and phone, limit of section 9 corrected. No phone: write 'pas essayé sur le téléphone', and the next stop row measures it.
6. EL-05 Fuse, short circuit, heat of a wire, battery time, pins, signal. Proof: cases 18 to 28 and 48. The checks of case 24 stay inside the range. If not: heat = pas vérifié.
7. EL-06 Saved data 1: the family component of DataSheetRecord, ComponentRecord, ADR in the same commit. The unit kinds come from B2.1. Pattern: commit 4b72eccd of the screw. Files: Design.Contracts/Components (new), Design.Contracts/Document.cs, Handlers/ICommandHandler.cs, Schema/FieldSchema.cs, Design.Core/CommandBus.cs, StepHistory.cs, Commands, Hosting/HandlerCatalog.cs, Queries, DiagnosticCodes.cs, Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs and SchemaEventsEndpoint.cs, docs/diagnostics.md. Coordinate with C7: one sheet for a motor. Proof: old projects open with the same drawing; save, open, replay, undo and redo give the same records; a sheet with an unknown member is refused.
8. EL-07 Saved data 2: ConnectionRecord, PinOrderRecord, ElectricConditionsRecord, ConnectPlugs, GetElectricNets, CheckElectric. Same files plus Design.Contracts/Wiring (new). Proof: cases 8, 17, 18, 45 through the commands; removing a component names its connections; a removed body leaves the electric answer unchanged.
9. EL-08 First sheets, about 15: STS3215 7.4 V and 12 V, XL330-M288, bus servo adapter, Pico H card, TB6612FNG board, AS5600 board, limit switch for small currents, 5-cell NiMH pack, 5 V and 12 V sealed adapters, 5 V regulator, blade fuses 2, 3 and 5 A with holder, silicone wire AWG 20, 22, 28 with the outside diameter and the diameter of the stranded conductor, servo cable, XT30 pair. Reader A fills, reader B fills alone from the original documents, a test compares. Files: Design.Values/Library/component/. Opening a public document is reading; a purchase is not permitted. Proof: zero difference between A and B, or the value is 'inconnu'.
10. EL-09 Window E1 on PC: tree group, add a component, sheet card, connect two pins, answer card near the part, moved and docked. Files: Client.App/Ui/WindowUi.Ring.cs, WindowUi.Card.cs, WindowUi.Panel.cs, new WindowUi.Wiring.cs, new SessionComponents.cs beside SessionJoints.cs, the language files. Needs EL-07 and W5. Use the movable card of C9 if it exists. Proof: case 2 made by hand through eng/scenario-run; a picture of each state: empty, running, error, not verified, out of date.
11. EL-10 Window E1 on phone: the five touches, targets of 48 units, size 360 x 640. File: Client.App.Tests/PhoneTargetTests.cs. Proof: same scenario with no drag; the card does not hide the part; phone by adb if it is there, else 'pas essayé sur le téléphone'.
12. EL-11 Window E2: list of connections, ready-made cable, checks, conditions, Corriger. Needs EL-08, EL-09. Proof: cases 9, 13, 20, 27 found with the right word and place; the assistant proposes a whole wiring as one proposal and a person accepts it.
13. EL-12 Bodies of the components (E3): one undo group from the shape of the sheet, role bought (context before B11.4); replace by a real shape while the pins stay. Proof: the print export has no component; the body follows its part.
14. EL-13 Plug access and heat of a closed box (E3). Uses Design.Core/Queries/ExactSweep.cs (limit of 100,000 tests today) and GetFaces for the areas. Proof: cases 29, 30, 31. Above the limit: pas vérifié.
15. EL-14 Saved data 3: WirePathRecord, length, bends (E4). Uses MeasureCurve.Angle. Proof: cases 32, 33; a path follows its part.
16. EL-15 Clearance of a path and passage of a hole. Uses NearestPoints.cs and GetConnectorsQueryHandler.cs. Proof: cases 29, 34; a mesh part is counted or gives 'pas vérifié'.
17. EL-16 Draw a path by hand on PC and phone. Files: new WireMarks.cs beside ScrewMarks.cs, SceneRenderer.cs, WindowUi.Wiring.cs. Proof: a path through two holes by touch only; the length changes the voltage answer. Fallback: holes in a list, typed length.
18. EL-17 Wiring picture and exports: GetWiringSteps, list before the first power, CSV, SVG, PDF by the way of SheetExports.cs. Needs EL-11. It can come before EL-14 with typed lengths. Proof: case 35.
19. EL-18 Sensors with names and link with the orders (E5). Needs the list of orders of the lane. It makes no sensor record: a sensor is a component, with `watchJoint`, `watchBody` and `activeWhen` in its `Settings`. The order that waits for it is in `MotionRecord.Orders`. One ADR. The order holds the identifier, the window shows the name. The geometry or the conditions of the test say when the sensor touches. Proof: cases 26, 36; 'attends Butée' stops the list when Butée has no minus wire.
20. EL-19 Wire through a joint, calculation (E6): CheckWireMotion. Uses JointRecord, CheckPosesQueryHandler.cs, NearestPoints.cs. Needs EL-15. Proof: cases 37 to 40; a test script calculates the natural shapes again and finds no ratio above 2; above 10 s it runs in the background.
21. EL-20 Wire through a joint, window: clamps, moving line while the joint moves, place of the fault. Proof: scenario of case 38 on PC and phone.
22. EL-21 Electricity with the motion, calculation (E7). Needs `CheckMotion` (S3.6) and `CheckElectric` of the project (EL-07, S5.6). Design.Core passes plain numbers between the two modules; they do not reference each other. If C4 already uses another motor line, compare both on case 6 first. Proof: cases 41 to 44, 46, 50.
23. EL-22 Electricity with the motion, window: curves of voltage and current under the motion, Voir goes to the instant and to the part. Proof: machines A and B played on PC and phone.
24. EL-23 Fault set. Freeze the code at a noted commit. Then a fresh agent writes ten faulty machines and three good ones, runs them with eng/scenario-run and commits them after the run. Proof: all found with the right word and place, no good machine refused, zero 'bon' on a fault.
25. EL-24 Big stop page: score, one picture for each milestone on PC and phone, choices made, what is not verified, at most five questions. If he is absent, continue what does not depend on his trial. The circuit board starts only after this stop.

# RULES TO CHANGE
- `docs/limits.md`, "Opened since 2026-12-22": electricity is in the plan (done in `main`). Only read it.
- `docs/limits.md`, "The rules of construction": each domain keeps its own model. KEEP. A component has a body, a connection has none, and a wire path is a line attached to parts.
- `docs/CHARTER.md`, "The choices of today": our own calculation of force and time (done in `main`). The power check of a motion needs time. Do not write a second text.
- docs/adr/0118-the-2d-drawing-of-a-part.md:22, :44 and :70 say that electrical schematics have no date and are out. New ADR amends these three places.
- docs/adr/0162-the-workflow-of-the-2d-views.md:92 'electrical schematics stay out'. Stays true for the 2D views; the new ADR says that the wiring picture is a separate thing.
- docs/adr/0207-...:43 (item 1) and :75 (item 10): motion physics outside the engine, torque at a joint a non-goal. Amended by the calculation lane; EL-21 needs it.
- docs/adr/0058-the-engine-reads-the-owned-kernel.md:43 (item 1): amended one time, by P0.280. This part only adds Design.Electric to the list of the gate.
- Design.Tests/Governance/DependencyDirectionGateTests.cs, test Design_Core_References_Only_Design_Contracts_And_The_Owned_Kernel (near line 1219): add the module; also add it to the test 'References_No_Package' (near line 1205). It references only Design.Values, and no package. It gets its own rule: one permitted reference.
- Design.Tests/Governance/DeterminismCallGateTests.cs:41-42 list LogPathProjects: add Design.Electric. Its results do not enter the log, but they must be the same on each device.
- Design.Tests/Hosting/DocumentWriteGateTests.cs:43-44 and Design.Tests/Governance/BuiltAssemblyReferenceTests.cs:45 list the engine projects: add Design.Electric.
- Design.Contracts/Schema/FieldSchema.cs:23-58 unit kinds: no voltage, current, resistance, charge, power, temperature or time today. B2.1 adds them all, one time, with the ADR that amends ADR-0060 and ADR-0287 item 1.
- docs/adr/0287-units-of-outputs-and-results.md item 2: each number of a result declares its unit. Item 4 leaves out numbers inside an object; so each value inside a sheet and inside a line of CheckElectric carries its own 'unit' text.
- docs/diagnostics.md:8 list of subsystem names: add COMPONENT and WIRING, and register each code of section 2.
- CLAUDE.md, section 'Stop and ask', for a change of Design.Contracts. EL-06, EL-07 and EL-14 have the answer yes (Q71 A), for optional added data only.
- CLAUDE.md, section 'Method', 'A new command changes no host' (ADR-0016): done in main (P0.271). EL-06 adds new RECORD kinds, so it also changes the bus, as commit 4b72eccd did for screws. State it in the ADR.
- docs/adr/0197-the-role-of-a-body-and-the-print-export.md:50-51 roles print, context, excluded. A bought component has the role bought after B11.4.
- docs/roadmap.md has no row for wires or components. Add one row for each milestone E1 to E7, and docs/INDEX.md and docs/adr/README.md for the new files.
- plan.md electronics table: still correct. Changes to report: milestone order stays 1 to 7, board 8 and 9 after the big stop. The earlier research (r11.txt) refused a twist of 1800 degrees per metre for any wire; this sheet shows the number and gives no verdict without a wire sheet, because that limit was for thick robot cables.

# CHOICES
- Voltage limit 30 V DC with the battery full. Recommended: keep. Other possibility later: 60 V.
- Name of the tool: 'Câbler', inside 'Assembler'. Recommended: keep.
- Finished packs and AA NiMH in a holder only, no loose lithium cell. Recommended: keep.
- Fuse family: car blade fuses (32 V, easy to buy). Recommended: keep.
- Colours: real colour of the cable; for single wires red = plus, black = minus, always with a label. Recommended: keep.
- Air temperature at the start: 25 °C, shown in each answer and changeable. Recommended: keep.
- Extra length at the start: 10 mm at each end, rounded up to 5 mm. Recommended: keep; he can change it at any time.
- Blocked motors: by default all motors can be blocked together; he can make groups. Recommended: keep.
- First set of about 14 sheets built around the STS3215 servo. No purchase. Recommended: keep; he can name other parts.
- Wiring picture: battery always last, and 'Fait' is kept on the device only. Recommended: keep.
- A wrong wiring can be drawn and is then marked 'refusé', instead of being blocked. Recommended: keep.
- ngspice, a free circuit simulator, as a second judge in our PC tests. Not needed for this part, because each case has a hand answer. Recommended: decide with the circuit board. No download now.

# SOURCES
- STS3215 7.4 V version: input 4 to 7.4 V, blocked 2.5 A, free 150 mA, rated 650 mA; 12 V version 6 to 12.6 V. https://docs.waveshare.com/ST3215_Servo . Extract (summary of the page by a tool).
- Bus servo adapter: input must match the servo; 9 to 12.6 V, and 5 to 8.4 V also possible; 42 x 33 mm; pin order not stated. https://docs.waveshare.com/Bus_Servo_Adapter_A . Extract.
- Limited power source up to 30 V DC: 8 A, 100 VA; 30 to 60 V DC: 150/V A; with a fuse up to 20 V: 5 A. https://www.belfuse.com/resource-library/blog/overview-of-limited-power-source-lps-requirements . Extract; the page cites the older standard IEC 60950-1. The same limits for IEC 62368-1: search result only (https://www.globtek.com/en/technical-articles/limited-power-sources-lps-iec62368-1-vs-ul1310-for-ac-dc-power-supplies-and-adapters).
- EU directive 2014/35 applies from 75 V DC. https://eur-lex.europa.eu/eli/dir/2014/35/eng . Search result only.
- Extra-low voltage 120 V DC, 60 V DC in harder conditions, 15 V DC in some special places. https://wikipedia.com/wiki/SELV and https://www.ieee802.org/3/ad_hoc/PDCC/public/2021/ES1_LPS_SELV_1_0821.pdf . Search result; the second file opened, but its numbers did not come out.
- Wire resistance (tinned, maximum at 20 °C): AWG 24 28.40, 22 16.20, 20 9.88, 18 6.23 ohm per 1000 ft; current at 105 °C in a bundle: AWG 22 3 A, AWG 20 4 A. FAA AC 43.13-1B table 11-9, https://www.faasafety.gov/files/events/SO/SO35/2020/SO35100907/AC_43.13_Chapter_11_Electrical.pdf . Read (text of the PDF; the columns were joined and I separated them). US public document.
- Bend radius 10 times the largest wire, 6 times at a supported exit; slack for two new terminations. Same FAA document, paragraphs 11-117 and 11-118. Read.
- A wire on a hinged panel must twist rather than bend. Same FAA document, paragraph 11-115. Read.
- 20 A for AWG 18 with 105 °C insulation, factor 0.5 for 7 to 24 loaded conductors. US 33 CFR 183.425, https://www.law.cornell.edu/cfr/text/33/183.425 . Extract; the air temperature of the table was not found, 30 °C is my assumption.
- Blade fuse ATOF 32 V: 110 % for 100 hours, 135 % 0.75 to 600 s, 160 % 0.25 to 50 s, 200 % 0.15 to 5 s, 350 % 0.08 to 0.5 s, 600 % at most 0.1 s; breaking 1000 A. https://www.mouser.com/catalog/specsheets/littelfuse_littelfuse_atof_datasheet.pdf . Search result only, from two editions.
- k = 115 for copper with PVC, time = (k S / I)^2, up to 5 s. https://mycableengineering.com/knowledge-base/the-adiabatic-equation . Search result only; the exact standard number is not clear between sources.
- JST XH: 3 A with AWG 22, contact at most 10 mOhm new and 20 after tests. https://pcb.mit.edu/labs/lab_01_KiCAD/eXH.pdf . Search result only.
- JST PH battery plugs: no common rule for plus and minus. https://forum.digikey.com/t/polarity-standard-for-jst-ph-connectors-on-lipo-batteries/64548 and https://community.robotshop.com/tutorials/show/reversing-the-polarity-on-lipo-battery-jst-connectors . Search result only.
- Pico card: VSYS 2 to 5 V in the web guide, 3V3 output is pin 36, VSYS pin 39, STEP file with a free licence. https://www.raspberrypi.com/documentation/microcontrollers/pico-series.html . Extract. An earlier search gave 1.8 to 5.5 V from the data sheet: not opened (file too large).
- RP2040: 12 mA for a pin, 50 mA in total, 3.6 V at most on a pin. https://yamavu.github.io/PicoMite_User_Manual/hardware_details.html . Search result only, not the maker.
- AS5600 address fixed at 0x36; the AS5600L has 0x40. https://esphome.io/components/sensor/as5600/ and https://github.com/RobTillaart/AS5600 . Search result only.
- TB6612FNG board: 4.5 to 13.5 V, 1 A continuous and 3 A peak for each motor. https://www.pololu.com/product/713 . Search result only.
- Limit switch: the 5 A model needs at least 160 mA at 5 V, the small-current model 1 mA. https://docs.rs-online.com/8670/0900766b80356235.pdf . Search result only, table not clear.
- NiMH packs with six AA cells, 7.2 V 2200 mAh, 43 x 29 x 51 mm; internal resistance not given. https://www.pololu.com/product/2225 . Search result only.
- AA NiMH cell: about 25 mOhm at 1000 Hz, 1900 mAh minimum. https://farnell.com/datasheets/3684493.pdf . Search result only. The value for direct current is higher and unknown, so I used 25 and 50.
- XT30 plug: 15 A continuous, 30 A peak in one shop, 20 A in another; 0.65 to 0.70 mOhm. https://shop.pimoroni.com/products/amass-xt30-connector and https://www.lcsc.com/product-detail/C108769.html . Search result only.
- Silicone wire AWG 22: outside 1.7 mm. https://www.progressiverc.com/products/prc-silicone-wire-by-the-foot-22-awg . Search result only.
- Closed enclosures: 5.5 W/m2K steel (https://static.chipdip.ru/lib/034/DOC021034421.pdf), 3.5 plastic and the formula 4.08 Q/A + 1.1 (https://support.automationdirect.com/notes/enclosure_environment.html). Search result only.
- Correlation for a horizontal cylinder in still air, 1.02 Ra^0.148. From memory; the search did not confirm the constants. Used only as an outside check, never in the app.
- WireViz: GPL-3.0 (https://github.com/wireviz/WireViz). Fritzing: GPL v3 for the code, CC BY-SA for the pictures, and no use of its part pictures in other software (https://fritzing.org/faq). Search result only. Ideas only, no code and no picture copied.
- Shortest path with arcs and a line: published geometry of 1957. From memory; case 40 agrees with the hand formula. Calculated.
- Earlier project research: r11.txt (electronics), r13.txt (proof rules), five/moteurs.txt (STS3215 values), plan.md (steps 1 to 9), plan/annex-1.md (packages C0 to C8), memory ask-understanding-first.md (answers to Q70). Read.
- Repository: the charter of before v0.623; docs/adr/0058:43, 0118:22,44,70, 0162:92, 0197:50, 0207:43,75, 0287 items 1 to 5; Design.Contracts/Schema/FieldSchema.cs:23-58; the four gate files; docs/diagnostics.md:8; Design.Core/Commands/PatternSteps.cs:17; Design.Contracts/Fasteners/ScrewRecord.cs. Read at d617d28f.
- All numbers of the cases: calculated by scripts in planning folder work/ (net.js, cases.js, heat.js, motion.js, mach.js, couple.js, prop.js, wire.js). Calculated once, by one agent.

# VERIFIED BY THE CHECKER
- Calculated again with a second, separately written program (Node.js), folder planning folder work/elec2/ : lib.js and a.js (networks), b.js and h.js (motor and motion), c.js (sign rule), d.js and m.js (fuse, heat, path, joint), e.js and g.js (cooling limits, box), el.js (natural shape of a wire), good.js (machine A).
- Same numbers as the draft: cases 1 to 5, 7, 12, 13, 14, 17, 19, 20, 26, 28, 29, 32, 34, 37, 39. Case 33 differs in the last digit. Cases 8 to 11, 18, 27, 30, 35, 36 and 38 were checked by reading or by one line of arithmetic.
- Calculated by one program only, so a second agent must do them again before code: cases 6, 15, 16, 21 to 25, 31, 40 to 45 and 47 to 50. The convergence of case 43 was checked from 90 to 3,000 steps (chain, 0.8 s: -0.15106 V each time).
- Motor formula compared with the line of the sheet at four torques: the draft gives 332.4, 249.3, 166.2, 0 deg/s; the sheet and the new formula give 312.5, 234.4, 156.3, 0.
- Sign rule: tested for the LOWEST voltage only. The rule for the highest voltage is the opposite choice and was not tested on random networks. EL-04 must do it.
- Cooling limits: compared with two published correlations that I know from memory, for 1 to 15 mm, air 0 to 70 C, rise 3 to 100 K for the strongest radiation value. Not compared with a measurement.
- Natural shape of a wire: 1,500 random shapes, 60 parts each, no gravity, no contact. The largest ratio was 1.65. It is a calculated property, not a proof.
- Repository at d617d28f, opened again: the charter of before v0.623; CLAUDE.md 130 and 176; ADR-0058:43, 0118:22,44,70, 0162:92, 0197:50, 0207:43,75, 0287 items 1 to 5; diagnostics.md:8; FieldSchema.cs; the four gate files with their line numbers; ScrewRecord.cs, JointRecord, BodyRecord.cs; commit 4b72eccd with its 27 files; PatternSteps.cs:17; NearestPoints.cs; ExactSweep.cs:15 (limit 100,000); MeasureCurve.cs:212; AddGroup and AddScrew parameters; CheckPoses text form; PhoneTargetTests.cs; the embedded fonts of Client.App.
- Owner answers read in the project memory: Q64 to Q74, with Q71 A and Q72 A of 20:02Z. Annex 2 read whole; plan.md read for the simulation, electronics, orders, motors and screens parts; r11.txt read whole; five/moteurs.txt read whole.
- Web pages read today through a tool: Waveshare STS3215 (one voltage row for each version), ROBOTIS XL330-M288 (three rows, no free current), Bel Fuse limited power source, 33 CFR 183.425 and 183.455, Pololu 713. Text of the Energizer NiMH handbook read: open voltage about 1.4 V.
- Not opened today: the fuse sheet (no answer from the site), the Pico and RP2040 data sheets (too large, or moved), IEC 60950-1, IEC 62368-1 and IEC 60364 (sold), JST XH, AS5600, XT30, limit switch. Their values stay 'to read again' in EL-08.
- Not checked: speed of the solver on the phone, an embedded data file in Design.Core against each gate, wiring by touch, the state of the other lanes and their numbers.
- Nothing was changed in the repository, nothing was built, no program was installed and nothing was bought. One public PDF (the battery handbook) was saved by the web tool in its own results folder.