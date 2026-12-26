using System.Numerics;
using System.Runtime.InteropServices;
using Design.Contracts.Sketch;
using Design.Core.Queries;
using ImGuiNET;
using Client.Core.Input;
using Client.Core.Numeric;
using Client.Core.Sketching;
using Client.Vulkan;

namespace Client.App.Ui;

// The user interface of the desktop (ADR-0027, TASK-0084): one context of Dear ImGui, its
// font, its sizes, and the first panel. It sees no SDL, no Vulkan and no window (ADR-0027
// item 2): the host gives it the samples of a frame and the size of the display, and it gives
// back the samples for the state machine of intents and the neutral draw data of the frame.
//
// The panel shows the address of the document and the live bodies that the desktop holds from
// the events of its session (ADR-0024), with a text field that filters them. The filter is a
// state of the client (ADR-0007). The panel reads no state of the engine. A row selects its
// body, and the selected body has a name field and the buttons Rename and Hide or Show, beside
// Show all (ADR-0029 item 7). ADR-0131 item 1 (phase R18k, TASK-0360): the rows of a selected body and the tool ring hold
// those controls now, and the panel shows only with no selected body. The panel changes nothing itself: each press of a
// control gives a WindowAction, which the host applies as a command or as a change of the selection.
//
// Dear ImGui keeps one current context for the whole process, not one for each thread, so each
// public method makes this context current first, and only one thread may use the library at a
// time. The desktop has one user interface on its render loop; the tests of the library run in
// one collection, one after the other (TASK-0084).
//
// Phase R15 (TASK-0234): this file holds the labels, the state, the frame and the routing. Each region has a partial file
// of its own: WindowUi.Panel.cs, WindowUi.Overlay.cs, WindowUi.Sketch.cs, WindowUi.Image.cs and WindowUi.Pad.cs.
internal sealed unsafe partial class WindowUi : IDisposable
{

    public const float FramePaddingY = 9f;
    public const float MinimumControlHeight = 44f;

    // ADR-0221 item 2 (phase R47, TASK-0531): on a phone a control is at least 48 units high. The units of a phone are the
    // points of Android (item 1), so a target is at least 48 dp. The text keeps 26 units, and the vertical frame padding
    // grows to 11. Each other device keeps 44 units.
    public const float PhoneFramePaddingY = 11f;
    public const float PhoneControlHeight = 48f;

    // ADR-0221 item 2: true when this interface runs on a phone. The host gives it at the construction.
    internal bool Phone { get; }

    // ADR-0221 item 2: the least height of a control in this interface, and the least side of a target: a chip of a value, a
    // tool of the ring, a node of the history and a row of a selected body.
    internal float LeastControlHeight => Phone ? PhoneControlHeight : MinimumControlHeight;
    internal float TargetSize => Phone ? PhoneControlHeight : SizeLabels.Least;

    // ADR-0163 item 2 (TASK-0404): the smallest size of the window of the desktop, in the units of the window. The width is
    // the smallest width of ADR-0113 item 1. A probe of TASK-0404 found faults of the layout below a height of 570 when the
    // width is less than 750, so the height kept a margin of 30 pixels. The test of the layout reads both numbers.
    // ADR-0163 item 2 as TASK-0418 amends it: the height is 560, the edge that the owner chose on 2026-11-18 (Q2 A). The fixes of
    // TASK-0418 hold the rule of ADR-0113 item 1 in each state at each size of the resize from 360 by 560. A compact layout
    // for a smaller window is a later proposal. Until TASK-0418 the height was 600.
    public const int MinimumWindowWidth = 360;
    public const int MinimumWindowHeight = 560;

    public const string RenameLabel = "Rename";
    // ADR-0119 item 1 (phase R18e, TASK-0346): the segment of the ring and the command that open the sketch of the body.
    public const string EditSketchLabel = "Edit sketch";
    public const string HideLabel = "Hide";
    public const string ShowLabel = "Show";
    public const string ShowAllLabel = "Show all";
    // ADR-0101 item 3 (phase R17b, TASK-0315): the segment of the ring and the command that start and end a focus.
    public const string FocusLabel = "Focus";
    // ADR-0102 item 1 (phase P9g, TASK-0316): each control of a file opens a dialog of the system, so its label ends with
    // three dots. Until TASK-0316 the panel had a field "File name" and the buttons Save as, Open and Export STL.
    public const string OpenProjectLabel = "Open project...";
    public const string ImportStlLabel = "Import STL...";
    public const string SaveAsLabel = "Save as...";

    // ADR-0205 item 2 (phase R34, TASK-0508): "Save" opens no dialog, so its label has no three dots.
    public const string SaveLabel = "Save";
    public const string ExportStlLabel = "Export STL...";

    // ADR-0268 item 1 (phase K6c, TASK-0584).
    public const string ExportStepLabel = "Export STEP...";
    public const string DocumentMessageLabel = "Document message";
    public const string UndoLabel = "Undo";
    public const string RedoLabel = "Redo";
    // Phase K5b (ADR-0076 item 7, TASK-0244): the list "New" has one entry for each primitive. The key of an entry is
    // the title of its pad.
    public const string NewBoxLabel = "New box";
    public const string NewCylinderLabel = "New cylinder";
    // Phase K5e (ADR-0089 item 5, TASK-0298): the cone, the sphere and the torus.
    public const string NewConeLabel = "New cone";
    public const string NewSphereLabel = "New sphere";
    public const string NewTorusLabel = "New torus";
    public const string MoveLabel = "Move";

