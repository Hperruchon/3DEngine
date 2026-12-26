using System.Numerics;
using Design.Contracts.Drawing;
using Design.Core.Drawing;
using Design.Core.Export;
using Design.Core.Queries;
using ImGuiNET;
using Client.Core.Input;
using Client.Core.Models;

namespace Client.App.Ui;

// Row B2.14 (TASK-0682): the page « Plan coté ». It takes the place of the 3D view, with its name and one arrow back at the top left. It shows
// the paper of a sheet: its views, its values, its title block, the files of the sheet, and the proposal of the assistant on it. It also holds
// the pad of the paper and of the scale. ADR-0167, ADR-0168, ADR-0170, ADR-0171 and ADR-0177 give the rules, and they do not change.
internal sealed class DrawingPage(WindowTexts texts)
{
    // The room of the page: the free part of the picture under the other windows. Least is the least height of a control.
    internal readonly record struct PageFrame(Vector2 Display, Vector4 Inset, Vector4 Room, float Least);

    // The commands of the sheets, as the tools and the command field name them.
    public const string StandardViewsLabel = "Standard views", AddViewToSheetLabel = "Add view to sheet", ScaleSheetLabel = "Scale the sheet views";

    // The items of the page and of its pad, for the rectangles. The person reads the texts of the language files.
    public const string PageCloseLabel = "3D", KeepAlignedLabel = "Keep aligned", GoToLabel = "Go to", ScaleViewLabel = "Scale", RemoveViewLabel = "Remove";
    public const string HiddenLinesLabel = "Hidden lines", CentreLinesLabel = "Centre lines", PlaceCancelLabel = "Cancel", ExportSheetLabel = "Export";
    public const string SectionLabel = "Section", SectionCancelLabel = "Cancel section";
    public const string SheetPadName = "Sheet", SheetPadAdd = "Add", SheetPadApply = "Apply", SheetPadCancel = "Cancel";
    public const string SheetPadLandscape = "Landscape", SheetPadPortrait = "Portrait", SheetPadRatio = "Ratio";

    // The looks of a section, in their order. The word in small letters is the word of the command.
    public static readonly IReadOnlyList<string> SectionLooks = ["Up", "Down", "Left", "Right"];

    private const float PadWidth = 520f;

    private IDictionary<string, Vector4> _items = new Dictionary<string, Vector4>();
    private ICollection<WindowAction> _actions = [];
    private IReadOnlyList<SheetRecord> _liveSheets = [];

    // True while the row of the formats shows under the header of the page.
    private bool _exportOpen;

    // The window sets it: one pad at a time, so the pad of a sheet closes the numeric pad.
    public Action CloseOther { get; set; } = () => { };

    public static string PageItem(string label) => $"Page:{label}";

    public static string SectionLookItem(string look) => PageItem($"Look {look}");

    public static string SheetPadItem(string label) => $"{SheetPadName} {label}";

    public static string ExportLabel(SheetFormat format) => $"Export {SheetExports.Label(format)}";

    internal bool ExportOpen => _exportOpen;

    // The first live sheet, which "Add to sheet" and the scale of all the views take.
    public SheetRecord? First => _liveSheets.FirstOrDefault();

    // True when there is a sheet to show, also the new sheet of a waiting proposal.
    public bool HasSheet => First is not null || _sheetProposal is not null;

    // The live sheets, which the host gives before each frame.
    public void ShowSheets(IReadOnlyList<SheetRecord> sheets)
    {
        ArgumentNullException.ThrowIfNull(sheets);
        _liveSheets = sheets;
        // ADR-0177 item 3: the new sheet of the waiting proposal stays the chosen sheet, so after the accept the page stays on it.
        if (_pageSheetId is { } chosen && sheets.All(sheet => sheet.Id != chosen) && _sheetProposal?.SheetId != chosen)
            _pageSheetId = null;
    }

    // ADR-0176 item 2: true when a live sheet has a whole view with this frame, so a value can go on it.
    public bool HasView(IReadOnlyList<double> frame) => _liveSheets.Any(sheet => sheet.Views.Any(shown => shown.Section is null && shown.Direction.SequenceEqual(frame)));

    // ADR-0168 item 1: true while the page shows; the sheet that it shows; and the read that the host gives before each frame.
    private Guid? _pageSheetId;
    private SheetInfo? _pageRead;
    private bool _pagePending;

    // Finding V206 of the codebase review of 2026-11-18 (b) (TASK-0416): the place and the two flags of each view as the page
    // sent them last. They stay until a read comes that is not pending after the send: the host gives a pending read while a
    // command waits or runs and until the read of its version ends. The page shows each view with them, so a second change
    // before the read starts from the first one. Until TASK-0416 each change started from the read, so a second switch sent
    // the first flag back, and a view went back to its old place until the read came.
    private readonly Dictionary<Guid, (double X, double Y, bool Hidden, bool Centre)> _pageSent = [];
    private bool _pageSentSeen;
    private SheetInfo? _pageShown;

    // ADR-0177 items 2 and 3 (phase R30f, TASK-0422): the sheet items of the waiting proposal as the host read them, or null; and
    // the proposal whose sheet the page took last.
    private SheetProposal? _sheetProposal;
    private Guid? _sheetProposalSeen;

    // ADR-0177 item 3: the boxes of the proposed views and the places of the proposed values on the screen in the last frame, for
    // a test: the rectangle (left, top, right, bottom) of each box, and the pixel of the middle of the base line of each value.
    internal IReadOnlyList<(Guid View, Vector4 Rectangle)> ProposedBoxes { get; private set; } = [];

    internal IReadOnlyList<(Guid Dimension, string Text, Vector2 At)> ProposedTexts { get; private set; } = [];

