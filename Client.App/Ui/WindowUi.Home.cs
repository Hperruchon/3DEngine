using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0083 D1, D6 and the demonstration "Open the same STL on desktop and Android" (phase P9c, TASK-0259): the home screen
// with "Open file", "New part" and the recent files, in the theme of ADR-0078; the controls "Home" and "Frame"; and the
// message of a file that does not open, with "Choose another file". Each window is a rectangle of the panels, so a tap on
// it does not reach the scene.
internal sealed unsafe partial class WindowUi
{
    public const string NewPartLabel = "New part";
    // ADR-0222 item 1 (phase R48, TASK-0532): the control of the home screen says what it does. Until TASK-0532 its word was
    // "Home", and a person took it for the home view (B5 of the review of the phone).
    public const string StartLabel = "Start";

    // ADR-0222 item 3: the way back from the home screen to the open document.
    public const string BackToDocumentLabel = "Back to the document";
    public const string FrameLabel = "Frame";
    public const string ChooseAnotherLabel = "Choose another file";
    public const string CloseMessageLabel = "Close";

    // ADR-0102 item 5 (Q3 A, TASK-0316): the question before a change of project while the document has no file.
    public const string QuestionItem = "Question";

    // The item of an answer. Its name does not depend on the language.
    internal static string AnswerItem(ChangeAnswer answer) => $"{QuestionItem}:{answer}";

    // ADR-0102 item 6 (TASK-0316): the item of a recent row is its path.
    public static string RecentItem(string path) => $"Recent:{path}";

    private IReadOnlyList<string>? _home;
    private bool _homeProjects = true;
    private bool _homeBack;
    private (string Code, string Text)? _message;
    private bool _question;

    // True while the home screen shows.
    internal bool HomeShown => _home is not null;

    // Shows the home screen with the paths of the recent projects, or hides it with null. ADR-0102 item 1: a host with no
    // files (the phone) shows no "Open project..." and no recent rows.
    // ADR-0168 item 6 (TASK-0408): the home screen closes the sheet page and the pad of a sheet (finding V195).
    // ADR-0222 item 3: back gives "Back to the document", when the home screen opens over an open document.
    public void ShowHome(IReadOnlyList<string>? recent, bool projects = true, bool back = false)
    {
        (_home, _homeProjects, _homeBack) = (recent, projects, back && recent is not null);
        if (recent is not null)
        {
            ClosePage();
            _sheetPad = null;
        }
    }

    // ADR-0102 item 5: shows or hides the question before a change of project.
    public void ShowQuestion(bool shown) => _question = shown;

    internal bool QuestionShown => _question;

    // Shows the message of a file that does not open, or hides it with null.
    // ADR-0224 item 4 (phase R41, TASK-0536): project is true for a refusal of the open of a project, so "Choose another file"
    // opens the dialog of a project. Until TASK-0536 it opened the dialog of an STL file after each refusal.
    public void ShowMessage((string Code, string Text)? message, bool project = false) => (_message, _messageProject) = (message, project);

    private bool _messageProject;

    internal (string Code, string Text)? Message => _message;

    private void Home(Vector2 displaySize, IReadOnlyList<string> recent)
    {
        var width = Math.Min(420f, displaySize.X - 32f - _inset.X - _inset.Z);
        ImGui.SetNextWindowPos(new Vector2(displaySize.X / 2f, displaySize.Y / 2f), ImGuiCond.Always, new Vector2(0.5f, 0.5f));
        ImGui.SetNextWindowSize(new Vector2(width, 0f), ImGuiCond.Always);
        // ADR-0172 item 3 (TASK-0418): the home screen is at most as high as the display less its margins, and a long list of
        // recent projects scrolls. Until TASK-0418 the last recent project was under the bottom edge at 640 by 360.
        ImGui.SetNextWindowSizeConstraints(new Vector2(width, 0f), new Vector2(width, Math.Max(displaySize.Y - 32f - _inset.Y - _inset.W, LeastControlHeight)));
        if (ImGui.Begin("3DEngine###Home", ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings))
        {
            var full = new Vector2(-1f, LeastControlHeight);
            // ADR-0222 item 3 (phase R48, TASK-0532): the home screen that "Start" opened goes back to the document. Until
            // TASK-0532 it had no way back, and the Back key of the phone left the app (B5).
            if (_homeBack)
            {
                if (ImGui.Button(BackToDocumentLabel, full))
                    _actions.Add(new CloseHomeAction());
                Item(BackToDocumentLabel);
            }

            // ADR-0102 item 1 (TASK-0316): "Open project..." and "Import STL..." are two actions, so a person cannot take an
            // import for the open of a project.
            if (_homeProjects)
            {
                if (ImGui.Button(OpenProjectLabel, full))
                    _actions.Add(new OpenProjectAction());
                Item(OpenProjectLabel);
            }

            if (ImGui.Button(ImportStlLabel, full))
                _actions.Add(new ImportStlAction());
            Item(ImportStlLabel);
            if (ImGui.Button(NewPartLabel, full))
                _actions.Add(new NewPartAction());
            Item(NewPartLabel);

            Pieces.KeptWork.Draw(LeastControlHeight, _actions, _items);
            // ADR-0102 item 6 (Q2 A): the recent projects of this desktop, each with its folder in the quiet colour.
            if (_homeProjects && !(recent.Count == 0 && Pieces.KeptWork.Any))
            {
                ImGui.Spacing();
                ImGui.TextDisabled(recent.Count == 0 ? "No recent project" : "Recent projects");
                foreach (var path in recent)
                {
                    var start = ImGui.GetCursorScreenPos();
                    if (ImGui.Selectable($"{Path.GetFileNameWithoutExtension(path)}##{RecentItem(path)}", false, ImGuiSelectableFlags.None, new Vector2(0f, LeastControlHeight)))
                        _actions.Add(new OpenRecentAction(path));
                    Item(RecentItem(path));
                    var name = ImGui.CalcTextSize(Path.GetFileNameWithoutExtension(path)).X + 16f;
                    var room = ImGui.GetItemRectMax().X - start.X - name;
                    if (Path.GetDirectoryName(path) is { Length: > 0 } folder && room >= 48f)
                        ImGui.GetWindowDrawList().AddText(new Vector2(start.X + name, start.Y + ((LeastControlHeight - ImGui.GetTextLineHeight()) / 2f)),
                            ImGui.GetColorU32(ImGuiCol.TextDisabled), FitStart(folder, room));
                }
            }

            AddPanelRectangle();
        }

        ImGui.End();
    }

