using System.Globalization;
using System.Text;
using Client.App.Ui;
using Design.Contracts.Wiring;
using Design.Core;
using Design.Core.Export;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

// Row S5.16 (TASK-0832, ADR-0413; sheet electronique.md 7): « Notice de câblage ». One page for each step, for the window, the PDF and the SVG, and one line for each wire in the CSV.
internal sealed class WiringNotice
{
    // A page with many wires or warnings is longer than Height.
    private const double Width = 110, Height = 185, Margin = 8, Inside = Width - (2 * Margin), Way = 15;

    // A page shows at most this number of wires of a cable, and a plug with more pins than MostPins shows only those of the page.
    private const int MostJoins = 4, MostPins = 8;

    private const uint Ink = 0x202020, Quiet = 0x606060, Pale = 0xA0A0A0, Marked = 0xFFF2B0, Red = 0xB02020, RedFill = 0xFBE3E0, WarnFill = 0xFFEBC2;

    private (object Session, long Version)? _key;
    private Task<IReadOnlyList<Page>>? _reading;

    // Key is what « Fait » keeps on the device. Under is the line below the title in the list. Two pages of one long cable have one key.
    public sealed record Page(string Key, string Title, string Under, PicturePage Picture);

    // One time in each frame. The pages of an older project never show.
    public void Follow(WiringTool tool, DocumentSession session, long version)
    {
        ArgumentNullException.ThrowIfNull(tool);
        if (!tool.ReadsNotice)
        {
            _key = null;
            return;
        }

        if (_key != (session, version) && _reading is not { IsCompleted: false })
        {
            _key = (session, version);
            var culture = CultureInfo.CurrentUICulture;
            _reading = Task.Run(async () =>
            {
                CultureInfo.CurrentUICulture = culture;
                return (await session.Query<WiringStepsInfo>(new GetWiringStepsQuery()).ConfigureAwait(false)).Result is { } info ? Pages(info) : [];
            });
        }

        var done = _key == (session, version) && _reading is { IsCompleted: true };
        tool.ShowNotice(done ? _reading!.IsCompletedSuccessfully ? _reading.Result : [] : null);
        _ = done ? _reading!.Exception : null;
    }

