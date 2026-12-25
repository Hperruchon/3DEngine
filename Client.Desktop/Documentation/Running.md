# Running 3DEngine Desktop

## Purpose
This guide covers the native desktop host located in the `Client.Desktop` project.

## Requirements
- .NET SDK 10.0.300 or higher, as pinned by the root `global.json`
- A Vulkan-capable machine and drivers
- Native SDL runtime assets restored through NuGet packages during build
- The Vulkan SDK, if you want the validation layer. Without it the host runs with no validation.

## Build
```powershell
dotnet build .\Client.Desktop\Client.Desktop.csproj
```

## Build The Full Solution
```powershell
dotnet build .\3DEngine.sln
```

## Run
```powershell
dotnet run --project .\Client.Desktop\Client.Desktop.csproj
```

To serve the surface on another port, give `--port` or the variable `Desktop__Port`. The value 0
takes a free port. The variable `PORT` has no effect.

```powershell
dotnet run --project .\Client.Desktop\Client.Desktop.csproj -- --port 5181
```

## Start With A Double Click
On a PC of Windows x64, this command makes the folder `artifacts/3DEngine`:

```powershell
node eng/windows-folder/make-windows-folder.js
```

The folder holds the shortcut `3DEngine` and the folder `app`. Double-click the shortcut. No console opens, and the PC needs no
.NET. You can copy the whole folder to each place. Do not send it in a zip file: the shortcut can then lose its read-only mark,
and a later copy can start the program of the first folder. Give another folder as the argument to make it there. The command
downloads nothing.

To replace the folder, close the desktop first, then run the command again. The command stops when the folder
holds a file that it did not make, so it does not remove a file of yours.

With no console, a failed start shows its reason in a message box of the system. A script that reads the error output gets the
same text and no box. A `.3de` file opens with "Open project...", or with `--file` and the program `app/Client.Desktop.exe`.

## The Language
The window takes the language of the system. It has French and English, and French for each other language (ADR-0800). Until the new window is
complete, most of its texts are still in English. Give the setting `Desktop:Language` to choose for one run:

```powershell
dotnet run --project .\Client.Desktop\Client.Desktop.csproj -- --Desktop:Language=en
```

## The Document File
Give `--file` to open a document file, or to make it when it does not exist (ADR-0030):

```powershell
dotnet run --project .\Client.Desktop\Client.Desktop.csproj -- --file C:\Users\me\Documents\3DEngine\plate.3de
```

With no `--file`, the desktop writes into the folder of unsaved documents,
`<local application data>/3DEngine/unsaved`, from its first command. The setting
`Desktop:UnsavedFolder` changes that folder. Each applied command is in the file before its result.

The top bar shows the name of the file and its folder, or "unsaved". From the window, with no
terminal (ADR-0102):

- "Open project..." opens the dialog of the system for a `.3de` file in each folder. The desktop
  checks the file, then opens it in a new session on the same port. A file that does not open gives
  its code, and the window stays.
- "Save as..." opens the save dialog of the system. Choose the folder and the name; the file of the
  project moves there and takes each later command. A file that exists is not replaced.
- "Export STL..." writes the bodies into an STL file that you choose. The file of the project does
  not change.
- "Import STL..." makes a new part with the mesh of an STL file.
- The home screen shows the last eight projects that this desktop opened or saved, in each folder.
  The list is `recent-projects.txt` beside the folder of unsaved documents; the setting
  `Desktop:RecentFile` changes it.
- Before an open, a new part or an import, a part with no file and with a command asks: "Save
  as...", "Discard" (its file stays in the folder of unsaved documents) or "Cancel".

An agent reads the document with `GET /document`. Only the person opens and saves the document: `POST /document/save` and
`POST /document/open` give `E-API-PERSON-ONLY` (ADR-0223).

The commands of an agent go to the fork of the agent, not to the document of the person (ADR-0223). `POST /commands`
applies a command to the fork and opens the fork at the first command, and `POST /queries` reads the fork while it is
open. The top bar says "AGENT IS WORKING · n commands". The agent asks for a review with `POST /fork/review`, and the
person accepts or rejects the whole change in one step. The guide `docs/guides/agent-loop.md` gives the routes.

For one run in which an agent changes the document directly, start with `--Desktop:AgentDirect=true`. The top bar then
says "AGENT CHANGES DIRECTLY", and an agent can also save and open with `POST /document/save {"name": "plate"}` and
`POST /document/open {"name": "plate"}` in the document folder, `<documents>/3DEngine` (the setting
`Desktop:DocumentFolder`).

Undo reverses the last command that changed the document, and Redo applies it again (ADR-0031). The
document has one history, so an undo can reverse a command of an agent. A new command after an undo
clears the redo list. The history is in the file, so an undo works after an open. In a run with
`--Desktop:AgentDirect=true` an agent sends `POST /commands {"name": "Undo"}` and `{"name": "Redo"}`; the fork of an
agent refuses them. When nothing is left to undo or to redo,
the panel shows the code. The keys are Ctrl+Z, and Ctrl+Y or Ctrl+Shift+Z; on a touch screen, a tap of
three fingers undoes and a tap of four fingers redoes (ADR-0032).

New box opens the pad with the sizes x, y and z, and Move opens it with the offsets dx, dy and dz of
the selected body (ADR-0032). Each value is in millimetres. Tap a field, then tap the buttons or type:
for example `2*pi` or `sqrt(2)*10`. Tab goes to the next field, Enter applies, Escape cancels. While
the pad is open it takes each key. After a move, the moved body is selected.

## What To Expect
- The line `3DEngine serves the document at http://127.0.0.1:5180`. An agent sends commands and
  queries to that address, on the document that the window holds (ADR-0019, TASK-0054). The surface
  stops when the window closes.
- A window of 1280 by 720 pixels, with a dark blue ground.
- The console gives the Vulkan instance version, the validation layer, each instance extension, and
  the name of the sample scene.
- A validation message appears in the console as `[WARN]` or `[ERROR]`. A correct run gives none.

## Sketches
The desktop draws each live sketch over the scene, in yellow (ADR-0033). "Sketch" on the ring starts a sketch on an origin
plane or on a face, with lines, arcs, circles and constraints. An agent also builds a sketch
with `POST /commands`, for example `{"name": "CreateSketch", "parameters": {"datumId":
"00000000-0000-0000-0000-000000000001"}}`, then `AddSketchPoint`, `AddSketchLine` and `AddSketchConstraint`, and
reads it with `POST /queries {"name": "GetSketch"}`, which gives the residual of each constraint.

## Useful Notes
- The Vulkan code lives in `Client.Vulkan`. See ADR-0017.
- If Vulkan initialization fails, check GPU driver support and the presence of the Vulkan runtime on the machine.
- The desktop stops with exit code 1 for an address that is not loopback, 2 for a
  port that is not a number from 0 to 65535, 3 when the native geometry library does not load, 4
  when another process holds the port, 5 when the start fails for another reason, for example a
  port that the system refuses, 6 when the document file does not open, and 7 when the
  window or its renderer fails.
- When the window closes, the surface waits at most 2 seconds for an open request.
- Ctrl+C in the console stops the surface and closes the window.
