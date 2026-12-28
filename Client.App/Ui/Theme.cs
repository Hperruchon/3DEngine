using System.Numerics;
using Design.Values;
using System.Text.RegularExpressions;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0078 item 1 (the redesign, slice a, TASK-0246): the theme "Proposed (harmonized)" of the design system of the
// owner (tokens.json, theme "proposed"): cool structure, warm attention, and a casing for the marks of the viewport. The
// theme changes colours only; each size and each place of a control stays (no change of layout).
// ADR-0108 (phase R18a, TASK-0332): the look of the render "mix": an almost black ground, and thin outlined controls with
// no fill; a hover and a press give a light fill of the accent. Until TASK-0332 the ground was a cool grey and each
// control had a filled blue ground.
internal static partial class Theme
{
    // The size of a text and of a title.
    public const float FontSize = 26f, TitleSize = 34f;

    // A size on the part: the padding of its text in the pill, the gap from the edge to its line, and how far a short line goes past.
    public static readonly Vector2 PillPadding = new(10f, 5f);
    public const float LineGap = 4f, LinePast = 6f;

    // The half of the extent of a pill along a unit direction.
    public static float HalfPill(Vector2 pill, Vector2 direction) => ((Math.Abs(direction.X) * pill.X) + (Math.Abs(direction.Y) * pill.Y)) / 2f;

    // The amber of a value that waits and of a proposal.
    internal const uint Amber = 0xFF40A0FF;

    // The arrow of a change. The atlas of the fonts holds the glyphs of Latin-1 only, so the window draws
    // the arrow as a line and a head, in the width of the text "->".
    internal const string Arrow = "→";

    private static float ArrowWidth(ImFontPtr font, float size) => font.CalcTextSizeA(size, float.MaxValue, 0f, "->").X;

    // The width of a text with arrows, in the font at the size.
    internal static float ArrowTextWidth(ImFontPtr font, float size, string text)
    {
        var parts = text.Split(Arrow);
        return parts.Sum(part => font.CalcTextSizeA(size, float.MaxValue, 0f, part).X) + ((parts.Length - 1) * ArrowWidth(font, size));
    }

    // The reason of a refusal, as the engine and the language files give it. Its arguments can hold the name of a file.
    internal static void Refusal(string reason) => ImGui.TextWrapped(reason);

    // A text with arrows on a draw list: each part as a text, and each arrow as a line with a head at the middle of the line.
    internal static void ArrowText(ImDrawListPtr list, ImFontPtr font, float size, Vector2 at, uint colour, string text)
    {
        var parts = text.Split(Arrow);
        var x = at.X;
        var arrow = ArrowWidth(font, size);
        for (var i = 0; i < parts.Length; i++)
        {
            list.AddText(font, size, new Vector2(x, at.Y), colour, parts[i]);
            x += font.CalcTextSizeA(size, float.MaxValue, 0f, parts[i]).X;
            if (i == parts.Length - 1)
                break;
            var (from, to, y) = (x + (arrow * 0.15f), x + (arrow * 0.85f), at.Y + (size * 0.55f));
            var head = size * 0.2f;
            list.AddLine(new Vector2(from, y), new Vector2(to, y), colour, 1.5f);
            list.AddLine(new Vector2(to - head, y - head), new Vector2(to, y), colour, 1.5f);
            list.AddLine(new Vector2(to - head, y + head), new Vector2(to, y), colour, 1.5f);
            x += arrow;
        }
    }

    // One line of a menu of the bars.
    internal readonly record struct MenuLine(string Item, string Icon, string Name, bool On, bool Waits = false);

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
    // of a corner to the colour of the middle; ground.frag draws it. Clear stays
    // the colour of a plate and of the clear under the ground. Until TASK-0458 the whole ground was Clear.
    internal static readonly (byte R, byte G, byte B) GroundMiddle = (0x0A, 0x1A, 0x28);
    internal static readonly (byte R, byte G, byte B) GroundCorner = (0x03, 0x06, 0x0B);

    // ADR-0838 (row B7.12): the floor under the parts, in the sun and in the shadow. Its light ends softly in the ground.
    internal static readonly (byte R, byte G, byte B) FloorLit = (0x1C, 0x36, 0x4A);
    internal static readonly (byte R, byte G, byte B) FloorShade = (0x04, 0x0A, 0x11);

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
    internal const uint Wrong = 0xFF5C5CE8;         // #e85c5c
    internal const uint Correct = 0xFFBFF48C;       // #8cf4bf

    // ADR-0601: the sign of an answer that is refused, or of a line that fails, #ff8d84 of the accepted mock-up.
    internal const uint Refused = 0xFF848DFF;

    // ADR-0229 item 1 (phase R49, TASK-0541): the quiet colour of a part of the state, chrome-text-disabled #8a939f of Chrome.
    internal const uint Quiet = 0xFF9F938A;

    // ADR-0108 item 2: the width of the outline of a control.
    internal const float OutlineWidth = 1f;

    // ADR-0166 item 3 (phase R30a, TASK-0406): the light paper of the lines of a flat view, and the ink of its lines.
    internal const uint Paper = 0xFFEBF0F2;         // #f2f0eb
    internal const uint Ink = 0xFF261F1A;           // #1a1f26

    // stroke-casing: the width of the casing on each side of a mark.
    internal const float CasingWidth = 2f;

    // The text with its own line breaks. ImGui may cut after a comma or a point, so also inside a number, and between a number and its unit (TASK-1689).
    public static string Lines(string text, float room) => Lines(text, room, part => ImGui.CalcTextSize(part).X);

