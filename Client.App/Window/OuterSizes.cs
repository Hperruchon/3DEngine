using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.15 (TASK-0683): the outer sizes of the whole and of the selected part, as values on the edges of their boxes. They show while the person asks for the sizes. The plates take no tap.
internal sealed class OuterSizes
{
    // The plate and the dimension line of each size of this frame.
    public List<(string Text, DimensionOverlay.Mark Mark, Vector2 From, Vector2 To, Vector4 Plate)> Plates { get; } = [];

    // The size of a plate: the text in the font of a value, and the padding of a pill.
    private static Vector2 PlateSize(string text, ImFontPtr font) => font.CalcTextSizeA(Theme.FontSize, float.MaxValue, 0f, text) + (SizeLabels.Padding * 2f);

    private const float DimensionLineWidth = 1.5f;
    private const float ArrowLength = 12f;
    private const float ArrowHalfWidth = 5f;

    // The dimensions of the selected body have the colour of the selection, the
    // colour of its edges in the scene (SceneRenderer.SelectedEdgeColour, 1.0, 0.55, 0.1), and the overall dimensions have
    // a neutral grey, the colour of a quiet text of the chrome (#8a939f).
    internal const uint SelectionDimensionColour = 0xFF1A8CFF;
    internal const uint OverallDimensionColour = 0xFF9F938A;

    // While a preview shows, the dimensions of the selected body
    // take the colour of its edges in the scene then, the accent (SceneRenderer.PreviewSelectedEdgeColour), apart from the
    // amber of a proposal.
    internal const uint PreviewSelectionDimensionColour = Theme.Accent;

    // The widest name of the selected body on a plate, in pixels. The
    // word "Overall" left the plates of the whole; their kind word "Outside" and their grey colour mark them.
    internal const float DimensionNameWidth = 180f;

    // The text of a plate: the name of the selected body, or its kind and a short identifier as its row, before
    // the value of its box. A plate of the whole is its value only, as "Outside 1200 mm".
    private static string PlateText(DimensionOverlay.Measured measured, LiveBody? selected, ImFontPtr font)
    {
        // A gap says its kind and its value only, as "Opening 562 mm".
        if (measured.Mark == DimensionOverlay.Mark.Gap)
            return measured.Text;
        if (measured.Mark == DimensionOverlay.Mark.Overall || selected is null)
            return measured.Text;
        var name = selected.Name ?? $"{selected.ShownKind} {selected.ShownId.ToString()[..8]}";
        ImGui.PushFont(font);
        name = Theme.Fit(name, DimensionNameWidth);
        ImGui.PopFont();
        return $"{name} · {measured.Text}";
    }

    // Each dimension as a value on an edge: a plate outside the outline of its
    // box, the dimension line through the plate, parallel to the measured edge, with an arrow at each end, and an extension
    // line from each end of the edge. The frame draws them after the ring and the history arc, so that the placement knows
    // their rectangles, but on the first channel of the background list, under them.
    public void Draw(DimensionOverlay.Strokes dimensions, Vector2 display, LiveBody? selected, bool proposal, IReadOnlyList<Vector4> covers, ImFontPtr font)
    {
        Plates.Clear();
        var list = ImGui.GetBackgroundDrawList();
        var measures = dimensions.Measures;
        var texts = measures.Select(measured => PlateText(measured, selected, font)).ToList();
        var labels = new List<DimensionOverlay.Label>(measures.Count);
        for (var i = 0; i < measures.Count; i++)
        {
            var line = measures[i].Line;
            var plate = PlateSize(texts[i], font);
            labels.Add(new DimensionOverlay.Label(EdgeValues.Placed(line) + (line.Normal * SizeLabels.Half(plate, line.Normal)) - (plate / 2f), texts[i], measures[i].Mark));
        }

        // Finding V79 of the codebase review of 2026-11-05: the labels go apart, with the size of their plates.
        // The plates of the selected body are placed first, so they stay nearest to their body, and the
        // plates of the whole move when they meet them.
        var order = Enumerable.Range(0, measures.Count).OrderBy(i => measures[i].Mark != DimensionOverlay.Mark.Overall ? 0 : 1).ToList();
        var placed = DimensionOverlay.Place([.. order.Select(i => labels[i])], text => PlateSize(text, font), display, covers);
        var labelOf = new DimensionOverlay.Label[measures.Count];
        for (var k = 0; k < order.Count; k++)
            labelOf[order[k]] = placed[k];

        for (var i = 0; i < measures.Count; i++)
        {
            var (label, line) = (labelOf[i], measures[i].Line);
            var colour = Ink(label.Mark);
            var plate = PlateSize(label.Text, font);
            var (min, max) = (label.At, label.At + plate);
            var middle = (min + max) / 2f;

            // The dimension line goes through the middle of the plate, so it follows a plate that the
            // placement moves along the normal. A leader goes from its point to the plate.
            Vector2 from, to;
            if (line.Leader)
            {
                (from, to) = (line.A + (line.Normal * SizeLabels.Gap), middle);
                Theme.Cased(list, from, to, colour, DimensionLineWidth);
            }
            else
            {
                var shift = Vector2.Dot(middle - ((line.A + line.B) / 2f), line.Normal);
                (from, to) = (line.A + (line.Normal * shift), line.B + (line.Normal * shift));
                Theme.Cased(list, line.A + (line.Normal * SizeLabels.Gap), from + (line.Normal * SizeLabels.Past), colour, DimensionLineWidth);
                Theme.Cased(list, line.B + (line.Normal * SizeLabels.Gap), to + (line.Normal * SizeLabels.Past), colour, DimensionLineWidth);
                Theme.Cased(list, from, to, colour, DimensionLineWidth);
                var along = to - from;
                if (along.Length() > 2 * ArrowLength)
                {
                    var unit = Vector2.Normalize(along);
                    var side = new Vector2(-unit.Y, unit.X) * ArrowHalfWidth;
                    list.AddTriangleFilled(from, from + (unit * ArrowLength) + side, from + (unit * ArrowLength) - side, colour);
                    list.AddTriangleFilled(to, to - (unit * ArrowLength) + side, to - (unit * ArrowLength) - side, colour);
                }
            }

            Plates.Add((label.Text, label.Mark, from, to, new Vector4(min.X, min.Y, max.X, max.Y)));
        }

        // The plate is the pill of a value on an edge, with the ground of the scene and an outline of the colour
        // of its box; it takes no tap. The plates come after each line, so no line crosses a plate, and the plates of the
        // selected body come last, over those of the whole.
        foreach (var (text, mark, _, _, plate) in Plates.OrderBy(entry => entry.Mark != DimensionOverlay.Mark.Overall ? 1 : 0))
        {
            var (min, max) = (new Vector2(plate.X, plate.Y), new Vector2(plate.Z, plate.W));
            var round = (max.Y - min.Y) / 2f;
            list.AddRectFilled(min, max, Theme.Plate(0.85f), round);
            list.AddRect(min, max, Ink(mark), round, ImDrawFlags.None, 1.5f);
            list.AddText(font, Theme.FontSize, min + SizeLabels.Padding, Ink(mark), text);
        }

        // A gap has the colour of the selection.
        uint Ink(DimensionOverlay.Mark mark) => mark != DimensionOverlay.Mark.Overall ? proposal ? PreviewSelectionDimensionColour : SelectionDimensionColour : OverallDimensionColour;
    }
}
