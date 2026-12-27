using System.Globalization;
using System.Numerics;
using Design.Contracts.Data;
using ImGuiNET;

namespace Client.App.Ui;

// Row B7.7 (TASK-0687, sheet 7.11, screens.md 2.1): the page « Fabriquer », in the place of « Pièces ». One line for each part gives its process, its material and
// its least good word. The line of the selected part opens to change the two.
internal sealed class MakingPage(WindowTexts texts)
{
    // The room that the column takes from the left of the scene of a PC.
    public const float Room = 324f;

    public const string ProcessItem = "Making process", MaterialItem = "Making material", WhyItem = "Making why", FilesItem = "Making files", PictureItem = "Making picture", CloseItem = "Making close";

    private const float Width = 310f;

    private string? _family;

    // A family that opens comes to the top of the list, so its choices are in sight.
    private bool _reveal;
    private Guid? _selected;
    private bool _materials;

    // Word is null while the check runs.
    public sealed record Part(Guid Id, string Name, string? Process, string? Material, string? Word, bool Fails, bool Good, bool Stale)
    {
        public IReadOnlyList<Field> Fields { get; init; } = [];
    }

    // A value that the person types for the part. An empty one shows in grey what to do, never a number.
    public sealed record Field(string Key, string? Value, string Empty);

    // Sheet is null for a sheet of the library that the project does not have.
    public sealed record Choice(string Name, string Family, string Key, Guid? Sheet);

    public sealed record State(bool Running, bool Stopped, IReadOnlyList<Part> Parts, int NotVerified, IReadOnlyList<Choice> Processes);

    public static string LineItem(Guid part) => $"Making part {part}";

    public static string FieldItem(string key) => $"Making field {key}";

    public static string ChoiceItem(string key) => $"Making choice {key}";

    // The person asks for the page « Matières ».
    public bool TakeMaterials()
    {
        var asked = _materials;
        _materials = false;
        return asked;
    }

    // What the page shows.
    public State? Shown { get; private set; }

    public Vector4? Box { get; private set; }

    public void Show(State state) => Shown = state;

    public void Hide() => (Box, _family) = (null, null);

    public bool Covers(double x, double y) => Box is { } box && Theme.Within(box, x, y);

    // True when the person closed the page. Under is the room of the bars at the bottom.
    public bool Draw(BarsState bars, float under, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var (display, safe, small) = (bars.Display, bars.Safe, Theme.Small(bars.Display));
        var fresh = Box is null;
        var state = Shown ?? new State(true, false, [], 0, []);
        if (_selected != bars.Selection)
            (_selected, _family) = (bars.Selection, null);
        var (least, side, high) = small ? (Theme.Finger, Theme.Finger, 54f) : (Theme.Pointer, 32f, 46f);
        var notes = Notes(state).ToList();
        var foot = least + 16f + (notes.Count * 18f);
        var head = side + 12f;
        var open = state.Parts.FirstOrDefault(part => part.Id == _selected) is { } chosen ? (small ? 3 : 2) + chosen.Fields.Count + (_family is null ? 0 : state.Processes.Count) : 0;
        var content = head + foot + 8f + (MathF.Max(state.Parts.Count, 1) * high) + (open * least);
        var top = safe.Y + (small ? Theme.Low(display) ? 58f : 64f : 72f);
        var room = display.Y - safe.W - under - top - 8f;
        var width = small ? MathF.Min(display.X - safe.X - safe.Z, 560f) : Width;
        var height = MathF.Min(content, small && !Theme.Low(display) ? MathF.Min(room, MathF.Round((display.Y - safe.Y - safe.W) * (open > 0 ? 0.62f : 0.5f))) : room);
        var at = small ? new Vector2(MathF.Round((display.X - width) / 2f), display.Y - safe.W - under - height) : new Vector2(safe.X + 14f, top);
        Box = Theme.BeginBar(small ? "###MakingSheet" : "###MakingColumn", at, new Vector2(width, height), 14f, Theme.Bar | 0xFF000000, front: small && fresh);
        var list = ImGui.GetWindowDrawList();
        ImGui.PushFont(Theme.BarFont);
        list.AddText(at + new Vector2(14f, 6f + ((side - ImGui.GetTextLineHeight()) / 2f)), Theme.BarText, texts.Get("space.make"));
        var closed = Theme.Round(CloseItem, "close", texts.Get("space.close"), at + new Vector2(width - side - 6f, 6f), side, false, items);
        ImGui.SetCursorScreenPos(at + new Vector2(6f, head));
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, Theme.ScrollBar);
        ImGui.BeginChild("Lines", new Vector2(width - 12f, height - head - foot));
        var free = !Theme.Scroll() && !fresh;
        var origin = ImGui.GetWindowPos() - new Vector2(0f, ImGui.GetScrollY());
        var size = new Vector2(ImGui.GetContentRegionAvail().X, least);
        var y = 0f;
        if (state.Parts.Count == 0)
        {
            ImGui.GetWindowDrawList().AddText(origin + new Vector2(8f, 6f), Theme.BarQuiet, texts.Get("parts.none"));
            y += high;
        }

