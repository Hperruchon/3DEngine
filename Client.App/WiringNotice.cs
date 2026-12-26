using System.Globalization;
using System.Text;
using Client.App.Ui;
using Design.Core.Drawing;
using Design.Core.Export;
using Design.Core.Queries;

namespace Client.App;

// Row S5.16 (TASK-1689; the sheet « electronique », section 7): the wiring notice, one step for each wire, as pages and as a table.
internal sealed class WiringNotice(WindowTexts texts, WiringStepsInfo info, string project)
{
    public const string Pdf = ".pdf", Svg = ".svg", Csv = ".csv";

    private const double PageWidth = 210, PageHeight = 297, Margin = 10, ColumnWidth = 95, StepHeight = 86, Head = 18, TextWidth = ColumnWidth - 7;

    // The pins of the plug that show on each side of the used ones.
    private const int Beside = 3;

    private readonly WiringWords _words = new(texts, _ => null);

    // The step on this device after the project closes: the first wire, or the part with its address.
    public static string Key(WiringStep step) => step.Leads.Count > 0 ? $"{step.Leads[0].ConnectionId}" : $"{step.ComponentId} {step.Address}";

    public byte[] Bytes(string format)
    {
        if (format == Csv)
            return Table();
        var pages = Pages();
        // The font of the PDF has the letters of Latin-1 only.
        if (format == Pdf)
            return Encoding.Latin1.GetBytes(PdfExport.Text(Latin(project), PageWidth, PageHeight, [.. pages.Select(page => new TitleBlockLayout(page.Lines, [.. page.Texts.Select(text => text with { Text = Latin(text.Text) })]))]));
        var high = pages.Count * PageHeight;
        double Up(int page) => high - ((page + 1) * PageHeight);
        return Encoding.UTF8.GetBytes(SvgExport.Text(project, PageWidth, high, new(
            [.. pages.SelectMany((page, i) => page.Lines.Select(line => line with { FromY = line.FromY + Up(i), ToY = line.ToY + Up(i) }))],
            [.. pages.SelectMany((page, i) => page.Texts.Select(text => text with { Y = text.Y + Up(i) }))])));
    }

    // « CARD bus vers S1 bus », the same words as in the list of the wires.
    public string Title(WiringStep step)
    {
        if (step.Leads.Count == 0)
            return step.Component ?? string.Empty;
        var (a, b) = (step.Leads[0].A, step.Leads[0].B);
        return step.Leads.Count == 1 ? Say("wiring.notice.wire", a.Component, Label(a), b.Component, Label(b)) : Say("wiring.notice.wire", a.Component, a.Connector, b.Component, b.Connector);
    }

    // The kind, the colour, the length and the pin order, in one line.
    public string About(WiringStep step) => string.Join(" · ", new[] { Kind(step), Colors(step), Length(step), IsSure(step) ? null : Say("wiring.why.pin-order") + " ?" }.Where(part => part is not null));

    private static bool IsSure(WiringStep step) => step.Leads.All(lead => lead.A.IsSure && lead.B.IsSure);

    private static string Label(WiringEnd end) => end.Cells.First(cell => cell.PinId == end.PinId).Label;

    private static string Latin(string text) => text.Replace('’', '\'').Replace("…", "...", StringComparison.Ordinal).Replace("œ", "oe", StringComparison.Ordinal);

    private string Say(string key, params object?[] values) => values.Length == 0 ? texts.Get(key) : FitCard.With(texts.Get(key), values);

    private string Kind(WiringStep step) => Say(step.Kind switch
    {
        "address" => "wiring.notice.address",
        "minus" => "wiring.notice.minus",
        "plus" => "wiring.notice.plus",
        "motor" => "wiring.kind.motor",
        "battery" => "wiring.notice.source",
        _ => "wiring.why.signal",
    });

    private string? Colors(WiringStep step)
        => string.Join(", ", step.Leads.Select(lead => lead.Color).Where(color => color is not null).Select(color => WiringTool.ColorKey(color!) is { } key ? Say(key) : color)) is { Length: > 0 } colors ? colors : null;

    // A plug that fits on a plug has no wire to cut.
    private string? Length(WiringStep step) => step.Leads.Count == 0 ? null : step.Leads[0].Carrier == Design.Contracts.Wiring.ConnectionRecord.Plug ? Say("wiring.notice.plug")
        : step.Leads[0].LengthMillimetres is { } length ? Say("wiring.mm", FitCard.Length(length)) : Say("wiring.no-length");