    public const string SetDistanceLabel = "Set distance";
    // ADR-0245 item 7 (phase P12, TASK-0558): the size of the box or the cylinder that made the selected face.
    public const string SetSizeLabel = "Set size";

    // ADR-0056 item 2 (phase R13, TASK-0178): the toggles of the dimension overlay, and the line of the size of the
    // selected body.
    public const string DimensionsLabel = "Dimensions";
    public const string HiddenTooLabel = "Hidden too";
    public const string SizeLabel = "Size";
    public const string FaceLabel = "Face";
    public const string EdgeLabel = "Edge";

    // ADR-0034 items 6 and 8: the buttons of a new sketch in the panel, and the window of the
    // sketch with its controls. A row of the window has the label of its item (SketchText).
    public static readonly (string Label, Guid Datum)[] NewSketchButtons =
        [("Sketch XY", Datums.XY.Id), ("Sketch XZ", Datums.XZ.Id), ("Sketch YZ", Datums.YZ.Id)];

    // ADR-0053 item 6 (phase K0i, TASK-0171): the button that arms a tap on a face for a new sketch.
    public const string SketchOnFaceLabel = "Sketch Face";

    private readonly IntPtr _context;
    private readonly string _address;

    private readonly WindowTexts _texts;
    internal WindowFrame Pieces { get; } = new(WindowTexts.Of(System.Globalization.CultureInfo.CurrentUICulture)); // ADR-0802 item 4

    // ADR-0015 item 7 and ADR-0032 item 7: the length unit of the document, which the pad shows beside
    // each field. The host gives the unit of its session, which the header of the file gave (P8e,
    // TASK-0119). Until TASK-0119 the pad showed the constant mm.
    private readonly string _unit;
    private readonly UiInputRouter _router = new();
    private readonly List<Vector4> _panels = new();

    // The review of Codex of v0.265 (TASK-0284): the windows of the last frame, so a check in this frame sees the windows that
    // come after it in the frame, as the Images window and the message after the ring.
    private readonly List<Vector4> _lastPanels = new();

    // ADR-0080 (TASK-0248): the rectangles of the fixed controls, which a tap does not pass either.
    private readonly List<Vector4> _fixed = new();

    // Finding V173 of the codebase review of 2026-11-14 (TASK-0356): the fixed rectangles of the last frame, as _lastPanels,
    // so the plates of the dimensions see the list of the hidden bodies, which comes after them in the frame.
    private readonly List<Vector4> _lastFixed = new();
    private readonly Dictionary<string, Vector4> _items = new(StringComparer.Ordinal);
    private readonly (uint Width, uint Height, byte[] Rgba) _atlas;
    private readonly List<WindowAction> _actions = new();

    // The text of the name field of the rows (ADR-0099 item 2). ADR-0131 item 1 (phase R18k, TASK-0360): until TASK-0360 the
    // panel had a name field too, and a field held the body that it was filled for.
    private string _name = string.Empty;

    // ADR-0102 item 1 (TASK-0316): true when the host of this frame has files, so the command line holds their controls.
    private bool _files;

    // ADR-0205 item 2: true when the document of this frame has an origin, so the file menu and the command line hold "Save".
    private bool _save;

    private bool _textActive;

    // Finding V26 of the codebase review of 2026-10-28 (TASK-0090): a press that starts
    // outside the panel goes to the intents only, so Dear ImGui does not see the click away
    // and keeps its text field. The panel then drops the focus in the next frame, and the
    // keys after the press go to the scene at once. Until TASK-0090 the field kept its
    // buffer, and Rename could rename the body that the click selected with the text of
    // the field.
    private bool _dropFocus;

