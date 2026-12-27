using System.Numerics;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Numeric;
using Client.Core.Sketching;
using Client.Vulkan;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.15 (TASK-0683): the window of the app: one context of the library, one frame that draws each piece in its order, and the way of
// each sample. It sees no system window and no renderer. The host gives it the samples of a frame, the size of the display and what the
// document shows, and it gives back the samples for the scene, the actions of the person, and the draw data. It changes nothing itself:
// each press of a control gives a WindowAction, which the host applies as a command or as a change of a state of the client.
internal sealed class AppWindow : IDisposable
{
    // The least height of a control: 44 units on a PC, and 48 on a phone, whose units are the points of Android. The text has 26 units.
    public const float LeastHeight = 44f;
    public const float PhoneLeastHeight = 48f;

    // The smallest size of the window of a PC, in the units of the window. The test of the layout holds each state at this size.
    public const int MinimumWidth = 360;
    public const int MinimumHeight = 560;

    private readonly string _unit;
    private readonly UiInputRouter _router = new();
    private readonly List<WindowAction> _actions = [];

    // The rectangles of the last frame, so a check in this frame sees the windows that come after it in the frame.
    private readonly List<Vector4> _lastPanels = [];
    private readonly List<Vector4> _lastFixed = [];

    // True while a text field holds the keys.
    private bool _textActive;

    // A press outside the windows goes to the scene only, so the library does not see it and keeps its field. The window drops the focus in
    // the next frame, and the keys after the press go to the scene at once. Without it, Rename could name the body that the press selects.
    private bool _dropFocus;

    // The text of the size of the selected body.
    private string? _size;

    // The insets of the safe area of the display (left, top, right, bottom), its size, and its form in the last frame.
    private Vector4 _inset;
    private Vector2 _display;
    private bool _portrait;
    private SessionStatus _status = new(null, null);

    // The count of frames in which the letters of the tools rest after Control and K.
    private int _quietKeys;

    public AppWindow(string lengthUnit, bool phone = false, float fontDensity = 1f)
    {
        ArgumentNullException.ThrowIfNull(lengthUnit);
        _unit = lengthUnit;
        Phone = phone;
        Commands = new(Pieces, _actions, lengthUnit);
        Pieces.SketchControls.Open = (pad, apply, active) => Pieces.NumberPad.Open(pad, apply, active ? NumberPad.Scope.Active : NumberPad.Scope.Sketch);
        Pieces.SizeLabels.Open = (pad, apply, ofSketch) => Pieces.NumberPad.Open(pad, apply, ofSketch ? NumberPad.Scope.Sketch : NumberPad.Scope.Body);
        Pieces.SectionControls.Open = Pieces.NumberPad.OpenLocal;
        Pieces.SizeLabels.Follows = Pieces.NamedSizes.Follows;
        Pieces.NumberPad.Formula = () => Pieces.OpenSizes(false);
        Pieces.NumberPad.Unit = lengthUnit;
        Pieces.NumberPad.Opened = () => { Pieces.DrawingPage.ClosePad(); Pieces.SizeLabels.Pending = null; };
        Pieces.DrawingPage.CloseOther = Pieces.NumberPad.Close;
        Library = new((LeastControlHeight - Theme.FontSize) / 2f, fontDensity, Pieces.AnswerCard);
    }

    public WindowFrame Pieces { get; } = new(WindowTexts.Of(System.Globalization.CultureInfo.CurrentUICulture));
    public WindowCommands Commands { get; }
    public LibraryContext Library { get; }

    // True on a phone. Its controls and its targets have the larger least size.
    public bool Phone { get; }
    public float LeastControlHeight => Phone ? PhoneLeastHeight : LeastHeight;
    public float TargetSize => Phone ? PhoneLeastHeight : SizeLabels.Least;

    // The rectangles (left, top, right, bottom) of the last frame: of each control by its name, of the windows, and of the fixed controls.
    public Dictionary<string, Vector4> ItemRectangles { get; } = new(StringComparer.Ordinal);
    public List<Vector4> PanelRectangles { get; } = [];
    public List<Vector4> FixedRectangles { get; } = [];
    public Vector4? ItemRectangle(string label) => ItemRectangles.TryGetValue(label, out var rectangle) ? rectangle : null;