    private void MessageWindow(Vector2 displaySize, (string Code, string Text) message)
    {
        var width = Math.Min(480f, displaySize.X - 32f - _inset.X - _inset.Z);
        ImGui.SetNextWindowPos(new Vector2(displaySize.X / 2f, displaySize.Y / 2f), ImGuiCond.Always, new Vector2(0.5f, 0.5f));
        ImGui.SetNextWindowSize(new Vector2(width, 0f), ImGuiCond.Always);
        if (ImGui.Begin("The file did not open###Message", ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings))
        {
            ImGui.PushTextWrapPos(0f);
            ImGui.TextUnformatted(message.Text);
            ImGui.PopTextWrapPos();
            ImGui.TextDisabled(message.Code);
            var full = new Vector2(-1f, LeastControlHeight);
            if (ImGui.Button(ChooseAnotherLabel, full))
            {
                _message = null;
                _actions.Add(_messageProject ? new OpenProjectAction() : new ImportStlAction());
            }

            Item(ChooseAnotherLabel);
            if (ImGui.Button(CloseMessageLabel, full))
                _message = null;
            Item(CloseMessageLabel);
            AddPanelRectangle();
        }

        ImGui.End();
    }

    // ADR-0102 item 5 (Q3 A, TASK-0316): before a change of project while the document has no file and holds a command,
    // the window asks: the first answer saves it, the second one leaves its journal in the folder of unsaved documents
    // (ADR-0030 item 6) and changes, and the last one changes nothing. ADR-0800: its texts are in the language files.
    private void QuestionWindow(Vector2 displaySize)
    {
        var width = Math.Min(480f, displaySize.X - 32f - _inset.X - _inset.Z);
        ImGui.SetNextWindowPos(new Vector2(displaySize.X / 2f, displaySize.Y / 2f), ImGuiCond.Always, new Vector2(0.5f, 0.5f));
        ImGui.SetNextWindowSize(new Vector2(width, 0f), ImGuiCond.Always);
        if (ImGui.Begin($"{_texts.Get("unsaved.title")}###Question", ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings))
        {
            ImGui.PushTextWrapPos(0f);
            ImGui.TextUnformatted(_texts.Get("unsaved.text"));
            ImGui.PopTextWrapPos();
            Item(QuestionItem);
            var full = new Vector2(-1f, LeastControlHeight);
            foreach (var (label, answer) in new[] { (_texts.Get("unsaved.save-as"), ChangeAnswer.SaveAs), (_texts.Get("unsaved.continue"), ChangeAnswer.Discard), (_texts.Get("unsaved.back"), ChangeAnswer.Cancel) })
            {
                if (ImGui.Button($"{label}##Question", full))
                {
                    _question = false;
                    _actions.Add(new AnswerAction(answer));
                }

                Item(AnswerItem(answer));
            }

            AddPanelRectangle();
        }

        ImGui.End();
    }

    // ADR-0102: the end of the text that fits the width, after "...", so the last folders of a path stay.
    internal static string FitStart(string text, float width)
    {
        if (ImGui.CalcTextSize(text).X <= width)
            return text;
        for (var start = 1; start < text.Length; start++)
        {
            var cut = "..." + text[start..];
            if (ImGui.CalcTextSize(cut).X <= width)
                return cut;
        }

        return "...";
    }

    // "Frame" and "Start" after Redo, in the window of the anchors (see FixedControls), each as high as an anchor. ADR-0127
    // item 4 (phase R18g, TASK-0354): on a portrait display only, which has no command line.
    private void ViewButtons()
    {
        var size = new Vector2(0f, AnchorSize);
        ImGui.SameLine(0f, 16f);
        if (ImGui.Button(FrameLabel, size))
            _actions.Add(new FrameAction());
        Item(FrameLabel);
        ImGui.SameLine();
        if (ImGui.Button(StartLabel, size))
            _actions.Add(new HomeAction());
        Item(StartLabel);
    }

    private void AddPanelRectangle()
    {
        var (position, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
        _panels.Add(new Vector4(position.X, position.Y, position.X + size.X, position.Y + size.Y));
    }
}
