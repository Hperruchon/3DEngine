using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.15 (TASK-0683): the paper of the lines of a flat view. It covers the shaded parts while the switch is on.
internal sealed class LinePaper(WindowTexts texts)
{
    // The chain of a centre line in pixels: a long dash, a gap, a short dash and a gap.
    internal static readonly IReadOnlyList<float> CentreChain = [12f, 3f, 2f, 3f];
    private const float PaperRounding = 6f;

    private IReadOnlyList<ViewLines.Stroke>? _strokes;
    private bool _pending;

    // The switch. It stays across the views; the lines show in a flat view only.
    public bool On { get; set; }

    // The view of this frame has lines.
    public bool Waits => _strokes is not null;

    // The texts of the parts that the view skips, at the lower left of the paper.
    public IReadOnlyList<string> Notes { get; private set; } = [];

    // The paper in this frame: left, top, right, bottom.
    public Vector4? Shown { get; private set; }

    // The host gives the lines before each frame, and true while it reads new ones; null shows no paper.
    public void Show(IReadOnlyList<ViewLines.Stroke>? strokes, bool pending = false, IReadOnlyList<string>? notes = null)
        => (_strokes, _pending, Notes) = (strokes, strokes is not null && pending, strokes is null ? [] : notes ?? []);

    // The paper and the lines of a flat view with the switch "Lines" on, first on the background list,
    // under each other mark of the scene: a light paper on the free part of the scene of the last frame, the visible lines of 2
    // pixels and the hidden lines of 1 pixel with dashes, in ink, cut at the paper, and a text while a read runs. The paper
    // covers the shaded bodies, their edges and the images, so the view has no fill.
    public void Draw(Vector4 room)
    {
        Shown = null;
        if (_strokes is not { } strokes)
            return;
        Shown = room;
        var list = ImGui.GetBackgroundDrawList();
        var (low, high) = (new Vector2(room.X, room.Y), new Vector2(room.Z, room.W));
        list.AddRectFilled(low, high, Theme.Paper, PaperRounding);
        list.PushClipRect(low, high, true);
        foreach (var stroke in strokes)
        {
            // A centre line is a thin chain, as on the sheet.
            if (stroke.Centre)
            {
                foreach (var (a, b) in ViewLines.Dashes(stroke.Points, CentreChain))
                    list.AddLine(a, b, Theme.Ink, Theme.HiddenLineWidth);
            }
            else if (stroke.Visible)
            {
                var points = stroke.Points.ToArray();
                list.AddPolyline(ref points[0], points.Length, Theme.Ink, ImDrawFlags.None, Theme.VisibleLineWidth);
            }
            else
            {
                foreach (var (a, b) in ViewLines.Dashes(stroke.Points, Theme.HiddenDashOn, Theme.HiddenDashOff))
                    list.AddLine(a, b, Theme.Ink, Theme.HiddenLineWidth);
            }
        }

        if (_pending)
            list.AddText(low + new Vector2(12f, 8f), Theme.Ink, texts.Get("view.lines-reading"));
        var line = ImGui.GetTextLineHeightWithSpacing();
        for (var i = 0; i < Notes.Count; i++)
            list.AddText(new Vector2(low.X + 12f, high.Y - 8f - ((Notes.Count - i) * line)), Theme.Ink, Notes[i]);
        list.PopClipRect();
    }
}
