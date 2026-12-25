using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row P0.502 (TASK-0665, ADR-0205 item 3): the notice on a file: a save that failed, with its reason and the place of the work, or a file
// whose end was damaged. It stays over the window until the person closes it, because the failure can come while nobody looks.
internal sealed class SaveNotice(WindowTexts texts)
{
    // The keys of the drawn items.
    public const string SaveAsButton = "SaveNotice save as", CloseButton = "SaveNotice close";

    private const float Widest = 480f, Margin = 16f;

    private FileNotice? _notice;

    public void Show(FileNotice? notice) => _notice = notice;

    // Draws the notice, and gives its rectangle, or null when there is none. items gets the rectangle of each control.
    public Vector4? Draw(Vector2 display, Vector4 inset, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        if (_notice is not { } notice)
            return null;
        ImGui.SetNextWindowPos(display / 2f, ImGuiCond.Always, new Vector2(0.5f, 0.5f));
        ImGui.SetNextWindowSize(new Vector2(Math.Min(Widest, display.X - (2f * Margin) - inset.X - inset.Z), 0f), ImGuiCond.Always);
        // A press on a window behind it does not bring that window over the notice.
        if (!ImGui.IsAnyItemActive())
            ImGui.SetNextWindowFocus();
        Vector4 box = default;
        if (ImGui.Begin($"{notice.Title}###SaveNotice", ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings))
        {
            ImGui.PushTextWrapPos(0f);
            ImGui.TextUnformatted(notice.Text);
            ImGui.PopTextWrapPos();
            ImGui.Spacing();
            if (notice.SaveAs && Pressed(texts.Get("unsaved.save-as"), SaveAsButton, least, items))
            {
                actions.Add(new CloseNoticeAction(notice));
                actions.Add(new SaveAsAction());
            }

            if (Pressed(texts.Get("notice.close"), CloseButton, least, items))
                actions.Add(new CloseNoticeAction(notice));
            var (at, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
            box = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
        }

        ImGui.End();
        return box;
    }

    private static bool Pressed(string label, string key, float least, IDictionary<string, Vector4> items)
    {
        var pressed = ImGui.Button($"{label}##{key}", new Vector2(-1f, least));
        var (low, high) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        items[key] = new Vector4(low.X, low.Y, high.X, high.Y);
        return pressed;
    }
}
