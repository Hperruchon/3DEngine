using Client.App;
using SDL;
using Client.Core.Models;
using Client.Vulkan;
using Design.Api.Http;
using Design.Core.Proposing;
using static SDL.SDL3;

namespace Client.Desktop;

internal static class DesktopHost
{
    // The surface starts before the window, so that an agent can reach the
    // document as soon as the window shows, and it stops when the window closes
    // (ADR-0019 item 6). When the surface stops first, for example at Ctrl+C, the
    // window closes too. The exit code is 0, or a code of DesktopSurface.
    // Finding V7 of the codebase review of 2026-09-30, part 3 (R-0030, TASK-0319): the run disposes the window and ends SDL;
    // until TASK-0319 the process ended with the window and SDL open.
    public static int Run(string[] args)
    {
        Window? window = null;
        try
        {
            return RunSessions(args, Start, surface =>
            {
                // Finding V92 of the codebase review of 2026-11-06 (b) (TASK-0225): since R14b the window was made here,
                // outside the try of Show, so a window that SDL cannot create ended the desktop with an unhandled exception.
                var later = window is not null;
                try
                {
                    // ADR-0163 items 1 and 2 (TASK-0404): a person can resize and maximize the window, down to the
                    // smallest size of the layout test. Until TASK-0404 the window had a fixed size of 1280 by 720.
                    if (window is null)
                    {
                        window = new Window("3DEngine Desktop", 1280, 720, WindowFlags.Resizable);
                        window.SetMinimumSize(Client.App.Ui.AppWindow.MinimumWidth, Client.App.Ui.AppWindow.MinimumHeight);
                    }
                }
                catch (Exception ex)
                {
                    return WindowTexts.Say("start.window", ex.Message);
                }

                return Show(window, surface, later);
            }, StartMessage.Show);
        }
        finally
        {
            window?.Dispose();
            SDL_Quit();
        }
    }

    // A failure before the start of the surface, for example a configuration that
    // the framework cannot read, gives the code of a failed start (TASK-0067).
    internal static (DesktopSurface? Surface, int ExitCode, string? Message) Start(string[] args, string? file)
    {
        try
        {
            return DesktopSurface.Start(args, file);
        }
        catch (Exception ex)
        {
            return (null, DesktopSurface.ExitStartFailed, WindowTexts.Say("start.surface", ex.Message));
        }
    }

    // Phase R14b (ADR-0061 item 9, TASK-0194), which amends ADR-0030 item 4: the sessions of the desktop, one after the
    // other, in one process. An open that a check accepted ends the window loop of a session. The surface stops, so the
    // port is free, the host disposes the session, and the next session holds the file of the open in the same window,
    // on the same port when the port is fixed. Until R14b the program started again with --file. The exit code is the
    // code of a first session that does not start, ExitWindowFailed when the window or its loop fails (V92), or 0.
    // Finding E150 of the codebase review of 2026-11-06 (TASK-0197), Q3 A: a next session that does not start ended the
    // run, with the first document already closed. ADR-0030 item 5 keeps the person in the window, so a session on the
    // previous file starts again, and the error goes to the standard error. When that session does not start either, the
    // run ends with its code.
    // Finding V91 of the codebase review of 2026-11-06 (b) (TASK-0225), Q2 A: the start again kept the path of the previous
    // document only, and opened a document of the unsaved folder as a named file, or ended the window when its journal
    // did not exist yet. The host keeps the kind of the previous document: a named file opens again by its path, and a
    // document of the unsaved folder starts again from its journal, as an unsaved document, or as a new one with no command.
    internal static int RunSessions(
        string[] args,
        Func<string[], string?, (DesktopSurface? Surface, int ExitCode, string? Message)> start,
        Action<DesktopSurface> show)
        => RunSessions(args, start, surface =>
        {
            show(surface);
            return null;
        });

