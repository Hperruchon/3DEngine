# The test sheet of the phone

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

**Status: each step ran on the reference phone by 2026-12-21, except the pinch with two fingers of step 6, and steps 18 and 19, which came later** (v0.594, v0.595,
v0.596, v0.606 and v0.621). Written 2026-11-06 by TASK-0227 as the first test of R14e (ADR-0061 items 2 and 9).
Since TASK-0229 each run of the pipeline starts it on the emulator of Android 14 for x86-64, with Vulkan in software,
up to its first frame, and since TASK-0233 it compares the determinism hash of the emulator with the desktop runners.
No touch, no background and no other step of section 3 runs there, and the emulator runs no code of arm64.

## 1 What you need

- The Samsung Galaxy S23 Ultra, with Android 13 or later.
- This computer, with .NET 10 and its workload for Android (the command `dotnet workload list` names `android`).
- A USB cable, and the option USB debugging on the phone (Settings, About phone, Software information: tap Build
  number seven times; then Settings, Developer options, USB debugging). Or a way to copy a file to the phone.

## 2 Build and install

1. In the root folder of the repository, build the program:

   ```bash
   dotnet build Client.Android
   ```

2. The file of the program is `Client.Android/bin/Debug/net10.0-android/org.threedengine.phone-Signed.apk`.
3. With the cable and USB debugging, install it:

   ```bash
   "/c/Program Files (x86)/Android/android-sdk/platform-tools/adb.exe" install -r Client.Android/bin/Debug/net10.0-android/org.threedengine.phone-Signed.apk
   ```

4. With no cable, copy the file to the phone, open it there, and permit the install of an unknown app for that one
   time.
   Since TASK-0228 each run of the pipeline also keeps the APK for 14 days, as the artifact "apk-of-the-phone" of the
   job "Build the APK of the phone"; it is the same program, built on Ubuntu.
5. Keep the log open in a second terminal while you test:

   ```bash
   "/c/Program Files (x86)/Android/android-sdk/platform-tools/adb.exe" logcat -v time DOTNET:V mono-stdout:V SDL:V *:E
   ```

## 3 The steps

The owner, 2026-12-19: a check that a picture decides is the work of the session, not of the owner. With the phone on the
cable, the session reads the screen with `adb exec-out screencap -p`, taps with `adb shell input tap`, and reads the log; an
example is step 15, where 48 dp is 180 pixels at a scale of 3.75. The owner does only what needs a person at the phone.

Write the result of each step in the table of section 4. A step that fails does not stop the test: go to the next step
when you can.