    // ADR-0221 items 1 and 2 (phase R47, TASK-0531): phone gives the controls of a phone, and fontDensity is the number of pixels
    // in one unit of the window, so the atlas draws each letter at the pixels of the display.
    public WindowUi(string address, string lengthUnit, bool phone = false, float fontDensity = 1f)
    {
        ArgumentNullException.ThrowIfNull(lengthUnit);
        if (!UiDrawDataConverter.VertexLayoutAgrees)
            throw new InvalidOperationException("The vertex of Dear ImGui does not have the layout of UiVertex.");

        _address = address;
        Pieces.SketchControls.Open = (pad, apply, active) => Pieces.NumberPad.Open(pad, apply, active ? NumberPad.Scope.Active : NumberPad.Scope.Sketch);
        Pieces.SizeLabels.Open = (pad, apply, ofSketch) => Pieces.NumberPad.Open(pad, apply, ofSketch ? NumberPad.Scope.Sketch : NumberPad.Scope.Body);
        Pieces.SectionControls.Open = Pieces.NumberPad.OpenLocal;
        Pieces.NumberPad.Unit = lengthUnit;
        Pieces.NumberPad.Opened = () => { Pieces.DrawingPage.ClosePad(); Pieces.SizeLabels.Pending = null; };
        Pieces.DrawingPage.CloseOther = Pieces.NumberPad.Close;
        _texts = Pieces.Texts;
        _unit = lengthUnit;
        Phone = phone;
        _density = phone ? RowDensity.ForTouch : DeviceDensity;
        _context = ImGui.CreateContext();
        ImGui.SetCurrentContext(_context);

        var io = ImGui.GetIO();

        // No file: the layout of a panel is not a setting that the desktop saves.
        io.NativePtr->IniFilename = null;
        io.NativePtr->LogFilename = null;
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;

        // ADR-0091 (the redesign, slice i, TASK-0292): Instrument Sans is the font of the interface, and JetBrains Mono the
        // font of a value on an edge. The atlas does not own the data, which the interface frees after its context. Until
        // TASK-0292 the font was the default bitmap font of Dear ImGui at a larger size (ADR-0027 item 6).
        _fontData = [FontData("InstrumentSans.ttf"), FontData("JetBrainsMono.ttf")];
        ImFontConfigPtr font = ImGuiNative.ImFontConfig_ImFontConfig();
        font.FontDataOwnedByAtlas = false;
        font.RasterizerDensity = fontDensity > 0f && float.IsFinite(fontDensity) ? fontDensity : 1f;
        fixed (ushort* characters = Characters)
        {
            font.GlyphRanges = (nint)characters;
            io.Fonts.AddFontFromMemoryTTF(_fontData[0].Pointer, _fontData[0].Length, Theme.FontSize, font);
            _monoFont = io.Fonts.AddFontFromMemoryTTF(_fontData[1].Pointer, _fontData[1].Length, Theme.FontSize, font);
            // ADR-0117 item 1 (phase R18d, TASK-0342): Instrument Sans again at the size of the name of a body, for its first row.
            _titleFont = io.Fonts.AddFontFromMemoryTTF(_fontData[0].Pointer, _fontData[0].Length, Theme.TitleSize, font);
            WindowFrame.LoadFonts(io, _fontData[0], font, Pieces.AnswerCard);

            // The atlas is built here, while the ranges are pinned: NewFrame refuses a font atlas that is not built, and the
            // native library stops the process on a failed check (TASK-0084).
            _atlas = BuildAtlas(io);
        }

        font.Destroy();

        var style = ImGui.GetStyle();
        style.FramePadding = new Vector2(12f, phone ? PhoneFramePaddingY : FramePaddingY);
        style.ItemSpacing = new Vector2(12f, 10f);
        style.WindowPadding = new Vector2(14f, 14f);
        style.ScrollbarSize = 24f;
        style.GrabMinSize = 24f;
        style.WindowRounding = 6f;
        style.FrameRounding = 4f;

        // ADR-0078 item 1 (TASK-0246): the colours of the theme of the redesign; the sizes above stay.
        Theme.Apply(style);
    }

    // ADR-0078 (TASK-0246): a colour of the style of this panel, and its sizes, for a test that may not name the library.
    internal Vector4 StyleColour(ImGuiCol slot)
    {
        ImGui.SetCurrentContext(_context);
        return ImGui.GetStyle().Colors[(int)slot];
    }

    // ADR-0108 (phase R18a, TASK-0332): the colours of the look of a control, for a test that may not name the library.
    internal (Vector4 Text, Vector4 Quiet, Vector4 Outline, Vector4 AtRest, Vector4 Hover, Vector4 Press, Vector4 Field) LookColours()
        => (StyleColour(ImGuiCol.Text), StyleColour(ImGuiCol.TextDisabled), StyleColour(ImGuiCol.Border), StyleColour(ImGuiCol.Button),
            StyleColour(ImGuiCol.ButtonHovered), StyleColour(ImGuiCol.ButtonActive), StyleColour(ImGuiCol.FrameBg));

    internal (Vector2 FramePadding, float WindowRounding, float FrameRounding) StyleSizes()
    {
        ImGui.SetCurrentContext(_context);
        var style = ImGui.GetStyle();
        return (style.FramePadding, style.WindowRounding, style.FrameRounding);
    }

    // ADR-0056 items 2 and 3: the toggles of the dimension overlay, a state of the client, off at each start.
    private bool _dimensions;
    private bool _hiddenToo;

    public bool ShowDimensions => _dimensions;

    // ADR-0101 items 3 and 4 (phase R17b, TASK-0315): the body of the focus, which the host gives before each frame, or null.
    internal Guid? Focus { get; set; }

    // ADR-0083 (TASK-0259): an import turns the dimensions on, so the name and the size of the part show at once.
    internal void ShowDimensionsOn() => _dimensions = true;

    public bool HiddenToo => _hiddenToo;

    // The text of the size of the selected body for this frame, or null.
    private string? _size;

    // V118 (TASK-0252): the insets of the safe area of the display, as left, top, right and bottom.
    private Vector4 _inset;

    // ADR-0100 item 5 (phase R17a, TASK-0314): true when the display of this frame is portrait, so the path line is under
    // the top bar and the panel under the path line.
    private bool _portrait;


    internal static bool Portrait(Vector2 display) => display.X < display.Y;

    // ADR-0075 item 3 (phase R12a, TASK-0236): the selected face for this frame, or null.
    private FaceLine? _face;

    // The height of one control: the font size plus two times the frame padding.
    public float ControlHeight
    {
        get
        {
            ImGui.SetCurrentContext(_context);
            return ImGui.GetFontSize() + 2 * ImGui.GetStyle().FramePadding.Y;
        }
    }

    // The rectangle (left, top, right, bottom) of a control of the last frame, or null.
    public Vector4? ItemRectangle(string label) => _items.TryGetValue(label, out var rectangle) ? rectangle : null;

    // ADR-0113 item 1 (phase R19, TASK-0336): each control of the last frame with its rectangle, for the test of the layout.
    internal IReadOnlyDictionary<string, Vector4> ItemRectangles => _items;

    // The rectangles (left, top, right, bottom) of the panels of the last frame.
    public IReadOnlyList<Vector4> PanelRectangles => _panels;

    public IReadOnlyList<Vector4> FixedRectangles => _fixed;

