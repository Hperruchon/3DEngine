using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Determinism;
using Design.Core.Assets;
using Design.Core.Persistence;
using Design.Geometry.Manifold;
using SDL;
using Client.App;
using Client.Vulkan;
using static SDL.SDL3;

namespace Client.Android;

// Phase R14e2 (ADR-0061 items 4 and 9, ADR-0072, TASK-0226): the host of the phone. It composes a session of its own on
// the native backend, with no surface and no file, and draws it with the application in one window, as the desktop
// draws one session. The person sends each command through the CommandBus of this process.
// Phase R14e3 (ADR-0073 item 3, TASK-0227): the session stays through the background. Each time in the foreground has
// its own engine, with its device and its surface, because Android destroys the surface in the background. The picker,
// the pre-rotation and the test of the owner come later; no device ran this program before the test of the owner.
internal static class PhoneHost
{
    // ADR-0079 item 4 (TASK-0255): turn is the turn of the create of the activity of this session (SessionTurns); 0 for a
    // session that takes no turn.
    // Phase R35 (TASK-0505): true until the measure run of PhoneMeasure starts, in the first part document after the start.
    private static bool _measurePending;

    // ADR-0219 item 2 (phase R46, TASK-0528): the document that a session left at the destroy of its activity, for the next
    // session of this process; null when no session left one. The count gives each document of the process its number, which
    // the log of each engine names, so that the test of the emulator sees the same document after a return.
    private static KeptDocument? s_kept;

    // ADR-0205 item 11 (phase R34, TASK-0508): the document that the pause of the activity writes to its origin, or null. The
    // lock holds the write and each change of the document, so the pause never writes a document that a session disposes.
    private static readonly Lock s_pauseLock = new();
    private static (LocalSessionHost Host, PhoneFiles Files)? s_paused;
    private static int s_documents;

    private sealed record KeptDocument(LocalSessionHost Host, PhoneFiles Files, AssetStore Assets, int Number);

    // ADR-0219 item 4 (phase R46, TASK-0528): true until the first engine of the session opens the picker for the test.
    private static bool _pickerPending;