    // True while the host turns, moves or zooms the view.
    public bool CameraGesture { get; set; }

    // The arm of the tap on a face for a new sketch, and the message of its last change.
    public FaceArm FaceArm { get; } = new();
    public string? ArmMessage { get; private set; }

    public (uint Width, uint Height, byte[] Rgba) FontAtlas() => Library.Atlas;

    // The identifier of the texture of the font atlas, as the renderer gave it.
    public void SetFontTexture(ulong texture)
    {
        Library.MakeCurrent();
        ImGui.GetIO().Fonts.SetTexID((nint)texture);
    }

    public void ShowStatus(SessionStatus status) => _status = status;

    // True when a point of the display is over a window of the last frame. While a menu is open, each point belongs to it, so a press
    // outside closes the menu and does not reach the scene.
    public bool OverPanel(double x, double y)
        => Pieces.Covers(x, y) || Pieces.CameraAndLight.Covers(x, y) || Pieces.ColourCard.Covers(x, y)
            || PanelRectangles.Concat(FixedRectangles).Any(panel => x >= panel.X && x < panel.Z && y >= panel.Y && y < panel.W)
            || Pieces.AnswerCard.Covers(x, y) || Pieces.CheckList.Covers(x, y) || Pieces.FunctionTool.Covers(x, y) || Pieces.SizeLabels.Covers(x, y) || Pieces.PartFold.Covers(x, y) || Pieces.CatchTool.Covers(x, y) || Pieces.StrengthTool.Covers(x, y);

    // Gives the samples of a window to the library, and returns the samples for the scene. An open pad, a page, a menu and a field keep the
    // keys for the whole frame in which they show, so an Escape that closes one of them reaches nothing else.
    public IReadOnlyList<InputSample> Route(IEnumerable<InputSample> frame)
    {
        Library.MakeCurrent();
        var samples = frame as IReadOnlyList<InputSample> ?? frame.ToList();
        if (samples.OfType<PointerSample>().Any(press => press.Phase == PointerPhase.Down && Pieces.NumberPad.TakesPress(press.X, press.Y, _actions)))
            samples = [.. samples.Where(sample => sample is not PointerSample { Phase: PointerPhase.Down })];
        if (_textActive && samples.Any(sample => sample is PointerSample { Phase: PointerPhase.Down } press && !OverPanel(press.X, press.Y)))
        {
            _textActive = false;
            _dropFocus = true;
        }

        var sceneKeys = Pieces.NumberPad.Pad is null && Pieces.DrawingPage.SheetPadShown is null && !_textActive && !Pieces.StartSheet.Page && !Pieces.PageOpen && !Pieces.ProposalPanel.Asking;
        if (Pieces.NumberPad.Pad is null)
            WatchCommandKey(samples, sceneKeys);

        var menu = Pieces.TakeEscape(samples, _display);
        var holdKeys = menu || _textActive || Pieces.NumberPad.Pad is not null || Pieces.DrawingPage.SheetPadShown is not null || Pieces.PageOpen || Pieces.ProposalPanel.Asking;
        var padHolds = menu || _textActive || Pieces.NumberPad.Pad is not null || Pieces.DrawingPage.SheetPadShown is not null;
        Pieces.DrawingPage.TakePadKeys(samples, _textActive || Pieces.StartSheet.Page, _actions);
        Pieces.DrawingPage.TakeKeys(samples, padHolds || Pieces.StartSheet.Page);
        if (!menu && Pieces.NumberPad.Pad is null && Pieces.DrawingPage.SheetPadShown is null && !_textActive && !Pieces.StartSheet.Page && !Pieces.PageOpen)
        {
            WatchFrameKey(samples);
            if (_quietKeys > 0)
                _quietKeys--;
            else
                Pieces.TakeKeys(samples);
            if (!Pieces.NumberPad.BodySelected && !Commands.SketchActive)
                Pieces.SectionControls.TakeKeys(samples);
        }

        var (panel, intents) = _router.Route(samples, OverPanel, holdKeys || Pieces.NumberPad.Pad is not null);
        // Enter ends a field between its press and its release. The library must see that release, or the held Enter ends the next field too.
        foreach (var up in intents.OfType<KeySample>().Where(key => !key.Down))
            LibraryContext.GiveRelease(up);
        if (Pieces.StartSheet.Page)
            intents = [];

        foreach (var sample in panel)
        {
            if (Pieces.NumberPad.Pad is not null && sample is KeySample or TextSample)
            {
                Pieces.NumberPad.Take(sample, _actions);
                if (sample is KeySample { Down: false } release)
                    LibraryContext.GiveRelease(release);
                continue;
            }

            LibraryContext.Give(sample);
        }

        return intents;
    }

