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
    }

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
