using Design.Contracts;
using Design.Contracts.Drawing;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Client.Core.Models;

namespace Client.App;

// ADR-0167 (phase R30b, TASK-0407): "Add to sheet", "Standard views" and the scale of the views, as commands of the session,
// the same commands that an agent sends, so the log records each one. Each method gives the text that the window shows.
internal sealed class SheetActions(DocumentSession session)
{
    // ADR-0167 item 2: the views of a flat view and of "Standard views" go on the first live sheet, at the scale of its first
    // view, each at the place of the projection. A view whose frame the sheet holds is not added again. With no live sheet the
    // window opens the pad of the paper and the scale first, so this method needs a sheet.
    // Finding V196 of the codebase review of 2026-11-18 (TASK-0410): the method runs on the queue of the sheet, so it reads the
    // sheet again first; an earlier work of the queue can have changed it.
    public string Add(SheetRecord sheet, IReadOnlyList<FlatView> views, SheetPlacement.Box box)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(views);
        if (Read(sheet.Id) is not { } live)
            return WindowTexts.Say("sheet.no-sheet", sheet.Id);
        sheet = live;
        var scale = sheet.Views.Count > 0
            ? (sheet.Views[0].ScaleNumerator, sheet.Views[0].ScaleDenominator)
            : SheetPlacement.FitScale(sheet.Paper, sheet.Landscape, sheet.ThirdAngle, box);
        var added = new List<FlatView>();
        var held = new List<FlatView>();
        var outside = new List<FlatView>();
        foreach (var view in views)
        {
            var frame = SheetPlacement.FrameOf(view);
            if (sheet.Views.Any(existing => existing.Direction.SequenceEqual(frame)))
            {
                held.Add(view);
                continue;
            }

            var (place, fits) = SheetPlacement.Place(sheet, frame, scale.Item1, scale.Item2, box);
            if (Apply(View(sheet.Id, frame, scale, place)) is { } refusal)
                return refusal;
            added.Add(view);
            if (!fits)
                outside.Add(view);
            sheet = Read(sheet.Id) ?? sheet;
        }