    internal static string Lines(string text, float room, Func<string, float> width)
    {
        if (!InNumber().IsMatch(text))
            return text;
        var lines = new List<string>();
        foreach (var one in BeforeUnit().Replace(text, "\u00a0").Split('\n'))
        {
            var line = string.Empty;
            foreach (var word in one.Split(' '))
            {
                if (line.Length > 0 && width($"{line} {word}") > room)
                {
                    lines.Add(line);
                    line = word;
                }
                else
                {
                    line = line.Length == 0 ? word : $"{line} {word}";
                }
            }

            lines.Add(line);
        }

        return string.Join('\n', lines);
    }

    [GeneratedRegex(@"\d[.,]\d")]
    private static partial Regex InNumber();

    // A short word after a number is its unit: "59,3 A", "12 mm".
    [GeneratedRegex(@"(?<=\d) (?=(?:[munkM]?[mAVWNsgJ]|[mc]m|m?Ah|N·?m{1,2}|MPa|ohm|min|tr/min|kg|°C?|%)(?![\p{L}\d]))")]
    private static partial Regex BeforeUnit();

    // The text of a message, on more than one line, then its code. The refusals of a file still hold texts of the old places of
    // Design.Tests/Governance/window-text-known-places.txt (PhoneFiles, ProjectFiles, SheetExports, StlOpening).
    public static void Wrapped(string text, string code = "")
    {
        ImGui.PushTextWrapPos(0f);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
        if (code.Length > 0)
            ImGui.TextDisabled(code);
    }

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

    // An arrow of a force on the drawing.
    internal static void ForceArrow(ImDrawListPtr list, Vector2 tail, Vector2 head)
    {
        const float size = 11f;
        var way = head - tail;
        way = way.Length() > 1f ? Vector2.Normalize(way) : Vector2.UnitY;
        var side = new Vector2(-way.Y, way.X);
        var back = head - (way * size);
        Cased(list, tail, back, Accent, 2.5f);
        list.AddTriangleFilled(head + (way * 2f), back + (side * (size * 0.6f)) - (way * 1.5f), back - (side * (size * 0.6f)) - (way * 1.5f), Casing);
        list.AddTriangleFilled(head, back + (side * (size * 0.5f)), back - (side * (size * 0.5f)), Accent);
    }

    // ADR-0078 item 2 (TASK-0246): a mark of the viewport over a dark casing of 2 pixels on each side, so that it holds
    // its contrast on each face and on the clear.
    internal static void Cased(ImDrawListPtr list, Vector2 a, Vector2 b, uint colour, float width)
    {
        list.AddLine(a, b, Casing, width + (2 * CasingWidth));
        list.AddLine(a, b, colour, width);
    }

    // The sign of a word: a check mark for good, a cross for refused, and "?" for the others. The fonts of the window have no check mark and
    // no cross, so the signs are lines.
    internal static void Mark(ImDrawListPtr list, bool? good, Vector2 at, float size, uint colour)
    {
        if (good is null)
        {
            list.AddText(at + new Vector2(size * 0.25f, -2f), colour, "?");
            return;
        }

        var (a, b, c, d) = good.Value ? (new Vector2(0f, size * 0.55f), new Vector2(size * 0.38f, size * 0.9f), new Vector2(size * 0.38f, size * 0.9f), new Vector2(size, size * 0.1f))
            : (Vector2.Zero, new Vector2(size, size), new Vector2(0f, size), new Vector2(size, 0f));
        list.AddLine(at + a, at + b, colour, 2f);
        list.AddLine(at + c, at + d, colour, 2f);
    }

    internal static Vector4 Vector(uint rgba)
        => new(((rgba >> 24) & 0xFF) / 255f, ((rgba >> 16) & 0xFF) / 255f, ((rgba >> 8) & 0xFF) / 255f, (rgba & 0xFF) / 255f);

    // Row B2.7 (TASK-0672): the colours of the bars and of their menus, as the accepted mock-up of docs/design/mock-up gives them.
    internal const uint Bar = 0xF2311D0F;           // #0f1d31
    internal const uint BarRaised = 0xFF452B18;     // #182b45, a control under the pointer
    internal const uint BarLine = 0xFF60412A;       // #2a4160
    internal const uint BarText = 0xFFFBF2EA;       // #eaf2fb
    internal const uint BarQuiet = 0xFFD4BDA9;      // #a9bdd4
    internal const uint BarGreen = 0xFFB0E67B;      // #7be6b0, checks that all ran and that all gave "good"
    internal const uint BarRed = 0xFF8A8FFF;        // #ff8f8a, a thing that does not hold
    internal const uint OnAccent = 0xFF2A2204;      // #04222a, a text on the accent
    internal const uint Shade = 0x66000000;

    // The sizes of the text of the bars, and their fonts, which WindowFrame loads after the font of the answer card.
    internal const float BarSize = 18f;
    internal const float LabelSize = 14f;
    internal const int BarFontIndex = 4;

    internal static ImFontPtr BarFont => ImGui.GetIO().Fonts.Fonts[BarFontIndex];

    internal static ImFontPtr LabelFont => ImGui.GetIO().Fonts.Fonts[BarFontIndex + 1];

    // The least side of a target of a finger, and of a pointer.
    internal const float Finger = 48f;
    internal const float Pointer = 38f;
    internal const float ScrollBar = 8f;

    // A phone, or a window as small: the spaces are at the bottom, and a menu is a sheet.
    internal static bool Small(Vector2 display) => display.X <= 860f || display.Y < 480f;

    // A phone on its side: the spaces and the tools share one line.
    internal static bool Low(Vector2 display) => display.Y < 480f;