    // Phase R35 (TASK-0505): measure runs the measure of PhoneMeasure in the first part document of this session.
    // ADR-0219 item 4 (TASK-0528): picker opens the picker of "Import STL..." after the first frame of the session.
    public static void Run(bool probe = false, int turn = 0, bool measure = false, bool picker = false)
    {
        try
        {
            // ADR-0204 item 6 (TASK-0507, finding E39): the one choice of the backend of each host.
            if (BackendChoice.Native.Choose(out var reason) is not { } create)
            {
                Console.Error.WriteLine($"3DEngine: {reason}");
                return;
            }

            // Phase R14f2 (TASK-0229): the smoke test of the emulator reads this line and the line of the first frame.
            Console.Error.WriteLine($"3DEngine: the session of the phone starts, with Manifold {ManifoldGeometryBackend.NativeVersion}.");
            // Phase R14f3 (ADR-0074, TASK-0233): the probe of anti-objective 16, on its own backend and its own Document. The
            // smoke test of the emulator reads these lines, and the pipeline compares the hash with the desktop runners.
            if (probe)
            {
                using var backend = new ManifoldGeometryBackend();
                var (hash, lines, _) = CrossPlatformProbe.Run(backend).GetAwaiter().GetResult();
                Console.Error.WriteLine($"3DEngine: determinism {hash}");
                foreach (var line in lines)
                    Console.Error.WriteLine($"3DEngine: determinism-line {line}");
            }

            // ADR-0079 item 4 (P0.103, TASK-0255): a session of a destroyed activity ends before its window, and a session
            // waits until the window of an earlier session is gone. Run 42308415060: the activity was destroyed during the
            // probe, the new session made its window, and this session then could not make one.
            if (Stale(turn))
                return;
            using var held = SessionTurns.Phone.HoldWindow(TimeSpan.FromSeconds(10))
                ?? throw new TimeoutException("The window of an earlier session of this process stayed for 10 seconds.");
            if (Stale(turn))
                return;
            // ADR-0219 item 3 (TASK-0528, findings D6 and D7 of the codebase review of 2026-12-06): the hint and the flags of
            // the test come after the earlier session gave up the window, because its SDL_Quit removes each hint of SDL and it
            // reads the flags until its end.
            BlockOnPause();
            _measurePending = measure;
            _pickerPending = picker;
            // Finding V112 (TASK-0250): the session destroys its window at its end, so a later session of this process, after a
            // new start of the activity (ADR-0079), makes its own; SDL on Android permits one window.
            var window = new Window("3DEngine", 1080, 2316);
            // ADR-0219 item 2 (phase R46, TASK-0528): the document of an earlier session of this process, which its destroyed
            // activity left, goes on in this session; the earlier session stored it before it gave up the window. Else ADR-0083
            // D1 and D6 (TASK-0260): the store of the phone, in the folder of the application, and the files of the run: the
            // home screen at the start, and a new part as a new session in the same window. Finding D1 of the codebase review
            // of 2026-12-06: the session takes the document only after its window exists, so a window that fails leaves the
            // document for the next session (run 47711192286).
            var document = Interlocked.Exchange(ref s_kept, null);
            if (document is not null)
                Console.Error.WriteLine($"3DEngine: the session takes document {document.Number} of the earlier session.");
            var assets = document?.Assets ?? new AssetStore(AssetStore.Default);
            // ADR-0205 item 1 (phase R34, TASK-0508): the project files of the phone, with a private folder of working files that
            // starts empty (item 4) when no kept document holds one. SDL reads and writes a content address of the picker; the
            // check opens a working file in a scratch session on its own backend (ADR-0030 item 5).
            var files = document?.Files ?? NewFiles(create, assets);
            LocalSessionHost? host = null;
            var number = 0;
            var keep = false;

            // ADR-0205 item 1: the session of an accepted open holds its working file; a new part journals in the unsaved folder.
            // An open that fails after its check gives a new part, with a line in the log.
            LocalSessionHost NewHost(PhoneFiles.OpenRequest? open)
            {
                files.Start(open?.Origin);
                try
                {
                    var made = new LocalSessionHost(create(), assets, create, open?.Path, files.UnsavedFolder, () => files.OriginName);
                    // ADR-0605 item 6 (row B2.2, TASK-1206): the results of this document from an earlier run of the program.
                    files.KeepResults(made.Session);
                    return made;
                }
                catch (IOException ex) when (open is not null)
                {
                    Console.Error.WriteLine($"3DEngine: the project {StlOpening.FileName(open.Origin)} did not open: {ex.Message}");
                    files.Drop(open.Path);
                    return NewHost(null);
                }
            }

            try
            {
                // Finding E176 of the codebase review of 2026-11-07 (b) (TASK-0272): the host comes after the checks of the
                // turn and the window, so each way out of Run disposes it; until TASK-0272 a stale session and a timeout of the
                // window left its session and its native backend. ADR-0219 item 2 (TASK-0528): an end at the destroy of the
                // activity keeps it.
                host = document?.Host ?? NewHost(null);
                number = document?.Number ?? Interlocked.Increment(ref s_documents);
                Pausable(host, files);
                while (true)
                {
                    // Finding E172 of the codebase review of 2026-11-07 (b) (TASK-0269): the turn at each pass, so a session
                    // whose activity was destroyed does not make an engine in the window of the new one.
                    if (turn != 0 && !SessionTurns.Phone.IsLast(turn))
                    {
                        Console.Error.WriteLine("3DEngine: the activity of this session was destroyed, so the session ends.");
                        keep = true;
                        break;
                    }

                    var step = Foreground(window, host, files, assets, number, turn);
                    if (step is Session.NewPart or Session.NewPartAfterLostSurface)
                    {
                        // ADR-0205 item 3: the document goes to its origin before its session ends; its working file stays
                        // when the write fails, until the next start of the program.
                        var (written, working) = (WriteOrigin(host, files, "before the change of document"), host.Session.FilePath);
                        var hadOrigin = files.Origin is not null;
                        Pausable(null, files);
                        host.Dispose();
                        if (hadOrigin && written)
                            files.Drop(working);
                        var open = files.TakeOpen();
                        host = NewHost(open);
                        Pausable(host, files);
                        number = Interlocked.Increment(ref s_documents);
                        Console.Error.WriteLine(open is null
                            ? $"3DEngine: a new part document, document {number}."
                            : $"3DEngine: the project {StlOpening.FileName(open.Origin)} is open, document {number}.");
                        // E184 (TASK-0281): after a lost surface the next engine waits. ADR-0219 item 1: for a surface.
                        if (step == Session.NewPartAfterLostSurface && !WaitForEngine(turn, window, background: false))
                        {
                            keep = true;
                            break;
                        }

                        continue;
                    }

                    // ADR-0205 item 3 (Q2 A): Android can end a program in the background with no notice, so the document goes
                    // to its origin at the background and at the end.
                    WriteOrigin(host, files, step == Session.Quit ? "at the end" : "in the background");
                    // ADR-0219 item 2: each end of the session at this point comes from the destroy of its activity.
                    if (step == Session.Quit || !WaitForEngine(turn, window, background: step == Session.Background))
                    {
                        keep = true;
                        break;
                    }

                    Console.Error.WriteLine("3DEngine: the program is in the foreground again, with the same document.");
                }
            }
            finally
            {
                if (keep && host is not null)
                {
                    Volatile.Write(ref s_kept, new KeptDocument(host, files, assets, number));
                    Console.Error.WriteLine($"3DEngine: the session keeps document {number} for the next start of the activity.");
                }
                else
                {
                    // ADR-0205 item 11: a kept host stays alive, so only a disposed host leaves the pause.
                    Pausable(null, files);
                    host?.Dispose();
                }

                // ADR-0219 item 3 (TASK-0528): SDL marks its events as destroyed at the destroy of the activity, and only a new
                // start of its events clears the mark (Android_InitEvents). Without SDL_Quit each later window of this process
                // failed with "Android activity has been destroyed" (B2 of the review of the phone, R-0088). The quit comes
                // after the window and before the next session gets the window.
                window.Dispose();
                SDL_Quit();
            }
        }
        catch (Exception ex)
        {
            // The log of Android receives the standard error of the program. Each line of the exception has the prefix, so
            // that the smoke test of the emulator gives the stack as public annotations (TASK-0229: the third run of the
            // job ended with PlatformNotSupportedException and showed no stack).
            Console.Error.WriteLine($"3DEngine: the session of the phone ended: {ex.GetType().Name}: {ex.Message}");
            foreach (var line in ex.ToString().Split('\n'))
                Console.Error.WriteLine($"3DEngine: | {line.TrimEnd()}");
        }
    }

