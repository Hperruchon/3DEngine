using System.Numerics;
using Design.Core.Preview;
using Design.Core.Proposing;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.13 (TASK-0680; screens.md 2.4): the proposal of the assistant, as one amber card near the part, or at the bottom of a phone. The
// person accepts it, refuses it or asks a change. The work goes on while it waits, and the card folds to one line. The other proposals wait
// behind it. After the answer, one short sentence says what changed.
internal sealed class ProposalPanel(WindowTexts texts)
{
    public const string AcceptItem = "Proposal:accept", RejectItem = "Proposal:reject", ChangeItem = "Proposal:change", FoldItem = "Proposal:fold", PillItem = "Proposal:waiting",
        TitleItem = "Proposal:caption", CountItem = "Proposal:count", SummaryItem = "Proposal:summary", MoreItem = "Proposal:more", QuestionItem = "Proposal:question", StaleItem = "Proposal:stale",
        NobodyItem = "Proposal:nobody", WarningItem = "Proposal:warning", DetailsItem = "Proposal:details", WhyItem = "Proposal:reasons", BackItem = "Proposal:back", SendItem = "Proposal:send",
        OutcomeItem = "Proposal:outcome", UndoItem = "Proposal:undo", WorkingItem = "Proposal:working", DirectItem = "Proposal:direct";

    // The most lines for the orders of the assistant; more give "and n more".
    public const int MostLines = 4;

    // The most characters of the words of a refusal.
    public const int MostRejectText = 280;

    private const float Wide = 380f, Pad = 14f, Gap = 6f;

    public static string LineItem(int index) => $"Proposal:line:{index}";

    public static string SwitchItem(PreviewMode mode) => $"Preview:switch:{mode}";

    public static readonly (PreviewMode Mode, string Key)[] Modes =
        [(PreviewMode.Before, "proposal.before"), (PreviewMode.After, "proposal.after"), (PreviewMode.Both, "proposal.both")];

    public static string ReasonItem(string value) => $"Proposal:reason:{value}";

    private string ReasonText(string reason) => reason switch
    {
        ProposalReasons.WrongTarget => texts.Get("proposal.reason.wrong-target"),
        ProposalReasons.WrongValue => texts.Get("proposal.reason.wrong-value"),
        ProposalReasons.WrongApproach => texts.Get("proposal.reason.wrong-approach"),
        ProposalReasons.Split => texts.Get("proposal.reason.split"),
        ProposalReasons.Later => texts.Get("proposal.reason.later"),
        _ => reason,
    };

    // What the frame gives. Free is the part of the display that no window covers. Part is the box of the parts that the proposal changes.
    // Page is the drawing that shows the orders of the proposal itself. Away is true while a pad or another question has the place, and Busy
    // while a phone needs its display for the present work.
    internal sealed record Around(Vector2 Display, Vector4 Inset, Vector4 Free, IReadOnlyList<Vector4> Windows, float Bottom, IReadOnlyList<LiveBody> Bodies, string Unit, Guid? Page,
        bool Away, bool Busy, bool Held, bool Chip, string Typed, int? Log, Vector4? Field, PreviewCard? Preview, PreviewMode Mode);

    private sealed record Row(string Item, string Text, uint Colour, bool Large = false);

    private IReadOnlyList<ProposalCard> _cards = [];
    private Guid? _folded, _opened, _asking, _placed;
    private Vector2 _at;
    private float _bottom;
    private bool? _details;
    private bool _busy;
    private (string Text, int? UndoAt, float Left)? _outcome;
    private readonly List<Vector4> _covers = [];

    // The waiting proposals. The first one shows.
    public IReadOnlyList<ProposalCard> Cards => _cards;

    // Each text of the frame, by its item.
    public Dictionary<string, string> Shown { get; } = new(StringComparer.Ordinal);

    // The view that the person chose in this frame, or null.
    public PreviewMode? Chosen { get; private set; }

    // The rectangle of the card in the last frame, or null while no card is open.
    public Vector4? Rectangle { get; private set; }

    public bool Open => Rectangle is not null;

