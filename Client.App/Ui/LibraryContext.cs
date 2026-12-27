using System.Numerics;
using System.Runtime.InteropServices;
using Client.Core.Input;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.15 (TASK-0683): the one context of Dear ImGui of the window, with its fonts, its sizes and its input. The library keeps one
// current context for the whole process, so each public method of the window makes this context current first, and one thread only uses it.
internal sealed unsafe class LibraryContext : IDisposable
{
    private readonly nint _context;
    private readonly (nint Pointer, int Length)[] _fontData;

    // The density is the number of pixels in one unit of the window, so the atlas draws each letter at the pixels of the display.
    public LibraryContext(float framePadding, float density, AnswerCard card)
    {
        if (!UiDrawDataConverter.VertexLayoutAgrees)
            throw new InvalidOperationException("The vertex of Dear ImGui does not have the layout of UiVertex.");

        _context = ImGui.CreateContext();
        ImGui.SetCurrentContext(_context);
        var io = ImGui.GetIO();

        // No file: the layout of a panel is not a setting that the window saves.
        io.NativePtr->IniFilename = null;
        io.NativePtr->LogFilename = null;
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;

        // The atlas does not own the bytes of the fonts: this class frees them after the context.
        _fontData = [FontData("InstrumentSans.ttf"), FontData("JetBrainsMono.ttf")];
        ImFontConfigPtr font = ImGuiNative.ImFontConfig_ImFontConfig();
        font.FontDataOwnedByAtlas = false;
        font.RasterizerDensity = density > 0f && float.IsFinite(density) ? density : 1f;
        fixed (ushort* characters = Characters)
        {
            font.GlyphRanges = (nint)characters;
            io.Fonts.AddFontFromMemoryTTF(_fontData[0].Pointer, _fontData[0].Length, Theme.FontSize, font);
            Mono = io.Fonts.AddFontFromMemoryTTF(_fontData[1].Pointer, _fontData[1].Length, Theme.FontSize, font);
            Title = io.Fonts.AddFontFromMemoryTTF(_fontData[0].Pointer, _fontData[0].Length, Theme.TitleSize, font);
            WindowFrame.LoadFonts(io, _fontData[0], font, card);

            // The atlas is built here, while the ranges are pinned: the library stops the process on an atlas that is not built.
            io.Fonts.GetTexDataAsRGBA32(out nint pixels, out int width, out int height, out int bytesPerPixel);
            var rgba = new byte[width * height * bytesPerPixel];
            Marshal.Copy(pixels, rgba, 0, rgba.Length);
            Atlas = ((uint)width, (uint)height, rgba);
        }

        font.Destroy();

        Style = ImGui.GetStyle();
        Style.FramePadding = new Vector2(12f, framePadding);
        Style.ItemSpacing = new Vector2(12f, 10f);
        Style.WindowPadding = new Vector2(14f, 14f);
        Style.ScrollbarSize = 24f;
        Style.GrabMinSize = 24f;
        Style.WindowRounding = 6f;
        Style.FrameRounding = 4f;
        Theme.Apply(Style);
    }

    // The font of a value, and the font of a title.
    public ImFontPtr Mono { get; }
    public ImFontPtr Title { get; }

    // The sizes and the colours of each window.
    public ImGuiStylePtr Style { get; }

    // The atlas of the fonts as RGBA pixels, for the renderer.
    public (uint Width, uint Height, byte[] Rgba) Atlas { get; }

    public void MakeCurrent() => ImGui.SetCurrentContext(_context);

    public ImGuiIOPtr Begin(float deltaSeconds, Vector2 display, Vector2 framebufferScale)
    {
        MakeCurrent();
        var io = ImGui.GetIO();
        io.DisplaySize = display;
        io.DisplayFramebufferScale = framebufferScale;
        io.DeltaTime = deltaSeconds > 0 ? deltaSeconds : 1f / 60f;
        return io;
    }

