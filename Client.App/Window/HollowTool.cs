using System.Numerics;
using Client.Core.Models;
using Design.Core.Queries;
using ImGuiNET;

namespace Client.App.Ui;

// Row B4.4 (TASK-0690): the part of the choice over the view, with its inside sizes, before « Créer ». They are lines of the client (ADR-0007).
internal sealed class HollowTool
{
    private const float Width = 1.5f;

    private IReadOnlyList<(Vector2 A, Vector2 B)> _lines = [];
    private Vector2 _at;

    // The number of lines and the words of the last frame, for a test.
    internal int Drawn { get; private set; }

    internal string? Label { get; private set; }

    public void Show(IReadOnlyList<FaceEntry> faces, string? label, Camera camera, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(faces);
        _lines = [.. faces.Where(face => FaceOverlay.Seen(face, camera)).SelectMany(face => FaceOverlay.Of(face.Outline, camera, width, height))];
        Label = _lines.Count == 0 ? null : label;
        if (Label is null)
            return;
        var (least, most) = (_lines.Aggregate(_lines[0].A, (low, line) => Vector2.Min(low, Vector2.Min(line.A, line.B))), _lines.Aggregate(_lines[0].A, (high, line) => Vector2.Max(high, Vector2.Max(line.A, line.B))));
        _at = (least + most) / 2f;
    }

    public void Draw()
    {
        var list = ImGui.GetBackgroundDrawList();
        foreach (var (a, b) in _lines)
            Theme.Cased(list, a, b, Theme.Accent, Width);
        Drawn = _lines.Count;
        if (Label is null)
            return;
        var (size, room) = (ImGui.CalcTextSize(Label), ImGui.GetStyle().FramePadding);
        var corner = _at - (size / 2f);
        list.AddRectFilled(corner - room, corner + size + room, Theme.Plate(0.9f), ImGui.GetStyle().FrameRounding);
        list.AddText(corner, ImGui.GetColorU32(ImGuiCol.Text), Label);
    }
}
