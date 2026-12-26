// Copyright (c) Amer Koleci and Contributors.
// Licensed under the MIT License (MIT). See THIRD-PARTY-NOTICES.md, section 4.
// This file comes from the Vortice.Vulkan sample framework. TASK-0027 moved it
// into this project and changed it. ADR-0017 gives the rules for this project.

using System;
using SDL;
using Vortice.Vulkan;
using static SDL.SDL3;

namespace Client.Vulkan;

[Flags]
public enum WindowFlags
{
    None = 0,
    Fullscreen = 1 << 0,
    Borderless = 1 << 1,
    Resizable = 1 << 2,
    Minimized = 1 << 3,
    Maximized = 1 << 4,
}

// Finding V112 of the codebase review of 2026-11-06 (e) (TASK-0250): the window had no Dispose, so its SDL window stayed
// for the life of the process. SDL on Android permits one window, and since ADR-0079 a new start of the activity runs a
// second session in the same process, which then could not make its window. Dispose destroys the SDL window one time.
public sealed unsafe partial class Window : IDisposable
{
    private readonly SDL_Window* _window;
    private bool _disposed;

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        if (OperatingSystem.IsWindows() && ReferenceEquals(s_hooked, this))
        {
            SDL_SetWindowsMessageHook(null, IntPtr.Zero);
            s_hooked = null;
        }