    // The bytes of the file in one format.
    public static byte[] File(WiringStepsInfo info, SheetFormat format)
    {
        ArgumentNullException.ThrowIfNull(info);
        IReadOnlyList<PicturePage> Pictures() => [.. Pages(info).Select(page => page.Picture)];
        return format switch
        {
            SheetFormat.Pdf => Encoding.ASCII.GetBytes(PictureExport.Pdf(Say("wiring.notice"), Pictures())),
            SheetFormat.Svg => new UTF8Encoding(false).GetBytes(PictureExport.Svg(Say("wiring.notice"), Pictures())),
            SheetFormat.Csv => [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(Csv(info))],
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "The notice is a PDF, an SVG or a CSV."),
        };
    }

    public static IReadOnlyList<Page> Pages(WiringStepsInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        List<Page> pages = [];
        for (var i = 0; i < info.Steps.Count; i++)
        {
            var step = info.Steps[i];
            // What a person measures comes before the first wire of a source, because this wire gives the power.
            if (step.Kind == WiringStep.Battery && (i == 0 || info.Steps[i - 1].Kind != WiringStep.Battery))
                pages.Add(FirstPower(info));
            var parts = step.Joins.Chunk(MostJoins).ToList();
            var key = step.Kind == WiringStep.NewAddress ? $"{step.Id} {step.Address}" : step.Id.ToString();
            var under = step.B is null ? step.A.ComponentName : Say("wiring.pair", step.A.ComponentName, step.B.ComponentName);
            for (var part = 0; part < Math.Max(1, parts.Count); part++)
            {
                var count = parts.Count < 2 ? $"{i + 1} / {info.Steps.Count}" : $"{i + 1} / {info.Steps.Count} ({part + 1} / {parts.Count})";
                pages.Add(new(key, $"{i + 1}. {Title(step)}", under, StepPage(info, step, i + 1, count, parts.Count == 0 ? [] : parts[part])));
            }
        }

        if (info.Steps.Count > 0 && info.Steps[^1].Kind != WiringStep.Battery)
            pages.Add(FirstPower(info));
        return pages;
    }

    private static PicturePage StepPage(WiringStepsInfo info, WiringStep step, int number, string count, IReadOnlyList<WiringJoin> joins)
    {
        var paper = Open(info, Title(step), count);
        if (step.Joins.Count > 0)
        {
            paper.Line(Say("wiring.notice.label", Label(step, number)), 5, Ink);
            if (step.CableId is null && step.Carrier == ConnectionRecord.Wire)
            {
                paper.Add(new PictureBox(Margin, paper.Y, 12, 5, Rgb(step.Joins[0].Color), Ink));
                paper.Line(Color(step.Joins[0].Color), 5, Ink, 15);
            }

            if (Length(step) is { } length)
                paper.Line(length, 5, Ink);
        }

        var ends = new[] { step.A, step.B }.OfType<WiringEnd>().ToList();
        var unsure = ends.Where(end => !end.IsOrderKnown).Select(end => end.ComponentName).Distinct().ToList();
        if (unsure.Count > 0)
            paper.Band(Say("wiring.notice.order", string.Join(", ", unsure)), WarnFill, Ink);
        if (!step.IsCableOrderKnown)
            paper.Band(Say("wiring.notice.cable-order"), WarnFill, Ink);

        paper.Y += 2;
        paper.Line(step.A.ComponentName, 6, Ink);
        paper.Line(Side(step.A), 3.8, Quiet);
        var from = paper.Plug(step.A, step.B is null ? [.. step.A.Pins.Where(pin => pin.Role is "servoBus" or "sda").Select(pin => pin.PinId)] : [.. joins.Select(join => join.PinA)]);
        if (step.B is { } b)
        {
            var top = paper.Y;
            paper.Y += Way;
            var to = paper.Plug(b, [.. joins.Select(join => join.PinB)]);
            foreach (var join in joins)
            {
                var ((x1, x2), touches) = ((from[join.PinA], to[join.PinB]), step.Carrier == ConnectionRecord.Plug);
                paper.Add(new PictureLine(x1, top, x2, top + Way, touches ? 0.6 : 2.4, Ink));
                if (!touches)
                    paper.Add(new PictureLine(x1, top, x2, top + Way, 1.6, Rgb(join.Color)));
            }

            paper.Y += 5;
            paper.Line(b.ComponentName, 6, Ink);
            paper.Line(Side(b), 3.8, Quiet);
            paper.Y += 1;
            foreach (var join in joins)
                paper.Line(Say("wiring.wire", step.A.ComponentName, Pin(step.A, join.PinA), b.ComponentName, Pin(b, join.PinB)), 4.2, Ink);
        }

        paper.Y += 3;
        paper.Text(Check(info, step), 4.5, Ink);
        return paper.Close();
    }

    private static Page FirstPower(WiringStepsInfo info)
    {
        var paper = Open(info, Say("wiring.notice.first"), string.Empty);
        paper.Text(Say("wiring.notice.first-tool"), 4.5, Quiet);
        var number = 0;
        foreach (var line in info.FirstPower.SelectMany(token => token switch
        {
            WiringStepsInfo.NoShort => [Say("wiring.notice.no-short")],
            WiringStepsInfo.EachWire => [Say("wiring.notice.each-wire")],
            WiringStepsInfo.SourceAlone => info.Sources.Select(source => Say("wiring.notice.source-alone", source.ComponentName, Volts(source))),
            WiringStepsInfo.CardAlone => [Say("wiring.notice.card-alone")],
            WiringStepsInfo.OneMotor => [Say("wiring.notice.one-motor")],
            _ => (IEnumerable<string>)[token],
        }))
        {
            paper.Y += 3;
            paper.Text($"{++number}. {line}", 5, Ink);
        }

        return new($"first {info.Key}", Say("wiring.notice.first"), Say("wiring.notice.first-tool"), paper.Close());
    }

    private static Paper Open(WiringStepsInfo info, string title, string count)
    {
        var word = Verdicts.Of(info.Verdict);
        var paper = new Paper(Say("wiring.notice.foot", Say(word switch
        {
            Verdict.Good => "making.good",
            Verdict.Depends => "making.depends",
            Verdict.Refused => "making.refused",
            _ => "making.not-verified",
        })));
        paper.Add(new PictureText(Width - Margin - PictureExport.Width(count, 5), Margin + 5, 5, count, Quiet));
        paper.Line(title, 7, Ink, 0, 24);
        if (word == Verdict.Refused)
            paper.Band(Say("wiring.notice.refused"), RedFill, Red);
        return paper;
    }

    private static string Title(WiringStep step) => Say(step.Kind == WiringStep.Battery ? step.CableId is null ? "wiring.notice.battery" : "wiring.notice.battery-cable" : step.CableId is not null ? "wiring.cable"
        : step.Carrier == ConnectionRecord.Plug ? "wiring.notice.plug" : step.Kind switch
        {
            WiringStep.NewAddress => "wiring.notice.address",
            WiringStep.Minus => "wiring.notice.minus",
            WiringStep.Plus => "wiring.notice.plus",
            WiringStep.Motor => "wiring.notice.motor",
            _ => "wiring.notice.signal",
        });

    // The person writes it on the wire. A wire with no name has the number of its step.
    private static string Label(WiringStep step, int number) => step.Joins.FirstOrDefault(join => !string.IsNullOrWhiteSpace(join.Name))?.Name ?? number.ToString(CultureInfo.InvariantCulture);

    private static string? Length(WiringStep step) => step.Carrier == ConnectionRecord.Plug ? null
        : step.LengthMillimetres is not { } length ? Say("wiring.notice.no-length")
        // A wire that is cut too short is lost, so the length goes up to the next millimetre.
        : Say(step.CableId is null ? "wiring.notice.length" : "wiring.notice.cable-length", Millimetres(length));

    private static string Millimetres(double length) => Math.Ceiling(Math.Round(length, 6)).ToString(CultureInfo.CurrentUICulture);

    private static string Side(WiringEnd end) => Say(end.ConnectorId is null ? "wiring.notice.marks" : end.IsWireSide ? "wiring.notice.wire-side" : "wiring.notice.side-unknown");

    private static string Check(WiringStepsInfo info, WiringStep step)
    {
        if (step.Kind == WiringStep.NewAddress)
            return $"{Say("wiring.notice.give", step.A.ComponentName, step.Address)} {Say("wiring.notice.check-address", step.Address)}";
        IEnumerable<string> sources = info.Sources.Where(source => step.Sources.Contains(source.ComponentId)).Select(source => Say("wiring.notice.check-source", source.ComponentName, Volts(source)));
        return string.Join(' ', sources.Prepend(Say(step.Carrier == ConnectionRecord.Plug ? "wiring.notice.check-plug" : step.CableId is null ? "wiring.notice.check-wire" : "wiring.notice.check-cable")));
    }

    private static string Volts(WiringSource source) => source is { VoltsLow: { } low, VoltsHigh: { } high }
        ? low == high ? Say("wiring.notice.volts", DriveWords.Number(low)) : Say("wiring.notice.volts-between", DriveWords.Number(low), DriveWords.Number(high)) : Say("wiring.notice.volts-unknown");

    private static string Pin(WiringEnd end, string id)
    {
        var pin = end.Pins.First(pin => pin.PinId == id);
        return pin.Number is null || pin.Number == Name(pin) ? Name(pin) : $"{Name(pin)} ({pin.Number})";
    }

    private static string Name(WiringPin pin) => pin.Name ?? pin.Role switch { "plus" or "plusOut" => Say("wiring.notice.pin-plus"), "minus" => Say("wiring.notice.pin-minus"), _ => pin.PinId };

    private static uint Rgb(string? color)
    {
        var ink = WiringTool.Ink(color);
        return ((ink & 0xFF) << 16) | (ink & 0xFF00) | ((ink >> 16) & 0xFF);
    }

    // A colour that this app does not know keeps its own word.
    private static string Color(string? color) => color is null ? Say("wiring.notice.any-color") : WiringTool.ColorKey(color) is { } key ? Say(key) : color;

    private static string Csv(WiringStepsInfo info)
    {
        var french = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr";
        List<string?[]> rows = [Say("wiring.notice.columns").Split('|')];
        for (var i = 0; i < info.Steps.Count; i++)
        {
            var step = info.Steps[i];
            var number = (i + 1).ToString(CultureInfo.InvariantCulture);
            var length = step.LengthMillimetres is { } known ? Millimetres(known) : null;
            if (step.Joins.Count == 0)
                rows.Add([number, Title(step), null, .. End(step.A, null), null, null, null, null, null, null, step.Address, Check(info, step)]);
            foreach (var join in step.Joins)
                rows.Add([number, Title(step), Label(step, i + 1), .. End(step.A, join.PinA), .. End(step.B!, join.PinB), join.Color is null ? null : Color(join.Color), length, null, Check(info, step)]);
        }

        return string.Concat(rows.Select(row => string.Join(french ? ';' : ',', row.Select(Cell)) + "\r\n"));

        static string?[] End(WiringEnd end, string? pin) => [end.ComponentName, end.ConnectorName ?? end.ConnectorId, pin is null ? null : end.Pins.First(one => one.PinId == pin).Number, pin is null ? null : Name(end.Pins.First(one => one.PinId == pin))];

        // A program of tables reads "=", "+", "-" and "@" as the start of a formula. A sign that is alone is a text.
        static string Cell(string? text)
        {
            var safe = text is { Length: > 1 } && text[0] is '=' or '+' or '-' or '@' ? "'" + text : text ?? string.Empty;
            return safe.AsSpan().IndexOfAny(";,\"\r\n") >= 0 ? $"\"{safe.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : safe;
        }
    }

    private static string Say(string key, params object?[] values) => WindowTexts.Say(key, values);

    // A page that fills from top to bottom.
    private sealed class Paper(string foot)
    {
        private readonly List<PictureShape> _shapes = [];

        public double Y { get; set; } = Margin;

        public void Add(PictureShape shape) => _shapes.Add(shape);

        // One line. A text that is too long gets smaller, then it loses its end.
        public void Line(string text, double size, uint color, double left = 0, double right = 0)
        {
            var (shown, fits) = Fit(text, size, Inside - left - right);
            Add(new PictureText(Margin + left, Y + (size * 0.8), fits, shown, color));
            Y += size * 1.35;
        }

        public void Text(string text, double size, uint color, double inset = 0)
        {
            foreach (var line in Lines(text, size, Inside - (2 * inset)))
                Line(line, size, color, inset, inset);
        }

        public void Band(string text, uint fill, uint color)
        {
            const double size = 4.2;
            var high = (Lines(text, size, Inside - 6).Count * size * 1.35) + 3;
            Add(new PictureBox(Margin, Y, Inside, high, fill, null));
            var bottom = Y + high + 2;
            Y += 2;
            Text(text, size, color, 3);
            Y = bottom;
        }

        // The pins of a plug from left to right. The answer is the middle of each used pin.
        public Dictionary<string, double> Plug(WiringEnd end, IReadOnlyList<string> used)
        {
            const double high = 16, gap = 7;
            var all = end.Pins.Select((pin, i) => (Pin: pin, Place: i)).ToList();
            var shown = all.Count <= MostPins ? all : [.. all.Where(one => used.Contains(one.Pin.PinId))];
            if (shown.Count == 0)
                shown = [.. all.Take(MostPins)];
            // Three points stand for the pins that the page leaves out.
            var before = shown[0].Place > 0 ? 1 : 0;
            var after = shown[^1].Place < all.Count - 1 ? 1 : 0;
            var holes = before + after + shown.Zip(shown.Skip(1)).Count(pair => pair.Second.Place != pair.First.Place + 1);
            var wide = Math.Min(24, (Inside - (holes * gap)) / shown.Count);
            var x = Margin + ((Inside - (holes * gap) - (wide * shown.Count)) / 2);
            Dictionary<string, double> middles = [];
            for (var i = 0; i < shown.Count; i++)
            {
                if (i == 0 ? before > 0 : shown[i].Place != shown[i - 1].Place + 1)
                    Hole();
                var (pin, isUsed) = (shown[i].Pin, used.Contains(shown[i].Pin.PinId));
                Add(new PictureBox(x, Y, wide, high, isUsed ? Marked : null, isUsed ? Ink : Pale));
                if (pin.Number is { } number)
                    Centred(number, 5.5, Y + 6.5, isUsed);
                Centred(Name(pin), 4.5, Y + 13, isUsed);
                middles[pin.PinId] = x + (wide / 2);
                x += wide;
            }

            if (after > 0)
                Hole();
            Y += high;
            return middles;

            void Hole()
            {
                Add(new PictureText(x + (gap / 2), Y + 9, 5, "...", Quiet, IsCentred: true));
                x += gap;
            }

            void Centred(string text, double size, double y, bool isUsed)
            {
                var (cut, fits) = Fit(text, size, wide - 1.5);
                Add(new PictureText(x + (wide / 2), y, fits, cut, isUsed ? Ink : Quiet, IsCentred: true));
            }
        }

        public PicturePage Close()
        {
            var (shown, size) = Fit(foot, 3.6, Inside);
            var height = Math.Max(Height, Y + 14);
            Add(new PictureText(Margin, height - 6, size, shown, Quiet));
            return new(Width, height, _shapes);
        }

        private static (string Text, double Size) Fit(string text, double size, double room)
        {
            var fits = Math.Max(Math.Min(size, size * room / Math.Max(PictureExport.Width(text, size), 0.001)), Math.Min(size, 2.4));
            if (PictureExport.Width(text, fits) <= room + 0.001)
                return (text, fits);
            while (text.Length > 1 && PictureExport.Width(text + "...", fits) > room)
                text = text[..^1];
            return (text + "...", fits);
        }

        private static List<string> Lines(string text, double size, double room)
        {
            List<string> lines = [];
            foreach (var word in text.Split(' '))
            {
                if (lines.Count > 0 && PictureExport.Width($"{lines[^1]} {word}", size) <= room)
                    lines[^1] += " " + word;
                else
                    lines.Add(word);
            }

            return lines;
        }
    }
}