    internal const ImGuiWindowFlags BarFlags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings
        | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoCollapse;

    // A window of the bars at a place. ImGui.End closes it.
    internal static Vector4 BeginBar(string id, Vector2 at, Vector2 size, float rounding, uint fill = Bar, float padding = 0f, bool front = false)
    {
        ImGui.SetNextWindowPos(at, ImGuiCond.Always);
        ImGui.SetNextWindowSize(size, ImGuiCond.Always);
        if (front)
            ImGui.SetNextWindowFocus();
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(padding, padding));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, rounding);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.One);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, fill);
        ImGui.Begin(id, front || fill == Shade ? BarFlags : BarFlags | ImGuiWindowFlags.NoFocusOnAppearing);
        ImGui.PopStyleColor();
        ImGui.PopStyleVar(4);
        return new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
    }

    // The dark ground under an open menu takes each press beside the menu. True when a press closes the menu.
    internal static bool Beside(string id, Vector2 display, bool fresh)
    {
        BeginBar(id, Vector2.Zero, display, 0f, Shade, front: fresh);
        ImGui.SetCursorScreenPos(Vector2.Zero);
        var pressed = ImGui.InvisibleButton("beside", display);
        ImGui.End();
        return pressed && !fresh;
    }

    // The top of a text on its plate that meets no obstacle: first above, then below when the top of the display is in the way.
    internal static float FreeHeight(Vector2 corner, Vector2 size, IReadOnlyList<Vector4> obstacles)
    {
        List<Vector4> Met(float y) => [.. obstacles.Where(box => corner.X - 6f < box.Z && box.X < corner.X + size.X + 6f && y - 2f < box.W && box.Y < y + size.Y + 2f)];
        foreach (var up in new[] { true, false })
        {
            var y = corner.Y;
            for (var i = 0; i <= obstacles.Count && y - 2f >= 0f; i++)
            {
                var met = Met(y);
                if (met.Count == 0)
                    return y;
                y = up ? met.Min(box => box.Y) - 8f - size.Y : met.Max(box => box.W) + 8f;
            }
        }

        return corner.Y;
    }

    // The free place of a band of this height beside the card, or over a card that takes the bottom of a narrow window.
    internal static Vector4 Room(Vector4 free, Vector4? card, float height)
    {
        const float gap = 12f;
        if (card is { } box && box.Z - box.X > (free.Z - free.X) / 2f && box.Y > (free.Y + free.W) / 2f)
            free.W = free.Y + height + 8f;
        else if (card is { } side && side.X < free.Z && side.Z > free.X && side.W > free.W - height && side.Y < free.W)
        {
            if (side.X + side.Z > free.X + free.Z)
                free.Z = side.X - gap;
            else
                free.X = side.Z + gap;
        }

        return free;
    }

    internal static bool Within(Vector4 box, double x, double y) => x >= box.X && x < box.Z && y >= box.Y && y < box.W;

    // A control of a bar: a press on its box. The ground shows the pointer over it.
    internal static bool Press(string item, Vector2 at, Vector2 size, IDictionary<string, Vector4> items, float rounding = 9f)
    {
        ImGui.SetCursorScreenPos(at);
        var pressed = ImGui.InvisibleButton(item, size);
        items[item] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
        if (ImGui.IsItemHovered())
            ImGui.GetWindowDrawList().AddRectFilled(at, at + size, BarRaised, rounding);
        return pressed;
    }

    // A round control with an icon. Its name shows under the pointer; a phone gives the name in its menu.
    internal static bool Round(string item, string icon, string name, Vector2 at, float side, bool on, IDictionary<string, Vector4> items, bool waits = false)
    {
        var pressed = Press(item, at, new Vector2(side, side), items, side / 2f);
        if (ImGui.IsItemHovered() && ImGui.GetIO().MouseSource == ImGuiMouseSource.Mouse)
        {
            ImGui.PushFont(BarFont);
            ImGui.SetTooltip(name.Replace("%", "%%"));
            ImGui.PopFont();
        }

        Icon(ImGui.GetWindowDrawList(), icon, at + new Vector2(side / 2f, side / 2f), 22f, on ? Accent : waits ? BarQuiet : BarText);
        return pressed;
    }

    // A line of a menu: an icon, a name, and a mark for a thing that is on.
    internal static bool Line(string item, string icon, string name, Vector2 at, Vector2 size, uint colour, bool on, IDictionary<string, Vector4> items)
    {
        var pressed = Press(item, at, size, items);
        var list = ImGui.GetWindowDrawList();
        var middle = at.Y + (size.Y / 2f);
        Icon(list, icon, new Vector2(at.X + 22f, middle), 20f, on ? Accent : colour);
        ImGui.PushFont(BarFont);
        list.AddText(new Vector2(at.X + 44f, middle - (ImGui.GetTextLineHeight() / 2f)), colour, Fit(name, size.X - 52f - (on ? 28f : 0f)));
        ImGui.PopFont();
        if (on)
            Icon(list, "check", new Vector2(at.X + size.X - 20f, middle), 18f, Accent);
        return pressed;
    }

    // A menu of the bars over the scene: the index of the chosen line, -2 after a press beside it, or -1.
    internal static int Menu(string id, Vector2 at, float width, float room, float least, IReadOnlyList<MenuLine> lines, Vector2 display, bool fresh, IDictionary<string, Vector4> items)
    {
        if (Beside(id + "##Shade", display, fresh))
            return -2;
        var height = MathF.Min(room, (lines.Count * least) + 12f);
        BeginBar(id, at, new Vector2(width, height), 12f, Bar | 0xFF000000, front: fresh);
        ImGui.SetCursorScreenPos(at + new Vector2(6f, 6f));
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, ScrollBar);
        ImGui.BeginChild("lines", new Vector2(width - 12f, height - 12f));
        var moved = Scroll();
        var (top, chosen) = (ImGui.GetWindowPos() - new Vector2(0f, ImGui.GetScrollY()), -1);
        for (var i = 0; i < lines.Count; i++)
        {
            if (Line(lines[i].Item, lines[i].Icon, lines[i].Name, top + new Vector2(0f, i * least), new Vector2(width - 12f, least), lines[i].Waits ? BarQuiet : BarText, lines[i].On, items) && !moved && !fresh)
                chosen = i;
            // A line under the edge of the menu is no control until a scroll shows it.
            var box = items[lines[i].Item];
            var (from, to) = (MathF.Max(box.Y, at.Y + 6f), MathF.Min(box.W, at.Y + height - 6f));
            if (to - from < least / 2f)
                items.Remove(lines[i].Item);
            else
                items[lines[i].Item] = box with { Y = from, W = to };
        }

        ImGui.EndChild();
        ImGui.PopStyleVar();
        ImGui.End();
        return chosen;
    }

    // One part of a bar on the ground of the scene: round at the left, at the right, or at no side.
    internal static void Ground(Vector2 at, Vector2 size, bool left, bool right)
    {
        var corners = (left ? ImDrawFlags.RoundCornersLeft : 0) | (right ? ImDrawFlags.RoundCornersRight : 0);
        ImGui.GetWindowDrawList().AddRectFilled(at, at + size, Bar, 12f, corners == 0 ? ImDrawFlags.RoundCornersNone : corners);
    }

    // The width of a button with this label.
    internal static float ButtonWidth(string label) => ImGui.CalcTextSize(label, true).X + (2f * ImGui.GetStyle().FramePadding.X);

    // The width of a check box with this label: the box, the inner spacing and the text.
    internal static float CheckboxWidth(string label) => ImGui.GetFrameHeight() + ImGui.GetStyle().ItemInnerSpacing.X + ImGui.CalcTextSize(label, true).X;

    // The next item stays on the line when it fits, else it starts a new line, so no item goes past the right edge.
    internal static void SameLineIfFits(float width)
    {
        ImGui.SameLine();
        if (ImGui.GetContentRegionAvail().X < width)
            ImGui.NewLine();
    }

    // The widths in pixels of a visible and of a hidden line, and the dash of a hidden line (ADR-0166, item 3).
    internal const float VisibleLineWidth = 2f, HiddenLineWidth = 1f, HiddenDashOn = 6f, HiddenDashOff = 4f;

    // A finger moves the lines of a list as it moves a page. True while it moved them: the release then opens no line.
    internal static bool Scroll()
    {
        var io = ImGui.GetIO();
        var moved = io.MouseDragMaxDistanceSqr[0] > 64f;
        if (moved && ImGui.IsMouseDown(ImGuiMouseButton.Left) && ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))
            ImGui.SetScrollY(ImGui.GetScrollY() - io.MouseDelta.Y);
        return moved;
    }

    // The text in the present font, cut with three dots when it is wider than the room.
    internal static string Fit(string text, float room)
    {
        if (ImGui.CalcTextSize(text).X <= room)
            return text;
        for (var length = text.Length - 1; length > 0; length--)
        {
            var cut = text[..length].TrimEnd() + "…";
            if (ImGui.CalcTextSize(cut).X <= room)
                return cut;
        }

        return string.Empty;
    }

    // The icons of the mock-up on a grid of 24: lines of points, and "o" for a circle with its centre and its radius.
    private static readonly Dictionary<string, string> Icons = new()
    {
        ["light"] = "o12,12,4|12,2 12,5|12,19 12,22|2,12 5,12|19,12 22,12|5,5 7,7|17,17 19,19|5,19 7,17|17,7 19,5",
        ["plug"] = "9,3 9,8|15,3 15,8|6,8 18,8 18,12 16,15 8,15 6,12 6,8|12,15 12,21",
        ["back"] = "15,5 8,12 15,19",
        ["motor"] = "4,7 15,7 15,17 4,17 4,7|15,12 21,12|7,17 7,20|12,17 12,20",
        ["spring"] = "12,3 12,5 17,6.5 7,9 17,11.5 7,14 17,16.5 12,18.5 12,21|7,3 17,3|7,21 17,21",
        ["gear"] = "o 12,12,5.5|12,3 12,6.5|12,17.5 12,21|3,12 6.5,12|17.5,12 21,12|5.6,5.6 8.1,8.1|15.9,15.9 18.4,18.4|18.4,5.6 15.9,8.1|8.1,15.9 5.6,18.4|o 12,12,1.8",
        ["parts"] = "12,3 20,7.5 20,16.5 12,21 4,16.5 4,7.5 12,3|4,7.5 12,12 20,7.5|12,12 12,21",
        ["frame"] = "4,9 4,4 9,4|15,4 20,4 20,9|20,15 20,20 15,20|9,20 4,20 4,15",
        ["undo"] = "9,6 4,11 9,16|4,11 14,11 17.5,12.5 19,16 17.5,19.5 14,21 11,21",
        ["redo"] = "15,6 20,11 15,16|20,11 10,11 6.5,12.5 5,16 6.5,19.5 10,21 13,21",
        ["settings"] = "4,7 13,7|17,7 20,7|4,17 7,17|11,17 20,17|o15,7,2|o9,17,2",
        ["more"] = "o12,5,1|o12,12,1|o12,19,1",
        ["views"] = "3,12 7,7.5 12,6 17,7.5 21,12 17,16.5 12,18 7,16.5 3,12|o12,12,3",
        ["sizes"] = "4,7 4,17|20,7 20,17|4,12 20,12|7,9 4,12 7,15|17,9 20,12 17,15",
        ["joints"] = "o6,18,3|o18,6,3|8,16 16,8",
        ["alone"] = "8,8 16,8 16,16 8,16 8,8|3,6 3,3 6,3|18,3 21,3 21,6|21,18 21,21 18,21|6,21 3,21 3,18",
        ["draw"] = "4,20 5,15 16,4 20,8 9,19 4,20|14,6 18,10",
        ["assemble"] = "4,4 13,4 13,9 9,9 9,13 4,13 4,4|20,20 11,20 11,15 15,15 15,11 20,11 20,20",
        ["animate"] = "7,4 20,12 7,20 7,4",
        ["pause"] = "9,5 9,19|15,5 15,19",
        ["up"] = "6,15 12,9 18,15",
        ["down"] = "6,9 12,15 18,9",
        ["check"] = "4,12 9,17 20,6",
        ["make"] = "4,20 4,10 9,13 9,10 14,13 14,4 20,4 20,20 4,20",
        ["rectangle"] = "4,6 20,6 20,18 4,18 4,6",
        ["circle"] = "o12,12,8|o12,12,0.6",
        ["extrude"] = "5,17 12,20 19,17 12,14 5,17|12,11 12,3|9,6 12,3 15,6",
        // Row S11.3: a ball in its cup, and an arrow both ways through a ring.
        ["ball"] = "o12,8,5|5,10 6,15 9,18.5 12,19.5 15,18.5 18,15 19,10",
        ["turning-slide"] = "o12,12,5|12,2 12,22|9.5,4.5 12,2 14.5,4.5|9.5,19.5 12,22 14.5,19.5",
        ["pull"] = "4,19 8,17 12,10 16,17 20,19|12,8 12,3|9.5,5.5 12,3 14.5,5.5",
        ["line"] = "5,19 19,5|o5,19,1.6|o19,5,1.6",
        ["arc"] = "4,18 5,12 9,7 15,5 20,6|o4,18,1.6|o20,6,1.6",
        ["point"] = "o12,12,2.5|12,3 12,7|12,17 12,21|3,12 7,12|17,12 21,12",
        ["choose"] = "6,3 18,12 12.5,13.5 10,19 6,3",
        ["plane"] = "7,6 21,6 17,18 3,18 7,6",
        ["shape"] = "12,3 20,7.5 20,16.5 12,21 4,16.5 4,7.5 12,3|4,7.5 12,12 20,7.5|12,12 12,21",
        ["cylinder"] = "5,6 8,4 12,3.4 16,4 19,6 16,8 12,8.6 8,8 5,6|5,6 5,18 8,20 12,20.6 16,20 19,18 19,6",
        ["cone"] = "12,3 4,18 8,20.3 12,21 16,20.3 20,18 12,3|4,18 8,16.5 12,16 16,16.5 20,18",
        ["sphere"] = "o12,12,9|3,12 7,14.5 12,15.3 17,14.5 21,12",
        ["torus"] = "2.5,12 5,8 12,6 19,8 21.5,12 19,16 12,18 5,16 2.5,12|8,12 12,10.6 16,12 12,13.4 8,12",
        ["repeat"] = "3,15 8,15 8,20 3,20 3,15|10,10 15,10 15,15 10,15 10,10|17,5 22,5 22,10 17,10 17,5",
        ["drill"] = "4,8 12,4 20,8 20,16 12,20 4,16 4,8|8.5,11 12,9.5 15.5,11 12,12.5 8.5,11",
        ["picture"] = "3,5 21,5 21,19 3,19 3,5|3,16 9,10 14,15 17,12 21,16|o16,8.5,1.4",
        ["round"] = "4,20 4,11 5.8,7.2 9.2,5 13,4 20,4|4,4 4,4.1",
        ["hollow"] = "3,6 3,20 21,20 21,6 17,6 17,16 7,16 7,6 3,6",
        ["lid"] = "3,9 3,20 17,20 17,9|7,5 21,5 21,8 7,8 7,5",
        ["tongue"] = "3,21 3,12 8,12 8,6 14,6 14,12 21,12 21,21 3,21|3,8 3,3 21,3 21,8 17,8",
        ["join"] = "4,4 15,4 15,15 4,15 4,4|9,9 20,9 20,20 9,20 9,9",
        ["place"] = "12,3 12,21|3,12 21,12|9.5,5.5 12,3 14.5,5.5|9.5,18.5 12,21 14.5,18.5|5.5,9.5 3,12 5.5,14.5|18.5,9.5 21,12 18.5,14.5",
        ["function"] = "3,5 9,5 9,19 3,19|21,8 13,8 13,16 21,16|9,12 13,12",
        ["pivot"] = "o12,12,3|5,7 8,4.8 12,4 16,4.8 19,7|19,3 19,7 15,7",
        ["fix"] = "7,11 17,11 17,20 7,20 7,11|9,11 9,7 10.5,4.6 12,4 13.5,4.6 15,7 15,11",
        ["turn"] = "19,12 17.5,16.5 12,19 6.5,16.5 5,12 6.5,7.5 12,5 17,7.5|17.5,3 17.5,8 12.5,8",
        ["hide"] = "3,12 7,7.5 12,6 17,7.5 21,12 17,16.5 12,18 7,16.5 3,12|4,20 20,4",
        ["remove"] = "4,7 20,7|9,7 9,4 15,4 15,7|6,7 7,20 17,20 18,7|10,11 10,16|14,11 14,16",
        ["name"] = "4,6 20,6|12,6 12,19|4,6 4,9|20,6 20,9|9,19 15,19",
        ["balance"] = "3,20 21,20|7,20 12,8 17,20|o 12,5,2|12,11 12,17",
        ["strength"] = "3,8 21,8|3,8 6,13 12,15 18,13 21,8|12,3 12,6|3,20 21,20",
        ["export"] = "12,15 12,3|8,7 12,3 16,7|4,14 4,20 20,20 20,14",
        ["import"] = "12,3 12,15|8,11 12,15 16,11|4,14 4,20 20,20 20,14",
        ["sheet"] = "4,4 20,4 20,20 4,20 4,4|8,8 16,8 16,13 8,13 8,8|8,16.5 16,16.5",
        ["open"] = "3,19 3,5 9,5 11,8 20,8 20,11|3,19 7,11 22,11 18,19 3,19",
        ["save"] = "4,4 17,4 20,7 20,20 4,20 4,4|8,4 8,9 15,9 15,4|8,20 8,14 16,14 16,20",
        ["cut"] = "4,4 20,4 20,20 4,20 4,4|12,2 12,22|4,10 8,6|4,16 10,10|7,19 11,15",
        ["lines"] = "4,18 4,9 12,5 20,9 20,18 4,18|4,9 12,12 20,9",
        ["palette"] = "12,3 7,4 4,8 3,12 4,16 7,20 12,21 14,20 14,17 16,15 20,15 21,12 20,8 17,4 12,3|o8,9,1.4|o12,7,1.4|o16,9,1.4|o7.5,14,1.4",
        ["plus"] = "12,5 12,19|5,12 19,12",
        ["close"] = "6,6 18,18|18,6 6,18",
        ["search"] = "o10.5,10.5,6.5|15.5,15.5 21,21",
        ["finish"] = "4,12 9,17 20,6",
        ["rows"] = "4,6 20,6|4,12 20,12|4,18 20,18",
    };

    internal static void Icon(ImDrawListPtr list, string name, Vector2 centre, float size, uint colour)
    {
        var scale = size / 24f;
        var width = MathF.Max(1.5f, size / 13f);
        foreach (var part in Icons[name].Split('|'))
        {
            if (part[0] == 'o')
            {
                var circle = Numbers(part[1..]);
                var (at, radius) = (centre + (new Vector2(circle[0] - 12f, circle[1] - 12f) * scale), circle[2] * scale);
                if (circle[2] <= 1.4f)
                    list.AddCircleFilled(at, MathF.Max(radius, 1.6f), colour);
                else
                    list.AddCircle(at, radius, colour, 0, width);
                continue;
            }

            foreach (var point in part.Split(' '))
            {
                var at = Numbers(point);
                list.PathLineTo(centre + (new Vector2(at[0] - 12f, at[1] - 12f) * scale));
            }

            list.PathStroke(colour, ImDrawFlags.None, width);
        }
    }

    private static float[] Numbers(string text) => [.. text.Split(',').Select(number => float.Parse(number, System.Globalization.CultureInfo.InvariantCulture))];

    // The parts of a card, such as « Caméra et lumière » and « Couleur ».
    internal const ImGuiWindowFlags CardFlags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

    internal static bool CardButton(string item, string text, Vector2 size, bool on, IDictionary<string, Vector4> items)
    {
        CardFit(text, size.X - (2f * ImGui.GetStyle().FramePadding.X));
        if (on)
            ImGui.PushStyleColor(ImGuiCol.Button, ImGui.ColorConvertU32ToFloat4(Theme.Accent) with { W = 0.3f });
        var pressed = ImGui.Button(text + "###" + item, size);
        if (on)
            ImGui.PopStyleColor();
        CardKeep(item, items);
        return pressed;
    }

    internal static void CardHint(string text, float room)
    {
        CardFit(text, room);
        ImGui.TextUnformatted(text);
    }

    // The largest letters that keep the text whole.
    internal static void CardFit(string text, float room)
    {
        ImGui.SetWindowFontScale(1f);
        ImGui.SetWindowFontScale(Math.Clamp(room / Math.Max(ImGui.CalcTextSize(text).X, 1f), 0.55f, 0.8f));
    }

    internal static void CardKeep(string item, IDictionary<string, Vector4> items)
    {
        var (from, to) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        items[item] = new(from.X, from.Y, to.X, to.Y);
    }
}

