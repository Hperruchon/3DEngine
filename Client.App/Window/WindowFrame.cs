using System.Numerics;
using Client.App.Look;
using Client.Core.Input;
using Client.Core.Models;
using Design.Core.Queries;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0802 item 2 (row P0.289, TASK-1604): the frame of the window holds each piece. A piece never uses another piece.
internal sealed class WindowFrame(WindowTexts texts)
{
    private readonly SpaceTools _tools = new(texts);

    // Row B2.7 (TASK-0672): the lists that the person left open, the presses on the spaces that the frame knows, and what the last frame was.
    private OpenLists _lists = new(false, true, true);
    private int _presses;
    private bool _idle, _sketching;

    // Row B2.8 (TASK-0673): the choices of the device, and the key that waits for the tools of its frame.
    private WindowChoices _choices;
    private InputKey? _key;

    // Row B2.9 (TASK-0676): the commands of the frame for the field, or null while the bars do not show.
    // Row B2.9: the lines of the command field in this frame, or null when the bars do not show.
    public IReadOnlyList<FieldCommand>? InField { get; private set; }

    // The texts of the language of the person.
    public WindowTexts Texts { get; } = texts;

    public AssemblyMarks AssemblyMarks { get; } = new();

    public BendingTool BendingTool { get; } = new();

    public CatchTool CatchTool { get; } = new();
    public CameraAndLight CameraAndLight { get; } = new();

    public ColourCard ColourCard { get; } = new();

    public PartPalette PartPalette { get; } = new();

    // For the picture: the colours of the view « Couleurs » while it is on, and true while the person chooses a colour.
    public (Func<string, Vector4?>? Parts, bool Solid) Colours => (PartPalette.Shown ? PartPalette.Fill : null, ColourCard.Open);

    // Row S8.11: the colours and the bent shape of a whole part.
    public StrengthTool StrengthTool { get; } = new();

    // ADR-0601 (row B2.3, TASK-1202).
    public AnswerCard AnswerCard { get; } = new(texts);

    // Row P0.502 (TASK-0665).
    public KeptWork KeptWork { get; } = new(texts);

    // Row B2.10 (TASK-0677): the start, and the message and the question of a file.
    public StartSheet StartSheet { get; } = new(texts);

    public FileMessages FileMessages { get; } = new(texts);

    public SaveNotice SaveNotice { get; } = new(texts);

    // Annex 4, "Window" (row B1.6, TASK-0669): the function of a gap, and the counts of the check of the gaps.
    public FunctionTool FunctionTool { get; } = new();

    public RepeatTool RepeatTool { get; } = new();

    public HollowTool HollowTool { get; } = new();

    public RoundTool RoundTool { get; } = new();
    public TongueTool TongueTool { get; } = new();

    public CheckList CheckList { get; } = new(texts);

    // Row B2.7 (TASK-0672): the five spaces and their bar, the bar at the top, the parts, and the controls of the view.
    public SpaceBar SpaceBar { get; } = new(texts);

    public TopBar TopBar { get; } = new(texts);

    public PartsList PartsList { get; } = new(texts);

    // Row B7.7 (TASK-0687): the list of the parts in « Fabriquer ». PartsList keeps if the list is open.
    public MakingPage MakingPage { get; } = new(texts);

    // Row S5.8 (TASK-1678): the tool « Câbler » takes the place of the parts.
    public WiringTool WiringTool { get; } = new(texts);

    // Row S3.7 (TASK-1682): the motor, the springs and the transmission of a joint, in the same place.
    public DriveTool DriveTool { get; } = new(texts);

    // Row S7.13 (TASK-1688): « Équilibre » and the floor, in the same place.
    public FloorTool FloorTool { get; } = new(texts);

    public MaterialsTool MaterialsTool { get; } = new(texts);

    public ShoppingTool ShoppingTool { get; } = new(texts);

    public NamedSizes NamedSizes { get; } = new(texts);

    public FloorMarks FloorMarks { get; } = new();

    // Row S3.8 (TASK-1687): the space « Animer ».
    public PlayBar PlayBar { get; } = new(texts);

    public OrdersTool OrdersTool { get; } = new(texts);

    public ViewControls ViewControls { get; } = new(texts);

    // Row B2.8 (TASK-0673): the ring around the finger, and the line of the hidden parts.
    public ToolRing ToolRing { get; } = new();

    // Row B2.18 (TASK-0681).
    public HistoryList HistoryList { get; } = new(texts);

    public HiddenChip HiddenChip { get; } = new(texts);

    public FieldKeys FieldKeys { get; } = new();