    // Gives one sample to the library.
    public static void Give(InputSample sample)
    {
        var io = ImGui.GetIO();
        switch (sample)
        {
            case PointerSample pointer:
                io.AddMouseSourceEvent(pointer.Kind switch
                {
                    DeviceKind.Touch => ImGuiMouseSource.TouchScreen,
                    DeviceKind.Pen => ImGuiMouseSource.Pen,
                    _ => ImGuiMouseSource.Mouse,
                });
                io.AddMousePosEvent((float)pointer.X, (float)pointer.Y);
                GiveButtons(io, pointer);
                break;

            case WheelSample wheel:
                io.AddMouseWheelEvent(0f, (float)wheel.Steps);
                break;

            case KeySample key:
                io.AddKeyEvent(ImGuiKey.ModShift, (key.Modifiers & KeyModifiers.Shift) != 0);
                io.AddKeyEvent(ImGuiKey.ModCtrl, (key.Modifiers & KeyModifiers.Control) != 0);
                GiveKey(io, key);
                break;

            case TextSample text:
                io.AddInputCharactersUTF8(text.Text);
                break;

            case FocusLostSample:
                io.AddFocusEvent(false);
                break;
        }
    }

    // A command of the field opens its pad in the frame of the press of Enter, and the pad then takes the release. The library must see
    // that release too: without it the library holds Enter as down, and the next Enter of a field gives no press.
    public static void GiveRelease(KeySample release) => GiveKey(ImGui.GetIO(), release);

    // A release over a window belongs to the window, also while an item of that window is active.
    public static bool OverWindowAtRelease()
        => ImGui.IsWindowHovered(ImGuiHoveredFlags.AnyWindow | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);

    private static void GiveKey(ImGuiIOPtr io, KeySample sample)
    {
        if (Key(sample.Key) is { } key)
            io.AddKeyEvent(key, sample.Down);
    }

    // The button of a mouse, or the one button of a finger or a pen.
    private static void GiveButtons(ImGuiIOPtr io, PointerSample sample)
    {
        if (sample.Phase == PointerPhase.Cancel)
        {
            for (var button = 0; button < 3; button++)
                io.AddMouseButtonEvent(button, false);
            return;
        }

        if (sample.Phase is not (PointerPhase.Down or PointerPhase.Up))
            return;

        var down = sample.Phase == PointerPhase.Down;
        if (sample.Kind != DeviceKind.Mouse)
        {
            io.AddMouseButtonEvent(0, down);
            return;
        }

        if ((sample.Buttons & PointerButtons.Left) != 0)
            io.AddMouseButtonEvent(0, down);
        if ((sample.Buttons & PointerButtons.Right) != 0)
            io.AddMouseButtonEvent(1, down);
        if ((sample.Buttons & PointerButtons.Middle) != 0)
            io.AddMouseButtonEvent(2, down);
    }

    private static ImGuiKey? Key(InputKey key) => key switch
    {
        InputKey.ArrowLeft => ImGuiKey.LeftArrow,
        InputKey.ArrowRight => ImGuiKey.RightArrow,
        InputKey.ArrowUp => ImGuiKey.UpArrow,
        InputKey.ArrowDown => ImGuiKey.DownArrow,
        InputKey.Backspace => ImGuiKey.Backspace,
        InputKey.Delete => ImGuiKey.Delete,
        InputKey.Home => ImGuiKey.Home,
        InputKey.End => ImGuiKey.End,
        InputKey.Enter => ImGuiKey.Enter,
        InputKey.Escape => ImGuiKey.Escape,
        InputKey.Tab => ImGuiKey.Tab,
        _ => null,
    };

    // The bytes of a font of the assembly, in memory that this class frees.
    private static (nint Pointer, int Length) FontData(string name)
    {
        using var stream = typeof(LibraryContext).Assembly.GetManifestResourceStream("Client.App.Fonts." + name)
            ?? throw new InvalidOperationException($"The assembly holds no font {name}.");
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        var pointer = Marshal.AllocHGlobal(bytes.Length);
        Marshal.Copy(bytes, 0, pointer, bytes.Length);
        return (pointer, bytes.Length);
    }

    // ADR-0800 item 6: the characters of the atlas, as pairs of a first and a last character: Latin-1, then œ and Œ, the curved
    // quotes and the three dots. Dear ImGui takes Latin-1 only when a font gives no range. A zero ends the list.
    private static readonly ushort[] Characters = [0x0020, 0x00FF, 0x0152, 0x0153, 0x0192, 0x0192, 0x2018, 0x201D, 0x2026, 0x2026, 0x2192, 0x2192, 0];

    public void Dispose()
    {
        ImGui.DestroyContext(_context);
        foreach (var (pointer, _) in _fontData)
            Marshal.FreeHGlobal(pointer);
    }
}