        foreach (var part in state.Parts)
        {
            if (Line(part, origin + new Vector2(0f, y), size with { Y = high }, items) && free)
            {
                actions.Add(new SelectBodyAction(part.Id));
                // A phone has no room for the page and the card, so its line « Pourquoi » opens the card.
                if (!small)
                    actions.Add(new ShowMakingAction(part.Id));
            }

            y += high;
            if (part.Id != _selected)
                continue;
            Sheets(ProcessItem, "making.process", part.Process, DataSheetRecord.Process, state.Processes);
            if (Next(MaterialItem, texts.Get("making.material"), part.Material ?? texts.Get("making.none"), 12f, Theme.BarText))
                _materials = true;
            foreach (var field in part.Fields)
            {
                if (Next(FieldItem(field.Key), texts.Get(MakingChecks.TextOf(field.Key)), field.Value ?? field.Empty, 12f, field.Value is null ? Theme.BarQuiet : Theme.BarText))
                    actions.Add(new SetMakingAction(part.Id, field.Key));
            }

            if (small && Next(WhyItem, texts.Get("making.reasons"), null, 12f, Theme.BarText))
            {
                actions.Add(new ShowMakingAction(part.Id));
                closed = true;
            }

            void Sheets(string item, string label, string? now, string family, IReadOnlyList<Choice> choices)
            {
                if (Next(item, texts.Get(label), now ?? texts.Get("making.none"), 12f, _family == family ? Theme.Accent : Theme.BarText))
                    (_family, _reveal) = _family == family ? (null, false) : (family, true);
                else if (_family == family)
                {
                    if (_reveal)
                        ImGui.SetScrollY(y - least);
                    _reveal = false;
                    foreach (var choice in choices)
                    {
                        if (!Next(ChoiceItem(choice.Key), choice.Name, null, 26f, choice.Name == now ? Theme.Accent : Theme.BarText))
                            continue;
                        actions.Add(new ChooseMakingAction(part.Id, choice.Family, choice.Key, choice.Sheet));
                        _family = null;
                        break;
                    }
                }
            }
        }

        ImGui.SetCursorPos(new Vector2(0f, y));
        ImGui.Dummy(Vector2.One);
        ImGui.EndChild();
        ImGui.PopStyleVar();
        ImGui.PushFont(Theme.LabelFont);
        for (var i = 0; i < notes.Count; i++)
            list.AddText(at + new Vector2(14f, height - foot + 4f + (i * 18f)), Theme.BarQuiet, Theme.Fit(notes[i], width - 28f));
        ImGui.PopFont();
        // The picture needs no part to make, and it has the smaller button: the files are the end of this page.
        var aside = state.Parts.Count > 0 ? ImGui.CalcTextSize(texts.Get("making.picture")).X + 28f : width - 20f;
        if (state.Parts.Count > 0 && Button(FilesItem, "making.files", 10f, width - 28f - aside, Theme.Accent, Theme.OnAccent))
            actions.Add(new MakeFilesAction());
        if (Button(PictureItem, "making.picture", width - 10f - aside, aside, Theme.BarRaised, Theme.BarText))
            actions.Add(new MakePictureAction());

