using System.Globalization;
using System.Numerics;
using Client.App.Look;
using Design.Core.Queries;
using ImGuiNET;

namespace Client.App.Ui;

// Row B18.3 (sheet step-couleur-liaisons.md, section 1.4): the card « Couleur » of the part in the hand. It asks; the host changes the project.
internal sealed class ColourCard
{
    // Alike is the count of the parts of the same source. Copied: each of them has the look of this part.
    internal sealed record Part(string Name, LookEntry Look, int Alike, bool Copied, bool Faulty);

    public const string OtherItem = "Colour other", HueItem = "Colour hue", LightItem = "Colour light", ValueItem = "Colour value", CopyItem = "Colour copy",
        UsualItem = "Colour usual", DoneItem = "Colour done";

    private const float Gap = 6f, ChipGap = 0f, Edge = 6f;

    // Under the first height, as on a small phone, the two strips are side by side and the sentence on the material is left out, so that
    // the part stays in sight. Under the second one, as on a phone on its side, the title is left out too.
    private const float ShortUnder = 440f, LowUnder = 300f;

    private Part? _part;
    private bool _open, _other, _wrong, _bottom, _short, _low;
    private float _hue, _light = 0.5f;
    private string _value = "";

    public bool Open
    {
        get => _open;
        set => (_open, _other, _wrong, _part, Rectangle) = (value, false, false, null, null);
    }

    public Vector4? Rectangle { get; private set; }

    // On a small display the card stands where the parts were.
    public bool Crowds => _bottom || _low;

    public static string ChipItem(int colour) => $"Colour {colour}";

    public bool Covers(double x, double y) => Rectangle is { } card && Theme.Within(card, x, y);

    // The host gives the part in the hand, or null.
    public void Show(Part? part)
    {
        if (part?.Look.BodyId != _part?.Look.BodyId)
            (_other, _wrong) = (false, false);
        _part = part;
    }