        FollowLiveResize(null);
        _ = SDL_StopTextInput(_window);
        SDL_DestroyWindow(_window);
    }

    public unsafe Window(string title, int width, int height, WindowFlags flags = WindowFlags.None)
    {
        ResetDialog();
        Title = title;

        SDL_WindowFlags sdl_flags = (SDL_WindowFlags)SDL_WINDOW_HIGH_PIXEL_DENSITY | (SDL_WindowFlags)SDL_WINDOW_VULKAN | (SDL_WindowFlags)SDL_WINDOW_HIDDEN;
        if ((flags & WindowFlags.Fullscreen) != WindowFlags.None)
        {
            sdl_flags |= (SDL_WindowFlags)SDL_WINDOW_FULLSCREEN;
        }
        else
        {
            if ((flags & WindowFlags.Borderless) != WindowFlags.None)
            {
                sdl_flags |= (SDL_WindowFlags)SDL_WINDOW_BORDERLESS;
            }

            if ((flags & WindowFlags.Resizable) != WindowFlags.None)
            {
                sdl_flags |= (SDL_WindowFlags)SDL_WINDOW_RESIZABLE;
            }

            if ((flags & WindowFlags.Minimized) != WindowFlags.None)
            {
                sdl_flags |= (SDL_WindowFlags)SDL_WINDOW_MINIMIZED;
            }

            if ((flags & WindowFlags.Maximized) != WindowFlags.None)
            {
                sdl_flags |= (SDL_WindowFlags)SDL_WINDOW_MAXIMIZED;
            }
        }

        // A touch gives touch samples only: SDL makes no mouse event from it (ADR-0026 item 4,
        // decision D8). SdlInput also drops such an event, so neither line alone holds the rule.
        fixed (byte* name = SDL_HINT_TOUCH_MOUSE_EVENTS)
        fixed (byte* off = "0"u8)
        {
            _ = SDL_SetHint(name, off);
        }

        _window = SDL_CreateWindow(title, width, height, sdl_flags);
        if (_window == null)
        {
            throw new Exception($"SDL: failed to create window: {Error()}");
        }

        _ = SDL_SetWindowPosition(_window, (int)SDL_WINDOWPOS_CENTERED, (int)SDL_WINDOWPOS_CENTERED);
        Id = SDL_GetWindowID(_window);

        // Register entry R-0043 and finding V85 (TASK-0188, TASK-0191): the hook of the button messages, on the video
        // driver of Windows only. The process has one window, so the hook is static.
        if (OperatingSystem.IsWindows() && SDL_GetCurrentVideoDriver() == "windows")
        {
            _handle = SDL_GetPointerProperty(SDL_GetWindowProperties(_window), SDL_PROP_WINDOW_WIN32_HWND_POINTER, IntPtr.Zero);
            s_hooked = this;
            SDL_SetWindowsMessageHook(&Hook, IntPtr.Zero);
        }

        // The text input of SDL gives the text events of a text field (ADR-0027 item 5).
        _ = SDL_StartTextInput(_window);
    }

    // Row B2.9 (TASK-0676): a phone shows its keys again when the person starts to write, because the person can hide them.
    public void ShowKeys() => _ = SDL_StartTextInput(_window);

    private readonly IntPtr _handle;
    private static Window? s_hooked;

    // Register entry R-0043 and finding V85 of the codebase review of 2026-11-05 (b) (TASK-0188, TASK-0191). SDL 3.2 gives
    // a press and a release of a mouse button at the last place of a motion (SDL_mouse.c fills button.x from mouse->x),
    // and its Windows backend does not read the place of the button message. A cursor that moves with no motion message
    // before a press, as a synthetic click does, gives the press at an old place. TASK-0188 took the place of the cursor
    // at the poll, and a hand that moves on after a press then moved the click (V85). The hook sees each message before
    // SDL reads it. When the place of a button message of this window is not the place that SDL holds, it warps the mouse
    // of SDL to the place of the message, where the cursor already is. SDL then gives a motion and the press at the true
    // place. A hand gives a motion before each press, so SDL holds the place of the press and the hook does nothing.
    // Since R14c (TASK-0195) the binding is ppy.SDL3-CS with SDL 3.5.0, and a probe of 2026-11-06 gave the same result.
    [System.Runtime.InteropServices.UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static SDLBool Hook(IntPtr userdata, MSG* msg)
    {
        var window = s_hooked;
        if (window is null || msg is null || msg->hwnd != window._handle || Win32.FromPenOrTouch(Win32.GetMessageExtraInfo()))
            return true;

        float x, y;
        _ = SDL_GetMouseState(&x, &y);
        if (Correction(msg->message, msg->lParam, x, y) is { } place)
        {
            Console.WriteLine($"[INFO] A button message at ({place.X}, {place.Y}) moves the mouse of SDL from ({x}, {y}) before SDL reads it (R-0043).");
            SDL_WarpMouseInWindow(window._window, place.X, place.Y);
        }
        return true;
    }

    // Finding V90 of the codebase review of 2026-11-06 (TASK-0198): between two sessions nothing reads the events of the
    // window, for up to 2 s of the stop of the surface, the replay of the next file and a new device, and the first frame
    // of the next session got the input of that time. These are the ranges of SDL for the keys and the text, the mouse,
    // the fingers and the pen. A later session flushes them before its first frame; a quit and a close stay.
    public static readonly (SDL_EventType First, SDL_EventType Last)[] InputRanges =
    [
        (SDL_EventType.SDL_EVENT_KEY_DOWN, (SDL_EventType)((uint)SDL_EventType.SDL_EVENT_KEY_DOWN + 0xFF)),
        (SDL_EventType.SDL_EVENT_MOUSE_MOTION, (SDL_EventType)((uint)SDL_EventType.SDL_EVENT_MOUSE_MOTION + 0xFF)),
        (SDL_EventType.SDL_EVENT_FINGER_DOWN, (SDL_EventType)((uint)SDL_EventType.SDL_EVENT_FINGER_DOWN + 0xFF)),
        (SDL_EventType.SDL_EVENT_PEN_PROXIMITY_IN, (SDL_EventType)((uint)SDL_EventType.SDL_EVENT_PEN_PROXIMITY_IN + 0xFF)),
    ];

    // Reads the events of the system into the queue of SDL, then removes each input event of InputRanges.
    public static void FlushInput()
    {
        SDL_PumpEvents();
        foreach (var (first, last) in InputRanges)
            SDL_FlushEvents(first, last);
    }

    // The place of a button message in the coordinates of the window, when it is not the place that SDL holds; null for
    // another message or the same place. The message gives its place in the low and the high word of lParam, signed.
    public static (float X, float Y)? Correction(uint message, nint lParam, float heldX, float heldY)
    {
        if (message is < Win32.FirstButtonMessage or > Win32.LastButtonMessage)
            return null;
        float x = (short)(lParam & 0xFFFF);
        float y = (short)((lParam >> 16) & 0xFFFF);
        return x == heldX && y == heldY ? null : (x, y);
    }

    private static class Win32
    {
        // WM_LBUTTONDOWN to WM_MBUTTONDBLCLK: the left, the right and the middle button, each with a press, a release and
        // a double click.
        internal const uint FirstButtonMessage = 0x0201;
        internal const uint LastButtonMessage = 0x0209;

        // A message that Windows makes from a pen or a touch carries this mark; SDL leaves it to its pen and touch events.
        internal static bool FromPenOrTouch(nint extraInfo) => ((ulong)extraInfo & 0xFFFFFF00UL) == 0xFF515700UL;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        internal static extern nint GetMessageExtraInfo();
    }

    public string Title { get; }

    public SDL_WindowID Id { get; }

    // ADR-0221 item 1 (phase R47, TASK-0531): the number of units of SDL in one unit of the user interface. On Android SDL
    // gives pixels, and the host sets the scale of the display, so a unit is a point of Android (dp). Each other host keeps 1.
    // Extent, SafeInsets and the place of a mouse (SdlInput) divide by it; PixelExtent does not.
    public float UiScale
    {
        get => _uiScale;
        set => _uiScale = value > 0f && float.IsFinite(value) ? value : 1f;
    }

    private float _uiScale = 1f;

    public VkExtent2D Extent
    {
        get
        {
            int width, height;
            _ = SDL_GetWindowSize(_window, &width, &height);
            return new(InUnits(width, _uiScale), InUnits(height, _uiScale));
        }
    }

    // ADR-0221 item 1: a length of SDL in the units of the user interface, to the nearest unit.
    public static uint InUnits(int sdl, float scale) => (uint)Math.Max(Math.Round(sdl / (double)scale), 0d);

    // Finding V2 of the codebase review of 2026-09-23 (R-0022, TASK-0319): the size of the window in pixels, for a surface
    // that leaves the extent to the swapchain. Extent is in logical units, which the input and the safe area use; with a
    // high pixel density (SDL_WINDOW_HIGH_PIXEL_DENSITY) the two differ, and until TASK-0319 the swapchain took Extent.
    public VkExtent2D PixelExtent
    {
        get
        {
            int width, height;
            _ = SDL_GetWindowSizeInPixels(_window, &width, &height);
            return new(width, height);
        }
    }

    // P0.104 (TASK-0256): the text of the last error of SDL, for the message of a failure. Run 42313242154 failed with
    // "failed to create vulkan surface" and no cause.
    internal static string Error() => SDL_GetError() is { Length: > 0 } text ? text : "SDL gave no text";

    // Finding V118 of the codebase review of 2026-11-06 (e) (TASK-0252): the insets of the safe area of the window, in the
    // units of Extent, as left, top, right and bottom. On Android, SDL draws the surface under the system bars and the
    // cutout, and the safe area is the part outside them; a window of a desktop gives zero.
    public (float Left, float Top, float Right, float Bottom) SafeInsets
    {
        get
        {
            SDL_Rect area;
            int width, height;
            if (!SDL_GetWindowSafeArea(_window, &area) || !SDL_GetWindowSize(_window, &width, &height) || area.w <= 0 || area.h <= 0)
                return default;
            return (area.x / _uiScale, area.y / _uiScale, Math.Max(width - area.x - area.w, 0) / _uiScale, Math.Max(height - area.y - area.h, 0) / _uiScale);
        }
    }

    public void Show()
    {
        _ = SDL_ShowWindow(_window);
    }

    // ADR-0163 item 2 (TASK-0404): a person cannot make the window smaller than this size, in the units of Extent.
    public void SetMinimumSize(int width, int height)
    {
        if (!SDL_SetWindowMinimumSize(_window, width, height))
            throw new Exception($"SDL: failed to set the minimum size of the window: {Error()}");
    }

    // ADR-0163 item 3 (TASK-0404): the frame of the host while a person drags the border of the window, or null to stop.
    // On Windows the drag runs a modal loop of the system, and SDL_PollEvent does not return until the drag ends. In that
    // loop SDL sends SDL_EVENT_WINDOW_EXPOSED with data1 = 1 (a live resize) to each event watch at once, on the thread of
    // the loop. The watch runs the frame, so the layout follows the drag. Until TASK-0404 the window showed its last frame,
    // cut or with a band of no picture, until the drag ended. The process has one window, so the watch is static.
    public void FollowLiveResize(Action? frame)
    {
        if (frame is not null && s_liveFrame is null)
        {
            if (!SDL_AddEventWatch(&LiveResize, IntPtr.Zero))
                throw new Exception($"SDL: failed to add the event watch of a live resize: {Error()}");
        }
        else if (frame is null && s_liveFrame is not null)
        {
            SDL_RemoveEventWatch(&LiveResize, IntPtr.Zero);
        }

        s_liveFrame = frame;
        s_liveWindow = frame is null ? default : Id;
    }

    private static Action? s_liveFrame;
    private static SDL_WindowID s_liveWindow;
    private static bool s_inLiveFrame;

    // True for the event of a live resize of the window: an expose with data1 = 1.
    public static bool IsLiveResize(in SDL_Event sdlEvent, SDL_WindowID window)
        => sdlEvent.Type == SDL_EventType.SDL_EVENT_WINDOW_EXPOSED && sdlEvent.window.windowID == window && sdlEvent.window.data1 == 1;

    // An exception must not leave a callback of SDL, so the frame of the host keeps its own failure (see DesktopHost).
    [System.Runtime.InteropServices.UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static SDLBool LiveResize(IntPtr userdata, SDL_Event* sdlEvent)
    {
        if (sdlEvent is null || s_liveFrame is not { } frame || s_inLiveFrame || !IsLiveResize(*sdlEvent, s_liveWindow))
            return true;

        s_inLiveFrame = true;
        try
        {
            frame();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"The frame of a live resize failed: {ex.Message}");
        }
        finally
        {
            s_inLiveFrame = false;
        }

        return true;
    }

    // True while the window is minimised or has no area, so that a frame draws nothing
    // (finding V23 of the codebase review of 2026-10-17, TASK-0079).
    public bool HasNoArea
    {
        get
        {
            if ((SDL_GetWindowFlags(_window) & (SDL_WindowFlags)SDL_WINDOW_MINIMIZED) != 0)
                return true;

            var extent = Extent;
            return extent.width == 0 || extent.height == 0;
        }
    }

    // Waits until an event arrives or the limit passes. The event stays in the queue for
    // the next poll.
    public static void WaitForEvent(int limitMilliseconds)
    {
        _ = SDL_WaitEventTimeout(null, limitMilliseconds);
    }

    public VkSurfaceKHR CreateSurface(VkInstance instance)
    {
        VkSurfaceKHR surface;
        if (!SDL_Vulkan_CreateSurface(_window, (VkInstance_T*)instance.Handle, null, (VkSurfaceKHR_T**)&surface))
        {
            throw new Exception($"SDL: failed to create vulkan surface: {Error()}");
        }

        return surface;
    }
}
