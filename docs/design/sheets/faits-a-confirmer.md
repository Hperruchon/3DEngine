# FACTS THAT THE PLAN NEEDS BEFORE THE GO: DEVELOPER SHEET

Date: 2026-12-24, checked version. State: research finished. P0.282 built section 1.3 and downloaded the three judges on 2026-12-24 (ADR-0600).

**How to read this sheet**
- [A] = technical decision of the agent. It is reversible. Write the reason if you change it.
- [READ] = the page or the file was opened. [SUMMARY] = only the summary was read. [UNCONFIRMED] = nobody read the original.
- Lengths in mm, limits in µm, unless the line says other.
- States of a value are those of `registry.md` 3.2.
- If an older sheet gives a different number for a value of table 3.1, this sheet wins. The older sheet keeps its method.
- The cases, packages, rules of section 8, sources and weak points are part of this sheet.

---

# 0. WHAT THE PERSON GETS

1. Three independent programs check our calculations before he reads a "bon". He gives one permission, one time.
2. The table of the gap is read in the standard. No cell waits for a second reader.
3. The values that decide a "bon" have a named source. The others give "pas vérifié" or "ça dépend".
4. No new window. On PC and phone, « Détail » shows for each value: number, low side, high side, state, source.

---

# 1. THE THREE JUDGES

## 1.1 Common rules