    // True while the person says what must change. The command field takes the words then.
    public bool Asking => _asking is { } asked && _cards.Count > 0 && _cards[0].Id == asked;

    // The place that the line at the top takes from a phone.
    public float PillRoom { get; private set; }

    // The box of the parts that the proposal changes, on the screen, or null.
    public Vector4? Part { get; set; }

    // The count of the assistants that listen, or null when the host does not know it.
    public int? Listeners { get; set; }

    // The count of the changes that the assistant prepares, or null; and true while it changes the drawing with no proposal.
    public int? Working { get; set; }

    public bool Direct { get; set; }

    public void Show(IReadOnlyList<ProposalCard>? cards)
    {
        _cards = cards ?? [];
        if (!Asking)
            _asking = null;
        if (_cards.Count > 0)
            return;
        // The page of the start draws no panel, so nothing of the last frame stays in the way of a press.
        Rectangle = null;
        _covers.Clear();
        Shown.Clear();
    }

    // The sentence after an answer. UndoAt is the length of the log for which « Annuler » shows.
    public void Say(string? text, int? undoAt = null)
        => _outcome = text is null ? null : (text, undoAt, Math.Max(4.2f, 0.075f * text.Length));

    public void StopAsking() => _asking = null;

    public bool Covers(double x, double y) => _covers.Any(box => Theme.Within(box, x, y));

    // The words of a refusal. Control characters go, and a long text is cut without half of a character.
    internal static string? RejectText(string typed)
    {
        ArgumentNullException.ThrowIfNull(typed);
        var text = new string([.. typed.Where(character => !char.IsControl(character))]).Trim();
        if (text.Length > MostRejectText)
            text = text[..(char.IsHighSurrogate(text[MostRejectText - 1]) ? MostRejectText - 1 : MostRejectText)].TrimEnd();
        return text.Length == 0 ? null : text;
    }

    // The text of an order: the thing, its value now and the proposed value, or the name of the order.
    internal static string OrderText(ProposalCard card, int index, string unit)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (card.Values is { } values && index < values.Count && values[index] is { Name: { } name, Label: { } label } value)
        {
            static string Measured(double number) => WindowTexts.Number(Client.Core.Measuring.Dimensions.Format(number));
            var word = label == ProposedValues.DistanceLabel ? WindowTexts.Say("proposal.distance") : label;
            return $"{name} · {word} : {(value.Now is { } now ? $"{Measured(now)} {Theme.Arrow} " : string.Empty)}{Measured(value.Shown ?? value.Number)} {value.Unit ?? unit}";
        }