    // The section of the copper. A plug on a plug has no wire.
    private string? Core(WiringStep step) => step.Leads.Count == 0 || step.Leads[0].Carrier == Design.Contracts.Wiring.ConnectionRecord.Plug ? null
        : step.Leads[0].CoreMm2 is { } core ? Say("wiring.notice.core", Number(core)) : Say("wiring.notice.no-core");

    private string Check(WiringStep step)
    {
        if (step.ComponentId is { } part)
            return Address(step, part);
        var ends = step.Leads.SelectMany(lead => new[] { lead.A, lead.B }).Select(end => end.ComponentId).ToHashSet();
        var free = info.Sources.Select(source => (source.ComponentId, source.Component)).Concat(info.Motors.Select(motor => (motor.ComponentId, motor.Component))).Where(one => ends.Contains(one.ComponentId)).ToList();
        return string.Join(' ',
        [
            .. info.Fuses.Where(fuse => ends.Contains(fuse.ComponentId)).Select(fuse => fuse.Amps is { } amps ? Say("wiring.notice.fuse", fuse.Component, Number(amps)) : Say("wiring.notice.no-fuse", fuse.Component)),
            .. free.Count == 0 ? [] : new[] { Say("wiring.notice.free", string.Join(", ", free.Select(one => one.Component))) },
            Say(step.Kind == "plus" ? "wiring.notice.check-plus" : "wiring.notice.check"),
        ]);
    }

    // The part gets its address alone and with power: its own wires, and the part that gives it the plus.
    private string Address(WiringStep step, Guid part)
    {
        var mine = info.Steps.Index().Where(one => one.Item.Leads.Any(lead => lead.A.ComponentId == part || lead.B.ComponentId == part)).ToList();
        var from = mine.SelectMany(one => one.Item.Leads).Select(lead => lead.A.ComponentId == part ? (Mine: lead.A, Other: lead.B) : (Mine: lead.B, Other: lead.A))
            .Where(lead => lead.Mine.Role == "plus").Select(lead => lead.Other.Component).Distinct().ToList();
        return $"{(from.Count == 0 ? Say("wiring.notice.address-no-power") : Say("wiring.notice.address-power", string.Join(", ", mine.Select(one => one.Index + 1)), string.Join(", ", from), info.Sources.Count == 0 ? Say("wiring.notice.no-source") : Sources()))} {Say("wiring.notice.check-address", step.Address, step.FactoryAddress ?? "?")}";
    }

    // What to look at and what to measure, for each plug whose order nobody confirmed.
    private IEnumerable<string> Orders(WiringStep step)
        => step.Leads.SelectMany(lead => new[] { lead.A, lead.B }).Where(end => !end.IsSure).DistinctBy(end => (end.ComponentId, end.Connector)).Select(end =>
        {
            string? Pin(string role) => end.Cells.FirstOrDefault(cell => cell.Role == role)?.Label;
            var measure = (Pin("minus"), Pin("plus") ?? Pin("plusOut")) switch
            {
                ({ } minus, { } plus) when info.Sources.Any(source => source.ComponentId == end.ComponentId) => Say("wiring.notice.measure-source", plus, minus),
                ({ } minus, _) => Say("wiring.notice.measure-minus", minus),
                _ => Say("wiring.notice.measure-none"),
            };
            return $"{Say("wiring.notice.order", end.Component, end.Connector)} {measure}";
        });

    private string? Missing() => info.Lost.Count == 0 ? null : Say("wiring.notice.lost", info.Lost.Count);

    private List<string> BeforePower() =>
    [
        Say("wiring.notice.power-short"), Say("wiring.notice.power-ends"),
        .. info.Sources.Select(source => source is { VoltsLow: { } low, VoltsHigh: { } high } ? Say("wiring.notice.power-source", source.Component, Number(low), Number(high))
            : Say("wiring.notice.power-unknown", source.Component)),
        .. info.Motors.Count == 0 ? [] : new[] { Say("wiring.notice.power-off", Motors()) },
        Say("wiring.notice.power-card", Sources()),
        .. info.Motors.Count == 0 ? [] : new[] { Say("wiring.notice.power-motor", Motors()) },
    ];

    private string Sources() => string.Join(", ", info.Sources.Select(source => source.Component));

    private string Motors() => string.Join(", ", info.Motors.Select(motor => motor.Component));

    private static string Number(double value) => WindowTexts.Number(value.ToString("0.###", CultureInfo.InvariantCulture));

