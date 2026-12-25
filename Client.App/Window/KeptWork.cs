using System.Globalization;
using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row P0.502 (TASK-0665, ADR-0205 item 4): the rows of the start screen for the work that is not saved. A touch on a row opens it. "Delete"
// asks one time in the row, because no undo brings the work back.
internal sealed class KeptWork(WindowTexts texts)
{
    // The keys of the drawn items, each before the path of its file.
    public const string Open = "KeptWork open ", DeleteButton = "KeptWork delete ", Confirm = "KeptWork confirm ", Keep = "KeptWork keep ", More = "KeptWork more";

    // A finger does not scroll the window, so the rows come in groups that fit on a phone.
    private const int Shown = 5;

    private IReadOnlyList<KeptFile> _files = [];

    // The file whose row asks before the delete, or null.
    private string? _asking;
    private int _first;

    public bool Any => _files.Count > 0;

    public void Show(IReadOnlyList<KeptFile> files) => (_files, _asking, _first) = (files, null, 0);

    // Draws the rows in the window that is open now. least is the least height of a control, and items gets the rectangle of each one.
    public void Draw(float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        if (!Any)
            return;
        ImGui.Spacing();
        ImGui.TextDisabled(texts.Get("kept.title"));
        foreach (var file in _files.Skip(_first).Take(Shown))
        {
            if (file.Path == _asking)
                Question(file.Path, least, actions, items);
            else
                Row(file, least, actions, items);
        }

        if (_files.Count <= Shown)
            return;
        if (ImGui.Button($"{texts.Get("kept.more")}##{More}", new Vector2(-1f, least)))
            _first = _first + Shown < _files.Count ? _first + Shown : 0;
        Item(More, items);
    }

    // The name and the time of the last change, one under the other, and the cross of the delete at the right.
    private void Row(KeptFile file, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var line = ImGui.GetTextLineHeight();
        var height = Math.Max(least, (2f * line) + 8f);
        var room = ImGui.GetContentRegionAvail().X - height - ImGui.GetStyle().ItemSpacing.X;
        var at = ImGui.GetCursorScreenPos();
        if (ImGui.Button($"##{Open}{file.Path}", new Vector2(room, height)))
            actions.Add(new OpenKeptAction(file.Path));
        Item(Open + file.Path, items);
        var list = ImGui.GetWindowDrawList();
        list.PushClipRect(at, at + new Vector2(room - 8f, height), true);
        var top = at + new Vector2(10f, (height - (2f * line)) / 2f);
        list.AddText(top, ImGui.GetColorU32(ImGuiCol.Text), file.Name ?? texts.Get("kept.no-name"));
        list.AddText(top + new Vector2(0f, line), ImGui.GetColorU32(ImGuiCol.TextDisabled), file.Written.ToString("g", CultureInfo.CurrentUICulture));
        list.PopClipRect();
        ImGui.SameLine();
        if (ImGui.Button($"##{DeleteButton}{file.Path}", new Vector2(height, height)))
            _asking = file.Path;
        Item(DeleteButton + file.Path, items);
        var middle = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2f;
        list.AddLine(middle - new Vector2(7f, 7f), middle + new Vector2(7f, 7f), ImGui.GetColorU32(ImGuiCol.Text), 2f);
        list.AddLine(middle + new Vector2(-7f, 7f), middle + new Vector2(7f, -7f), ImGui.GetColorU32(ImGuiCol.Text), 2f);
    }

    // "Keep" is at the right, where the cross was, so a second touch at the same place deletes nothing.
    private void Question(string path, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        ImGui.TextUnformatted(texts.Get("kept.question"));
        var half = new Vector2((ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2f, least);
        if (ImGui.Button($"{texts.Get("kept.delete")}##{Confirm}{path}", half))
            actions.Add(new DeleteKeptAction(path));
        Item(Confirm + path, items);
        ImGui.SameLine();
        if (ImGui.Button($"{texts.Get("kept.keep")}##{Keep}{path}", half))
            _asking = null;
        Item(Keep + path, items);
    }

    private static void Item(string key, IDictionary<string, Vector4> items)
    {
        var (low, high) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        items[key] = new Vector4(low.X, low.Y, high.X, high.Y);
    }
}