// The look of the list of lines, as the one of « Câbler »: a column on the left of a PC, and a sheet at the bottom of a phone. One tap on a line is one
// step, so a finger does the same as the mouse. The tool gives the lines, and this class draws them.
internal sealed class ToolLines(WindowTexts texts, string name)
{
    // The room that the column takes from the left of the scene of a PC.
    public const float Room = 344f;

    private const float Width = 330f;

    // A line of the page. A text that is Whole takes the lines that it needs. Marked is the accent of a line that waits for the person.
    // Write makes the right side a field, and gives each change of its text.
    public sealed record Row(string? Item, string Text, string? Under = null, string? Right = null, Verdict? Word = null, bool Marked = false, bool Whole = false, Action? Run = null, Action<string>? Write = null, string? Hint = null,
        IReadOnlyList<(string Text, double? Part)>? Cells = null);

    // Page has its own place in its list. Back is null on the first page.
    public sealed record Sheet(string Page, string Title, Action? Back, IReadOnlyList<Row> Rows, (string Name, Action Run)? Main, bool Tall = false);

    public string BackItem { get; } = $"{name} back";

    public string CloseItem { get; } = $"{name} close";

    public string MainItem { get; } = $"{name} main";

    public Vector4? Box { get; private set; }

    // The top of the highest sheet of an upright phone, or null. The scene keeps its place above it on each page.
    public float? Ceiling { get; private set; }

