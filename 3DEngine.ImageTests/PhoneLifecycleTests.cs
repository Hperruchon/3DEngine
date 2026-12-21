using SDL;
using ThreeDEngine.Desktop;

namespace ThreeDEngine.ImageTests;

// ADR-0073 item 3 (phase R14e3, TASK-0227): the steps of the life of the program on the phone, from the events of SDL.
// The first sign of the background ends the engine, only the end of the return to the foreground makes a new one, and
// each other event goes to the engine.
public sealed class PhoneLifecycleTests
{
    [Theory]
    [InlineData(SDL_EventType.SDL_EVENT_QUIT, PhoneStep.Quit)]
    [InlineData(SDL_EventType.SDL_EVENT_WINDOW_CLOSE_REQUESTED, PhoneStep.Quit)]
    [InlineData(SDL_EventType.SDL_EVENT_TERMINATING, PhoneStep.Quit)]
    [InlineData(SDL_EventType.SDL_EVENT_WILL_ENTER_BACKGROUND, PhoneStep.Background)]
    [InlineData(SDL_EventType.SDL_EVENT_DID_ENTER_BACKGROUND, PhoneStep.Background)]
    [InlineData(SDL_EventType.SDL_EVENT_WILL_ENTER_FOREGROUND, PhoneStep.None)]
    [InlineData(SDL_EventType.SDL_EVENT_DID_ENTER_FOREGROUND, PhoneStep.Foreground)]
    [InlineData(SDL_EventType.SDL_EVENT_FINGER_DOWN, PhoneStep.None)]
    [InlineData(SDL_EventType.SDL_EVENT_LOW_MEMORY, PhoneStep.None)]
    public void Each_Event_Gives_Its_Step(SDL_EventType type, PhoneStep step)
        => Assert.Equal(step, PhoneLifecycle.Of(type));

    // Finding E172 of the codebase review of 2026-11-07 (b) (TASK-0269), ADR-0079 item 4: the wait in the background ends a
    // session whose turn is stale at each return, also at the foreground event of the new activity. Until TASK-0269 the wait
    // checked the turn only after 500 ms with no event, so the stale session took that event and kept the window.
    // ADR-0219 item 1 (TASK-0528): the wait after a background event, with a surface.
    [Theory]
    [InlineData(null, false, null)]
    [InlineData(PhoneStep.None, false, null)]
    [InlineData(PhoneStep.Background, false, null)]
    [InlineData(PhoneStep.Foreground, false, true)]
    [InlineData(PhoneStep.Quit, false, false)]
    [InlineData(null, true, false)]
    [InlineData(PhoneStep.None, true, false)]
    [InlineData(PhoneStep.Foreground, true, false)]
    public void A_Stale_Turn_Ends_The_Wait_At_Each_Return(PhoneStep? step, bool stale, bool? result)
        => Assert.Equal(result, new EngineWait(background: true).After(step, stale, hasSurface: true));

    // ADR-0219 item 1 (phase R46, TASK-0528), B1 of the review of the phone of 2026-12-06: SDL removed the queued pause at the
    // resume, so after a lost surface no event came, and the session waited for a foreground event that never came. A wait
    // after a lost surface makes the next engine when the window has a surface again, with no event.
    [Fact]
    public void After_A_Lost_Surface_The_Surface_Alone_Ends_The_Wait()
    {
        var wait = new EngineWait(background: false);
        Assert.Null(wait.After(null, stale: false, hasSurface: false));
        Assert.True(wait.After(null, stale: false, hasSurface: true));
    }

    // ADR-0219 item 1 (TASK-0528): a background event keeps the wait until a foreground event, also with a surface, and a
    // foreground event with no surface waits for the surface.
    [Fact]
    public void A_Background_Event_Holds_The_Wait_Until_A_Foreground_Event_And_A_Surface()
    {
        var wait = new EngineWait(background: false);
        Assert.Null(wait.After(PhoneStep.Background, stale: false, hasSurface: true));
        Assert.Null(wait.After(null, stale: false, hasSurface: true));
        Assert.Null(wait.After(PhoneStep.None, stale: false, hasSurface: true));
        Assert.Null(wait.After(PhoneStep.Foreground, stale: false, hasSurface: false));
        Assert.False(wait.Background);
        Assert.True(wait.After(null, stale: false, hasSurface: true));
    }

