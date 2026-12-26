using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Annex 4, "Window" (row B1.6, TASK-0669): the tool "Fonction" of the ring. It shows the choices of one step of FitChecks, and a mark at each
// place that the person touched. It knows no function and no rule: each choice has the text and the action that the host gives.
internal sealed class FunctionTool
{
    // One button. Present is true for the function that the two faces have now.
    public sealed record Choice(string Label, WindowAction Action, bool Present = false);

    public sealed record Sheet(string Sentence, IReadOnlyList<string> Lines, IReadOnlyList<Choice> Choices)
    {
        // Row B2.6: a sheet with a cross is a small card over the bar: its sentence, then its choices side by side.
        public WindowAction? Cross { get; init; }

        // Row B5.3: a sheet with rows is a card: its rows, then its lines, then its choices.
        public IReadOnlyList<Row>? Rows { get; init; }
    }

    // The choices of one row are side by side, under a heading or under none.
    public sealed record Row(string? Heading, IReadOnlyList<Choice> Choices);

    public const string CrossItem = "FunctionTool cross";

    // A place on the display. Fails is true for the place of an overlap.
    public readonly record struct Mark(Vector2 At, bool Fails);

    // More lines than this do not leave room for the buttons on a phone.
    public const int MostLines = 5;

    private const float Radius = 6f;

    private Sheet? _sheet;
    private bool _fresh;
    private IReadOnlyList<Mark> _marks = [];

    // The body of the question, or null. The ring and the card stay on this body.
    public Guid? Body { get; private set; }

    // The rectangle of the choices in the last frame, or null.
    public Vector4? Rectangle { get; private set; }

    // For a test: the number of marks of the last frame.
    public IReadOnlyList<Mark> Drawn { get; private set; } = [];

    // True for a question that is open, also the one of the contacts, which has no part.
    public bool Shown => _sheet is not null;

    public IReadOnlyList<string> Lines => _sheet?.Lines ?? [];

    // For a test: the texts of the choices of the last frame.
    public IReadOnlyList<string> Choices { get; private set; } = [];

    public static string Label(WindowTexts texts) => texts.Get("fit.open");

    // The item of the choice with this index.
    public static string Item(int index) => $"FunctionTool {index}";

    public void Show(Guid? body, Sheet? sheet, IReadOnlyList<Mark> marks)
    {
        _fresh |= sheet is not null && _sheet is null;
        (Body, _sheet, _marks) = (body, sheet, marks);
    }

    public bool Covers(double x, double y) => Rectangle is { } box && x >= box.X && x < box.Z && y >= box.Y && y < box.W;

    public void DrawMarks()
    {
        var list = ImGui.GetBackgroundDrawList();
        foreach (var (at, fails) in _marks)
        {
            list.AddCircleFilled(at, Radius + 2f, Theme.Casing);
            list.AddCircleFilled(at, Radius, fails ? Theme.Refused : Theme.Accent);
        }

        Drawn = _marks;
    }

