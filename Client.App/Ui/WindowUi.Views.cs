using System.Numerics;
using ImGuiNET;
using Client.Core.Input;
using Client.Core.Models;

namespace Client.App.Ui;

// ADR-0138 (phase R21b, TASK-0370): the keys of the six flat views of the camera and of the return to the 3D view, the paper of their
// lines, and the free part of the scene. The menu of the views is a piece since row B2.7 (TASK-0672). The keys 1, 3 and 7 give Front, Right and
// Top, with Control Back, Left and Bottom, and 0 gives the 3D view.
internal sealed unsafe partial class WindowUi
{
    public const string HomeViewCommand = "Home view";

    // ADR-0166 item 3: true while the switch "Lines" is on. It stays across the six flat views and the 3D view; the lines show
    // in a flat view only.
    private bool _lines;

    public bool LinesOn => _lines;

    // ADR-0166 item 2: the lines of the flat view in pixels of the window, and true while a read of new lines runs; null when the
    // window draws no lines in this frame (the switch is off, or the view has perspective). The host gives them before each
    // frame.
    private IReadOnlyList<ViewLines.Stroke>? _viewLines;
    private bool _linesPending;
    private IReadOnlyList<string> _linesNotes = [];

    // Finding V201 of the codebase review of 2026-11-18 (TASK-0410): notes are the texts of the bodies that the view skips
    // (ViewLines.Notes), at the lower left of the paper.
    public void ShowLines(IReadOnlyList<ViewLines.Stroke>? strokes, bool pending = false, IReadOnlyList<string>? notes = null)
        => (_viewLines, _linesPending, _linesNotes) = (strokes, strokes is not null && pending, strokes is null ? [] : notes ?? []);

    // The notes on the paper in this frame, for a test.
    internal IReadOnlyList<string> PaperNotes { get; private set; } = [];

    // The paper of the lines in this frame, in pixels (left, top, right, bottom), for a test.
    internal Vector4? PaperShown { get; private set; }

    // The text over the paper while a read of new lines runs.
    internal const string LinesReading = "Lines…";

    // The view of the camera of this frame, from the host.
    private FlatView? _view;

    // The count of frames in which the keys of the views rest after Control and K (see Frame).
    private int _quietViewKeys;

    // The host gives the view of the camera before each frame.
    public void ShowView(FlatView? view) => _view = view;

    // ADR-0140 item 2 (phase R21c, TASK-0372): the display of the last frame, for the free part of the scene.
    private Vector2 _frameDisplay;

    // ADR-0140 item 2: the free part of the scene in the windows of the last frame, in normalized coordinates (left, bottom,
    // right, top): inside the safe area less 16 pixels; right of the panel or the rows at the left of a landscape display, 16
    // pixels from them; under the windows of the upper band (the top bar, the path line and the command line) and above the
    // windows of the lower band (the anchors), 8 pixels from them; on a portrait display above the rows under the part. A
    // part of less than 100 pixels on a side gives the whole picture.
    internal (double X0, double Y0, double X1, double Y1) FreePart()
    {
        var (width, height) = (Math.Max(_frameDisplay.X, 1f), Math.Max(_frameDisplay.Y, 1f));
        // ADR-0601: with no such part, the whole picture less the room of a docked answer card.
        var free = FreePixels(_panels.Concat(_fixed)) ?? Pieces.AnswerCard.Room(new(0f, 0f, width, height));
        return ((2.0 * free.X / width) - 1.0, 1.0 - (2.0 * free.W / height), (2.0 * free.Z / width) - 1.0, 1.0 - (2.0 * free.Y / height));
    }

    // ADR-0140 item 3: the free part in pixels (left, top, right, bottom) among the windows, or null for the whole picture.
    // ADR-0166 item 3 (TASK-0406): the paper of the lines takes it from the windows of the last frame.
    private Vector4? FreePixels(IEnumerable<Vector4> windows)
    {
        var (width, height) = (_frameDisplay.X, _frameDisplay.Y);
        if (!(width > 0 && height > 0))
            return null;
        var portrait = width < height;
        var (left, top, right, bottom) = (16f + _inset.X, 16f + _inset.Y, width - 16f - _inset.Z, height - 16f - _inset.W);
        foreach (var box in windows.Concat(_rowsArea is { } rows ? [rows] : Array.Empty<Vector4>()))
        {
            if (!portrait && box.X < width * 0.25f && box.Z < width * 0.6f && box.Y < height * 0.6f && box.W > height * 0.2f)
                left = Math.Max(left, box.Z + 16f);

            // Finding V191 of the codebase review of 2026-11-14 (e) (TASK-0379): a tall window at the right edge, as the
            // window of the live sketches, cuts the part as the panel at the left does. Until TASK-0379 Frame put the part
            // under it.
            if (!portrait && box.Z > width * 0.75f && box.X > width * 0.4f && box.Y < height * 0.6f && box.W > height * 0.2f)
                right = Math.Min(right, box.X - 16f);
            if (box.W < height * 0.2f)
                top = Math.Max(top, box.W + 8f);
            if (box.Y > height * 0.8f)
                bottom = Math.Min(bottom, box.Y - 8f);
        }

        bottom = portrait && _rowsUnder && _rowsArea is { } under ? Math.Min(bottom, under.Y - 8f) : bottom;
        (left, top, right, bottom) = Pieces.AnswerCard.Room(new(left, top, right, bottom)) is var room ? (room.X, room.Y, room.Z, room.W) : default;
        if (right - left < 100f || bottom - top < 100f)
            return null;
        return new Vector4(left, top, right, bottom);
    }