    // The right side of the page of a phone that lies on its side, or null. The scene keeps its place beside it.
    public float? Side { get; private set; }

    public bool Covers(double x, double y) => Box is { } box && Theme.Within(box, x, y);

    public void Hide() => Box = null;

    public void Close() => (Box, Ceiling, Side) = (null, null, null);

    public string Say(Verdict word) => texts.Get(word switch
    {
        Verdict.Good => "making.good",
        Verdict.Depends => "making.depends",
        Verdict.Refused => "making.refused",
        _ => "making.not-verified",
    });

    // Head is the height of the top bar of a phone, and Under is the room of the bars at the bottom. True when the person closes the tool.
    public bool Draw(Sheet sheet, BarsState bars, float head, float under, IDictionary<string, Vector4> items)
    {
        var (display, safe, small) = (bars.Display, bars.Safe, Theme.Small(bars.Display));
        // A press that opened the page is no press on its lines.
        var fresh = Box is null;
        var least = small ? Theme.Finger : Theme.Pointer;
        var (title, foot) = (least + 12f, sheet.Main is null ? 8f : least + 16f);
        var top = safe.Y + (small ? Theme.Low(display) ? 58f : 64f : 72f);
        var room = display.Y - safe.W - under - top - 8f;
        var width = !small ? Width : Theme.Low(display) ? MathF.Round((display.X - safe.X - safe.Z) * 0.45f) : MathF.Min(display.X - safe.X - safe.Z, 560f);
        Side = small && Theme.Low(display) ? safe.X + 8f + width : null;
        Ceiling = small && !Theme.Low(display) ? safe.Y + head + MathF.Max(180f, display.Y * 0.25f) : null;
        if (Ceiling is { } ceiling && !sheet.Tall)
            room = MathF.Min(room, display.Y - safe.W - under - ceiling);
        ImGui.PushFont(Theme.BarFont);
        var text = width - 32f - Theme.ScrollBar;
        var height = MathF.Min(title + foot + sheet.Rows.Sum(High) + 4f, room);
        var at = small ? new Vector2(Side is null ? MathF.Round((display.X - width) / 2f) : safe.X + 8f, display.Y - safe.W - under - height) : new Vector2(safe.X + 14f, top);
        Box = Theme.BeginBar($"###{name}{small}", at, new Vector2(width, height), 14f, Theme.Bar | 0xFF000000, front: small && fresh);
        var list = ImGui.GetWindowDrawList();
        Action? run = null;
        var start = 14f;
        if (sheet.Back is { } back)
        {
            if (Theme.Round(BackItem, "back", texts.Get("wiring.back"), at + new Vector2(6f, 6f), least, false, items) && !fresh)
                run = back;
            start = least + 14f;
        }

        list.AddText(at + new Vector2(start, 6f + ((least - ImGui.GetTextLineHeight()) / 2f)), Theme.BarText, Theme.Fit(sheet.Title, width - start - least - 14f));
        var closed = Theme.Round(CloseItem, "close", texts.Get("space.close"), at + new Vector2(width - least - 6f, 6f), least, false, items);
        ImGui.SetCursorScreenPos(at + new Vector2(6f, title));
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, Theme.ScrollBar);
        ImGui.BeginChild($"Lines {sheet.Page}", new Vector2(width - 12f, height - title - foot));
        var free = !Theme.Scroll() && !fresh;
        var origin = ImGui.GetWindowPos() - new Vector2(0f, ImGui.GetScrollY());
        var wide = ImGui.GetContentRegionAvail().X;
        var y = 0f;
        foreach (var row in sheet.Rows)
        {
            var size = new Vector2(wide, High(row));
            if (Line(row, origin + new Vector2(0f, y), size, text, items) && free)
                run = row.Run;
            y += size.Y;
        }

