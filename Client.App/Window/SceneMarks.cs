using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.15 (TASK-0683): the marks over the scene that take no tap: the selected face and edge, the targets of a proposal, and the
// sketches with the plate of the active one.
internal sealed class SceneMarks(WindowTexts texts)
{
    // The colour of the lines and the points of a sketch, as ImGui packs
    // it (alpha, blue, green, red), and their sizes in pixels of the window.
    internal const uint SketchColour = 0xFF30C8F0;
    private const float SketchLineWidth = 2f;
    private const float SketchPointRadius = 4f;

    // A selected item in white and wider, and each sketch that is not active in grey.
    internal const uint SelectedColour = 0xFFFFFFFF;

    // The mark of a snap: a square of 12 pixels (ABGR). Magenta, the one hue that the chrome,
    // the sketch and the axes do not use.
    internal const uint SnapColour = Theme.Snap;
    private const float SnapHalfSize = 6f;
    internal const uint OtherSketchColour = Theme.OtherSketch;

    // A line or a point of a reference of the sketch, dim.
    internal const uint ReferenceColour = Theme.Reference;
    private const float SelectedLineWidth = 4f;
    private const float SelectedPointRadius = 7f;
    private const float RingRadius = 12f;

    // The outline of the selected face, in the colour and the width of a
    // selected item, on the background list, over the scene and under each window of the panel.
    public static void FaceOutline(FaceLine face)
    {
        var list = ImGui.GetBackgroundDrawList();
        foreach (var (a, b) in face.Outline)
            Theme.Cased(list, a, b, SelectedColour, SelectedLineWidth);

        // The selected edge over the outline, wider.
        foreach (var (a, b) in face.Edge ?? [])
            Theme.Cased(list, a, b, SelectedColour, SelectedEdgeWidth);

        // The arrow of the face in the colour of a selected item, with its knob, and the
        // value during a drag beside the knob.
        if (face.Arrow is { } arrow)
        {
            Theme.Cased(list, arrow.Foot, arrow.Tip, SelectedColour, SelectedLineWidth);
            list.AddCircleFilled(arrow.Tip, FaceDrag.KnobPoints + Theme.CasingWidth, Theme.Casing);
            list.AddCircleFilled(arrow.Tip, FaceDrag.KnobPoints, SelectedColour);
            if (face.ArrowText is { } text)
            {
                var at = arrow.Tip + new Vector2(FaceDrag.KnobPoints * 2, -ImGui.GetTextLineHeight() / 2);
                list.AddText(at + Vector2.One, Theme.Casing, text);
                list.AddText(at, SelectedColour, text);
            }
        }
    }

    private const float SelectedEdgeWidth = 8f;

    // The count of the amber lines and fills of the targets in the last frame, for a test.
    internal int TargetStrokes { get; private set; }

    // The light amber of the fill of a face target: the amber of a proposal (Theme.Amber) at an alpha of 0x40.
    internal const uint TargetFillColour = (Theme.Amber & 0x00FFFFFFu) | 0x40000000u;

    // Each target as a selection is drawn, in the amber of a proposal: the
    // edges of a body target in the width of a selected line, the fill and the outline of a face target, and an edge target wider,
    // as a selected edge. Each line has the dark casing of a mark of the viewport.
    public void Targets(TargetLines targets)
    {
        TargetStrokes = 0;
        var list = ImGui.GetBackgroundDrawList();
        foreach (var corners in targets.Fills)
        {
            var points = corners.ToArray();
            list.AddConcavePolyFilled(ref points[0], points.Length, TargetFillColour);
            TargetStrokes++;
        }

        foreach (var (lines, width) in new[] { (targets.Body, SelectedLineWidth), (targets.Face, SelectedLineWidth), (targets.Edge, SelectedEdgeWidth) })
        {
            foreach (var (a, b) in lines)
            {
                Theme.Cased(list, a, b, Theme.Amber, width);
                TargetStrokes++;
            }
        }
    }

    // The sketches, read only, on the background list of ImGui, so they
    // come over the scene and under each window of the panel.
    // The item of the label of the plate and of its caption, for a test.
    public const string PlateLabelItem = "Plate:label";
    public const string PlateCaptionItem = "Plate:caption";