    // A sheet at the bottom of a tall display, and at the right side of a wide one. A low display puts the buttons in two columns.
    public void Draw(bool shown, Vector2 display, Vector4 inset, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        if (!shown || _sheet is not { } sheet)
        {
            (Rectangle, Choices) = (null, []);
            return;
        }

        if (sheet is { Rows: { } rows, Cross: { } close })
        {
            DrawCard(sheet, rows, close, display, inset, least, actions, items);
            return;
        }

        if (sheet.Cross is { } cross)
        {
            DrawSmall(sheet, cross, display, inset, least, actions, items);
            return;
        }

        var tall = display.X < display.Y;
        var columns = display.Y < 600f ? 2 : 1;
        var width = Math.Min(columns * 380f, display.X - inset.X - inset.Z - 16f);
        var (at, pivot) = tall ? (new Vector2(display.X / 2f, display.Y - inset.W - 8f), new Vector2(0.5f, 1f)) : (new Vector2(display.X - inset.Z - 16f, display.Y / 2f), new Vector2(1f, 0.5f));
        ImGui.SetNextWindowPos(at, ImGuiCond.Always, pivot);
        ImGui.SetNextWindowSizeConstraints(new Vector2(width, 0f), new Vector2(width, display.Y - inset.Y - inset.W - 16f));
        if (_fresh)
            ImGui.SetNextWindowFocus();
        _fresh = false;
        ImGui.SetNextWindowBgAlpha(1f);
        ImGui.PushStyleColor(ImGuiCol.Border, Theme.Accent);
        if (ImGui.Begin("###FunctionTool", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.PushTextWrapPos(width - ImGui.GetStyle().WindowPadding.X);
            ImGui.TextUnformatted(sheet.Sentence);
            foreach (var line in Lines)
                ImGui.TextUnformatted(line);
            ImGui.PopTextWrapPos();
            ImGui.Spacing();
            var gap = ImGui.GetStyle().ItemSpacing.X;
            var button = new Vector2((width - (2f * ImGui.GetStyle().WindowPadding.X) - ((columns - 1) * gap)) / columns, least);
            Choices = [.. sheet.Choices.Select(choice => choice.Label)];
            for (var i = 0; i < Choices.Count; i++)
            {
                if (i % columns > 0)
                    ImGui.SameLine();
                Press(sheet.Choices[i], i, button, actions, items);
            }

            var (corner, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
            Rectangle = new Vector4(corner.X, corner.Y, corner.X + size.X, corner.Y + size.Y);
        }

        ImGui.End();
        ImGui.PopStyleColor();
    }

    // At the bottom of a tall display, and at the right side of a wide one. A low display puts the lines and the choices beside the rows.
    private void DrawCard(Sheet sheet, IReadOnlyList<Row> rows, WindowAction cross, Vector2 display, Vector4 inset, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var (tall, low) = (display.X < display.Y, Theme.Low(display) && rows.Count > 0);
        var column = Math.Min(360f, (display.X - inset.X - inset.Z - 16f) / (low ? 2f : 1f));
        var width = low ? 2f * column : column;
        var (at, pivot) = tall ? (new Vector2(display.X / 2f, display.Y - inset.W - 4f), new Vector2(0.5f, 1f))
            : (new Vector2(display.X - inset.Z - 16f, display.Y - inset.W - 8f), Vector2.One);
        ImGui.SetNextWindowPos(at, ImGuiCond.Always, pivot);
        ImGui.SetNextWindowSizeConstraints(new Vector2(width, 0f), new Vector2(width, display.Y - inset.Y - inset.W - 8f));
        if (_fresh)
            ImGui.SetNextWindowFocus();
        _fresh = false;
        ImGui.SetNextWindowBgAlpha(1f);
        ImGui.PushStyleColor(ImGuiCol.Border, Theme.Accent);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(8f, 8f));
        if (ImGui.Begin("###FunctionTool", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(4f, 2f));
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(8f, 6f));
            // The text is smaller than in a bar, so that a tall display keeps a part of the scene.
            ImGui.SetWindowFontScale(CardText);
            var start = ImGui.GetCursorPos();
            // A card that is higher than the display scrolls, and its bar covers no button.
            var inner = (low ? column : width) - 16f - (ImGui.GetScrollMaxY() > 0f ? ImGui.GetStyle().ScrollbarSize : 0f);
            var index = 0;
            if (!low)
                Head(start);
            foreach (var row in rows)
            {
                if (row.Heading is { } heading)
                    ImGui.TextDisabled(heading);
                Side(row.Choices);
            }

            var bottom = ImGui.GetCursorPosY();
            if (low)
            {
                start.X += column;
                Head(start);
            }

            ImGui.PushTextWrapPos(start.X + inner);
            foreach (var line in Lines)
            {
                ImGui.SetCursorPosX(start.X);
                ImGui.TextUnformatted(line);
            }

            ImGui.PopTextWrapPos();
            ImGui.SetCursorPosX(start.X);
            Side(sheet.Choices);
            if (ImGui.GetCursorPosY() < bottom)
            {
                ImGui.SetCursorPosY(bottom);
                ImGui.Dummy(Vector2.Zero);
            }

            ImGui.SetWindowFontScale(1f);
            Choices = [.. rows.SelectMany(row => row.Choices).Concat(sheet.Choices).Select(choice => choice.Label)];
            ImGui.PopStyleVar(2);
            var (corner, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
            Rectangle = new Vector4(corner.X, corner.Y, corner.X + size.X, corner.Y + size.Y);

            void Head(Vector2 from)
            {
                ImGui.SetCursorPos(from + new Vector2(0f, (least - ImGui.GetTextLineHeight()) / 2f));
                ImGui.TextUnformatted(sheet.Sentence);
                ImGui.SetCursorPos(from + new Vector2(inner - least, 0f));
                if (ImGui.Button($"x##{CrossItem}", new Vector2(least, least)))
                    actions.Add(cross);
                Keep(CrossItem, items);
            }

            void Side(IReadOnlyList<Choice> choices)
            {
                var button = (inner - ((choices.Count - 1) * 8f)) / choices.Count;
                var labels = choices.Select(choice => Broken(choice.Label, button - 8f)).ToList();
                var height = Math.Max(least, labels.Max(label => ImGui.CalcTextSize(label).Y) + 6f);
                for (var i = 0; i < choices.Count; i++)
                {
                    if (i > 0)
                        ImGui.SameLine();
                    Press(choices[i] with { Label = labels[i] }, index++, new Vector2(button, height), actions, items);
                }
            }
        }

        ImGui.End();
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
    }

    private const float CardText = 0.82f;

    // A line of a label that is wider than its button goes on at the next line, so that no word is cut.
    private static string Broken(string label, float room)
    {
        var lines = label.Split('\n').ToList();
        for (var i = 0; i < lines.Count; i++)
        {
            var end = lines[i].Length;
            while (ImGui.CalcTextSize(lines[i][..end]).X > room && lines[i].LastIndexOf(' ', end - 1) is var space and > 0)
                end = space;
            if (end == lines[i].Length)
                continue;
            lines.Insert(i + 1, lines[i][(end + 1)..]);
            lines[i] = lines[i][..end];
        }

        return string.Join('\n', lines);
    }

    private void DrawSmall(Sheet sheet, WindowAction cross, Vector2 display, Vector4 inset, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var width = Math.Min(440f, display.X - inset.X - inset.Z - 16f);
        ImGui.SetNextWindowPos(new Vector2((display.X + inset.X - inset.Z) / 2f, display.Y - inset.W - 4f), ImGuiCond.Always, new Vector2(0.5f, 1f));
        ImGui.SetNextWindowSize(new Vector2(width, 0f));
        if (_fresh)
            ImGui.SetNextWindowFocus();
        _fresh = false;
        ImGui.SetNextWindowBgAlpha(1f);
        ImGui.PushStyleColor(ImGuiCol.Border, Theme.Accent);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(8f, 8f));
        if (ImGui.Begin("###FunctionTool", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.AlwaysAutoResize))
        {
            var (gap, start) = (ImGui.GetStyle().ItemSpacing.X, ImGui.GetCursorPos());
            var inner = width - 16f;
            ImGui.SetCursorPosY(start.Y + ((least - ImGui.GetTextLineHeight()) / 2f));
            ImGui.TextUnformatted(sheet.Sentence);
            ImGui.SetCursorPos(start + new Vector2(inner - least, 0f));
            if (ImGui.Button($"x##{CrossItem}", new Vector2(least, least)))
                actions.Add(cross);
            Keep(CrossItem, items);

            // Each button has the width of its word, and they share the room that is left. When the words are too wide for one row,
            // the widest label takes two lines, so that no word is cut.
            Choices = [.. sheet.Choices.Select(choice => choice.Label)];
            var labels = Choices.ToArray();
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(4f, 2f));
            var room = inner - ((labels.Length - 1) * gap) - (labels.Length * 8f);
            if (labels.Sum(label => ImGui.CalcTextSize(label).X) > room)
            {
                var widest = Array.IndexOf(labels, labels.MaxBy(label => ImGui.CalcTextSize(label).X));
                if (labels[widest].LastIndexOf(' ') is var space and > 0)
                    labels[widest] = labels[widest][..space] + "\n" + labels[widest][(space + 1)..];
            }

            var more = (inner - labels.Sum(label => ImGui.CalcTextSize(label).X) - ((labels.Length - 1) * gap)) / Math.Max(1, labels.Length);
            var height = Math.Max(least, labels.Max(label => ImGui.CalcTextSize(label).Y) + 4f);
            for (var i = 0; i < labels.Length; i++)
            {
                if (i > 0)
                    ImGui.SameLine();
                Press(sheet.Choices[i] with { Label = labels[i] }, i, new Vector2(ImGui.CalcTextSize(labels[i]).X + more, height), actions, items);
            }

            ImGui.PopStyleVar();

            var (corner, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
            Rectangle = new Vector4(corner.X, corner.Y, corner.X + size.X, corner.Y + size.Y);
        }

        ImGui.End();
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
    }

    private static void Press(Choice choice, int index, Vector2 size, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        if (choice.Present)
            ImGui.PushStyleColor(ImGuiCol.Text, Theme.Accent);
        if (ImGui.Button($"{choice.Label}##{Item(index)}", size))
            actions.Add(choice.Action);
        if (choice.Present)
            ImGui.PopStyleColor();
        Keep(Item(index), items);
    }

    private static void Keep(string item, IDictionary<string, Vector4> items)
    {
        var (low, high) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        items[item] = new Vector4(low.X, low.Y, high.X, high.Y);
    }
}