- A judge calculates the same case with another program. It runs on the development PC only.
- Code of `Design.*` starts no external program (ADR-0207 item 1). Only programs in `eng/` start a judge.
- The judge runs by hand. Its numbers go into the repository. The usual tests compare our result with these committed numbers. So the pipeline and the phone need no judge. No usual test starts a judge and no test is skipped for an absent judge.
- Never commit a program, a library or a file of a judge.
- An absent judge is "not run". It is never "pass".
- Each committed result file names: program, version, SHA-256 of the downloaded file, date, case, numbers, tolerance.
- Folder: `C:\Outils-de-test\`, outside each repository. Subfolders `mujoco-4.2.0`, `calculix-2.24`, `kicad-10.0.9`, `downloads`, `kicad-settings`. [A]
- One environment variable gives the folder: `ENGINE_JUDGE_TOOLS`. The repository has this pattern today: `ENGINE_ROBOT_FILES` (`Design.Tests/Assembly/RobotPartsProbeTests.cs`).
- The version is pinned. A new version needs a new pin, a new checksum, his permission and a new run of all cases of that judge.
- Total to download: 1,042,345,243 bytes (1.04 GB).

## 1.2 Table

| | MuJoCo | CalculiX | KiCad |
|---|---|---|---|
| Maker | Google DeepMind | Guido Dhondt, Klaus Wittig | KiCad project |
| Official address | https://github.com/google-deepmind/mujoco/releases | http://www.dhondt.de/ | https://www.kicad.org/download/windows/ |
| Newest stable version | 4.2.0, 2026-12-16 | 2.24, file of 2026-11-22 | 10.0.9, files of 2026-12-15 |
| Exact file | `mujoco-4.2.0-windows-x86_64.zip` | `calculix_2.24_4win.zip` | `kicad-10.0.9-x86_64.exe` |
| Size in bytes | 21,825,434 | 46,507,937 | 974,011,872 |
| SHA-256 | `3e423ba77687a34cdca54d25db443542708c746a46373e7e0673006c699872ff`. The maker also gives a `.sha256` file | none published. The first download of P0.282 gave `8c22c627a2e134b988121a9028a4b0c20fa9aa834448c94040c5cefadee49905` | `57fbbddd41a2a5b9d12d7c650bb159033d508396088582be2e79ac9c1286130a`, from the GitHub release page, not from the download page. The file also has a code signature |
| Licence | Apache-2.0 | GPL 2 or later | GPL 3 or later. Libraries CC BY-SA 4.0 with an exception for designs |
| Use in tests only | Permitted, no duty | Permitted. The GPL gives duties only when we distribute the program | Permitted, same reason |
| Installation | Unzip, P0.282 | Unzip, P0.282 | Installer, current user, silent. First step of S9.15 |
| Rows of `order.md` | S2.7, S7.11 | S8.13 | S9.15 |
| Removal | Delete the folder | Delete the folder | Run the uninstaller, then delete the folder and the settings folder |

Versions, sizes and checksums were read two times, by two agents, from the public release service. The size and the date of the CalculiX file come from the server.

The Windows file of CalculiX is on the site of the author. His page describes it as an update of the bconverged distribution, with converters of a third person, and says that the programs also run without that distribution.

**Direct addresses**
- https://github.com/google-deepmind/mujoco/releases/download/4.2.0/mujoco-4.2.0-windows-x86_64.zip
- https://www.dhondt.de/calculix_2.24_4win.zip (use https, not http)
- https://github.com/KiCad/kicad-source-mirror/releases/download/10.0.9/kicad-10.0.9-x86_64.exe

## 1.3 `eng/judges/`: pins and check

Files (new, Node.js, no package):
- `eng/judges/judges.json`: for each judge `name`, `version`, `date`, `url`, `file`, `bytes`, `sha256`, `sha256Origin` (`maker`, `release-page`, `first-download`), `folder`, `licence`, `signer` (an installer only) and `asks` (the program, its SHA-256 and how it gives its version).
- `eng/judges/get.js <name>`: download, check, unpack. It refuses a name that is not in `judges.json`.
- `eng/judges/check.js`: no network. One line for each judge: `present`, `absent`, `wrong checksum` or `wrong version`.

Steps of `get.js`:
1. Read `ENGINE_JUDGE_TOOLS`. Empty: stop with a clear text. Inside a git repository (a parent folder holds `.git`): stop.
2. Download to `downloads/<file>.part`.
3. Compare the size. If it differs, delete the part file and stop.
4. Calculate the SHA-256 with `node:crypto`. If it differs, delete the part file and stop. If `sha256` is empty and the origin is `first-download`: keep the file, print the value, and stop with "write this value in judges.json, then run again". Do not unpack.
5. Rename the file. Unpack a zip with `tar -xf` of Windows into a new empty folder.
6. KiCad only: PowerShell `Get-AuthenticodeSignature`. The status must be `Valid` and the signer must contain `KICAD SERVICES CORPORATION`. Do this before the installer starts. P0.282 stops here for KiCad. S9.15 adds `get.js kicad --install` and installs it.
7. Print the version that the program itself gives. It must equal the pin.

Edge cases: no network; a stopped download (the next run starts from zero); a full disk; a folder with a space or an accent; a second run (present and correct: do nothing).

## 1.4 MuJoCo

- The zip has no installer. The program needs a processor with AVX. Check `System.Runtime.Intrinsics.X86.Avx.IsSupported` first.
- It writes `MUJOCO_LOG.TXT` in the working folder when it warns. Use a temporary working folder.
- **Judge with no window.** `eng/mujoco-judge/` is a small .NET console program. It is not in `3DEngine.sln`, so no pipeline job needs the library. It loads `bin\mujoco.dll` with `NativeLibrary` and calls C functions. It links no graphics library.
- Functions, read in `mujoco.h` 4.2.0: `mj_versionString`, `mj_loadXML(filename, vfs, error, error_sz)`, `mj_makeData`, `mj_step`, `mj_forward`, `mj_stateSize(m, sig)`, `mj_getState(m, d, state, sig)`, `mj_setState(m, d, state, sig)`, `mj_fullM(m, d, dst)`, `mj_name2id`, `mj_printFormattedData(m, d, filename, format)`, `mj_deleteData`, `mj_deleteModel`.
- State bits: time 1, positions 2, speeds 4. So `sig = 7`. Do not read the large C structures from C#: their layout changes with each version.
- **Efforts of a given motion**: set positions and speeds, call `mj_forward`, read the full mass matrix M with `mj_fullM` and the field `qfrc_bias` from the printed data (format `%.17g`). Effort = M x acceleration + bias. The acceleration comes from the case.
- Do not read `qacc_smooth`. In version 4.2.0 the integrator `discrete` can set it to zero [READ, list of changes].
- Write in each model file: `integrator`, `timestep`, `gravity="0 0 -9.81"`, `cone="elliptic"`, `impratio`, and each flag that changes contacts. Reason: version 4 corrected `RK4` for ball and free joints, and added the flag `primalnoslip`.
- Do not use the plugin `cable`, the element `composite`, or `flexvert`: version 4 removed them.
- Two steps for each run (h and h/2). If the runs differ by more than one third of the tolerance: "not decided".
- Tolerance 0.1 % on efforts and 1 % on free motion (S2.7). For contacts use section 8 of `sol-chocs-marche`: 5 % opens a question, and the closed formula decides.
- MuJoCo cannot prove that a joint or a block holds, because its friction is soft. Use the formula.
- Second choice: the npm package `@mujoco/mujoco` 4.2.0 (WebAssembly). Its text says work in progress. It is not in the go message, so it needs a new permission.

## 1.5 CalculiX

- We use the solver `ccx` only. P0.282 opened the zip: it holds `ccx_i4_static.exe`, `ccx_i4.exe` and `ccx_i8.exe` in the folder `calculix_2.24_4win`. The two last need the library `mkl_rt.3.dll` of Intel, which is not in the zip and not in the go message. So the pin names `ccx_i4_static.exe`. It prints 2.24 with `-v` and then gives the exit code 201, which is no error here (ADR-0600 item 5).
- **Start with no window**: working folder = temporary folder of the case, command `ccx -i <job>`, input `<job>.inp`. Set `OMP_NUM_THREADS=1` [UNCONFIRMED for this version].
- **The exit code is not sufficient.** The source shows 201 on an error (`stop.f`), but the main file also has paths that end with code 0. A run is correct only if all are true: code 0; `<job>.dat` and `<job>.frd` exist, are not empty and are newer than the start; no line of the output starts with `*ERROR`; the displacement of the named node is in the `.dat` file.
- Input: 20-node bricks (`C3D20R`, second run with `C3D20`). Three grids. `*NODE PRINT` (U) and `*EL PRINT` (S, E). Units N, mm, MPa.
- **Do not use** `*SECTION PRINT` together with `*ORIENTATION`, and do not use the energy output. The author corrected both in the source on 2026-12-18, after the Windows file.
- First run: the steel bar of case 17 and case 31 of `resistance`. Their answers are formulas, and our own code writes the input. So no second download is necessary.
- Cases: 20, 26, 27, 32, 36 and 41 of `resistance`.

## 1.6 KiCad

- **When.** The first step of S9.15. In the first hour he can also start it by hand, after the check of the checksum. If Windows asks a question and he is absent, only S9.15 is parked.
- **Silent installation for the current user**: `kicad-10.0.9-x86_64.exe /currentuser /S /D=C:\Outils-de-test\kicad-10.0.9`. `/D` is the last argument and has no quotation marks.
- It writes entries in the registry of the user, a start menu group and file associations. It can use the network for its Python tools. The judge starts only `kicad-cli`. It starts no tool of KiCad that downloads. The official page says up to 10 GB on the disk.
- Set `KICAD_CONFIG_HOME` and `KICAD_DOCUMENTS_HOME` = `C:\Outils-de-test\kicad-settings` in the process that starts KiCad, not in Windows.
- **Judge with no window**: `bin\kicad-cli.exe pcb drc --format json --severity-all --exit-code-violations --refill-zones --output <result.json> <board.kicad_pcb>`. Exit 0 = no fault. Exit 5 = faults. Each other code = the judge did not run. The options and both codes were read two times.
- `kicad-cli version` gives the version only.
- KiCad 10 opens our file format of KiCad 9 (`version 20241229`).
- Commit counts and names of the faults. Never commit a KiCad file.
- Removal: run the uninstaller in the install folder with `/S`, check that the start menu group is gone, delete `kicad-10.0.9` and `kicad-settings`.

## 1.7 If a judge is refused or fails

| Judge | What stays |
|---|---|
| MuJoCo | A second agent calculates the cases again with another method (energy and Lagrange, not Newton-Euler). S2.7 passes with this text in the ledger |
| CalculiX | A second calculation with another element. S8.13 passes with this text |
| KiCad | S9.15 is parked. The page says that no other program judged the board |

Stop rule: two sessions on one judge with no first result. Then use the fallback.

---

# 2. THE TABLE OF THE GAP

## 2.1 Result

- Classes H7, H8, H11, g6, f7, h6, p6, c11. All ranges up to 250 mm. Above 250 mm: only H11/c11 (2.4).
- Source A is the standard: IS 919 part 1:1993, which reproduces ISO 286-1:1988. Tables 1 and 2 were read as pictures. The checker read the picture of table 2 (classes c, f, g, h) again: equal.
- Other tables: ANSI B4.2, JIS B 0401 (Miki Pulley), Wikipedia, FreeCAD.
- **Each cell has the standard and at least one other table. No cell has one source only.** State: `standard`.
- Weakest cells (standard + FreeCAD): H11 and c11 for 120 to 140, 160 to 180 and 200 to 225 mm.
- **Compared with `annex.md`: 114 numbers, 0 differences.** The old sentence of its section 5 ("All other cells come from the knowledge of an agent") is no longer true.
- The sizes of the screwdriver bit are not among these numbers. They were read in the edition of 1975 of ISO 1173, table read as a picture: bit 6.292 to 6.350 across flats, corners 7.11 to 7.18; socket 6.390 to 6.448, corners at least 7.22. State `standard`, edition 1975. The present edition is ISO 1173:2001. B7.0 found it in a catalogue on 2026-12-25. Its text is not free, so the sizes keep the mark "edition 1975".
- Compared with the sheets: 25 numbers, 0 differences.
- The widths IT6 to IT14 up to 500 mm (117 values) equal the standard. State `standard`.
- **One wrong public cell**: Wikipedia gives c11 for 6 to 10 mm as -80/-205. The correct value is -80/-170. Read the standard first.

## 2.2 Limits, µm. A range includes its upper size

| Range | H7 | H8 | H11 | g6 | f7 | h6 | p6 | c11 |
|---|---|---|---|---|---|---|---|---|
| up to 3 | +10 | +14 | +60 | -2/-8 | -6/-16 | 0/-6 | +12/+6 | -60/-120 |
| 3 to 6 | +12 | +18 | +75 | -4/-12 | -10/-22 | 0/-8 | +20/+12 | -70/-145 |
| 6 to 10 | +15 | +22 | +90 | -5/-14 | -13/-28 | 0/-9 | +24/+15 | -80/-170 |
| 10 to 18 | +18 | +27 | +110 | -6/-17 | -16/-34 | 0/-11 | +29/+18 | -95/-205 |
| 18 to 30 | +21 | +33 | +130 | -7/-20 | -20/-41 | 0/-13 | +35/+22 | -110/-240 |
| 30 to 50 | +25 | +39 | +160 | -9/-25 | -25/-50 | 0/-16 | +42/+26 | 30 to 40: -120/-280; 40 to 50: -130/-290 |
| 50 to 80 | +30 | +46 | +190 | -10/-29 | -30/-60 | 0/-19 | +51/+32 | 50 to 65: -140/-330; 65 to 80: -150/-340 |
| 80 to 120 | +35 | +54 | +220 | -12/-34 | -36/-71 | 0/-22 | +59/+37 | 80 to 100: -170/-390; 100 to 120: -180/-400 |
| 120 to 180 | +40 | +63 | +250 | -14/-39 | -43/-83 | 0/-25 | +68/+43 | to 140: -200/-450; to 160: -210/-460; to 180: -230/-480 |
| 180 to 250 | +46 | +72 | +290 | -15/-44 | -50/-96 | 0/-29 | +79/+50 | to 200: -240/-530; to 225: -260/-550; to 250: -280/-570 |

The lower limit of each H class is 0.

## 2.3 Gaps, mm

Minimum gap = lower limit of the hole - upper limit of the shaft. Maximum gap = upper limit of the hole - lower limit of the shaft. A negative gap is a tightening.

| Size | H7/g6 | H8/f7 | H7/h6 | H7/p6 | H11/c11 |
|---|---|---|---|---|---|
| 3 | 0.002 to 0.018 | 0.006 to 0.030 | 0 to 0.016 | -0.012 to 0.004 | 0.060 to 0.180 |
| 6 | 0.004 to 0.024 | 0.010 to 0.040 | 0 to 0.020 | -0.020 to 0 | 0.070 to 0.220 |
| 8 and 10 | 0.005 to 0.029 | 0.013 to 0.050 | 0 to 0.024 | -0.024 to 0 | 0.080 to 0.260 |
| 12 and 16 | 0.006 to 0.035 | 0.016 to 0.061 | 0 to 0.029 | -0.029 to 0 | 0.095 to 0.315 |
| 25 | 0.007 to 0.041 | 0.020 to 0.074 | 0 to 0.034 | -0.035 to -0.001 | 0.110 to 0.370 |
| 30 to 50 | 0.009 to 0.050 | 0.025 to 0.089 | 0 to 0.041 | -0.042 to -0.001 | 0.120 to 0.440 (to 40), 0.130 to 0.450 |
| 60 and 63 | 0.010 to 0.059 | 0.030 to 0.106 | 0 to 0.049 | -0.051 to -0.002 | 0.140 to 0.520 |
| 65 to 80 | as 60 | as 60 | as 60 | as 60 | 0.150 to 0.530 |
| 100 | 0.012 to 0.069 | 0.036 to 0.125 | 0 to 0.057 | -0.059 to -0.002 | 0.170 to 0.610 |
| 100 to 120 | as 100 | as 100 | as 100 | as 100 | 0.180 to 0.620 |
| 120 to 180 | 0.014 to 0.079 | 0.043 to 0.146 | 0 to 0.065 | -0.068 to -0.003 | 0.200 to 0.700, 0.210 to 0.710, 0.230 to 0.730 |
| 180 to 250 | 0.015 to 0.090 | 0.050 to 0.168 | 0 to 0.075 | -0.079 to -0.004 | 0.240 to 0.820, 0.260 to 0.840, 0.280 to 0.860 |

## 2.4 One error in the rule of `annex.md` section 4, "Parts with no function that are near"

The rule says: "Above 250 mm: 0.86 mm." This is the value for 250 mm. For larger parts it is too small, so two near parts can pass with no message. The standard gives for H11/c11:

| Size | Gap | Size | Gap |
|---|---|---|---|
| 250 to 280 | 0.300 to 0.940 | 355 to 400 | 0.400 to 1.120 |
| 280 to 315 | 0.330 to 0.970 | 400 to 450 | 0.440 to 1.240 |
| 315 to 355 | 0.360 to 1.080 | 450 to 500 | 0.480 to 1.280 |

- New rule: use this table up to 500 mm. State `standard` (read in the standard; the class c above 250 has no second table).
- A function on a size above 250 mm and up to 500 mm: the functions of H11/c11 use this table. Each other class answers "pas vérifié", because its values were not read.
- Above 500 mm the class c does not exist. Use 1.28 mm as the distance, and a function on such a size answers "pas vérifié". [A]
- This distance only raises the message for near parts. It never gives "bon".

## 2.5 Code

`Design.Values/FitTable.cs` (new). Reason for the place: `Design.Core` needs it at B1.1 and `Design.Making` needs it at B7.2, and a block references only `Design.Values`. It holds whole micrometres, one row for each range, and the class c with its smaller ranges. Search: the first range whose upper size is not smaller than the size. Refuse a size of 0 or less. No `Math` function.

---

# 3. VALUES THAT DECIDE A "BON" OR A "REFUSÉ"

## 3.1 The table

| # | Value | Old | New | Source | State |
|---|---|---|---|---|---|
| 1 | STS3215 7.4 V version, row 7.4 V | 2.5 A blocked, 0.15 A free, 1.912 N.m, 312.5 deg/s, "one row only" | Same. Rated 0.490 N.m at 0.65 A | Maker specification A/0 of 2020-04-10, machine translated copy [READ] | sheet, confirmed |
| 2 | Same servo, row 6 V | absent | 2.0 A, 0.13 A free, 1.618 N.m, 252.1 deg/s, rated 0.392 N.m at 0.50 A | same | sheet, **new** |
| 3 | Same servo, protection | 80 % of the blocked torque for 2 s | Also: **above 2 A for 2 s the output goes off**. Also outside 4 to 7.4 V and above 70 °C. The current, the share and the time can be changed in the servo | same | sheet, **new** |
| 4 | Same servo, torque for each ampere | 7.8 kg.cm (a division) | The sheet prints 8 kg.cm. The line of row 1 gives 8.30. Use the smaller for "bon". Winding 2.5 Ω, ratio 1:345, play 0.5 degree (sign not readable) | same | sheet, corrected |
| 5 | Same servo, connector | order from a search | 1 minus, 2 plus, 3 signal, with a drawing. Type 5264, 3 pins | same, picture | sheet, confirmed |
| 6 | STS3215 versions | one name | The 12 V version and C046 have other numbers. C046: 1.41 N.m and 3.3 A at 7.4 V. Its sheet gives two gear ratios | Akizuki copy, 2025-04-15 [READ] | sheet. The exact version is necessary |
| 7 | XL330-M288 | 3.7 to 6.0 V, 0.42 / 0.52 / 0.60 N.m at 1.11 / 1.47 / 1.74 A, 76 / 103 / 123 turns a minute | Same | Maker page [READ] | sheet, confirmed |
| 8 | XL330 free current | not published | Not published | same | unknown |
| 9 | PLA Basic V3.0 | 2580 ± 220 and 2060 ± 170; 35 ± 4 and 31 ± 3; bending 2750 ± 160 and 2370 ± 150, 76 ± 5 and 59 ± 6 MPa; 57 °C at 0.45 MPa; 1.24 | Same. Also 54 °C at 1.8 MPa | Maker sheet [READ] | sheet, confirmed. Bars full, dried and annealed. The sheet does not say what ± means |
| 10 | PETG Basic V3.0 | absent | 2780 ± 65 and 2550 ± 100; 51 ± 1 and 35 ± 6; bending 1950 ± 50 and 1740 ± 40, 75 ± 3 and 56 ± 4 MPa; 68 °C at 1.8 MPa, 71 at 0.45; 1.25 | Maker sheet [READ two times] | sheet, **new** |
| 11 | PETG HF V1.0 | absent | 1810 ± 190 and 1540 ± 130; 34 ± 4 and 23 ± 4; bending 2050 ± 120 and 1810 ± 140, 64 ± 3 and 48 ± 4 MPa; 62 °C at 1.8 MPa, 69 at 0.45; 1.28 | Maker sheet [READ two times] | sheet, **new** |
| 12 | PLA, filling 25 %, stiffness | 1245 MPa as the low side | 1245.41 is a **mean** of 5 bars, 83.79 is **one standard deviation**. Low side **893** (section 3.2 A) | mdpi.com 1996-1944/18/14/3262 [READ two times] | published, **corrected** |
| 13 | PLA, filling 25 %, strength | low side 26.24 MPa | 26.24, deviation 0.77. Low side **23.0**. Then across 14.8 and slip 10.6 (same ratios 0.644 and 0.463) | same. 2 walls, layer 0.2 | published, corrected |
| 14 | PLA below 25 % filling | covered by the "unknown print" row | No low side | the study stops at 25 % | unknown |
| 15 | PLA on PLA, start of slip | 0.12 to 0.38 | Same. A pair of printed parts, threads at 0, 45 and 90 degrees | DOI 10.1177/1464420720978997 [SUMMARY] | published, one study |
| 16 | PETG on PETG | 0.13 to 0.21 | Same | same [SUMMARY] | published, one study |
| 17 | PLA on steel | 0.49 (search) | Start 0.20 to 0.30, slide 0.14 to 0.23. Smooth steel, dry, 30 to 70 N. With oil: 0.16 to 0.20 and 0.14 to 0.17 | Tribology in Industry 46/1 2024, figures 7 to 10 [READ two times] | published, **corrected**, for this condition only |
| 18 | PETG on steel | absent | Start 0.24 to 0.30, slide 0.18 to 0.26, dry | same | published, new |
| 19 | Printed class of a desktop printer | IT9 to IT14 | Same | DOI 10.1155/mdp2/7177386 [SUMMARY]. Second paper, euspen ICE26126 [READ]: ±0.1 to ±0.3 mm, IT11 to IT14 before correction | published, confirmed as a range |
| 20 | Layer rule at the exact half | 2.1 at 0.2 gives 2.2 (search) | The page gives both cases: 0.5 gives 0.4, and 2.1 gives 2.2. "Use both values at a tie" is correct | wiki.qidi3d.com [READ] | sheet, confirmed |
| 21 | ISO 7380-1 key / depth M3 to M6 | 2/1.04, 2.5/1.3, 3/1.56, 4/2.08 | Same | ISO 7380-1:2022, public sample [READ] | standard, confirmed |
| 22 | ISO 10642 smallest key depth | 1.1, 1.5, 1.9, 2.2 | Edition 2020: 1.1, **1.4**, **1.75**, 2.2. The old numbers are those of 2013. Use the smaller | fasten.it [READ two times], one table | `unconfirmed`. Safe for the tool because smaller |
| 23 | ISO 2338 pins | unconfirmed | Diameter m6 or h8. Chamfer 0.5, 0.63, 0.8, 1.2, 1.6, 2, 2.5 for 3, 4, 5, 6, 8, 10, 12. Length ±0.25 up to 10, ±0.5 up to 50, ±0.75 up to 200. m6: 3 +8/+2; to 6 +12/+4; to 10 +15/+6; to 18 +18/+7; to 30 +21/+8 µm | ISO 2338:1997, public sample [READ] and fasten.it | standard, confirmed |
| 24 | Washers ISO 7089, smallest outside | 6.64, 8.64 | M3 6.64, M4 8.64, M5 9.64, M6 11.57 | Calculated with IT14. The class h14 was not read in ISO 7089 | unconfirmed |
| 25 | ISO 4017 head height | 2.2, 3, 3.74, 4.24 | Same. Largest values of grade B | fasten.it [READ], one table | unconfirmed |
| 26 | ISO 4032 nut M6 | 5.2 / 4.9 | Two editions: 5.2 / 4.9 and 5.0 / 4.7. Pocket: use 5.2. Thread in contact: use 4.7 | sample of 1999 and fasten.it 2013 [READ] | standard for 5.2 / 4.9 |
| 27 | Inserts, long model, hole / wall / length | 4.0/1.6/5.7, 5.6/2.1/8.1, 6.4/2.6/9.5, 8.0/3.3/12.7 | Same, **for the ruthex RX model only**. The hole is column D3 (M4: D1 6.3, D2 5.5, D3 5.6) | Shop pages with the table of the maker [READ] | sheet for this model |
| 28 | Inserts of another maker | same values | Albany County, M3 to M6: holes 4.0, 5.3, 6.4, 7.6; walls 0.95, 1.25, 1.45, 1.55. No common rule exists | Maker PDF [READ two times] | sheet for that model |
| 29 | Wire resistance AWG 18, 20, 22, 24 | 20.440, 32.415, 53.150, 93.176 mΩ/m | Same: 6.23, 9.88, 16.20, 28.40 Ω for 1000 ft | FAA AC 43.13-1B, table 11-9 [READ two times] | published, confirmed |
| 30 | Wire current in a bundle, 105 °C | not used | 18: 6 A, 20: 4 A, 22: 3 A, 24: 2.5 A (33 or more wires, air 70 °C, harness loaded to 20 % at most) | same | published, new check |
| 31 | Boat rule, 20 A for AWG 18 | read by a tool | Same. Factors 0.70, 0.60, 0.50, 0.40 | 33 CFR 183.425 and .455 [READ] | published, confirmed |
| 32 | Blade fuse ATOF, cold resistance (typical) | 31.1 and 17.85 mΩ, 137 and 128 mV at 3 and 5 A | Same. 2 A: 53.5 mΩ, 141 mV. 10 A: 7.70 mΩ, 109 mV | Maker sheet, revision 2024-09-27 [READ two times] | sheet, confirmed |
| 33 | Blade fuse ATOF, times for 3 to 30 A | 110 % 100 h; 135 % 0.75 to 600 s; 160 % 0.25 to 50; 200 % 0.15 to 5; 350 % 0.08 to 0.5; 600 % at most 0.1 | Same. For 1 and 2 A the smallest times at 135, 200 and 350 % are 0.35, 0.1 and 0.02 s. For 35 and 40 A: 100 % for 100 h, and 0.15 s at 600 % | same | sheet, confirmed |
| 34 | Blade fuse, current in warm air | absent | At 65 °C: 3 A stays 3, 4 A gives 3, 5 A gives 4, 10 A gives 8. At 85 °C: 2, 3, 4, 7. The sheet calls it typical, with a margin of 20 % | same | sheet, **new** |
| 35 | Blade fuse with no maker name | same as ATOF | 135 % can last **1,800 s** (FKS model of the same maker) | FKS sheet [READ] | sheet, new |
| 36 | Wire heat factor k | 115 | 115 for copper with PVC, from 70 to 160 °C | mycableengineering.com [READ]. Not the standard | published |
| 37 | JST XH | 3 A with AWG 22, 10 then 20 mΩ | Same | Maker sheet, copy of a university [READ] | sheet, confirmed |
| 38 | Raspberry Pi Pico | VSYS 1.8 to 5.5 V | Same. 3V3 output: less than 0.3 A | Data sheet [READ] | sheet, confirmed |
| 39 | RP2040 pins | 12 mA, 50 mA in total, 3.6 V | Same. Low at most 0.50 V, high at least 2.62 V | Data sheet, table 646 [READ] | sheet, confirmed |
| 40 | AS5600 | address 0x36 | Same, fixed. 4.5 to 5.5 V or 3.0 to 3.6 V. Field 30 to 90 mT | Maker sheet, copy [READ] | sheet, confirmed |
| 41 | TB6612FNG | 4.5 to 13.5 V, 1 A, 3 A peak (board) | Chip: 15 V absolute limit, 1.2 A mean, 3.2 A peak. Keep the board values: they are smaller | Maker sheet [READ in part] | sheet for the chip, unconfirmed for the board |
| 42 | DRV8871, hot | 610 and 500 mΩ (search) | Same, for the car version Q1. Normal version: 360 and 320 mΩ at room temperature | Maker sheets [READ] | sheet, confirmed |
| 43 | Opening force of a hand | 22.2 N | 5 lbf = 22.24 N | access-board.gov [READ] | published, confirmed |
| 44 | Laser cut, smallest hole | not fixed | 50 % of the thickness. Water jet 1.78 mm. Router 3.18 mm | sendcutsend.com [READ] | sheet of this shop |
| 45 | Laser, smallest bridge 50 % | search | **Not on the page.** It sends to the page of the material | same | unconfirmed |
| 46 | Laser thickness 0.381 to 19.05 | unconfirmed | Not on the page | same | unconfirmed |

Rows 22, 24 and 25 have one table only. By `registry.md` 3.2 such a value gives "pas vérifié" when it decides.

## 3.2 What changes in the answers

**A. Low side of a study with a mean and a deviation. [A]**
- Low = mean - k x deviation, with the one-sided factor for 95 % of the parts and 95 % confidence. High = mean + k x deviation.
- k depends on the number of samples n. For n = 5, k = 4.203 (a simulation of 2 million sets gives 4.201). It comes from the non-central t distribution. This sheet uses n = 5 only; another n needs its own k. The measuring piece of `nervures-fabrication` uses another factor: two-sided, for 95 % of the parts and 95 % confidence.
- Reason: mean minus one deviation is not a guaranteed minimum. About one print in six is below it, and that gives a false "bon".
- If the study does not give n or the meaning of its ±: the value is `Value` only, with no side (registry 11.3).
- A maker sheet with "±" and no meaning keeps its own minus and plus, state `sheet`, as the registry does for PLA. The page « Détail » says "écart donné par la fiche". This is a weak point.

**B. The servo at 7.4 V (S2.6, S3.2, S5.7, S10).**
- Line of the 7.4 V row: R = 7.4 / 2.5 = 2.960 Ω. Torque constant = 1.91230 / (2.5 - 0.15) = 0.81374 N.m/A. Speed constant = (7.4 - 0.15 x 2.960) / 5.45415 = 1.27536 V.s.
- The same line at 6 V gives 2.027 A, 1.527 N.m and 249.6 deg/s. The sheet gives 2.0 A, 1.618 N.m and 252.1 deg/s. The line is 5.6 % low on the torque and 1.0 % low on the speed: the safe side. Between 6 and 7.4 V, use the row of the lower voltage as the low side.
- Below the lowest row of the sheet: use the line of the lowest row. The word is at most « ça dépend ».
- The sheet gives no tolerance, so each torque has the usual spread of 10 % (registry 11.3).
- **Effort that lasts more than 2 s, at 7.4 V:**

| | Low side, for "bon" | High side, for "refusé" |
|---|---|---|
| 80 % of the blocked torque | 0.9 x 1.530 = 1.377 | 1.1 x 1.530 = 1.683 |
| 2 A | 0.9 x 1.85 x 0.78453 = 1.306 | 1.1 x 1.85 x 0.81374 = 1.656 |
| Limit used (the smaller) | **1.306 N.m** | **1.656 N.m** |

  Up to 1.306: bon for this rule. Above 1.656: refusé. Between: ça dépend. 0.78453 N.m/A is the printed 8 kg.cm for each ampere.
- At 6 V the 80 % rule decides: bon up to 1.165, refusé above 1.424.
- An effort with no end uses the rated value: at 7.4 V bon up to 0.441, refusé above 0.539; at 6 V bon up to 0.353, refusé above 0.431. The cause is « au-delà de l'effort continu de la fiche ».
- The person can type other protection settings. Then his values win (state `typed`).

**C. The catch of box 1.** The geometry, the law and the numbers are in `objects.md` section 3 (two side arms). The first version of this part calculated an older front tongue. Those numbers are removed. Weight of the lid: 0.1836 N.

| Quantity | Filling not known, mean 1245 (wrong) | Filling not known, low side 893 | Rempli à fond, 2360 |
|---|---|---|---|
| hold, low side | 0.2628 N | **0.1885 N** | **0.4981 N** |
| hold / weight | 1.43 | **1.03** | **2.71** |
| hold with zero friction | 0.2065 N | 0.1481 N | 0.3914 N |
| contents that are sure (margin 1.2) | - | none | 23.60 g, shown 23 g |
| word for the lid | a false bon | **ça dépend** | **bon** |

- "Bon" needs a hold of at least 1.2 times the weight (`registry.md` 11.3). The word becomes bon at 1044 MPa.
- With no filling named, the word is « ça dépend », and the app asks for the filling. One tap on « Rempli à fond » gives « bon, 2,7 fois ».
- The good object « Boîte 1 » of B5.0 and B8 is printed full. Its file says it.
- 1161.62 MPa (one deviation) would give 0.2452 N, 1.34 times and the word bon. This is the false "bon" that this check removes.

**D. Opening of the lid.** The high side is 12.41 N at a friction of 0.38, 14.70 at 0.45 and 16.73 at 0.50. The limit 22.2 N is reached at 0.599. The only study stops at 0.38. The word is bon, and « Détail » names the friction.

**E. PETG.** The name "PETG" is not a data sheet. Two products of one maker differ by up to 1.8 in stiffness.

| | Low stiffness | High stiffness | Strain with no damage | Strain at break, high side |
|---|---|---|---|---|
| PETG Basic | 1700 | 2845 | 0.42 x 50 / 2845 = 0.738 % | 78 / 1900 = 4.11 % |
| PETG HF | 1410 | 2170 | 0.42 x 30 / 2000 = 0.630 % | 67 / 1930 = 3.47 % |
| product not known | 1410 | 2845 | 0.42 x 30 / 2845 = 0.443 % | 4.11 % |

- Low = the smallest of tension and bending minus the spread. High = the largest plus the spread. All for a full print.
- Strain with no damage of a named product = 0.42 x low strength / high stiffness, both of its tension test: 2780 + 65 for Basic, 1810 + 190 for HF. This is the rule of PLA (31 / 2800). The 2170 of HF comes from the bending test and serves for forces only. A product that is not known takes the lowest strength on the highest stiffness of all products, on purpose.
- Below the first strain: bon. Above the break strain: refusé. Between: ça dépend. A strain above the first limit alone never gives refusé.
- PETG that is not full has no study: "pas vérifié".

**F. Fuse.** Cases 18 to 21 of `electronique` keep their answers. With no maker name, use 1,800 s at 135 %. A wire that is good only for 600 s is then « ça dépend du fusible »: the ATOF passes and the other model does not. In warm air use row 34.

**G. Pin of the hinge box (`annex.md` section 9, "Hinge box").** ISO 2338 permits m6 and h8. In the hole of 3.113 ± 0.0375 (IT11 of the row "above 3 to 6": 75 µm), an h8 pin of 3 mm gives 0.0755 to 0.1645 and an m6 pin gives 0.0675 to 0.1485. The size of the fit is the hole, 3.113, so the row "above 3 to 6" applies: 0.070 to 0.220. The h8 pin is bon with that class of hole. The m6 pin is "ça dépend": its low end is below 0.070.

## 3.3 Not read. The state stays `unconfirmed`, and the word is "pas vérifié" when the value decides

Bridge and thickness of the laser, width of the cut, slope of the edge, plywood 0.15 %, wood humidity, dowels, saw accuracy, propeller spread 2.7 %, JST PH pin order (no common rule exists, so the person looks at it), XT30, limit switch, NiMH cells, silicone wire outside 1.7 mm, limit 3.0 A of the 5263 and 5264 connectors, IPC-2221C distances, copper in a via, limits of IEC 62368-1, rotor inertia of the STS3215, width of a hand, PLA friction on other surfaces, ABS study (27 and 34 %).

None of these values gives a "bon" in boxes 1 and 2.

---

# 4. DATA AND COMMANDS

- No new command, no new record, no new diagnostic code. The values use `DataValue` and the data sheets of `registry.md` 3 (B2.1) in `Design.Values/Library/<family>/<key>.json`.
- **Never put a mean in `Low`.** In the library, a value from a study with a deviation has `Value` = mean, `Low` and `High` from 3.2 A, state `published`, and `Source` with n and the deviation. Example: `25 % filling, 2 walls, layer 0.2, n 5, deviation 83.79`. `Condition` is `part` (B5.4: `registry.md` 12.1 and this line did not agree).
- One test of the library reads each such source and calculates `Low` again. It refuses `Low` equal to `Value`.
- `Condition` is obligatory for friction ("smooth steel, dry, 30 to 70 N"), a servo ("7.4 V"), a fuse ("65 C") and a print (`full` or `part`).
- Outside its condition, a value is `supposed`.
- Two versions of a servo are two sheets with two keys: `sts3215-7v4`, `sts3215-12v`, `sts3215-c046`.

# 5. WINDOW, PC AND PHONE

- No new screen. The mock-up does not change. Texts go to `Client.App/Texts/fr.json` (P0.277). The word is a field of its own, so the sentence does not hold it. Touch targets 48 on the phone.

| Key | When | Word | Text |
|---|---|---|---|
| `strength.filling.ask` | catch or thin part, filling not known, and the filling decides | ça dépend | « Le remplissage décide. Dis comment tu imprimes. » |
| `strength.filling.low` | typed filling below 25 % | pas vérifié | « Je n'ai pas de mesure pour une pièce remplie à moins de 25 %. » |
| `material.petg.ask` | PETG with no product, and the product decides | ça dépend | « Quelle bobine de PETG ? Deux modèles de la même marque n'ont pas la même force. » |
| `motor.protection.time` | servo above its high limit for more than 2 s | refusé | « Ce moteur coupe sa force après 2 secondes. » |

# 6. THE GO MESSAGE, COMPLETED

The French text is in `order.md` section 3. This sheet keeps no second copy, so the two cannot differ. The text gives these facts:

- MuJoCo 4.2.0 (22 MB), CalculiX 2.24 (47 MB) and KiCad 10.0.9 (974 MB), on the development PC only. They go into `C:\Outils-de-test`. They never go into the app or into the project.
- CalculiX has no published checksum.
- KiCad is installed for the present user only: at S9.15, or in the first hour if time is left (1.6).
- KiCad also writes a start menu group, file associations and settings of his account. It can take up to 10 GB.

The state of the line changes from "Not ready" to "Ready. Waits for his go". The permission is his. No agent downloads before his own message. If a newer version exists on that day, use the pinned version, because he permitted this one.

# 7. STOP RULE OF THIS WORK

- A value that a second reader cannot find again in its source goes back to `unconfirmed`.
- A judge that differs from our result by more than the tolerance: do not change the tolerance. Calculate the closed formula. Then look for the fault in the case, in the judge file and in our code, in this order.
- If two sessions do not find the fault, park the row and write the two numbers in the register.

# 8. LINES TO CHANGE IN THE PLAN

All lines below are applied in this folder since 2026-12-24. The list stays as a proof.
- `order.md` section 3, first line of the table and the French line: section 6 above. Section 11 A, first line: remove it.
- `order.md` section 11 C: B1.0 is read in the standard. B11.2: rows 21, 23, 26, 27 are read; rows 22, 24, 25 stay unconfirmed.
- `order.md`: new row P0.282, first lane (package 1).
- `registry.md` 12.1: "filling not known" becomes stiffness 893, strengths 23.0, 14.8 and 10.6, not 1245, 26.24, 16.9 and 12.2. Its paragraph "Filling not known" keeps its two limits.
- `registry.md` 12.2: the hold, the sure contents and the word are for a full print (0.498 N, 2.7 times, 23 g). With no filling: ça dépend.
- `registry.md` 2: add `FitTable` to `Design.Values`. Section 14.4: add the prefix `JUD-` for the judges, folder `eng/judges/cases/`.
- `annex.md` section 4: the table of 2.4. Section 5: "All cells were read in the standard (IS 919 part 1:1993 = ISO 286-1:1988) and in at least one other table".
- `resistance`: table of low and high values, the results of box 1, B5 (hollow or unknown), cases 3, 5, 6, 8, 9, 10, 14 and 16.
- `pieces-reliees` case 35: 1.7658 N.m stays refusé (above 1.656). Add the limit of 2 A for 2 s and the 6 V row.
- `electronique`: the fuse, JST XH, Pico, RP2040 and AS5600 are read. Add the second row of the servo.
- `circuit-imprime` lines 383, 397 and 526: hot resistance (car version) and pin order of the servo are read. The 3.0 A of the connector is still a search result.
- `vis-montage` lines 91 to 107: rows 21 to 28. An insert always has a maker and a model.
- `sol-chocs-marche` line 338: remove 0.49 for PLA on steel. Use row 17 with its condition.
- `nervures-fabrication` lines 656 and 673: the layer example and the 117 widths are read.
- ADR-0207 item 8: the agent runs MuJoCo after the go, not the owner. Item 1 does not change.

# 9. CHOICES TAKEN [A]

- One folder and one environment variable: easy to remove.
- The judge runs by hand and its numbers are committed: the pipeline and the phone need no program.
- The Windows file on the author's site for CalculiX, with no checksum, in place of a conda-forge file with six more packages.
- KiCad 10 and not 9: newest stable, and it opens our file.
- MuJoCo through its C library, not npm: the npm text says work in progress.
- 95 % of the parts with 95 % confidence for a study: usual in engineering, and it removes the false "bon".
- Box 1 is stated "rempli à fond".
- Unknown PETG takes the widest limits. Below 25 % filling there is no value.
- A fuse with no maker name takes the longest time that was read.

# 10. SOURCES

All opened, unless the line says other. Facts only, no text or drawing copied.
- MuJoCo release: https://github.com/google-deepmind/mujoco/releases/tag/4.2.0 . Header `mujoco.h` 4.2.0. Changes: https://mujoco.readthedocs.io/en/stable/changelog.html . Apache-2.0.
- CalculiX: http://www.dhondt.de/ , https://github.com/Dhondtguido/CalculiX . GPL 2 or later.
- KiCad: https://www.kicad.org/download/windows/ , https://github.com/KiCad/kicad-source-mirror/releases/tag/10.0.9 , https://docs.kicad.org/10.0/en/cli/cli.html . GPL 3 or later.
- Limits: https://law.resource.org/pub/in/bis/S01/is.919.1.1993.pdf ; https://faculty.ksu.edu.sa/sites/default/files/2_-_n7h6_ansi_b4_2_fit.pdf ; https://www.mikipulley.co.jp/en/resources/standards-fitting-tolerances ; https://en.wikipedia.org/wiki/Engineering_fit (one wrong cell); FreeCAD `TaskHoleShaftFit.py`, numbers only; https://en.wikipedia.org/wiki/IT_Grade .
- STS3215: https://core-electronics.com.au/attachments/uploads/sts3215-smart-servo-datasheet-translated.pdf . C046: https://akizukidenshi.com/goodsaffix/ST-3215-C046%20SEPC.pdf . XL330: https://emanual.robotis.com/docs/en/dxl/x/xl330-m288/ .
- PLA Basic, PETG Basic, PETG HF: local files `tds_pla3.pdf`, `tds_pb.pdf`, `tds_petgb.pdf` (maker sheets, not part of the repository). No open licence.
- Filling 25 %: https://www.mdpi.com/1996-1944/18/14/3262 .
- Friction: https://api.crossref.org/works/10.1177/1464420720978997 (summary only); https://tribology.rs/journals/2024/2024-1/9-1546.pdf .
- Printed classes: https://doi.org/10.1155/mdp2/7177386 (summary only); euspen ICE26126.
- Layers: https://wiki.qidi3d.com/en/software/qidi-studio/print-settings/layer-height .
- ISO samples: https://cdn.standards.iteh.ai/samples/78699/a175805085534f98983d6c8aa583a5b0/ISO-7380-1-2022.pdf ; https://cdn.standards.iteh.ai/samples/20001/5b26cece48c448b782c0de1eccb5b16c/ISO-2338-1997.pdf . Tables: https://fasten.it/Norms/Norm/DIN_EN_ISO_10642 .
- Inserts: https://www.3djake.uk/ruthex/threaded-inserts-m4-50-pieces and the pages of M3, M5, M6; https://www.albanycountyfasteners.com/media/64/3d/5a/1764619189/heat-set-insert-specs.pdf .
- Wires: FAA AC 43.13-1B, table 11-9; https://www.law.cornell.edu/cfr/text/33/183.425 ; https://mycableengineering.com/knowledge-base/the-adiabatic-equation .
- Fuses: https://atta.szlcsc.com/upload/public/pdf/source/20241111/91E04417F12BBD778DD48F2D605DED7D.pdf ; FKS: https://assets.rs-online.com/v1699472555/Datasheets/f24505588d0e19707e4a6c8b56c60a45.pdf .
- Electronics: https://pcb.mit.edu/labs/lab_01_KiCAD/eXH.pdf ; https://datasheets.raspberrypi.com/pico/pico-datasheet.pdf ; https://datasheets.raspberrypi.com/rp2040/rp2040-datasheet.pdf ; https://www.sparkfun.com/datasheets/Robotics/TB6612FNG.pdf ; https://www.ti.com/lit/ds/symlink/drv8871-q1.pdf ; AS5600 sheet, copy of Seeed.
- Hand: https://www.access-board.gov/ada/guides/chapter-3-operable-parts/ . Shop: https://sendcutsend.com/guidelines/sheet-cutting .

# 11. WHAT IS STILL WEAK

- CalculiX has no checksum. The first download cannot be proved. The first run (JUD-9) finds a program that calculates wrongly, not a malicious file.
- `OMP_NUM_THREADS` of CalculiX is not confirmed. P0.282 asked `ccx_i4_static.exe` for its version only: it solved no case.
- KiCad writes in the registry of the user. After removal, small rests can stay.
- The label `qfrc_bias` was not seen in a real output file of MuJoCo. The processor of the PC has AVX (P0.282).
- Friction of PLA on PLA: one study, summary only. If the real value is above 0.599, "s'ouvre à la main : bon" is false.
- The bars of the maker sheets are full, dried and annealed. A normal print can be weaker. Box 1 has a large margin (1044 against 2360 MPa), other parts can have less.
- The maker does not say what its ± means. If it is one deviation, the low sides of PLA and PETG are too high.
- The low value 893 MPa supposes a normal spread and comes from one printer.
- The servo sheet is a machine translation on a shop site. A used servo can have other protection settings.
- The class IT9 to IT14 comes from a summary. The printer of the owner is not measured.
- The gap table comes from the edition of 1988. The four other tables agree. The newest edition is sold and was not read.
- The scripts of section 1.3 exist since P0.282. The programs that run a judge do not exist yet.

# CASES
- GENERAL. Names follow registry.md 14.4. JUD- is new (judges). FIT- and DAT- start at 101 here, so they do not clash with the cases of the other sheets. An agent writes them, a second one calculates them again.
- JUD-1. Checksum. The MuJoCo file has 21,825,434 bytes and the pinned SHA-256: accepted. Fault to plant: change the last character of the pin. The script must stop, delete the part file and unpack nothing. The test uses a small file of its own, not the real program.
- JUD-2. Size. A test server of the test itself, on this PC, gives a file with one byte less: refused before the checksum. Fault: check only after the unpack.
- JUD-3. No published checksum. First run: the script prints the value and does not unpack. Second run with the value in judges.json: unpack. Fault: the script writes the value itself and continues.
- JUD-4. ENGINE_JUDGE_TOOLS is empty: check.js prints 'absent' three times and the committed result files keep their old date. Fault: count 'absent' as 'pass'.
- JUD-5. Folder inside a git repository: get.js refuses. Fault: a folder below a folder that holds .git.
- JUD-6. MuJoCo, first run. Point mass 1 kg, free fall, gravity 9.81, step 0.001 s: after 1 s the height is lower by 4.905 m and the speed is 9.81 m/s. Tolerance 1 %. Fault: pin '4.1.0', the judge must stop.
- JUD-7. MuJoCo, effort of a given motion. Arm 200 mm, 99.2 g, with 0.5 kg at its end, level: 1.0783152 N.m, inertia 0.0213260 kg.m2 (case 23 of pieces-reliees). A thin rod gives 0.0213227, so the model needs the real width of the bar. Tolerance 0.1 %. Fault: forget the bias term, the result is 0 for zero acceleration.
- JUD-8. MuJoCo must not judge a held block. Block 0.1 kg, slope 10 degrees, friction 0.3, 10 s: the formula gives 0, a soft model can creep. The case has the mark 'formula only'. Fault: remove the mark. The comparison must open a question and not change our answer.
- JUD-9. CalculiX, first run. The steel bar of case 17 and case 31 of `resistance`: both answers are formulas. Tolerance 1 %. Our own code writes the input. Fault: another element type in the input file.
- JUD-10. CalculiX, exit code 0 with no result. Delete the .dat file after the run: 'not run'. Fault: trust the exit code only.
- JUD-11. CalculiX, exit code 201 (unknown keyword in the input): 'not run', never 'pass'.
- JUD-12. An input file with *SECTION PRINT and *ORIENTATION: the script refuses it before the start.
- JUD-13. KiCad. A board with no fault gives 0. Two crossing tracks give 5 and at least one fault in the JSON file. A path that does not exist gives another code: 'not run'. Fault: treat each code other than 5 as 'no fault'.
- JUD-14. KiCad settings. After a run, the user folder of Windows has no new KiCad settings, because both settings folders are in C:/Outils-de-test/kicad-settings.
- FIT-101. Table of the gap: 3, 6, 8, 10, 12, 16, 25, 60, 63, 100 mm with the values of section 2.3. H11/c11 at 63 mm: 0.140 to 0.520. H7/p6 at 25 mm: -0.035 to -0.001. Exact, no tolerance.
- FIT-102. Edges of the ranges. 10 mm is in '6 to 10', 10.001 mm is in '10 to 18'. H11/c11: 0.080 to 0.260, then 0.095 to 0.315. Also 3, 6, 40, 65, 100 and 250, each with 0.001 more. Fault: a range that does not include its upper size.
- FIT-103. Wrong public cell. Plant -80/-205 for c11, 6 to 10 mm: the maximum gap becomes 0.295 in place of 0.260. The comparison with the standard must fail and name the cell.
- FIT-104. Near parts above 250 mm. Size 257 mm: distance 0.940 mm. Two parts 0.90 mm apart with no function: pas vérifié. Fault: the old constant 0.86, which gives no message.
- FIT-105. Size 300 mm: H11/c11 gives 0.330 to 0.970. H7/g6, H8/f7, H7/h6 and H7/p6 are pas vérifié. Size 500 mm: 1.280 mm. Size 501 mm: distance 1.28, and a function on this size is pas vérifié. Size 0 and -1: refused. Fault: the row 180 to 250 is used for another class at 300 mm.
- FIT-106. Class widths. 117 values IT6 to IT14 up to 500 mm equal the committed table. Fault: two neighbour cells exchanged.
- FIT-107. Pin 3 mm in the hole 3.113 plus or minus 0.0375 of the hinge box: h8 gives 0.0755 to 0.1645, m6 gives 0.0675 to 0.1485. Range 0.070 to 0.220 (row "above 3 to 6", because the hole is 3.113): h8 bon, m6 "ça dépend". Fault: m6 read as minus, +8/+2 becomes -8/-2.
- DAT-101. Servo line. Row 7.4 V: R 2.960 ohm, 0.81374 N.m/A, 1.27536 V.s. At 6 V the line gives 2.0270 A, 1.5274 N.m, 249.60 deg/s. Torque and speed are below the 6 V row of the maker (1.6181 N.m, 252.1 deg/s). Tolerance 0.1 %. Fault: forget the free current.
- DAT-102. Servo at 7.4 V, effort of 3 s: 1.25 N.m bon for the time rule; 1.45 and 1.52 ça dépend; 1.70 refusé. Limits 1.306 and 1.656. The same 1.52 N.m for 1 s: the time rule does not act. Fault: the 80 % rule alone with no spread (1.530) gives a false bon at 1.52.
- DAT-103. Servo with no end. 0.43 N.m at 7.4 V: bon (limit 0.441). 0.45 at 7.4 V: ça dépend. 0.45 at 6 V: refusé (above 0.431). Fault: use the 7.4 V row at 6 V.
- DAT-104. Servo version. A sheet named STS3215 with no version: pas vérifié. C046 at 7.4 V gives 1.41 N.m, not 1.91.
- DAT-105. Low side of a study. Mean 1245.41, deviation 83.79, n 5: Low 893.2. Mean 26.24, deviation 0.77: Low 23.00. Tolerance 0.1 %. Faults: Low = 1245.41 (the mean), and Low = 1161.62 (one deviation). The library test must refuse both.
- DAT-106. Catch of box 1, filling not known, E low 893.24: hold 0.1885 N, 1.03 times the weight 0.1836 N: ça dépend, with the text on the filling. Faults: margin of 1.2 forgotten gives a false bon at 1.03 times; E 1161.62 gives 0.2452 N, 1.34 times, and a false bon. Tolerance 0.5 %.
- DAT-107. Catch of box 1, rempli à fond, E low 2360: hold 0.4981 N, 2.71 times: bon, shown '2,7 fois'. Sure contents 23.60 g, shown 23 g; without the margin 32.07 g, which is the planted error. Zero friction 0.3914 N. Tolerance 0.5 %.
- DAT-108. The word changes at E = 1044 MPa (hold = 1.2 x weight). The hold equals the weight at 870 MPa. Tolerance 2 MPa.
- DAT-109. Made sizes, filling not known: IT11 gives 0.2520 N, 1.37 times: bon. IT14 gives 0.0838 N, 0.46 times: ça dépend. Rempli à fond: 0.6660 and 0.2214 N. Tolerance 0.5 %.
- DAT-110. Opening of the lid. Friction 0.38: 12.41 N, bon. 0.45: 14.70 N, bon. A range up to 0.65 as the high side ends at 26.26 N: ça dépend, and the card names the friction. The limit 22.2 is reached at 0.599. Tolerance 0.5 %.
- DAT-111. Typed filling 15 %: strength and catch pas vérifié with the text of section 5. Typed 25 %: the low side 893 is used. Fault: use 893 for 15 %.
- DAT-112. PETG, full print. Product not known: 1410 to 2845 MPa, strain limit 0.443 %. HF: 0.630 %. Basic: 0.738 %. A strain of 0.68 %: bon for Basic, ça dépend for HF and for an unknown product. A strain of 3.6 %: refusé for HF (break 3.47 %), ça dépend for Basic (4.11 %). Faults: one row 'PETG' with the Basic values gives a false bon; the no-damage limit used as a break limit gives a false refusé.
- DAT-113. PLA block on smooth dry steel starts to slip between 11.31 and 16.70 degrees (0.20 and 0.30). Word, with the margin of 1.2 of `registry.md` 11.3: bon up to 9.46 degrees. So 9 degrees bon; 10 and 11 ça dépend; 17 refusé. PLA on PLA (0.12): bon up to 5.71. On painted steel: pas vérifié, because the condition is different. Fault: the margin forgotten gives a false bon at 11 degrees.
- DAT-114. Fuse ATOF 5 A at 6.75 A (135 %): at most 600 s. Fuse with no maker name: at most 1,800 s. A wire that holds 900 s: bon with ATOF, ça dépend with no maker name, and the app names the fuse. A wire that holds 0.5 s: refusé for both, because the shortest time is 0.75 s.
- DAT-115. Fuse in warm air. 5 A fuse at 65 degrees C with 4.5 A for hours: refusé (limit 4 A). At 20 degrees C the current is permitted. Fault: ignore the temperature.
- DAT-116. Layer at the exact half. Height 0.5 with layers of 0.2: 0.4 or 0.6. Height 2.1: 2.0 or 2.2. The public page shows 0.4 and 2.2, both inside our two values. Fault: always round up.
- DAT-117. Countersunk screw M5, key depth 1.75. A tool that needs 1.8 mm never gets bon. The value has one table, so the word is pas vérifié. Fault: 1.9 of the edition of 2013 gives bon.
- DAT-118. Insert M4 with no model: pas vérifié. RX-M4x8.1: hole 5.6, wall 2.1. Albany: hole 5.3, wall 1.25. Fault: one common row 'insert M4'.
- DAT-119. Wires. 0.5 m of AWG 22 each way at 2 A: 0.05315 ohm, 0.1063 V. Fault: the value for 1000 ft used as 1000 m gives 0.0162 ohm.

# PACKAGES
- 1. P0.282 (new, first lane). The judges: pins, download, check. MuJoCo and CalculiX are installed here, KiCad in S9.15. Files: eng/judges/judges.json, get.js, check.js, eng/judges/cases/ (new), a line in docs/INDEX.md, one ADR that amends ADR-0207 item 8, lock R. Needs: P0.271 and P0.272. The owner gave the go for the three programs (ADR-0289). Proof: JUD-1 to JUD-5 with small test files, then MuJoCo and CalculiX print their pinned version. KiCad holds no other row. If it fails, keep the programs that work. The others use section 1.7.
- 2. B1.0, smaller than planned. Files: Design.Tests/Fits/Cases/ (new). Copy sections 2.2 to 2.4 with source and state. A second agent opens the public copy of the standard and reads 20 cells that he chooses. Needs: P0.272, P0.275. Proof: two agents have equal numbers. A cell that the second agent does not find answers pas vérifié.
- 3. B1.1 and B1.4, addition. B1.1 adds Design.Values/FitTable.cs (needs P0.280). It also makes GetFits and its handler. Proof: FIT-101, 102, 103, 105, 107. FIT-105 and FIT-107 are proved on FitTable and Verdict only, with no query: CheckFits comes at B1.2. B1.4 uses the distance of section 2.4. Proof: FIT-104. If it fails: ranges up to 250 mm, larger sizes pas vérifié.
- 4. B7.0, smaller than planned. The 117 class widths are read in the standard. Copy them to Design.Tests/Making/Cases/. Needs P0.272. Proof: FIT-106.
- 5. B5.0, cases of the catch. Cases 3, 5, 6, 8, 9, 10, 14, 16 of resistance with the low side 893, and the good file of box 1 stated 'rempli à fond'. Files: Design.Tests/Objects/ and Design.Tests/Mechanics/Cases/. Needs: B1.7. Proof: DAT-106 to DAT-110 found by two agents. Keep the old numbers with E 1245 as a pure formula test that gives no word.
- 6. B5.4, material sheet PLA. File: Design.Values/Library/material/. PLA Basic full, and the row 'filling 25 % or more' with 893 and 23.0. The library test calculates Low again from mean, deviation and n. Needs: B2.1. Proof: DAT-105, DAT-111. If it fails: full PLA only.
- 7. B7.1, material sheets PETG Basic and PETG HF, added to the materials of that row. Needs: B5.4. Proof: DAT-112. DAT-116 belongs to B7.3. If it fails: PETG pas vérifié.
- 8. B11.2, fastener sheets. Files: Design.Values/Library/fastener/. Rows 21 to 28 of table 3.1. An insert sheet has a maker and a model. Needs: B11.0, B2.1. Proof: DAT-117, DAT-118. If it fails: screws, nuts and washers; inserts stay pas vérifié.
- 9. S2.6, limits of a motor in time, as plain numbers of the test. Current limit with seconds, effort limit with seconds, two voltage rows, spread of 10 %. Files: Design.Mechanics/Motion/. Needs: S2.5. Proof: DAT-101 to DAT-103. If it fails: a voltage with no row is pas vérifié.
- 10. S3.2, first servo sheets, then S5.7 for the rest. Files: Design.Values/Library/component/sts3215-7v4.json and sts3215-12v.json; S5.7 adds sts3215-c046 and xl330-m288. Reader B reads the 12 V numbers in their original, because this sheet does not give them. Needs: B2.1. Proof: DAT-104. If it fails: sts3215-7v4 only.
- 11. S2.7, judge of motion. Files: eng/mujoco-judge/ (new .NET console program, not in 3DEngine.sln), model files, result files, the comparison test in Design.Tests/Mechanics/. Needs: S2.6, P0.282. Proof: JUD-6 to JUD-8, then the cases of S2.7. No file of the program enters git. If it fails: second calculation by another agent.
- 12. S5.4, fuse and wire. Rows 32 to 35 with the air temperature. Files: Design.Electric/. Needs: S5.3. Proof: DAT-114, DAT-115, DAT-119. If it fails: ATOF only, another fuse is pas vérifié.
- 13. S7.5, surface pairs. Files: Design.Values/Library/surface-pair/. Rows 15 to 18, each with its condition. Needs: B2.1. Proof: DAT-113.
- 14. S8.13, judge of strength. Files: eng/calculix-judge/run.js (new), input files that our own code writes, committed numbers. Needs: S8.6, P0.282. Proof: JUD-9 to JUD-12, then cases 20, 26, 27, 32, 36 and 41 of resistance. If it fails: second calculation with another element.
- 15. S9.15, judge of boards. Files: eng/kicad-judge/run.js (new), committed counts. Needs: S9.14, P0.282. First step: install KiCad, then it prints its pinned version. Proof: JUD-13, JUD-14, then case 22 of circuit-imprime. If it fails: park the row and write that no other program judged the board.
- 16. S7.11 uses the judge of S2.7 with the same version. No new download.