    // ADR-0166 items 2 and 3: the paper and the lines of a flat view with the switch "Lines" on, first on the background list,
    // under each other mark of the scene: a light paper on the free part of the scene of the last frame, the visible lines of 2
    // pixels and the hidden lines of 1 pixel with dashes, in ink, cut at the paper, and "Lines…" while a read runs. The paper
    // covers the shaded bodies, their edges and the images, so the view has no fill.
    private void Paper()
    {
        (PaperShown, PaperNotes) = (null, []);
        if (_viewLines is not { } strokes || _home is not null)
            return;
        var display = _frameDisplay;
        var free = FreePixels(_lastPanels.Concat(_lastFixed)) ?? new Vector4(0f, 0f, display.X, display.Y);
        PaperShown = free;
        var list = ImGui.GetBackgroundDrawList();
        var (low, high) = (new Vector2(free.X, free.Y), new Vector2(free.Z, free.W));
        list.AddRectFilled(low, high, Theme.Paper, PaperRounding);
        list.PushClipRect(low, high, true);
        foreach (var stroke in strokes)
        {
            // ADR-0166 item 3 and finding E220 (TASK-0410): a centre line is a thin chain, as on the sheet.
            if (stroke.Centre)
            {
                foreach (var (a, b) in ViewLines.Dashes(stroke.Points, CentreChain))
                    list.AddLine(a, b, Theme.Ink, HiddenLineWidth);
            }
            else if (stroke.Visible)
            {
                var points = stroke.Points.ToArray();
                list.AddPolyline(ref points[0], points.Length, Theme.Ink, ImDrawFlags.None, VisibleLineWidth);
            }
            else
            {
                foreach (var (a, b) in ViewLines.Dashes(stroke.Points, HiddenDashOn, HiddenDashOff))
                    list.AddLine(a, b, Theme.Ink, HiddenLineWidth);
            }
        }

        if (_linesPending)
            list.AddText(low + new Vector2(12f, 8f), Theme.Ink, LinesReading);
        var line = ImGui.GetTextLineHeightWithSpacing();
        for (var i = 0; i < _linesNotes.Count; i++)
            list.AddText(new Vector2(low.X + 12f, high.Y - 8f - ((_linesNotes.Count - i) * line)), Theme.Ink, _linesNotes[i]);
        PaperNotes = _linesNotes;
        list.PopClipRect();
    }

    // ADR-0166 item 3: the widths in pixels of a visible and of a hidden line, the dash of a hidden line, and the corner of the
    // paper.
    internal const float VisibleLineWidth = 2f;
    internal const float HiddenLineWidth = 1f;
    internal const float HiddenDashOn = 6f;
    internal const float HiddenDashOff = 4f;

    // Finding E220 (TASK-0410): the chain of a centre line in pixels: a long dash, a gap, a short dash and a gap.
    internal static readonly IReadOnlyList<float> CentreChain = [12f, 3f, 2f, 3f];
    private const float PaperRounding = 6f;

    // The keys of the views: 1, 3 and 7 give Front, Right and Top, and with Control Back, Left and Bottom; 0 gives the 3D view.
    private void WatchViewKeys(IReadOnlyList<InputSample> samples)
    {
        foreach (var sample in samples)
        {
            if (sample is not KeySample { Down: true } key)
                continue;
            var control = (key.Modifiers & KeyModifiers.Control) != 0;
            // ADR-0166 item 3 (TASK-0406): L, with no Control, changes the switch "Lines", under the guard of the keys of the views.
            if (key.Key == InputKey.L && !control)
            {
                _lines = !_lines;
                continue;
            }

            (bool Known, FlatView? View) chosen = key.Key switch
            {
                InputKey.Digit1 => (true, control ? FlatView.Back : FlatView.Front),
                InputKey.Digit3 => (true, control ? FlatView.Left : FlatView.Right),
                InputKey.Digit7 => (true, control ? FlatView.Bottom : FlatView.Top),
                InputKey.Digit0 => (true, null),
                _ => (false, null),
            };
            if (chosen.Known)
                _actions.Add(new FlatViewAction(chosen.View));
        }
    }
}
