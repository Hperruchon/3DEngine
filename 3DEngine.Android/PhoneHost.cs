using Engine.Contracts;
using Engine.Core.Commands;
using Engine.Core.Determinism;
using Engine.Core.Assets;
using Engine.Core.Persistence;
using Engine.Geometry.Manifold;
using SDL;
using ThreeDEngine.Desktop;
using ThreeDEngine.Vulkan;
using static SDL.SDL3;

namespace ThreeDEngine.Android;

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

    // Phase R35 (TASK-0505): measure runs the measure of PhoneMeasure in the first part document of this session.
    public static void Run(bool probe = false, int turn = 0, bool measure = false)
    {
        _measurePending = measure;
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

            // ADR-0083 D1 and D6 (TASK-0260): the store of the phone, in the folder of the application, and the files of the run:
            // the home screen at the start, and a new part as a new session in the same window.
            var assets = new AssetStore(AssetStore.Default);
            // ADR-0205 item 1 (phase R34, TASK-0508): the project files of the phone, with a private folder of working files that
            // starts empty (item 4). SDL reads and writes a content address of the picker; the check opens a working file in a
            // scratch session on its own backend (ADR-0030 item 5).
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
            BlockOnPause();
            // ADR-0079 item 4 (P0.103, TASK-0255): a session of a destroyed activity ends before its window, and a session
            // waits until the window of an earlier session is gone. Run 42308415060: the activity was destroyed during the
            // probe, the new session made its window, and this session then could not make one.
            if (Stale(turn))
                return;
            using var held = SessionTurns.Phone.HoldWindow(TimeSpan.FromSeconds(10))
                ?? throw new TimeoutException("The window of an earlier session of this process stayed for 10 seconds.");
            if (Stale(turn))
                return;
            // Finding V112 (TASK-0250): the session destroys its window at its end, so a later session of this process, after a
            // new start of the activity (ADR-0079), makes its own; SDL on Android permits one window.
            using var window = new Window("3DEngine", 1080, 2316);
            // Finding E176 of the codebase review of 2026-11-07 (b) (TASK-0272): the host comes after the checks of the turn
            // and the window, so each way out of Run disposes it; until TASK-0272 a stale session and a timeout of the window
            // left its session and its native backend.
            // ADR-0205 item 1: the session of an accepted open holds its working file; a new part journals in the unsaved folder.
            // An open that fails after its check gives a new part, with a line in the log.
            LocalSessionHost NewHost(PhoneFiles.OpenRequest? open)
            {
                files.Start(open?.Origin);
                try
                {
                    return new LocalSessionHost(create(), assets, open?.Path, files.UnsavedFolder, () => files.OriginName);
                }
                catch (IOException ex) when (open is not null)
                {
                    Console.Error.WriteLine($"3DEngine: the project {StlOpening.FileName(open.Origin)} did not open: {ex.Message}");
                    files.Drop(open.Path);
                    return NewHost(null);
                }
            }

            var host = NewHost(null);
            try
            {
                while (true)
                {
                    // Finding E172 of the codebase review of 2026-11-07 (b) (TASK-0269): the turn at each pass, so a session
                    // whose activity was destroyed does not make an engine in the window of the new one.
                    if (turn != 0 && !SessionTurns.Phone.IsLast(turn))
                    {
                        Console.Error.WriteLine("3DEngine: the activity of this session was destroyed, so the session ends.");
                        break;
                    }

                    var step = Foreground(window, host, files, assets);
                    if (step is Session.NewPart or Session.NewPartInBackground)
                    {
                        // ADR-0205 item 3: the document goes to its origin before its session ends; its working file stays
                        // when the write fails, until the next start of the program.
                        var (written, working) = (WriteOrigin(host, files, "before the change of document"), host.Session.FilePath);
                        var hadOrigin = files.Origin is not null;
                        host.Dispose();
                        if (hadOrigin && written)
                            files.Drop(working);
                        var open = files.TakeOpen();
                        host = NewHost(open);
                        Console.Error.WriteLine(open is null ? "3DEngine: a new part document." : $"3DEngine: the project {StlOpening.FileName(open.Origin)} is open.");
                        // E184 (TASK-0281): after a lost surface the next engine waits for the foreground.
                        if (step == Session.NewPartInBackground && !WaitForForeground(turn))
                            break;
                        continue;
                    }

                    // ADR-0205 item 3 (Q2 A): Android can end a program in the background with no notice, so the document goes
                    // to its origin at the background and at the end.
                    WriteOrigin(host, files, step == Session.Quit ? "at the end" : "in the background");
                    if (step == Session.Quit || !WaitForForeground(turn))
                        break;
                    Console.Error.WriteLine("3DEngine: the program is in the foreground again, with the same document.");
                }
            }
            finally
            {
                host.Dispose();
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

        // E184 (TASK-0281): a new part whose host comes now and whose engine waits for the foreground.
        NewPartInBackground,
    }

    // E184 (TASK-0281): the session after a lost surface, in the start of an engine or in a frame.
    private static Session AfterLostSurface(PhoneFiles files)
    {
        var after = PhoneLifecycle.AfterLostSurface(files.TakeRequestedNew());
        return !after.NewPart ? Session.Background : after.Wait ? Session.NewPartInBackground : Session.NewPart;
    }

    // The loop of one time in the foreground.
    private static unsafe Session Foreground(Window window, LocalSessionHost host, PhoneFiles files, AssetStore assets)
    {
        using var engine = new NativeThreeDEngine(window, host, document: files, assets: assets);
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
                first = false;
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
    private static unsafe string WindowLine(Window window)
    {
        var extent = window.Extent;
        var pixels = window.PixelExtent;
        var handle = SDL_GetWindowFromID(window.Id);
        return PhoneMeasure.WindowLine((int)extent.width, (int)extent.height, (int)pixels.width, (int)pixels.height,
            SDL_GetWindowDisplayScale(handle), SDL_GetWindowPixelDensity(handle));
    }

    // Phase R35 (TASK-0505, R-0061): the measure run on the session of this time in the foreground. The box and the cylinder
    // are the bodies of steps 2 and 3 of the test sheet of the phone; the octahedron goes through the import of a chosen STL
    // file (ADR-0083 D1), so its mesh finds its edges on the thread pool (TASK-0345).
    private static PhoneMeasure Measure(NativeThreeDEngine engine, LocalSessionHost host, AssetStore assets)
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

    // The wait in the background, until the program is in the foreground again (true) or ends (false). V124 (TASK-0265): the
    // wait ends quietly when a later create of the activity took a turn, because the session of that create holds the window.
    // Finding E172 of the codebase review of 2026-11-07 (b) (TASK-0269): the turn at each return of the wait, also at an
    // event; until TASK-0269 only a quiet wait of 500 ms read it, so the stale session took the foreground event of the new
    // activity and kept the window (PhoneLifecycle.AfterWait).
    private static unsafe bool WaitForForeground(int turn)
    {
        SDL_Event sdlEvent;
        while (true)
        {
            var step = SDL_WaitEventTimeout(&sdlEvent, 500) ? PhoneLifecycle.Of(sdlEvent.Type) : (PhoneStep?)null;
            var stale = turn != 0 && !SessionTurns.Phone.IsLast(turn);
            if (PhoneLifecycle.AfterWait(step, stale) is { } result)
            {
                if (stale)
                    Console.Error.WriteLine("3DEngine: the activity of this session was destroyed, so the session ends.");
                return result;
            }
        }
    }
}