    // True when a point of the display is over a panel of the last frame.
    //
    // Finding V116 of the codebase review of 2026-11-06 (e) (TASK-0252): while a list of the panel is open, each point
    // belongs to the panel, so a press outside the list goes to the library, which closes the list, and the tap does not
    // reach the scene, as a list of a desktop program does. Until TASK-0252 the press went to the scene, and the list
    // stayed open.
    // Row B2.7 (TASK-0672): an open menu of the bars acts as an open list.
    public bool OverPanel(double x, double y)
        => Pieces.Covers(x, y)
            || _panels.Concat(_fixed).Any(panel => x >= panel.X && x < panel.Z && y >= panel.Y && y < panel.W)
            || Pieces.AnswerCard.Covers(x, y) || Pieces.CheckList.Covers(x, y) || Pieces.FunctionTool.Covers(x, y) || Pieces.SizeLabels.Covers(x, y) || OverRows(x, y);

    // The font atlas as RGBA pixels, for the renderer to upload. It is built once.
    public (uint Width, uint Height, byte[] Rgba) FontAtlas() => _atlas;

    private static (uint Width, uint Height, byte[] Rgba) BuildAtlas(ImGuiIOPtr io)
    {
        io.Fonts.GetTexDataAsRGBA32(out IntPtr pixels, out int width, out int height, out int bytesPerPixel);
        var rgba = new byte[width * height * bytesPerPixel];
        Marshal.Copy(pixels, rgba, 0, rgba.Length);
        return ((uint)width, (uint)height, rgba);
    }

    // The identifier of the texture of the font atlas, as the renderer gave it.
    public void SetFontTexture(ulong texture)
    {
        ImGui.SetCurrentContext(_context);
        ImGui.GetIO().Fonts.SetTexID((IntPtr)texture);
    }

    // Gives the samples of the panel to the library, and returns the samples for the state
    // machine of intents (ADR-0027 item 4).
    public IReadOnlyList<InputSample> Route(IEnumerable<InputSample> frame)
    {
        ImGui.SetCurrentContext(_context);
        var samples = frame as IReadOnlyList<InputSample> ?? frame.ToList();
        if (_textActive && samples.Any(sample => sample is PointerSample { Phase: PointerPhase.Down } press && !OverPanel(press.X, press.Y)))
        {
            _textActive = false;
            _dropFocus = true;
        }

        // ADR-0098 item 1 (the redesign, slice o, TASK-0312): Control and K give the command line the keys; an open pad keeps them.
        var sceneKeys = Pieces.NumberPad.Pad is null && Pieces.DrawingPage.SheetPadShown is null && !_textActive && !Pieces.StartSheet.Page && !Pieces.PageOpen && !Pieces.ProposalPanel.Asking;
        if (Pieces.NumberPad.Pad is null)
            WatchCommandKey(samples, sceneKeys);

        // ADR-0127 item 4 (phase R18g, TASK-0354): F frames, while no field, no pad and no home screen takes the keys.
        // ADR-0168 item 6 (phase R30c, TASK-0408, finding V199 of the codebase review of 2026-11-18): the pad of a sheet and the
        // sheet page hold the keys of the frame in which they show, also the Escape that closes them, so it reaches no intent.
        // ADR-0217 item 2 (phase P26, TASK-0526): while the reasons of a reject show, the keys go to the window, so Escape closes
        // them and reaches no intent.
        var menu = Pieces.TakeEscape(samples, _frameDisplay); // Row B2.7: an open menu of the bars holds the keys, and Escape closes it.
        var holdKeys = menu || _textActive || Pieces.NumberPad.Pad is not null || Pieces.DrawingPage.SheetPadShown is not null || Pieces.PageOpen || Pieces.ProposalPanel.Asking;
        // Finding V203 of the codebase review of 2026-11-18 (b) (TASK-0416): a field or a pad that holds the keys at the start of
        // the frame keeps them for the whole frame, so the Escape that closes the pad of a sheet or cancels a numeric pad does
        // not also reach the page. Until TASK-0416 the page read the pads after WatchSheetPadKeys had closed its pad, and it did
        // not read the numeric pad.
        var padHolds = menu || _textActive || Pieces.NumberPad.Pad is not null || Pieces.DrawingPage.SheetPadShown is not null;
        Pieces.DrawingPage.TakePadKeys(samples, _textActive || Pieces.StartSheet.Page, _actions);
        // ADR-0168 item 6: the keys of the sheet page; the keys of the views and F rest while it shows.
        Pieces.DrawingPage.TakeKeys(samples, padHolds || Pieces.StartSheet.Page);
        if (!menu && Pieces.NumberPad.Pad is null && Pieces.DrawingPage.SheetPadShown is null && !_textActive && !Pieces.StartSheet.Page && !Pieces.PageOpen)
        {
            WatchFrameKey(samples);
            // ADR-0309 item 3 (row B2.8, TASK-0673): the letters of the tools, under the same guard. A letter right after Control and K
            // belongs to the field, so the letters rest in that frame and in the two frames after it (ADR-0138).
            if (_quietViewKeys > 0)
                _quietViewKeys--;
            else
                Pieces.TakeKeys(samples);
            // ADR-0184 item 6 (phase R26, TASK-0447): Escape at the level of the document ends a section.
            if (!Pieces.NumberPad.BodySelected && !_sketchActive)
                Pieces.SectionControls.TakeKeys(samples);
        }

        // ADR-0032 item 6: while the pad is open, it takes each key and each text of the frame.
        var (panel, intents) = _router.Route(samples, OverPanel, holdKeys || Pieces.NumberPad.Pad is not null);
        // Finding V130 of the codebase review of 2026-11-07 (b) (TASK-0271): the home screen takes the place of the document,
        // so no sample of the frame reaches the scene or the keys of the document behind it.
        if (Pieces.StartSheet.Page)
            intents = [];
        var io = ImGui.GetIO();

        foreach (var sample in panel)
        {
            if (Pieces.NumberPad.Pad is not null && sample is KeySample or TextSample)
            {
                Pieces.NumberPad.Take(sample, _actions);
                // ADR-0098 item 5 (TASK-0312): the release of a key reaches the library too. A command of the command line
                // opens its pad in the frame of the press of Enter, so the pad took the release, the library held Enter as
                // down, and the next Enter of a field gave no press.
                if (sample is KeySample { Down: false } release && Key(release.Key) is { } released)
                    io.AddKeyEvent(released, false);
                continue;
            }

            switch (sample)
            {
                case PointerSample pointer:
                    io.AddMouseSourceEvent(pointer.Kind switch
                    {
                        DeviceKind.Touch => ImGuiMouseSource.TouchScreen,
                        DeviceKind.Pen => ImGuiMouseSource.Pen,
                        _ => ImGuiMouseSource.Mouse,
                    });
                    io.AddMousePosEvent((float)pointer.X, (float)pointer.Y);
                    Buttons(io, pointer);
                    break;

                case WheelSample wheel:
                    io.AddMouseWheelEvent(0f, (float)wheel.Steps);
                    break;

                case KeySample key:
                    io.AddKeyEvent(ImGuiKey.ModShift, (key.Modifiers & KeyModifiers.Shift) != 0);
                    io.AddKeyEvent(ImGuiKey.ModCtrl, (key.Modifiers & KeyModifiers.Control) != 0);
                    if (Key(key.Key) is { } imguiKey)
                        io.AddKeyEvent(imguiKey, key.Down);
                    break;

                case TextSample text:
                    io.AddInputCharactersUTF8(text.Text);
                    break;

                case FocusLostSample:
                    io.AddFocusEvent(false);
                    break;
            }
        }

        return intents;
    }

