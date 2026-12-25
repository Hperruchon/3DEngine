using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0078 item 1 (the redesign, slice a, TASK-0246): the theme "Proposed (harmonized)" of the design system of the
// owner (tokens.json, theme "proposed"): cool structure, warm attention, and a casing for the marks of the viewport. The
// theme changes colours only; each size and each place of a control stays (no change of layout).
// ADR-0108 (phase R18a, TASK-0332): the look of the render "mix": an almost black ground, and thin outlined controls with
// no fill; a hover and a press give a light fill of the accent. Until TASK-0332 the ground was a cool grey and each
// control had a filled blue ground.
internal static class Theme
{
    // The colours of the panels that the theme changes from the dark style of Dear ImGui, as the tokens give them.
    internal static readonly (ImGuiCol Slot, uint Rgba)[] Chrome =
    [
        (ImGuiCol.TextDisabled, 0x8A939FFF),   // chrome-text-disabled
        (ImGuiCol.WindowBg, 0x0B1219F0),       // chrome-window, alpha 0.94, a step above the ground of ADR-0108
        (ImGuiCol.PopupBg, 0x10171EF0),        // chrome-popup
        (ImGuiCol.Border, 0x4A7480FF),         // ADR-0108 item 2: the outline of a control, 3.8:1 on the ground
        (ImGuiCol.TitleBg, 0x05090DFF),        // chrome-title
        (ImGuiCol.ScrollbarGrab, 0x464E58FF),  // chrome-scrollbar-grab
        (ImGuiCol.Button, 0x30EAFF00),         // ADR-0108 item 2: no fill at rest
        (ImGuiCol.ButtonHovered, 0x30EAFF29),  // the accent at alpha 0.16
        (ImGuiCol.ButtonActive, 0x30EAFF52),   // the accent at alpha 0.32
        (ImGuiCol.FrameBg, 0x30EAFF00),        // a field has no fill at rest
        (ImGuiCol.FrameBgHovered, 0x30EAFF1F), // the accent at alpha 0.12
        (ImGuiCol.FrameBgActive, 0x30EAFF33),  // the accent at alpha 0.20
        (ImGuiCol.CheckMark, 0x30EAFFFF),      // the accent
    ];

    // ADR-0108 item 1: the clear of the scene, the almost black ground of the render, as bytes, so that a test compares the
    // bytes of a picture. Until TASK-0332 it was viewport-clear #3f4955 of ADR-0078.
    internal static readonly (byte R, byte G, byte B) Clear = (0x07, 0x0D, 0x14);

    // ADR-0186 item 1 (phase R18p, TASK-0458): the soft light of the render behind the scene. The ground goes from the colour
    // of a corner to the colour of the middle; ground.frag draws it, and GroundAt gives the same colour for a test. Clear stays
    // the colour of a plate and of the clear under the ground. Until TASK-0458 the whole ground was Clear.
    internal static readonly (byte R, byte G, byte B) GroundMiddle = (0x0A, 0x1A, 0x28);
    internal static readonly (byte R, byte G, byte B) GroundCorner = (0x03, 0x06, 0x0B);

    // ADR-0186 item 1: the colour of the ground at the pixel (column, row) of a target of width by height, as ground.frag
    // computes it in floats at the centre of the pixel, and as a target of 8 bits rounds it.
    internal static (byte R, byte G, byte B) GroundAt(int column, int row, int width, int height)
    {
        var (halfX, halfY) = (width * 0.5f, height * 0.5f);
        var (x, y) = (column + 0.5f - halfX, row + 0.5f - halfY);
        var s = ((x * x) + (y * y)) / ((halfX * halfX) + (halfY * halfY));
        static byte Channel(byte corner, byte middle, float s)
        {
            var (c, m) = (corner / 255f, middle / 255f);
            return (byte)Math.Round((c + ((1f - s) * (m - c))) * 255f);
        }

        return (Channel(GroundCorner.R, GroundMiddle.R, s), Channel(GroundCorner.G, GroundMiddle.G, s), Channel(GroundCorner.B, GroundMiddle.B, s));
    }

    // ADR-0186 item 2: a colour of the ground as the push block of the pipeline of the ground reads it, from 0 to 1.
    internal static Vector3 GroundVector((byte R, byte G, byte B) colour) => new(colour.R / 255f, colour.G / 255f, colour.B / 255f);

    // The marks of the viewport, as ImGui packs a colour (alpha, blue, green, red).
    internal const uint OtherSketch = 0xFFB8ACA3;   // sketch-other #a3acb8
    internal const uint Reference = 0xFF5690B9;     // sketch-reference #b99056
    internal const uint Snap = 0xFFD56CED;          // sketch-snap #ed6cd5
    internal const uint Casing = 0xFF16100B;        // sketch-casing #0b1016

    // ADR-0108 items 2 and 5, as ImGui packs a colour: the accent of a control (an icon, the mark of the tool in use), and
    // the colour of the state "correct".
    internal const uint Accent = 0xFFFFEA30;        // #30eaff
    internal const uint Correct = 0xFFBFF48C;       // #8cf4bf

    // ADR-0601: the sign of an answer that is refused, or of a line that fails, #ff8d84 of the accepted mock-up.
    internal const uint Refused = 0xFF848DFF;

    // ADR-0229 item 1 (phase R49, TASK-0541): the quiet colour of a part of the state, chrome-text-disabled #8a939f of Chrome.
    internal const uint Quiet = 0xFF9F938A;

    // ADR-0108 item 2: the width of the outline of a control, and of the mark of the tool in use.
    internal const float OutlineWidth = 1f;
    internal const float InUseWidth = 2.5f;

    // ADR-0166 item 3 (phase R30a, TASK-0406): the light paper of the lines of a flat view, and the ink of its lines.
    internal const uint Paper = 0xFFEBF0F2;         // #f2f0eb
    internal const uint Ink = 0xFF261F1A;           // #1a1f26

    // stroke-casing: the width of the casing on each side of a mark.
    internal const float CasingWidth = 2f;

    // Sets the colours of the theme on the style of a context.
    public static void Apply(ImGuiStylePtr style)
    {
        foreach (var (slot, rgba) in Chrome)
            style.Colors[(int)slot] = Vector(rgba);
        // ADR-0108 item 2: each field and each button of a window has its outline.
        style.FrameBorderSize = OutlineWidth;
    }

    // ADR-0108 item 2: the ground under a text that lies over the scene, as ImGui packs a colour, so the text reads over a
    // body.
    internal static uint Plate(float alpha) => ((uint)(alpha * 255f) << 24) | ((uint)Clear.B << 16) | ((uint)Clear.G << 8) | Clear.R;

    // ADR-0078 item 2 (TASK-0246): a mark of the viewport over a dark casing of 2 pixels on each side, so that it holds
    // its contrast on each face and on the clear.
    internal static void Cased(ImDrawListPtr list, Vector2 a, Vector2 b, uint colour, float width)
    {
        list.AddLine(a, b, Casing, width + (2 * CasingWidth));
        list.AddLine(a, b, colour, width);
    }

    internal static Vector4 Vector(uint rgba)
        => new(((rgba >> 24) & 0xFF) / 255f, ((rgba >> 16) & 0xFF) / 255f, ((rgba >> 8) & 0xFF) / 255f, (rgba & 0xFF) / 255f);
}