    // ADR-0205 items 1 and 4 (phase R34, TASK-0508): the project files of a session that takes no kept document. Their private
    // folder starts empty, because no list names its files and no kept session holds one.
    private static PhoneFiles NewFiles(Func<Design.Contracts.Geometry.IGeometryBackend> create, AssetStore assets)
    {
        var files = new PhoneFiles(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "3DEngine", "projects"),
            (path, maximum) =>
            {
                var (content, error, over) = Window.LoadFile(path, maximum);
                return (content, over ? $"The file has more than {maximum} bytes." : error);
            },
            Window.WriteFile,
            async (path, ct) =>
            {
                var backend = create();
                try
                {
                    return await DocumentFile.Check(path, backend, hold: true, ct, assets).ConfigureAwait(false);
                }
                finally
                {
                    (backend as IDisposable)?.Dispose();
                }
            });
        files.Clear();
        return files;
    }

    // ADR-0205 item 11: the document that the next pause writes, or none.
    private static void Pausable(LocalSessionHost? host, PhoneFiles files)
    {
        lock (s_pauseLock)
            s_paused = host is null ? null : (host, files);
    }

    // ADR-0205 item 11: SDL blocks the thread of the session while the activity is paused (BlockOnPause), so the loop sees the
    // background only at the return. The pause of the activity writes the document to its origin before SDL pauses, on the
    // thread of the activity; the session serializes the read of the journal with each commit.
    public static void WriteAtPause()
    {
        lock (s_pauseLock)
        {
            if (s_paused is { } paused)
                WriteOrigin(paused.Host, paused.Files, "at the pause of the activity");
        }
    }

    // ADR-0205 items 2 and 3 (phase R34, TASK-0508): writes the working file of the session to its origin, with a line in the log.
    // True when the write is complete or the document has no origin.
    private static bool WriteOrigin(LocalSessionHost host, PhoneFiles files, string when)
    {
        if (files.OriginName is not { } name)
            return true;
        var error = files.Save(host.Session);
        Console.Error.WriteLine(error is null
            ? $"3DEngine: the document is written to {name} {when}."
            : $"3DEngine: the document could not be written to {name} {when}: {error.Code}: {error.Message}");
        return error is null;
    }

    // True, with a line for the smoke test, when a later create of the activity took a turn after this session.
    private static bool Stale(int turn)
    {
        if (turn == 0 || SessionTurns.Phone.IsLast(turn))
            return false;
        Console.Error.WriteLine("3DEngine: the activity of this session was destroyed, so the session ends before its window.");
        return true;
    }

    // Finding V101 of the codebase review of 2026-11-06 (c) (TASK-0232), Q1 B: SDL blocks the thread of the program in its
    // event loop while the program is paused, so the loop sees WILL_ENTER_BACKGROUND only at the return, and the engine
    // ends then, just before the new one starts (ADR-0073 item 3). The hint holds that order, so that it does not rest on
    // a default of SDL. The hint comes before the first window. Finding V110 of the codebase review of 2026-11-06 (d)
    // (TASK-0243): this order comes from the code of SDL, which is not in this repository; no run shows it yet, and step 8
    // of the test sheet of the phone shows it.
    // ADR-0079 item 1 (TASK-0247): a later create of the activity in this process goes on. With the default of SDL, a new
    // start of the activity ends the process (the strings "activity finished" and exit of SDLActivity, run 42289169473).
    public static unsafe void AllowNewStart()
    {
        fixed (byte* name = SDL_HINT_ANDROID_ALLOW_RECREATE_ACTIVITY)
        fixed (byte* on = "1"u8)
        {
            var set = SDL_SetHint(name, on);
            Console.Error.WriteLine($"3DEngine: a new start of the activity {(set ? "goes on" : "ends the process; the hint was refused")}.");
        }
    }

    private static unsafe void BlockOnPause()
    {
        fixed (byte* name = SDL_HINT_ANDROID_BLOCK_ON_PAUSE)
        fixed (byte* on = "1"u8)
        {
            _ = SDL_SetHint(name, on);
        }
    }

    // How one time in the foreground ends (ADR-0083, TASK-0260): a quit, the background, or a new part document.
    private enum Session
    {
        Quit,
        Background,
        NewPart,

        // ADR-0219 item 1 (TASK-0528): a lost surface with no background event; the wait does not start in the background.
        LostSurface,

        // E184 (TASK-0281): a new part whose host comes now and whose engine waits for a surface (ADR-0219 item 1).
        NewPartAfterLostSurface,
    }

    // E184 (TASK-0281): the session after a lost surface, in the start of an engine or in a frame.
    private static Session AfterLostSurface(PhoneFiles files)
    {
        var after = PhoneLifecycle.AfterLostSurface(files.TakeRequestedNew());
        return !after.NewPart ? Session.LostSurface : after.Wait ? Session.NewPartAfterLostSurface : Session.NewPart;
    }

    // The loop of one time in the foreground. number is the number of the document of the host (ADR-0219 item 2), and turn is
    // the turn of the activity of the session.
    private static unsafe Session Foreground(Window window, LocalSessionHost host, PhoneFiles files, AssetStore assets, int number, int turn)
    {
        // ADR-0221 item 1 (phase R47, TASK-0531): the units of the user interface are the points of Android, so a control of
        // 48 units is 48 dp at each scale of the display. The engine reads the scale when it makes its interface.
        window.UiScale = UiScaleOf(window);
        using var engine = new SessionScreen(window, host, document: files, assets: assets,
            device: new DeviceSettings(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "3DEngine", DeviceSettings.FileName)));
        PhoneMeasure? measureRun = null;
        // The audit of Codex of the phone host at d5209a2 (TASK-0286): the surface can be lost while the new engine makes
        // its device, when the activity goes into the background again at once. Until TASK-0286 only a frame had the guard
        // of V124, so the exception ended the session, and the document of the phone, which has no file, was lost.
        try
        {
            engine.Initialize();
        }
        catch (Exception ex) when (PhoneLifecycle.IsSurfaceLost(ex))
        {
            Console.Error.WriteLine("3DEngine: the surface of the window is lost while the engine starts, so the engine ends as in the background.");
            return AfterLostSurface(files);
        }

        engine.LoadScene(SessionScene.Create());
        window.Show();

        // Finding V7 of the codebase review of 2026-09-30, part 5 (R-0030, TASK-0319): the time step comes from the monotonic
        // clock; until TASK-0319 a change of the clock of the system gave a wrong or negative step.
        long lastFrame = System.Diagnostics.Stopwatch.GetTimestamp();
        var first = true;
        while (true)
        {
            // A frame draws nothing while the window has no area, as on the desktop (finding V23).
            if (window.HasNoArea)
                Window.WaitForEvent(100);

            SDL_Event sdlEvent;
            while (SDL_PollEvent(&sdlEvent))
            {
                switch (PhoneLifecycle.Of(sdlEvent.Type))
                {
                    case PhoneStep.Quit:
                        return Session.Quit;
                    case PhoneStep.Background:
                        Console.Error.WriteLine("3DEngine: the program goes into the background; the document stays.");
                        return Session.Background;
                }

                engine.HandleEvent(sdlEvent);
            }

            // ADR-0219 item 3 (TASK-0528): a newer activity holds SDL from its create, and the callbacks of this activity leave
            // SDL then (MainActivity). So the engine of a stale session ends at its next frame, and the session gives up the
            // window; until run 47712828799 it drew on until its surface was lost, and SDL then paused it with no resume.
            if (turn != 0 && !SessionTurns.Phone.IsLast(turn))
            {
                Console.Error.WriteLine("3DEngine: a newer activity was created, so the engine of this session ends.");
                return Session.Quit;
            }

            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            engine.Update(System.Diagnostics.Stopwatch.GetElapsedTime(lastFrame, now));
            long renderStart = System.Diagnostics.Stopwatch.GetTimestamp();
            // Finding V124 of the codebase review of 2026-11-07 (TASK-0265): Android destroyed the activity after the first
            // frame (run 42323457861), and the surface was lost before the next event of SDL reached this loop; the session
            // ended with the exception. A lost surface now ends the engine as the background does, and the wait for the
            // foreground ends the session quietly when a later create of the activity took a turn (ADR-0079 item 4).
            try
            {
                engine.Render();
            }
            catch (Exception ex) when (PhoneLifecycle.IsSurfaceLost(ex))
            {
                Console.Error.WriteLine("3DEngine: the surface of the window is lost, so the engine ends as in the background.");
                // Finding E175 of the codebase review of 2026-11-07 (b) (TASK-0272): the frame that took a chosen STL queued
                // its new part before the present, so a lost surface in that frame keeps the request; until TASK-0272 the old
                // session took the import at its return, and the request then replaced it with an empty part.
                // E184 (TASK-0281): the engine waits for the foreground in each case (PhoneLifecycle.AfterLostSurface).
                return AfterLostSurface(files);
            }

            var renderTime = System.Diagnostics.Stopwatch.GetElapsedTime(renderStart);
            var interval = System.Diagnostics.Stopwatch.GetElapsedTime(lastFrame, now);
            lastFrame = now;
            if (files.TakeRequestedNew())
                return Session.NewPart;
            // Finding V106 of the codebase review of 2026-11-06 (d) (TASK-0243): the line comes after the first frame that the
            // presenter submitted, not after the first call, which draws nothing while the surface has no area.
            if (first && engine.Drew)
            {
                Console.Error.WriteLine("3DEngine: the first frame is drawn.");
                // Phase R35 (TASK-0505, R-0059): the size that the window gives, at each time in the foreground.
                Console.Error.WriteLine(WindowLine(window));
                // ADR-0219 item 2 (TASK-0528): the test of the emulator reads the number after each return.
                Console.Error.WriteLine($"3DEngine: the engine draws document {number}.");
                first = false;
                if (_pickerPending)
                {
                    _pickerPending = false;
                    engine.OpenStlPicker();
                    Console.Error.WriteLine("3DEngine: the picker of Android opens for the test.");
                }
            }
            else if (!first)
            {
                if (_measurePending && !engine.HomeShown)
                {
                    _measurePending = false;
                    measureRun = Measure(engine, host, assets);
                }

                measureRun?.AfterFrame(renderTime.TotalMilliseconds, interval.TotalMilliseconds);
            }
        }
    }

    // Phase R35 (TASK-0505, R-0059): the line of the size of the window, in its units and in pixels, and the scale of the
    // display, which tell if SDL_GetWindowSize gives pixels or points on this phone.
    // ADR-0221 item 1 (TASK-0531): the line also gives the scale of the user interface and the size in its units.
    private static unsafe string WindowLine(Window window)
    {
        int width, height;
        var handle = SDL_GetWindowFromID(window.Id);
        _ = SDL_GetWindowSize(handle, &width, &height);
        var pixels = window.PixelExtent;
        var units = window.Extent;
        return PhoneMeasure.WindowLine(width, height, (int)pixels.width, (int)pixels.height,
            SDL_GetWindowDisplayScale(handle), SDL_GetWindowPixelDensity(handle))
            + string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $" The scale of the user interface is {window.UiScale:0.###}, so the window is {units.width} by {units.height} units.");
    }

    // ADR-0221 item 1: the scale of the user interface of this window (PhoneMeasure.UiScale).
    private static unsafe float UiScaleOf(Window window)
    {
        int width, height;
        var handle = SDL_GetWindowFromID(window.Id);
        _ = SDL_GetWindowSize(handle, &width, &height);
        var pixels = window.PixelExtent;
        return PhoneMeasure.UiScale(width, height, (int)pixels.width, (int)pixels.height, SDL_GetWindowDisplayScale(handle));
    }

    // Phase R35 (TASK-0505, R-0061): the measure run on the session of this time in the foreground. The box and the cylinder
    // are the bodies of steps 2 and 3 of the test sheet of the phone; the octahedron goes through the import of a chosen STL
    // file (ADR-0083 D1), so its mesh finds its edges on the thread pool (TASK-0345).
    private static PhoneMeasure Measure(SessionScreen engine, LocalSessionHost host, AssetStore assets)
        => new(
            async () =>
            {
                var box = await host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 2 }).ConfigureAwait(false);
                var cylinder = await host.Session.Apply(new CreateCylinderCommand { Radius = 2, Height = 8 }).ConfigureAwait(false);
                return box.Status == CommandStatus.Applied && cylinder.Status == CommandStatus.Applied && box.Outputs.TryGet<Guid>("bodyId", out var id)
                    ? id
                    : null;
            },
            engine.Select,
            async () =>
            {
                var (import, fault) = await StlOpening.Prepare(PhoneMeasure.LargeMeshName, PhoneMeasure.Octahedron(PhoneMeasure.Divisions, PhoneMeasure.Step), assets).ConfigureAwait(false);
                if (import is null)
                    throw new InvalidOperationException($"{fault?.Code}: {fault?.Message}");
                var (body, error) = await StlOpening.Import(host.Session, import).ConfigureAwait(false);
                return body ?? throw new InvalidOperationException($"{error?.Code}: {error?.Message}");
            },
            engine.HasEdgeLines,
            Console.Error.WriteLine);

    // The wait for the next engine (true) or for the end of the session (false). V124 (TASK-0265): the wait ends quietly when
    // a later create of the activity took a turn, because the session of that create holds the window. Finding E172 of the
    // codebase review of 2026-11-07 (b) (TASK-0269): the turn at each return of the wait, also at an event; until TASK-0269
    // only a quiet wait of 500 ms read it, so the stale session took the foreground event of the new activity and kept the
    // window. ADR-0219 item 1 (TASK-0528): the condition is a surface of Android and no open background event, not a
    // foreground event (ScreenWait); background is true when a background event ended the engine.
    private static unsafe bool WaitForEngine(int turn, Window window, bool background)
    {
        var wait = new ScreenWait(background);
        SDL_Event sdlEvent;
        while (true)
        {
            var step = SDL_WaitEventTimeout(&sdlEvent, 500) ? PhoneLifecycle.Of(sdlEvent.Type) : (PhoneStep?)null;
            var stale = turn != 0 && !SessionTurns.Phone.IsLast(turn);
            if (wait.After(step, stale, HasSurface(window)) is { } result)
            {
                if (stale)
                    Console.Error.WriteLine("3DEngine: the activity of this session was destroyed, so the session ends.");
                else if (result && !background && step != PhoneStep.Foreground)
                    Console.Error.WriteLine("3DEngine: the window has a surface again, with no foreground event of SDL.");
                return result;
            }
        }
    }

    // ADR-0219 item 1 (TASK-0528): true while the window has a surface of Android. SDL sets the property at surfaceCreated and
    // clears it at surfaceDestroyed (onNativeSurfaceCreated and onNativeSurfaceDestroyed of SDL 3.5.0).
    private static unsafe bool HasSurface(Window window)
    {
        var handle = SDL_GetWindowFromID(window.Id);
        return handle != null
            && SDL_GetPointerProperty(SDL_GetWindowProperties(handle), SDL_PROP_WINDOW_ANDROID_WINDOW_POINTER, IntPtr.Zero) != IntPtr.Zero;
    }
}