    // One frame of the user interface for a display of this size in pixels of the window,
    // and the pixels of the target for one pixel of the display.
    // The actions of the controls of the last frames, in their order; the call empties the list.
    public IReadOnlyList<WindowAction> TakeActions()
    {
        var actions = _actions.ToArray();
        _actions.Clear();

        // Finding V84 of the codebase review of 2026-11-05 (TASK-0181): the host called the arm for each action, and no
        // test drove that call. The panel applies each action to the arm here, with the active sketch of its last frame,
        // and gives the message of the last change of the arm.
        ArmMessage = null;
        foreach (var action in actions)
            ArmMessage = FaceArm.Panel(action, _sketchActive) ?? ArmMessage;
        return actions;
    }

    // ADR-0053 item 6: the arm of the button Face, a state of the client, and the message of its last change.
    public FaceArm FaceArm { get; } = new();

    public string? ArmMessage { get; private set; }

    // True when the sketch panel of the last frame had an active sketch.
    private bool _sketchActive;

    public UiDrawData Frame(float deltaSeconds, Vector2 displaySize, Vector2 framebufferScale, IReadOnlyList<LiveBody> bodies, Guid? selection = null, DocumentLine? document = null, SketchOverlay.Strokes? sketches = null, SketchPanel? sketchPanel = null, ImagePanel? imagePanel = null, DimensionOverlay.Strokes? dimensions = null, string? size = null, FaceLine? face = null, Vector4 safeInsets = default, IReadOnlyList<EdgeValues.Value>? values = null, IReadOnlyList<HistoryStep>? history = null, IReadOnlyList<ProposalCard>? proposals = null, IReadOnlyList<EdgeValues.Value>? sketchValues = null, TargetLines? targets = null)
    {
        ArgumentNullException.ThrowIfNull(bodies);
        _size = size;
        _inset = Pieces.Reserve(safeInsets, displaySize, Pieces.StartSheet.Page, WindowFrame.Waits(displaySize, Pieces.NumberPad.Pad is not null));
        _portrait = Portrait(displaySize);
        _face = face;
        _files = document is { Files: true };
        _save = document is { Files: true, Save: true };
        _sketchActive = sketchPanel?.Active is not null;
        _sketchPanel = sketchPanel;
        Pieces.SketchControls.Take(sketchPanel, Theme.Small(displaySize));
        // ADR-0119 item 1 (phase R18e, TASK-0346): the steps of the history of the selected body in this frame.
        _history = history;
        ImGui.SetCurrentContext(_context);
        var io = ImGui.GetIO();
        io.DisplaySize = displaySize;
        io.DisplayFramebufferScale = framebufferScale;
        io.DeltaTime = deltaSeconds > 0 ? deltaSeconds : 1f / 60f;

        _frameDisplay = displaySize;
        _lastPanels.Clear();
        _lastPanels.AddRange(_panels);
        _panels.Clear();
        _lastFixed.Clear();
        _lastFixed.AddRange(_fixed);
        _fixed.Clear();
        _anchorsTop = float.MaxValue;
        _items.Clear();
        Pieces.NumberPad.Follow(bodies, selection, sketchPanel, _actions);
        // ADR-0184 item 6 (phase R26, TASK-0447): no live body and the home screen end a section.
        if (bodies.Count == 0 || Pieces.StartSheet.Page)
            Pieces.SectionControls.Leave();
        Pieces.SectionControls.Unit = _unit;
        if (Pieces.StartSheet.Page)
            Pieces.DrawingPage.Leave();
        // ADR-0092 item 7 (TASK-0326): the waiting proposals of an agent; none on the home screen.
        Pieces.ProposalPanel.Show(Pieces.StartSheet.Page ? null : proposals);

        ImGui.NewFrame();
        if (_dropFocus)
        {
            ImGui.SetWindowFocus(null);
            _dropFocus = false;
        }

        // ADR-0168 item 1 (phase R30c, TASK-0408): the sheet page first, under each other window; it replaces the scene, so the
        // marks of the scene do not show while it shows.
        var pageFrame = new DrawingPage.PageFrame(displaySize, _inset, FreePixels(_lastPanels.Concat(_lastFixed)) ?? new(_inset.X, _inset.Y, displaySize.X - _inset.Z, displaySize.Y - _inset.W), LeastControlHeight);
        Pieces.DrawingPage.Draw(pageFrame, _items, _actions);
        var page = Pieces.PageOpen;
        var background = Pieces.DrawMarks(page, FreePixels(_lastPanels.Concat(_lastFixed)) ?? new(0f, 0f, displaySize.X, displaySize.Y), sketches, sketchPanel?.Active, face, targets ?? TargetLines.None, 16f + _inset.X, _items);

        // Row B2.10 (TASK-0677): the page of the start takes the place of the controls of a document.
        if (Pieces.StartSheet.Page)
        {
            Pieces.DrawBars(null, _actions, _items);
            // Finding V157 of the codebase review of 2026-11-09 (TASK-0324): the home screen has no command line, so a request
            // of its focus does not wait for the document. Until TASK-0324 the field took the keys after the home screen.
            Pieces.CommandField.Hide();
            Pieces.SizeLabels.Hide();
            (_rows, _rowsArea) = ([], null);
        }
        else
        {
            // ADR-0097 item 1 (the redesign, slice n, TASK-0308): the rows of an active sketch take the place of the panel.
            // ADR-0099 item 1 (the redesign, slice p, TASK-0313): the rows of a selected body take its place too.
            var selectedBody = bodies.FirstOrDefault(body => body.Id == selection);
            // ADR-0168 item 1 (TASK-0408): on a portrait display the sheet page takes the place of the panel too.
            // TASK-0418: an open pad, and open images, take the place of the panel and of the rows.
            Pieces.ImageControls.Take(imagePanel, sketchPanel?.Active is null && Pieces.NumberPad.Pad is null && !(page && _portrait));
            // Row B2.7 (TASK-0672): the bars of the spaces, of the file and of the view. A phone has no room for them over a pad.
            var idle = selectedBody is null && !_sketchActive && Pieces.NumberPad.Pad is null && Pieces.DrawingPage.SheetPadShown is null && !page && !Pieces.ImageControls.Shown && Pieces.SectionControls.Section is null && !Pieces.FileMessages.Waits && !_textActive;
            var bars = new List<(string Name, Action Run)>(Commands(bodies, selection));
            if (_face is not null && !_sketchActive)
                bars.Add(("Circle here", () => _actions.Add(new SketchOnSelectedFaceAction())));
            if (Focus is not null && selectedBody is null)
                bars.Add((FocusLabel, () => _actions.Add(new EndFocusAction())));
            if (_view is not null)
                bars.Add(("Lines", () => Pieces.LinePaper.On = !Pieces.LinePaper.On));
            if (bodies.Count > 0 && !_sketchActive)
                bars.AddRange([("Section", () => Pieces.SectionControls.UseSection(SectionControls.SectionLabel)), ("Joints", () => Pieces.AssemblyMarks.Shown = !Pieces.AssemblyMarks.Shown)]);
            if (Pieces.SectionControls.Section is not null)
                bars.AddRange([("Section plane", () => Pieces.SectionControls.UseSection(SectionControls.SectionPlaneLabel)), ("Section offset", () => Pieces.SectionControls.UseSection(SectionControls.SectionOffsetLabel)), ("Section flip", () => Pieces.SectionControls.UseSection(SectionControls.SectionFlipLabel))]);
            // Row B2.8 (TASK-0673): the ring opens when nothing else waits for an answer.
            var ringMay = Pieces.NumberPad.Pad is null && Pieces.DrawingPage.SheetPadShown is null && !page && !Pieces.ImageControls.Shown && !Pieces.FileMessages.Waits && !_textActive;
            if (Pieces.DrawingPage.HasSheet)
                bars.Add(("Sheet page", () => { if (page) Pieces.DrawingPage.ClosePage(); else Pieces.DrawingPage.OpenPage(); }));
            if (!Theme.Small(displaySize))
                bars.AddRange([("Compact rows", () => _density = RowDensity.Compact), ("Touch rows", () => _density = RowDensity.ForTouch)]);
            string?[] on = [_dimensions ? DimensionsLabel : null, _hiddenToo ? HiddenTooLabel : null, Pieces.AssemblyMarks.Shown ? "Joints" : null, Pieces.LinePaper.On ? "Lines" : null, Pieces.SectionControls.Section is null ? null : "Section", page ? "Sheet page" : null, Focus is null ? null : FocusLabel,
                _density == RowDensity.Compact ? "Compact rows" : "Touch rows", FlatViews.First(flat => flat.View == _view).Label, Pieces.StartSheet.InHand ? "Rectangle" : null, .. Pieces.SketchControls.On];
            Pieces.DrawBars(WindowFrame.Waits(displaySize, Pieces.NumberPad.Pad is not null) ? null : new BarsState(displaySize, safeInsets, page, idle, _sketchActive, document, _status, bodies, selection, bars, [.. on.OfType<string>()], Pieces.RemoveCard.Unresolved) { Focus = Focus, RingMay = ringMay }, _actions, _items);
            _anchorsTop = Pieces.AnswerCard.Above(displaySize.Y - 16f - _inset.W); // ADR-0601
            // ADR-0098 (TASK-0312): the command line.
            _dropFocus |= Pieces.DrawField(displaySize, _inset, safeInsets.W, Pieces.NumberPad.Pad is not null || Pieces.DrawingPage.SheetPadShown is not null || page || Pieces.ImageControls.Shown || Pieces.FileMessages.Waits, ValueCommands, _actions, _items); if (Pieces.CommandField.Panel is { } field) _fixed.Add(field);
            // ADR-0084 (TASK-0267): the rows of the selected body come first, so that the ring and the chips read them.
            PlaceRows(displaySize, selectedBody, selection is null ? null : values, bodies, document, history);
            // ADR-0125 item 4: the dimensions on the first channel, with the rectangles of the controls drawn so far.
            if (dimensions is not null)
            {
                background.ChannelsSetCurrent(0);
                Pieces.OuterSizes.Draw(dimensions, displaySize, selectedBody, Pieces.ProposalView.Card is not null, [.. _fixed, .. _lastFixed, .. _panels, .. _lastPanels, .. new[] { _rowsArea, Pieces.ProposalPanel.Rectangle }.OfType<Vector4>()], _monoFont);
                background.ChannelsSetCurrent(1);
            }
            Vector4[] taken = [.. new[] { _rowsArea, ItemRectangle(SceneMarks.PlateLabelItem), Pieces.SketchControls.Box, Pieces.ProposalPanel.Rectangle }.OfType<Vector4>()];
            Pieces.SizeLabels.Draw(new(new(_inset.X, _inset.Y, displaySize.X - _inset.Z, displaySize.Y - _inset.W), _monoFont, Theme.FontSize, TargetSize, _sketchActive ? sketchValues : selection is null ? null : values, Pieces.NumberPad.Pad is not null, Pieces.ProposalPanel.Cards.FirstOrDefault()?.Values, taken, point => !OverWindowAtRelease() && RowAt(point) is null, _sketchActive, _unit), _items, _actions);
            // ADR-0084 (TASK-0267): the rows of the selected body, with no panel, over the chips.
            Rows(selectedBody);
            // Row B2.13 (TASK-0680): the proposal of the assistant, near the part.
            var held = CameraGesture || ImGui.IsMouseDown(ImGuiMouseButton.Left);
            Pieces.DrawProposal(new(displaySize, _inset, FreePixels(_lastPanels.Concat(_lastFixed)) ?? new(_inset.X, _inset.Y, displaySize.X - _inset.Z, displaySize.Y - _inset.W), [.. _panels, .. _fixed, .. _rowsArea is { } rows ? [rows] : Array.Empty<Vector4>()],
                bodies, _unit, Pieces.ProposalPanel.Cards.FirstOrDefault() is { } shown && page && Pieces.DrawingPage.ProposalOnPage(shown) ? Pieces.DrawingPage.PageSheetId : null, Pieces.NumberPad.Pad is not null || Pieces.DrawingPage.SheetPadShown is not null || Pieces.ImageControls.Shown, _sketchActive, held, _status?.Log), _actions, _items);
            Pieces.SketchControls.Draw(new(displaySize, _inset, PanelTop, CommandLeft(displaySize) - 12f, Pieces.CommandField.Panel?.W, _monoFont, Theme.FontSize, _titleFont, Theme.TitleSize, TargetSize, _unit, Pieces.NumberPad.Pad is not null, _rowsArea is null && !(Phone && Pieces.ProposalPanel.Open)), _items, _actions);
            if (Pieces.SketchControls.Box is { } sketchBox)
                _panels.Add(sketchBox);
            Pieces.ImageControls.Draw(Pieces.ImageControls.Shown ? imagePanel : null, new(16f + _inset.X, PanelTop, _portrait ? displaySize.X - 16f - _inset.Z : CommandLeft(displaySize) - 12f, displaySize.Y - 16f - _inset.W, LeastControlHeight, _unit), _items, _actions);
            if (Pieces.ImageControls.ImagesRectangle is { } images)
                _panels.Add(images);
            Pieces.AnswerCard.Keep(selectedBody is not null && (Pieces.JointControls.Held(selectedBody.Id) || Pieces.BendingTool.Body == selectedBody.Id || Pieces.FunctionTool.Body == selectedBody.Id) ? selectedBody.Id : null);
            if (Pieces.AnswerCard.Draw(new(displaySize, _inset, FreePixels(_lastPanels.Concat(_lastFixed)) ?? new(8f, 8f, displaySize.X - 8f, displaySize.Y - 8f), [.. _items.Where(item => item.Key.StartsWith("Ring", StringComparison.Ordinal)).Select(item => item.Value), .. Pieces.CheckList.Head is { } head ? [head] : Array.Empty<Vector4>()], [.. _panels, .. _fixed], Phone, CameraGesture), _actions) is { } card) _items[nameof(AnswerCard)] = card;
            foreach (var (item, box) in Pieces.AnswerCard.ItemRectangles) _items[$"{nameof(AnswerCard)} {item}"] = box;
            // ADR-0246 item 8 (phase P25, TASK-0559): the card of a removal, in the same place; only one of the two opens at a time.
            if (Pieces.RemoveCard.Draw(Pieces.AnswerCard.Body is null ? selectedBody : null, displaySize, _inset, _actions, _items) is { } question)
                _fixed.Add(question);
        }

        _fixed.AddRange(Pieces.DrawStart(displaySize, _inset, LeastControlHeight, _actions, _items));
        if (Pieces.SaveNotice.Draw(displaySize, _inset, LeastControlHeight, _actions, _items) is { } notice) _panels.Add(notice); Pieces.DrawFits(!Pieces.StartSheet.Page && !page, FreePixels(_lastPanels.Concat(_lastFixed)), _lastPanels, displaySize, _inset, LeastControlHeight, _actions, _items); // P0.502, B1.6
        _panels.AddRange(Pieces.FileMessages.Draw(displaySize, _inset, LeastControlHeight, _actions, _items)); // over the other windows
        if (Pieces.NumberPad.Draw(new(displaySize, _inset, PanelTop, CommandLeft(displaySize), Pieces.SketchControls.Box, LeastControlHeight, _view, Pieces.OnSheet(_view)), _items, _actions) is { } numbers)
            _panels.Add(numbers);
        // ADR-0167 item 5 (phase R30b, TASK-0407): the pad of the paper and the scale of a sheet.
        if (Pieces.DrawingPage.DrawPad(pageFrame, _items, _actions) is { } sheetPad)
            _panels.Add(sheetPad);
        background.ChannelsMerge();
        ImGui.Render();

        _textActive = io.WantTextInput;
        return UiDrawDataConverter.Convert(ImGui.GetDrawData());
    }