    // The actions of the controls since the last call, in their order.
    public IReadOnlyList<WindowAction> TakeActions()
    {
        var actions = _actions.ToArray();
        _actions.Clear();
        ArmMessage = null;
        foreach (var action in actions)
            ArmMessage = FaceArm.Panel(action, Commands.SketchActive) ?? ArmMessage;
        return actions;
    }

    // One frame, for a display of this size in the units of the window and the pixels of the target for one unit. The controls come first,
    // because the outer sizes, the labels and the cards keep out of their rectangles.
    public UiDrawData Frame(float deltaSeconds, Vector2 displaySize, Vector2 framebufferScale, IReadOnlyList<LiveBody> bodies, Guid? selection = null, DocumentLine? document = null, SketchOverlay.Strokes? sketches = null, SketchPanel? sketchPanel = null, ImagePanel? imagePanel = null, DimensionOverlay.Strokes? dimensions = null, string? size = null, FaceLine? face = null, Vector4 safeInsets = default, IReadOnlyList<EdgeValues.Value>? values = null, IReadOnlyList<HistoryStep>? history = null, IReadOnlyList<ProposalCard>? proposals = null, IReadOnlyList<EdgeValues.Value>? sketchValues = null, TargetLines? targets = null)
    {
        ArgumentNullException.ThrowIfNull(bodies);
        _size = size;
        _inset = Pieces.Reserve(safeInsets, displaySize, Pieces.StartSheet.Page, WindowFrame.Waits(displaySize, Pieces.NumberPad.Pad is not null));
        _portrait = displaySize.X < displaySize.Y;
        Commands.Take(sketchPanel, face, history, document);
        Pieces.SketchControls.Take(sketchPanel, Theme.Small(displaySize));
        var io = Library.Begin(deltaSeconds, displaySize, framebufferScale);

        _display = displaySize;
        _lastPanels.Clear();
        _lastPanels.AddRange(PanelRectangles);
        PanelRectangles.Clear();
        _lastFixed.Clear();
        _lastFixed.AddRange(FixedRectangles);
        FixedRectangles.Clear();
        ItemRectangles.Clear();
        Pieces.NumberPad.Follow(bodies, selection, sketchPanel, _actions);
        if (bodies.Count == 0 || Pieces.StartSheet.Page)
        {
            Pieces.SectionControls.Leave();
            Pieces.CameraAndLight.Open = Pieces.ColourCard.Open = false;
        }

        Pieces.SectionControls.Unit = _unit;
        if (Pieces.StartSheet.Page)
            Pieces.DrawingPage.Leave();
        Pieces.ProposalPanel.Show(Pieces.StartSheet.Page ? null : proposals);

        ImGui.NewFrame();
        if (_dropFocus)
        {
            ImGui.SetWindowFocus(null);
            _dropFocus = false;
        }

        var pageFrame = new DrawingPage.PageFrame(displaySize, _inset, FreePixels(_lastPanels.Concat(_lastFixed)) ?? new(_inset.X, _inset.Y, displaySize.X - _inset.Z, displaySize.Y - _inset.W), LeastControlHeight);
        Pieces.DrawingPage.Draw(pageFrame, ItemRectangles, _actions);
        var page = Pieces.PageOpen;
        var background = Pieces.DrawMarks(page, FreePixels(_lastPanels.Concat(_lastFixed)) ?? new(0f, 0f, displaySize.X, displaySize.Y), sketches, sketchPanel?.Active, face, targets ?? TargetLines.None, 16f + _inset.X, ItemRectangles);

        if (Pieces.StartSheet.Page)
        {
            Pieces.DrawBars(null, _actions, ItemRectangles);
            Pieces.CommandField.Hide();
            Pieces.SizeLabels.Hide();
            Pieces.PartFold.Hide(_actions);
            Pieces.FrameAxes.Hide();
        }
        else
        {
            var selectedBody = bodies.FirstOrDefault(body => body.Id == selection);
            Pieces.ImageControls.Take(imagePanel, sketchPanel?.Active is null && Pieces.NumberPad.Pad is null && !(page && _portrait));
            var idle = selectedBody is null && !Commands.SketchActive && Pieces.NumberPad.Pad is null && Pieces.DrawingPage.SheetPadShown is null && !page && !Pieces.ImageControls.Shown && Pieces.SectionControls.Section is null && !Pieces.FileMessages.Waits && !_textActive;
            (string Name, Action Run)[] bars = [.. Commands.Of(bodies, selection), .. Commands.OfBars(bodies, selectedBody is not null, page)];
            var ringMay = Pieces.NumberPad.Pad is null && Pieces.DrawingPage.SheetPadShown is null && !page && !Pieces.ImageControls.Shown && !Pieces.FileMessages.Waits && !_textActive;
            Pieces.DrawBars(WindowFrame.Waits(displaySize, Pieces.NumberPad.Pad is not null) ? null : new BarsState(displaySize, safeInsets, page, idle, Commands.SketchActive, document, _status, bodies, selection, bars, Commands.On(page), Pieces.RemoveCard.Unresolved) { Focus = Commands.Focus, RingMay = ringMay }, _actions, ItemRectangles);
            _dropFocus |= Pieces.DrawField(displaySize, _inset, safeInsets.W, Pieces.NumberPad.Pad is not null || Pieces.DrawingPage.SheetPadShown is not null || page || Pieces.ImageControls.Shown || Pieces.FileMessages.Waits, Commands.Values, _actions, ItemRectangles);
            if (Pieces.CommandField.Panel is { } field)
                FixedRectangles.Add(field);
            Fold(displaySize, selectedBody, values ?? []);
            if (dimensions is not null)
            {
                background.ChannelsSetCurrent(0);
                Pieces.OuterSizes.Draw(dimensions, displaySize, selectedBody, Pieces.ProposalView.Card is not null, [.. FixedRectangles, .. _lastFixed, .. PanelRectangles, .. _lastPanels, .. new[] { Pieces.PartFold.Box, Pieces.ProposalPanel.Rectangle }.OfType<Vector4>()], Library.Mono);
                background.ChannelsSetCurrent(1);
            }
            Vector4[] taken = [.. new[] { Pieces.PartFold.Box, ItemRectangle(SceneMarks.PlateLabelItem), Pieces.SketchControls.Box, Pieces.ProposalPanel.Rectangle }.OfType<Vector4>()];
            Pieces.SizeLabels.Draw(new(new(_inset.X, _inset.Y, displaySize.X - _inset.Z, displaySize.Y - _inset.W), Library.Mono, Theme.FontSize, TargetSize, Commands.SketchActive ? sketchValues : selection is null ? null : values, Pieces.NumberPad.Pad is not null, Pieces.ProposalPanel.Cards.FirstOrDefault()?.Values, taken, point => !LibraryContext.OverWindowAtRelease(), Commands.SketchActive, _unit), ItemRectangles, _actions);
            var held = CameraGesture || ImGui.IsMouseDown(ImGuiMouseButton.Left);
            Pieces.DrawProposal(new(displaySize, _inset, FreePixels(_lastPanels.Concat(_lastFixed)) ?? new(_inset.X, _inset.Y, displaySize.X - _inset.Z, displaySize.Y - _inset.W), [.. PanelRectangles, .. FixedRectangles, .. Pieces.PartFold.Box is { } fold ? [fold] : Array.Empty<Vector4>()],
                bodies, _unit, Pieces.ProposalPanel.Cards.FirstOrDefault() is { } shown && page && Pieces.DrawingPage.ProposalOnPage(shown) ? Pieces.DrawingPage.PageSheetId : null, Pieces.NumberPad.Pad is not null || Pieces.DrawingPage.SheetPadShown is not null || Pieces.ImageControls.Shown, Commands.SketchActive, held, _status?.Log), _actions, ItemRectangles);
            Pieces.SketchControls.Draw(new(displaySize, _inset, PanelTop, CommandLeft(displaySize) - 12f, Pieces.CommandField.Panel?.W, Library.Mono, Theme.FontSize, Library.Title, Theme.TitleSize, TargetSize, _unit, Pieces.NumberPad.Pad is not null, Pieces.PartFold.Box is null && !(Phone && Pieces.ProposalPanel.Open)), ItemRectangles, _actions);
            if (Pieces.SketchControls.Box is { } sketchBox)
                PanelRectangles.Add(sketchBox);
            Pieces.ImageControls.Draw(Pieces.ImageControls.Shown ? imagePanel : null, new(16f + _inset.X, PanelTop, _portrait ? displaySize.X - 16f - _inset.Z : CommandLeft(displaySize) - 12f, displaySize.Y - 16f - _inset.W, LeastControlHeight, _unit), ItemRectangles, _actions);
            if (Pieces.ImageControls.ImagesRectangle is { } images)
                PanelRectangles.Add(images);
            // « Jouer » opens the card of the motion, also while a part with a joint is selected.
            Pieces.AnswerCard.Keep(Pieces.SpaceBar.Current == Space.Animate && Pieces.AnswerCard.Body == Pieces.OrdersTool.Motion?.Id ? Pieces.AnswerCard.Body
                : selectedBody is not null && (Pieces.SpaceBar.Current == Space.Make || Pieces.JointControls.Held(selectedBody.Id) || Pieces.BendingTool.Body == selectedBody.Id || Pieces.FunctionTool.Body == selectedBody.Id || Pieces.CatchTool.Body == selectedBody.Id) ? selectedBody.Id : null);
            if (Pieces.AnswerCard.Draw(new(displaySize, _inset, FreePixels(_lastPanels.Concat(_lastFixed)) ?? new(8f, 8f, displaySize.X - 8f, displaySize.Y - 8f), [.. ItemRectangles.Where(item => item.Key.StartsWith("Ring", StringComparison.Ordinal)).Select(item => item.Value), .. Pieces.CheckList.Head is { } head ? [head] : Array.Empty<Vector4>()], [.. PanelRectangles, .. FixedRectangles], Phone, CameraGesture), _actions) is { } card) ItemRectangles[nameof(AnswerCard)] = card;
            foreach (var (item, box) in Pieces.AnswerCard.ItemRectangles) ItemRectangles[$"{nameof(AnswerCard)} {item}"] = box;
            if (Pieces.RemoveCard.Draw(Pieces.AnswerCard.Body is null ? selectedBody : null, displaySize, _inset, _actions, ItemRectangles) is { } question)
                FixedRectangles.Add(question);
            if (page)
                Pieces.FrameAxes.Hide();
            else
            {
                Pieces.FrameAxes.DrawOrigin(background);
                Pieces.DrawAxes(displaySize, _inset, [.. FixedRectangles, .. PanelRectangles, .. ItemRectangles.Values, .. Pieces.SizeLabels.Places,
                    .. dimensions is null ? [] : Pieces.OuterSizes.Plates.Select(plate => plate.Plate), .. new[] { Pieces.PartFold.Box, Pieces.AnswerCard.Rectangle, Pieces.ProposalPanel.Rectangle }.OfType<Vector4>()], _actions, ItemRectangles);
            }
        }

        FixedRectangles.AddRange(Pieces.DrawStart(displaySize, _inset, LeastControlHeight, _actions, ItemRectangles));
        if (Pieces.SaveNotice.Draw(displaySize, _inset, LeastControlHeight, _actions, ItemRectangles) is { } notice) PanelRectangles.Add(notice);
        Pieces.DrawFits(!Pieces.StartSheet.Page && !page, FreePixels(_lastPanels.Concat(_lastFixed)), _lastPanels, displaySize, _inset, LeastControlHeight, _actions, ItemRectangles);
        PanelRectangles.AddRange(Pieces.FileMessages.Draw(displaySize, _inset, LeastControlHeight, _actions, ItemRectangles));
        if (Pieces.NumberPad.Draw(new(displaySize, _inset, PanelTop, CommandLeft(displaySize), Pieces.SketchControls.Box, LeastControlHeight, Commands.View, Pieces.OnSheet(Commands.View)), ItemRectangles, _actions) is { } numbers)
            PanelRectangles.Add(numbers);
        if (Pieces.DrawingPage.DrawPad(pageFrame, ItemRectangles, _actions) is { } sheetPad)
            PanelRectangles.Add(sheetPad);
        background.ChannelsMerge();
        ImGui.Render();

        _textActive = io.WantTextInput;
        return UiDrawDataConverter.Convert(ImGui.GetDrawData());
    }