    // Finding E184 of the codebase review of 2026-11-07 (c) (TASK-0281): a lost surface always waits for the foreground before
    // the next engine, and a new part that waits gets its host first. Until TASK-0281 a lost surface with a new part waiting
    // made the next engine at once, on the window whose surface was just lost.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Lost_Surface_Waits_For_The_Foreground(bool newPartWaiting)
        => Assert.Equal((newPartWaiting, true), PhoneLifecycle.AfterLostSurface(newPartWaiting));

    // The audit of Codex of the phone host at d5209a2 (TASK-0286): a lost surface is known by the result of Vulkan; another
    // fault is not a lost surface.
    [Fact]
    public void A_Lost_Surface_Is_Known_By_Its_Result()
    {
        Assert.True(PhoneLifecycle.IsSurfaceLost(new Vortice.Vulkan.VkException(Vortice.Vulkan.VkResult.ErrorSurfaceLostKHR, "vkGetPhysicalDeviceSurfaceCapabilitiesKHR")));
        Assert.False(PhoneLifecycle.IsSurfaceLost(new Vortice.Vulkan.VkException(Vortice.Vulkan.VkResult.ErrorDeviceLost, "vkQueueSubmit")));
        Assert.False(PhoneLifecycle.IsSurfaceLost(new InvalidOperationException("ErrorSurfaceLostKHR")));
    }