    private byte[] Table()
    {
        var comma = CultureInfo.CurrentUICulture.NumberFormat.NumberDecimalSeparator == ",";
        var rows = new List<string?[]> { new[]
        {
            "wiring.notice.column-number", "wiring.notice.column-step", "wiring.notice.column-from", "wiring.notice.column-pin", "wiring.notice.column-to", "wiring.notice.column-pin",
            "wiring.notice.column-color", "wiring.notice.column-length", "wiring.notice.column-core", "wiring.notice.column-check",
        }.Select(key => (string?)Say(key)).ToArray() };
        foreach (var (i, step) in info.Steps.Index())
        {
            var number = $"{i + 1}";
            var check = string.Join(' ', Orders(step).Append(Check(step)));
            if (step.Leads.Count == 0)
                rows.Add([number, Kind(step), step.Component, null, null, null, null, null, null, check]);
            rows.AddRange(step.Leads.Select(lead => new[] { number, Kind(step), Plug(lead.A), Label(lead.A), Plug(lead.B), Label(lead.B), Colors(step with { Leads = [lead] }),
                lead.LengthMillimetres is { } length ? Number(length) : null, lead.CoreMm2 is { } core ? Number(core) : null, check }));
        }

        if (Missing() is { } missing)
            rows.Add([null, null, null, null, null, null, null, null, null, missing]);
        var text = string.Concat(rows.Select(row => string.Join(comma ? ';' : ',', row.Select(Cell)) + "\r\n"));
        // The mark tells the table program that the letters are UTF-8.
        return [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(text)];

        static string Plug(WiringEnd end) => end.Connector is { } plug ? $"{end.Component} {plug}" : end.Component;

        // A table program calculates a cell that starts with one of these signs, and a name can come from a file of another person.
        static string Cell(string? value) => value is null ? "" : $"\"{(value.Length > 1 && "=+-@\t\r".Contains(value[0]) ? "'" : "")}{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    private sealed class Sheet
    {
        public List<SheetLine> Lines { get; } = [];

        public List<BlockText> Texts { get; } = [];

        public void Line(double x1, double y1, double x2, double y2, bool thick = false) => Lines.Add(new(Guid.Empty, x1, y1, x2, y2, true, thick ? "edge" : "block"));

        public void Box(double x, double y, double width, double height, bool thick = false)
        {
            Line(x, y, x + width, y, thick);
            Line(x + width, y, x + width, y + height, thick);
            Line(x + width, y + height, x, y + height, thick);
            Line(x, y + height, x, y, thick);
        }

        // One line. A long text gets smaller letters.
        public void Text(double x, double y, string text, double size, double room) => Texts.Add(new(x, y, text, TitleBlock.Fit(text, size, room)));

        // Lines from y down. The result is the place of the next line.
        public double Wrapped(double x, double y, string text, double size, double room)
        {
            var line = string.Empty;
            foreach (var word in text.Split(' '))
            {
                var longer = line.Length == 0 ? word : $"{line} {word}";
                if (line.Length > 0 && TitleBlock.Measure(longer, size) > room)
                {
                    Text(x, y, line, size, room);
                    (y, longer) = (y - (size * 1.7), word);
                }

                line = longer;
            }

            Text(x, y, line, size, room);
            return y - (size * 1.7);
        }
    }

    private List<TitleBlockLayout> Pages()
    {
        const int rowsOfPage = 3;
        var last = BeforePower();
        // The list before the first power has the width of the page and stands after the last step.
        var rowsOfSteps = (info.Steps.Count + 1) / 2;
        var rowsOfLast = Math.Min(rowsOfPage, 1 + (last.Count / 8));
        var first = rowsOfSteps % rowsOfPage + rowsOfLast > rowsOfPage ? (rowsOfSteps + rowsOfPage - 1) / rowsOfPage * rowsOfPage : rowsOfSteps;
        var sheets = Enumerable.Range(0, (first + rowsOfLast + rowsOfPage - 1) / rowsOfPage).Select(_ => new Sheet()).ToList();
        foreach (var (i, sheet) in sheets.Index())
        {
            sheet.Text(Margin, PageHeight - Margin - 5, Say("wiring.notice.head", project, i + 1, sheets.Count), 4, PageWidth - (2 * Margin));
            var y = sheet.Wrapped(Margin, PageHeight - Margin - 10, Say("wiring.notice.note"), 2.2, PageWidth - (2 * Margin));
            if (Missing() is { } missing)
                sheet.Text(Margin, y, missing, 2.2, PageWidth - (2 * Margin));
        }

        foreach (var (i, step) in info.Steps.Index())
            Draw(sheets[i / 2 / rowsOfPage], Margin + (i % 2 * ColumnWidth), Top(i / 2), i + 1, step);
        var (page, top) = (sheets[first / rowsOfPage], Top(first));
        page.Text(Margin + 3, top - 6, Say("wiring.notice.power"), 3.2, PageWidth - (2 * Margin));
        var at = top - 13;
        foreach (var (i, line) in last.Index())
            at = page.Wrapped(Margin + 3, at, $"{i + 1}. {line}", 2.5, PageWidth - (2 * Margin) - 6) - 1.5;
        return [.. sheets.Select(sheet => new TitleBlockLayout(sheet.Lines, sheet.Texts))];

        static double Top(int row) => PageHeight - Margin - Head - (row % rowsOfPage * StepHeight);
    }

    private void Draw(Sheet sheet, double x, double top, int number, WiringStep step)
    {
        sheet.Box(x, top - StepHeight + 2, ColumnWidth - 2, StepHeight - 2);
        x += 2.5;
        sheet.Text(x, top - 5, $"{number}. {Kind(step)}", 3.2, TextWidth);
        var y = top - 10;
        foreach (var order in Orders(step))
            y = sheet.Wrapped(x, y, order, 2, TextWidth) - 0.6;
        if (step.Leads.Count == 0)
        {
            y = sheet.Wrapped(x, y - 2, Title(step), 3, TextWidth);
        }
        else
        {
            sheet.Text(x, y, Caption(step, lead => lead.A), 2, TextWidth);
            var (above, below) = (y - 8, y - 23);
            var from = Plug(sheet, x, above, [.. step.Leads.Select(lead => lead.A)]);
            var to = Plug(sheet, x, below, [.. step.Leads.Select(lead => lead.B)]);
            foreach (var lead in step.Leads)
                sheet.Line(from(lead.A), above, to(lead.B), below + 6, thick: true);
            sheet.Text(x, below - 3.5, Caption(step, lead => lead.B), 2, TextWidth);
            y = below - 8;
            sheet.Text(x, y, string.Join(" · ", new[] { Colors(step), Length(step), Core(step) }.Where(part => part is not null)), 2.5, TextWidth);
            y -= 4.5;
        }

        sheet.Wrapped(x, y, Check(step), 2, TextWidth);
    }

    // « CARD · prise J2, vue du côté du fil · broche 2 (moins de l'alimentation) ».
    private string Caption(WiringStep step, Func<WiringLead, WiringEnd> endOf)
    {
        var ends = step.Leads.Select(endOf).ToList();
        var pins = ends.Count == 1 ? ends[0].Role == "none" ? Say("wiring.notice.pin", Label(ends[0])) : Say("wiring.pin", Label(ends[0]), _words.Role(ends[0].Role)) : Say("wiring.notice.pins", string.Join(", ", ends.Select(Label)));
        return ends[0].Connector is { } plug ? $"{ends[0].Component} · {Say("wiring.notice.plug-side", plug)} · {pins}" : $"{ends[0].Component} · {pins}";
    }

    // The cells of a plug, the used ones thick. The result gives the middle of the cell of an end.
    private static Func<WiringEnd, double> Plug(Sheet sheet, double x, double y, IReadOnlyList<WiringEnd> ends)
    {
        var cells = ends[0].Cells.Select(cell => cell.PinId).ToList();
        var used = ends.Select(end => cells.IndexOf(end.PinId)).ToHashSet();
        var (start, end) = (Math.Max(0, used.Min() - Beside), Math.Min(cells.Count - 1, used.Max() + Beside));
        var wide = cells.Count == 1 ? 24 : Math.Min(9, (TextWidth - 12) / (end - start + 1));
        var left = x + 6;
        for (var i = start; i <= end; i++)
        {
            var (label, at) = (ends[0].Cells[i].Label, left + ((i - start) * wide));
            sheet.Box(at, y, wide, 6);
            if (used.Contains(i))
                sheet.Box(at + 0.4, y + 0.4, wide - 0.8, 5.2, thick: true);
            var size = TitleBlock.Fit(label, 2.5, wide - 1.6);
            sheet.Text(at + ((wide - TitleBlock.Measure(label, size)) / 2), y + 1.8, label, size, wide);
        }

        // The plug goes on after the cells that show.
        if (start > 0)
            sheet.Text(x + 1, y + 1.8, "...", 2.5, 5);
        if (end < cells.Count - 1)
            sheet.Text(left + ((end - start + 1) * wide) + 1, y + 1.8, "...", 2.5, 5);
        return one => left + ((cells.IndexOf(one.PinId) - start + 0.5) * wide);
    }
}