    // ADR-0177 item 3: a new proposal with sheet items takes the page to its sheet once; the person can choose another sheet
    // after it. The selection, the place of a tap, a section and the row of the formats end with it.
    public void ShowSheetProposal(SheetProposal? proposal)
    {
        _sheetProposal = proposal;
        if (proposal is not null && proposal.Proposal != _sheetProposalSeen)
        {
            (_pageSheetId, _pageView, _pagePlace, _pageSection, _exportOpen, _pageShown) = (proposal.SheetId, null, null, null, false, null);
            _sheetProposalSeen = proposal.Proposal;
        }
    }

    // ADR-0177 item 5: true while the page shows the sheet of the proposal of the card.
    internal bool ProposalOnPage(ProposalCard card)
        => PageOpen && _sheetProposal is { } proposal && proposal.Proposal == card.Id && PageSheetId == proposal.SheetId;

    // ADR-0177 item 4: true while the page shows the new sheet of a proposal, which is not in the Document. The host then reads no
    // GetSheet, and the page takes no tap on the paper.
    internal bool PageProposedNew => _sheetProposal?.NewSheet is { } proposed && PageSheetId == proposed.SheetId;

    // The read of the page with the values that the page sent last. ADR-0177 item 4: the paper of the new sheet of a proposal.
    private SheetInfo? ShownPage => PageProposedNew ? _sheetProposal!.NewSheet : _pageShown ??= _pageRead is { } read && _pageSent.Count > 0
        ? read with { Views = [.. read.Views.Select(view => _pageSent.TryGetValue(view.ViewId, out var sent) ? SheetPage.Sent(view, sent.X, sent.Y, sent.Hidden, sent.Centre) : view)] }
        : _pageRead;

    private void PageSend(SheetViewInfo view, double x, double y, bool hidden, bool centre)
    {
        _pageSent[view.ViewId] = (x, y, hidden, centre);
        (_pageSentSeen, _pageShown) = (false, null);
    }

    // Finding V207 (TASK-0416): the top of the rows of the header that change, the actions of a view, the views to place, a
    // section and the formats, in the last frame; null before the first read.
    private float? _pageStateTop;

    // ADR-0168 items 2, 3 and 5: the selected view, the place of a tap on the free paper, "Keep aligned", and a drag.
    private Guid? _pageView;
    private (double X, double Y)? _pagePlace;
    private bool _keepAligned = true;
    private (Guid View, Vector2 From, bool Moving)? _pageDrag;

    // ADR-0168 item 3 (finding V202 of the codebase review of 2026-11-18 (b), TASK-0415): true from a read without the dragged
    // view to the release, which then gives nothing.
    private bool _pageDragLost;
    private bool _pointerShift;

    // ADR-0171 items 2 to 4: the open section: its view, its look in the word of the command, and the place of its cut across its
    // line on the paper, or null before the tap on the view.
    private (Guid View, string Look, double? Cut)? _pageSection;

    public bool PageOpen { get; private set; }

    // The sheet that the page shows: the sheet that the person chose, or the first live sheet.
    public Guid? PageSheetId => _pageSheetId ?? First?.Id;

    internal Guid? PageView => _pageView;

    internal (double X, double Y)? PagePlace => _pagePlace;

    internal (Guid View, string Look, double? Cut)? PageSection => _pageSection;

    // True while a drag moves a view, for a test.
    internal bool PageDragging => _pageDrag is { Moving: true };

    // The paper of the last frame on the screen, for a test.
    internal SheetPage.Paper? PagePaper { get; private set; }

    // The rectangle of the page in the last frame, which holds the pointer.
    private Vector4? _pageRectangle;

    public void ShowPage(SheetInfo? sheet, bool pending)
    {
        (_pageRead, _pagePending, _pageShown) = (sheet, pending, null);
        // Finding V206: a pending read after the last send, then a read that is not pending, ends the values that the page sent.
        if (pending)
            _pageSentSeen = true;
        else if (_pageSentSeen)
        {
            _pageSent.Clear();
            _pageSentSeen = false;
        }
    }

    public void OpenPage() => PageOpen = true;

    public void ClosePage()
    {
        (PageOpen, _pageView, _pagePlace, _pageDrag, _pageDragLost, _exportOpen, _pageSection) = (false, null, null, null, false, false, null);
        _pageSent.Clear();
        (_pageSentSeen, _pageShown) = (false, null);
    }

    // The start takes the place of the document, so the page and its pad close.
    public void Leave()
    {
        ClosePage();
        ClosePad();
        (PagePaper, _pageRectangle) = (null, null);
    }

    // Escape closes one thing: the files, a section, the place of a tap, the selection, then the page. A pad that held the keys at the start of
    // the frame keeps them.
    public void TakeKeys(IReadOnlyList<InputSample> samples, bool padHolds)
    {
        foreach (var pointer in samples.OfType<PointerSample>())
            _pointerShift = (pointer.Modifiers & KeyModifiers.Shift) != 0;
        if (!PageOpen || padHolds || !samples.Any(sample => sample is KeySample { Down: true, Key: InputKey.Escape }))
            return;
        if (_exportOpen)
            _exportOpen = false;
        else if (_pageSection is not null)
            _pageSection = null;
        else if (_pagePlace is not null)
            _pagePlace = null;
        else if (_pageView is not null)
            _pageView = null;
        else
            ClosePage();
    }

    // True for a point that the page holds, so a tap on it does not reach the parts.
    public bool Covers(double x, double y) => PageOpen && _pageRectangle is { } page && Theme.Within(page, x, y);