        return StepTexts.StepName(card.Commands[index].Split(' ')[0]);
    }

    // The card, or its line at the top, and the sentence after the answer. True when the words of the field were used.
    public bool Draw(Around around, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        (Rectangle, PillRoom) = (null, 0f);
        Shown.Clear();
        _covers.Clear();
        Chosen = null;
        var small = Theme.Small(around.Display);
        var used = false;
        if (_cards.Count > 0 && !around.Away)
        {
            var card = _cards[0];
            // A phone gives its display to the work that starts. The person can open the card again.
            if (around.Busy && !_busy)
                _opened = null;
            if (!around.Busy && _folded != card.Id)
                _opened = card.Id;
            _busy = around.Busy;
            if (_opened == card.Id)
                used = DrawCard(card, around, small, actions, items);
            else
                DrawPill(PillItem, WindowTexts.Say("proposal.pill", card.Summary), around, small, items);
        }
        else if (_cards.Count == 0 && Working is { } working)
            DrawPill(WorkingItem, working == 1 ? WindowTexts.Say("proposal.working.one") : WindowTexts.Say("proposal.working.many", working), around, small, items);
        else if (_cards.Count == 0 && Direct)
            DrawPill(DirectItem, texts.Get("proposal.direct"), around, small, items);
        DrawOutcome(around, small, actions, items);
        return used;
    }

    // The line at the top while the card is folded, or while the assistant works. A press on it opens the card.
    private void DrawPill(string item, string text, Around around, bool small, IDictionary<string, Vector4> items)
    {
        ImGui.PushFont(Theme.BarFont);
        var height = small ? Theme.Finger : Theme.Pointer;
        var said = Theme.Fit(text, Math.Min(520f, around.Display.X - around.Inset.X - around.Inset.Z - 40f));
        var size = new Vector2(ImGui.CalcTextSize(said).X + 28f, height);
        var at = new Vector2(MathF.Round((around.Display.X - size.X) / 2f), around.Inset.Y + 6f + (around.Chip ? height + 6f : 0f));
        // The field of the words is at the right of a narrow window: the line goes to its left, or under it.
        if (around.Field is { } field && at.X + size.X + 8f > field.X && at.Y < field.W && field.Y < at.Y + size.Y)
            at = field.X - 8f - size.X >= around.Inset.X + 8f ? at with { X = field.X - 8f - size.X } : at with { Y = field.W + 6f };
        var box = Theme.BeginBar("###ProposalPill", at, size, 10f);
        var list = ImGui.GetWindowDrawList();
        var waits = item == PillItem;
        if (waits && Theme.Press(item, at, size, items, 10f))
            (_folded, _opened) = (null, _cards[0].Id);
        items[item] = box;
        Shown[item] = text;
        if (item != WorkingItem)
            list.AddRect(at, at + size, Theme.Amber, 10f, ImDrawFlags.None, 1.5f);
        list.AddText(new Vector2(at.X + 14f, at.Y + ((height - ImGui.GetTextLineHeight()) / 2f)), item == WorkingItem ? Theme.BarQuiet : Theme.Amber, said);
        ImGui.End();
        ImGui.PopFont();
        _covers.Add(box);
        PillRoom = small ? height + 6f : 0f;
    }

    private bool DrawCard(ProposalCard card, Around around, bool small, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var preview = around.Preview is { } known && known.Proposal == card.Id ? known : null;
        var press = small ? Theme.Finger : Theme.Pointer;
        var low = small && Theme.Low(around.Display) && around.Display.X > around.Display.Y;
        var usable = around.Display.X - around.Inset.X - around.Inset.Z - 16f;
        var width = low ? Math.Min(420f, usable * 0.55f) : Math.Min(small ? 480f : Wide, usable);
        var inner = width - (2f * Pad);
        var details = _details ?? !small;
        var typed = RejectText(around.Typed);

        var rows = Wrap(Rows(card, around), inner);
        IReadOnlyList<Row> changes = preview is null || around.Page is not null || card.IsQuestion ? [] : Wrap(Changes(preview, around), inner);
        var canWarn = !card.IsQuestion && !Asking;
        // One line stays free for the warning, so the switch of the details keeps its place too while a preview updates.
        var warning = canWarn ? new Row(WarningItem, PreviewTexts.Warning(preview, card.Commands.Count) ?? string.Empty, Theme.Amber) : null;
        var warningLines = warning is null ? [] : Wrap([warning], inner);
        var body = Height(rows) + (changes.Count == 0 ? 0f : press + Gap + (details ? press + Gap + Height(changes) : 0f));
        var buttons = Asking ? (press * (typed is null ? 3f : 4f)) + (Gap * (typed is null ? 3f : 4f)) + 24f : (2f * press) + Gap;
        var controls = 42f + buttons + (2f * Pad);
        var room = small ? around.Bottom - (around.Field?.W ?? around.Inset.Y) - 12f : Math.Min(640f, around.Bottom - around.Inset.Y - 24f);
        var fullWarning = warning is null ? 0f : Height(warningLines) + Gap;
        var warningHeight = Math.Min(fullWarning, Math.Max(0f, room - controls - 24f));
        var fixedHeight = controls + warningHeight;
        if (small && !low)
            room = Math.Min(room, Math.Max(around.Display.Y * 0.55f, fixedHeight + 60f));
        var seen = Math.Max(24f, Math.Min(body, room - fixedHeight));
        var size = new Vector2(width, fixedHeight + seen);
        var at = Place(card.Id, size, around, small, low);

        var box = Theme.BeginBar("###Proposal", at, size, 14f);
        Rectangle = box;
        _covers.Add(box);
        var list = ImGui.GetWindowDrawList();
        list.AddRect(at + Vector2.One, at + size - Vector2.One, Theme.Amber, 14f, ImDrawFlags.None, 2f);
        ImGui.PushFont(Theme.BarFont);
        var title = card.IsQuestion ? texts.Get("proposal.asks") : texts.Get("proposal.title");
        var count = _cards.Count > 1 ? WindowTexts.Say("proposal.count", 1, _cards.Count) : null;
        var end = at.X + width - 46f;
        if (count is not null)
        {
            end -= ImGui.CalcTextSize(count).X;
            Put(list, CountItem, count, new Vector2(end, at.Y + 12f), Theme.BarQuiet, items);
            end -= 8f;
        }

        Put(list, TitleItem, Theme.Fit(title, end - at.X - Pad), new Vector2(at.X + Pad, at.Y + 12f), Theme.Amber, items);
        var side = new Vector2(press, press);
        var fold = new Vector2(at.X + width - press - 2f, at.Y + 2f);
        if (Theme.Press(FoldItem, fold, side, items))
        {
            (_folded, _opened) = (card.Id, null);
            _asking = null;
        }

        var middle = fold + (side / 2f);
        list.AddLine(middle - new Vector2(7f, 0f), middle + new Vector2(7f, 0f), Theme.BarQuiet, 2f);

        var y = at.Y + 42f;
        Body(new Vector2(at.X, y), new Vector2(width, seen), body, rows, changes, details, around.Mode, press, items);
        y += seen + Pad;
        if (warning is not null && warningHeight > Gap && warningHeight < fullWarning)
        {
            var lines = Wrap([warning], inner - Theme.ScrollBar);
            Body(new Vector2(at.X, y), new Vector2(width, warningHeight - Gap), Height(lines), lines, [], false, around.Mode, press, items, "##ProposalWarning");
        }
        else if (warning is { Text.Length: > 0 })
            Lines(list, warningLines, new Vector2(at.X + Pad, y), items);

        y += warningHeight;

        var used = false;
        var free = !card.Applying;
        bool Button(string item, string text, Vector2 place, float wide, bool main = false)
        {
            var extent = new Vector2(wide, press);
            if (main)
                ImGui.GetWindowDrawList().AddRectFilled(place, place + extent, free ? Theme.Accent : Theme.BarLine, 9f);
            var pressed = Theme.Press(item, place, extent, items);
            if (main && ImGui.IsItemHovered())
                list.AddRectFilled(place, place + extent, free ? Theme.Accent : Theme.BarLine, 9f);
            else if (!main)
                list.AddRect(place, place + extent, Theme.BarLine, 9f);
            var fit = Theme.Fit(text, wide - 12f);
            list.AddText(place + ((extent - ImGui.CalcTextSize(fit)) / 2f), !free ? Theme.BarQuiet : main ? Theme.OnAccent : Theme.BarText, fit);
            Shown[item] = text;
            return pressed && free;
        }

        void Refuse(string? reason, string? words)
        {
            actions.Add(new RejectProposalAction(card.Id, reason, words));
            (_asking, used) = (null, words is not null);
        }

        var (left, half) = (at.X + Pad, (inner - Gap) / 2f);
        if (Asking)
        {
            Put(list, WhyItem, texts.Get("proposal.why"), new Vector2(left, y), Theme.BarText, items);
            y += 24f;
            for (var i = 0; i < ProposalReasons.Known.Count; i++)
            {
                if (Button(ReasonItem(ProposalReasons.Known[i]), ReasonText(ProposalReasons.Known[i]), new Vector2(left + (i % 2 * (half + Gap)), y + (i / 2 * (press + Gap))), half))
                    Refuse(ProposalReasons.Known[i], typed);
            }

            if (Button(BackItem, texts.Get("proposal.back"), new Vector2(left + half + Gap, y + (2f * (press + Gap))), half))
                _asking = null;
            if (typed is not null && Button(SendItem, texts.Get("proposal.send"), new Vector2(left, y + (3f * (press + Gap))), inner, main: true))
                Refuse(null, typed);
        }
        else
        {
            if (Button(AcceptItem, texts.Get(card.IsQuestion ? "proposal.yes" : "proposal.accept"), new Vector2(left, y), half, main: true))
                actions.Add(new AcceptProposalAction(card.Id));
            if (Button(RejectItem, texts.Get("proposal.refuse"), new Vector2(left + half + Gap, y), half))
                Refuse(null, null);
            if (Button(ChangeItem, texts.Get("proposal.change"), new Vector2(left, y + press + Gap), inner))
                _asking = card.Id;
        }

        ImGui.PopFont();
        ImGui.End();
        return used;
    }

    // The words of the assistant, each order, and what the person must know before the answer.
    private List<Row> Rows(ProposalCard card, Around around)
    {
        var rows = new List<Row> { new(SummaryItem, card.Summary, Theme.BarText, Large: true) };
        if (card.IsQuestion)
            rows.Add(new(QuestionItem, texts.Get("proposal.question"), Theme.BarText));
        // The open drawing shows its own orders in amber on the paper.
        var orders = Enumerable.Range(0, card.Commands.Count)
            .Where(index => around.Page is not { } page || card.Sheet is not { } sheet || index >= sheet.Count || sheet[index]?.Sheet != page).ToArray();
        rows.AddRange(orders.Take(MostLines).Select(index => new Row(LineItem(index), OrderText(card, index, around.Unit), Theme.BarQuiet)));
        if (orders.Length > MostLines)
            rows.Add(new(MoreItem, WindowTexts.Say("gaps.more", orders.Length - MostLines), Theme.BarQuiet));
        if (card.Applying)
            rows.Add(new(StaleItem, texts.Get("proposal.applying"), Theme.BarQuiet));
        else if (card.Stale)
            rows.Add(new(StaleItem, texts.Get("proposal.stale"), Theme.Amber));
        if (Listeners == 0)
            rows.Add(new(NobodyItem, texts.Get("proposal.nobody"), Theme.BarQuiet));
        return rows;
    }

    private List<Row> Changes(PreviewCard preview, Around around)
        => [.. PreviewTexts.LinesOf(preview, around.Bodies, around.Unit).Select(line => new Row(line.Item, line.Text, line.Amber ? Theme.Amber : line.Quiet ? Theme.BarQuiet : Theme.BarText)),
            new Row(PreviewTexts.NeverItem, texts.Get("proposal.never"), Theme.BarQuiet)];

    private void Body(Vector2 at, Vector2 size, float whole, IReadOnlyList<Row> rows, IReadOnlyList<Row> changes, bool details, PreviewMode chosen, float press, IDictionary<string, Vector4> items, string name = "##ProposalBody")
    {
        ImGui.SetCursorScreenPos(at);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, Theme.ScrollBar);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.BeginChild(name, size, ImGuiChildFlags.None, whole > size.Y ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoScrollbar);
        var moved = Theme.Scroll();
        var list = ImGui.GetWindowDrawList();
        var y = at.Y - ImGui.GetScrollY();
        var left = at.X + Pad;
        var inner = size.X - (2f * Pad);
        y = Lines(list, rows, new Vector2(left, y), items);
        if (changes.Count > 0)
        {
            var text = texts.Get(details ? "proposal.details.close" : "proposal.details");
            if (Theme.Press(DetailsItem, new Vector2(left, y), new Vector2(inner, press), items) && !moved)
                _details = !details;
            Put(list, DetailsItem, text, new Vector2(left, y + ((press - ImGui.GetTextLineHeight()) / 2f)), Theme.Accent, null);
            y += press + Gap;
            if (details)
            {
                var part = inner / Modes.Length;
                for (var i = 0; i < Modes.Length; i++)
                {
                    var (mode, key) = Modes[i];
                    var place = new Vector2(left + (i * part), y);
                    var extent = new Vector2(part, press);
                    if (Theme.Press(SwitchItem(mode), place, extent, items) && !moved)
                        (Chosen, chosen) = (mode, mode);
                    var on = chosen == mode;
                    list.AddRect(place, place + extent, on ? Theme.Amber : Theme.BarLine, 7f, ImDrawFlags.None, on ? 2f : 1f);
                    var word = texts.Get(key);
                    Put(list, SwitchItem(mode), word, place + ((extent - ImGui.CalcTextSize(word)) / 2f), on ? Theme.Amber : Theme.BarText, null);
                }

                y = Lines(list, changes, new Vector2(left, y + press + Gap), items);
            }
        }

        ImGui.SetCursorScreenPos(new Vector2(at.X, at.Y - ImGui.GetScrollY()));
        ImGui.Dummy(new Vector2(1f, whole));
        ImGui.EndChild();
        ImGui.PopStyleVar(2);
    }

    private void Put(ImDrawListPtr list, string item, string text, Vector2 at, uint colour, IDictionary<string, Vector4>? items)
    {
        list.AddText(at, colour, text);
        Shown[item] = text;
        if (items is not null)
            items[item] = new Vector4(at.X, at.Y, at.X + ImGui.CalcTextSize(text).X, at.Y + ImGui.GetTextLineHeight());
    }

    private static float Step(Row row) => (row.Large ? Theme.BarSize : Theme.LabelSize) + 6f;

    private static float Height(IReadOnlyList<Row> rows) => rows.Sum(Step);

    // The rows cut at the width. A second line of one text has the item with ":2".
    private static List<Row> Wrap(IReadOnlyList<Row> rows, float width)
    {
        var lines = new List<Row>();
        foreach (var row in rows)
        {
            var font = row.Large ? Theme.BarFont : Theme.LabelFont;
            var (line, part) = (string.Empty, 1);
            foreach (var word in row.Text.Split(' '))
            {
                var longer = line.Length == 0 ? word : $"{line} {word}";
                if (line.Length > 0 && Theme.ArrowTextWidth(font, row.Large ? Theme.BarSize : Theme.LabelSize, longer) > width)
                {
                    lines.Add(row with { Item = part == 1 ? row.Item : $"{row.Item}:{part}", Text = line });
                    (line, part) = (word, part + 1);
                }
                else
                    line = longer;
            }

            lines.Add(row with { Item = part == 1 ? row.Item : $"{row.Item}:{part}", Text = line });
        }

        return lines;
    }

    private float Lines(ImDrawListPtr list, IReadOnlyList<Row> rows, Vector2 at, IDictionary<string, Vector4> items)
    {
        foreach (var row in rows)
        {
            var (font, size) = row.Large ? (Theme.BarFont, Theme.BarSize) : (Theme.LabelFont, Theme.LabelSize);
            Theme.ArrowText(list, font, size, at, row.Colour, row.Text);
            items[row.Item] = new Vector4(at.X, at.Y, at.X + Theme.ArrowTextWidth(font, size, row.Text), at.Y + size);
            Shown[row.Item] = row.Text;
            at.Y += Step(row);
        }

        return at.Y;
    }

    // The place of the card. A phone has it at the bottom, or at the right when it lies on its side. A wide display has it beside the parts that
    // change, clear of each window. The card keeps its place while that place is free and while the person moves something.
    private Vector2 Place(Guid proposal, Vector2 size, Around around, bool small, bool low)
    {
        if (small)
            return new Vector2(low ? around.Display.X - around.Inset.Z - 8f - size.X : MathF.Round((around.Display.X - size.X) / 2f), around.Bottom - size.Y - 6f);
        // A free part that is too small for the card is no limit: the whole display is.
        var zone = around.Free.Z - around.Free.X >= size.X && around.Free.W - around.Free.Y >= size.Y ? around.Free
            : new Vector4(around.Inset.X, around.Inset.Y, around.Display.X - around.Inset.Z, around.Bottom);
        bool Clear(Vector2 at, bool part) => at.X >= zone.X && at.Y >= zone.Y && at.X + size.X <= zone.Z && at.Y + size.Y <= zone.W
            && !around.Windows.Any(box => Meets(at, size, box)) && !(part && Part is { } over && Meets(at, size, over));
        // The card of the same proposal keeps its bottom edge and grows up, so its buttons do not move.
        var kept = new Vector2(_at.X, _bottom - size.Y);
        if (_placed == proposal && (around.Held || Clear(kept, true)))
            return _at = kept;
        var places = new List<Vector2>();
        if (Part is { } box)
        {
            var (x, y) = (Math.Clamp(((box.X + box.Z) - size.X) / 2f, zone.X, Math.Max(zone.X, zone.Z - size.X)), Math.Clamp(((box.Y + box.W) - size.Y) / 2f, zone.Y, Math.Max(zone.Y, zone.W - size.Y)));
            places.AddRange([new(box.Z + 16f, y), new(box.X - 16f - size.X, y), new(x, box.W + 16f), new(x, box.Y - 16f - size.Y)]);
        }

        // A part that fills the display leaves no place beside it: the card is then in a corner.
        Vector2[] corners = [new(zone.Z - size.X - 12f, zone.W - size.Y - 12f), new(zone.X + 12f, zone.W - size.Y - 12f), new(zone.Z - size.X - 12f, zone.Y + 12f), new(zone.X + 12f, zone.Y + 12f)];
        places.AddRange(corners);
        var found = places.Where(place => Clear(place, true)).Concat(corners.Where(place => Clear(place, false))).Append(corners[0]).First();
        (_placed, _at) = (proposal, Vector2.Max(new Vector2(MathF.Round(found.X), MathF.Round(found.Y)), new Vector2(around.Inset.X + 8f, around.Inset.Y + 8f)));
        _bottom = _at.Y + size.Y;
        return _at;
    }

    private static bool Meets(Vector2 at, Vector2 size, Vector4 box) => at.X < box.Z + 6f && box.X < at.X + size.X + 6f && at.Y < box.W + 6f && box.Y < at.Y + size.Y + 6f;

    // screens.md 2.4, « Avis court »: one white sentence over the bar, never on a card. « Annuler » shows only while the answer is the last change.
    private void DrawOutcome(Around around, bool small, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        if (_outcome is not { } outcome)
            return;
        outcome.Left -= ImGui.GetIO().DeltaTime;
        _outcome = outcome.Left > 0f ? outcome : null;
        var undo = outcome.UndoAt is { } at && around.Log == at ? texts.Get("bar.undo") : null;
        ImGui.PushFont(Theme.BarFont);
        var height = small ? Theme.Finger : Theme.Pointer;
        var act = undo is null ? 0f : ImGui.CalcTextSize(undo).X + 24f;
        var room = Math.Min(620f, around.Display.X - around.Inset.X - around.Inset.Z - 16f) - act - 28f;
        var lines = Wrap([new Row(OutcomeItem, outcome.Text, Theme.BarText, Large: true)], room);
        var wide = lines.Max(line => Theme.ArrowTextWidth(Theme.BarFont, Theme.BarSize, line.Text));
        var size = new Vector2(wide + 28f + act, Math.Max(height, Height(lines) + 14f));
        var corner = new Vector2(MathF.Round((around.Display.X - size.X) / 2f), around.Bottom - size.Y - 10f);
        IReadOnlyList<Vector4> cards = [.. around.Windows, .. _covers];
        corner.Y = MathF.Round(Theme.FreeHeight(corner, size, cards));
        var box = Theme.BeginBar("###Outcome", corner, size, 10f);
        _covers.Add(box);
        Lines(ImGui.GetWindowDrawList(), lines, new Vector2(corner.X + 14f, corner.Y + ((size.Y - Height(lines) + 6f) / 2f)), items);
        Shown[OutcomeItem] = outcome.Text;
        items[OutcomeItem] = box;
        if (undo is not null)
        {
            var place = new Vector2(corner.X + size.X - act, corner.Y);
            if (Theme.Press(UndoItem, place, new Vector2(act, size.Y), items))
            {
                actions.Add(new UndoAction());
                _outcome = null;
            }

            Put(ImGui.GetWindowDrawList(), UndoItem, undo, place + new Vector2(12f, (size.Y - ImGui.GetTextLineHeight()) / 2f), Theme.Accent, null);
        }

        ImGui.End();
        ImGui.PopFont();
    }
}
