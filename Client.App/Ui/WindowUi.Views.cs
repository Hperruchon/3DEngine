using System.Numerics;
using ImGuiNET;
using Client.Core.Input;
using Client.Core.Models;

namespace Client.App.Ui;

// ADR-0138 (phase R21b, TASK-0370): the controls of the six flat views of the camera and of the return to the 3D view: a net of
// a cube, with Top over Left, Front, Right and Back, Bottom under Front, and "3D" at the right of Top ("Home" since ADR-0222). The button "Views" opens
// and closes it: on a landscape display after Redo on the row of the anchors, with the net above the anchors; on a portrait
// display at the upper right, where a portrait display has no command line, with the net under it and under the path line. A tap on a view closes
// the net. The cell of the view of the camera has the colour of a tool in use. The keys 1, 3 and 7 give Front, Right and
// Top, with Control Back, Left and Bottom, and 0 gives the 3D view.
internal sealed unsafe partial class WindowUi
{
    public const string ViewsLabel = "Views";

    // ADR-0222 item 2 (phase R48, TASK-0532): the home view, the view of a new document, in the cell of "3D" at the right of
    // "Top"; its item, and its word in the command line. The key 0 and the command "3D" keep the return to the view with
    // perspective before the flat views.
    public const string HomeViewLabel = "Home";
    public const string HomeViewItem = "View:Home";
    public const string HomeViewCommand = "Home view";
    internal const int HomeViewColumn = 3;

    // The item of the cell of a view, or of "3D" with no view.
    public static string ViewItem(FlatView? view) => $"View:{view?.ToString() ?? "3D"}";

    // ADR-0166 item 3 (phase R30a, TASK-0406): the switch "Lines" in the cell at the lower right of the net, and its item.
    public const string LinesLabel = "Lines";
    public const string LinesItem = "View:Lines";
    internal const int LinesColumn = 3;
    internal const int LinesRow = 2;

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

    // The width of a cell: the widest word and the padding of a button, at most a quarter of the safe width, so the net fits a
    // phone; its height is that of a target of ADR-0027 item 6. ADR-0232 item 5 (phase R38a, TASK-0544): a landscape net has five
    // columns, so a cell is at most a fifth of the safe width there.
    private float ViewCellWidth(Vector2 displaySize)
    {
        var columns = ConstraintsCellOf(displaySize).Column + 1f;
        return Math.Min(ViewNet.Select(cell => cell.Label).Append(LinesLabel).Append(ConstraintsLabel).Max(label => ImGui.CalcTextSize(label).X) + (2f * ImGui.GetStyle().FramePadding.X) + 8f,
            (displaySize.X - 32f - _inset.X - _inset.Z - ((Math.Max(columns, 4f) - 1f) * ViewGap)) / Math.Max(columns, 4f));
    }

    private const float ViewGap = 4f;

    // The cells of the net: the column, the row, the view and its word.
    internal static readonly IReadOnlyList<(int Column, int Row, FlatView? View, string Label)> ViewNet =
    [
        (1, 0, FlatView.Top, "Top"),
        (0, 1, FlatView.Left, "Left"),
        (1, 1, FlatView.Front, "Front"),
        (2, 1, FlatView.Right, "Right"),
        (3, 1, FlatView.Back, "Back"),
        (1, 2, FlatView.Bottom, "Bottom"),
    ];

    // The view of the camera of this frame, from the host.
    private FlatView? _view;

    // True while the net of a portrait display is open.
    private bool _viewsOpen;

    // The count of frames in which the keys of the views rest after Control and K (see Frame).
    private int _quietViewKeys;

    // The host gives the view of the camera before each frame.
    public void ShowView(FlatView? view) => _view = view;

    internal bool ViewsOpen => _viewsOpen;

    // Opens the net, as a tap on "Views" does, for a picture of a test.
    internal void OpenViews() => _viewsOpen = true;

    // The width of the button "Views": its word and the padding of a button.
    private static float ViewsButtonWidth => ImGui.CalcTextSize(ViewsLabel).X + (2f * ImGui.GetStyle().FramePadding.X);

    // Finding V225 of the codebase review of 2026-11-21 (TASK-0431): the width of the controls at the upper right of a portrait
    // display: "Views", and "Sheet" 8 pixels right of it while a sheet or a proposed sheet exists (SheetButton). The top bar and
    // the path line end 12 pixels left of them. Until TASK-0431 they kept the width of "Views" only, so "Views" covered them.
    private float UpperRightWidth => ViewsButtonWidth
        + (_sheet is null && _sheetProposal is null ? 0f : 8f + ImGui.CalcTextSize(SheetLabel).X + (2f * ImGui.GetStyle().FramePadding.X));