        // The names of the columns stay at the top while the rows move under them.
        if (sheet.Rows is [{ Cells: { } names, Text: "" } first, ..])
        {
            var (rows, place) = (ImGui.GetWindowDrawList(), ImGui.GetWindowPos());
            rows.AddRectFilled(place, place + new Vector2(wide, High(first)), Theme.Bar | 0xFF000000);
            SideBySide(rows, first.Text, names, place, new Vector2(wide, High(first)));
        }

        ImGui.SetCursorPos(new Vector2(0f, y));
        ImGui.Dummy(Vector2.One);
        ImGui.EndChild();
        ImGui.PopStyleVar();
        if (sheet.Main is { } main)
        {
            var (place, button) = (at + new Vector2(10f, height - least - 8f), new Vector2(width - 20f, least));
            if (Theme.Press(MainItem, place, button, items) && !fresh)
                run = main.Run;
            list.AddRectFilled(place, place + button, Theme.Accent, 9f);
            var label = Theme.Fit(main.Name, button.X - 16f);
            list.AddText(place + ((button - ImGui.CalcTextSize(label)) / 2f), Theme.OnAccent, label);
        }

        ImGui.PopFont();
        ImGui.End();
        run?.Invoke();
        return closed;

        float High(Row row) => row.Whole ? ImGui.CalcTextSize(Theme.Lines(row.Text, text - 20f), text - 20f).Y + 14f : row.Cells is not null ? row.Text.Length == 0 ? 32f : 62f : row.Under is null ? least : small ? 54f : 46f;
    }

    private bool Line(Row row, Vector2 at, Vector2 size, float text, IDictionary<string, Vector4> items)
    {
        // A test of the window stops here: the other texts of the line would be lost with no word.
        System.Diagnostics.Debug.Assert(!row.Whole || row is { Under: null, Right: null, Cells: null }, $"The line « {row.Text} » is Whole and does not draw its other texts.");
        // A row out of sight is no place for a finger.
        var middleY = at.Y + (size.Y / 2f) - ImGui.GetWindowPos().Y;
        var seen = middleY > 0f && middleY < ImGui.GetWindowHeight();
        // A field to write in takes its own press: a button on the row would hold it back.
        if (row is { Item: { } field, Write: not null } && seen)
            items[field] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
        var pressed = row is { Item: { } item, Write: null } && seen && Theme.Press(item, at, size, items);
        var list = ImGui.GetWindowDrawList();
        if (row.Whole)
        {
            if (row.Word is { } sign)
                Sign(list, sign, at + new Vector2(8f, 10f));
            list.AddText(ImGui.GetFont(), ImGui.GetFontSize(), at + new Vector2(row.Word is null ? 8f : 28f, 7f), row.Word is null ? Theme.BarQuiet : Theme.BarText, Theme.Lines(row.Text, text - 20f), text - 20f);
            return pressed;
        }

        if (row.Cells is { } cells)
        {
            SideBySide(list, row.Text, cells, at, size);
            return pressed;
        }

        if (row.Marked)
            list.AddRectFilled(at + new Vector2(0f, 5f), at + new Vector2(3f, size.Y - 5f), Theme.Accent, 2f);
        var middle = at.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2f);
        var line = row.Under is null ? middle : at.Y + (size.Y / 2f) - ImGui.GetTextLineHeight();
        if (row.Write is { } write)
        {
            var (left, high) = (MathF.Round(size.X * 0.45f), size.Y - 8f);
            list.AddText(new Vector2(at.X + 8f, line), Theme.BarText, Theme.Fit(row.Text, left - 12f));
            ImGui.SetCursorScreenPos(at + new Vector2(left, 4f));
            ImGui.SetNextItemWidth(size.X - left - 4f);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(8f, (high - ImGui.GetTextLineHeight()) / 2f));
            var written = row.Right ?? string.Empty;
            if (ImGui.InputTextWithHint($"###{row.Item}", row.Hint ?? texts.Get("drive.no-value"), ref written, 60))
                write(written);
            ImGui.PopStyleVar();
            return false;
        }

        var right = row.Right ?? (row.Word is { } word ? Say(word) : null);
        var wide = 0f;
        ImGui.PushFont(Theme.LabelFont);
        if (right is not null)
        {
            right = Theme.Fit(right, size.X * 0.6f);
            wide = ImGui.CalcTextSize(right).X;
            list.AddText(new Vector2(at.X + size.X - wide - 8f, row.Under is null ? at.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2f) : line + 1f), row.Word is null ? Theme.BarQuiet : Theme.BarText, right);
            if (row.Right is null && row.Word is { } shown)
            {
                wide += 18f;
                Sign(list, shown, new Vector2(at.X + size.X - wide - 8f, line + 3f));
            }
        }

        if (row.Under is { } under)
            list.AddText(new Vector2(at.X + 8f, at.Y + (size.Y / 2f) + 2f), Theme.BarQuiet, Theme.Fit(under, size.X - 16f));
        ImGui.PopFont();
        list.AddText(new Vector2(at.X + 8f, line), row.Marked ? Theme.Accent : Theme.BarText, Theme.Fit(row.Text, size.X - 28f - wide));
        return pressed;
    }

    // The numbers of one row side by side. A bar is a length from zero, always in one colour: it says no good and no bad.
    private static void SideBySide(ImDrawListPtr list, string name, IReadOnlyList<(string Text, double? Part)> cells, Vector2 at, Vector2 size)
    {
        var wide = (size.X - 8f) / cells.Count;
        ImGui.PushFont(Theme.LabelFont);
        list.AddText(at + new Vector2(8f, 6f), Theme.BarQuiet, Theme.Fit(name, size.X - 16f));
        foreach (var (index, (text, part)) in cells.Index())
        {
            var left = at + new Vector2(8f + (index * wide), name.Length == 0 ? 8f : 26f);
            list.AddText(left, Theme.BarText, Theme.Fit(text, wide - 8f));
            if (part is not { } length)
                continue;
            var (bar, end) = (left + new Vector2(0f, 20f), new Vector2(wide - 8f, 5f));
            list.AddRectFilled(bar, bar + end, Theme.BarRaised, 2f);
            list.AddRectFilled(bar, bar + end with { X = MathF.Max(2f, end.X * (float)length) }, Theme.BarText, 2f);
        }

        ImGui.PopFont();
    }

    // The word always has its sign, so the state never stands by its colour.
    private static void Sign(ImDrawListPtr list, Verdict word, Vector2 at)
    {
        if (word == Verdict.Depends)
        {
            var centre = at + new Vector2(5f, 6f);
            list.AddCircle(centre, 5.5f, Theme.BarText, 0, 1.5f);
            list.PathArcTo(centre, 5.5f, MathF.PI / 2f, MathF.PI * 1.5f);
            list.PathFillConvex(Theme.BarText);
        }
        else
            Theme.Mark(list, word switch { Verdict.Good => true, Verdict.Refused => false, _ => null }, at, 10f, word switch { Verdict.Good => Theme.BarGreen, Verdict.Refused => Theme.BarRed, _ => Theme.BarText });
    }
}