    // The part of the scene that no window covers, in normalized coordinates (left, bottom, right, top). A part of less than 100 units on a
    // side gives the whole picture, less the room of a docked answer card.
    public (double X0, double Y0, double X1, double Y1) FreePart()
    {
        var (width, height) = (Math.Max(_display.X, 1f), Math.Max(_display.Y, 1f));
        var free = FreePixels(PanelRectangles.Concat(FixedRectangles)) ?? Pieces.AnswerCard.Room(new(0f, 0f, width, height));
        // ADR-0317 item 6: the part shows above the card of the camera, which stands at the bottom.
        if (Pieces.ColourCard.Rectangle is { } side && side.X - free.X > side.Y - free.Y)
            free.Z = Math.Min(side.X - 8f, free.Z);
        else if ((Pieces.CameraAndLight.Rectangle ?? Pieces.ColourCard.Rectangle) is { } card)
            free.W = Math.Clamp(card.Y - 8f, free.Y + 1f, free.W);
        return ((2.0 * free.X / width) - 1.0, 1.0 - (2.0 * free.W / height), (2.0 * free.Z / width) - 1.0, 1.0 - (2.0 * free.Y / height));
    }

    // The same part in the units of the window (left, top, right, bottom), or null for the whole picture. A window at the left or at the
    // right of a landscape display cuts it, and a window of the upper or of the lower band.
    private Vector4? FreePixels(IEnumerable<Vector4> windows)
    {
        var (width, height) = (_display.X, _display.Y);
        if (!(width > 0 && height > 0))
            return null;
        var portrait = width < height;
        var (left, top, right, bottom) = (16f + _inset.X, 16f + _inset.Y, width - 16f - _inset.Z, height - 16f - _inset.W);
        foreach (var box in windows.Concat(Pieces.PartFold.Box is { } fold ? [fold] : Array.Empty<Vector4>()))
        {
            if (!portrait && box.X < width * 0.25f && box.Z < width * 0.6f && box.Y < height * 0.6f && box.W > height * 0.2f)
                left = Math.Max(left, box.Z + 16f);

            if (!portrait && box.Z > width * 0.75f && box.X > width * 0.4f && box.Y < height * 0.6f && box.W > height * 0.2f)
                right = Math.Min(right, box.X - 16f);
            if (box.W < height * 0.2f)
                top = Math.Max(top, box.W + 8f);
            if (box.Y > height * 0.8f)
                bottom = Math.Min(bottom, box.Y - 8f);
        }

        // An open fold on an upright display is over the part, so the part goes below it if there is room.
        if (portrait && Pieces.PartFold is { Open: true, Box: { } details } && bottom - details.W >= height * 0.25f)
            top = Math.Max(top, details.W + 8f);

        if ((Pieces.WiringTool.Ceiling ?? Pieces.DriveTool.Column.Ceiling ?? Pieces.FloorTool.Column.Ceiling ?? Pieces.MaterialsTool.Column.Ceiling ?? Pieces.ShoppingTool.Column.Ceiling ?? Pieces.NamedSizes.Column.Ceiling ?? Pieces.OrdersTool.Ceiling) is { } ceiling)
            bottom = Math.Min(bottom, ceiling - 8f);
        if ((Pieces.DriveTool.Column.Side ?? Pieces.FloorTool.Column.Side ?? Pieces.MaterialsTool.Column.Side ?? Pieces.ShoppingTool.Column.Side ?? Pieces.NamedSizes.Column.Side) is { } side)
            left = Math.Max(left, side + 8f);
        (left, top, right, bottom) = Pieces.AnswerCard.Room(new(left, top, right, bottom)) is var room ? (room.X, room.Y, room.Z, room.W) : default;
        if (right - left < 100f || bottom - top < 100f)
            return null;
        return new Vector4(left, top, right, bottom);
    }