    private void Item(string label)
    {
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        _items[label] = new Vector4(min.X, min.Y, max.X, max.Y);
    }

    // The button of a mouse sample, or the one button of a finger or a pen.
    private static void Buttons(ImGuiIOPtr io, PointerSample sample)
    {
        if (sample.Phase == PointerPhase.Cancel)
        {
            for (var button = 0; button < 3; button++)
                io.AddMouseButtonEvent(button, false);
            return;
        }

        if (sample.Phase is not (PointerPhase.Down or PointerPhase.Up))
            return;

        var down = sample.Phase == PointerPhase.Down;
        if (sample.Kind != DeviceKind.Mouse)
        {
            io.AddMouseButtonEvent(0, down);
            return;
        }

        if ((sample.Buttons & PointerButtons.Left) != 0)
            io.AddMouseButtonEvent(0, down);
        if ((sample.Buttons & PointerButtons.Right) != 0)
            io.AddMouseButtonEvent(1, down);
        if ((sample.Buttons & PointerButtons.Middle) != 0)
            io.AddMouseButtonEvent(2, down);
    }

    private static ImGuiKey? Key(InputKey key) => key switch
    {
        InputKey.ArrowLeft => ImGuiKey.LeftArrow,
        InputKey.ArrowRight => ImGuiKey.RightArrow,
        InputKey.ArrowUp => ImGuiKey.UpArrow,
        InputKey.ArrowDown => ImGuiKey.DownArrow,
        InputKey.Backspace => ImGuiKey.Backspace,
        InputKey.Delete => ImGuiKey.Delete,
        InputKey.Home => ImGuiKey.Home,
        InputKey.End => ImGuiKey.End,
        InputKey.Enter => ImGuiKey.Enter,
        InputKey.Escape => ImGuiKey.Escape,
        InputKey.Tab => ImGuiKey.Tab,
        _ => null,
    };