    // Row B2.9 (TASK-0676).
    public CommandField CommandField { get; } = new(texts);

    // Row B2.8 (TASK-0673): the joint of the selected part, what places it, and the question before a part goes.
    public JointControls JointControls { get; } = new();

    // Row B2.13 (TASK-0680): the proposal of the assistant, and what it says and shows of the change.
    public ProposalView ProposalView { get; } = new(texts);

    public ProposalPanel ProposalPanel { get; } = new(texts);

    // Row B2.12 (TASK-0678): the sizes on the edges.
    public SizeLabels SizeLabels { get; } = new(texts);

    public SketchControls SketchControls { get; } = new(texts);

    // Row B2.14 (TASK-0682): the page « Plan coté », the section and the images.
    public DrawingPage DrawingPage { get; } = new(texts);

    public SectionControls SectionControls { get; } = new(texts);

    public ImageControls ImageControls { get; } = new(texts);

    // The page takes the place of the 3D view. The start has no page.
    public bool PageOpen => DrawingPage.PageOpen && !StartSheet.Page;

    // Row B2.15 (TASK-0683).
    public SceneMarks SceneMarks { get; } = new(texts);

    public OuterSizes OuterSizes { get; } = new();

    public LinePaper LinePaper { get; } = new(texts);

    public PartFold PartFold { get; } = new(texts);

    public FrameAxes FrameAxes { get; } = new(texts);

    public NumberPad NumberPad { get; } = new(texts);

    // ADR-0176 item 2: the value of the open pad that can go on a sheet: a value of the selected body with an edge, while a sheet has a
    // view of the flat view of the window.
    public EdgeValues.Value? OnSheet(FlatView? view)
        => view is { } flat && NumberPad.OfBody && SizeLabels.Pending is { } key && DrawingPage.HasView(SheetPlacement.FrameOf(flat))
            && SizeLabels.Values.FirstOrDefault(size => size.Key == key) is { Model: not null, Reference: false, Free: false } value ? value : null;

    public PlaceControls PlaceControls { get; } = new(texts);

    public RemoveCard RemoveCard { get; } = new(texts);

    // A pull by hand stops at the first contact that the app knows.
    public bool StopAtContact => _choices.StopAtContact;

    public void RestoreChoices(WindowChoices choices)
    {
        _choices = choices;
        (SpaceBar.RingOnly, SpaceBar.Faster) = (choices.RingOnly, choices.Faster);
    }

    // The ring opens only when nothing else waits for an answer.
    public bool RingMay { get; private set; }

    // The letters of the tools and of the views (ADR-0309 item 3). The caller gives them only while no field and no pad has the keys.
    public void TakeKeys(IEnumerable<InputSample> samples)
    {
        foreach (var key in samples.OfType<KeySample>().Where(key => key.Down && (key.Modifiers & KeyModifiers.Control) == 0))
        {
            if (key.Key == InputKey.F && (key.Modifiers & KeyModifiers.Shift) != 0)
                ViewControls.OpenViews();
            else if ((key.Modifiers & KeyModifiers.Shift) == 0)
                _key = key.Key;
        }
    }

    // The fonts of the pieces go after the font of the answer card, so each font keeps its place in the list.
    public static void LoadFonts(ImGuiIOPtr io, (nint Pointer, int Length) data, ImFontConfigPtr font, AnswerCard card)
    {
        card.LoadFont(io, data, font);
        io.Fonts.AddFontFromMemoryTTF(data.Pointer, data.Length, Theme.BarSize, font);
        io.Fonts.AddFontFromMemoryTTF(data.Pointer, data.Length, Theme.LabelSize, font);
    }

