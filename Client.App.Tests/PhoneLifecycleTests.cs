using SDL;
using Client.App;

namespace Client.App.Tests;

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
        var host = File.ReadAllText(Path.Combine(directory?.FullName ?? throw new InvalidOperationException("No 3DEngine.sln."), "Client.Android", "PhoneHost.cs"));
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
}