    // The button "Views", as high as an anchor, with its outline 1 pixel inside, where the clip of the window does not cut it.
    private void ViewsButton()
    {
        if (ImGui.Button(ViewsLabel, new Vector2(0f, AnchorSize)))
            _viewsOpen = !_viewsOpen;
        Item(ViewsLabel);
        if (_items.TryGetValue(ViewsLabel, out var button))
            ImGui.GetWindowDrawList().AddRect(new Vector2(button.X + 1f, button.Y + 1f), new Vector2(button.Z - 1f, button.W - 1f), ImGui.GetColorU32(_viewsOpen ? ImGuiCol.ButtonActive : ImGuiCol.Border), ImGui.GetStyle().FrameRounding, ImDrawFlags.None, Theme.OutlineWidth);
    }

    // On a portrait display the button "Views" at the upper right, in a window of its own.
    private void PortraitViewsButton(Vector2 displaySize)
    {
        ImGui.SetNextWindowPos(new Vector2(displaySize.X - 16f - _inset.Z, 16f + _inset.Y), ImGuiCond.Always, new Vector2(1f, 0f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        if (ImGui.Begin("##ViewsButton", FixedFlags))
        {
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
            ViewsButton();
            // ADR-0168 item 1 (TASK-0408): "Sheet" beside "Views" on a portrait display too.
            SheetButton();
            ImGui.PopStyleVar();
            AddWindowRectangle();
        }

        ImGui.End();
        ImGui.PopStyleVar();
    }

    private void Views(Vector2 displaySize)
    {
        var portrait = displaySize.X < displaySize.Y;
        if (portrait)
            PortraitViewsButton(displaySize);
        if (!_viewsOpen || !_items.TryGetValue(ViewsLabel, out var opener))
            return;
        var cell = new Vector2(ViewCellWidth(displaySize), LeastControlHeight);
        // ADR-0167 item 2 (phase R30b, TASK-0407): a fourth row holds "Add to sheet" and "Standard views".
        // ADR-0232 item 5 (phase R38a, TASK-0544): the switch "Constraints" is in a fifth row of a portrait net and in a fifth column
        // of a landscape net, whose height is short on a phone.
        var (columns, rows) = portrait ? (4f, 5f) : (5f, 4f);
        var size = new Vector2((columns * cell.X) + ((columns - 1f) * ViewGap), (rows * cell.Y) + ((rows - 1f) * ViewGap));
        var at = portrait
            ? new Vector2(displaySize.X - 16f - _inset.Z - size.X, Math.Max(opener.W, _items.TryGetValue(PathItem, out var path) ? path.W : 0f) + 8f)
            : new Vector2(16f + _inset.X, opener.Y - 8f - size.Y);
        ImGui.SetNextWindowPos(at, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        if (ImGui.Begin("##Views", FixedFlags))
        {
            // The outline of each cell is drawn 1 pixel inside it, where the clip of the window does not cut it.
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
            var accent = ImGui.ColorConvertU32ToFloat4(Theme.Accent);
            foreach (var (column, row, view, label) in ViewNet)
            {
                ImGui.SetCursorPos(new Vector2(column * (cell.X + ViewGap), row * (cell.Y + ViewGap)));
                var current = view == _view;
                if (current)
                    ImGui.PushStyleColor(ImGuiCol.Button, accent with { W = 0.3f });
                if (ImGui.Button($"{label}##View", cell))
                {
                    _actions.Add(new FlatViewAction(view));
                    _viewsOpen = false;
                }

                if (current)
                    ImGui.PopStyleColor();
                Item(ViewItem(view));
                if (_items.TryGetValue(ViewItem(view), out var box))
                    ImGui.GetWindowDrawList().AddRect(new Vector2(box.X + 1f, box.Y + 1f), new Vector2(box.Z - 1f, box.W - 1f), ImGui.GetColorU32(current ? ImGuiCol.ButtonActive : ImGuiCol.Border), ImGui.GetStyle().FrameRounding, ImDrawFlags.None, Theme.OutlineWidth);
            }

            // ADR-0166 item 3: the switch "Lines" has the colour of a tool in use while it is on. A tap changes it and closes the
            // net, as a tap on a view does.
            ImGui.SetCursorPos(new Vector2(LinesColumn * (cell.X + ViewGap), LinesRow * (cell.Y + ViewGap)));
            var on = _lines;
            if (on)
                ImGui.PushStyleColor(ImGuiCol.Button, accent with { W = 0.3f });
            if (ImGui.Button($"{LinesLabel}##View", cell))
            {
                _lines = !_lines;
                _viewsOpen = false;
            }

            if (on)
                ImGui.PopStyleColor();
            Item(LinesItem);
            if (_items.TryGetValue(LinesItem, out var switchBox))
                ImGui.GetWindowDrawList().AddRect(new Vector2(switchBox.X + 1f, switchBox.Y + 1f), new Vector2(switchBox.Z - 1f, switchBox.W - 1f), ImGui.GetColorU32(on ? ImGuiCol.ButtonActive : ImGuiCol.Border), ImGui.GetStyle().FrameRounding, ImDrawFlags.None, Theme.OutlineWidth);
            DimensionSwitches(cell, accent);
            // ADR-0175 item 2 (phase R31b, TASK-0420): the density of the rows of the structure view.
            DensityCells(cell, accent);
            SheetRow(cell);
            HomeViewCell(cell);
            ConstraintsCell(cell, accent, ConstraintsCellOf(displaySize));

            ImGui.PopStyleVar();

            AddWindowRectangle();
        }

        ImGui.End();
        ImGui.PopStyleVar();
    }

    // ADR-0222 item 2 (phase R48, TASK-0532): the home view gives the camera of a new document, framed on the bodies. A tap
    // closes the net, as a tap on a view does.
    private void HomeViewCell(Vector2 cell)
    {
        ImGui.SetCursorPos(new Vector2(HomeViewColumn * (cell.X + ViewGap), 0f));
        if (ImGui.Button($"{HomeViewLabel}##View", cell))
        {
            _actions.Add(new HomeViewAction());
            _viewsOpen = false;
        }

        Item(HomeViewItem);
        if (_items.TryGetValue(HomeViewItem, out var box))
            ImGui.GetWindowDrawList().AddRect(new Vector2(box.X + 1f, box.Y + 1f), new Vector2(box.Z - 1f, box.W - 1f), ImGui.GetColorU32(ImGuiCol.Border), ImGui.GetStyle().FrameRounding, ImDrawFlags.None, Theme.OutlineWidth);
    }

    // ADR-0174 item 5 (phase R31a, TASK-0419): "Dimensions" at the left of "Bottom" and "Hidden too" at its right, on the row of
    // "Lines". Each has the colour of a tool in use while it is on, and "Hidden too" is disabled while "Dimensions" is off. A tap
    // changes the switch and does not close the net. The text of a cell that is too wide gets smaller, to 0.6 of the font at
    // least, with the narrow inner margin of a key of the pad: a cell of a phone of 360 pixels is 79 pixels wide, and "Dimensions"
    // needs 0.64 there. Until TASK-0419 the panel held the two toggles (ADR-0056 item 2).
    private void DimensionSwitches(Vector2 cell, Vector4 accent)
    {
        foreach (var (column, label) in new[] { (DimensionsColumn, DimensionsLabel), (HiddenTooColumn, HiddenTooLabel) })
        {
            ImGui.SetCursorPos(new Vector2(column * (cell.X + ViewGap), LinesRow * (cell.Y + ViewGap)));
            var dimensions = label == DimensionsLabel;
            var on = dimensions ? _dimensions : _hiddenToo;
            ImGui.BeginDisabled(!dimensions && !_dimensions);
            if (on)
                ImGui.PushStyleColor(ImGuiCol.Button, accent with { W = 0.3f });
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(PadKeyMargin, ImGui.GetStyle().FramePadding.Y));
            ImGui.SetWindowFontScale(Math.Clamp((cell.X - (2f * PadKeyMargin)) / Math.Max(ImGui.CalcTextSize(label).X, 1f), ViewSwitchLeastScale, 1f));
            var pressed = ImGui.Button($"{label}##View", cell);
            ImGui.SetWindowFontScale(1f);
            ImGui.PopStyleVar();
            if (pressed)
            {
                if (dimensions)
                    _dimensions = !_dimensions;
                else
                    _hiddenToo = !_hiddenToo;
            }

            if (on)
                ImGui.PopStyleColor();
            ImGui.EndDisabled();
            Item(label);
            if (_items.TryGetValue(label, out var box))
                ImGui.GetWindowDrawList().AddRect(new Vector2(box.X + 1f, box.Y + 1f), new Vector2(box.Z - 1f, box.W - 1f), ImGui.GetColorU32(on ? ImGuiCol.ButtonActive : ImGuiCol.Border), ImGui.GetStyle().FrameRounding, ImDrawFlags.None, Theme.OutlineWidth);
        }
    }

    // ADR-0174 item 5: the width that the text of a switch needs in its cell at the least scale, with the padding, for a test.
    internal float ViewCellNeed(string label)
    {
        ImGui.SetCurrentContext(_context);
        return (ImGui.CalcTextSize(label).X * ViewSwitchLeastScale) + (2f * PadKeyMargin);
    }

    // ADR-0174 item 5: the least scale of the text of a switch.
    internal const float ViewSwitchLeastScale = 0.6f;

    // ADR-0174 item 5: the columns of the two switches on the row of "Lines".
    internal const int DimensionsColumn = 0;
    internal const int HiddenTooColumn = 2;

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
