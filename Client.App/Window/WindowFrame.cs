using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0802 item 2 (row P0.289, TASK-1604): the frame of the new window holds each piece. A piece never uses another piece.
internal sealed class WindowFrame(WindowTexts texts)
{
    private readonly SpaceTools _tools = new(texts);

    // Row B2.7 (TASK-0672): the lists that the person left open, the presses on the spaces that the frame knows, and what the last frame was.
    private OpenLists _lists = new(false, true, true);
    private int _presses;
    private bool _idle, _sketching;

    // The texts of the language of the person.
    public WindowTexts Texts { get; } = texts;

    public AssemblyMarks AssemblyMarks { get; } = new();

    public BendingTool BendingTool { get; } = new();

    // ADR-0601 (row B2.3, TASK-1202).
    public AnswerCard AnswerCard { get; } = new(texts);

    // Row P0.502 (TASK-0665).
    public KeptWork KeptWork { get; } = new(texts);

    public SaveNotice SaveNotice { get; } = new(texts);

    // Annex 4, "Window" (row B1.6, TASK-0669): the function of a gap, and the counts of the check of the gaps.
    public FunctionTool FunctionTool { get; } = new();

    public CheckList CheckList { get; } = new(texts);

    // Row B2.7 (TASK-0672): the five spaces and their bar, the bar at the top, the parts, and the controls of the view.
    public SpaceBar SpaceBar { get; } = new(texts);

    public TopBar TopBar { get; } = new(texts);

    public PartsList PartsList { get; } = new(texts);

    public ViewControls ViewControls { get; } = new(texts);

    // The fonts of the pieces go after the fonts of the old window, so an old place keeps its font.
    public static void LoadFonts(ImGuiIOPtr io, (nint Pointer, int Length) data, ImFontConfigPtr font, AnswerCard card)
    {
        card.LoadFont(io, data, font);
        io.Fonts.AddFontFromMemoryTTF(data.Pointer, data.Length, Theme.BarSize, font);
        io.Fonts.AddFontFromMemoryTTF(data.Pointer, data.Length, Theme.LabelSize, font);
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
        var bottom = !small ? SpaceBar.WideTools : Theme.Low(display) ? SpaceBar.SpacesHeight : SpaceBar.SpacesHeight + SpaceBar.ToolsHeight;
        return safe + new Vector4(!small && PartsList.Open ? PartsList.Room : 0f, small ? TopBar.SmallRoom : TopBar.WideRoom, 0f, bottom);
    }

    // A phone has no room for the bars over an open number pad, and a short phone or a phone on its side has none beside a waiting proposal. The bars wait then, and
    // they come back after the answer.
    public static bool Waits(Vector2 display, bool pad, bool proposal)
        => Theme.Small(display) && (pad || (proposal && (Theme.Low(display) || (display.X < display.Y && display.Y < 696f))));

    // True for a point that belongs to the bars. An open menu takes each point, so a press beside it closes it and reaches no part.
    public bool Covers(double x, double y) => SpaceBar.Covers(x, y) || TopBar.Covers(x, y) || ViewControls.Covers(x, y) || PartsList.Covers(x, y);

    // Escape, and Back of a phone: first an open menu closes, then the old window closes its front thing, and last the person comes back to
    // « Dessiner ». True when the menu keeps the keys of the frame.
    public bool TakeEscape(IEnumerable<Client.Core.Input.InputSample> samples, Vector2 display)
    {
        var sheet = Theme.Small(display) && PartsList.Open;
        var list = SpaceBar.MenuOpen || TopBar.MenuOpen || ViewControls.MenuOpen;
        var menu = list || sheet;
        if (!samples.Any(sample => sample is Client.Core.Input.KeySample { Down: true, Key: Client.Core.Input.InputKey.Escape }))
            return menu;
        if (menu)
        {
            SpaceBar.Close();
            TopBar.Close();
            ViewControls.Close();
            // One press closes one thing: the parts stay under a menu.
            if (sheet && !list)
                PartsList.Restore(false);
            return true;
        }

        if (_idle && !FunctionTool.Shown && SpaceBar.Current != Space.Draw)
            Enter(Space.Draw, display, null);
        return false;
    }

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
            return;
        }

        var state = shown with { Refused = CheckList.Refused, NotVerified = CheckList.NotVerified };
        // A sketch that opens has its tools in « Dessiner ».
        if (state.Sketching && !_sketching && SpaceBar.Current != Space.Draw)
            Enter(Space.Draw, state.Display, null);
        _sketching = state.Sketching;

        var run = state.Commands.GroupBy(command => _tools.KeyOf(command.Name)).ToDictionary(group => group.Key, group => group.First().Run);
        var on = state.On.Select(_tools.KeyOf).ToHashSet();
        var tools = _tools.Of(state.Commands, [.. on], state.Sketching, [.. state.Bodies.Where(body => body.Visible && body.Id != state.Selection).Select(body => body.Label)], state.Bodies.Count > 0);
        var before = SpaceBar.Current;
        // The page of a drawing belongs to « Fabriquer »: over it, no other tool acts.
        SpaceBar.Draw(state.Display, state.Safe, tools, !state.Page || SpaceBar.Current == Space.Make, items);
        if (SpaceBar.Presses != _presses)
        {
            _presses = SpaceBar.Presses;
            Enter(SpaceBar.Current, state.Display, actions, before);
        }

        var parts = TopBar.Draw(state, run, SpaceBar.Left, ViewControls.Right(state.Display), PartsList.Open, items);
        parts |= ViewControls.Draw(state, run, on, PartsList.Open, items);
        if (parts)
            PartsList.Open = !PartsList.Open;
        PartsList.Draw(state, !Theme.Small(state.Display) ? SpaceBar.WideTools : Theme.Low(state.Display) ? SpaceBar.SpacesHeight : SpaceBar.SpacesHeight + SpaceBar.ToolsHeight, actions, items);
        if (PartsList.TakeChange())
            Keep(SpaceBar.Current == Space.Make ? _lists with { Make = PartsList.Open } : _lists with { Parts = PartsList.Open }, actions);
    }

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
    public void DrawFits(bool scene, Vector4? free, IReadOnlyList<Vector4> panels, Vector2 display, Vector4 inset, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var bottom = display.Y - inset.W - 8f;
        if (free is { } room)
        {
            foreach (var panel in panels.Where(panel => panel.X < room.Z && panel.Z > room.X).OrderBy(panel => panel.Y).Where(panel => panel.Y < room.Y + CheckList.LeastHeight && panel.W > room.Y))
                room.Y = panel.W + 8f;
            free = room.Y + CheckList.LeastHeight < bottom ? room : null;
        }

        CheckList.Draw(scene && SpaceBar.Current == Space.Check ? free : null, bottom, least, actions, items);
        if (CheckList.TakeChange())
            Keep(_lists with { Checks = CheckList.Open }, actions);
        FunctionTool.Draw(scene, display, inset, least, actions, items);
    }
}