        ImGui.PopFont();
        ImGui.End();
        return closed;

        // One button at the foot of the page.
        bool Button(string item, string key, float left, float wide, uint fill, uint ink)
        {
            var (corner, size) = (at + new Vector2(left, height - least - 8f), new Vector2(wide, least));
            var pressed = Theme.Press(item, corner, size, items);
            list.AddRectFilled(corner, corner + size, fill, 9f);
            var label = Theme.Fit(texts.Get(key), wide - 16f);
            list.AddText(corner + ((size - ImGui.CalcTextSize(label)) / 2f), ink, label);
            return pressed && !fresh;
        }

        // One line under the part, with its value at the right.
        bool Next(string item, string label, string? value, float left, uint colour)
        {
            var place = origin + new Vector2(0f, y);
            var pressed = Theme.Press(item, place, size, items) && free;
            var lines = ImGui.GetWindowDrawList();
            var middle = place.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2f);
            var start = value is null ? 0f : ImGui.CalcTextSize(label).X + 12f;
            lines.AddText(new Vector2(place.X + left, middle), value is null ? colour : Theme.BarQuiet, Theme.Fit(label, size.X - left - 8f));
            if (value is not null)
                lines.AddText(new Vector2(place.X + left + start, middle), colour, Theme.Fit(value, size.X - left - start - 8f));
            y += least;
            return pressed;
        }
    }

    private IEnumerable<string> Notes(State state)
    {
        if (state.Running || state.Stopped)
            yield return texts.Get(state.Running ? "making.running" : "making.stopped");
        if (state.NotVerified > 0)
            yield return string.Format(CultureInfo.CurrentUICulture, texts.Get("making.count-not-verified"), state.NotVerified);
        if (state.Parts.Count(part => part.Stale) is > 0 and var stale)
            yield return string.Format(CultureInfo.CurrentUICulture, texts.Get("making.count-old"), stale);
    }

    private bool Line(Part part, Vector2 at, Vector2 size, IDictionary<string, Vector4> items)
    {
        var pressed = Theme.Press(LineItem(part.Id), at, size, items);
        var list = ImGui.GetWindowDrawList();
        var selected = part.Id == _selected;
        if (selected)
            list.AddRectFilled(at, at + size, Theme.Accent, 9f);
        var (ink, quiet) = selected ? (Theme.OnAccent, Theme.OnAccent) : (Theme.BarText, Theme.BarQuiet);
        var above = at.Y + (size.Y / 2f) - ImGui.GetTextLineHeight();
        ImGui.PushFont(Theme.LabelFont);
        var word = part.Word ?? string.Empty;
        var wide = ImGui.CalcTextSize(word).X;
        list.AddText(new Vector2(at.X + size.X - wide - 8f, above + 2f), selected ? ink : part.Fails ? Theme.BarRed : part.Good ? Theme.BarText : Theme.BarQuiet, word);
        var under = string.Join(" · ", new[] { part.Stale ? texts.Get("making.stale") : null, part.Process ?? texts.Get("making.no-process"), part.Material ?? texts.Get("making.no-material") }.OfType<string>());
        list.AddText(new Vector2(at.X + 8f, at.Y + (size.Y / 2f) + 2f), quiet, Theme.Fit(under, size.X - 16f));
        ImGui.PopFont();
        list.AddText(new Vector2(at.X + 8f, above), ink, Theme.Fit(part.Name, size.X - wide - 24f));
        return pressed;
    }
}