    // ADR-0091: the bytes of a font of the assembly, in memory that the interface frees.
    private static (nint Pointer, int Length) FontData(string name)
    {
        using var stream = typeof(WindowUi).Assembly.GetManifestResourceStream("Client.App.Fonts." + name)
            ?? throw new InvalidOperationException($"The assembly holds no font {name}.");
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        var pointer = System.Runtime.InteropServices.Marshal.AllocHGlobal(bytes.Length);
        System.Runtime.InteropServices.Marshal.Copy(bytes, 0, pointer, bytes.Length);
        return (pointer, bytes.Length);
    }

    // ADR-0800 item 6: the characters of the atlas, as pairs of a first and a last character: Latin-1, then œ and Œ, the curved
    // quotes and the three dots. Dear ImGui takes Latin-1 only when a font gives no range. A zero ends the list.
    private static readonly ushort[] Characters = [0x0020, 0x00FF, 0x0152, 0x0153, 0x2018, 0x201D, 0x2026, 0x2026, 0];

    // The two fonts of ADR-0091, and the font of a value.
    private readonly (nint Pointer, int Length)[] _fontData;
    private readonly ImFontPtr _monoFont;

    // ADR-0119 item 1 (phase R18e, TASK-0346): the steps of the history of this frame, and the step of the sketch that made the
    // selected body: the first step that opens a sketch, or null, as the row "Made from" of ADR-0117 item 2.
    private IReadOnlyList<HistoryStep>? _history;

    // ADR-0123 item 1 (finding V168, TASK-0350): the step of the sketch that made the selected body, which the history marks.
    internal HistoryStep? SketchStep => _history?.FirstOrDefault(step => step.MadeFrom);

    // ADR-0117 item 1: the font of the name of a selected body in its first row.
    private readonly ImFontPtr _titleFont;

    // ADR-0091: the count of the fonts of the atlas, and the widths of a text in the font of the interface and in the font
    // of a value, for a test.
    internal int FontCount => ImGui.GetIO().Fonts.Fonts.Size;

    internal (float Sans, float Mono) TextWidths(string text)
        => (ImGui.GetIO().Fonts.Fonts[0].CalcTextSizeA(Theme.FontSize, float.MaxValue, 0f, text).X, _monoFont.CalcTextSizeA(Theme.FontSize, float.MaxValue, 0f, text).X);

    public void Dispose()
    {
        ImGui.DestroyContext(_context);
        foreach (var (pointer, _) in _fontData)
            System.Runtime.InteropServices.Marshal.FreeHGlobal(pointer);
    }
}