    // "show" gives null, or the sentence of a window that failed. P0.276 (TASK-1600): "tell" gives a sentence to a person who
    // started the desktop with a double click and has no console. It waits for the person, so a failure of the window comes after
    // the stop of the surface and the close of the document: nobody then holds the port or the file.
    internal static int RunSessions(
        string[] args,
        Func<string[], string?, (DesktopSurface? Surface, int ExitCode, string? Message)> start,
        Func<DesktopSurface, string?> show,
        Action<string>? tell = null)
    {
        string? file = null;
        string? previous = null;
        var (first, again) = (true, false);
        while (true)
        {
            var (surface, exitCode, message) = start(args, file);
            if (surface is null)
            {
                Console.Error.WriteLine(message);
                tell?.Invoke(message!);
                if (first || again)
                    return exitCode;
                Console.Error.WriteLine($"3DEngine opens {previous ?? "the document of the start"} again");
                // V125 (TASK-0270): the import of a new part that did not start belongs to no session.
                if (file == DesktopDocument.NewDocument && DesktopDocument.DropImport() is { } dropped)
                    Console.Error.WriteLine($"3DEngine does not import {dropped.Name}, because its new part did not start");
                (file, again) = (previous, true);
                continue;
            }

            (first, again) = (false, false);
            if (StartMessage.OfOpen(surface.Host.OpenWarnings) is { } lost)
                tell?.Invoke(lost);
            string? requested;
            string? failure;
            var host = surface.Host;
            using (surface.Session)
            {
                using (surface)
                {
                    Console.WriteLine($"3DEngine serves the document at {surface.Address}");
                    Console.WriteLine($"3DEngine document file: {surface.Host.Session.FilePath ?? "none"}");
                    failure = show(surface);
                    requested = surface.Document.RequestedOpen;
                }
            }

            // V91: a document of the unsaved folder has no name; it starts again from its journal when the journal exists,
            // and as a new document of the start when it does not. Finding V97 of the codebase review of 2026-11-06 (c)
            // (TASK-0232): the choice is after the stop of the surface and the close of the session, so a command of the
            // stop has made its journal already.
            var path = host.Session.FilePath;
            previous = host.FileName is null && (path is null || !File.Exists(path)) ? null : path;

            if (failure is not null)
            {
                Console.Error.WriteLine(failure);
                tell?.Invoke(failure);
                return DesktopSurface.ExitWindowFailed;
            }

            if (requested is null)
                return 0;
            Console.WriteLine(requested == DesktopDocument.NewDocument ? "3DEngine opens a new part document" : $"3DEngine opens {requested}");
            file = requested;
        }
    }

