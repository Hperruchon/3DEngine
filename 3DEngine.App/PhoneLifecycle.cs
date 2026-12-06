using SDL;

namespace ThreeDEngine.Desktop;

// ADR-0073 item 3 (phase R14e3, TASK-0227): the steps of the life of the program on the phone. Android destroys the
// surface of the window when the program goes into the background, so the host ends the engine, with its device and
// its surface, at the sign of the background, and makes a new engine when the program is in the foreground again.
// The session and its document stay through each step. Finding V101 of the codebase review of 2026-11-06 (c)
// (TASK-0232): SDL blocks the thread of the program while it is paused, so the loop reads the sign of the background at
// the return, and the engine ends then, just before the new engine starts. Finding V110 of the codebase review of
// 2026-11-06 (d) (TASK-0243): that order comes from the code of SDL, which is not in this repository, and no run shows
// it yet; step 8 of the test sheet of the phone shows it.
public enum PhoneStep
{
    // The event goes to the engine.
    None,

    // The program goes into the background: the engine ends. With the block of SDL this comes at the return.
    Background,

    // The program is in the foreground again: a new engine makes a new surface.
    Foreground,

    // The program ends.
    Quit,
}

internal static class PhoneLifecycle
{
    public static PhoneStep Of(SDL_EventType type) => type switch
    {
        SDL_EventType.SDL_EVENT_QUIT or SDL_EventType.SDL_EVENT_WINDOW_CLOSE_REQUESTED or SDL_EventType.SDL_EVENT_TERMINATING => PhoneStep.Quit,
        SDL_EventType.SDL_EVENT_WILL_ENTER_BACKGROUND or SDL_EventType.SDL_EVENT_DID_ENTER_BACKGROUND => PhoneStep.Background,
        SDL_EventType.SDL_EVENT_DID_ENTER_FOREGROUND => PhoneStep.Foreground,
        _ => PhoneStep.None,
    };

    // Finding E184 of the codebase review of 2026-11-07 (c) (TASK-0281): a lost surface ends the engine as the background
    // does, so the session always waits for the foreground before the next engine; with a new part waiting, the host of the
    // new part comes first. Until TASK-0281 a lost surface with a new part waiting made the next engine at once, on the
    // window whose surface was just lost. ADR-0219 item 1 (TASK-0528): the wait after a lost surface is an EngineWait that
    // does not start in the background.
    public static (bool NewPart, bool Wait) AfterLostSurface(bool newPartWaiting) => (newPartWaiting, true);

    // V124 (TASK-0265) and the audit of Codex of the phone host at d5209a2 (TASK-0286): the exception of Vulkan for a lost
    // surface, by its result. The start of an engine and its frames both end as the background does when the surface is lost.
    // Until TASK-0286 the frame read the message, which names the result ("[-1000000000] ErrorSurfaceLostKHR - ...").
    public static bool IsSurfaceLost(Exception exception)
        => exception is Vortice.Vulkan.VkException { Result: Vortice.Vulkan.VkResult.ErrorSurfaceLostKHR };
}

// ADR-0219 item 1 (phase R46, TASK-0528): the wait of a session for its next engine. SDL 3.5.0 removes a queued pause when a
// resume comes before the session reads it (Android_SendLifecycleEvent), so after the picker or the Home key the session
// can get neither a background event nor a foreground event; the surface was lost all the same. In the review of the
// phone of 2026-12-06 (B1) the session then waited for a foreground event that never came, and the app stayed black.
// Now a foreground event is not the condition: the next engine starts when no background event is open and the window
// has a surface of Android again. A wait after a background event starts in the background; a wait after a lost surface
// does not, because the events of that background may be gone.
internal sealed class EngineWait(bool background)
{
    // True from a background event until a foreground event.
    public bool Background { get; private set; } = background;

    // One return of the wait, with the step of its event (null when 500 ms passed with no event), the turn and the surface:
    // true for a new engine, false for the end of the session, null to wait again. ADR-0079 item 4 (finding E172, TASK-0269):
    // a stale turn ends the session at each return, also at a foreground event, because that event belongs to the session
    // of the new activity.
    public bool? After(PhoneStep? step, bool stale, bool hasSurface)
    {
        if (stale || step == PhoneStep.Quit)
            return false;
        if (step == PhoneStep.Background)
            Background = true;
        else if (step == PhoneStep.Foreground)
            Background = false;
        return !Background && hasSurface ? true : null;
    }
}
