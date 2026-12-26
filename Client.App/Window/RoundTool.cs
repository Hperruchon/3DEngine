using System.Numerics;
using Client.Core.Models;
using Design.Core.Queries;
using ImGuiNET;

namespace Client.App.Ui;

// Row B3.4 (TASK-0691): the edges of the round in the hand over the view, at the place where they were sharp. A tap on one takes it out.
internal sealed class RoundTool
{
    private IReadOnlyList<(Vector2 A, Vector2 B)> _lines = [];

    // The number of lines of the last frame, for a test.
    internal int Drawn { get; private set; }

    public void Show(IReadOnlyList<FaceSegment> edges, Camera camera, double width, double height)
        => _lines = FaceOverlay.Of(edges, camera, width, height);

    public void Draw()
    {
        foreach (var (a, b) in _lines)
            Theme.Cased(ImGui.GetBackgroundDrawList(), a, b, Theme.Accent, 1.5f);
        Drawn = _lines.Count;
    }
}