    // The plate of the active sketch, as the render: a fill and an edge of the accent with a glow, under the
    // lines of the sketch.
    public static void Plate(SketchOverlay.Strokes sketches, Design.Core.Queries.SketchInfo? active)
    {
        if (sketches.Plate is not { Count: 4 } corners || active is null)
            return;
        var list = ImGui.GetBackgroundDrawList();
        var points = corners.ToArray();
        list.AddConvexPolyFilled(ref points[0], points.Length, PlateAccent(0.10f));
        foreach (var (width, alpha) in new[] { (7f, 0.12f), (1.5f, 0.9f) })
        {
            for (var i = 0; i < 4; i++)
                list.AddLine(points[i], points[(i + 1) % 4], PlateAccent(alpha), width);
        }
    }

    // Over the lines of the sketch, under the plate and left of the tools of the ring at the right: the name and
    // the state of the sketch in capitals in the accent, on the ground of the scene, and, while the sketch is under its body,
    // the caption under them. Both end at the middle of the plate. The render puts the name along the far edge of the plate;
    // there the values on the edges and the body cover it, so it is under the plate with the caption.
    public void PlateText(SketchOverlay.Strokes sketches, Design.Core.Queries.SketchInfo? active, string title, string state, float left, IDictionary<string, Vector4> items)
    {
        if (sketches.Plate is not { Count: 4 } corners || active is null)
            return;
        var list = ImGui.GetBackgroundDrawList();
        var bottom = corners.Max(point => point.Y);
        var middle = (corners.Min(point => point.X) + corners.Max(point => point.X)) / 2f;

        var label = $"{title}{(Theme.Small(ImGui.GetIO().DisplaySize) ? "\n" : " · ")}{state}".ToUpperInvariant();
        var size = ImGui.CalcTextSize(label);
        var at = new Vector2(Math.Max(left, middle - size.X), bottom + 12f);
        list.AddRectFilled(at - new Vector2(6f, 3f), at + size + new Vector2(6f, 3f), Theme.Plate(0.85f), 4f);
        list.AddText(at, PlateAccent(0.95f), label);
        items[PlateLabelItem] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
        if (sketches.Under)
        {
            var caption = string.Join(" ", texts.Get("sketch.under-body").ToUpperInvariant().ToCharArray()).Replace("   ", "  ");
            var extent = ImGui.CalcTextSize(caption);
            var place = new Vector2(Math.Max(left, middle - extent.X), at.Y + size.Y + 8f);
            list.AddText(place, ImGui.GetColorU32(ImGuiCol.TextDisabled), caption);
            items[PlateCaptionItem] = new Vector4(place.X, place.Y, place.X + extent.X, place.Y + extent.Y);
        }
    }

    private static uint PlateAccent(float alpha) => (Theme.Accent & 0x00FFFFFFu) | ((uint)(alpha * 255f) << 24);

    public static void Sketches(SketchOverlay.Strokes sketches)
    {
        var list = ImGui.GetBackgroundDrawList();
        foreach (var line in sketches.Lines)
            Theme.Cased(list, line.A, line.B, Colour(line.Mark), line.Mark == SketchOverlay.Mark.Selected ? SelectedLineWidth : SketchLineWidth);
        foreach (var point in sketches.Points)
        {
            var radius = point.Mark == SketchOverlay.Mark.Selected ? SelectedPointRadius : SketchPointRadius;
            list.AddCircleFilled(point.At, radius + Theme.CasingWidth, Theme.Casing);
            list.AddCircleFilled(point.At, radius, Colour(point.Mark));
        }
        foreach (var ring in sketches.Rings)
        {
            list.AddCircle(ring, RingRadius, Theme.Casing, 0, SketchLineWidth + (2 * Theme.CasingWidth));
            list.AddCircle(ring, RingRadius, SketchColour, 0, SketchLineWidth);
        }
        // A square at the point that a tap under the mouse would take.
        if (sketches.Snap is { } snap)
        {
            list.AddRect(snap - new Vector2(SnapHalfSize), snap + new Vector2(SnapHalfSize), Theme.Casing, 0, ImDrawFlags.None, SketchLineWidth + (2 * Theme.CasingWidth));
            list.AddRect(snap - new Vector2(SnapHalfSize), snap + new Vector2(SnapHalfSize), SnapColour, 0, ImDrawFlags.None, SketchLineWidth);
        }
        foreach (var label in sketches.Labels)
            list.AddText(label.At, SketchColour, label.Text);
    }

    private static uint Colour(SketchOverlay.Mark mark) => mark switch
    {
        SketchOverlay.Mark.Selected => SelectedColour,
        SketchOverlay.Mark.Other => OtherSketchColour,
        SketchOverlay.Mark.Reference => ReferenceColour,
        _ => SketchColour,
    };
}