    // The marks over the scene, from the lowest: the paper of the lines, the active drawing on its plate, the marks of the joints, of the
    // bending and of a function, the selected face, the targets of a proposal, and the handle of a joint. They stay under each control. The
    // background list has two channels until the end of the frame: the outer sizes go on the first one, after the controls that they avoid.
    public ImDrawListPtr DrawMarks(bool page, Vector4 room, SketchOverlay.Strokes? sketches, SketchInfo? sketch, FaceLine? face, TargetLines targets, float left, IDictionary<string, Vector4> items)
    {
        var background = ImGui.GetBackgroundDrawList();
        var scene = !page && !StartSheet.Page;
        if (scene)
            LinePaper.Draw(room);
        // ADR-0166 item 3: with the lines of a flat view, no outline of a sketch.
        if (sketches is not null && !LinePaper.Waits && !page)
        {
            SceneMarks.Plate(sketches, sketch);
            SceneMarks.Sketches(sketches);
            if (sketch is not null)
                SceneMarks.PlateText(sketches, sketch, SketchControls.Title(sketch), SketchControls.State(sketch), left, items);
        }

        background.ChannelsSplit(2);
        background.ChannelsSetCurrent(1);
        OuterSizes.Plates.Clear();
        if (scene)
        {
            AssemblyMarks.Draw();
            BendingTool.Draw();
            CatchTool.DrawMarks();
            FunctionTool.DrawMarks();
            RepeatTool.Draw();
            HollowTool.Draw();
            RoundTool.Draw();
            TongueTool.Draw();
            FloorMarks.Draw();
        }

        if (face is not null && !page)
            SceneMarks.FaceOutline(face);
        SceneMarks.Targets(!page && ProposalPanel.Cards.Count > 0 ? targets : TargetLines.None);
        if (scene)
            JointControls.Draw(items, SizeLabels.Places);
        return background;
    }

    // The lists that the device kept.
    public void RestoreLists(OpenLists lists)
    {
        _lists = lists;
        PartsList.Restore(lists.Parts);
        CheckList.Open = lists.Checks;
    }

    // The room that the bars take from each side, added to the part that the device keeps free. The home screen has no bar.
    public Vector4 Reserve(Vector4 safe, Vector2 display, bool home, bool waits)
    {
        if (home || waits)
            return safe;
        var small = Theme.Small(display);
        return safe + new Vector4(!small && WiringTool.Open ? WiringTool.Room : !small && (DriveTool.Open is not null || FloorTool.Open || MaterialsTool.Open || ShoppingTool.Open || NamedSizes.Open) ? ToolLines.Room : !small && OrdersTool.Open ? OrdersTool.Room : !small && PartsList.Open ? SpaceBar.Current == Space.Make ? MakingPage.Room : PartsList.Room : 0f, small ? TopBar.SmallRoom : TopBar.WideRoom, 0f, Bottom(display));
    }

    // A phone has no room for the bars over an open number pad. The bars wait then, and they come back after the answer.
    public static bool Waits(Vector2 display, bool pad) => pad && Theme.Small(display);

    // True for a point that belongs to the bars. An open menu takes each point, so a press beside it closes it and reaches no part.
    public bool Covers(double x, double y) => MakingPage.Covers(x, y) || WiringTool.Covers(x, y) || DriveTool.Column.Covers(x, y) || FloorTool.Column.Covers(x, y) || MaterialsTool.Column.Covers(x, y) || ShoppingTool.Column.Covers(x, y) || NamedSizes.Column.Covers(x, y) || OrdersTool.Covers(x, y) || PlayBar.Covers(x, y) || ProposalPanel.Covers(x, y) || CommandField.Covers(x, y) || ToolRing.Covers(x, y) || HiddenChip.Covers(x, y) || FrameAxes.Covers(x, y) || SpaceBar.Covers(x, y) || TopBar.Covers(x, y) || ViewControls.Covers(x, y) || PartsList.Covers(x, y) || HistoryList.Covers(x, y) || DrawingPage.Covers(x, y);

    // Escape, and Back of a phone: first an open menu closes, then the front thing of the window closes, and last the person comes back to
    // « Dessiner ». True when the menu keeps the keys of the frame.
    public bool TakeEscape(IEnumerable<InputSample> samples, Vector2 display)
    {
        // A page of a tool stands over the parts of a phone, so it closes first.
        var sheet = Theme.Small(display) && !ToolOpen && (PartsList.Open || HistoryList.Open);
        var list = SpaceBar.MenuOpen || TopBar.MenuOpen || ViewControls.MenuOpen || FrameAxes.MenuOpen;
        var menu = list || sheet;
        if (!samples.Any(sample => sample is KeySample { Down: true, Key: InputKey.Escape }))
            return menu;
        if (FileMessages.TakeEscape())
            return true;
        if (menu)
        {
            SpaceBar.Close();
            TopBar.Close();
            ViewControls.Close();
            FrameAxes.Close();
            // One press closes one thing: the parts and the steps stay under a menu.
            if (sheet && !list)
            {
                PartsList.Restore(false);
                HistoryList.Open = false;
            }

            return true;
        }

        // The reasons of a refusal close before the work under them.
        if (ProposalPanel.Asking)
        {
            ProposalPanel.StopAsking();
            return true;
        }

        // The answer of an order closes as a menu does. While the person writes, the field reads Escape itself.
        if (CommandField is { Answer: not null, Writes: false })
        {
            CommandField.Answer = null;
            return true;
        }

        // The menus lie over the ring, so the ring closes after them.
        if (ToolRing.Shown)
        {
            ToolRing.Close();
            return true;
        }

        if (StartSheet.TakeEscape())
            return true;

        if (CameraAndLight.Open || ColourCard.Open)
        {
            CameraAndLight.Open = ColourCard.Open = false;
            return true;
        }

        if (WiringTool.Open)
        {
            WiringTool.Back();
            return true;
        }

        if (DriveTool.Open is not null)
        {
            DriveTool.Back();
            return true;
        }

        if (FloorTool.Open)
        {
            FloorTool.Back();
            return true;
        }

        if (MaterialsTool.Open)
        {
            MaterialsTool.Back();
            return true;
        }

        if (ShoppingTool.Open)
        {
            ShoppingTool.Close();
            return true;
        }

        if (NamedSizes.Open)
        {
            NamedSizes.Back();
            return true;
        }

        // The field reads Escape itself while the person writes.
        if (OrdersTool.Open)
        {
            if (!OrdersTool.Writes)
                OrdersTool.Back();
            return true;
        }

        if (_idle && !FunctionTool.Shown && SpaceBar.Current != Space.Draw)
            Enter(Space.Draw, display, null);
        return false;
    }