    // V15 (TASK-0632): the measure run of the phone (phase R35, TASK-0505) on the session of the desktop: a box and a cylinder,
    // then the octahedron through the import of an STL file, so its mesh finds its edges on the thread pool.
    private static PhoneMeasure Measure(SessionScreen engine, DesktopSurface surface)
        => new(
            async () =>
            {
                var box = await surface.Host.Session.Apply(new Design.Core.Commands.CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 2 }).ConfigureAwait(false);
                var cylinder = await surface.Host.Session.Apply(new Design.Core.Commands.CreateCylinderCommand { Radius = 2, Height = 8 }).ConfigureAwait(false);
                return box.Status == Design.Contracts.CommandStatus.Applied && cylinder.Status == Design.Contracts.CommandStatus.Applied && box.Outputs.TryGet<Guid>("bodyId", out var id)
                    ? id
                    : null;
            },
            engine.Select,
            async () =>
            {
                var (import, fault) = await StlOpening.Prepare(PhoneMeasure.LargeMeshName, PhoneMeasure.Octahedron(PhoneMeasure.Divisions, PhoneMeasure.Step), surface.Assets).ConfigureAwait(false);
                if (import is null)
                    throw new InvalidOperationException($"{fault?.Code}: {fault?.Message}");
                var (body, error) = await StlOpening.Import(surface.Host.Session, import).ConfigureAwait(false);
                return body ?? throw new InvalidOperationException($"{error?.Code}: {error?.Message}");
            },
            engine.HasEdgeLines,
            Console.Error.WriteLine);

    // The window loop of one session, until the window closes, the surface stops, or an open is accepted. The sentence of
    // the failure when the loop failed (V92), else null: until TASK-0225 the run then gave the exit code 0.
    // Row B16.12 (TASK-1763): the picture of one request, or null when its proposal is not open. The state comes after the shapes of the proposal, because
    // a proposal that closes loses them.
    private static byte[]? Picture(SessionScreen engine, DesignHost host, PictureRequest request)
    {
        (FlatView?, bool) view = request.View switch
        {
            PictureView.Front => (FlatView.Front, false),
            PictureView.Top => (FlatView.Top, false),
            PictureView.Right => (FlatView.Right, false),
            PictureView.Iso => (null, true),
            _ => (null, false),
        };
        var png = engine.Picture(view, request.Width, request.Height, request.Proposal);
        return request.Proposal is { } id && host.Proposals.Find(id)?.State != ProposalStates.Open ? null : png;
    }

    private static unsafe string? Show(Window window, DesktopSurface surface, bool later)
    {
        try
        {
            // V15 (TASK-0632): the measure runs in a new part document, with no home screen.
            if (surface.Measure)
                surface.Document.Home = false;
            var scene = SessionScene.Create();
            using var engine = new SessionScreen(window, new HostedSession(surface.Host, surface.Session.AgentDirect), synchronizationValidation: surface.SynchronizationValidation, document: surface.Document, assets: surface.Assets, device: surface.Session.Device);

            engine.Initialize();
            engine.LoadScene(scene);
            // Finding V93 of the codebase review of 2026-11-06 (b) (TASK-0225): the flush of V90 ran before the new device,
            // so the input of the time of Initialize still reached the first frame. It runs after the device and the scene.
            if (later)
                Window.FlushInput();
            window.Show();

            bool running = true;
            // Finding V7 of the codebase review of 2026-09-30, part 5 (R-0030, TASK-0319): the time step comes from the monotonic
            // clock; until TASK-0319 a change of the clock of the system gave a wrong or negative step.
            long lastFrame = System.Diagnostics.Stopwatch.GetTimestamp();

            // ADR-0163 item 3 (TASK-0404): the same frame runs from the event watch of a live resize, inside SDL_PollEvent,
            // so the layout follows a drag of the border. A failure there stays for the loop, which throws it.
            Exception? liveFailure = null;
            // V15 (TASK-0632): the measure of the frames, when the setting asks for it, in the first part document.
            var measurePending = surface.Measure;
            PhoneMeasure? measureRun = null;
            void Frame()
            {
                long now = System.Diagnostics.Stopwatch.GetTimestamp();
                var interval = System.Diagnostics.Stopwatch.GetElapsedTime(lastFrame, now);
                engine.Update(interval);
                engine.Render();
                var renderTime = System.Diagnostics.Stopwatch.GetElapsedTime(now);
                lastFrame = now;
                surface.Host.Pictures.Answer(request => Picture(engine, surface.Host, request));
                if (measurePending && !engine.HomeShown)
                {
                    measurePending = false;
                    measureRun = Measure(engine, surface);
                }

                measureRun?.AfterFrame(renderTime.TotalMilliseconds, interval.TotalMilliseconds);
            }

            surface.Host.Pictures.Begin();
            window.FollowLiveResize(() =>
            {
                if (liveFailure is not null)
                    return;
                try
                {
                    Frame();
                }
                catch (Exception ex)
                {
                    liveFailure = ex;
                }
            });
            try
            {
                // ADR-0030 item 3: an open that a check accepted ends the loop.
                while (running && !surface.Stopping.IsCancellationRequested && surface.Document.RequestedOpen is null)
                {
                    // A frame draws nothing while the window has no area, so the loop
                    // waits for an event, at most 100 ms so that a stop of the surface
                    // still closes the window. Until TASK-0079 the loop polled again at
                    // once, and a minimised window took one processor core (finding V23
                    // of the codebase review of 2026-10-17).
                    if (window.HasNoArea)
                        Window.WaitForEvent(100);

                    SDL_Event sdlEvent;
                    while (SDL_PollEvent(&sdlEvent))
                    {
                        if (sdlEvent.Type == SDL_EventType.SDL_EVENT_QUIT)
                        {
                            running = false;
                            break;
                        }

                        if (sdlEvent.Type == SDL_EventType.SDL_EVENT_WINDOW_CLOSE_REQUESTED)
                        {
                            running = false;
                            break;
                        }

                        engine.HandleEvent(sdlEvent);
                    }

                    if (liveFailure is not null)
                        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(liveFailure);
                    Frame();
                }
            }
            finally
            {
                // The engine of this session ends here; the next session gives its own frame.
                window.FollowLiveResize(null);
                surface.Host.Pictures.End();
            }
        }
        catch (Exception ex)
        {
            return WindowTexts.Say("start.stopped", ex.Message);
        }

        return null;
    }
}