    // Free is the part of the display that no control covers. The card stands at its right, or at its bottom on a phone that stands.
    public void Draw(bool shown, Vector4 free, float least, WindowTexts texts, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        Rectangle = null;
        if (!shown || !_open)
            return;
        var width = Math.Min((7f * Math.Max(least, 40f)) + (6f * ChipGap) + (2f * Edge), free.Z - free.X);
        _bottom = free.Z - free.X < 1.5f * width;
        (_short, _low) = (free.W - free.Y < ShortUnder, free.W - free.Y < LowUnder);
        ImGui.SetNextWindowPos(_bottom ? new((free.X + free.Z) / 2f, free.W - 4f) : _low ? new(free.Z - 4f, free.W - 4f) : new(free.Z - 4f, free.Y + 4f), ImGuiCond.Always,
            _bottom ? new(0.5f, 1f) : _low ? Vector2.One : new(1f, 0f));
        ImGui.SetNextWindowSize(new(width, 0f));
        ImGui.SetNextWindowBgAlpha(1f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Edge, Edge));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(ChipGap, Gap));
        if (ImGui.Begin("###Colour", Theme.CardFlags))
        {
            var room = width - (2f * Edge);
            var half = new Vector2((room - Gap) / 2f, least);
            if (_part is { } part)
                DrawPart(part, room, half, least, texts, actions, items);
            else
                Theme.CardHint(texts.Get("colour.touch"), room);
            if (_part is not null && _part.Look.From == LookFrom)
                ImGui.SameLine(0f, Gap);
            if (Theme.CardButton(DoneItem, texts.Get("colour.done"), _part?.Look.From == LookFrom ? half : new(room, least), false, items))
                actions.Add(new ColourAction());
            var (at, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
            Rectangle = new(at.X, at.Y, at.X + size.X, at.Y + size.Y);
        }

        ImGui.End();
        ImGui.PopStyleVar(2);
    }

    // The word of GetLooks for a look that the person gave to this part.
    private const string LookFrom = "own";

    private void DrawPart(Part part, float room, Vector2 half, float least, WindowTexts texts, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        // The name of a person can hold "%" or "##": a plain text.
        ImGui.SetWindowFontScale(0.9f);
        if (!_low)
            ImGui.TextUnformatted(Theme.Fit(WindowTexts.Say("colour.title", part.Name), room));
        var own = part.Look.From == LookFrom ? part.Look.Colour : null;
        if (_other)
            DrawOther(room, least, texts, actions, items);
        else
            DrawReady(own, room, least, texts, actions, items);
        if (_other)
            ImGui.SameLine(0f, Gap);
        if (Theme.CardButton(OtherItem, texts.Get(_other ? "colour.ready" : "colour.other"), _other ? half : new(room, least), !_other && own is not null && PartPalette.Colours.All(ready => ready.Colour != own), items))
        {
            _other = !_other;
            Take(part.Look.Colour ?? PartPalette.Colours[0].Colour);
        }

        if (_wrong)
            Say(texts.Get("colour.wrong"));
        if (own is not null && ShownColour.Of(Number(own)).Steps > 0)
            Say(texts.Get("colour.darker"));
        if (part.Faulty)
            Say("! " + texts.Get("colour.faulty"));
        if (!_short)
            Say(texts.Get("colour.nothing-else"));
        if (part.Look.From != LookFrom)
            return;
        if (!_other && part.Alike > 0 && !part.Copied && Theme.CardButton(CopyItem, WindowTexts.Say(part.Alike == 1 ? "colour.copy-one" : "colour.copy", part.Alike), new(room, least), false, items))
            actions.Add(new CopyColourAction());
        if (Theme.CardButton(UsualItem, texts.Get("colour.usual"), half, false, items))
            actions.Add(new ChooseColourAction(null));
    }

    // A sentence on as many lines as it needs.
    private static void Say(string text)
    {
        ImGui.SetWindowFontScale(0.7f);
        ImGui.PushTextWrapPos(0f);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
    }

    // The colour of the part has an outline and a sign, not only its colour.
    private static void DrawReady(string? own, float room, float least, WindowTexts texts, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var side = Math.Min((room - (6f * ChipGap)) / 7f, Math.Max(least, 40f));
        for (var index = 0; index < PartPalette.Colours.Length; index++)
        {
            var (name, colour) = PartPalette.Colours[index];
            if (index > 0)
                ImGui.SameLine();
            var at = ImGui.GetCursorScreenPos();
            if (ImGui.InvisibleButton("###" + ChipItem(index), new(side, Math.Max(least, side))))
                actions.Add(new ChooseColourAction(colour));
            ImGui.SetItemTooltip(texts.Get(name));
            Theme.CardKeep(ChipItem(index), items);
            var (low, high) = (ImGui.GetItemRectMin() + new Vector2(3f), ImGui.GetItemRectMax() - new Vector2(3f));
            var list = ImGui.GetWindowDrawList();
            list.AddRectFilled(low, high, ImGui.ColorConvertFloat4ToU32(ShownColour.Fill(colour)), 6f);
            if (ImGui.IsItemHovered() || own == colour)
                list.AddRect(low - new Vector2(2f), high + new Vector2(2f), own == colour ? Theme.Accent : Theme.BarText, 8f, ImDrawFlags.None, 2f);
            if (own == colour)
                Theme.Icon(list, "finish", (low + high) / 2f, 24f, Dark);
        }
    }

    // Each ready colour is light enough for this sign.
    private const uint Dark = 0xFF101010;

    private void DrawOther(float room, float least, WindowTexts texts, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var strip = _short ? (room - Gap) / 2f : room;
        var chosen = Strip(HueItem, ref _hue, strip, least, items, [.. Enumerable.Range(0, 7).Select(step => Mix(step / 6f, 0.5f))]);
        if (_short)
            ImGui.SameLine(0f, Gap);
        chosen |= Strip(LightItem, ref _light, strip, least, items, [Mix(_hue, 0f), Mix(_hue, 0.5f), Mix(_hue, 1f)]);
        if (ImGui.IsAnyItemActive() && !_typing)
            _value = Hex(Mix(_hue, _light));
        var at = ImGui.GetCursorScreenPos();
        ImGui.GetWindowDrawList().AddRectFilled(at + new Vector2(2f), at + new Vector2(least - 2f), ImGui.ColorConvertFloat4ToU32(Read(_value) is { } now ? ShownColour.Fill(now) : new(0f, 0f, 0f, 1f)), 6f);
        ImGui.Dummy(new(least, least));
        ImGui.SameLine(0f, Gap);
        ImGui.SetWindowFontScale(0.8f);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(8f, (least - ImGui.GetFontSize()) / 2f));
        ImGui.SetNextItemWidth(((room - Gap) / 2f) - least - Gap);
        ImGui.InputTextWithHint("###" + ValueItem, texts.Get("colour.value"), ref _value, 8);
        ImGui.PopStyleVar();
        Theme.CardKeep(ValueItem, items);
        _typing = ImGui.IsItemActive();
        if (ImGui.IsItemDeactivatedAfterEdit())
        {
            _wrong = Read(_value) is null;
            if (Read(_value) is { } typed)
            {
                Take(typed);
                chosen = true;
            }
        }

        if (chosen && Read(_value) is { } colour)
            actions.Add(new ChooseColourAction(colour));
    }

    private bool _typing;

    // A strip of colours under the finger. True when the finger leaves it: one choice is one step of the project.
    private static bool Strip(string item, ref float value, float room, float least, IDictionary<string, Vector4> items, Vector4[] colours)
    {
        var at = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("###" + item, new(room, least));
        Theme.CardKeep(item, items);
        if (ImGui.IsItemActive())
            value = Math.Clamp((ImGui.GetIO().MousePos.X - at.X) / room, 0f, 1f);
        var list = ImGui.GetWindowDrawList();
        var step = room / (colours.Length - 1);
        for (var index = 0; index + 1 < colours.Length; index++)
        {
            var (left, right) = (ImGui.ColorConvertFloat4ToU32(colours[index]), ImGui.ColorConvertFloat4ToU32(colours[index + 1]));
            list.AddRectFilledMultiColor(at + new Vector2(index * step, 8f), at + new Vector2((index + 1) * step, least - 8f), left, right, right, left);
        }

        var x = at.X + Math.Clamp(value * room, 3f, room - 3f);
        list.AddRectFilled(new(x - 3f, at.Y + 2f), new(x + 3f, at.Y + least - 2f), Theme.BarText, 3f);
        list.AddRect(new(x - 3f, at.Y + 2f), new(x + 3f, at.Y + least - 2f), Dark, 3f);
        return ImGui.IsItemDeactivated();
    }

    // The hue at half light, darker to black and lighter to white.
    private static Vector4 Mix(float hue, float light)
    {
        ImGui.ColorConvertHSVtoRGB(hue, 1f, 1f, out var r, out var g, out var b);
        var pure = new Vector4(r, g, b, 1f);
        return light < 0.5f ? Vector4.Lerp(new(0f, 0f, 0f, 1f), pure, light * 2f) : Vector4.Lerp(pure, Vector4.One, (light * 2f) - 1f);
    }

    private void Take(string colour)
    {
        var fill = new Vector3(Number(colour) >> 16, (Number(colour) >> 8) & 0xFF, Number(colour) & 0xFF) / 255f;
        ImGui.ColorConvertRGBtoHSV(fill.X, fill.Y, fill.Z, out _hue, out _, out _);
        _light = (MathF.Max(fill.X, MathF.Max(fill.Y, fill.Z)) + MathF.Min(fill.X, MathF.Min(fill.Y, fill.Z))) / 2f;
        (_value, _wrong) = ($"#{Number(colour):x6}", false);
    }

    private static int Number(string colour) => int.Parse(colour.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    private static string Hex(Vector4 colour)
        => $"#{(int)MathF.Round(colour.X * 255f):x2}{(int)MathF.Round(colour.Y * 255f):x2}{(int)MathF.Round(colour.Z * 255f):x2}";

    // The colour #rrggbb of a typed value, with or without its sign, or null.
    private static string? Read(string typed)
        => typed.Trim().TrimStart('#').ToLowerInvariant() is { Length: 6 } digits && digits.All(char.IsAsciiHexDigit) ? "#" + digits : null;
}