    // The fold of the selected part. A pad, a sketch, the images, and on a small display a card take its place.
    private void Fold(Vector2 displaySize, LiveBody? body, IReadOnlyList<EdgeValues.Value> values)
    {
        if (body is null || Commands.SketchActive || Pieces.NumberPad.Pad is not null || Pieces.ImageControls.Shown
            || (Theme.Small(displaySize) && (Pieces.AnswerCard.Body is not null || Pieces.FunctionTool.Body is not null || Pieces.ProposalPanel.Open)))
        {
            Pieces.PartFold.Hide(_actions);
            return;
        }

        (string Item, string? Text)[] lines = [(WindowCommands.FaceLabel, Commands.Face?.Text), (WindowCommands.EdgeLabel, Commands.Face?.EdgeText), (WindowCommands.SizeLabel, Commands.Dimensions ? _size : null)];
        // A long message of the bar would lie under the fold on a small display, so the fold goes below it.
        var top = Theme.Small(displaySize) && ItemRectangle(TopBar.MessageItem) is { } message && message.X < (Pieces.PartFold.Box?.Z ?? message.X + 1f) ? MathF.Max(PanelTop, message.W + 8f) : PanelTop;
        var room = new Vector4(16f + _inset.X, top, displaySize.X - 16f - _inset.Z, displaySize.Y - 16f - _inset.W);
        var answer = Pieces.PartFold.Draw(new(room, TargetSize, body, Commands.SketchStep, [.. values.Where(value => value.Body == body.Id && !value.Reference && !value.Free).Select(value => (value, Pieces.SizeLabels.RowName(value)))],
            [.. lines.Where(line => line.Text is not null).Select(line => (line.Item, line.Text!))], Commands.Dimensions ? Commands.HiddenToo : null), ItemRectangles, _actions);
        if (answer.Value is { } pressed)
            Pieces.SizeLabels.Use(pressed, null, Commands.SketchActive, _unit, _actions);
        Commands.HiddenToo ^= answer.HiddenToo;
        _dropFocus |= answer.DropKeys;
    }

