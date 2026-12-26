using System.Numerics;
using Client.Core.Models;
using Design.Core.Queries;
using ImGuiNET;

namespace Client.App.Ui;

// Row B5.12 (TASK-0693): the tongue and the groove of the card « Languette » over the view, before « Créer », and the place that a refusal names.
internal sealed class TongueTool
{
    private const float Ring = 11f;

    private IReadOnlyList<(Vector2 A, Vector2 B)> _lines = [];

    private Vector2? _mark;

    // What the last frame drew, for a test.
    internal (int Lines, Vector2? Mark) Drawn { get; private set; }

    public void Show(IReadOnlyList<FaceSegment> lines, (double X, double Y, double Z)? mark, Camera camera, double width, double height)
    {
        _lines = FaceOverlay.Of(lines, camera, width, height);
        _mark = mark is { } place && SketchOverlay.Segment(camera, width, height, place, place) is { } dot ? dot.A : null;
    }

    public void Draw()
    {
        var list = ImGui.GetBackgroundDrawList();
        foreach (var (a, b) in _lines)
            Theme.Cased(list, a, b, Theme.Accent, 1.5f);
        if (_mark is { } at)
        {
            list.AddCircle(at, Ring, Theme.Casing, 0, 5f);
            list.AddCircle(at, Ring, Theme.Refused, 0, 2.5f);
        }

        Drawn = (_lines.Count, _mark);
    }
}