| Step | Do this | Expect this |
|---|---|---|
| 1 | Open the app 3DEngine. Draw a rectangle with one finger, then tap "Annuler". | The start sheet shows two examples and "Ouvrir un fichier", with Rectangle in hand. The rectangle shows its two sizes, and "Annuler" takes it away (row B2.10, TASK-0677). The window is in portrait, with the top bar, the scene, the bar of tools and the five spaces (ADR-0308). The names of the tools follow the language of the phone; this sheet gives them in French. |
| 2 | In Dessiner, tap Boîte, give 10, 10 and 2, and tap Apply. | A box in the scene, and one body in the list of the parts of Fabriquer. |
| 3 | Tap Cylindre, give 2 and 8, and tap Apply. | Two bodies in the list, and a cylinder through the box. |
| 4 | Tap the box in the scene. | Its rows show, and no ring (ADR-0309). In Dessiner, "Plus" has "Renommer" and a line "Creuser avec" with the name of the cylinder. |
| 5 | Tap the line "Creuser avec" in "Plus" of Dessiner. | One body in the list of the parts: the plate with a round hole. |
| 6 | Drag one finger in the scene, and pinch with two fingers. | The camera turns and zooms; the hole shows. |
| 7 | Tap Undo, then Redo. | Undo gives the two boxes again; Redo gives the plate with the hole. |
| 8 | Press Home, wait 10 seconds, and open the app again. | The same plate with the hole. The selection is gone. In the log, the line "the engine draws document N" gives the same number as before the Home key, after the line "in the foreground again" (ADR-0073 item 3) or the line "the window has a surface again" (ADR-0219 item 1, TASK-0528). |
| 9 | Close the app from the list of recent apps, wait 5 seconds, and open the app again. | The same part. A close from the recent apps keeps the part while Android keeps the process (the owner, 2026-12-20, answer 13 A; ADR-0219 item 2). Only a stop of the process, for example `am force-stop`, gives a new document. |
| 10 | With the cable, start the app with the probe: `"/c/Program Files (x86)/Android/android-sdk/platform-tools/adb.exe" shell am start -n org.threedengine.phone/org.threedengine.phone.MainActivity --ez probe true` | In the log, the line "3DEngine: determinism 3a9275e9f3e22cd82145ed5fdd19f41a38c07d7478e63aedf53a5bfb12de963d", the hash of the desktop runners (ADR-0074); since TASK-0258 it holds the export and the import of the bracket of ADR-0083, since TASK-0299 the cone, the sphere and the torus of ADR-0089, since TASK-0335 the turn of a box of ADR-0112, since TASK-0433 the union and the intersection of ADR-0181, since TASK-0496 the two holes of ADR-0198, since TASK-0515 the second bracket on a joint of two mesh frames of ADR-0209, since TASK-0540 the joint as placed and the frames from numbers on boxes of ADR-0228, and since TASK-0543 the two planar joints of ADR-0231. Another hash is a failure of anti-objective 16: copy each line "determinism-line" of the log. |
| 11 | In the settings of the phone, choose the navigation with three buttons (Display, Navigation bar, Buttons). Open the app, tap Boîte, give 10, 10 and 2, tap Apply, and tap Undo. | Undo and Redo are above the bar of the three buttons, and the top bar starts under the status bar. Undo removes the box (finding V118, TASK-0252). Set the navigation back after the step. |
| 12 | Close the app. With the cable, start it with the measure: `"/c/Program Files (x86)/Android/android-sdk/platform-tools/adb.exe" shell am start -n org.threedengine.phone/org.threedengine.phone.MainActivity --ez measure true`. Do not touch the screen for 30 seconds. | After the line "the first frame is drawn", the line "the window is … by … in the units of SDL_GetWindowSize and … by … pixels; the scale of the display is …", and "The scale of the user interface is 3.75, so the window is 384 by 823 units." on the S23 Ultra (R-0059, ADR-0221). Then a box and a cylinder, with the box selected, and the lines "measure 300 frames with edge lines, a box and a cylinder …" and "measure imports an octahedron …". Then an octahedron, and the lines "the mesh of body … went up in … ms", "the search of the edges of body … took … ms", "measure 300 frames with edge lines, the box, the cylinder and the octahedron …" and "measure ends." (R-0061, TASK-0505). Copy each of these lines. |
| 13 | Make a box. Tap the arrow at the upper left, tap "Import STL...", and in the picker press Back. Then pick a file in a second try. | After Back, the same box; after the pick, a new part with the mesh. The log gives "the engine draws document N" with the number of the box after Back (ADR-0219, TASK-0528). |
| 14 | Make a box, press Back three times, press Home, and open the app from the launcher. | Back closes nothing more than what is open, and the app stays (ADR-0308). Then the same box, in the same process. The log gives "the session keeps document N" and "the session takes document N", or no new session when Android moved the task to the background. No line "failed to create window" (ADR-0219, TASK-0528). |
| 15 | Open the app. On the start sheet, measure the height of "Ouvrir un fichier" with a ruler. Make a box as in step 11, press on it for a long time, and tap each tool of the ring and each key of a pad with a finger. | "Ouvrir un fichier" is about 9 mm high (48 dp; 180 pixels at a scale of 3.75). The letters are sharp. Each tap hits the tool or the key that the finger is on (ADR-0221, TASK-0531). |
| 16 | Open a part with a box. Tap the arrow at the upper left, then "Back to the document". Orbit the box, open the menu at the upper right, tap "Vues", and tap "Trois quarts". | The arrow opens the home screen, and "Back to the document" gives the same box. "Trois quarts" gives the view of a new document, with the box framed (ADR-0222, TASK-0532). |
| 17 | Tap the arrow at the upper left, then "Nouvelle pièce". Tap Boîte, give 10, 10 and 2, and tap Apply. Tap the file name at the top, then "Save as...", and save as shelf.3de in the folder Download of the phone. Tap Cylindre, give 2 and 8, tap Apply, tap the file name, then "Save". Press Home, and open the app again. Tap the arrow, tap "Nouvelle pièce", tap the arrow again, tap "Ouvrir un fichier", and choose Download/shelf.3de. | After "Save as..." the top bar shows shelf.3de, and the file menu holds "Save". After "Save" the line "Saved shelf.3de". After the open, the box and the cylinder (ADR-0205, R-0056, TASK-0508). In the log, the lines "shelf.3de holds the document already at the pause of the activity", "shelf.3de holds the document already in the background" and "the project shelf.3de is open". |
| 18 | Tap the arrow at the upper left, then "Nouvelle pièce". Make a box. End the app with `adb shell am force-stop org.threedengine.phone`. Open the app again. Tap the row under "Travail pas enregistré". Then tap the file name, "Save as...", and save as kept.3de. Make a cylinder. On the PC, replace the bytes of kept.3de in the folder Download (`adb push` of another project). Press Home, and open the app again. | The start sheet offers the box with its time, and the box opens. After the return, a notice says that kept.3de changed in another place, and the top bar shows "not saved". The file has the bytes of the PC (ADR-0205 items 3 and 4, TASK-0665). |
| 19 | On the PC, ask the agent for the three projects of `Design.Tests/Assembly/LidCase.cs`, and save them as lid-good.3de, lid-rubs.3de and lid-no-function.3de. Copy them with `adb push` to the folder Download. Hold the phone upright. Open each one, tap Vérifier, tap the three counts and then the line that opens. | The counts are "2 bon, 2 pas vérifié", then "1 bon, 1 refusé, 2 pas vérifié", then "3 pas vérifié": the two walls have no limit (ADR-0307). The first card says that the gap is 0,33 mm. The second says "Refusé. Trop serré de 0,04 mm". The third asks if the two parts rest on each other. No card covers the counts, and each text is easy to read (ADR-0306, TASK-0670). |
| 20 | Open a part with two bodies. Tap each of the five spaces. In Dessiner, tap "Plus". Press Back. Tap "Fabriquer", close the list, and press Back two times. | Each space has its bar with at most five places, and no name is cut. The first Back closes "Plus". In Fabriquer, Back goes to Dessiner, and the next Back does not lose the part (ADR-0308, TASK-0672). |
| 21 | Open a part with two bodies. Press on one for a long time, slide to a tool, and release. Tap the body two times fast, then two times again. In Fabriquer, tap the eye of a line, then "Tout montrer". | The ring opens under the finger, and the release starts the tool. Two taps show one body alone, and two more show both. A hidden body leaves "1 pièce cachée" (ADR-0309, TASK-0673). |