    // Control and K, a space or a digit give the command field the keys in the next frame. In « Animer », they open « Ordres » at its field (screens.md 2.2).
    private void WatchCommandKey(IReadOnlyList<InputSample> samples, bool scene)
    {
        if (!Pieces.FieldKeys.Asks(samples, scene, Pieces.CommandField.Asked || Pieces.OrdersTool.Asked))
            return;
        if (Pieces.SpaceBar.Current == Space.Animate)
            Pieces.OrdersTool.Ask();
        else
            Pieces.CommandField.Ask();
        _quietKeys = 3;
    }

    // F, with no Control and no Shift, frames the parts.
    private void WatchFrameKey(IReadOnlyList<InputSample> samples)
    {
        if (samples.Any(sample => sample is KeySample { Key: InputKey.F, Down: true } key && (key.Modifiers & (KeyModifiers.Control | KeyModifiers.Shift)) == 0))
            _actions.Add(new FrameAction());
    }

    // The left side of the command field on a landscape display, and the top of the windows under the bars.
    private float CommandLeft(Vector2 display) => display.X - 16f - _inset.Z - CommandField.WidthOf(display);
    private float PanelTop => 16f + _inset.Y + Pieces.ProposalPanel.PillRoom;

    public void Dispose() => Library.Dispose();
}