    // The audit of Codex of the phone host at d5209a2 (TASK-0286): the start of the engine and each frame on the phone have
    // the guard of a lost surface. The phone host runs on no computer here, so the test reads its source. Until TASK-0286 only
    // the frame had the guard, and a surface lost in the start ended the session with its document.
    [Fact]
    public void The_Start_And_The_Frames_Of_The_Phone_Have_The_Guard_Of_A_Lost_Surface()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "3DEngine.sln")))
            directory = directory.Parent;
        var host = File.ReadAllText(Path.Combine(directory?.FullName ?? throw new InvalidOperationException("No 3DEngine.sln."), "3DEngine.Android", "PhoneHost.cs"));
        foreach (var call in new[] { "engine.Initialize();", "engine.Render();" })
        {
            var guarded = new System.Text.RegularExpressions.Regex(@"try\s*\{\s*" + System.Text.RegularExpressions.Regex.Escape(call) + @"\s*\}\s*catch \(Exception ex\) when \(PhoneLifecycle\.IsSurfaceLost\(ex\)\)");
            Assert.True(guarded.IsMatch(host), $"{call} of the phone host has no guard of a lost surface.");
        }
    }

    // Finding V141 of the codebase review of 2026-11-08 (TASK-0294, ADR-0079 item 5): SDLMain.run finishes the newest
    // activity when any main function returns, so the main function of a stale session waits after the session and does
    // not return. The activity runs on no computer here, so the test reads its source. Until TASK-0294 the main returned.
    // Finding T179 of the codebase review of 2026-11-08 (b) (TASK-0303): the test holds the text of the rule, not its
    // behaviour; it fails when the text changes, and it cannot see the race of V143.
    [Fact]
    public void The_Main_Function_Of_A_Stale_Session_Does_Not_Return()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "3DEngine.sln")))
            directory = directory.Parent;
        var activity = File.ReadAllText(Path.Combine(directory?.FullName ?? throw new InvalidOperationException("No 3DEngine.sln."), "3DEngine.Android", "MainActivity.cs"));
        var waits = new System.Text.RegularExpressions.Regex(
            @"protected override void Main\(\)\s*\{\s*PhoneHost\.Run\([^;]*\);\s*if \(_turn != 0 && !SessionTurns\.Phone\.IsLast\(_turn\)\)\s*\{[^}]*Thread\.Sleep\(Timeout\.Infinite\);\s*\}\s*\}");
        Assert.True(waits.IsMatch(activity), "The main function of the activity returns after a stale session.");
    }

    // ADR-0219 items 2 and 3 (phase R46, TASK-0528), B2 of the review of the phone of 2026-12-06: a session that ends at the
    // destroy of its activity keeps its document for the next session of the process, which takes it only when it holds the
    // window, and it ends SDL after its window, so that the next window starts the events of SDL again. The phone host runs
    // on no computer here, so the test reads its source; the test of the emulator proves the behaviour.
    [Fact]
    public void A_Destroyed_Session_Keeps_Its_Document_And_Ends_SDL_After_Its_Window()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "3DEngine.sln")))
            directory = directory.Parent;
        var host = File.ReadAllText(Path.Combine(directory?.FullName ?? throw new InvalidOperationException("No 3DEngine.sln."), "3DEngine.Android", "PhoneHost.cs"));
        Assert.Matches(@"finally\s*\{\s*if \(keep && host is not null\)\s*\{\s*Volatile\.Write\(ref s_kept, new KeptDocument\(", host);
        Assert.Matches(@"window\.Dispose\(\);\s*SDL_Quit\(\);\s*\}", host);
        var held = host.IndexOf("SessionTurns.Phone.HoldWindow(", StringComparison.Ordinal);
        var taken = host.IndexOf("Interlocked.Exchange(ref s_kept, null)", StringComparison.Ordinal);
        Assert.True(held > 0 && taken > held, "The session takes the kept document before it holds the window.");
        // Finding D1 of the codebase review of 2026-12-06 (run 47711192286): the session takes the document only after its
        // window exists, so a window that fails leaves the document for the next session.
        var window = host.IndexOf("new Window(", StringComparison.Ordinal);
        Assert.True(window > held && taken > window, "The session takes the kept document before its window exists.");
        // Findings D6 and D7: the hint of SDL and the flags of the test come after the earlier session gave up the window.
        foreach (var late in new[] { "BlockOnPause();", "_measurePending = measure;", "_pickerPending = picker;" })
        {
            var at = host.IndexOf(late, StringComparison.Ordinal);
            Assert.True(at > held && at < window, $"\"{late}\" is not between the hold of the window and the window.");
        }
    }

    // ADR-0219 item 3 (phase R46, TASK-0528): after a start with CLEAR_TASK, Android creates the new activity before it stops
    // and destroys the old one. The destroy (run 47711192286), the stop (run 47712817236) and the lost surface (run
    // 47712828799) of the old activity reached SDL of the newest activity. So each callback of a stale activity runs the
    // callback of SDLActivity with mBrokenLibraries true and gets back the flag and the state, and its surface skips SDL.
    [Fact]
    public void Each_Callback_Of_A_Stale_Activity_Leaves_SDL()
    {
        var activity = ReadSource("3DEngine.Android", "MainActivity.cs");
        Assert.Matches(@"private bool IsStale => _turn != 0 && !SessionTurns\.Phone\.IsLast\(_turn\);", activity);
        Assert.Matches(
            @"private void ForSdl\(string callback, Action call\)\s*\{\s*if \(!LeavesSdl\(callback\)\)\s*\{\s*call\(\);\s*return;\s*\}\s*var broken = MBrokenLibraries;\s*var next = MNextNativeState;\s*var resumed = MIsResumedCalled;\s*MBrokenLibraries = true;\s*try\s*\{\s*call\(\);\s*\}\s*finally\s*\{\s*MBrokenLibraries = broken;\s*MNextNativeState = next;\s*MIsResumedCalled = resumed;\s*\}\s*\}",
            activity);
        foreach (var callback in new[] { "OnStart", "OnResume", "OnStop" })
            Assert.Matches(@"protected override void " + callback + @"\(\) => ForSdl\(""[a-z ]+"", base\." + callback + @"\);", activity);
        // ADR-0205 item 11 (TASK-0508): the pause writes the document to its origin before SDL pauses.
        Assert.Matches(@"protected override void OnPause\(\)\s*\{\s*PhoneHost\.WriteAtPause\(\);\s*ForSdl\(""pause"", base\.OnPause\);\s*\}", activity);
        Assert.Matches(@"public override void OnWindowFocusChanged\(bool hasFocus\) => ForSdl\(""[a-z ]+"", \(\) => base\.OnWindowFocusChanged\(hasFocus\)\);", activity);
        Assert.Matches(@"protected override void OnDestroy\(\)\s*\{(?:(?!\n    \})[\s\S])*ForSdl\(""destroy"", base\.OnDestroy\);\s*\}", activity);
        Assert.Matches(@"protected override SDLSurface\? CreateSDLSurface\(Context\? context\) => new ActivitySurface\(context, this\);", activity);
        foreach (var callback in new[] { "SurfaceCreated(holder)", "SurfaceChanged(holder, format, width, height)", "SurfaceDestroyed(holder)" })
            Assert.Matches(@"if \(!_activity\.LeavesSdl\(""[a-z ]+""\)\)\s*base\." + System.Text.RegularExpressions.Regex.Escape(callback) + ";", activity);
    }

    // ADR-0219 item 3 (TASK-0528), run 47712828799: the engine of a stale session drew on until its surface was lost, and SDL
    // then paused it with no resume, so it kept the window. The engine now ends at the first frame after a newer create.
    [Fact]
    public void The_Engine_Of_A_Stale_Session_Ends_At_Its_Next_Frame()
    {
        var host = ReadSource("3DEngine.Android", "PhoneHost.cs");
        Assert.Contains("Foreground(window, host, files, assets, number, turn);", host, StringComparison.Ordinal);
        Assert.Matches(
            @"engine\.HandleEvent\(sdlEvent\);\s*\}\s*(//[^\n]*\n\s*)*if \(turn != 0 && !SessionTurns\.Phone\.IsLast\(turn\)\)\s*\{[^}]*return Session\.Quit;\s*\}\s*long now",
            host);
    }

    // ADR-0219 item 3 (TASK-0528): a session that SDL paused in the background waits for a resume with no time limit, and the
    // callbacks of its stale activity leave SDL. So the create of a new activity resumes SDL for it, before base.OnCreate
    // makes a new semaphore for the events of the life cycle.
    [Fact]
    public void A_Create_Resumes_A_Paused_Earlier_Session_Before_SDL_Starts_Again()
    {
        var activity = ReadSource("3DEngine.Android", "MainActivity.cs");
        Assert.Matches(
            @"protected override void OnCreate\(Bundle\? savedInstanceState\)\s*\{\s*_turn = SessionTurns\.Phone\.Begin\(\);[^\n]*\n\s*Console\.Error\.WriteLine\([^\n]*\n(\s*//[^\n]*\n)*\s*if \(MSDLThread is not null && NativeState\.Paused!\.Equals\(MCurrentNativeState\)\)\s*\{[^}]*NativeResume\(\);\s*\}\s*base\.OnCreate\(savedInstanceState\);",
            activity);
    }

    private static string ReadSource(string project, string file)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "3DEngine.sln")))
            directory = directory.Parent;
        return File.ReadAllText(Path.Combine(directory?.FullName ?? throw new InvalidOperationException("No 3DEngine.sln."), project, file));
    }

    // The review of Codex of v0.271 (TASK-0287): each query of a surface in the code of Vulkan checks its result, so a lost
    // surface throws the exception that the guard of the phone takes. Until TASK-0287 the query of the support of a queue
    // ignored its result, the device counted as one that cannot present, and the start ended with no device.
    [Fact]
    public void Each_Query_Of_A_Surface_Checks_Its_Result()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "3DEngine.sln")))
            directory = directory.Parent;
        var vulkan = Path.Combine(directory?.FullName ?? throw new InvalidOperationException("No 3DEngine.sln."), "3DEngine.Vulkan");
        var queries = Directory.EnumerateFiles(vulkan, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(path => File.ReadLines(path).Select(line => (File: Path.GetFileName(path), Line: line.Trim())))
            .Where(item => !item.Line.StartsWith("//", StringComparison.Ordinal) && item.Line.Contains("vkGetPhysicalDeviceSurface", StringComparison.Ordinal))
            .ToList();
        Assert.True(queries.Count >= 6, $"The test found {queries.Count} queries of a surface.");
        var ignored = queries.Where(item => !item.Line.Contains(".CheckResult()", StringComparison.Ordinal)).Select(item => $"{item.File}: {item.Line}").ToList();
        Assert.True(ignored.Count == 0, "A query of a surface ignores its result: " + string.Join("; ", ignored));
    }
}