## 4 Results

| Step | Result (pass, fail, or what you saw) | Lines of the log that start with "3DEngine:" |
|---|---|---|
| 1 | | |
| 2 | | |
| 3 | | |
| 4 | | |
| 5 | | |
| 6 | | |
| 7 | | |
| 8 | | |
| 9 | | |
| 10 | | |
| 11 | | |
| 12 | | |
| 13 | | |
| 14 | | |
| 15 | | |
| 16 | | |
| 17 | Pass, 2026-12-21, by adb (rule of the owner of 2026-12-19), with shelf2.3de. The top bar showed shelf2.3de, the line "Saved shelf2.3de", the open gave the saved document. | "the document is written to shelf2.3de at the pause of the activity", "the document is written to shelf2.3de in the background", "the project shelf2.3de is open, document 2" |
| 18 | | |
| 19 | Not tried on the phone ("Pas essayé sur le téléphone"), 2026-12-25: no phone was on the cable. | |
| 20 | Not tried on the phone, 2026-12-25. | |

## 5 Known limits of this test

- The screen stays in portrait, until a slice of the pre-rotation (ADR-0073 item 4).
- With a sketch in hand the bar has Extruder, Contrainte, Rectangle, Terminé and Plus. « Percer » and « Point » are in « Plus ». An open pad hides the bar.
- The rows of a selected body and a sheet still show the older parts of the window, in English, until rows B2.11 and B2.15.
- The keyboard of the screen can show at the start, because the window starts the text input of SDL.