    // The page, first in the frame, under each other window.
    public void Draw(PageFrame frame, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        (_items, _actions) = (items, actions);
        (PagePaper, _pageRectangle) = (null, null);
        if (!PageOpen)
            return;
        (ProposedBoxes, ProposedTexts) = ([], []);
        if (PageSheetId is null)
        {
            ClosePage();
            return;
        }

        var room = frame.Room;
        _pageRectangle = room;
        ImGui.SetNextWindowPos(new Vector2(room.X, room.Y), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(room.Z - room.X, room.W - room.Y), ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(8f, 8f));
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar
            | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoBackground;
        if (ImGui.Begin("##SheetPage", flags))
        {
            // The ground under the page, so no part shows through it.
            ImGui.GetBackgroundDrawList().AddRectFilled(Vector2.Zero, frame.Display, Theme.Plate(1f));
            // Finding V204: a read without the view of the open section or of the selection ends them.
            if (ShownPage is { } current && current.SheetId == PageSheetId)
            {
                if (_pageSection is { } open && current.Views.All(view => view.ViewId != open.View))
                    _pageSection = null;
                if (_pageView is { } selected && current.Views.All(view => view.ViewId != selected))
                    _pageView = null;
            }

            var width = ImGui.GetContentRegionAvail().X;
            _pageStateTop = null;
            ImGui.PushFont(Theme.BarFont);
            Header(frame.Least);
            // Finding V207: the paper starts under room for the highest of the rows that change, so it keeps its place at a tap.
            var row = frame.Least + ImGui.GetStyle().ItemSpacing.Y;
            var top = ImGui.GetCursorScreenPos().Y;
            if (_pageStateTop is { } stateTop)
                top = Math.Max(top, stateTop + (StateRows(width) * row));
            if (ShownPage is not { } sheet || sheet.SheetId != PageSheetId)
                ImGui.TextUnformatted(texts.Get("sheet.reading"));
            ImGui.PopFont();
            if (ShownPage is { } shown && shown.SheetId == PageSheetId)
                PagePaperDraw(shown, new Vector4(room.X, top, room.Z, room.W));
        }

        ImGui.End();
        ImGui.PopStyleVar();
    }

    private void Item(string item)
    {
        var (from, to) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        _items[item] = new Vector4(from.X, from.Y, to.X, to.Y);
    }

    // A button of a row: after the last one when it fits, else on a new line.
    private bool Button(string item, string text, float least, bool on = false, bool first = false, uint? colour = null)
    {
        if (!first)
            Theme.SameLineIfFits(Theme.ButtonWidth(text));
        if (on)
            ImGui.PushStyleColor(ImGuiCol.Button, ImGui.ColorConvertU32ToFloat4(Theme.Accent) with { W = 0.3f });
        if (colour is { } ink)
            ImGui.PushStyleColor(ImGuiCol.Text, ink);
        var pressed = ImGui.Button($"{text}##{item}", new Vector2(0f, least));
        ImGui.PopStyleColor((on ? 1 : 0) + (colour is null ? 0 : 1));
        Item(item);
        return pressed;
    }

