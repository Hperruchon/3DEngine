using System.Numerics;
using Engine.Core.Queries;
using ThreeDEngine.Core.Models;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;
using ThreeDEngine.Vulkan;

namespace ThreeDEngine.ImageTests;

// ADR-0125 (phase R20c, TASK-0352): each dimension says what it measures, on a plate outside the outline of its box, and no
// plate goes under the status line, the ring or the history arc. The scene is the niche of the UX test of 2026-11-10: a
// panel "Cote gauche" of 18 by 400 by 800 at the left of a whole of 3400 by 400 by 2350, with the z axis up, at 1280 by 720.
// ADR-0125 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class DimensionLabelsTests
{
    private static readonly Vector2 Display = new(1280, 720);

    private static readonly LiveBody Panel = new(Guid.Parse("72000000-0000-0000-0000-000000000001"), "Extrude", "Cote gauche", true);
    private static readonly LiveBody Unnamed = new(Guid.Parse("72000000-0000-0000-0000-000000000002"), "Box", null, true);
    private static readonly Guid Sketch = Guid.Parse("72000000-0000-0000-0000-000000000003");

    private static readonly ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) Whole = ((0, 0, 0), (3400, 400, 2350));
    private static readonly ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) Board = ((1300, 0, 700), (1318, 400, 1500));

    private static readonly IReadOnlyList<HistoryStep> Steps =
    [
        new(Panel.Id, "Extrude", "Cote gauche", GetFeaturesQueryHandler.Correct, null, HistoryTap.SelectBody),
        new(Sketch, "CreateSketch", "Profile on XZ", GetFeaturesQueryHandler.Correct, null, HistoryTap.EditSketch, MadeFrom: true),
    ];

    private static Camera Camera()
    {
        var camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 20, FarPlane = 50000f };
        camera.Frame(Whole.Min, Whole.Max, Display.X / Display.Y);
        return camera;
    }

    private static Vector2? Pixel(Camera camera, (double X, double Y, double Z) point)
        => SketchOverlay.Segment(camera, Display.X, Display.Y, point, point)?.A;

    private static Vector2 Centre(Camera camera, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) box)
        => Pixel(camera, ((box.Min.X + box.Max.X) / 2, (box.Min.Y + box.Max.Y) / 2, (box.Min.Z + box.Max.Z) / 2))!.Value;

    // The frame of the window with the dimensions on, the panel selected, its ring and its history arc.
    private static (DesktopUi Ui, DimensionOverlay.Strokes Strokes, Camera Camera) Shown(LiveBody selected, Vector2? display = null)
    {
        var size = display ?? Display;
        var camera = Camera();
        // ADR-0234 item 1 (TASK-0546): the side is a board, so the line of its thin axis says "Thickness".
        var strokes = DimensionOverlay.Of(Whole, Board, camera, size.X, size.Y, "mm", board: true);
        var ui = new DesktopUi("http://127.0.0.1:5180", Engine.Contracts.Document.Millimetre);
        LiveBody[] bodies = [selected, new(Guid.Parse("72000000-0000-0000-0000-000000000009"), "Extrude", "Fond", true)];
        for (var frame = 0; frame < 3; frame++)
            ui.Frame(1f / 60f, size, Vector2.One, bodies, selected.Id, dimensions: strokes, ringCentre: Centre(camera, Board), history: Steps);
        return (ui, strokes, camera);
    }

    // True when a point is within 3 pixels of a segment.
    private static bool OnSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        var along = b - a;
        var k = along.LengthSquared() == 0 ? 0f : Math.Clamp(Vector2.Dot(point - a, along) / along.LengthSquared(), 0f, 1f);
        return Vector2.Distance(point, a + (along * k)) <= 3f;
    }

    private static bool Overlap(Vector4 a, Vector4 b) => a.X < b.Z && a.Z > b.X && a.Y < b.W && a.W > b.Y;

    // Items 1 and 2: a plate of the selected body gives its name, or its kind and a short identifier as its row; each has the
    // colour of its box. ADR-0234 item 1 (TASK-0546): each value says its kind first, and a plate of the whole has no word
    // "Overall"; the line of the thin axis of a board says "Thickness".
    [Fact]
    public void Each_Plate_Names_What_It_Measures()
    {
        using var named = Shown(Panel).Ui;
        Assert.Equal(
            ["Outside 3400 mm", "Outside 400 mm", "Outside 2350 mm", "Cote gauche · Thickness 18 mm", "Cote gauche · Outside 400 mm", "Cote gauche · Outside 800 mm"],
            named.DimensionPlates.Select(plate => plate.Text));

        using var unnamed = Shown(Unnamed).Ui;
        Assert.Equal(
            ["Outside 3400 mm", "Outside 400 mm", "Outside 2350 mm", "Box 72000000 · Thickness 18 mm", "Box 72000000 · Outside 400 mm", "Box 72000000 · Outside 800 mm"],
            unnamed.DimensionPlates.Select(plate => plate.Text));
    }

    // Item 1: the colour of the dimensions of the selected body is the colour of its edges in the scene, and the colour of the
    // whole is a grey, far from it.
    [Fact]
    public void The_Selected_Body_Has_The_Colour_Of_The_Selection_And_The_Whole_A_Grey()
    {
        static (int R, int G, int B) Bytes(uint abgr) => ((int)(abgr & 0xFF), (int)((abgr >> 8) & 0xFF), (int)((abgr >> 16) & 0xFF));
        var edge = SceneRenderer.SelectedEdgeColour;
        var selection = Bytes(DesktopUi.SelectionDimensionColour);
        Assert.Equal(((int)MathF.Round(edge.X * 255f), (int)MathF.Round(edge.Y * 255f), (int)MathF.Round(edge.Z * 255f)), selection);

        var grey = Bytes(DesktopUi.OverallDimensionColour);
        Assert.True(Math.Max(grey.R, Math.Max(grey.G, grey.B)) - Math.Min(grey.R, Math.Min(grey.G, grey.B)) <= 24, $"The colour of the whole {grey} is not a grey.");
        Assert.True(Math.Abs(grey.R - selection.R) + Math.Abs(grey.G - selection.G) + Math.Abs(grey.B - selection.B) > 200, $"The grey {grey} is near the selection {selection}.");
    }

    // Item 1 and ADR-0187 item 9 (phase R33, TASK-0470): while a preview shows, the dimensions of the selected body have the
    // colour of its edges then, the accent, and no vertex of the frame has the orange of the selection.
    [Fact]
    public void While_A_Preview_Shows_The_Selected_Body_Has_The_Colour_Of_Its_Edges_Then()
    {
        static (int R, int G, int B) Bytes(uint abgr) => ((int)(abgr & 0xFF), (int)((abgr >> 8) & 0xFF), (int)((abgr >> 16) & 0xFF));
        var edge = SceneRenderer.PreviewSelectedEdgeColour;
        Assert.Equal(((int)MathF.Round(edge.X * 255f), (int)MathF.Round(edge.Y * 255f), (int)MathF.Round(edge.Z * 255f)), Bytes(DesktopUi.PreviewSelectionDimensionColour));

        int Orange(PreviewCard? card)
        {
            var camera = Camera();
            var strokes = DimensionOverlay.Of(Whole, Board, camera, Display.X, Display.Y, "mm");
            using var ui = new DesktopUi("http://127.0.0.1:5180", Engine.Contracts.Document.Millimetre);
            LiveBody[] bodies = [Panel, new(Guid.Parse("72000000-0000-0000-0000-000000000009"), "Extrude", "Fond", true)];
            var data = UiDrawData.Empty;
            for (var frame = 0; frame < 3; frame++)
            {
                ui.ShowProposalPreview(card);
                data = ui.Frame(1f / 60f, Display, Vector2.One, bodies, Panel.Id, dimensions: strokes, ringCentre: Centre(camera, Board), history: Steps);
            }

            Assert.Equal(card is null ? DesktopUi.SelectionDimensionColour : DesktopUi.PreviewSelectionDimensionColour, ui.SelectionInk);
            return data.Vertices.Count(vertex => vertex.Colour == DesktopUi.SelectionDimensionColour);
        }

        var preview = new PreviewCard(Guid.Parse("72000000-0000-0000-0000-0000000000a1"), 1, true, null, null, null, null, [], [], [], [], 0);
        var (alone, shown) = (Orange(null), Orange(preview));
        Assert.True(alone > 0 && shown == 0, $"The frame has {alone} vertices in the orange of the selection with no preview, and {shown} with a preview.");
    }

    // Item 3: each plate is outside the outline of its box: the normal of its dimension line separates the plate from each
    // corner of the box on the screen. The plates of this scene do not move off a cover, so the test sees the rule itself.
    [Fact]
    public void Each_Plate_Is_Outside_The_Outline_Of_Its_Box()
    {
        var (ui, strokes, camera) = Shown(Panel, new Vector2(1600, 1000));
        using (ui)
        {
            Assert.Equal(6, ui.DimensionPlates.Count);
            for (var i = 0; i < strokes.Measures.Count; i++)
            {
                var (measured, plate) = (strokes.Measures[i], ui.DimensionPlates[i].Plate);
                var box = measured.Mark == DimensionOverlay.Mark.Overall ? Whole : Board;
                var corners = new[] { box.Min.X, box.Max.X }
                    .SelectMany(x => new[] { box.Min.Y, box.Max.Y }.SelectMany(y => new[] { box.Min.Z, box.Max.Z }.Select(z => (x, y, z))))
                    .Select(corner => Pixel(camera, corner)!.Value)
                    .ToList();
                var n = measured.Line.Normal;
                var reach = corners.Max(corner => Vector2.Dot(corner, n));
                var near = new[] { new Vector2(plate.X, plate.Y), new Vector2(plate.Z, plate.Y), new Vector2(plate.X, plate.W), new Vector2(plate.Z, plate.W) }
                    .Min(point => Vector2.Dot(point, n));
                Assert.True(near >= reach + EdgeValues.Gap - 0.5f, $"{ui.DimensionPlates[i].Text} at {plate} is {near - reach} pixels past the outline of its box.");
            }
        }
    }

    // Item 4: no plate is under the status line, the fixed controls, the rows, the ring or the history arc. In this scene
    // at least one plate starts under one of them, so the test fails when the placement does not read them.
    [Fact]
    public void No_Plate_Is_Under_The_Status_Line_The_Ring_Or_The_History_Arc()
    {
        var (ui, strokes, _) = Shown(Panel);
        using (ui)
        {
            var covers = new List<Vector4>([.. ui.FixedRectangles, .. ui.PanelRectangles]);
            if (ui.RowsArea is { } rows)
                covers.Add(rows);
            foreach (var label in ui.RingLabels)
            {
                foreach (var item in new[] { DesktopUi.RingTextItem(label), DesktopUi.RingIconItem(label) })
                {
                    if (ui.ItemRectangle(item) is { } rectangle)
                        covers.Add(rectangle);
                }
            }
            foreach (var item in new[] { DesktopUi.RingCaptionItem, DesktopUi.HistoryCaptionItem }
                .Concat(Steps.SelectMany(step => new[] { DesktopUi.HistoryItem(step.Id), DesktopUi.HistoryTextItem(step.Id) })))
            {
                if (ui.ItemRectangle(item) is { } rectangle)
                    covers.Add(rectangle);
            }
            Assert.NotEmpty(ui.RingLabels);
            Assert.NotNull(ui.ItemRectangle(DesktopUi.HistoryItem(Panel.Id)));

            // Where each plate starts before the placement: the place of ADR-0115 item 2.
            var starts = strokes.Measures.Select((measured, i) =>
            {
                var size = ui.PlateSize(ui.DimensionPlates[i].Text);
                var at = EdgeValues.Placed(measured.Line) + (measured.Line.Normal * DesktopUi.Half(size, measured.Line.Normal)) - (size / 2f);
                return new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
            }).ToList();
            Assert.Contains(starts, start => covers.Any(cover => Overlap(start, cover)));

            foreach (var (text, _, _, _, plate) in ui.DimensionPlates)
            {
                foreach (var cover in covers)
                    Assert.False(Overlap(plate, cover), $"{text} at {plate} is under {cover}.");
            }
        }
    }

    // Item 4: the placement moves a label off a cover: down while it can, else up, else right of it, else left of it.
    [Fact]
    public void The_Placement_Moves_A_Label_Off_A_Cover()
    {
        static Vector2 Size(string _) => new(100, 20);
        DimensionOverlay.Label[] labels =
        [
            new(new Vector2(500, 300), "A", DimensionOverlay.Mark.Overall),
            new(new Vector2(500, 690), "B", DimensionOverlay.Mark.Overall),
            new(new Vector2(40, 300), "C", DimensionOverlay.Mark.Selected),
        ];
        Vector4[] covers =
        [
            new(450, 290, 650, 330),   // over A: A goes down under it
            new(0, 660, 1280, 720),    // the status line under B: B goes up over it
            new(0, 0, 200, 720),       // a panel of the whole height under C: C goes right of it
        ];

        var placed = DimensionOverlay.Place(labels, Size, Display, covers);

        Assert.Equal(new Vector2(500, 332), placed[0].At);
        Assert.Equal(new Vector2(500, 638), placed[1].At);
        Assert.Equal(new Vector2(202, 300), placed[2].At);
    }

    // Finding V173 of the codebase review of 2026-11-14 (TASK-0356): the window of the live sketches comes after the dimensions
    // in the frame. With one live sketch, nothing selected and the dimensions of the whole on, at 1280 by 720, from 24 sides and
    // four heights of the eye, a plate is under a window or a fixed control only in the three views from the side 0 at the
    // heights 20, 35 and 50: there "Z 2350 mm" meets the plate "Y 400 mm" when it moves left, then the panel, so no move of
    // ADR-0125 item 4 frees it, and it stays at its place. Until TASK-0356 118 plates were under the window of the sketches.
    [Fact]
    public void No_Plate_Is_Under_The_Window_Of_The_Live_Sketches()
    {
        ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) whole = ((0, 0, 0), (3400, 400, 2350));
        var sketch = new SketchInfo(Sketch, Engine.Contracts.Sketch.Datums.XY.Id, "Plate", [], [], [], [], [], true, 0);
        var sketches = new SketchPanel([sketch], null, ThreeDEngine.Core.Sketching.SketchToolKind.Line, false, [], null);
        static bool Overlap(Vector4 a, Vector4 b) => a.X < b.Z && a.Z > b.X && a.Y < b.W && a.W > b.Y;
        var under = new List<string>();
        foreach (var pitch in new[] { 10f, 20f, 35f, 50f })
        {
            for (var yaw = 0; yaw < 360; yaw += 15)
            {
                var camera = new Camera { ZUp = true, YawDegrees = yaw, PitchDegrees = pitch, FarPlane = 50000f };
                camera.Frame(whole.Min, whole.Max, Display.X / Display.Y);
                var strokes = DimensionOverlay.Of(whole, null, camera, Display.X, Display.Y, "mm");
                using var ui = new DesktopUi("http://127.0.0.1:5180", Engine.Contracts.Document.Millimetre);
                for (var frame = 0; frame < 3; frame++)
                {
                    ui.Route([]);
                    ui.Frame(1f / 60f, Display, Vector2.One, [Panel], null, sketchPanel: sketches, dimensions: strokes);
                }

                var covers = ui.PanelRectangles.Concat(ui.FixedRectangles).ToList();
                under.AddRange(ui.DimensionPlates.SelectMany(plate => covers.Where(cover => Overlap(plate.Plate, cover)).Select(cover => $"{yaw}/{pitch}: {plate.Text} at {plate.Plate} under {cover}")));
            }
        }

        Assert.True(under.Count <= 3, string.Join("; ", under));
        Assert.All(under, item => Assert.StartsWith("0/", item, StringComparison.Ordinal));
    }

    // Finding V179 of the codebase review of 2026-11-14 (b) (TASK-0362): while a proposal waits on a landscape display, no plate
    // is under Reject, Accept, their words, the caption, the lines of the arc or "AGENT IS WAITING". The arc is no window, so
    // the placement reads its rectangles of the last frame. From 24 sides and four heights of the eye, with the panel selected
    // and its ring at its centre, at seven places around it and under each plate.
    [Fact]
    public void No_Plate_Is_Under_The_Arc_Of_A_Proposal()
    {
        var card = new ProposalCard(Guid.Parse("72000000-0000-0000-0000-000000000010"), "Make the panel thicker", ["Extrude 72000000 18"]);
        LiveBody[] bodies = [Panel, new(Guid.Parse("72000000-0000-0000-0000-000000000009"), "Extrude", "Fond", true)];
        Vector2[] shifts = [Vector2.Zero, new(0, 200), new(0, -150), new(-250, 0), new(250, 0), new(0, -220), new(-250, -180), new(250, -180)];
        var under = new List<string>();
        var arcs = 0;
        void Check(Camera camera, Vector2 centre, string view)
        {
            var strokes = DimensionOverlay.Of(Whole, Board, camera, Display.X, Display.Y, "mm");
            using var ui = new DesktopUi("http://127.0.0.1:5180", Engine.Contracts.Document.Millimetre);
            for (var frame = 0; frame < 3; frame++)
            {
                ui.Route([]);
                ui.Frame(1f / 60f, Display, Vector2.One, bodies, Panel.Id, dimensions: strokes, ringCentre: centre, history: Steps, proposals: [card]);
            }

            // The circles of Reject and Accept, their words, the caption and each line, as the frame drew them.
            var arc = new[] { DesktopUi.ProposalRejectItem, DesktopUi.ProposalAcceptItem }.Concat(ui.ProposalTexts.Keys)
                .Select(item => (Item: item, Box: ui.ItemRectangle(item))).Where(entry => entry.Box is not null)
                .Select(entry => (entry.Item, Box: entry.Box!.Value)).Concat(ui.ProposalWords.Select(word => (Item: "word", Box: word))).ToList();
            arcs += arc.Count > 0 ? 1 : 0;
            under.AddRange(ui.DimensionPlates.SelectMany(plate => arc.Where(cover => Overlap(plate.Plate, cover.Box))
                .Select(cover => $"{view}: {plate.Text} at {plate.Plate} under {cover.Item} {cover.Box}")));
        }

        foreach (var pitch in new[] { 10f, 20f, 35f, 50f })
        {
            for (var yaw = 0; yaw < 360; yaw += 15)
            {
                var camera = new Camera { ZUp = true, YawDegrees = yaw, PitchDegrees = pitch, FarPlane = 50000f };
                camera.Frame(Whole.Min, Whole.Max, Display.X / Display.Y);
                var centre = Centre(camera, Board);
                foreach (var shift in shifts)
                    Check(camera, centre + shift, $"{yaw}/{pitch}{shift}");

                // The lines inside the ring: the ring goes across to the place of each plate with no proposal, so that its
                // lines can come onto that place. The ring stays inside the display, so it does not go up or down.
                using var alone = new DesktopUi("http://127.0.0.1:5180", Engine.Contracts.Document.Millimetre);
                var strokes = DimensionOverlay.Of(Whole, Board, camera, Display.X, Display.Y, "mm");
                for (var frame = 0; frame < 3; frame++)
                {
                    alone.Route([]);
                    alone.Frame(1f / 60f, Display, Vector2.One, bodies, Panel.Id, dimensions: strokes, ringCentre: centre, history: Steps);
                }

                foreach (var plate in alone.DimensionPlates.Select(placed => placed.Plate))
                    Check(camera, new Vector2((plate.X + plate.Z) / 2f, centre.Y), $"{yaw}/{pitch} across to {plate}");
            }
        }

        Assert.True(arcs > 0, "No view shows the arc.");
        Assert.True(under.Count == 0, string.Join("; ", under));
    }

    // Finding V176 of the codebase review of 2026-11-14 (TASK-0356): when no move frees a label, it stays at its place, so
    // three labels under one cover of the whole window stay apart and do not go to the top edge.
    [Fact]
    public void A_Label_That_No_Move_Frees_Stays_At_Its_Place()
    {
        static Vector2 Size(string _) => new(100, 20);
        DimensionOverlay.Label[] labels =
        [
            new(new Vector2(300, 200), "A", DimensionOverlay.Mark.Overall),
            new(new Vector2(600, 400), "B", DimensionOverlay.Mark.Overall),
            new(new Vector2(900, 600), "C", DimensionOverlay.Mark.Overall),
        ];
        Vector4[] covers = [new(0, 0, 1280, 720)];

        var placed = DimensionOverlay.Place(labels, Size, Display, covers);

        Assert.Equal(labels.Select(label => label.At), placed.Select(label => label.At));
    }

    // Phase R20d (TASK-0423): the scenario of R20c in the window on 2026-11-20 found the history arc across "Overall · Y 400 mm".
    // From 24 sides and four heights of the eye, with the panel selected, its ring and its history arc, no plate lies on the
    // stroke of the arc, and in some views a plate starts on it, so the placement moved it. The test measures each plate from
    // points of the arc itself, 1/8 of a degree apart, so a cover that does not hold the whole stroke fails it.
    [Fact]
    public void No_Plate_Lies_On_The_Stroke_Of_The_History_Arc()
    {
        LiveBody[] bodies = [Panel, new(Guid.Parse("72000000-0000-0000-0000-000000000009"), "Extrude", "Fond", true)];
        var (on, started) = (new List<string>(), 0);
        foreach (var pitch in new[] { 10f, 20f, 35f, 50f })
        {
            for (var yaw = 0; yaw < 360; yaw += 15)
            {
                var camera = new Camera { ZUp = true, YawDegrees = yaw, PitchDegrees = pitch, FarPlane = 50000f };
                camera.Frame(Whole.Min, Whole.Max, Display.X / Display.Y);
                var strokes = DimensionOverlay.Of(Whole, Board, camera, Display.X, Display.Y, "mm");
                using var ui = new DesktopUi("http://127.0.0.1:5180", Engine.Contracts.Document.Millimetre);
                for (var frame = 0; frame < 3; frame++)
                    ui.Frame(1f / 60f, Display, Vector2.One, bodies, Panel.Id, dimensions: strokes, ringCentre: Centre(camera, Board), history: Steps);

                var arc = ui.HistoryArcCovers;
                Assert.Equal(DesktopUi.HistoryArcParts, arc.Count);
                var (centre, radius, upper, lower) = ui.HistoryArc!.Value;
                var points = Enumerable.Range(0, 361).Select(k => upper - ((upper - lower) * k / 360f))
                    .Select(angle => centre + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius)).ToList();
                // The distance from a point to a rectangle; 0 inside it.
                static float Distance(Vector2 point, Vector4 box)
                    => new Vector2(MathF.Max(MathF.Max(box.X - point.X, 0f), point.X - box.Z), MathF.Max(MathF.Max(box.Y - point.Y, 0f), point.Y - box.W)).Length();
                started += strokes.Measures.Select((measured, i) => (measured, i)).Count(entry =>
                {
                    var (measured, size) = (entry.measured, ui.PlateSize(ui.DimensionPlates[entry.i].Text));
                    var at = EdgeValues.Placed(measured.Line) + (measured.Line.Normal * DesktopUi.Half(size, measured.Line.Normal)) - (size / 2f);
                    return arc.Any(cover => Overlap(new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y), cover));
                });
                // The widest stroke of the glow is 2 * HistoryArcHalfWidth; a chord is 0.1 pixel at most from its arc.
                on.AddRange(ui.DimensionPlates
                    .Where(plate => points.Min(point => Distance(point, plate.Plate)) < DesktopUi.HistoryArcHalfWidth - 0.2f)
                    .Select(plate => $"{yaw}/{pitch}: {plate.Text} at {plate.Plate} on the arc"));
            }
        }

        Assert.True(started > 0, "No plate starts on the arc, so the test proves nothing.");
        Assert.True(on.Count == 0, string.Join("; ", on));
    }

    // Phase R20d (TASK-0423), ADR-0125 item 4: the scenario of R20c found a dimension line across the text "Box" of the history
    // arc. Each text of the arc has the ground of the scene behind it: the background list holds a rectangle of that colour from
    // HistoryGroundPad left of the text to HistoryGroundPad right of it, after the last dimension vertex inside it. Finding V220
    // of the codebase review of 2026-11-20: the caption "HISTORY" and the amber text of a pending step too, and the pending text
    // is a cover of a plate.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Each_Text_Of_The_History_Arc_Has_The_Ground_Of_The_Scene_Behind_It(bool pending)
    {
        var camera = Camera();
        var strokes = DimensionOverlay.Of(Whole, Board, camera, Display.X, Display.Y, "mm");
        using var ui = new DesktopUi("http://127.0.0.1:5180", Engine.Contracts.Document.Millimetre);
        LiveBody[] bodies = [Panel, new(Guid.Parse("72000000-0000-0000-0000-000000000009"), "Extrude", "Fond", true)];
        ProposalCard[]? proposals = pending
            ? [new ProposalCard(Guid.Parse("72000000-0000-0000-0000-000000000011"), "Thicker panel", ["SetExtrudeDistance 72000000 30"],
                Values: [new ProposedValue(null, null, Panel.Id, 30) { Name = "Cote gauche", Label = ProposedValues.DistanceLabel }])]
            : null;
        var drawn = UiDrawData.Empty;
        for (var frame = 0; frame < 3; frame++)
            drawn = ui.Frame(1f / 60f, Display, Vector2.One, bodies, Panel.Id, dimensions: strokes, ringCentre: Centre(camera, Board), history: Steps, proposals: proposals);

        Assert.NotEmpty(strokes.Measures);
        var vertices = drawn.Vertices;
        var ground = Theme.Plate(1f);
        Assert.Contains(vertices, vertex => vertex.Colour is DesktopUi.OverallDimensionColour or DesktopUi.SelectionDimensionColour);
        var texts = Steps.Select(step => (step.Text, ui.ItemRectangle(DesktopUi.HistoryTextItem(step.Id))))
            .Append(("HISTORY", ui.ItemRectangle(DesktopUi.HistoryCaptionItem)))
            .Append(("pending", ui.ItemRectangle(DesktopUi.HistoryPendingTextItem)))
            .Where(entry => entry.Item2 is not null).Select(entry => (Name: entry.Item1, Box: entry.Item2!.Value)).ToList();
        Assert.Contains(texts, entry => entry.Name == "HISTORY");
        Assert.Equal(pending, texts.Any(entry => entry.Name == "pending"));
        Assert.True(texts.Count > 2, "The arc shows no text of a step.");
        foreach (var (name, text) in texts)
        {
            var (left, right) = (text.X - DesktopUi.HistoryGroundPad, text.Z + DesktopUi.HistoryGroundPad);
            // The last vertex of a dimension line inside the ground: the ground must come after it. A vertex of a line is within 3
            // pixels of the line of a plate; a chip of a value, which the frame draws over the arc, is not a line.
            var lastLine = Array.FindLastIndex(vertices, vertex => vertex.Colour is DesktopUi.OverallDimensionColour or DesktopUi.SelectionDimensionColour
                && vertex.Position.X >= left && vertex.Position.X <= right && vertex.Position.Y >= text.Y && vertex.Position.Y <= text.W
                && ui.DimensionPlates.Any(plate => OnSegment(vertex.Position, plate.From, plate.To)));
            foreach (var corner in new[] { new Vector2(left, text.Y), new Vector2(right, text.Y), new Vector2(right, text.W), new Vector2(left, text.W) })
            {
                var found = Enumerable.Range(0, vertices.Length)
                    .Where(i => vertices[i].Colour == ground && Vector2.Distance(vertices[i].Position, corner) < 0.01f).ToList();
                Assert.True(found.Count > 0, $"No ground at {corner} behind the text {name}.");
                Assert.True(found.Any(i => i > lastLine), $"The ground at {corner} of {name} is under a dimension line.");
            }
        }
        if (pending)
        {
            var box = texts.Single(entry => entry.Name == "pending").Box;
            Assert.DoesNotContain(ui.DimensionPlates, plate => Overlap(plate.Plate, box));
        }
    }

    // Finding V228 of the codebase review of 2026-11-21 (TASK-0431): near the lower end of the arc a text goes left of its node,
    // over the dot of the node above it, and the ground of the text is opaque (R20d). So the frame draws the ground of each text
    // before the dot of each node: each ground comes before the ring of each node that is not selected. Until TASK-0431 the loop
    // drew the dot, the ground and the text of one node, then the next node, so a later ground could hide an earlier dot.
    [Fact]
    public void Each_Ground_Of_The_History_Arc_Comes_Before_Each_Dot()
    {
        var camera = Camera();
        var strokes = DimensionOverlay.Of(Whole, Board, camera, Display.X, Display.Y, "mm");
        using var ui = new DesktopUi("http://127.0.0.1:5180", Engine.Contracts.Document.Millimetre);
        LiveBody[] bodies = [Panel, new(Guid.Parse("72000000-0000-0000-0000-000000000009"), "Extrude", "Fond", true)];
        var drawn = UiDrawData.Empty;
        for (var frame = 0; frame < 3; frame++)
            drawn = ui.Frame(1f / 60f, Display, Vector2.One, bodies, Panel.Id, dimensions: strokes, ringCentre: Centre(camera, Board), history: Steps);

        var vertices = drawn.Vertices;
        var (ground, accent) = (Theme.Plate(1f), (Theme.Accent & 0x00FFFFFFu) | 0xFF000000u);
        var grounds = new List<(string Text, int Last)>();
        foreach (var step in Steps)
        {
            var text = ui.ItemRectangle(DesktopUi.HistoryTextItem(step.Id)) ?? throw new InvalidOperationException($"No text of {step.Text}.");
            var (left, right) = (text.X - DesktopUi.HistoryGroundPad, text.Z + DesktopUi.HistoryGroundPad);
            var corners = new[] { new Vector2(left, text.Y), new Vector2(right, text.Y), new Vector2(right, text.W), new Vector2(left, text.W) };
            var found = Enumerable.Range(0, vertices.Length)
                .Where(i => vertices[i].Colour == ground && corners.Any(corner => Vector2.Distance(vertices[i].Position, corner) < 0.01f)).ToList();
            Assert.True(found.Count > 0, $"No ground behind the text {step.Text}.");
            grounds.Add((step.Text, found.Max()));
        }

        var rings = 0;
        foreach (var step in Steps.Where(step => step.Id != Panel.Id))
        {
            var node = ui.ItemRectangle(DesktopUi.HistoryItem(step.Id)) ?? throw new InvalidOperationException($"No node of {step.Text}.");
            var centre = new Vector2((node.X + node.Z) / 2f, (node.Y + node.W) / 2f);
            var ring = Array.FindLastIndex(vertices, vertex => vertex.Colour == accent && MathF.Abs(Vector2.Distance(vertex.Position, centre) - DesktopUi.HistoryDot) <= 2f);
            Assert.True(ring >= 0, $"No ring at the node of {step.Text}.");
            rings++;
            foreach (var (text, last) in grounds)
                Assert.True(last < ring, $"The ground of the text {text} comes after the ring of the node of {step.Text}.");
        }

        Assert.True(rings > 0, "No node that is not selected, so the test proves nothing.");
    }

    // Item 5: a body that is not a board has no thickness line.
    [Fact]
    public void A_Body_That_Is_Not_A_Board_Has_No_Thickness()
    {
        Assert.Equal("Size 18 x 400 x 800 mm\nThickness 18 mm", DimensionOverlay.SizeText(((0, 0, 0), (18, 400, 800)), null, "mm"));
        Assert.Equal("Size 400 x 400 x 400 mm", DimensionOverlay.SizeText(((0, 0, 0), (400, 400, 400)), -400, "mm"));
        Assert.Equal("Size 40 x 40 x 800 mm", DimensionOverlay.SizeText(((0, 0, 0), (40, 40, 800)), null, "mm"));
        Assert.Equal("Size 18 x 400 x 800 mm", DimensionOverlay.SizeText(((0, 0, 0), (18, 400, 800)), 800, "mm"));
    }
}