    // Row B2.10: the start over the free part, down to the command field or to the bars.
    public IReadOnlyList<Vector4> DrawStart(Vector2 display, Vector4 inset, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
        => StartSheet.Draw(display, inset, Theme.Small(display) && CommandField.Panel is { } field ? Math.Min(display.Y - inset.W, field.Y) : display.Y - inset.W, least, rows => KeptWork.Draw(rows, least, actions, items), actions, items);

    // The bars of a frame of a document. A null state is a frame with no bars: the home screen, or an open pad of a phone.
    public void DrawBars(BarsState? shown, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        _idle = shown?.Idle == true;
        if (shown is null)
        {
            SpaceBar.Hide();
            TopBar.Hide();
            ViewControls.Hide();
            PartsList.Hide();
            MakingPage.Hide();
            WiringTool.Hide();
            DriveTool.Column.Hide();
            FloorTool.Column.Hide();
            MaterialsTool.Column.Hide();
            ShoppingTool.Column.Hide();
            NamedSizes.Column.Hide();
            OrdersTool.Hide();
            PlayBar.Hide();
            HistoryList.Hide();
            HiddenChip.Hide();
            ToolRing.Close();
            (RingMay, _key, InField) = (false, null, null);
            return;
        }

        CheckList.ShowOthers(shown.Bodies, shown.Status);
        var state = shown with
        {
            Summary = CheckList.Summary,
            Commands = [.. shown.Commands, ("History", () => Steps(shown.Display)), ("Ring only", () => Choose(_choices with { RingOnly = !_choices.RingOnly }, actions)),
                .. shown.Bodies.Count > 1 ? [("Stop at contact", () => Choose(_choices with { StopAtContact = !_choices.StopAtContact }, actions))] : Array.Empty<(string, Action)>()],
            On = [.. shown.On, .. WiringTool.Open ? ["wire"] : Array.Empty<string>(), .. DriveTool.Open is { } drive ? [drive] : Array.Empty<string>(), .. FloorTool.Open ? ["balance"] : Array.Empty<string>(), .. MaterialsTool.Open ? ["materials"] : Array.Empty<string>(), .. ShoppingTool.Open ? ["shopping"] : Array.Empty<string>(), .. NamedSizes.Open ? ["named-sizes"] : Array.Empty<string>(), .. HistoryList.Open ? ["History"] : Array.Empty<string>(), .. _choices.RingOnly ? ["Ring only"] : Array.Empty<string>(), .. _choices.StopAtContact ? ["Stop at contact"] : Array.Empty<string>()],
        };
        if (state.Sketching != _sketching || !state.RingMay)
            ToolRing.Close();
        RingMay = state.RingMay;
        // A sketch that opens has its tools in « Dessiner ».
        if (state.Sketching && !_sketching && SpaceBar.Current != Space.Draw)
            Enter(Space.Draw, state.Display, null);
        _sketching = state.Sketching;

        var run = state.Commands.GroupBy(command => _tools.KeyOf(command.Name)).ToDictionary(group => group.Key, group => group.First().Run);
        var on = state.On.Select(_tools.KeyOf).ToHashSet();
        var tools = _tools.Of(state.Commands, [.. on], state.Sketching, state.Bodies.Count > 0, Theme.Small(state.Display), SketchControls.ChainOpen);
        var before = SpaceBar.Current;
        if (_key is { } key)
            Letter(key, tools, run, state);
        _key = null;
        InField = FieldCommands(state, tools, actions);
        // The page of a drawing belongs to « Fabriquer »: over it, no other tool acts.
        SpaceBar.Draw(state.Display, state.Safe, tools, !state.Page || SpaceBar.Current == Space.Make, items);
        if (SpaceBar.Presses != _presses)
        {
            _presses = SpaceBar.Presses;
            Enter(SpaceBar.Current, state.Display, actions, before);
        }

        if (SpaceBar.Faster != _choices.Faster)
            Choose(_choices with { Faster = SpaceBar.Faster }, actions);

        var parts = TopBar.Draw(state, run, SpaceBar.Left, ViewControls.Right(state.Display), PartsList.Open, items);
        // « Bilan » opens the list of the checks. It never closes it.
        if (TopBar.TakeSummary())
        {
            if (SpaceBar.Current != Space.Check)
                Enter(Space.Check, state.Display, actions);
            if (!CheckList.Open)
            {
                CheckList.Open = true;
                Keep(_lists with { Checks = true }, actions);
            }
        }

        // On a PC « Cotes » shows the numbers on the part and opens the page of the named sizes. The second press takes both away.
        if (!Theme.Small(state.Display) && run.TryGetValue("dimensions", out var numbers))
            run["dimensions"] = () =>
            {
                numbers();
                if (on.Contains("dimensions"))
                    NamedSizes.Close();
                else if (!ToolOpen && SpaceBar.Current == Space.Draw)
                    NamedSizes.Toggle();
            };
        parts |= ViewControls.Draw(state, run, on, PartsList.Open, items);
        if (SpaceBar.Current != Space.Assemble)
        {
            WiringTool.Close();
            DriveTool.Close();
        }

        if (SpaceBar.Current != Space.Check)
            FloorTool.Close();
        if (SpaceBar.Current != Space.Make)
        {
            MaterialsTool.Close();
            ShoppingTool.Close();
        }

        if (SpaceBar.Current != Space.Animate)
            OrdersTool.Close();
        // The sizes stay in each space. A tool that opens after them takes their column.
        if (WiringTool.Open || DriveTool.Open is not null || FloorTool.Open || MaterialsTool.Open || ShoppingTool.Open || OrdersTool.Open)
            NamedSizes.Close();
        if (parts)
        {
            PartsList.Open = ToolOpen || !PartsList.Open;
            CloseTools();
        }

        if (MakingPage.TakeMaterials())
            MaterialsTool.Toggle();
        if (PlayBar.TakeOrders())
            OrdersTool.Toggle();

        if (OrdersTool.Program.TakeFloor())
        {
            OrdersTool.Close();
            Enter(Space.Check, state.Display, actions);
            if (!FloorTool.Open)
                FloorTool.Toggle();
        }

        // A phone has room for one list, and on a PC the steps go with the column.
        if (Theme.Small(state.Display) == (PartsList.Open || ToolOpen))
            HistoryList.Open = false;
        var bottom = Bottom(state.Display);
        var under = bottom + (Theme.Small(state.Display) ? 0f : HistoryList.Foot(state, state.Display.Y - state.Safe.Y - state.Safe.W - bottom - 80f));
        if (WiringTool.Open)
        {
            PartsList.Hide();
            MakingPage.Hide();
            WiringTool.Draw(state, TopBar.SmallRoom, under, NumberPad.OpenLocal, (pad, apply) => NumberPad.Open(pad, apply), actions, items);
        }
        else if (DriveTool.Open is not null)
        {
            PartsList.Hide();
            MakingPage.Hide();
            DriveTool.Draw(state, TopBar.SmallRoom, under, NumberPad.OpenLocal, (pad, apply) => NumberPad.Open(pad, apply), actions, items);
        }
        else if (FloorTool.Open)
        {
            PartsList.Hide();
            MakingPage.Hide();
            FloorTool.Draw(state, TopBar.SmallRoom, under, (pad, apply) => NumberPad.Open(pad, apply), actions, items);
        }
        else if (NamedSizes.Open)
        {
            PartsList.Hide();
            NamedSizes.Draw(state, TopBar.SmallRoom, under, actions, items);
        }
        else if (MaterialsTool.Open)
        {
            PartsList.Hide();
            MakingPage.Hide();
            MaterialsTool.Draw(state, TopBar.SmallRoom, under, MakingPage.Shown?.Parts.FirstOrDefault(part => part.Id == state.Selection) is { } chosen ? (chosen.Id, chosen.Name, chosen.Material) : null, NumberPad.OpenLocal, actions, items);
        }
        else if (ShoppingTool.Open)
        {
            PartsList.Hide();
            MakingPage.Hide();
            ShoppingTool.Draw(state, TopBar.SmallRoom, under, actions, items);
        }
        else if (OrdersTool.Open)
        {
            PartsList.Hide();
            MakingPage.Hide();
            OrdersTool.Draw(state, TopBar.SmallRoom, under, (pad, apply) => NumberPad.Open(pad, apply), actions, items);
        }
        else if (SpaceBar.Current == Space.Make && PartsList.Open)
        {
            PartsList.Hide();
            if (MakingPage.Draw(state, under, actions, items))
                PartsList.Open = false;
        }
        else
        {
            MakingPage.Hide();
            PartsList.Draw(state, under, actions, items);
        }

        if (SpaceBar.Current == Space.Animate && !state.Page)
            PlayBar.Draw(state.Display, state.Safe, Theme.Small(state.Display) ? SpaceBar.SpacesHeight : 14f, OrdersTool.Open, items);
        else
            PlayBar.Hide();
        HistoryList.Draw(state, WiringTool.Box ?? DriveTool.Column.Box ?? FloorTool.Column.Box ?? MaterialsTool.Column.Box ?? ShoppingTool.Column.Box ?? NamedSizes.Column.Box ?? OrdersTool.Box ?? MakingPage.Box ?? PartsList.Box, bottom, actions, items);
        if (PartsList.TakeChange())
            Keep(SpaceBar.Current == Space.Make ? _lists with { Make = PartsList.Open } : _lists with { Parts = PartsList.Open }, actions);
        if (ViewControls.HintShown)
            HiddenChip.Hide();
        else
            HiddenChip.Draw(state, run, items);
        if (ToolRing.Draw(state.Display, Bottom(state.Display) + state.Safe.W, WiringTool.PointTools(actions) ?? SpaceTools.RingOf(tools, SpaceBar.Current), items) is { } taken)
            SpaceBar.Use(taken);
    }

    // The text of a command, in the language file.
    public static string? TextOf(string command) => SpaceTools.TextOf(command) ?? ViewControls.TextOf(command) ?? FileCommands.TextOf(command)
        ?? command switch { "start" => "bar.back", "undo" => "bar.undo", "redo" => "bar.redo", "3d-view" => "command.view-3d", "history" => "bar.history", _ => null };

    // Each command of the frame with the name that the person reads, then the tools that wait for something, the spaces, and the places of the answer card.
    private List<FieldCommand> FieldCommands(BarsState state, IReadOnlyList<SpaceTool> tools, ICollection<WindowAction> actions)
    {
        var list = new List<FieldCommand>();
        // The start of a circle with no sketch is the tool « Cercle ».
        foreach (var (name, run) in state.Commands.Where(command => command.Name != "Circle here"))
        {
            var key = _tools.KeyOf(name);
            // SpaceToolsTests holds that each command has a text.
            var text = TextOf(key);
            if (text is null)
                continue;
            // The page of a drawing belongs to « Fabriquer »: a tool of another space does not act over it.
            var tool = tools.FirstOrDefault(tool => tool.Key == key && tool.Run is not null);
            list.Add(new FieldCommand(name, Texts.Get(text), tool is null ? run : () => SpaceBar.Take(tool)));
        }

        list.AddRange(tools.Where(tool => tool.Run is null || tool.Key is "rectangle" or "circle").Where(tool => list.All(line => line.Name != tool.Name)).Select(tool => new FieldCommand(tool.Key, tool.Name, () => SpaceBar.Take(tool))));
        list.AddRange(Enum.GetValues<Space>().Select(space => new FieldCommand($"{space}", SpaceBar.Name(space), () => Enter(space, state.Display, SpaceBar.Current == space ? null : actions))));
        list.AddRange(Enum.GetValues<AnswerPlace>().Where(place => AnswerCard.Offered(place, state.Display)).Select(place => new FieldCommand($"Answer {place}", WindowTexts.Say("field.answer", Texts.Get(AnswerCard.TextOf(place))), () => AnswerCard.Choose(place, actions))));
        return list;
    }

    private bool ToolOpen => WiringTool.Open || DriveTool.Open is not null || FloorTool.Open || MaterialsTool.Open || ShoppingTool.Open || NamedSizes.Open || OrdersTool.Open;

    // B17.15: the numbers of the selected part, to give one a formula. Linked: at the number that a person tried to change.
    public void OpenSizes(bool linked)
    {
        CloseTools();
        NamedSizes.OpenPart(linked);
    }

    private void CloseTools()
    {
        WiringTool.Close();
        DriveTool.Close();
        FloorTool.Close();
        MaterialsTool.Close();
        ShoppingTool.Close();
        NamedSizes.Close();
        OrdersTool.Close();
    }

    // The command field of the frame, after the bars. A PC has it in each space but « Animer », where the field of « Ordres » takes its keys. A phone has it in the three spaces of screens.md 2.4, while
    // nothing else waits for an answer. True when the field gives the keys back.
    public bool DrawField(Vector2 display, Vector4 inset, float safe, bool waits, Func<string, IReadOnlyList<FieldCommand>> values, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var phone = CommandField.OnPhone(display);
        var asking = ProposalPanel.Asking;
        var hides = phone
            ? InField is null || waits || (!asking && (ProposalPanel.Open || PartsList.Open || ToolOpen || HistoryList.Open || FunctionTool.Shown || RemoveCard.Shown is not null || SpaceBar.Current is Space.Animate or Space.Make))
            : display.X < display.Y || Theme.Low(display) || SpaceBar.Current == Space.Animate;
        if (hides)
        {
            CommandField.Hide();
            FieldKeys.Give(OrdersTool.Writes);
            if (!OrdersTool.Asked)
                FieldKeys.Forget();
            return false;
        }

        var drop = CommandField.Draw(new FieldState(display, inset, safe + Bars(display), asking ? new(Texts.Get("field.reason"), Texts.Get("field.reason-short"), (4 * ProposalPanel.MostRejectText) + 1) : null, InField ?? [], values, text => !_sketching && ClearOrder.Reads(text)), actions, items);
        FieldKeys.Give(CommandField.Writes);
        return drop;
    }

    // Row B2.13: the proposal of the assistant. It takes the place of the answer of the part, which folds, and the words of the command field
    // go with a refusal.
    public void DrawProposal(ProposalFrame frame, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var (display, inset, small) = (frame.Display, frame.Inset, Theme.Small(frame.Display));
        var used = ProposalPanel.Draw(new(display, inset, frame.Free, CheckList.Rectangle is { } checks ? [.. frame.Windows, checks] : frame.Windows, display.Y - inset.W, frame.Bodies, frame.Unit, frame.Page,
            frame.Away || FileMessages.Waits || RemoveCard.Shown is not null, small && (frame.Sketching || FunctionTool.Shown), frame.Held, HiddenChip.Shown is not null, CommandField.Text, frame.Log, CommandField.Panel, ProposalView.Card, ProposalView.Mode), actions, items);
        if (ProposalPanel.Chosen is { } mode)
            ProposalView.Mode = mode;
        ProposalView.Open = ProposalPanel.Open && frame.Page is null;
        if (used)
            CommandField.Clear();
        if (ProposalPanel.Open)
            AnswerCard.Show(null, null);
        if (ProposalPanel.Cards.Count > 0 && frame.Page is null)
            ProposalView.DrawGoing(ProposalPanel.Rectangle is { } card ? [.. frame.Windows, card] : frame.Windows, items);
    }

    // A letter runs its tool in the space of that tool, and says what the tool waits for. C shows the parts, I shows one part alone, and Delete removes the part in the hand.
    private void Letter(InputKey key, IReadOnlyList<SpaceTool> tools, IReadOnlyDictionary<string, Action> run, BarsState state)
    {
        if (key == InputKey.C)
            PartsList.Open = !PartsList.Open;
        else if (key == InputKey.J && SpaceBar.Current == Space.Animate)
            PlayBar.Run();
        else if (key == InputKey.I && run.TryGetValue("focus", out var alone))
            alone();
        else if (key == InputKey.Delete && run.TryGetValue("remove", out var remove))
            remove();
        else if (!state.Page && tools.FirstOrDefault(tool => tool.Letter == key) is { } tool)
            SpaceBar.Take(tool);
        ToolRing.Close();
    }

    // Row B2.18: the steps open or fold. On a PC they are at the foot of the parts, so the parts open with them.
    private void Steps(Vector2 display)
    {
        if (Theme.Small(display))
        {
            HistoryList.Open = !HistoryList.Open;
            PartsList.Restore(false);
            return;
        }

        HistoryList.Open = !HistoryList.Open || !PartsList.Open;
        PartsList.Open |= HistoryList.Open;
    }

    private void Choose(WindowChoices choices, ICollection<WindowAction> actions)
    {
        RestoreChoices(choices);
        actions.Add(new KeepChoicesAction(choices));
    }

    // The height of the bars at the bottom.
    private float Bottom(Vector2 display) => Bars(display) + CommandField.Room;

    private float Bars(Vector2 display)
        => (SpaceBar.Current == Space.Animate ? PlayBar.Over(OrdersTool.Open) : 0f) + Spaces(display);

    private float Spaces(Vector2 display)
        => !Theme.Small(display) ? SpaceBar.WideTools : Theme.Low(display) && SpaceBar.Current != Space.Animate ? SpaceBar.SpacesHeight : SpaceBar.SpacesHeight + SpaceBar.ToolsHeight;

    // The change of space: « Vérifier » opens the list of the checks, and « Fabriquer » opens the parts. A second press on a space opens or
    // closes its list. With no actions, no press asked for the change. From is the space before a press.
    private void Enter(Space space, Vector2 display, ICollection<WindowAction>? actions, Space? from = null)
    {
        var before = from ?? SpaceBar.Current;
        SpaceBar.Go(space);
        if (space == before)
        {
            if (space == Space.Make)
                PartsList.Open = !PartsList.Open;
            if (space == Space.Check && actions is not null)
            {
                CheckList.Open = !CheckList.Open;
                Keep(_lists with { Checks = CheckList.Open }, actions);
            }

            return;
        }

        // A card belongs to the space where it opened: the press closes it.
        if (FunctionTool.Shown)
            actions?.Add(new CloseFunctionAction());
        if (space == Space.Make)
            PartsList.Restore(_lists.Make);
        else if (before == Space.Make || Theme.Small(display))
            PartsList.Restore(_lists.Parts && !Theme.Small(display));
        if (space == Space.Check)
            CheckList.Open = _lists.Checks;
    }

    private void Keep(OpenLists lists, ICollection<WindowAction> actions)
    {
        _lists = lists;
        actions.Add(new KeepListsAction(lists));
    }

    // Free is the part of the display that no control covers, or null for a display with no scene. The list goes under a panel that is in it.
    // Row B2.17: the axes X, Y, Z keep out of each size and each plate. An open sheet, list or answer of a phone takes their place.
    public void DrawAxes(Vector2 display, Vector4 inset, IEnumerable<Vector4> taken, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        if (Theme.Small(display) && (PartsList.Open || HistoryList.Open || PartFold.Open || AnswerCard.Rectangle is not null || NumberPad.Pad is not null
            || CommandField.Answer is not null || CommandField.Writes || ProposalPanel.Open || StartSheet.Shown || CameraAndLight.Open || ColourCard.Open))
            FrameAxes.Hide();
        else
            FrameAxes.Draw(new(inset.X, inset.Y, display.X - inset.Z, display.Y - inset.W), [.. taken, .. HiddenChip.Box is { } chip ? [chip] : Array.Empty<Vector4>()], actions, items);
    }

    public void DrawFits(bool scene, Vector4? free, IReadOnlyList<Vector4> panels, Vector2 display, Vector4 inset, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var bottom = display.Y - inset.W - 8f;
        CatchTool.Draw(scene, free ?? new(inset.X, inset.Y, display.X - inset.Z, display.Y - inset.W), AnswerCard.Rectangle, least, Texts, actions, items);
        CameraAndLight.Draw(scene, free ?? new(inset.X, inset.Y, display.X - inset.Z, display.Y - inset.W), least, Texts, actions, items);
        ColourCard.Draw(scene, free ?? new(inset.X, inset.Y, display.X - inset.Z, display.Y - inset.W), least, Texts, actions, items);
        StrengthTool.Draw(scene, AnswerCard.Font, free ?? new(inset.X, inset.Y, display.X - inset.Z, display.Y - inset.W), AnswerCard.Rectangle, least, Texts, actions, items);
        if (free is { } room)
        {
            foreach (var panel in panels.Where(panel => panel.X < room.Z && panel.Z > room.X).OrderBy(panel => panel.Y).Where(panel => panel.Y < room.Y + CheckList.LeastHeight && panel.W > room.Y))
                room.Y = panel.W + 8f;
            free = room.Y + CheckList.LeastHeight < bottom ? room : null;
        }

        CheckList.Draw(scene && SpaceBar.Current == Space.Check && !FloorTool.Open ? free : null, bottom, least, actions, items);
        if (CheckList.TakeChange())
            Keep(_lists with { Checks = CheckList.Open }, actions);
        FunctionTool.Draw(scene, display, inset, least, actions, items);
    }
}