    private bool Check(string item, string text, float least, ref bool value)
    {
        Theme.SameLineIfFits(Theme.CheckboxWidth(text));
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(ImGui.GetStyle().FramePadding.X, Math.Max((least - ImGui.GetTextLineHeight()) / 2f, 0f)));
        var changed = ImGui.Checkbox($"{text}##{item}", ref value);
        ImGui.PopStyleVar();
        Item(item);
        return changed;
    }

    // A line with an icon, on the row of the last control when it fits.
    private bool IconButton(string item, string icon, string text, float least, bool on = false, bool first = false)
    {
        var width = 60f + (on ? 28f : 0f) + ImGui.CalcTextSize(text).X;
        if (!first)
            Theme.SameLineIfFits(width);
        return Theme.Line(item, icon, text, ImGui.GetCursorScreenPos(), new Vector2(width, least), Theme.BarText, on, _items);
    }

    private string ViewName(FlatView view) => texts.Get(view switch
    {
        FlatView.Front => "view.front",
        FlatView.Back => "view.behind",
        FlatView.Top => "view.top",
        FlatView.Bottom => "view.bottom",
        FlatView.Left => "view.left",
        _ => "view.right",
    });

    private string LookName(string look) => texts.Get(look switch { "Up" => "sheet.look-up", "Down" => "sheet.look-down", "Left" => "sheet.look-left", _ => "sheet.look-right" });

    // The rows over the paper: the arrow back with the name of the page, the alignment, the sheets and the files. Then one row of what the
    // person does: the formats, a section, the actions of the selected view, or the views to place.
    private void Header(float least)
    {
        if (IconButton(PageItem(PageCloseLabel), "back", texts.Get("tool.sheet-page"), least, first: true))
            ClosePage();
        // With several sheets, a button of each one chooses the sheet. The new sheet of a waiting proposal has an amber button.
        var choices = _liveSheets.Select(live => (live.Id, live.Name, Proposed: false)).ToList();
        if (_sheetProposal?.NewSheet is { } proposedSheet)
            choices.Add((proposedSheet.SheetId, proposedSheet.Name, true));
        if (choices.Count > 1)
        {
            foreach (var (choice, name, proposed) in choices)
            {
                // Finding V204: another sheet also ends the section and the row of the formats.
                if (Button(PageItem($"Sheet {choice:N}"), name, least, choice == PageSheetId, colour: proposed ? Theme.Amber : null))
                    (_pageSheetId, _pageView, _pagePlace, _pageSection, _exportOpen) = (choice, null, null, null, false);
            }
        }
        else if (ShownPage is { } named)
        {
            Theme.SameLineIfFits(ImGui.CalcTextSize(named.Name).X);
            var middle = ImGui.GetCursorPosY();
            ImGui.SetCursorPosY(middle + ((least - ImGui.GetTextLineHeight()) / 2f));
            ImGui.TextUnformatted(named.Name);
            ImGui.SetCursorPosY(middle);
            // The next control starts at the top of the row again.
            ImGui.SameLine();
            ImGui.SetCursorPosY(middle);
            ImGui.Dummy(new Vector2(1f, least));
        }

        Check(PageItem(KeepAlignedLabel), texts.Get("sheet.keep-aligned"), least, ref _keepAligned);
        // Finding V207: the mark of a pending read keeps its room, so the rows do not change with it.
        Theme.SameLineIfFits(ImGui.CalcTextSize("…").X);
        if (_pagePending)
            ImGui.TextUnformatted("…");
        else
            ImGui.Dummy(ImGui.CalcTextSize("…"));

        // The new sheet of a proposal has no file, no view to select and no place to tap.
        if (ShownPage is not { } sheet || PageProposedNew)
            return;

        // Finding V205: the files also end a section, so only one of the two is open.
        if (IconButton(PageItem(ExportSheetLabel), "export", texts.Get("sheet.files"), least, _exportOpen))
            (_exportOpen, _pageView, _pagePlace, _pageSection) = (!_exportOpen, null, null, null);
        _pageStateTop = ImGui.GetCursorScreenPos().Y;
        if (_exportOpen)
        {
            foreach (var format in SheetExports.Formats)
            {
                if (Button(PageItem(ExportLabel(format)), texts.Get(ExportText(format)), least, first: format == SheetExports.Formats[0]))
                {
                    _actions.Add(new SheetExportAction(sheet.SheetId, format));
                    _exportOpen = false;
                }
            }
        }
        else if (_pageSection is { } section && sheet.Views.Any(view => view.ViewId == section.View))
        {
            ImGui.TextUnformatted(texts.Get(section.Cut is null ? "sheet.tap-cut" : "sheet.tap-place"));
            foreach (var look in SectionLooks)
            {
                if (Button(SectionLookItem(look), LookName(look), least, look.ToLowerInvariant() == section.Look, look == SectionLooks[0]))
                    _pageSection = section with { Look = look.ToLowerInvariant(), Cut = null };
            }

            if (Button(PageItem(SectionCancelLabel), texts.Get("pad.cancel"), least))
                _pageSection = null;
        }
        else if (_pageView is { } id && sheet.Views.FirstOrDefault(view => view.ViewId == id) is { } selected)
        {
            ViewActions(sheet, selected, least);
        }
        else if (_pagePlace is { } place)
        {
            ImGui.TextUnformatted(texts.Get("sheet.place-here"));
            foreach (var view in Enum.GetValues<FlatView>())
            {
                if (Button(PageItem($"Place {view}"), ViewName(view), least, first: view == FlatView.Front))
                {
                    _actions.Add(new SheetAddAtAction(sheet.SheetId, view, place.X, place.Y));
                    _pagePlace = null;
                }
            }

            if (Button(PageItem(PlaceCancelLabel), texts.Get("pad.cancel"), least))
                _pagePlace = null;
        }
    }

    private void ViewActions(SheetInfo sheet, SheetViewInfo selected, float least)
    {
        // Finding V208: « Couper » and « Voir en 3D » are for a view whose frame is a flat view.
        var flat = SheetPage.FlatOf(selected.Direction);
        if (flat is { } goTo && Button(PageItem(GoToLabel), texts.Get("sheet.go-to"), least, first: true))
        {
            _actions.Add(new FlatViewAction(goTo));
            _actions.Add(new FrameAction());
            ClosePage();
        }

        if (Button(PageItem(ScaleViewLabel), texts.Get("sheet.scale"), least, first: flat is null))
            OpenScalePad(sheet.SheetId, selected.ViewId, (selected.ScaleNumerator, selected.ScaleDenominator));
        if (Button(PageItem(RemoveViewLabel), texts.Get("sheet.remove"), least))
        {
            _actions.Add(new SheetRemoveAction(sheet.SheetId, selected.ViewId));
            _pageView = null;
        }

        if (flat is not null && Button(PageItem(SectionLabel), texts.Get("view.section"), least))
            (_pageSection, _exportOpen) = ((selected.ViewId, "up", null), false);
        // Finding V206: the switches start from the values that the page sent last, and each change is kept.
        var (hidden, centre) = (selected.HiddenLines, selected.CentreLines);
        var changed = Check(PageItem(HiddenLinesLabel), texts.Get("sheet.hidden-lines"), least, ref hidden);
        changed |= Check(PageItem(CentreLinesLabel), texts.Get("sheet.centre-lines"), least, ref centre);
        if (!changed)
            return;
        _actions.Add(new SheetLinesAction(sheet.SheetId, selected.ViewId, hidden, centre));
        PageSend(selected, selected.X, selected.Y, hidden, centre);
    }

    private static string ExportText(SheetFormat format) => format switch { SheetFormat.Pdf => "sheet.filter-pdf", SheetFormat.Dxf => "sheet.filter-dxf", _ => "sheet.filter-svg" };

    // Finding V207: the count of the rows that the highest of the rows that change needs at the width. Each control goes on the line of the one
    // before it when it fits, as Theme.SameLineIfFits puts it. A hint has its own row.
    private int StateRows(float width)
    {
        float Wide(string key) => Theme.ButtonWidth(texts.Get(key));
        (int Hint, IEnumerable<float> Controls)[] states =
        [
            (0, SheetExports.Formats.Select(format => Wide(ExportText(format)))),
            (1, [.. SectionLooks.Select(look => Theme.ButtonWidth(LookName(look))), Wide("pad.cancel")]),
            (0, [Wide("sheet.go-to"), Wide("sheet.scale"), Wide("sheet.remove"), Wide("view.section"), Theme.CheckboxWidth(texts.Get("sheet.hidden-lines")), Theme.CheckboxWidth(texts.Get("sheet.centre-lines"))]),
            (1, [.. Enum.GetValues<FlatView>().Select(view => Theme.ButtonWidth(ViewName(view))), Wide("pad.cancel")]),
        ];
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var most = 0;
        foreach (var (hint, controls) in states)
        {
            var (rows, used) = (hint, float.MaxValue);
            foreach (var control in controls)
                (rows, used) = width - (used + gap) < control ? (rows + 1, control) : (rows, used + gap + control);
            most = Math.Max(most, rows);
        }

        return most;
    }

    // ADR-0168 items 1 to 5: the paper and its drawing, and the tap and the drag on it.
    private void PagePaperDraw(SheetInfo sheet, Vector4 room)
    {
        var paper = SheetPage.Fit(sheet.Width, sheet.Height, room);
        PagePaper = paper;
        var list = ImGui.GetWindowDrawList();
        var rect = paper.Rectangle;
        list.AddRectFilled(new Vector2(rect.X, rect.Y), new Vector2(rect.Z, rect.W), Theme.Paper);

        // The tap and the drag: one invisible button over the paper.
        ImGui.SetCursorScreenPos(new Vector2(rect.X, rect.Y));
        ImGui.InvisibleButton("##Paper", new Vector2(Math.Max(1f, rect.Z - rect.X), Math.Max(1f, rect.W - rect.Y)));
        Item(PageItem("Paper"));
        var mouse = ImGui.GetIO().MousePos;
        // ADR-0177 item 4 (TASK-0422): the paper of the new sheet of a proposal takes no tap and no drag.
        var taps = !PageProposedNew;
        // ADR-0168 item 3 (finding V202, TASK-0415): a read without the dragged view ends the drag.
        if (_pageDrag is { } lost && sheet.Views.All(view => view.ViewId != lost.View))
            (_pageDrag, _pageDragLost) = (null, true);
        // ADR-0171 item 4 (TASK-0413): no drag while a section is open.
        // Finding V215 of the codebase review of 2026-11-20 (TASK-0426): a new press starts with no mark of a lost drag, so its
        // release acts. A frame with no paper ("Reading the sheet") ends the active item of a drag with no release, and a later
        // read without the dragged view then marked the drag as lost; until TASK-0426 the mark stayed until a release on the
        // paper, so the release of the next tap gave nothing.
        if (ImGui.IsItemActivated() && taps)
            (_pageDrag, _pageDragLost) = (_pageSection is null && SheetPage.Hit(sheet, paper.Millimetres(mouse)) is { } hit ? (hit, mouse, false) : null, false);
        (double X, double Y, bool Aligned)? moving = null;
        if (_pageDrag is { } drag && ImGui.IsItemActive())
        {
            var delta = mouse - drag.From;
            if (drag.Moving || delta.Length() > 4f)
            {
                _pageDrag = drag with { Moving = true };
                moving = SheetPage.Drag(sheet, drag.View, delta.X / paper.Scale, -delta.Y / paper.Scale, _keepAligned, _pointerShift);
            }
        }

        if (ImGui.IsItemDeactivated() && _pageSection is { } open && sheet.Views.FirstOrDefault(view => view.ViewId == open.View) is { } cutView)
        {
            // ADR-0171 items 3 and 4: a tap on the view sets the cut; with a cut, a tap on the free paper places the section.
            var at = paper.Millimetres(mouse);
            var under = SheetPage.Hit(sheet, at);
            if (open.Cut is null && under == open.View)
                _pageSection = open with { Cut = SheetPage.CutPlace(cutView, open.Look, at) };
            else if (open.Cut is { } cut && under is null && at.X >= 0 && at.X <= sheet.Width && at.Y >= 0 && at.Y <= sheet.Height)
            {
                var vertical = open.Look is "left" or "right";
                var point = SheetPage.DesignPoint(cutView, vertical ? (cut, cutView.Y) : (cutView.X, cut));
                _actions.Add(new SheetSectionAction(sheet.SheetId, open.View, open.Look, point.X, point.Y, point.Z, at.X, at.Y));
                (_pageSection, _pageView) = (null, null);
            }

            (_pageDrag, _pageDragLost) = (null, false);
        }
        else if (ImGui.IsItemDeactivated() && taps)
        {
            var at = paper.Millimetres(mouse);
            if (_pageDragLost)
            {
                // The release of a drag that a read ended gives nothing.
            }
            else if (_pageDrag is { Moving: true } done
                && SheetPage.Drag(sheet, done.View, (mouse - done.From).X / paper.Scale, -(mouse - done.From).Y / paper.Scale, _keepAligned, _pointerShift) is var (x, y, aligned)
                && sheet.Views.FirstOrDefault(view => view.ViewId == done.View) is { } dragged
                && (x != dragged.X || y != dragged.Y))
            {
                // Finding E225 (TASK-0416): a drag that ends at the place of the view sends no move. Finding V206: the page keeps
                // the new place of the view and of each view that the move aligns, until the read comes.
                _actions.Add(new SheetMoveAction(sheet.SheetId, done.View, x, y, aligned));
                foreach (var view in sheet.Views.Where(view => aligned && OnLineOf(sheet, done.View, view)).ToList())
                    PageSend(view, view.X + (x - dragged.X), view.Y + (y - dragged.Y), view.HiddenLines, view.CentreLines);
                PageSend(dragged, x, y, dragged.HiddenLines, dragged.CentreLines);
                _pageView = done.View;
            }
            else if (SheetPage.Hit(sheet, at) is { } view)
                (_pageView, _pagePlace, _exportOpen) = (_pageView == view ? null : view, null, false);
            else if (at.X >= 0 && at.X <= sheet.Width && at.Y >= 0 && at.Y <= sheet.Height)
                (_pageView, _pagePlace, _exportOpen) = (null, at, false);
            (_pageDrag, _pageDragLost) = (null, false);
        }

        // ADR-0168 item 1: the frame and the title block, as the files draw them. Since TASK-0428 (R30i): the lines and the texts
        // of TitleBlock.Layout: a thick line of 2 pixels, a thin line of 1 pixel, a centre line of 1 pixel in long dashes, and each
        // text at the size of the font of its capital letters.
        var block = TitleBlock.Layout(sheet);
        foreach (var line in block.Lines)
        {
            var points = SheetPage.Path(line).Select(p => paper.Pixel(p.U, p.V)).ToList();
            if (points.Count < 2)
                continue;
            var stroke = SvgExport.Stroke(line);
            if (stroke == SvgExport.LineStroke.Chain)
            {
                foreach (var (a, b) in ViewLines.Dashes(points, 12f, 4f))
                    list.AddLine(a, b, Theme.Ink, Theme.HiddenLineWidth);
                continue;
            }

            var array = points.ToArray();
            list.AddPolyline(ref array[0], array.Length, Theme.Ink, ImDrawFlags.None, stroke == SvgExport.LineStroke.Thick ? Theme.VisibleLineWidth : Theme.HiddenLineWidth);
        }

        var font = ImGui.GetFont();
        float Size(double millimetres) => Math.Max(6f, (float)(millimetres * paper.Scale));
        // Finding V224 of the codebase review of 2026-11-21 (TASK-0431): each text of the title block stays inside its cell. A text
        // has a floor of 6 pixels, so at a small scale of the paper a label is larger than its cell. Until TASK-0431 the clip was
        // the whole block, and a label went into the next cell.
        var (bx0, by0, _, _) = TitleBlock.Box(sheet.Width, sheet.Height);
        foreach (var text in block.Texts)
        {
            var cell = TitleBlock.Cells.First(cell => bx0 + cell.X0 + TitleBlock.Padding == text.X && text.Y > by0 + cell.Y0 && text.Y < by0 + cell.Y1);
            list.PushClipRect(paper.Pixel(bx0 + cell.X0, by0 + cell.Y1), paper.Pixel(bx0 + cell.X1, by0 + cell.Y0), true);
            var size = Size(SvgExport.FontSize(text.Size));
            list.AddText(font, size, paper.Pixel(text.X, text.Y) - new Vector2(0f, size), Theme.Ink, text.Text);
            list.PopClipRect();
        }

        // The views: hidden lines thin and dashed, centre lines thin with a long dash, visible lines thick.
        foreach (var view in sheet.Views)
        {
            var (ox, oy) = (0.0, 0.0);
            if (moving is { } m && _pageDrag is { } d && (view.ViewId == d.View || (m.Aligned && OnLineOf(sheet, d.View, view))))
            {
                var dragged = sheet.Views.First(candidate => candidate.ViewId == d.View);
                (ox, oy) = (m.X - dragged.X, m.Y - dragged.Y);
            }

            foreach (var line in view.Lines)
            {
                var points = SheetPage.Path(line).Select(p => paper.Pixel(p.U + ox, p.V + oy)).ToList();
                if (points.Count < 2)
                    continue;
                if (line.Kind is "centre" or "cut")
                {
                    foreach (var (a, b) in ViewLines.Dashes(points, 12f, 4f))
                        list.AddLine(a, b, Theme.Ink, Theme.HiddenLineWidth);
                }
                else if (line.Kind is "hatch" or "arrow")
                {
                    // ADR-0171 item 5 (TASK-0413): a hatch line and an arrow are thin and continuous; an arrow has its filled head.
                    var array = points.ToArray();
                    list.AddPolyline(ref array[0], array.Length, Theme.Ink, ImDrawFlags.None, Theme.HiddenLineWidth);
                    if (line.Kind == "arrow")
                    {
                        var head = SvgExport.Head(line);
                        list.AddTriangleFilled(paper.Pixel(head[0].X + ox, head[0].Y + oy), paper.Pixel(head[1].X + ox, head[1].Y + oy), paper.Pixel(head[2].X + ox, head[2].Y + oy), Theme.Ink);
                    }
                }
                else if (!line.Visible)
                {
                    foreach (var (a, b) in ViewLines.Dashes(points, Theme.HiddenDashOn, Theme.HiddenDashOff))
                        list.AddLine(a, b, Theme.Ink, Theme.HiddenLineWidth);
                }
                else
                {
                    var array = points.ToArray();
                    list.AddPolyline(ref array[0], array.Length, Theme.Ink, ImDrawFlags.None, Theme.VisibleLineWidth);
                }
            }

            // ADR-0171 item 5: the letters of a cut line and the label of a section, centred at their places.
            foreach (var text in view.Texts)
            {
                // Finding E224 (TASK-0416): the size of the font that gives a capital of text.Size, as in the SVG and the PDF file.
                var size = Size(SvgExport.FontSize(text.Size));
                var width = ImGui.CalcTextSize(text.Text).X * size / ImGui.GetFontSize();
                list.AddText(font, size, paper.Pixel(text.X + ox, text.Y + oy) - new Vector2(width / 2f, size), Theme.Ink, text.Text);
            }

            // ADR-0171 item 3: the cut of an open section across the box of its view, at the place of the pointer before the tap.
            if (_pageSection is { } shown && shown.View == view.ViewId)
            {
                var (x0, y0, x1, y1) = SheetPage.Box(view);
                var cut = shown.Cut ?? SheetPage.CutPlace(view, shown.Look, paper.Millimetres(mouse));
                var vertical = shown.Look is "left" or "right";
                var (from, to) = vertical ? (paper.Pixel(cut, y0 - 5), paper.Pixel(cut, y1 + 5)) : (paper.Pixel(x0 - 5, cut), paper.Pixel(x1 + 5, cut));
                // A pointer beside the view, as on a button of a phone, shows no cut.
                if (vertical ? cut >= x0 && cut <= x1 : cut >= y0 && cut <= y1)
                    list.AddLine(from, to, Theme.Accent, 2f);
            }

            if (view.ViewId == _pageView || (_pageDrag is { Moving: true } held && held.View == view.ViewId))
            {
                var (x0, y0, x1, y1) = SheetPage.Box(view);
                list.AddRect(paper.Pixel(x0 - 2 + ox, y1 + 2 + oy), paper.Pixel(x1 + 2 + ox, y0 - 2 + oy), Theme.Accent, 4f, ImDrawFlags.None, 2f);
            }
        }

        // The values of the dimensions at their places, as GetSheet gives them.
        foreach (var dimension in sheet.Dimensions)
        {
            var text = SvgExport.Value(dimension, "Ø");
            var size = Size(3.5);
            var width = ImGui.CalcTextSize(text).X * size / ImGui.GetFontSize();
            list.AddText(font, size, paper.Pixel(dimension.X, dimension.Y) - new Vector2(width / 2f, size), Theme.Ink, text);
        }

        // ADR-0177 item 3 (phase R30f, TASK-0422): the proposal of the agent over the sheet, in amber: an outline round the paper of a
        // new sheet, a box with its name above its upper left corner for each view, and each value at its place as the values of
        // the sheet.
        if (_sheetProposal is { } proposal && proposal.SheetId == sheet.SheetId)
        {
            if (PageProposedNew)
                list.AddRect(new Vector2(rect.X - 3f, rect.Y - 3f), new Vector2(rect.Z + 3f, rect.W + 3f), Theme.Amber, 0f, ImDrawFlags.None, 2f);
            var boxes = new List<(Guid, Vector4)>(proposal.Boxes.Count);
            foreach (var box in proposal.Boxes)
            {
                var (from, to) = (paper.Pixel(box.X0, box.Y1), paper.Pixel(box.X1, box.Y0));
                list.AddRect(from, to, Theme.Amber, 0f, ImDrawFlags.None, 2f);
                var size = Size(3.5);
                list.AddText(font, size, from - new Vector2(0f, size + 2f), Theme.Amber, $"{(box.Flat is { } flat ? ViewName(flat) : texts.Get("sheet.view-other"))} {box.Scale}");
                boxes.Add((box.View, new Vector4(from.X, from.Y, to.X, to.Y)));
            }

            var words = new List<(Guid, string, Vector2)>(proposal.Values.Count);
            foreach (var value in proposal.Values)
            {
                var size = Size(3.5);
                var width = ImGui.CalcTextSize(value.Text).X * size / ImGui.GetFontSize();
                var at = paper.Pixel(value.X, value.Y);
                list.AddText(font, size, at - new Vector2(width / 2f, size), Theme.Amber, value.Text);
                words.Add((value.Dimension, value.Text, at));
            }

            (ProposedBoxes, ProposedTexts) = (boxes, words);
        }

        // The mark of a tap on the free paper.
        if (_pagePlace is { } place)
        {
            var at = paper.Pixel(place.X, place.Y);
            list.AddCircle(at, 8f, Theme.Accent, 0, 2f);
            list.AddLine(at - new Vector2(12f, 0f), at + new Vector2(12f, 0f), Theme.Accent, 2f);
            list.AddLine(at - new Vector2(0f, 12f), at + new Vector2(0f, 12f), Theme.Accent, 2f);
        }
    }

    // ADR-0168 item 3: a view on a line of projection through the dragged view, as MoveSheetViews takes it.
    private static bool OnLineOf(SheetInfo sheet, Guid dragged, SheetViewInfo view)
    {
        var moved = sheet.Views.First(candidate => candidate.ViewId == dragged);
        if (moved.ViewId == view.ViewId)
            return false;
        static bool Same(IReadOnlyList<double> a, IReadOnlyList<double> b, int i) => a[i] == b[i] && a[i + 1] == b[i + 1] && a[i + 2] == b[i + 2];
        return (Same(moved.Direction, view.Direction, 0) && moved.X == view.X) || (Same(moved.Direction, view.Direction, 3) && moved.Y == view.Y);
    }

    // ADR-0167 item 5: the state of the pad of a sheet. Views is the list of the views of a new sheet, or empty for the scale
    // of each view of the sheet. Until a person chooses a scale, the scale follows the paper: the largest scale of ISO 5455 at
    // which the standard views fit (D6 A).
    internal sealed class SheetPad(IReadOnlyList<FlatView> views, SheetPlacement.Box? box, (long Numerator, long Denominator) scale, Guid? sheet = null, Guid? view = null)
    {
        public IReadOnlyList<FlatView> Views { get; } = views;

        // ADR-0168 item 2 (TASK-0408): the sheet and the one view of "Scale" on the sheet page, or null for each view of the first
        // live sheet.
        public Guid? Sheet { get; } = sheet;
        public Guid? View { get; } = view;
        public bool NewSheet => Views.Count > 0;
        public string Paper { get; private set; } = "A3";
        public bool Landscape { get; private set; } = true;
        public (long Numerator, long Denominator) Scale { get; private set; } = box is { } b ? SheetPlacement.FitScale("A3", true, false, b) : scale;
        public bool Chosen { get; private set; }
        public string Ratio = string.Empty;

        public void SetPaper(string paper, bool landscape)
        {
            (Paper, Landscape) = (paper, landscape);
            if (!Chosen && box is { } b)
                Scale = SheetPlacement.FitScale(paper, landscape, false, b);
        }

        public void Choose((long Numerator, long Denominator) chosen) => (Scale, Chosen, Ratio) = (chosen, true, string.Empty);

        // A free ratio that is valid takes effect as it is typed.
        public void TypeRatio(string text)
        {
            Ratio = text;
            if (SheetPlacement.Ratio(text) is { } ratio)
                (Scale, Chosen) = (ratio, true);
        }

        // The scales of the pad, with the scale in effect when it is not one of them.
        public IReadOnlyList<(long Numerator, long Denominator)> Scales
            => SheetPlacement.PadScales.Contains(Scale) || Ratio.Length > 0 ? SheetPlacement.PadScales : [.. SheetPlacement.PadScales, Scale];
    }

    // The open pad of a sheet, or null.
    internal SheetPad? SheetPadShown { get; private set; }

    // ADR-0167 items 2 and 5: the host opens the pad of a new sheet when a view goes to a document with no sheet.
    public void OpenSheetPad(IReadOnlyList<FlatView> views, SheetPlacement.Box box)
    {
        CloseOther();
        SheetPadShown = new SheetPad(views, box, (1, 1));
    }

    // ADR-0167 item 5: the pad of the scale of each view of the sheet, from the command line.
    public void OpenScalePad()
    {
        if (First is not { Views.Count: > 0 } sheet)
            return;
        CloseOther();
        SheetPadShown = new SheetPad([], null, (sheet.Views[0].ScaleNumerator, sheet.Views[0].ScaleDenominator));
    }

    // ADR-0168 item 2 (TASK-0408): the pad of the scale of one view, from "Scale" on the sheet page.
    private void OpenScalePad(Guid sheet, Guid view, (long Numerator, long Denominator) scale)
    {
        CloseOther();
        SheetPadShown = new SheetPad([], null, scale, sheet, view);
    }

    // ADR-0167 item 5: Add or Apply gives the action of the pad and closes it.
    private void Go(SheetPad pad, ICollection<WindowAction> actions)
    {
        actions.Add(pad.NewSheet
            ? new CreateSheetAction(pad.Paper, pad.Landscape, pad.Scale.Numerator, pad.Scale.Denominator, pad.Views)
            : new ScaleSheetAction(pad.Scale.Numerator, pad.Scale.Denominator, pad.Sheet, pad.View));
        ClosePad();
    }

    public void ClosePad() => SheetPadShown = null;

    // Enter gives « Ajouter » or « Appliquer », and Escape closes the pad. The field of the ratio keeps its own keys.
    public void TakePadKeys(IReadOnlyList<InputSample> samples, bool writes, ICollection<WindowAction> actions)
    {
        if (SheetPadShown is not { } pad || writes)
            return;
        var key = samples.OfType<KeySample>().FirstOrDefault(sample => sample is { Down: true, Key: InputKey.Enter or InputKey.Escape });
        if (key is { Key: InputKey.Enter })
            Go(pad, actions);
        else if (key is not null)
            ClosePad();
    }

    private void Choice(string item, string text, bool chosen, float least, bool first, Action press)
    {
        if (Button(SheetPadItem(item), text, least, chosen, first))
            press();
    }

    // The pad of a new sheet, or of the scale of the views: in the middle on a PC, and over the bars on a phone. Null without a pad.
    public Vector4? DrawPad(PageFrame frame, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        if (SheetPadShown is not { } pad)
            return null;
        (_items, _actions) = (items, actions);
        var (display, inset, least) = (frame.Display, frame.Inset, frame.Least);
        var small = Theme.Small(display);
        var width = Math.Min(PadWidth, display.X - 16f - inset.X - inset.Z);
        var place = small ? new Vector2(inset.X + ((display.X - inset.X - inset.Z) / 2f), display.Y - inset.W - 8f) : display / 2f;
        ImGui.SetNextWindowPos(place, ImGuiCond.Always, new Vector2(0.5f, small ? 1f : 0.5f));
        ImGui.SetNextWindowSizeConstraints(new Vector2(width, 0f), new Vector2(width, Math.Max(display.Y - inset.Y - inset.W - 16f, least)));
        if (ImGui.Begin($"###{SheetPadName}", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.PushFont(Theme.BarFont);
            Theme.Wrapped(pad.NewSheet ? WindowTexts.Say("sheet.new-with", string.Join(texts.Get("sheet.comma"), pad.Views.Select(ViewName)))
                : pad.View is not null ? texts.Get("sheet.scale-one") : WindowTexts.Say("sheet.scale-each", First?.Name));
            if (pad.NewSheet)
            {
                ImGui.TextUnformatted(texts.Get("sheet.paper"));
                foreach (var paper in SheetRecord.Papers)
                    Choice(paper, paper, pad.Paper == paper, least, paper == SheetRecord.Papers[0], () => pad.SetPaper(paper, pad.Landscape));
                Choice(SheetPadLandscape, texts.Get("sheet.landscape"), pad.Landscape, least, true, () => pad.SetPaper(pad.Paper, true));
                Choice(SheetPadPortrait, texts.Get("sheet.portrait"), !pad.Landscape, least, false, () => pad.SetPaper(pad.Paper, false));
            }

            ImGui.TextUnformatted(texts.Get("sheet.scale"));
            foreach (var (scale, index) in pad.Scales.Select((scale, index) => (scale, index)).ToList())
                Choice(SheetPlacement.Text(scale), SheetPlacement.Text(scale), pad.Scale == scale && pad.Ratio.Length == 0, least, index == 0, () => pad.Choose(scale));
            ImGui.SetNextItemWidth(160f);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(ImGui.GetStyle().FramePadding.X, Math.Max((least - ImGui.GetTextLineHeight()) / 2f, 0f)));
            var ratio = pad.Ratio;
            if (ImGui.InputTextWithHint("##SheetRatio", texts.Get("sheet.ratio"), ref ratio, 24))
                pad.TypeRatio(ratio);
            ImGui.PopStyleVar();
            Item(SheetPadItem(SheetPadRatio));
            Theme.Wrapped(pad.Ratio.Length > 0 && SheetPlacement.Ratio(pad.Ratio) is null ? texts.Get("sheet.bad-ratio") : WindowTexts.Say("sheet.scale-now", SheetPlacement.Text(pad.Scale)));
            ImGui.Separator();
            if (Button(SheetPadItem(pad.NewSheet ? SheetPadAdd : SheetPadApply), texts.Get(pad.NewSheet ? "sheet.add" : "pad.apply"), least, true, true))
                Go(pad, actions);
            if (Button(SheetPadItem(SheetPadCancel), texts.Get("pad.cancel"), least))
                ClosePad();
            ImGui.PopFont();
        }

        var (position, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
        ImGui.End();
        return new Vector4(position.X, position.Y, position.X + size.X, position.Y + size.Y);
    }
}