        return Text(sheet.Name, scale, added, held, outside);
    }

    // ADR-0167 items 3 and 5: the pad gives the paper and the scale; CreateSheet makes the sheet, and each view goes at its
    // place in the group of the views, centred on the area of the paper. Finding V194 of the codebase review of 2026-11-18
    // (TASK-0410): a view whose place is not inside the area does not go on the sheet, and the text names it; a refusal names
    // the views that went on before it. Until TASK-0410 the engine refused a place off the paper, and the text hid the views
    // that went on.
    public string Create(string name, string paper, bool landscape, (long Numerator, long Denominator) scale, IReadOnlyList<FlatView> views, SheetPlacement.Box box)
    {
        ArgumentNullException.ThrowIfNull(views);
        var create = new CreateSheetCommand { SheetName = name, Paper = paper, Landscape = landscape };
        if (Apply(create) is { } refusal)
            return refusal;
        var sheet = Read(create.CommandId) ?? throw new InvalidOperationException("The new sheet is not live.");

        // ADR-0167 item 3: a first view takes its place in the group of the standard views, so the next views fit beside it.
        IReadOnlyList<FlatView> group = [.. views.Concat(SheetPlacement.Standard.Where(view => !views.Contains(view)))];
        var places = SheetPlacement.Group(paper, landscape, sheet.ThirdAngle, [.. group.Select(SheetPlacement.FrameOf)], scale.Numerator, scale.Denominator, box);
        var added = new List<FlatView>();
        var outside = new List<FlatView>();
        for (var i = 0; i < views.Count; i++)
        {
            var frame = SheetPlacement.FrameOf(views[i]);
            if (!SheetPlacement.Fits(paper, landscape, frame, scale.Numerator, scale.Denominator, places[i], box))
            {
                outside.Add(views[i]);
                continue;
            }

            if (Apply(View(sheet.Id, frame, scale, places[i])) is { } failed)
                return added.Count == 0 ? failed : $"{Text(name, scale, added, [], [])} {failed}";
            added.Add(views[i]);
        }

        if (outside.Count == 0)
            return Text(name, scale, added, [], []);
        var made = added.Count == 0 ? WindowTexts.Say("sheet.made-empty", name) : Text(name, scale, added, [], []);
        return outside.Count == 1
            ? WindowTexts.Say("sheet.too-large", made, Capital(List(outside)), paper, SheetPlacement.Text(scale))
            : WindowTexts.Say("sheet.too-large-many", made, Capital(List(outside)), paper, SheetPlacement.Text(scale));
    }

    // ADR-0167 item 5: ScaleSheetView for each view of the sheet, in one step of undo. The places stay.
    public string Scale(SheetRecord sheet, (long Numerator, long Denominator) scale)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        return Apply(new ScaleSheetViewCommand { SheetId = sheet.Id, ScaleNumerator = scale.Numerator, ScaleDenominator = scale.Denominator })
            ?? WindowTexts.Say("sheet.scale-all", sheet.Name, SheetPlacement.Text(scale));
    }

    // ADR-0168 item 3 (phase R30c, TASK-0408): a drag of the sheet page, one MoveSheetViews.
    public string Move(Guid sheet, Guid view, double x, double y, bool aligned)
        => Apply(new MoveSheetViewsCommand { SheetId = sheet, ViewId = view, X = x, Y = y, Aligned = aligned }) ?? (aligned ? WindowTexts.Say("sheet.moved-aligned") : WindowTexts.Say("sheet.moved"));

    // ADR-0168 item 2: "Remove" of the sheet page.
    public string Remove(Guid sheet, Guid view)
        => Apply(new RemoveSheetViewCommand { SheetId = sheet, ViewId = view }) ?? WindowTexts.Say("sheet.removed");

    // ADR-0168 item 2: the switches of the hidden lines and the centre lines of a view, as SetSheetViewLines sets them.
    public string Lines(Guid sheet, Guid view, bool hidden, bool centre)
        => Apply(new SetSheetViewLinesCommand { SheetId = sheet, ViewId = view, HiddenLines = hidden, CentreLines = centre })
            ?? WindowTexts.Say("sheet.lines", OnOff(hidden), OnOff(centre));

    // ADR-0168 item 2: "Scale" of one view of the sheet page.
    public string ScaleView(Guid sheet, Guid view, (long Numerator, long Denominator) scale)
        => Apply(new ScaleSheetViewCommand { SheetId = sheet, ViewId = view, ScaleNumerator = scale.Numerator, ScaleDenominator = scale.Denominator })
            ?? WindowTexts.Say("sheet.scale-view", SheetPlacement.Text(scale));

    // ADR-0168 item 5 (D5 B): a tap on the free paper places a view at that point, at the scale of the first view of the sheet,
    // or at the scale that fits for a sheet with no view.
    public string AddAt(Guid sheetId, FlatView view, double x, double y, SheetPlacement.Box? box)
    {
        if (Read(sheetId) is not { } sheet)
            return WindowTexts.Say("sheet.no-sheet", sheetId);
        var frame = SheetPlacement.FrameOf(view);
        if (sheet.Views.Any(existing => existing.Direction.SequenceEqual(frame)))
            return WindowTexts.Say("sheet.has", sheet.Name, List([view]));
        var scale = sheet.Views.Count > 0
            ? (sheet.Views[0].ScaleNumerator, sheet.Views[0].ScaleDenominator)
            : box is { } b ? SheetPlacement.FitScale(sheet.Paper, sheet.Landscape, sheet.ThirdAngle, b) : (1L, 1L);
        return Apply(View(sheet.Id, frame, scale, (x, y))) ?? WindowTexts.Say("sheet.added", List([view]), sheet.Name, SheetPlacement.Text(scale));
    }

    // ADR-0171 item 4 (TASK-0413): "Section" of the sheet page, one AddSheetSection with the first free letter.
    public string Section(Guid sheet, Guid view, string look, (double X, double Y, double Z) point, double x, double y)
    {
        var result = session.Apply(new AddSheetSectionCommand
        {
            SheetId = sheet, ViewId = view, Look = look, PointX = point.X, PointY = point.Y, PointZ = point.Z, X = x, Y = y,
        }).GetAwaiter().GetResult();
        if (result.Status != CommandStatus.Applied)
            return ReasonTexts.Line(result.Error);
        return result.Outputs.TryGet<string>("letter", out var letter) ? WindowTexts.Say("sheet.added-section-letter", letter) : WindowTexts.Say("sheet.added-section");
    }

    // ADR-0176 items 3 to 5 (phase R30e, TASK-0421): "Put on sheet" of the pad of a value. The value goes on the first live
    // sheet with a view of the exact frame of the flat view and no section, on the first such view, Offset outside the middle
    // of its edge on the paper, by one PlaceSheetDimension. A value that the sheet shows already gives no command.
    public string PutOnSheet(FlatView view, EdgeValues.Value value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Model is not { } model || value.Reference || value.Free)
            return WindowTexts.Say("sheet.no-edge");
        var frame = SheetPlacement.FrameOf(view);
        bool Same(SheetView candidate) => candidate.Section is null && candidate.Direction.SequenceEqual(frame);
        var sheet = session.Read((document, _) => document.Sheets.FirstOrDefault(live => live.Views.Any(Same))).GetAwaiter().GetResult();
        if (sheet is null)
            return WindowTexts.Say("sheet.no-view", List([view]));
        var (source, kind) = value.Constraint is { } constraint ? (constraint, "constraint") : (value.Body, "distance");
        if (sheet.Dimensions.Any(dimension => dimension.Source == source))
            return WindowTexts.Say("sheet.value-there", sheet.Name);

        var target = sheet.Views.First(Same);
        var info = session.Query<SheetInfo>(new GetSheetQuery { SheetId = sheet.Id }).GetAwaiter().GetResult().Result;
        if (info?.Views.FirstOrDefault(shown => shown.ViewId == target.Id) is not { } shownView)
            return WindowTexts.Say("sheet.view-gone", target.Id, sheet.Name);
        var (x, y) = SheetValuePlace.Place(shownView, model.A, model.B);
        return Apply(new PlaceSheetDimensionCommand { SheetId = sheet.Id, ViewId = target.Id, Source = source, SourceKind = kind, X = x, Y = y })
            ?? WindowTexts.Say("sheet.put", ValueText(value), List([view]), sheet.Name);
    }

    // Finding V217 of the codebase review of 2026-11-20 (TASK-0426): the value of the design and its unit, the last word of the
    // text of the chip, as "10.000 mm". While a proposal changes the value, the text of its chip is "10.000 -> 12.000 mm", and the
    // sheet gets the value of the design. Until TASK-0426 the text of "Put on sheet" was the text of the chip.
    private static string ValueText(EdgeValues.Value value) => $"{EdgeValues.Exact(value.Number)} {value.Text[(value.Text.LastIndexOf(' ') + 1)..]}";

    // The word of a flat view in a text, as "front".
    public static string Name(FlatView view) => view.ToString().ToLowerInvariant();

    private static AddSheetViewCommand View(Guid sheet, IReadOnlyList<double> d, (long Numerator, long Denominator) scale, (double X, double Y) place) => new()
    {
        SheetId = sheet, RightX = d[0], RightY = d[1], RightZ = d[2], UpX = d[3], UpY = d[4], UpZ = d[5], EyeX = d[6], EyeY = d[7], EyeZ = d[8],
        ScaleNumerator = scale.Numerator, ScaleDenominator = scale.Denominator, X = place.X, Y = place.Y,
    };

    // The text of an add: "Added the front and the top view to Sheet 1 at 2:1.", with the views that the sheet already holds and
    // the views that do not fit.
    private static string List(List<FlatView> views)
    {
        var names = views.Select(ViewText).ToList();
        return names.Count == 1 ? WindowTexts.Say("sheet.view-one", names[0]) : WindowTexts.Say("sheet.view-many", string.Join(WindowTexts.Say("sheet.comma"), names.Take(names.Count - 1)), names[^1]);
    }

    private static string ViewText(FlatView view) => WindowTexts.Say(view switch
    {
        FlatView.Front => "sheet.view-front",
        FlatView.Right => "sheet.view-right",
        FlatView.Back => "sheet.view-back",
        FlatView.Left => "sheet.view-left",
        FlatView.Top => "sheet.view-top",
        _ => "sheet.view-bottom",
    });

    private static string OnOff(bool on) => on ? WindowTexts.Say("sheet.on") : WindowTexts.Say("sheet.off");

    private static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private static string Text(string sheet, (long, long) scale, List<FlatView> added, List<FlatView> held, List<FlatView> outside)
    {
        var parts = new List<string>();
        if (added.Count > 0)
            parts.Add(WindowTexts.Say("sheet.added", List(added), sheet, SheetPlacement.Text(scale)));
        if (held.Count > 0)
            parts.Add(WindowTexts.Say("sheet.has", sheet, List(held)));
        if (outside.Count > 0)
            parts.Add(WindowTexts.Say("sheet.no-place", List(outside)));
        return string.Join(" ", parts);
    }

    private string? Apply(Command command)
    {
        var result = session.Apply(command).GetAwaiter().GetResult();
        return result.Status == CommandStatus.Applied ? null : ReasonTexts.Line(result.Error);
    }

    private SheetRecord? Read(Guid id)
        => session.Read((document, _) => document.Sheets.FirstOrDefault(sheet => sheet.Id == id)).GetAwaiter().GetResult();
}
