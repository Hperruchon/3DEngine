using System.Text;

namespace Design.Core.Export;

// ADR-0413 item 5 (row S5.16, TASK-0832): simple pages of boxes, lines and texts, in millimetres from the upper left corner of the page. The window draws the same pages.
public sealed record PicturePage(double Width, double Height, IReadOnlyList<PictureShape> Shapes);

// A colour is 0xRRGGBB.
public abstract record PictureShape;

// Fill is null for a box with no colour inside, and Line is null for a box with no border.
public sealed record PictureBox(double X, double Y, double Width, double Height, uint? Fill, uint? Line) : PictureShape;

public sealed record PictureLine(double FromX, double FromY, double ToX, double ToY, double Thickness, uint Color) : PictureShape;

// Y is the base line of the text. Size is the size of the font. A text with IsCentred has its middle at X.
public sealed record PictureText(double X, double Y, double Size, string Text, uint Color, bool IsCentred = false) : PictureShape;

// The pages as one PDF file with one page each, or as one SVG file with the pages below each other. The files hold no date, so the same pages give the same file.
public static class PictureExport
{
    // The ending of the file of the table that goes with the pages.
    public const string TableExtension = "csv";

    private const double Border = 0.35;
    private const double Gap = 5;

    public static string Svg(string title, IReadOnlyList<PicturePage> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        var (width, height) = (pages.Max(page => page.Width), pages.Sum(page => page.Height + Gap) - Gap);
        var w = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        w.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{N(width)}mm\" height=\"{N(height)}mm\" viewBox=\"0 0 {N(width)} {N(height)}\" font-family=\"sans-serif\">\n");
        w.Append($"<title>{SvgExport.Escape(title)}</title>\n");
        var top = 0.0;
        foreach (var page in pages)
        {
            w.Append($"<g transform=\"translate(0 {N(top)})\">\n<rect width=\"{N(page.Width)}\" height=\"{N(page.Height)}\" fill=\"white\" stroke=\"#c0c0c0\" stroke-width=\"0.2\"/>\n");
            foreach (var shape in page.Shapes)
            {
                w.Append(shape switch
                {
                    PictureBox box => $"<rect x=\"{N(box.X)}\" y=\"{N(box.Y)}\" width=\"{N(box.Width)}\" height=\"{N(box.Height)}\" fill=\"{Color(box.Fill)}\" stroke=\"{Color(box.Line)}\" stroke-width=\"{N(Border)}\"/>\n",
                    PictureLine line => $"<line x1=\"{N(line.FromX)}\" y1=\"{N(line.FromY)}\" x2=\"{N(line.ToX)}\" y2=\"{N(line.ToY)}\" stroke=\"{Color(line.Color)}\" stroke-width=\"{N(line.Thickness)}\"/>\n",
                    PictureText text => $"<text x=\"{N(text.X)}\" y=\"{N(text.Y)}\" font-size=\"{N(text.Size)}\" fill=\"{Color(text.Color)}\"{(text.IsCentred ? " text-anchor=\"middle\"" : "")}>{SvgExport.Escape(text.Text)}</text>\n",
                    _ => throw new ArgumentException("A shape is a box, a line or a text.", nameof(pages)),
                });
            }

            w.Append("</g>\n");
            top += page.Height + Gap;
        }

        return w.Append("</svg>\n").ToString();

        static string N(double value) => SvgExport.N(Math.Round(value, 3));

        static string Color(uint? color) => color is { } one ? $"#{one:x6}" : "none";
    }

    // Each byte is ASCII, so the length of a stream is the length of its text.
    public static string Pdf(string title, IReadOnlyList<PicturePage> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        // Objects 1 to 3 are the catalogue, the list of the pages and the font. Then each page has two: the page and its content.
        List<string> objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            $"<< /Type /Pages /Kids [{string.Join(' ', pages.Select((_, i) => $"{4 + (2 * i)} 0 R"))}] /Count {pages.Count} >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
        ];
        foreach (var page in pages)
        {
            var content = Content(page);
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {N(page.Width * PdfExport.PointsPerMillimetre)} {N(page.Height * PdfExport.PointsPerMillimetre)}] /Resources << /Font << /F1 3 0 R >> >> /Contents {objects.Count + 2} 0 R >>");
            objects.Add($"<< /Length {content.Length} >>\nstream\n{content}endstream");
        }

        objects.Add($"<< /Title {Literal(title)} /Producer (3DEngine) >>");
        return PdfExport.File(objects);
    }

    // The width of a text of Helvetica in millimetres. A small letter counts as a digit, which is a little more than the mean.
    public static double Width(string text, double size) => PdfExport.Width(text) * size / 1000;

    private static string Content(PicturePage page)
    {
        var w = new StringBuilder($"{N(PdfExport.PointsPerMillimetre)} 0 0 {N(PdfExport.PointsPerMillimetre)} 0 0 cm\n");
        foreach (var shape in page.Shapes)
        {
            switch (shape)
            {
                case PictureBox box:
                    if (box.Fill is { } fill)
                        w.Append($"{Color(fill)} rg ");
                    if (box.Line is { } border)
                        w.Append($"{Color(border)} RG {N(Border)} w ");
                    w.Append($"{N(box.X)} {N(page.Height - box.Y - box.Height)} {N(box.Width)} {N(box.Height)} re {(box.Fill, box.Line) switch { (not null, not null) => "B", (not null, null) => "f", (null, not null) => "S", _ => "n" }}\n");
                    break;
                case PictureLine line:
                    w.Append($"{Color(line.Color)} RG {N(line.Thickness)} w {N(line.FromX)} {N(page.Height - line.FromY)} m {N(line.ToX)} {N(page.Height - line.ToY)} l S\n");
                    break;
                case PictureText text:
                    w.Append($"{Color(text.Color)} rg BT /F1 {N(text.Size)} Tf {N(text.X - (text.IsCentred ? Width(text.Text, text.Size) / 2 : 0))} {N(page.Height - text.Y)} Td {Literal(text.Text)} Tj ET\n");
                    break;
                default:
                    throw new ArgumentException("A shape is a box, a line or a text.", nameof(page));
            }
        }

        return w.ToString();

        static string Color(uint color) => string.Join(' ', new[] { color >> 16, color >> 8, color }.Select(part => N((part & 0xFF) / 255.0)));
    }

    // The font of the file has no curved apostrophe in the bytes that a literal can write.
    private static string Literal(string text) => PdfExport.Literal(text.Replace('\u2019', '\'').Replace("\u2026", "...", StringComparison.Ordinal).Replace("\u0153", "oe", StringComparison.Ordinal));

    private static string N(double value) => PdfExport.N(Math.Round(value, 3));
}
