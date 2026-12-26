using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.10 (TASK-0677): the message of a file that does not open (ADR-0083), and the question before a change of project while the
// document has no file (ADR-0102 item 5), or before an export over files that exist. Each one is a window in the middle, over the other parts of the window.
internal sealed class FileMessages(WindowTexts texts)
{
    // The keys of the drawn items.
    public const string OtherItem = "Choose another file", CloseItem = "Close message", QuestionItem = "Question";

    private const float Widest = 480f, Margin = 16f;

    private const int MostNames = 4;

    private IReadOnlyList<string> _replaces = [];
    private bool _project, _back;

    public static string AnswerItem(ChangeAnswer answer) => $"{QuestionItem}:{answer}";

    public (string Code, string Text)? Message { get; private set; }

    public bool Asking { get; private set; }

    // True while the person must answer first.
    public bool Waits => Message is not null || Asking;

    // Project is true for a refusal of a project, so the other file is a project too (ADR-0224 item 4).
    public void Show((string Code, string Text)? message, bool project = false) => (Message, _project) = (message, project);

    // With names, the question is about these files; with none, it is about the change of project.
    public void Ask(bool asking, IReadOnlyList<string>? replaces = null) => (Asking, _replaces) = (asking, replaces ?? []);

    // Escape, or Back of a phone: the message closes, and the question changes nothing.
    public bool TakeEscape()
    {
        if (!Waits)
            return false;
        if (Asking)
            _back = true;
        else
            Message = null;
        return true;
    }

    // Draws the message, then the question over it, and gives the rectangle of each one.
    public IReadOnlyList<Vector4> Draw(Vector2 display, Vector4 inset, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var boxes = new List<Vector4>();
        if (Message is { } message)
        {
            Begin($"{texts.Get("message.title")}###Message", display, inset);
            Theme.Wrapped(message.Text, message.Code);
            if (Pressed(texts.Get("message.other"), OtherItem, least, items))
            {
                Message = null;
                actions.Add(_project ? new OpenProjectAction() : new ImportStlAction());
            }

            if (Pressed(texts.Get("notice.close"), CloseItem, least, items))
                Message = null;
            boxes.Add(End());
        }

        if (!Asking)
        {
            _back = false;
            return boxes;
        }

        var files = _replaces.Count > 0;
        Begin($"{(files ? texts.Get("replace.title") : texts.Get("unsaved.title"))}###Question", display, inset);
        var names = string.Join(", ", _replaces.Take(MostNames));
        Theme.Wrapped(!files ? texts.Get("unsaved.text")
            : _replaces.Count > MostNames ? WindowTexts.Say("replace.more", names, _replaces.Count - MostNames) : WindowTexts.Say("replace.text", names));
        items[QuestionItem] = Rectangle();
        ChangeAnswer? taken = _back ? ChangeAnswer.Cancel : null;
        if (Pressed(files ? texts.Get("replace.other") : texts.Get("unsaved.save-as"), AnswerItem(ChangeAnswer.SaveAs), least, items))
            taken = ChangeAnswer.SaveAs;
        if (Pressed(files ? texts.Get("replace.write") : texts.Get("unsaved.continue"), AnswerItem(ChangeAnswer.Discard), least, items))
            taken = ChangeAnswer.Discard;
        if (Pressed(texts.Get("unsaved.back"), AnswerItem(ChangeAnswer.Cancel), least, items))
            taken = ChangeAnswer.Cancel;
        if (taken is { } answer)
        {
            (Asking, _back) = (false, false);
            actions.Add(new AnswerAction(answer));
        }

        boxes.Add(End());
        return boxes;
    }

    private static void Begin(string name, Vector2 display, Vector4 inset)
    {
        ImGui.SetNextWindowPos(display / 2f, ImGuiCond.Always, new Vector2(0.5f, 0.5f));
        ImGui.SetNextWindowSize(new Vector2(Math.Min(Widest, display.X - (2f * Margin) - inset.X - inset.Z), 0f), ImGuiCond.Always);
        ImGui.Begin(name, ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings);
    }

    private static Vector4 End()
    {
        var (at, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
        ImGui.End();
        return new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
    }

    private static bool Pressed(string label, string key, float least, IDictionary<string, Vector4> items)
    {
        var pressed = ImGui.Button($"{label}##{key}", new Vector2(-1f, least));
        items[key] = Rectangle();
        return pressed;
    }

    private static Vector4 Rectangle()
    {
        var (low, high) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        return new Vector4(low.X, low.Y, high.X, high.Y);
    }
}
